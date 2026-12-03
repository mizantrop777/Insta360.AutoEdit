#include "SdkBridge.h"

#include <stitcher/ins_stitcher.h>
#include "SdkMobileApeiContract.h"
#include "MobileAcceptedGpuContract.h"
#include "ExportFrameImageTransport.h"
#include "SdkMotionMetadata.h"
#include <chrono>
#include <condition_variable>
#include <cstring>
#include <filesystem>
#include <mutex>
#include <stdexcept>
#include <fstream>
#include <iomanip>
#include <iostream>
#include <cctype>

namespace {
void write_text(char* target, int capacity, const std::string& text) {
    if (target && capacity > 0) {
        auto size = (std::min)(text.size(), static_cast<size_t>(capacity - 1));
        std::memcpy(target, text.data(), size);
        target[size] = 0;
    }
}
struct Completion {
    std::mutex mutex;
    std::condition_variable signal;
    bool done = false;
    int error = 0;
    int progress = -1;
    std::string message;
};
std::once_flag initialized;
// SDK global environment/feature settings are process-wide.
std::mutex sdk_gate;
}

int ia_sdk_version(char* text, int capacity) {
    try { write_text(text, capacity, ins::GetVersion()); return 0; }
    catch (const std::exception& e) { write_text(text, capacity, e.what()); return -1; }
    catch (...) { write_text(text, capacity, "Unknown SDK exception"); return -1; }
}

