#pragma once
#include <stitcher/ins_realtime_stitcher.h>
#include <algorithm>
#include <atomic>
#include <chrono>
#include <condition_variable>
#include <cstdlib>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <memory>
#include <mutex>
#include <thread>
#include <vector>
extern "C" {
#include <libavcodec/bsf.h>
#include <libavformat/avformat.h>
#include <libavutil/mathematics.h>
#include <libswscale/swscale.h>
}

struct Input {
    AVFormatContext* format = nullptr;
    AVBSFContext* filter = nullptr;
    AVPacket* packet = av_packet_alloc();
    int video = -1;
    bool draining = false;
    Input(const char* path) {
        if (avformat_open_input(&format, path, nullptr, nullptr) < 0 || avformat_find_stream_info(format, nullptr) < 0)
            throw std::runtime_error("Cannot open original input");
        video = av_find_best_stream(format, AVMEDIA_TYPE_VIDEO, -1, -1, nullptr, 0);
        if (video < 0) throw std::runtime_error("Input has no video stream");
        const AVCodecParameters* parameters = format->streams[video]->codecpar;
        const char* filter_name = parameters->codec_id == AV_CODEC_ID_HEVC ? "hevc_mp4toannexb" :
            parameters->codec_id == AV_CODEC_ID_H264 ? "h264_mp4toannexb" : nullptr;
        if (!filter_name) throw std::runtime_error("Input is neither H.264 nor H.265");
        std::string filters = filter_name;
        if (std::getenv("INSTA360_RT_LIMITED_RANGE")) {
            if (parameters->codec_id != AV_CODEC_ID_H264) throw std::runtime_error("Limited-range diagnostic requires H.264");
            // Diagnostic only: change SPS range metadata, without changing
            // encoded pixel values, to isolate YUVJ420P texture compatibility.
            filters += ",h264_metadata=video_full_range_flag=0";
        }
        if (av_bsf_list_parse_str(filters.c_str(), &filter) < 0) throw std::runtime_error("Annex-B filter unavailable");
        avcodec_parameters_copy(filter->par_in, parameters);
        filter->time_base_in = format->streams[video]->time_base;
        if (av_bsf_init(filter) < 0) throw std::runtime_error("Cannot initialize Annex-B filter");
    }
    ~Input() { av_packet_free(&packet); av_bsf_free(&filter); avformat_close_input(&format); }
    bool next() {
        av_packet_unref(packet);
        for (;;) {
            int received = av_bsf_receive_packet(filter, packet);
            if (received == 0) return true;
            if (received == AVERROR_EOF || draining) return false;
            int result;
            do {
                av_packet_unref(packet);
                result = av_read_frame(format, packet);
            } while (result >= 0 && packet->stream_index != video);
            if (result < 0) { draining = true; av_bsf_send_packet(filter, nullptr); }
            else if (av_bsf_send_packet(filter, packet) < 0) throw std::runtime_error("Annex-B packet conversion failed");
        }
    }
    int64_t time(bool decode = false) const {
        int64_t value = decode && packet->dts != AV_NOPTS_VALUE ? packet->dts : packet->pts;
        if (value == AV_NOPTS_VALUE) throw std::runtime_error("Packet has no timestamp");
        return av_rescale_q(value, filter->time_base_out, AVRational{1,1000000});
    }
};
