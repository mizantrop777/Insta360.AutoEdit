#pragma once

#include <cstddef>
#include <cstdint>

#if defined(_WIN32) && !defined(INSTA360_MEDIA_BRIDGE_STATIC)
#if defined(INSTA360_MEDIA_BRIDGE_EXPORTS)
#define INSTA360_MEDIA_API __declspec(dllexport)
#else
#define INSTA360_MEDIA_API __declspec(dllimport)
#endif
#else
#define INSTA360_MEDIA_API
#endif

extern "C" {

struct Insta360MediaInfo final {
    std::int64_t duration_us;
    std::int32_t width;
    std::int32_t height;
    double frame_rate;
    std::int32_t has_audio;
    std::int32_t rotation_degrees;
};

struct Insta360VideoTrackTiming final {
    std::int64_t start_us;
    std::int64_t duration_us;
    std::int64_t frame_count;
    std::int32_t rate_numerator;
    std::int32_t rate_denominator;
};

// Decode/resample music to mono signed PCM16, preserving original ReadWave input.
INSTA360_MEDIA_API void* insta360_audio_decode_mono_s16(const char* utf8_path, std::int32_t sample_rate);
INSTA360_MEDIA_API void* insta360_audio_decode_mono_s16_repeated(const char* utf8_path, std::int32_t sample_rate, std::int64_t sample_count);
INSTA360_MEDIA_API std::int64_t insta360_audio_sample_count(void* handle);
INSTA360_MEDIA_API int insta360_audio_copy_s16(void* handle, std::int16_t* output, std::size_t count);
INSTA360_MEDIA_API void insta360_audio_close(void* handle);

INSTA360_MEDIA_API void* insta360_media_open(const char* utf8_path);
INSTA360_MEDIA_API void insta360_media_close(void* handle);
INSTA360_MEDIA_API int insta360_media_get_info(void* handle, Insta360MediaInfo* output);
// Video-track timing is separate from the container/audio duration above.
INSTA360_MEDIA_API int insta360_media_get_video_track_timing(void* handle, Insta360VideoTrackTiming* output);

// Decodes the first frame at or after target_us. Calls with increasing timestamps
// reuse decoder state instead of seeking for every AI sample.
INSTA360_MEDIA_API int insta360_media_read_rgb24(
    void* handle,
    std::int64_t target_us,
    std::int32_t output_width,
    std::int32_t output_height,
    std::uint8_t* output,
    std::size_t output_size);

// Uses the HighlightFullTsmPreprocess spatial path: center-crop the decoded
// frame to a square first, then resize it with bilinear filtering.
INSTA360_MEDIA_API int insta360_media_read_rgb24_center_crop(
    void* handle,
    std::int64_t target_us,
    std::int32_t output_width,
    std::int32_t output_height,
    std::uint8_t* output,
    std::size_t output_size);

// Preserves the source aspect ratio and fills unused output pixels with black.
INSTA360_MEDIA_API int insta360_media_read_rgb24_fit(
    void* handle,
    std::int64_t target_us,
    std::int32_t output_width,
    std::int32_t output_height,
    std::uint8_t* output,
    std::size_t output_size);

INSTA360_MEDIA_API std::size_t insta360_media_get_last_error(
    void* handle,
    char* output,
    std::size_t output_capacity);

// In-process MP4 encoder. The bridge owns all libav* state; callers only
// provide packed RGB24 frames in presentation order.
INSTA360_MEDIA_API void* insta360_video_writer_open(
    const char* utf8_path,
    std::int32_t width,
    std::int32_t height,
    std::int32_t frame_rate,
    std::int64_t bit_rate);

INSTA360_MEDIA_API int insta360_video_writer_write_rgb24(
    void* handle,
    const std::uint8_t* rgb24,
    std::size_t input_size);

INSTA360_MEDIA_API int insta360_video_writer_finish(void* handle);
INSTA360_MEDIA_API void insta360_video_writer_close(void* handle);

INSTA360_MEDIA_API std::size_t insta360_video_writer_get_last_error(
    void* handle,
    char* output,
    std::size_t output_capacity);

INSTA360_MEDIA_API int insta360_media_mux_bgm(const char* video_path, const char* music_path, const char* output_path, double start_seconds, double duration_seconds, float gain);

// Preserve the intro's own audio, then start the selected BGM after its video duration.
INSTA360_MEDIA_API int insta360_media_mux_intro_bgm(const char* video,const char* intro,const char* music,const char* output,
    double intro_duration,double music_start,double music_duration,float intro_gain,float music_gain);

INSTA360_MEDIA_API int insta360_audio_real_fft(const float* input,std::size_t count,float* output,std::size_t output_count);

INSTA360_MEDIA_API int insta360_media_mux_selected_bgm(const char* video,const char* intro,const char* music,const char* output,
    double intro_duration,double music_start,double music_duration,double source_duration,float intro_gain,float music_gain);

}


