// Research only: test the public offline file path with the phone's LRV source.
// Does not change the production dual-original bridge contract.
#include <stitcher/ins_stitcher.h>
#include <windows.h>
#include <chrono>
#include <condition_variable>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <memory>
#include <mutex>
#include <cstring>
#include <array>
#include "SdkExposureTrace.h"
#include "SdkStabilizerTrace.h"
#include "SdkOffsetControl.h"
#include "SdkPixelTrace.h"

struct Completion {
    std::mutex gate;
    std::condition_variable signal;
    bool done = false;
    int error = 0;
};

static std::string utf8(const wchar_t* value) {
    int count = WideCharToMultiByte(CP_UTF8, WC_ERR_INVALID_CHARS, value, -1, nullptr, 0, nullptr, nullptr);
    if (count == 0) throw std::runtime_error("Invalid Unicode argument");
    std::string text(count, '\0');
    WideCharToMultiByte(CP_UTF8, WC_ERR_INVALID_CHARS, value, -1, text.data(), count, nullptr, nullptr);
    text.pop_back();
    return text;
}
int wmain(int argc, wchar_t** argv) {
    try {
        if (argc == 2 && std::wstring(argv[1]) == L"--inspect-stab-config") {
            // Research only, tied to the saved SDK binary. Execute its leaf
            // config builder in our process; do not patch the SDK or production.
            ins::InitEnv();
            ins::VideoStitcher stitcher;
            auto base = reinterpret_cast<uintptr_t>(GetModuleHandleW(L"MediaSDK.dll"));
            if (!base) throw std::runtime_error("MediaSDK module not loaded");
            const unsigned char signature[] = {0x48,0x89,0x4c,0x24,0x08,0x48,0x83,0xec,0x18,0x45,0x33,0xc0};
            auto builder = reinterpret_cast<void*(__fastcall*)(void*, const void*)>(base + 0x2f5bce0);
            if (std::memcmp(reinterpret_cast<void*>(builder), signature, sizeof(signature)))
                throw std::runtime_error("Unexpected SDK stabilization config builder");
            void* implementation = nullptr;
            std::memcpy(&implementation, &stitcher, sizeof(implementation));
            auto flags = static_cast<unsigned char*>(implementation);
            std::cout << "{\"defaultFlowState\":" << unsigned(flags[0xe0])
                << ",\"defaultDirectionLock\":" << unsigned(flags[0xe1]) << ",\"controls\":[";
            for (unsigned flow = 0; flow < 2; ++flow) for (unsigned lock = 0; lock < 2; ++lock) {
                alignas(16) std::array<unsigned char, 256> config{};
                const unsigned char input[] = {static_cast<unsigned char>(flow), static_cast<unsigned char>(lock)};
                builder(config.data(), input);
                int type;
                std::memcpy(&type, config.data()+0x78, sizeof(type));
                if (flow || lock) std::cout << ',';
                std::cout << "{\"flow\":" << flow << ",\"directionLock\":" << lock
                    << ",\"stabType\":" << type << ",\"hasStabType\":" << unsigned(config[0x7c])
                    << ",\"openGL\":" << unsigned(config[0x92])
                    << ",\"hasOpenGL\":" << unsigned(config[0x93]) << '}';
            }
            std::cout << "]}\n";
            return 0;
        }
        if (argc == 2 && std::wstring(argv[1]) == L"--inspect-stab-setter") {
            // Research only. The exported SDK setter dispatches through pimpl
            // vtable+0xA8; record the actually constructed implementation.
            ins::InitEnv();
            ins::VideoStitcher stitcher;
            void* implementation = nullptr;
            void** vtable = nullptr;
            std::memcpy(&implementation, &stitcher, sizeof(implementation));
            std::memcpy(&vtable, implementation, sizeof(vtable));
            auto base = reinterpret_cast<uintptr_t>(GetModuleHandleW(L"MediaSDK.dll"));
            if (!base) throw std::runtime_error("MediaSDK module not loaded");
            std::cout << "{\"setterRva\":" << (reinterpret_cast<uintptr_t>(vtable[0xA8 / sizeof(void*)])-base)
                << ",\"vtableRva\":" << (reinterpret_cast<uintptr_t>(vtable)-base) << "}\n";
            return 0;
        }
        if (argc < 4 || argc > 6) { std::cerr << "Usage: input.lrv output-dir frame-indices.txt [cpu|cuda] [stab-data-output]\n"; return 2; }
        const std::wstring backend = argc >= 5 ? argv[4] : L"cpu";
        if (backend != L"cpu" && backend != L"cuda") throw std::runtime_error("Expected cpu or cuda");
        const bool cuda = backend == L"cuda";
        std::ifstream manifest{std::filesystem::path(argv[3])};
        if (!manifest) throw std::runtime_error("Missing frame manifest");
        std::vector<uint64_t> frames;
        std::string line;
        while (std::getline(manifest, line)) {
            if (frames.size() >= 128 || line.empty() || line.find_first_not_of("0123456789") != std::string::npos)
                throw std::runtime_error("Invalid manifest");
            auto index = std::stoull(line);
            if (!frames.empty() && frames.back() >= index) throw std::runtime_error("Unordered manifest");
            frames.push_back(index);
        }
        if (frames.empty()) throw std::runtime_error("Empty manifest");
        std::filesystem::create_directories(argv[2]);
        ins::InitEnv();
        ins::SetLogLevel(_wgetenv(L"INSTA360_SDK_VERBOSE") ? ins::InsLogLevel::INFO : ins::InsLogLevel::WARNING);
        const wchar_t* models = _wgetenv(L"INSTA360_MEDIASDK_MODELS");
        if (!models) throw std::runtime_error("Missing INSTA360_MEDIASDK_MODELS");
        ins::SetModelFileRootDir(utf8(models));
        SdkExposureTrace exposure_trace;
        SdkStabilizerTrace stabilizer_trace;
        SdkOffsetControl offset_control;
        SdkPixelTrace pixel_trace;
        auto completion = std::make_shared<Completion>();
        ins::VideoStitcher stitcher;
        std::vector<std::string> inputs{utf8(argv[1])};
        // Original X3 recordings have two files; LRV contains both lenses.
        if (const wchar_t* second = _wgetenv(L"INSTA360_SDK_SECOND_INPUT")) {
            if (!std::filesystem::is_regular_file(second))
                throw std::runtime_error("Missing second input file");
            inputs.push_back(utf8(second));
        }
        stitcher.SetInputPath(inputs);
        stitcher.SetImageSequenceInfo(utf8(argv[2]), ins::IMAGE_TYPE::PNG);
        stitcher.SetExportFrameSequence(frames);
        // Original primary render size. OpenCV resize896x448 is a separate stage.
        int output_width = 1280;
        if (const wchar_t* requested = _wgetenv(L"INSTA360_SDK_CONTROL_WIDTH")) {
            output_width = std::stoi(requested);
            if (output_width < 1280 || output_width > 5760 || output_width % 2)
                throw std::runtime_error("Invalid research output width");
        }
        stitcher.SetOutputSize(output_width, output_width / 2);
        ins::STITCH_TYPE stitch_type=ins::STITCH_TYPE::TEMPLATE;
        if(const wchar_t* requested=_wgetenv(L"INSTA360_SDK_STITCH_CONTROL")) {
            const std::wstring mode=requested;
            if(mode==L"template") stitch_type=ins::STITCH_TYPE::TEMPLATE;
            else if(mode==L"optflow") stitch_type=ins::STITCH_TYPE::OPTFLOW;
            else if(mode==L"dynamic") stitch_type=ins::STITCH_TYPE::DYNAMICSTITCH;
            else if(mode==L"aiflow") stitch_type=ins::STITCH_TYPE::AIFLOW;
            else throw std::runtime_error("Unsupported research stitch mode");
        }
        stitcher.SetStitchType(stitch_type);
        int accessory = -1;
        if (const wchar_t* requested = _wgetenv(L"INSTA360_SDK_CONTROL_ACCESSORY")) {
            accessory = std::stoi(requested);
            if (accessory < -1 || accessory > 20)
                throw std::runtime_error("Invalid research accessory");
        }
        stitcher.SetCameraAccessoryType(static_cast<ins::CameraAccessoryType>(accessory));
        stitcher.EnableFlowState(true);
        if (argc == 6) stitcher.SetStabDataOutputPath(utf8(argv[5]));
        stitcher.EnableCuda(cuda);
        bool software_decode = false;
        if (const wchar_t* requested = _wgetenv(L"INSTA360_SDK_CONTROL_DECODE")) {
            const std::wstring mode(requested);
            if (mode != L"software" && mode != L"hardware")
                throw std::runtime_error("Invalid research decoder mode");
            software_decode = mode == L"software";
        }
        stitcher.SetSoftwareCodecUsage(true, software_decode);
        bool auto_image_accel = false;
        if (const wchar_t* requested = _wgetenv(L"INSTA360_SDK_CONTROL_IMAGE_ACCEL")) {
            const std::wstring mode(requested);
            if (mode != L"cpu" && mode != L"auto")
                throw std::runtime_error("Invalid research image acceleration mode");
            auto_image_accel = mode == L"auto";
        }
        stitcher.SetImageProcessingAccelType(auto_image_accel ? ins::ImageProcessingAccel::kAuto : ins::ImageProcessingAccel::kCPU);
        stitcher.SetStitchProgressCallback([completion](int progress, int code) {
            std::lock_guard<std::mutex> lock(completion->gate);
            if (code != 0 || progress >= 100) {
                completion->error = code; completion->done = true; completion->signal.notify_all();
            }
        });
        stitcher.SetStitchStateCallback([completion](int code, const char* message) {
            if (!code) return;
            std::lock_guard<std::mutex> lock(completion->gate);
            std::cerr << "SDK error " << code << ": " << (message ? message : "") << '\n';
            completion->error = code; completion->done = true; completion->signal.notify_all();
        });
        auto start = std::chrono::steady_clock::now();
        stitcher.StartStitch();
        std::unique_lock<std::mutex> lock(completion->gate);
        bool finished = completion->signal.wait_for(lock, std::chrono::seconds(120),
            [&] { return completion->done; });
        int result = finished ? completion->error : -2;
        lock.unlock();
        if (result) stitcher.CancelStitch();
        if (!result) for (auto index : frames)
            if (!std::filesystem::is_regular_file(std::filesystem::path(argv[2]) / (std::to_wstring(index) + L".png")))
                throw std::runtime_error("SDK reported success without all requested images");
        std::cout << "requested_cuda=" << cuda << " stitch_type=" << static_cast<int>(stitch_type) << " primary=" << output_width << 'x' << output_width / 2 << " result=" << result << " frames=" << frames.size() << " elapsed_ms="
            << std::chrono::duration_cast<std::chrono::milliseconds>(std::chrono::steady_clock::now()-start).count() << '\n';
        return result == 0 ? 0 : 1;
    } catch (const std::exception& e) { std::cerr << e.what() << '\n'; return 2; }
}
