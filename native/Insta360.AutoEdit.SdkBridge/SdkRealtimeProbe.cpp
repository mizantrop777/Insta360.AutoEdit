// Research-only file -> RealTimeStitcher experiment. Not the production player.
// In particular, FlowState is OFF: file gyro/exposure synchronization is pending.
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

int main(int argc, char** argv) {
    if (argc != 7) {
        std::cerr << "front.insv back.insv|- calibration.txt camera-name packets-per-lens output-directory\n";
        return 2;
    }
    try {
        Input first(argv[1]);
        std::unique_ptr<Input> second;
        if (std::string(argv[2]) != "-") second = std::make_unique<Input>(argv[2]);
        auto* p0 = first.format->streams[first.video]->codecpar;
        if (second) {
            auto* p1 = second->format->streams[second->video]->codecpar;
            if (p0->width != p1->width || p0->height != p1->height || p0->codec_id != p1->codec_id)
                throw std::runtime_error("Original lens streams differ");
        }
        std::ifstream calibration_file(argv[3]);
        std::string calibration((std::istreambuf_iterator<char>(calibration_file)), std::istreambuf_iterator<char>());
        if (calibration.empty()) throw std::runtime_error("Calibration is empty");
        std::filesystem::path output(argv[6]);
        std::filesystem::create_directories(output);
        int limit = std::stoi(argv[5]);
        if (limit < 1 || limit > 300) throw std::runtime_error("Probe packet limit must be 1..300 per lens");
        ins::InitEnv();
        ins::SetLogLevel(ins::InsLogLevel::VERBOSE);
        ins::CameraInfo camera;
        camera.cameraName = argv[4];
        camera.decode_type = p0->codec_id == AV_CODEC_ID_HEVC ? ins::VideoDecodeType::kH265 : ins::VideoDecodeType::kH264;
        // Hypothesis under test: uncropped original lens streams, one combined
        // calibration string from the captured mobile render configuration.
        int crop_width = p0->width * (!second || std::getenv("INSTA360_RT_PER_LENS_CROP") ? 1 : 2);
        std::cerr << "crop=" << crop_width << "x" << p0->height << std::endl;
        std::cerr << "expected_input_layout=" << (second ? "2 (separate lenses)" : "0 (horizontal merged)") << std::endl;
        camera.SetCalibration({calibration}, crop_width, p0->height, crop_width, p0->height, 0, 0);
        std::mutex mutex;
        std::condition_variable signal;
        int count = 0, error = 0;
        int64_t first_timestamp = 0, last_timestamp = 0;
        auto started = std::chrono::steady_clock::now();
        double first_frame_ms = -1;
        ins::RealTimeStitcher stitcher;
        stitcher.SetCameraInfo(camera);
        stitcher.SetCameraAccessoryType(ins::CameraAccessoryType::kNormal);
        stitcher.SetStitchType(ins::STITCH_TYPE::TEMPLATE);
        stitcher.SetOutputSize(1280, 640);
        stitcher.EnableFlowState(false);
        stitcher.SetVideoDelayMs(0);
        stitcher.SetSoftwareCodecUsage(true,true);
        stitcher.SetStitchStateCallback([&](int code,const char* message) {
            if (code) { std::lock_guard<std::mutex> lock(mutex); error=code; std::cerr << "RT error "<<code<<": "<<(message?message:"")<<std::endl; signal.notify_all(); }
        });
        stitcher.SetStitchRealTimeDataCallback([&](uint8_t* data[4], int strides[4], int width,int height,int format,int64_t timestamp) {
            std::lock_guard<std::mutex> lock(mutex);
            if (count == 0) {
                first_timestamp=timestamp; first_frame_ms=std::chrono::duration<double,std::milli>(std::chrono::steady_clock::now()-started).count();
                std::cerr << "callback=" << width << "x" << height << " format=" << format
                    << " strides=" << strides[0] << "," << strides[1] << "," << strides[2]
                    << " planes=" << (data[0]!=nullptr) << "," << (data[1]!=nullptr) << "," << (data[2]!=nullptr) << std::endl;
            }
            last_timestamp=timestamp;
            if (count % 15 == 0) {
                // Official realtime demo specifies data[0] as packed RGBA and
                // clones a CV_8UC4 image; do not assume this SDK's format int is
                // an AVPixelFormat from our separately linked FFmpeg version.
                if (format != 0 || !data[0] || data[1] || data[2] || strides[0] < width*4) { error=-3; signal.notify_all(); return; }
                SwsContext* scaler=sws_getContext(width,height,AV_PIX_FMT_RGBA,width,height,AV_PIX_FMT_RGB24,SWS_BILINEAR,nullptr,nullptr,nullptr);
                if (!scaler) { error=-1; signal.notify_all(); return; }
                std::vector<uint8_t> rgb(static_cast<size_t>(width)*height*3);
                uint8_t* destination[4]={rgb.data(),nullptr,nullptr,nullptr};
                int destination_strides[4]={width*3,0,0,0};
                int rows=sws_scale(scaler,data,strides,0,height,destination,destination_strides);
                sws_freeContext(scaler);
                if(rows!=height) { error=-2; signal.notify_all(); return; }
                std::ofstream image(output/("frame-"+std::to_string(count)+".rgb"),std::ios::binary);
                image.write(reinterpret_cast<char*>(rgb.data()),rgb.size());
            }
            count++;
            signal.notify_all();
        });
        stitcher.StartStitch();
        Input* inputs[2]={&first,second.get()};
        bool ready[2]={first.next(),second && second->next()};
        int sent[2]={0,0};
        auto feed_started=std::chrono::steady_clock::now();
        while((ready[0]&&sent[0]<limit)||(ready[1]&&sent[1]<limit)) {
            int lens = !ready[0] || sent[0]>=limit ? 1 : !ready[1] || sent[1]>=limit ? 0 : first.time(true)<=second->time(true)?0:1;
            Input& input=*inputs[lens];
            if (sent[lens] == 0) {
                std::cerr << "input lens=" << lens << " size=" << p0->width << "x" << p0->height
                    << " codec=" << avcodec_get_name(p0->codec_id) << " bytes=" << input.packet->size
                    << " pts_us=" << input.time() << " dts_us=" << input.time(true)
                    << " key=" << ((input.packet->flags & AV_PKT_FLAG_KEY) != 0) << std::endl;
            }
            auto due=feed_started+std::chrono::microseconds((std::max)(int64_t(0),input.time(true)));
            std::this_thread::sleep_until(due);
            // MediaSDK 3.1.5 implementation (RVA 0x2f47cc9) accepts only
            // 0x20/0x21/0x22. 0x21 and 0x22 route to separate decoders and
            // synchronize their output by PTS. StreamDelegate's "irrelevant"
            // comment does not describe this MediaSDK implementation.
            stitcher.HandleVideoData(input.packet->data,input.packet->size,input.time(),
                static_cast<uint8_t>(second ? 0x21 + lens : 0x20),lens);
            sent[lens]++;
            ready[lens]=input.next();
            { std::lock_guard<std::mutex> lock(mutex); if(error) break; }
        }
        {
            std::unique_lock<std::mutex> lock(mutex);
            int expected = second ? (std::min)(sent[0],sent[1]) : sent[0];
            signal.wait_for(lock,std::chrono::seconds(8),[&]{return error || count>=expected-3;});
        }
        stitcher.CancelStitch();
        std::lock_guard<std::mutex> lock(mutex);
        std::cout << "packets="<<sent[0]<<","<<sent[1]<<" frames="<<count<<" first_ms="<<first_frame_ms
            <<" first_pts="<<first_timestamp<<" last_pts="<<last_timestamp<<" error="<<error<<std::endl;
        return count>0 && !error ? 0 : 1;
    } catch(const std::exception& error) { std::cerr << error.what()<<std::endl; return 1; }
}