static int export_frames(const std::vector<std::string>& inputs, const char* output_directory,
    int width, int height, const uint64_t* frame_indices, int frame_count, int accessory, int flow_state,
    const char* models_directory, int timeout_ms, char* error, int error_capacity,
    ins::STITCH_TYPE stitch_type = ins::STITCH_TYPE::TEMPLATE, bool mobile_apei = false, bool accepted_recipe = false, const uint64_t* motion_indices = nullptr, int motion_count = 0, int motion_fps = 0, bool capture_ahrs = false, bool color_plus = false) {
    try {
        if (inputs.empty() || inputs.size() > 2 || inputs[0].empty() ||
            (inputs.size() == 2 && inputs[1].empty()) || !output_directory ||
            width < 2 || height < 1 || static_cast<int64_t>(width) != 2LL * height || timeout_ms <= 0 ||
            accessory < -1 || accessory > 20 || (flow_state != 0 && flow_state != 1) ||
            !frame_indices || frame_count < 1 || frame_count > 128)
            throw std::invalid_argument("Invalid SDK frame export arguments");
        std::vector<uint64_t> frames(frame_indices, frame_indices + frame_count);
        for (size_t i = 1; i < frames.size(); i++)
            if (frames[i] <= frames[i-1]) throw std::invalid_argument("Frame indices must be strictly increasing");
        std::lock_guard<std::mutex> sdk_lock(sdk_gate);
        std::call_once(initialized, [] { ins::InitEnv(); ins::SetLogLevel(ins::InsLogLevel::WARNING); });
        if (models_directory && *models_directory) ins::SetModelFileRootDir(models_directory);
        if (accessory == -1) {
            if (!models_directory || !*models_directory) throw std::invalid_argument("Accessory auto-detection requires SDK models");
            for (const char* model : {"d1f3e452.xml", "0db3a7a0.xml", "79e7d25b.xml"}) {
                if (!std::filesystem::is_regular_file(std::filesystem::u8path(models_directory) / "cameraaccessory" / model))
                    throw std::invalid_argument("SDK accessory classification model is missing");
            }
        }
        if (mobile_apei && !accepted_recipe && (width != 1280 || height != 640))
            throw std::invalid_argument("Mobile APEI primary render must be 1280x640");
        if(accepted_recipe&&(width<1280||width>8192||width%8!=0||height*2!=width))
            throw std::invalid_argument("Invalid export/accepted panorama dimensions");
        MobileApeiSdkContract mobile_contract(mobile_apei,width,height);
        MobileAcceptedGpuContract accepted_contract(accepted_recipe,width,height,inputs.size()==1);
        ExportFrameImageTransport image_transport(accepted_recipe&&width>1280&&inputs.size()==2&&!motion_indices,width,height);
        std::unique_ptr<SdkMotionMetadata> motion;
        if(motion_indices) motion=std::make_unique<SdkMotionMetadata>(motion_indices,motion_count,motion_fps,capture_ahrs);
        auto completion = std::make_shared<Completion>();
        ins::VideoStitcher stitcher;
        stitcher.SetInputPath(inputs);
        if(color_plus){
            if(!models_directory || !std::filesystem::is_regular_file(std::filesystem::u8path(models_directory)/"colorplus_model.ins"))
                throw std::invalid_argument("Official SDK ColorPlus model is missing");
            stitcher.EnableColorPlus(true,1.0f);
        }
        stitcher.SetImageSequenceInfo(output_directory, ins::IMAGE_TYPE::PNG);
        stitcher.SetExportFrameSequence(frames);
        stitcher.SetOutputSize(width, height);
        // Mobile X3 output defaults to AI flow with ImageFusion. Keep the
        // frozen 1280 AI-analysis recipe separate from high-resolution output.
        bool output_stitching=accepted_recipe&&width>1280&&inputs.size()==2&&!motion_indices;
        if(output_stitching){stitch_type=ins::STITCH_TYPE::AIFLOW;stitcher.EnableStitchFusion(true);}
        stitcher.SetStitchType(stitch_type);
        stitcher.SetCameraAccessoryType(static_cast<ins::CameraAccessoryType>(accessory));
        stitcher.EnableFlowState(flow_state != 0);
        stitcher.EnableCuda(false);
        // The forced software decoder corrupts intermediate 011 frames (bent
        // pole/block artefacts). The hardware path removes that defect; retain
        // software PNG encoding while letting SDK select the decoder.
        stitcher.SetSoftwareCodecUsage(true, false);
        stitcher.SetImageProcessingAccelType(accepted_recipe ? ins::ImageProcessingAccel::kAuto : ins::ImageProcessingAccel::kCPU);
        stitcher.SetStitchProgressCallback([completion](int progress, int error_code) {
            std::lock_guard<std::mutex> lock(completion->mutex);
            if (error_code != 0 || progress >= 100) {
                completion->error = error_code;
                completion->done = true;
                completion->signal.notify_all();
            }
        });
        stitcher.SetStitchStateCallback([completion](int code, const char* message) {
            if (code == 0) return;
            std::lock_guard<std::mutex> lock(completion->mutex);
            completion->error = code;
            completion->message = message ? message : "SDK error";
            completion->done = true;
            completion->signal.notify_all();
        });
        stitcher.StartStitch();
        std::unique_lock<std::mutex> lock(completion->mutex);
        bool finished = completion->signal.wait_for(lock, std::chrono::milliseconds(timeout_ms),
            [&] { return completion->done; });
        int result = finished ? completion->error : -2;
        std::string message = finished ? completion->message : "SDK frame export timed out";
        lock.unlock();
        if (result != 0) stitcher.CancelStitch();
        if (result == 0 && mobile_apei) mobile_contract.verify_frames(frames.size());
        if (result == 0 && accepted_recipe) {accepted_contract.verify(frames.size());accepted_contract.write_provenance(output_directory);}
        if(result==0&&output_stitching){
            auto status=stitcher.GetFeatureStatusMap();
            auto active=[&](const char*name){auto found=status.find(name);return found!=status.end()&&found->second==1;};
            if(!active("ai_stitch")||!active("stitch_fusion"))throw std::runtime_error("SDK did not confirm AI stitching and ImageFusion");
            std::ofstream receipt(std::filesystem::u8path(output_directory)/"stitching.json");
            receipt<<"{\"profileId\":\"x3-output-aiflow-fusion-v1\",\"aiStitch\":true,\"imageFusion\":true,\"renderWidth\":"<<width<<",\"renderHeight\":"<<height<<",\"completedFrameCount\":"<<frames.size()<<"}";
            if(!receipt)throw std::runtime_error("Could not write output stitching receipt");
        }
        if(result==0)image_transport.complete(output_directory,frames);
        if(result==0 && motion) motion->write(output_directory);
        if(result==0 && color_plus){
            auto status=stitcher.GetFeatureStatusMap();bool on=false;
            for(const auto&entry:status){
                std::string normalized;for(unsigned char c:entry.first)if(std::isalnum(c))normalized+=static_cast<char>(std::tolower(c));
                std::cerr<<"SDK feature "<<entry.first<<"="<<entry.second<<std::endl;
                if(normalized.find("colorplus")!=std::string::npos && entry.second==1)on=true;
            }
            std::ofstream receipt(std::filesystem::u8path(output_directory)/"colorplus.json");
            receipt<<"{\"enabled\":true,\"strength\":1.0,\"verifiedOn\":"<<(on?"true":"false")<<",\"features\":{";
            bool first=true;for(const auto&entry:status){if(!first)receipt<<",";first=false;receipt<<std::quoted(entry.first)<<":"<<entry.second;}receipt<<"}}";
            if(!receipt)throw std::runtime_error("Could not write ColorPlus runtime receipt");
            if(!on)throw std::runtime_error("SDK did not confirm ColorPlus active");
        }
        write_text(error, error_capacity, message);
        return result;
    }
    catch (const std::exception& e) { write_text(error, error_capacity, e.what()); return -1; }
    catch (...) { write_text(error, error_capacity, "Unknown SDK exception"); return -1; }
}

