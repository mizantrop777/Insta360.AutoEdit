#include <MNN/Interpreter.hpp>
#include <MNN/Tensor.hpp>
#define MNN_USER_SET_DEVICE
#include <MNN/MNNSharedContext.h>
#include <MNN_generated.h>

#include <cstring>
#include <cstdlib>
#include <iomanip>
#include <map>
#include <memory>
#include <sstream>
#include <string>
#include <vector>

#if defined(_WIN32) && !defined(INSTA360_MNN_BRIDGE_STATIC)
#define INSTA360_EXPORT extern "C" __declspec(dllexport)
#else
#define INSTA360_EXPORT extern "C"
#endif

namespace {

struct ModelRuntime {
    std::vector<uint8_t> modelData;
    MNN::Interpreter* interpreter = nullptr;
    MNN::Session* session = nullptr;
    std::string lastError;
    MNN::BackendConfig backendConfig;
    MNNDeviceContext deviceContext;
    int requestedBackend = MNN_FORWARD_CPU;
    int requestedPrecision = 0;
    int requestedGpuMode = 0;
    int executionBackends[2] = {-1, -1};

    ~ModelRuntime() {
        if (interpreter != nullptr && session != nullptr) {
            interpreter->releaseSession(session);
        }
        if (interpreter != nullptr) {
            MNN::Interpreter::destroy(interpreter);
        }
    }
};

thread_local std::string g_lastError;

size_t CopyString(const std::string& value, char* output, size_t outputCapacity) {
    const size_t required = value.size() + 1;
    if (output != nullptr && outputCapacity >= required) {
        std::memcpy(output, value.c_str(), required);
    }
    return required;
}

std::string EscapeJson(const std::string& value) {
    std::ostringstream output;
    for (const unsigned char character : value) {
        switch (character) {
            case '\"': output << "\\\""; break;
            case '\\': output << "\\\\"; break;
            case '\b': output << "\\b"; break;
            case '\f': output << "\\f"; break;
            case '\n': output << "\\n"; break;
            case '\r': output << "\\r"; break;
            case '\t': output << "\\t"; break;
            default:
                if (character < 0x20) {
                    output << "\\u" << std::hex << std::setw(4) << std::setfill('0')
                           << static_cast<int>(character) << std::dec;
                } else {
                    output << character;
                }
        }
    }
    return output.str();
}

const char* DimensionTypeName(MNN::Tensor::DimensionType type) {
    switch (type) {
        case MNN::Tensor::TENSORFLOW: return "NHWC";
        case MNN::Tensor::CAFFE: return "NCHW";
        case MNN::Tensor::CAFFE_C4: return "NC4HW4";
        default: return "UNKNOWN";
    }
}

const char* ScalarTypeName(const halide_type_t& type) {
    if (type.code == halide_type_float && type.bits == 32) return "float32";
    if (type.code == halide_type_float && type.bits == 16) return "float16";
    if (type.code == halide_type_int && type.bits == 8) return "int8";
    if (type.code == halide_type_int && type.bits == 16) return "int16";
    if (type.code == halide_type_int && type.bits == 32) return "int32";
    if (type.code == halide_type_int && type.bits == 64) return "int64";
    if (type.code == halide_type_uint && type.bits == 8) return "uint8";
    if (type.code == halide_type_uint && type.bits == 16) return "uint16";
    if (type.code == halide_type_uint && type.bits == 32) return "uint32";
    if (type.code == halide_type_uint && type.bits == 1) return "bool";
    return "unknown";
}

size_t LogicalElementCount(const MNN::Tensor* tensor) {
    size_t count = 1;
    for (int index = 0; index < tensor->dimensions(); ++index) {
        count *= static_cast<size_t>(tensor->length(index));
    }
    return count;
}

void AppendTensor(std::ostringstream& output, const std::string& name, const MNN::Tensor* tensor) {
    const auto scalarType = tensor->getType();
    output << "{\"name\":\"" << EscapeJson(name) << "\","
           << "\"dimensionType\":\"" << DimensionTypeName(tensor->getDimensionType()) << "\","
           << "\"scalarType\":\"" << ScalarTypeName(scalarType) << "\","
           << "\"typeCode\":" << static_cast<int>(scalarType.code) << ','
           << "\"typeBits\":" << static_cast<int>(scalarType.bits) << ','
           << "\"lanes\":" << static_cast<int>(scalarType.lanes) << ','
           << "\"bytes\":" << tensor->size() << ','
           << "\"shape\":[";

    for (int index = 0; index < tensor->dimensions(); ++index) {
        if (index > 0) output << ',';
        output << tensor->length(index);
    }
    output << "]}";
}

void AppendTensorMap(
    std::ostringstream& output,
    const std::map<std::string, MNN::Tensor*>& tensors) {
    output << '[';
    bool first = true;
    for (const auto& [name, tensor] : tensors) {
        if (!first) output << ',';
        first = false;
        AppendTensor(output, name, tensor);
    }
    output << ']';
}

std::string FlatBufferSummary(const void* data, size_t size) {
    flatbuffers::Verifier verifier(static_cast<const uint8_t*>(data), size);
    if (!MNN::VerifyNetBuffer(verifier)) {
        return R"("flatBufferValid":false)";
    }

    const MNN::Net* net = MNN::GetNet(data);
    std::ostringstream result;
    result << "\"flatBufferValid\":true,"
           << "\"bizCode\":\"" << EscapeJson(net->bizCode() ? net->bizCode()->str() : "") << "\","
           << "\"sourceType\":" << static_cast<int>(net->sourceType()) << ','
           << "\"usage\":" << static_cast<int>(net->usage()) << ','
           << "\"tensorNumber\":" << net->tensorNumber() << ','
           << "\"opCount\":" << (net->oplists() ? net->oplists()->size() : 0) << ','
           << "\"subgraphCount\":" << (net->subgraphs() ? net->subgraphs()->size() : 0) << ','
           << "\"declaredOutputs\":[";

    if (net->outputName()) {
        for (flatbuffers::uoffset_t index = 0; index < net->outputName()->size(); ++index) {
            if (index > 0) result << ',';
            result << "\"" << EscapeJson(net->outputName()->Get(index)->str()) << "\"";
        }
    }
    result << ']';
    return result.str();
}

std::string InspectModel(const void* data, size_t size) {
    if (data == nullptr || size == 0) {
        return R"({"ok":false,"error":"Model buffer is empty."})";
    }

    const std::string flatBufferSummary = FlatBufferSummary(data, size);
    std::unique_ptr<MNN::Interpreter, void (*)(MNN::Interpreter*)> interpreter(
        MNN::Interpreter::createFromBuffer(data, size),
        MNN::Interpreter::destroy);
    if (!interpreter) {
        return "{\"ok\":false,\"error\":\"MNN rejected the model buffer.\"," + flatBufferSummary + '}';
    }

    MNN::ScheduleConfig config;
    config.type = MNN_FORWARD_CPU;
    config.backupType = MNN_FORWARD_CPU;
    config.numThread = 1;

    MNN::Session* session = interpreter->createSession(config);
    if (session == nullptr) {
        return "{\"ok\":false,\"error\":\"MNN could not create a CPU session.\"," + flatBufferSummary + '}';
    }

    const auto inputs = interpreter->getSessionInputAll(session);
    const auto outputs = interpreter->getSessionOutputAll(session);

    float memoryMb = 0.0f;
    float flopsM = 0.0f;
    int resizeStatus = 0;
    interpreter->getSessionInfo(session, MNN::Interpreter::MEMORY, &memoryMb);
    interpreter->getSessionInfo(session, MNN::Interpreter::FLOPS, &flopsM);
    interpreter->getSessionInfo(session, MNN::Interpreter::RESIZE_STATUS, &resizeStatus);

    std::ostringstream result;
    result << "{\"ok\":true,\"mnnVersion\":\"" << EscapeJson(MNN::getVersion()) << "\","
           << flatBufferSummary << ','
           << "\"modelBytes\":" << size << ','
           << "\"memoryMb\":" << memoryMb << ','
           << "\"flopsM\":" << flopsM << ','
           << "\"resizeStatus\":" << resizeStatus << ','
           << "\"inputs\":";
    AppendTensorMap(result, inputs);
    result << ",\"outputs\":";
    AppendTensorMap(result, outputs);
    result << '}';

    interpreter->releaseSession(session);
    return result.str();
}

}  // namespace

