#include "Insta360MediaBridge.h"

#include <algorithm>
#include <cstring>
#include <limits>
#include <memory>
#include <new>
#include <string>
#include <vector>
#include <stdexcept>
#include <complex>
#include <map>
#include <cmath>
#define EIGEN_PI 3.141592653589793238462643383279502884197169399375105820974944592307816406286
#define EIGEN_UNUSED_VARIABLE(value) (void)(value)
namespace Eigen { namespace numext { using std::sin; using std::cos; } }
#include "third_party/eigen_fft/ei_kissfft_impl.h"
#undef EIGEN_PI
#undef EIGEN_UNUSED_VARIABLE

extern "C" {
#include <libavcodec/avcodec.h>
#include <libavformat/avformat.h>
#include <libavutil/avutil.h>
#include <libavutil/dict.h>
#include <libavutil/error.h>
#include <libavutil/frame.h>
#include <libavutil/imgutils.h>
#include <libavutil/mathematics.h>
#include <libavutil/opt.h>
#include <libswscale/swscale.h>
#include <libswresample/swresample.h>
}

namespace {

thread_local std::string global_error;

struct FormatContextDeleter final {
    void operator()(AVFormatContext* context) const noexcept {
        if (context != nullptr) {
            avformat_close_input(&context);
        }
    }
};

struct CodecContextDeleter final {
    void operator()(AVCodecContext* context) const noexcept {
        avcodec_free_context(&context);
    }
};

struct PacketDeleter final {
    void operator()(AVPacket* packet) const noexcept {
        av_packet_free(&packet);
    }
};

struct FrameDeleter final {
    void operator()(AVFrame* frame) const noexcept {
        av_frame_free(&frame);
    }
};

struct SwsContextDeleter final {
    void operator()(SwsContext* context) const noexcept {
        sws_freeContext(context);
    }
};

struct MediaHandle final {
    std::unique_ptr<AVFormatContext, FormatContextDeleter> format;
    std::unique_ptr<AVCodecContext, CodecContextDeleter> decoder;
    std::unique_ptr<AVPacket, PacketDeleter> packet;
    std::unique_ptr<AVFrame, FrameDeleter> frame;
    std::unique_ptr<SwsContext, SwsContextDeleter> scaler;
    AVStream* video_stream = nullptr;
    int video_stream_index = -1;
    std::int64_t last_timestamp_us = std::numeric_limits<std::int64_t>::min();
    int scaler_width = 0;
    int scaler_height = 0;
    AVPixelFormat scaler_input_format = AV_PIX_FMT_NONE;
    std::string error;
};

struct OutputFormatContextDeleter final {
    void operator()(AVFormatContext* context) const noexcept {
        if (context != nullptr) {
            if (context->pb != nullptr && (context->oformat->flags & AVFMT_NOFILE) == 0) {
                avio_closep(&context->pb);
            }
            avformat_free_context(context);
        }
    }
};

struct VideoWriterHandle final {
    std::unique_ptr<AVFormatContext, OutputFormatContextDeleter> format;
    std::unique_ptr<AVCodecContext, CodecContextDeleter> encoder;
    std::unique_ptr<AVPacket, PacketDeleter> packet;
    std::unique_ptr<AVFrame, FrameDeleter> frame;
    std::unique_ptr<SwsContext, SwsContextDeleter> scaler;
    AVStream* stream = nullptr;
    std::int64_t next_pts = 0;
    int width = 0;
    int height = 0;
    bool header_written = false;
    bool finished = false;
    std::string error;
};

std::string ffmpeg_error(const int code) {
    char buffer[AV_ERROR_MAX_STRING_SIZE]{};
    av_strerror(code, buffer, sizeof(buffer));
    return buffer;
}

int fail(MediaHandle* handle, const std::string& message) {
    if (handle != nullptr) {
        handle->error = message;
    } else {
        global_error = message;
    }
    return -1;
}

int fail(VideoWriterHandle* handle, const std::string& message) {
    if (handle != nullptr) {
        handle->error = message;
    } else {
        global_error = message;
    }
    return -1;
}

int fail(std::nullptr_t, const std::string& message) {
    global_error = message;
    return -1;
}

int drain_video_packets(VideoWriterHandle& handle) {
    while (true) {
        const int receive_result = avcodec_receive_packet(handle.encoder.get(), handle.packet.get());
        if (receive_result == AVERROR(EAGAIN) || receive_result == AVERROR_EOF) {
            return 0;
        }
        if (receive_result < 0) {
            return fail(&handle, "Video encoder failed: " + ffmpeg_error(receive_result));
        }

        av_packet_rescale_ts(
            handle.packet.get(),
            handle.encoder->time_base,
            handle.stream->time_base);
        handle.packet->stream_index = handle.stream->index;
        const int write_result = av_interleaved_write_frame(handle.format.get(), handle.packet.get());
        av_packet_unref(handle.packet.get());
        if (write_result < 0) {
            return fail(&handle, "MP4 packet write failed: " + ffmpeg_error(write_result));
        }
    }
}

bool supports_pixel_format(const AVCodec* codec, const AVPixelFormat pixel_format) {
    if (codec == nullptr || !av_codec_is_encoder(codec)) {
        return false;
    }
    if (codec->pix_fmts == nullptr) {
        return true;
    }
    for (const AVPixelFormat* current = codec->pix_fmts; *current != AV_PIX_FMT_NONE; ++current) {
        if (*current == pixel_format) {
            return true;
        }
    }
    return false;
}

const AVCodec* find_software_video_encoder() {
    constexpr const char* preferred_names[] = {"libx264", "libopenh264", "h264"};
    for (const char* name : preferred_names) {
        const AVCodec* codec = avcodec_find_encoder_by_name(name);
        if (codec != nullptr && supports_pixel_format(codec, AV_PIX_FMT_YUV420P)) {
            return codec;
        }
    }

    void* iterator = nullptr;
    const AVCodec* codec = nullptr;
    while ((codec = av_codec_iterate(&iterator)) != nullptr) {
        if (codec->id == AV_CODEC_ID_H264 && supports_pixel_format(codec, AV_PIX_FMT_YUV420P)) {
            return codec;
        }
    }

    codec = avcodec_find_encoder(AV_CODEC_ID_MPEG4);
    return supports_pixel_format(codec, AV_PIX_FMT_YUV420P) ? codec : nullptr;
}

bool reset_decoder(MediaHandle& handle, const std::int64_t target_us) {
    const auto target = av_rescale_q(target_us, AV_TIME_BASE_Q, handle.video_stream->time_base);
    const int seek_result = av_seek_frame(
        handle.format.get(),
        handle.video_stream_index,
        target,
        AVSEEK_FLAG_BACKWARD);
    if (seek_result < 0) {
        handle.error = "FFmpeg seek failed: " + ffmpeg_error(seek_result);
        return false;
    }

    avcodec_flush_buffers(handle.decoder.get());
    handle.last_timestamp_us = std::numeric_limits<std::int64_t>::min();
    return true;
}

bool receive_matching_frame(MediaHandle& handle, const std::int64_t target_us) {
    while (true) {
        const int receive_result = avcodec_receive_frame(handle.decoder.get(), handle.frame.get());
        if (receive_result == AVERROR(EAGAIN)) {
            return false;
        }
        if (receive_result < 0) {
            if (receive_result != AVERROR_EOF) {
                handle.error = "FFmpeg frame decode failed: " + ffmpeg_error(receive_result);
            }
            return false;
        }

        const auto timestamp = handle.frame->best_effort_timestamp;
        handle.last_timestamp_us = timestamp == AV_NOPTS_VALUE
            ? handle.last_timestamp_us
            : av_rescale_q(timestamp, handle.video_stream->time_base, AV_TIME_BASE_Q);
        if (handle.last_timestamp_us >= target_us) {
            return true;
        }

        av_frame_unref(handle.frame.get());
    }
}

bool decode_until(MediaHandle& handle, const std::int64_t target_us) {
    while (true) {
        if (receive_matching_frame(handle, target_us)) {
            return true;
        }

        const int read_result = av_read_frame(handle.format.get(), handle.packet.get());
        if (read_result < 0) {
            if (read_result == AVERROR_EOF) {
                avcodec_send_packet(handle.decoder.get(), nullptr);
                return receive_matching_frame(handle, target_us);
            }
            handle.error = "FFmpeg packet read failed: " + ffmpeg_error(read_result);
            return false;
        }

        if (handle.packet->stream_index == handle.video_stream_index) {
            const int send_result = avcodec_send_packet(handle.decoder.get(), handle.packet.get());
            av_packet_unref(handle.packet.get());
            if (send_result < 0 && send_result != AVERROR(EAGAIN)) {
                handle.error = "FFmpeg packet decode failed: " + ffmpeg_error(send_result);
                return false;
            }
        } else {
            av_packet_unref(handle.packet.get());
        }
    }
}

int read_rgb24(
    MediaHandle* handle,
    const std::int64_t target_us,
    const std::int32_t output_width,
    const std::int32_t output_height,
    std::uint8_t* output,
    const std::size_t output_size,
    const bool center_crop,
    const bool preserve_aspect) {
    if (handle == nullptr || output == nullptr || output_width <= 0 || output_height <= 0) {
        return fail(handle, "Invalid frame decode arguments.");
    }

    const auto required_size = static_cast<std::size_t>(output_width) *
        static_cast<std::size_t>(output_height) * 3U;
    if (output_size < required_size) {
        return fail(handle, "RGB output buffer is too small.");
    }

    const std::int64_t clamped_target = std::max<std::int64_t>(0, target_us);
    if (handle->last_timestamp_us != std::numeric_limits<std::int64_t>::min() &&
        clamped_target < handle->last_timestamp_us) {
        if (!reset_decoder(*handle, clamped_target)) {
            return -1;
        }
    }

    av_frame_unref(handle->frame.get());
    if (!decode_until(*handle, clamped_target)) {
        if (handle->error.empty()) {
            handle->error = "No video frame is available at the requested timestamp.";
        }
        return -1;
    }

    if (center_crop && handle->frame->width != handle->frame->height) {
        const int side = std::min(handle->frame->width, handle->frame->height);
        const int horizontal = handle->frame->width - side;
        const int vertical = handle->frame->height - side;
        handle->frame->crop_left = horizontal / 2;
        handle->frame->crop_right = horizontal - handle->frame->crop_left;
        handle->frame->crop_top = vertical / 2;
        handle->frame->crop_bottom = vertical - handle->frame->crop_top;
        const int crop_result = av_frame_apply_cropping(
            handle->frame.get(),
            AV_FRAME_CROP_UNALIGNED);
        if (crop_result < 0) {
            av_frame_unref(handle->frame.get());
            return fail(handle, "FFmpeg cannot center-crop the decoded frame: " + ffmpeg_error(crop_result));
        }
    }

    int scaled_width = output_width;
    int scaled_height = output_height;
    int output_x = 0;
    int output_y = 0;
    if (preserve_aspect) {
        const double source_aspect = static_cast<double>(handle->frame->width) /
            static_cast<double>(handle->frame->height);
        const double output_aspect = static_cast<double>(output_width) /
            static_cast<double>(output_height);
        if (source_aspect > output_aspect) {
            scaled_height = std::max(2, static_cast<int>(output_width / source_aspect));
            scaled_height &= ~1;
            output_y = (output_height - scaled_height) / 2;
        } else {
            scaled_width = std::max(2, static_cast<int>(output_height * source_aspect));
            scaled_width &= ~1;
            output_x = (output_width - scaled_width) / 2;
        }
        std::memset(output, 0, required_size);
    }

    SwsContext* raw_scaler = sws_getCachedContext(
        handle->scaler.release(),
        handle->frame->width,
        handle->frame->height,
        static_cast<AVPixelFormat>(handle->frame->format),
        scaled_width,
        scaled_height,
        AV_PIX_FMT_RGB24,
        SWS_BILINEAR,
        nullptr,
        nullptr,
        nullptr);
    handle->scaler.reset(raw_scaler);
    if (!handle->scaler) {
        av_frame_unref(handle->frame.get());
        return fail(handle, "FFmpeg cannot create an RGB scaler.");
    }

    std::uint8_t* destination[] = {
        output + (output_y * output_width * 3) + (output_x * 3),
        nullptr,
        nullptr,
        nullptr
    };
    int destination_stride[] = { output_width * 3, 0, 0, 0 };
    const int rows = sws_scale(
        handle->scaler.get(),
        handle->frame->data,
        handle->frame->linesize,
        0,
        handle->frame->height,
        destination,
        destination_stride);
    av_frame_unref(handle->frame.get());
    if (rows != scaled_height) {
        return fail(handle, "FFmpeg returned an incomplete RGB frame.");
    }

    handle->error.clear();
    return 0;
}

} // namespace