int ia_sdk_export_frames(const char* front, const char* back, const char* output_directory,
    int width, int height, const uint64_t* frame_indices, int frame_count, int accessory, int flow_state,
    const char* models_directory, int timeout_ms, char* error, int error_capacity) {
    return export_frames({front ? front : "", back ? back : ""}, output_directory, width, height,
        frame_indices, frame_count, accessory, flow_state, models_directory, timeout_ms, error, error_capacity);
}

int ia_sdk_export_file_frames(const char* source, const char* output_directory,
    int width, int height, const uint64_t* frame_indices, int frame_count, int accessory, int flow_state,
    const char* models_directory, int timeout_ms, char* error, int error_capacity) {
    return export_frames({source ? source : ""}, output_directory, width, height,
        frame_indices, frame_count, accessory, flow_state, models_directory, timeout_ms, error, error_capacity);
}

int ia_sdk_export_apei_frames(const char* source, const char* back, const char* output_directory,
    int width, int height, const uint64_t* frame_indices, int frame_count, int accessory, int flow_state,
    const char* models_directory, int timeout_ms, char* error, int error_capacity) {
    std::vector<std::string> inputs{source ? source : ""};
    if (back && *back) inputs.emplace_back(back);
    // Android APEI RenderUsage1 explicitly sets VIDEO2/OpticalFlow0.
    // Original SDK policy maps DYNAMICSTITCH to exactly that pair; TEMPLATE maps to3.
    return export_frames(inputs, output_directory, width, height, frame_indices, frame_count,
        accessory, flow_state, models_directory, timeout_ms, error, error_capacity,
        ins::STITCH_TYPE::DYNAMICSTITCH, true);
}

int ia_sdk_export_frame(const char* front, const char* back, const char* output_directory,
    int width, int height, uint64_t frame_index, int accessory, int flow_state,
    const char* models_directory, int timeout_ms, char* error, int error_capacity) {
    return ia_sdk_export_frames(front, back, output_directory, width, height, &frame_index, 1,
        accessory, flow_state, models_directory, timeout_ms, error, error_capacity);
}

int ia_sdk_export_accepted_frames(const char* front, const char* back, const char* output_directory,
    int width, int height, const uint64_t* frame_indices, int frame_count, int accessory, int flow_state,
    const char* models_directory, int timeout_ms, char* error, int error_capacity) {
    if (!front || !*front || !back || !*back || flow_state != 1) {write_text(error,error_capacity,"Accepted recipe requires both originals and FlowState");return -1;}
    return export_frames({front,back},output_directory,width,height,frame_indices,frame_count,accessory,flow_state,
        models_directory,timeout_ms,error,error_capacity,ins::STITCH_TYPE::DYNAMICSTITCH,true,true);
}

int ia_sdk_export_accepted_lrv_frames(const char* source,const char* back,const char* output_directory,
    int width,int height,const uint64_t* frame_indices,int frame_count,int accessory,int flow_state,
    const char* models_directory,int timeout_ms,char* error,int error_capacity){
    if(!source||!*source||(back&&*back)||width!=1280||height!=640||flow_state!=1){write_text(error,error_capacity,"Accepted LRV requires one source,1280x640 and FlowState");return -1;}
    return export_frames({source},output_directory,width,height,frame_indices,frame_count,accessory,flow_state,
        models_directory,timeout_ms,error,error_capacity,ins::STITCH_TYPE::DYNAMICSTITCH,true,true);
}

int ia_sdk_export_accepted_colorplus_frames(const char* front,const char* back,const char* output_directory,
    int width,int height,const uint64_t* frame_indices,int frame_count,int accessory,int flow_state,
    const char* models_directory,int timeout_ms,char* error,int error_capacity){
    if(!front||!*front||!back||!*back||flow_state!=1){write_text(error,error_capacity,"ColorPlus export requires both originals and FlowState");return -1;}
    return export_frames({front,back},output_directory,width,height,frame_indices,frame_count,accessory,flow_state,
        models_directory,timeout_ms,error,error_capacity,ins::STITCH_TYPE::DYNAMICSTITCH,true,true,nullptr,0,0,false,true);
}