INSTA360_EXPORT size_t __cdecl insta360_mnn_inspect_model(
    const void* data,
    size_t size,
    char* output,
    size_t outputCapacity) {
    const std::string json = InspectModel(data, size);
    return CopyString(json, output, outputCapacity);
}

INSTA360_EXPORT void* __cdecl insta360_mnn_create_model_configured(
    const void* data,
    size_t size,
    int threadCount,
    int backend,
    int precision,
    int platformId) {
    g_lastError.clear();
    if ((backend != MNN_FORWARD_CPU && backend != MNN_FORWARD_OPENCL) || precision < 0 || precision > 2 || platformId < 0) {
        g_lastError = "Unsupported MNN backend, precision or platform.";
        return nullptr;
    }
    if (data == nullptr || size == 0) {
        g_lastError = "Model buffer is empty.";
        return nullptr;
    }

    auto runtime = std::make_unique<ModelRuntime>();
    runtime->requestedBackend = backend;
    runtime->requestedPrecision = precision;
    runtime->modelData.resize(size);
    std::memcpy(runtime->modelData.data(), data, size);
    runtime->interpreter = MNN::Interpreter::createFromBuffer(runtime->modelData.data(), size);
    if (runtime->interpreter == nullptr) {
        g_lastError = "MNN rejected the model buffer.";
        return nullptr;
    }

    MNN::ScheduleConfig config;
    config.type = static_cast<MNNForwardType>(backend);
    config.backupType = MNN_FORWARD_CPU;
    config.numThread = threadCount > 0 ? threadCount : 1;
    if (backend == MNN_FORWARD_OPENCL) {
        // Explicit research comparisons may isolate image and buffer kernels.
        // Preserve the existing automatic choice unless requested by name.
        const char* memory = std::getenv("INSTA360_MNN_OPENCL_MEMORY");
        if (memory != nullptr && std::strcmp(memory, "auto") != 0) {
            if (std::strcmp(memory, "image") == 0) config.numThread |= MNN_GPU_MEMORY_IMAGE;
            else if (std::strcmp(memory, "buffer") == 0) config.numThread |= MNN_GPU_MEMORY_BUFFER;
            else {
                g_lastError = "OpenCL memory must be auto, image or buffer.";
                return nullptr;
            }
        }
        runtime->requestedGpuMode = config.numThread;
    }
    runtime->backendConfig.precision = static_cast<MNN::BackendConfig::PrecisionMode>(precision);
    runtime->deviceContext.platformId = platformId;
    if (backend == MNN_FORWARD_OPENCL) runtime->backendConfig.sharedContext = &runtime->deviceContext;
    config.backendConfig = &runtime->backendConfig;
    if (backend == MNN_FORWARD_OPENCL) {
        // Check the requested runtime before Session schedules a pipeline. Some
        // MNN builds otherwise dereference an absent runtime after GPU init fails.
        auto runtimes = MNN::Interpreter::createRuntime({config});
        auto requested = runtimes.first.find(MNN_FORWARD_OPENCL);
        if (requested == runtimes.first.end() || requested->second == nullptr) {
            g_lastError = "OpenCL runtime could not initialize; no GPU comparison was performed.";
            return nullptr;
        }
        // A CPU pipeline may be scheduled for unsupported GPU operations. Keep
        // the fallback addressable by type as well as RuntimeInfo::second.
        runtimes.first.emplace(MNN_FORWARD_CPU, runtimes.second);
        runtime->session = runtime->interpreter->createSession(config, runtimes);
    } else {
        runtime->session = runtime->interpreter->createSession(config);
    }
    if (runtime->session == nullptr) {
        g_lastError = "MNN could not create the requested session.";
        return nullptr;
    }
    bool hasBackends = runtime->interpreter->getSessionInfo(runtime->session,
        MNN::Interpreter::BACKENDS, runtime->executionBackends);
    if (backend == MNN_FORWARD_OPENCL && (!hasBackends ||
        (runtime->executionBackends[0] != MNN_FORWARD_OPENCL && runtime->executionBackends[1] != MNN_FORWARD_OPENCL))) {
        g_lastError = "Requested OpenCL session fell back to CPU (reported backends: " +
            std::to_string(runtime->executionBackends[0]) + ", " +
            std::to_string(runtime->executionBackends[1]) + ").";
        return nullptr;
    }

    return runtime.release();
}