extern "C" {

void* insta360_media_open(const char* utf8_path) {
    global_error.clear();
    if (utf8_path == nullptr || *utf8_path == '\0') {
        fail(nullptr, "Media path is empty.");
        return nullptr;
    }

    try {
        auto handle = std::make_unique<MediaHandle>();
        AVFormatContext* raw_format = nullptr;
        int result = avformat_open_input(&raw_format, utf8_path, nullptr, nullptr);
        if (result < 0) {
            fail(nullptr, "FFmpeg cannot open media: " + ffmpeg_error(result));
            return nullptr;
        }
        handle->format.reset(raw_format);

        result = avformat_find_stream_info(handle->format.get(), nullptr);
        if (result < 0) {
            fail(nullptr, "FFmpeg cannot read stream information: " + ffmpeg_error(result));
            return nullptr;
        }

        const AVCodec* codec = nullptr;
        handle->video_stream_index = av_find_best_stream(
            handle->format.get(), AVMEDIA_TYPE_VIDEO, -1, -1, &codec, 0);
        if (handle->video_stream_index < 0 || codec == nullptr) {
            fail(nullptr, "Media does not contain a supported video stream.");
            return nullptr;
        }
        handle->video_stream = handle->format->streams[handle->video_stream_index];

        handle->decoder.reset(avcodec_alloc_context3(codec));
        if (!handle->decoder) {
            fail(nullptr, "FFmpeg cannot allocate a video decoder.");
            return nullptr;
        }

        result = avcodec_parameters_to_context(handle->decoder.get(), handle->video_stream->codecpar);
        if (result < 0) {
            fail(nullptr, "FFmpeg cannot configure the decoder: " + ffmpeg_error(result));
            return nullptr;
        }
        result = avcodec_open2(handle->decoder.get(), codec, nullptr);
        if (result < 0) {
            fail(nullptr, "FFmpeg cannot start the decoder: " + ffmpeg_error(result));
            return nullptr;
        }

        handle->packet.reset(av_packet_alloc());
        handle->frame.reset(av_frame_alloc());
        if (!handle->packet || !handle->frame) {
            fail(nullptr, "FFmpeg cannot allocate decode buffers.");
            return nullptr;
        }

        return handle.release();
    } catch (const std::exception& exception) {
        fail(nullptr, exception.what());
        return nullptr;
    } catch (...) {
        fail(nullptr, "Unexpected native media error.");
        return nullptr;
    }
}

void insta360_media_close(void* handle) {
    delete static_cast<MediaHandle*>(handle);
}

int insta360_media_get_info(void* opaque_handle, Insta360MediaInfo* output) {
    auto* handle = static_cast<MediaHandle*>(opaque_handle);
    if (handle == nullptr || output == nullptr) {
        return fail(handle, "Invalid media handle or output buffer.");
    }

    const AVRational guessed_rate = av_guess_frame_rate(
        handle->format.get(), handle->video_stream, nullptr);
    const std::int64_t duration_us = handle->format->duration != AV_NOPTS_VALUE
        ? handle->format->duration
        : av_rescale_q(handle->video_stream->duration, handle->video_stream->time_base, AV_TIME_BASE_Q);

    *output = {
        std::max<std::int64_t>(0, duration_us),
        handle->decoder->width,
        handle->decoder->height,
        guessed_rate.den == 0 ? 0.0 : av_q2d(guessed_rate),
        av_find_best_stream(handle->format.get(), AVMEDIA_TYPE_AUDIO, -1, -1, nullptr, 0) >= 0 ? 1 : 0,
        0
    };
    handle->error.clear();
    return 0;
}

int insta360_media_get_video_track_timing(void* opaque_handle, Insta360VideoTrackTiming* output) {
    auto* handle = static_cast<MediaHandle*>(opaque_handle);
    if (handle == nullptr || output == nullptr) return fail(handle, "Invalid media timing handle or output buffer.");
    const auto* stream = handle->video_stream;
    if (stream->duration == AV_NOPTS_VALUE || stream->duration <= 0)
        return fail(handle, "Video-track duration is unavailable.");
    const AVRational rate = av_guess_frame_rate(handle->format.get(), handle->video_stream, nullptr);
    *output = {
        stream->start_time == AV_NOPTS_VALUE ? 0 : av_rescale_q(stream->start_time, stream->time_base, AV_TIME_BASE_Q),
        av_rescale_q(stream->duration, stream->time_base, AV_TIME_BASE_Q),
        stream->nb_frames,
        rate.num,
        rate.den
    };
    handle->error.clear();
    return 0;
}

int insta360_media_read_rgb24(
    void* opaque_handle,
    const std::int64_t target_us,
    const std::int32_t output_width,
    const std::int32_t output_height,
    std::uint8_t* output,
    const std::size_t output_size) {
    return read_rgb24(
        static_cast<MediaHandle*>(opaque_handle),
        target_us,
        output_width,
        output_height,
        output,
        output_size,
        false,
        false);
}

int insta360_media_read_rgb24_center_crop(
    void* opaque_handle,
    const std::int64_t target_us,
    const std::int32_t output_width,
    const std::int32_t output_height,
    std::uint8_t* output,
    const std::size_t output_size) {
    return read_rgb24(
        static_cast<MediaHandle*>(opaque_handle),
        target_us,
        output_width,
        output_height,
        output,
        output_size,
        true,
        false);
}

int insta360_media_read_rgb24_fit(
    void* opaque_handle,
    const std::int64_t target_us,
    const std::int32_t output_width,
    const std::int32_t output_height,
    std::uint8_t* output,
    const std::size_t output_size) {
    return read_rgb24(
        static_cast<MediaHandle*>(opaque_handle),
        target_us,
        output_width,
        output_height,
        output,
        output_size,
        false,
        true);
}

std::size_t insta360_media_get_last_error(
    void* opaque_handle,
    char* output,
    const std::size_t output_capacity) {
    const auto* handle = static_cast<MediaHandle*>(opaque_handle);
    const std::string& error = handle == nullptr ? global_error : handle->error;
    const std::size_t required = error.size() + 1;
    if (output != nullptr && output_capacity > 0) {
        const std::size_t copied = std::min(error.size(), output_capacity - 1);
        std::memcpy(output, error.data(), copied);
        output[copied] = '\0';
    }
    return required;
}

void* insta360_video_writer_open(
    const char* utf8_path,
    const std::int32_t width,
    const std::int32_t height,
    const std::int32_t frame_rate,
    const std::int64_t bit_rate) {
    global_error.clear();
    if (utf8_path == nullptr || *utf8_path == '\0' || width <= 0 || height <= 0 ||
        (width & 1) != 0 || (height & 1) != 0 || frame_rate <= 0 || bit_rate <= 0) {
        fail(static_cast<VideoWriterHandle*>(nullptr), "Invalid video writer arguments.");
        return nullptr;
    }

    try {
        auto handle = std::make_unique<VideoWriterHandle>();
        AVFormatContext* raw_format = nullptr;
        int result = avformat_alloc_output_context2(&raw_format, nullptr, "mp4", utf8_path);
        if (result < 0 || raw_format == nullptr) {
            fail(static_cast<VideoWriterHandle*>(nullptr), "Cannot create MP4 container: " + ffmpeg_error(result));
            return nullptr;
        }
        handle->format.reset(raw_format);

        const AVCodec* codec = find_software_video_encoder();
        if (codec == nullptr) {
            fail(static_cast<VideoWriterHandle*>(nullptr), "No built-in H.264 or MPEG-4 encoder is available.");
            return nullptr;
        }

        handle->stream = avformat_new_stream(handle->format.get(), nullptr);
        handle->encoder.reset(avcodec_alloc_context3(codec));
        if (handle->stream == nullptr || !handle->encoder) {
            fail(static_cast<VideoWriterHandle*>(nullptr), "Cannot allocate MP4 video stream.");
            return nullptr;
        }

        handle->width = width;
        handle->height = height;
        handle->encoder->codec_id = codec->id;
        handle->encoder->codec_type = AVMEDIA_TYPE_VIDEO;
        handle->encoder->width = width;
        handle->encoder->height = height;
        handle->encoder->pix_fmt = AV_PIX_FMT_YUV420P;
        handle->encoder->time_base = AVRational{1, frame_rate};
        handle->encoder->framerate = AVRational{frame_rate, 1};
        handle->encoder->bit_rate = bit_rate;
        handle->encoder->gop_size = frame_rate * 2;
        handle->encoder->max_b_frames = 2;
        if ((handle->format->oformat->flags & AVFMT_GLOBALHEADER) != 0) {
            handle->encoder->flags |= AV_CODEC_FLAG_GLOBAL_HEADER;
        }
        if (codec->id == AV_CODEC_ID_H264 && handle->encoder->priv_data != nullptr) {
            av_opt_set(handle->encoder->priv_data, "preset", "medium", 0);
            av_opt_set(handle->encoder->priv_data, "crf", "20", 0);
        }

        result = avcodec_open2(handle->encoder.get(), codec, nullptr);
        if (result < 0) {
            fail(static_cast<VideoWriterHandle*>(nullptr), "Cannot start video encoder: " + ffmpeg_error(result));
            return nullptr;
        }
        result = avcodec_parameters_from_context(handle->stream->codecpar, handle->encoder.get());
        if (result < 0) {
            fail(static_cast<VideoWriterHandle*>(nullptr), "Cannot configure MP4 stream: " + ffmpeg_error(result));
            return nullptr;
        }
        handle->stream->time_base = handle->encoder->time_base;

        if ((handle->format->oformat->flags & AVFMT_NOFILE) == 0) {
            result = avio_open(&handle->format->pb, utf8_path, AVIO_FLAG_WRITE);
            if (result < 0) {
                fail(static_cast<VideoWriterHandle*>(nullptr), "Cannot open output file: " + ffmpeg_error(result));
                return nullptr;
            }
        }
        result = avformat_write_header(handle->format.get(), nullptr);
        if (result < 0) {
            fail(static_cast<VideoWriterHandle*>(nullptr), "Cannot write MP4 header: " + ffmpeg_error(result));
            return nullptr;
        }
        handle->header_written = true;

        handle->frame.reset(av_frame_alloc());
        handle->packet.reset(av_packet_alloc());
        if (!handle->frame || !handle->packet) {
            fail(static_cast<VideoWriterHandle*>(nullptr), "Cannot allocate video encode buffers.");
            return nullptr;
        }
        handle->frame->format = handle->encoder->pix_fmt;
        handle->frame->width = width;
        handle->frame->height = height;
        result = av_frame_get_buffer(handle->frame.get(), 32);
        if (result < 0) {
            fail(static_cast<VideoWriterHandle*>(nullptr), "Cannot allocate YUV frame: " + ffmpeg_error(result));
            return nullptr;
        }
        handle->scaler.reset(sws_getContext(
            width,
            height,
            AV_PIX_FMT_RGB24,
            width,
            height,
            handle->encoder->pix_fmt,
            SWS_BICUBIC,
            nullptr,
            nullptr,
            nullptr));
        if (!handle->scaler) {
            fail(static_cast<VideoWriterHandle*>(nullptr), "Cannot create RGB to YUV converter.");
            return nullptr;
        }

        return handle.release();
    } catch (const std::exception& exception) {
        fail(static_cast<VideoWriterHandle*>(nullptr), exception.what());
        return nullptr;
    } catch (...) {
        fail(static_cast<VideoWriterHandle*>(nullptr), "Unexpected native video writer error.");
        return nullptr;
    }
}

int insta360_video_writer_write_rgb24(
    void* opaque_handle,
    const std::uint8_t* rgb24,
    const std::size_t input_size) {
    auto* handle = static_cast<VideoWriterHandle*>(opaque_handle);
    if (handle == nullptr || rgb24 == nullptr || handle->finished) {
        return fail(handle, "Invalid video writer state.");
    }
    const std::size_t required = static_cast<std::size_t>(handle->width) *
        static_cast<std::size_t>(handle->height) * 3U;
    if (input_size < required) {
        return fail(handle, "RGB video frame is too small.");
    }

    int result = av_frame_make_writable(handle->frame.get());
    if (result < 0) {
        return fail(handle, "Cannot prepare output frame: " + ffmpeg_error(result));
    }
    const std::uint8_t* source[] = {rgb24, nullptr, nullptr, nullptr};
    const int source_stride[] = {handle->width * 3, 0, 0, 0};
    const int rows = sws_scale(
        handle->scaler.get(),
        source,
        source_stride,
        0,
        handle->height,
        handle->frame->data,
        handle->frame->linesize);
    if (rows != handle->height) {
        return fail(handle, "RGB to YUV conversion returned an incomplete frame.");
    }

    handle->frame->pts = handle->next_pts++;
    result = avcodec_send_frame(handle->encoder.get(), handle->frame.get());
    if (result < 0) {
        return fail(handle, "Cannot submit video frame: " + ffmpeg_error(result));
    }
    result = drain_video_packets(*handle);
    if (result == 0) {
        handle->error.clear();
    }
    return result;
}

int insta360_video_writer_finish(void* opaque_handle) {
    auto* handle = static_cast<VideoWriterHandle*>(opaque_handle);
    if (handle == nullptr) {
        return fail(handle, "Video writer handle is null.");
    }
    if (handle->finished) {
        return 0;
    }

    int result = avcodec_send_frame(handle->encoder.get(), nullptr);
    if (result < 0 && result != AVERROR_EOF) {
        return fail(handle, "Cannot flush video encoder: " + ffmpeg_error(result));
    }
    result = drain_video_packets(*handle);
    if (result < 0) {
        return result;
    }
    result = av_write_trailer(handle->format.get());
    if (result < 0) {
        return fail(handle, "Cannot finalize MP4 file: " + ffmpeg_error(result));
    }
    handle->finished = true;
    handle->error.clear();
    return 0;
}

void insta360_video_writer_close(void* handle) {
    delete static_cast<VideoWriterHandle*>(handle);
}

std::size_t insta360_video_writer_get_last_error(
    void* opaque_handle,
    char* output,
    const std::size_t output_capacity) {
    const auto* handle = static_cast<VideoWriterHandle*>(opaque_handle);
    const std::string& error = handle == nullptr ? global_error : handle->error;
    const std::size_t required = error.size() + 1;
    if (output != nullptr && output_capacity > 0) {
        const std::size_t copied = std::min(error.size(), output_capacity - 1);
        std::memcpy(output, error.data(), copied);
        output[copied] = '\0';
    }
    return required;
}


// Audio preparation for AutoFrame music analysis. Keep signed PCM16 so the
// managed consumer can apply the original ReadWave normalization by 32767.
struct AutoFrameAudioBuffer final { std::vector<std::int16_t> samples; };
struct AudioSwrDeleter final { void operator()(SwrContext* value) const noexcept { swr_free(&value); } };

void* insta360_audio_decode_mono_s16(const char* utf8_path, std::int32_t sample_rate) {
    try {
        if (utf8_path == nullptr || sample_rate <= 0) throw std::runtime_error("Invalid audio path or sample rate.");
        AVFormatContext* raw_format = nullptr;
        int status = avformat_open_input(&raw_format, utf8_path, nullptr, nullptr);
        std::unique_ptr<AVFormatContext, FormatContextDeleter> format(raw_format);
        if (status < 0) throw std::runtime_error("Cannot open audio: " + ffmpeg_error(status));
        status = avformat_find_stream_info(format.get(), nullptr);
        if (status < 0) throw std::runtime_error("Cannot inspect audio: " + ffmpeg_error(status));
        const AVCodec* codec = nullptr;
        int stream = av_find_best_stream(format.get(), AVMEDIA_TYPE_AUDIO, -1, -1, &codec, 0);
        if (stream < 0 || codec == nullptr) throw std::runtime_error("No decodable audio stream.");
        std::unique_ptr<AVCodecContext, CodecContextDeleter> decoder(avcodec_alloc_context3(codec));
        if (!decoder) throw std::bad_alloc();
        status = avcodec_parameters_to_context(decoder.get(), format->streams[stream]->codecpar);
        if (status < 0) throw std::runtime_error("Cannot configure audio decoder: " + ffmpeg_error(status));
        status = avcodec_open2(decoder.get(), codec, nullptr);
        if (status < 0) throw std::runtime_error("Cannot open audio decoder: " + ffmpeg_error(status));
        AVChannelLayout mono = AV_CHANNEL_LAYOUT_MONO;
        SwrContext* raw_swr = nullptr;
        status = swr_alloc_set_opts2(&raw_swr, &mono, AV_SAMPLE_FMT_S16, sample_rate,
            &decoder->ch_layout, decoder->sample_fmt, decoder->sample_rate, 0, nullptr);
        std::unique_ptr<SwrContext, AudioSwrDeleter> swr(raw_swr);
        if (status < 0 || !swr) throw std::runtime_error("Cannot create audio resampler.");
        status = swr_init(swr.get());
        if (status < 0) throw std::runtime_error("Cannot initialize audio resampler: " + ffmpeg_error(status));
        std::unique_ptr<AVPacket, PacketDeleter> packet(av_packet_alloc());
        std::unique_ptr<AVFrame, FrameDeleter> frame(av_frame_alloc());
        if (!packet || !frame) throw std::bad_alloc();
        auto output = std::make_unique<AutoFrameAudioBuffer>();
        std::vector<std::int16_t> converted;
        auto convert = [&](AVFrame* input) {
            int input_count = input == nullptr ? 0 : input->nb_samples;
            int capacity = swr_get_out_samples(swr.get(), input_count);
            if (capacity < 0) throw std::runtime_error("Cannot size resampled audio.");
            converted.resize(std::max(1, capacity));
            std::uint8_t* destination[] = { reinterpret_cast<std::uint8_t*>(converted.data()) };
            const std::uint8_t** source = input == nullptr ? nullptr : const_cast<const std::uint8_t**>(input->extended_data);
            int count = swr_convert(swr.get(), destination, static_cast<int>(converted.size()), source, input_count);
            if (count < 0) throw std::runtime_error("Cannot resample audio: " + ffmpeg_error(count));
            if (output->samples.size() > static_cast<std::size_t>(INT32_MAX) - count) throw std::runtime_error("Audio exceeds supported sample count.");
            output->samples.insert(output->samples.end(), converted.begin(), converted.begin() + count);
            return count;
        };
        auto drain = [&]() {
            while (true) {
                int received = avcodec_receive_frame(decoder.get(), frame.get());
                if (received == AVERROR(EAGAIN) || received == AVERROR_EOF) return;
                if (received < 0) throw std::runtime_error("Cannot decode audio: " + ffmpeg_error(received));
                convert(frame.get());av_frame_unref(frame.get());
            }
        };
        while ((status = av_read_frame(format.get(), packet.get())) >= 0) {
            if (packet->stream_index == stream) {
                int sent = avcodec_send_packet(decoder.get(), packet.get());
                if (sent == AVERROR(EAGAIN)) { drain(); sent = avcodec_send_packet(decoder.get(), packet.get()); }
                if (sent < 0) throw std::runtime_error("Cannot submit audio packet: " + ffmpeg_error(sent));
                drain();
            }
            av_packet_unref(packet.get());
        }
        if (status != AVERROR_EOF) throw std::runtime_error("Cannot read audio packets: " + ffmpeg_error(status));
        status = avcodec_send_packet(decoder.get(), nullptr);
        if (status < 0 && status != AVERROR_EOF) throw std::runtime_error("Cannot flush audio decoder: " + ffmpeg_error(status));
        drain();while (convert(nullptr) > 0) {}
        if (output->samples.empty()) throw std::runtime_error("Audio stream contains no samples.");
        global_error.clear();return output.release();
    } catch (const std::exception& error) { global_error = error.what(); return nullptr; }
}
// AudioConverter40d2bd8/40cfbec reopens the input at EOF while retaining its
// resampler and output clock. Decoder samples below use the Windows FFmpeg
// implementation, not a claim of identical Android PCM or resampler coefficients.
void* insta360_audio_decode_mono_s16_repeated(const char* path, std::int32_t rate, std::int64_t requested) {
    try {
        if (!path || rate <= 0 || requested <= 0 || requested > INT32_MAX || requested % 1024 != 0)
            throw std::runtime_error("Invalid repeated audio arguments.");
        auto check=[](int code){if(code<0)throw std::runtime_error(ffmpeg_error(code));};
        auto output=std::make_unique<AutoFrameAudioBuffer>();output->samples.reserve(static_cast<size_t>(requested));
        std::unique_ptr<SwrContext,AudioSwrDeleter> swr;
        int original_rate=0,original_channels=0;AVSampleFormat original_format=AV_SAMPLE_FMT_NONE;
        std::vector<std::int16_t> converted;
        for (;;) {
            size_t before=output->samples.size();AVFormatContext* raw=nullptr;
            int rc=avformat_open_input(&raw,path,nullptr,nullptr);
            std::unique_ptr<AVFormatContext,FormatContextDeleter> source(raw);check(rc);
            check(avformat_find_stream_info(source.get(),nullptr));const AVCodec* codec=nullptr;
            int stream=av_find_best_stream(source.get(),AVMEDIA_TYPE_AUDIO,-1,-1,&codec,0);check(stream);
            std::unique_ptr<AVCodecContext,CodecContextDeleter> decoder(avcodec_alloc_context3(codec));
            if(!decoder)throw std::bad_alloc();
            check(avcodec_parameters_to_context(decoder.get(),source->streams[stream]->codecpar));check(avcodec_open2(decoder.get(),codec,nullptr));
            if(!swr) {
                AVChannelLayout mono=AV_CHANNEL_LAYOUT_MONO;SwrContext* resampler=nullptr;
                check(swr_alloc_set_opts2(&resampler,&mono,AV_SAMPLE_FMT_S16,rate,&decoder->ch_layout,decoder->sample_fmt,decoder->sample_rate,0,nullptr));
                swr.reset(resampler);if(!swr)throw std::bad_alloc();check(swr_init(swr.get()));
                original_rate=decoder->sample_rate;original_channels=decoder->ch_layout.nb_channels;original_format=decoder->sample_fmt;
            } else if(original_rate!=decoder->sample_rate||original_channels!=decoder->ch_layout.nb_channels||original_format!=decoder->sample_fmt)
                throw std::runtime_error("Audio input format changed between repetitions.");
            std::unique_ptr<AVPacket,PacketDeleter> packet(av_packet_alloc());std::unique_ptr<AVFrame,FrameDeleter> frame(av_frame_alloc());
            if(!packet||!frame)throw std::bad_alloc();
            auto drain=[&]() {
                while(output->samples.size()<static_cast<size_t>(requested)) {
                    int result=avcodec_receive_frame(decoder.get(),frame.get());
                    if(result==AVERROR(EAGAIN)||result==AVERROR_EOF)return;check(result);
                    int capacity=swr_get_out_samples(swr.get(),frame->nb_samples);check(capacity);converted.resize(std::max(1,capacity));
                    uint8_t* destination[]={reinterpret_cast<uint8_t*>(converted.data())};
                    int count=swr_convert(swr.get(),destination,static_cast<int>(converted.size()),const_cast<const uint8_t**>(frame->extended_data),frame->nb_samples);check(count);
                    size_t take=std::min(static_cast<size_t>(count),static_cast<size_t>(requested)-output->samples.size());
                    output->samples.insert(output->samples.end(),converted.begin(),converted.begin()+take);av_frame_unref(frame.get());
                }
            };
            while((rc=av_read_frame(source.get(),packet.get()))>=0) {
                if(packet->stream_index==stream) {
                    int sent=avcodec_send_packet(decoder.get(),packet.get());
                    if(sent==AVERROR(EAGAIN)){drain();sent=avcodec_send_packet(decoder.get(),packet.get());}check(sent);drain();
                }
                av_packet_unref(packet.get());if(output->samples.size()==static_cast<size_t>(requested))return output.release();
            }
            if(rc!=AVERROR_EOF)check(rc);check(avcodec_send_packet(decoder.get(),nullptr));drain();
            if(output->samples.size()==static_cast<size_t>(requested))return output.release();
            // The original clock advances only after full1024sample output frames.
            if(output->samples.size()/1024==before/1024)throw std::runtime_error("Audio input produced no complete output frame.");
            // Do not flush swr at EOF: carry both its fractional phase and history.
        }
    } catch(const std::exception& error){global_error=error.what();return nullptr;}
}

std::int64_t insta360_audio_sample_count(void* opaque) {
    auto* audio = static_cast<AutoFrameAudioBuffer*>(opaque);
    return audio == nullptr ? -1 : static_cast<std::int64_t>(audio->samples.size());
}
int insta360_audio_copy_s16(void* opaque, std::int16_t* destination, std::size_t count) {
    auto* audio = static_cast<AutoFrameAudioBuffer*>(opaque);
    if (audio == nullptr || destination == nullptr || count != audio->samples.size()) return -1;
    std::memcpy(destination, audio->samples.data(), count * sizeof(std::int16_t));return 0;
}
void insta360_audio_close(void* opaque) { delete static_cast<AutoFrameAudioBuffer*>(opaque); }

int insta360_audio_real_fft(const float* input,std::size_t count,float* output,std::size_t output_count) {
    if(input==nullptr || output==nullptr || count<4 || count>65536 || (count&(count-1))!=0 || output_count!=(count/2+1)*2) return -1;
    try {
        thread_local Eigen::internal::kissfft_impl<float> fft;
        std::vector<std::complex<float>> spectrum(count/2+1);
        fft.fwd(spectrum.data(),input,static_cast<int>(count));
        for(std::size_t i=0;i<spectrum.size();++i){output[i*2]=spectrum[i].real();output[i*2+1]=spectrum[i].imag();}
        return 0;
    } catch(const std::exception& error){global_error=error.what();return -1;}
}

} // extern "C"


