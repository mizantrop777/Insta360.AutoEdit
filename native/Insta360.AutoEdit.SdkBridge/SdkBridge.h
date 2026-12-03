#pragma once
#include <stdint.h>
#ifdef SDK_BRIDGE_IMPORT
#define IA_SDK_API __declspec(dllimport)
#else
#define IA_SDK_API __declspec(dllexport)
#endif
extern "C" {
// UTF-8 strings, cdecl, no C++ objects cross the ABI. Zero means success.
IA_SDK_API int ia_sdk_version(char* text, int capacity);
IA_SDK_API int ia_sdk_export_frame(const char* front, const char* back,
    const char* output_directory, int width, int height, uint64_t frame_index,
    int accessory, int flow_state, const char* models_directory, int timeout_ms, char* error, int error_capacity);
IA_SDK_API int ia_sdk_export_frames(const char* front, const char* back,
    const char* output_directory, int width, int height, const uint64_t* frame_indices, int frame_count,
    int accessory, int flow_state, const char* models_directory, int timeout_ms, char* error, int error_capacity);
IA_SDK_API int ia_sdk_export_file_frames(const char* source,
    const char* output_directory, int width, int height, const uint64_t* frame_indices, int frame_count,
    int accessory, int flow_state, const char* models_directory, int timeout_ms, char* error, int error_capacity);
// Mobile APEI dynamic stitching. Null/empty back selects the single LRV input.
IA_SDK_API int ia_sdk_export_apei_frames(const char* source, const char* back,
    const char* output_directory, int width, int height, const uint64_t* frame_indices, int frame_count,
    int accessory, int flow_state, const char* models_directory, int timeout_ms, char* error, int error_capacity);
IA_SDK_API int ia_sdk_export_accepted_frames(const char* front, const char* back,
    const char* output_directory, int width, int height, const uint64_t* frame_indices, int frame_count,
    int accessory, int flow_state, const char* models_directory, int timeout_ms, char* error, int error_capacity);
IA_SDK_API int ia_sdk_export_accepted_lrv_frames(const char* front, const char* back,
    const char* output_directory, int width, int height, const uint64_t* frame_indices, int frame_count,
    int accessory, int flow_state, const char* models_directory, int timeout_ms, char* error, int error_capacity);
IA_SDK_API int ia_sdk_export_accepted_colorplus_frames(const char* front, const char* back,
    const char* output_directory, int width, int height, const uint64_t* frame_indices, int frame_count,
    int accessory, int flow_state, const char* models_directory, int timeout_ms, char* error, int error_capacity);
IA_SDK_API int ia_sdk_export_forward_motion(const char* front,const char* back,const char* output_directory,
    const uint64_t* indices,int count,int rounded_fps,int accessory,const char* models_directory,
    int timeout_ms,char* error,int error_capacity);
IA_SDK_API int ia_sdk_export_forward_lrv_motion(const char* front,const char* back,const char* output_directory,
    const uint64_t* indices,int count,int rounded_fps,int accessory,const char* models_directory,
    int timeout_ms,char* error,int error_capacity);
IA_SDK_API int ia_sdk_export_forward_imu_state(const char* front,const char* back,const char* output_directory,
    int accessory,const char* models_directory,int timeout_ms,char* error,int error_capacity);
IA_SDK_API int ia_sdk_export_preview_video(const char* front, const char* back,
    const char* output, int width, int height, int accessory, const char* models,
    int timeout_ms, char* error, int error_capacity);

}