INSTA360_EXPORT void* __cdecl insta360_mnn_create_model(const void* data, size_t size, int threadCount) {
    return insta360_mnn_create_model_configured(data, size, threadCount, MNN_FORWARD_CPU, 0, 0);
}

INSTA360_EXPORT void __cdecl insta360_mnn_destroy_model(void* handle) {
    delete static_cast<ModelRuntime*>(handle);
}

INSTA360_EXPORT size_t __cdecl insta360_mnn_get_last_error(
    void* handle,
    char* output,
    size_t outputCapacity) {
    const auto* runtime = static_cast<ModelRuntime*>(handle);
    return CopyString(runtime != nullptr ? runtime->lastError : g_lastError, output, outputCapacity);
}

INSTA360_EXPORT size_t __cdecl insta360_mnn_describe_model(
    void* handle,
    char* output,
    size_t outputCapacity) {
    auto* runtime = static_cast<ModelRuntime*>(handle);
    if (runtime == nullptr || runtime->interpreter == nullptr || runtime->session == nullptr) {
        return CopyString(R"({"ok":false,"error":"Invalid model handle."})", output, outputCapacity);
    }

    const auto inputs = runtime->interpreter->getSessionInputAll(runtime->session);
    const auto outputs = runtime->interpreter->getSessionOutputAll(runtime->session);
    std::ostringstream result;
    result << R"({"ok":true,"inputs":)";
    AppendTensorMap(result, inputs);
    result << R"(,"outputs":)";
    AppendTensorMap(result, outputs);
    result << R"(,"requestedBackend":)" << runtime->requestedBackend;
    result << R"(,"requestedGpuMode":)" << runtime->requestedGpuMode;
    result << R"(,"requestedPrecision":)" << runtime->requestedPrecision;
    result << R"(,"executionBackends":[)";
    bool firstBackend = true;
    for (int backend : runtime->executionBackends) {
        if (backend < 0) continue;
        if (!firstBackend) result << ',';
        result << backend;
        firstBackend = false;
    }
    result << ']';
    result << '}';
    return CopyString(result.str(), output, outputCapacity);
}