// Final playback music is decoded at stereo playback quality, independently of
// the mono 22050 Hz WAV used by WaveBeat. Video packets are copied unchanged.

static std::vector<float> decode_insert_audio(const char* path, int rate, const AVChannelLayout& layout) {
    auto check=[](int status){if(status<0)throw std::runtime_error(ffmpeg_error(status));};
    AVFormatContext* raw=nullptr;check(avformat_open_input(&raw,path,nullptr,nullptr));
    std::unique_ptr<AVFormatContext,FormatContextDeleter> source(raw);
    check(avformat_find_stream_info(source.get(),nullptr));const AVCodec* codec=nullptr;
    int index=av_find_best_stream(source.get(),AVMEDIA_TYPE_AUDIO,-1,-1,&codec,0);check(index);
    std::unique_ptr<AVCodecContext,CodecContextDeleter> decoder(avcodec_alloc_context3(codec));
    if(!decoder)throw std::bad_alloc();
    check(avcodec_parameters_to_context(decoder.get(),source->streams[index]->codecpar));
    check(avcodec_open2(decoder.get(),codec,nullptr));SwrContext* resampler=nullptr;
    check(swr_alloc_set_opts2(&resampler,&layout,AV_SAMPLE_FMT_FLT,rate,&decoder->ch_layout,decoder->sample_fmt,decoder->sample_rate,0,nullptr));
    std::unique_ptr<SwrContext,AudioSwrDeleter> swr(resampler);check(swr_init(swr.get()));
    std::unique_ptr<AVPacket,PacketDeleter> packet(av_packet_alloc());
    std::unique_ptr<AVFrame,FrameDeleter> frame(av_frame_alloc());if(!packet||!frame)throw std::bad_alloc();
    std::vector<float> pcm,buffer;int channels=layout.nb_channels;
    auto convert=[&](AVFrame* input){int capacity=swr_get_out_samples(swr.get(),input?input->nb_samples:0);check(capacity);
        buffer.resize(static_cast<size_t>(std::max(1,capacity))*channels);uint8_t* dst[]={reinterpret_cast<uint8_t*>(buffer.data())};
        int count=swr_convert(swr.get(),dst,capacity,input?const_cast<const uint8_t**>(input->extended_data):nullptr,input?input->nb_samples:0);check(count);
        if(pcm.size()+static_cast<size_t>(count)*channels>INT32_MAX)throw std::runtime_error("Inserted audio exceeds supported size.");
        pcm.insert(pcm.end(),buffer.begin(),buffer.begin()+static_cast<size_t>(count)*channels);return count;};
    auto drain=[&](){for(;;){int rc=avcodec_receive_frame(decoder.get(),frame.get());if(rc==AVERROR(EAGAIN)||rc==AVERROR_EOF)return;check(rc);convert(frame.get());av_frame_unref(frame.get());}};
    int rc;while((rc=av_read_frame(source.get(),packet.get()))>=0){if(packet->stream_index==index){check(avcodec_send_packet(decoder.get(),packet.get()));drain();}av_packet_unref(packet.get());}
    if(rc!=AVERROR_EOF)check(rc);check(avcodec_send_packet(decoder.get(),nullptr));drain();while(convert(nullptr)>0){}
    return pcm;
}