int ia_sdk_export_forward_motion(const char* front,const char* back,const char* output_directory,
    const uint64_t* indices,int count,int rounded_fps,int accessory,const char* models_directory,
    int timeout_ms,char* error,int error_capacity){
    if(!front||!*front||!back||!*back){write_text(error,error_capacity,"Forward motion requires both originals");return -1;}
    if(!indices||count<1||count>100000||rounded_fps<1||rounded_fps>1000){write_text(error,error_capacity,"Invalid Forward motion request");return -1;}
    uint64_t first=0;
    return export_frames({front,back},output_directory,1280,640,&first,1,accessory,1,models_directory,
        timeout_ms,error,error_capacity,ins::STITCH_TYPE::DYNAMICSTITCH,true,true,indices,count,rounded_fps);
}

int ia_sdk_export_forward_lrv_motion(const char* source,const char* back,const char* output_directory,
    const uint64_t* indices,int count,int rounded_fps,int accessory,const char* models_directory,
    int timeout_ms,char* error,int error_capacity){
    if(!source||!*source||(back&&*back)||!indices||count<1||count>100000||rounded_fps<1||rounded_fps>1000){write_text(error,error_capacity,"Invalid single-LRV Forward request");return -1;}
    uint64_t first=0;
    return export_frames({source},output_directory,1280,640,&first,1,accessory,1,models_directory,
        timeout_ms,error,error_capacity,ins::STITCH_TYPE::DYNAMICSTITCH,true,true,indices,count,rounded_fps);
}

int ia_sdk_export_forward_imu_state(const char* front,const char* back,const char* output_directory,
    int accessory,const char* models_directory,int timeout_ms,char* error,int error_capacity){
    if(!front||!*front||!back||!*back){write_text(error,error_capacity,"Forward IMU requires both originals");return -1;}
    uint64_t first=0;
    return export_frames({front,back},output_directory,1280,640,&first,1,accessory,1,models_directory,
        timeout_ms,error,error_capacity,ins::STITCH_TYPE::DYNAMICSTITCH,true,true,&first,1,30,true);
}

// Continuous source-preview export is separate from the frozen AI frame recipe.
int ia_sdk_export_preview_video(const char* front, const char* back, const char* output,
    int width, int height, int accessory, const char* models, int timeout_ms, char* error, int capacity) {
    try {
        if (!front || !*front || !output || !*output || width < 16 || height < 8 || width != 2 * height || timeout_ms <= 0)
            throw std::invalid_argument("Invalid continuous preview arguments");
        if (std::filesystem::exists(std::filesystem::u8path(output)))
            throw std::invalid_argument("Preview output already exists");
        std::lock_guard<std::mutex> gate(sdk_gate);
        std::call_once(initialized, [] { ins::InitEnv(); ins::SetLogLevel(ins::InsLogLevel::WARNING); });
        if (models && *models) ins::SetModelFileRootDir(models);
        auto done = std::make_shared<Completion>();
        ins::VideoStitcher stitcher;
        std::vector<std::string> inputs{front};
        if (back && *back) inputs.emplace_back(back);
        stitcher.SetInputPath(inputs);
        stitcher.SetOutputPath(output);
        stitcher.SetOutputSize(width, height);
        stitcher.SetOutputBitRate(12000000);
        stitcher.EnableH265Encoder(false);
        stitcher.EnableFlowState(true);
        stitcher.EnableCuda(false);
        stitcher.SetSoftwareCodecUsage(false, false);
        stitcher.SetStitchType(ins::STITCH_TYPE::DYNAMICSTITCH);
        stitcher.SetCameraAccessoryType(static_cast<ins::CameraAccessoryType>(accessory));
        stitcher.SetStitchProgressCallback([done](int progress, int code) {
            std::lock_guard<std::mutex> lock(done->mutex);
            if (done->progress != progress) { done->progress = progress; std::cout << "PREVIEW_PROGRESS " << progress << std::endl; }
            if (code || progress >= 100) {
                done->error = code; done->done = true; done->signal.notify_all();
            }
        });
        stitcher.SetStitchStateCallback([done](int code, const char* text) {
            if (!code) return;
            std::lock_guard<std::mutex> lock(done->mutex);
            done->error = code; done->message = text ? text : "SDK preview error";
            done->done = true; done->signal.notify_all();
        });
        stitcher.StartStitch();
        std::unique_lock<std::mutex> lock(done->mutex);
        bool complete = done->signal.wait_for(lock, std::chrono::milliseconds(timeout_ms), [&] { return done->done; });
        int status = complete ? done->error : -2;
        std::string message = complete ? done->message : "Continuous preview timed out";
        lock.unlock();
        if (status) stitcher.CancelStitch();
        write_text(error, capacity, message);
        return status;
    } catch (const std::exception& e) { write_text(error, capacity, e.what()); return -1; }
    catch (...) { write_text(error, capacity, "Unknown SDK preview exception"); return -1; }
}