INSTA360_EXPORT int __cdecl insta360_mnn_resize_input(
    void* handle, const char* inputName, const int* dimensions, size_t dimensionCount) {
    auto* runtime = static_cast<ModelRuntime*>(handle);
    if (runtime == nullptr || dimensions == nullptr || dimensionCount == 0 || dimensionCount > 16) {
        g_lastError = "Invalid model handle or input dimensions.";
        return -1;
    }
    auto* tensor = runtime->interpreter->getSessionInput(runtime->session, inputName);
    if (tensor == nullptr) { runtime->lastError = "Input tensor was not found."; return -2; }
    int64_t count = 1;
    for (size_t i = 0; i < dimensionCount; ++i) {
        if (dimensions[i] <= 0 || count > INT32_MAX / dimensions[i]) {
            runtime->lastError = "Input dimensions must be positive and fit MNN tensor storage.";
            return -3;
        }
        count *= dimensions[i];
    }
    runtime->interpreter->resizeTensor(tensor, std::vector<int>(dimensions, dimensions + dimensionCount));
    runtime->interpreter->resizeSession(runtime->session);
    runtime->lastError.clear();
    return 0;
}

INSTA360_EXPORT int __cdecl insta360_mnn_set_input_float(
    void* handle,
    const char* inputName,
    const float* values,
    size_t valueCount) {
    auto* runtime = static_cast<ModelRuntime*>(handle);
    if (runtime == nullptr || values == nullptr) {
        g_lastError = "Invalid model handle or input buffer.";
        return -1;
    }

    MNN::Tensor* tensor = runtime->interpreter->getSessionInput(runtime->session, inputName);
    if (tensor == nullptr) {
        runtime->lastError = "Input tensor was not found.";
        return -2;
    }
    const auto type = tensor->getType();
    if (type.code != halide_type_float || type.bits != 32 || type.lanes != 1) {
        runtime->lastError = "Only float32 input tensors are currently supported.";
        return -3;
    }
    const size_t logicalElementCount = LogicalElementCount(tensor);
    if (logicalElementCount != valueCount) {
        std::ostringstream error;
        error << "Input element count mismatch: expected " << logicalElementCount
              << ", received " << valueCount << '.';
        runtime->lastError = error.str();
        return -4;
    }

    MNN::Tensor host(tensor, MNN::Tensor::CAFFE);
    std::memcpy(host.host<float>(), values, valueCount * sizeof(float));
    tensor->copyFromHostTensor(&host);
    runtime->lastError.clear();
    return 0;
}