static int mux_playback_audio(const char* video_path, const char* music_path,
    const char* output_path, double start_seconds, double duration_seconds, float gain,
    const char* intro_path, double intro_seconds, float intro_gain, double loop_source_seconds = 0) {
    try {
        auto check = [](int status) { if (status < 0) throw std::runtime_error(ffmpeg_error(status)); };
        if (!video_path || !music_path || !output_path || !std::isfinite(start_seconds) ||
            !std::isfinite(duration_seconds) || !std::isfinite(gain) || start_seconds < 0 || start_seconds > 86400 ||
            duration_seconds <= 0 || duration_seconds > 86400 || gain < 0 || gain > 4)
            throw std::runtime_error("Invalid BGM mux arguments.");
        AVFormatContext* raw = nullptr;
        check(avformat_open_input(&raw, music_path, nullptr, nullptr));
        std::unique_ptr<AVFormatContext, FormatContextDeleter> music(raw);
        check(avformat_find_stream_info(music.get(), nullptr));
        const AVCodec* decoder_codec = nullptr;
        int audio_index = av_find_best_stream(music.get(), AVMEDIA_TYPE_AUDIO, -1, -1, &decoder_codec, 0);
        check(audio_index);
        std::unique_ptr<AVCodecContext, CodecContextDeleter> decoder(avcodec_alloc_context3(decoder_codec));
        if (!decoder) throw std::bad_alloc();
        check(avcodec_parameters_to_context(decoder.get(), music->streams[audio_index]->codecpar));
        check(avcodec_open2(decoder.get(), decoder_codec, nullptr));
        const int channels = decoder->ch_layout.nb_channels == 1 ? 1 : 2;
        const int rate = decoder->sample_rate == 48000 ? 48000 : 44100;
        AVChannelLayout layout = AV_CHANNEL_LAYOUT_MONO;
        AVChannelLayout stereo = AV_CHANNEL_LAYOUT_STEREO;
        if (channels == 2) layout = stereo;
        SwrContext* swr_raw = nullptr;
        check(swr_alloc_set_opts2(&swr_raw, &layout, AV_SAMPLE_FMT_FLT, rate,
            &decoder->ch_layout, decoder->sample_fmt, decoder->sample_rate, 0, nullptr));
        std::unique_ptr<SwrContext, AudioSwrDeleter> swr(swr_raw);
        check(swr_init(swr.get()));
        std::unique_ptr<AVPacket, PacketDeleter> packet(av_packet_alloc());
        std::unique_ptr<AVFrame, FrameDeleter> frame(av_frame_alloc());
        if (!packet || !frame) throw std::bad_alloc();
        std::vector<float> pcm, converted;
        auto convert = [&](AVFrame* input) {
            int capacity = swr_get_out_samples(swr.get(), input ? input->nb_samples : 0);
            check(capacity); converted.resize(static_cast<size_t>(std::max(1,capacity))*channels);
            uint8_t* dst[] = {reinterpret_cast<uint8_t*>(converted.data())};
            int count = swr_convert(swr.get(), dst, capacity,
                input ? const_cast<const uint8_t**>(input->extended_data) : nullptr,
                input ? input->nb_samples : 0);
            check(count);
            if (pcm.size() + static_cast<size_t>(count)*channels > INT32_MAX)
                throw std::runtime_error("Playback music exceeds supported size.");
            pcm.insert(pcm.end(), converted.begin(), converted.begin()+static_cast<size_t>(count)*channels);
            return count;
        };
        auto drain_decoder = [&]() {
            for (;;) {
                int rc = avcodec_receive_frame(decoder.get(), frame.get());
                if (rc == AVERROR(EAGAIN) || rc == AVERROR_EOF) return;
                check(rc);convert(frame.get());av_frame_unref(frame.get());
            }
        };
        int rc;
        while ((rc = av_read_frame(music.get(), packet.get())) >= 0) {
            if (packet->stream_index == audio_index) {
                check(avcodec_send_packet(decoder.get(), packet.get()));drain_decoder();
            }
            av_packet_unref(packet.get());
        }
        if (rc != AVERROR_EOF) check(rc);
        check(avcodec_send_packet(decoder.get(), nullptr));drain_decoder();while (convert(nullptr)>0) {}
        int64_t begin = static_cast<int64_t>(std::llround(start_seconds*rate));
        int64_t count = static_cast<int64_t>(std::llround(duration_seconds*rate));
        if (loop_source_seconds != 0) {
            if (!std::isfinite(loop_source_seconds) || loop_source_seconds<=0 || loop_source_seconds>86400)
                throw std::runtime_error("Invalid soundtrack loop duration.");
            int64_t source_count=static_cast<int64_t>(std::llround(loop_source_seconds*rate));
            int64_t available=static_cast<int64_t>(pcm.size()/channels);
            if(source_count<=0 || available<=0 || begin>=source_count || begin>=available || count>INT32_MAX/channels)
                throw std::runtime_error("Soundtrack duration/offset exceeds decoded source.");
            // The mobile BgmTrimInfo loop boundary uses catalog duration, not
            // decoded sample count. Some CDN tracks end before that boundary.
            // Preserve its clock; an unavailable EOF tail is silent. Do not
            // stretch the recording or allocate padding from untrusted metadata.
            std::vector<float> sequence(static_cast<size_t>(count)*channels);
            for(int64_t i=0;i<count;++i){
                int64_t index=(begin+i)%source_count;
                for(int c=0;c<channels;++c)sequence[static_cast<size_t>(i)*channels+c]=index<available?pcm[static_cast<size_t>(index)*channels+c]:0;
            }
            pcm=std::move(sequence);begin=0;
        }
        if (begin + count > static_cast<int64_t>(pcm.size()/channels))
            throw std::runtime_error("Music selection exceeds decoded playback source.");
        if (intro_path) {
            if (!std::isfinite(intro_seconds) || intro_seconds<=0 || intro_seconds>86400 ||
                !std::isfinite(intro_gain) || intro_gain<0 || intro_gain>4 || duration_seconds+intro_seconds>86400)
                throw std::runtime_error("Invalid inserted audio arguments.");
            auto intro=decode_insert_audio(intro_path,rate,layout);
            int64_t intro_count=static_cast<int64_t>(std::llround(intro_seconds*rate));
            int64_t total_count=intro_count+count;
            if(total_count>INT32_MAX/channels)throw std::runtime_error("Audio sequence exceeds supported size.");
            std::vector<float> sequence(static_cast<size_t>(total_count)*channels,0);
            // MP4 AAC priming/padding is not a reason to extend the video insert.
            size_t intro_samples=std::min(intro.size(),static_cast<size_t>(intro_count)*channels);
            for(size_t i=0;i<intro_samples;++i)sequence[i]=intro[i]*intro_gain;
            for(int64_t i=0;i<count*channels;++i)
                sequence[static_cast<size_t>(intro_count)*channels+i]=pcm[static_cast<size_t>(begin)*channels+i]*gain;
            pcm=std::move(sequence);begin=0;count=total_count;gain=1;
        }
        raw = nullptr;check(avformat_open_input(&raw, video_path, nullptr, nullptr));
        std::unique_ptr<AVFormatContext, FormatContextDeleter> video(raw);
        check(avformat_find_stream_info(video.get(), nullptr));
        int video_index = av_find_best_stream(video.get(), AVMEDIA_TYPE_VIDEO, -1, -1, nullptr, 0);check(video_index);
        raw = nullptr;check(avformat_alloc_output_context2(&raw,nullptr,"mp4",output_path));
        std::unique_ptr<AVFormatContext, OutputFormatContextDeleter> output(raw);
        AVStream* vs = avformat_new_stream(output.get(), nullptr);
        AVStream* as = avformat_new_stream(output.get(), nullptr);
        if (!vs || !as) throw std::bad_alloc();
        AVStream* input_vs = video->streams[video_index];
        check(avcodec_parameters_copy(vs->codecpar, input_vs->codecpar));
        vs->codecpar->codec_tag = 0;vs->time_base = input_vs->time_base;
        const AVCodec* codec = avcodec_find_encoder(AV_CODEC_ID_AAC);
        if (!codec) throw std::runtime_error("AAC encoder unavailable.");
        std::unique_ptr<AVCodecContext, CodecContextDeleter> encoder(avcodec_alloc_context3(codec));
        if (!encoder) throw std::bad_alloc();
        encoder->sample_fmt = AV_SAMPLE_FMT_FLTP;encoder->sample_rate = rate;
        check(av_channel_layout_copy(&encoder->ch_layout, &layout));
        encoder->time_base = AVRational{1,rate};encoder->bit_rate = 192000;
        if (output->oformat->flags & AVFMT_GLOBALHEADER) encoder->flags |= AV_CODEC_FLAG_GLOBAL_HEADER;
        check(avcodec_open2(encoder.get(), codec, nullptr));
        check(avcodec_parameters_from_context(as->codecpar, encoder.get()));as->time_base = encoder->time_base;
        check(avio_open(&output->pb,output_path,AVIO_FLAG_WRITE));
        AVDictionary* options = nullptr;av_dict_set(&options,"movflags","+faststart",0);
        rc = avformat_write_header(output.get(), &options);av_dict_free(&options);check(rc);
        std::vector<std::unique_ptr<AVPacket, PacketDeleter>> audio_packets;
        auto drain_encoder = [&]() {
            for (;;) {
                int status = avcodec_receive_packet(encoder.get(), packet.get());
                if (status == AVERROR(EAGAIN) || status == AVERROR_EOF) return;
                check(status);av_packet_rescale_ts(packet.get(),encoder->time_base,as->time_base);
                packet->stream_index = as->index;
                AVPacket* clone = av_packet_clone(packet.get());if (!clone) throw std::bad_alloc();
                audio_packets.emplace_back(clone);av_packet_unref(packet.get());
            }
        };
        for (int64_t offset = 0; offset < count;) {
            av_frame_unref(frame.get());
            frame->format = encoder->sample_fmt;frame->sample_rate = rate;
            check(av_channel_layout_copy(&frame->ch_layout, &layout));
            frame->nb_samples = static_cast<int>(std::min<int64_t>(encoder->frame_size,count-offset));
            frame->pts = offset;check(av_frame_get_buffer(frame.get(),0));
            for (int c=0;c<channels;++c) {
                auto* dst = reinterpret_cast<float*>(frame->data[c]);
                for (int n=0;n<frame->nb_samples;++n)
                    dst[n] = pcm[static_cast<size_t>(begin+offset+n)*channels+c]*gain;
            }
            check(avcodec_send_frame(encoder.get(),frame.get()));drain_encoder();offset += frame->nb_samples;
        }
        check(avcodec_send_frame(encoder.get(),nullptr));drain_encoder();
        size_t next_audio = 0;
        while ((rc = av_read_frame(video.get(),packet.get())) >= 0) {
            if (packet->stream_index == video_index) {
                av_packet_rescale_ts(packet.get(),input_vs->time_base,vs->time_base);packet->stream_index = vs->index;packet->pos = -1;
                while (next_audio < audio_packets.size() && av_compare_ts(audio_packets[next_audio]->dts,as->time_base,packet->dts,vs->time_base)<=0)
                    check(av_interleaved_write_frame(output.get(),audio_packets[next_audio++].get()));
                check(av_interleaved_write_frame(output.get(),packet.get()));
            }
            av_packet_unref(packet.get());
        }
        if (rc != AVERROR_EOF) check(rc);
        while (next_audio < audio_packets.size()) check(av_interleaved_write_frame(output.get(),audio_packets[next_audio++].get()));
        check(av_write_trailer(output.get()));global_error.clear();return 0;
    } catch (const std::exception& error) { global_error = error.what();return -1; }
}

int insta360_media_mux_bgm(const char* video,const char* music,const char* output,double start,double duration,float gain) {
    return mux_playback_audio(video,music,output,start,duration,gain,nullptr,0,0);
}
int insta360_media_mux_intro_bgm(const char* video,const char* intro,const char* music,const char* output,
    double intro_duration,double music_start,double music_duration,float intro_gain,float music_gain) {
    if(!intro){global_error="Missing inserted audio source.";return -1;}
    return mux_playback_audio(video,music,output,music_start,music_duration,music_gain,intro,intro_duration,intro_gain);
}

int insta360_media_mux_selected_bgm(const char* video,const char* intro,const char* music,const char* output,
    double intro_duration,double music_start,double music_duration,double source_duration,float intro_gain,float music_gain) {
    if(source_duration<=0 || !std::isfinite(source_duration)){global_error="Invalid selected soundtrack duration.";return -1;}
    return mux_playback_audio(video,music,output,music_start,music_duration,music_gain,intro,intro_duration,intro_gain,source_duration);
}