INSTA360_EXPORT int __cdecl insta360_mnn_run(void* handle) {
    auto* runtime = static_cast<ModelRuntime*>(handle);
    if (runtime == nullptr) {
        g_lastError = "Invalid model handle.";
        return -1;
    }

    const int result = runtime->interpreter->runSession(runtime->session);
    if (result != 0) {
        runtime->lastError = "MNN failed to run the session with status " + std::to_string(result) + '.';
        return result;
    }
    runtime->lastError.clear();
    return 0;
}

INSTA360_EXPORT int64_t __cdecl insta360_mnn_get_output_float_count(
    void* handle,
    const char* outputName) {
    auto* runtime = static_cast<ModelRuntime*>(handle);
    if (runtime == nullptr) {
        g_lastError = "Invalid model handle.";
        return -1;
    }

    MNN::Tensor* tensor = runtime->interpreter->getSessionOutput(runtime->session, outputName);
    if (tensor == nullptr) {
        runtime->lastError = "Output tensor was not found.";
        return -2;
    }
    const auto type = tensor->getType();
    if (type.code != halide_type_float || type.bits != 32 || type.lanes != 1) {
        runtime->lastError = "Only float32 output tensors are currently supported.";
        return -3;
    }
    return static_cast<int64_t>(LogicalElementCount(tensor));
}

INSTA360_EXPORT int __cdecl insta360_mnn_copy_output_float(
    void* handle,
    const char* outputName,
    float* values,
    size_t valueCapacity) {
    auto* runtime = static_cast<ModelRuntime*>(handle);
    if (runtime == nullptr || values == nullptr) {
        g_lastError = "Invalid model handle or output buffer.";
        return -1;
    }

    MNN::Tensor* tensor = runtime->interpreter->getSessionOutput(runtime->session, outputName);
    if (tensor == nullptr) {
        runtime->lastError = "Output tensor was not found.";
        return -2;
    }
    const auto type = tensor->getType();
    if (type.code != halide_type_float || type.bits != 32 || type.lanes != 1) {
        runtime->lastError = "Only float32 output tensors are currently supported.";
        return -3;
    }

    const size_t elementCount = LogicalElementCount(tensor);
    if (valueCapacity < elementCount) {
        runtime->lastError = "Output buffer is too small.";
        return -4;
    }

    MNN::Tensor host(tensor, MNN::Tensor::CAFFE);
    tensor->copyToHostTensor(&host);
    std::memcpy(values, host.host<float>(), elementCount * sizeof(float));
    runtime->lastError.clear();
    return 0;
}

