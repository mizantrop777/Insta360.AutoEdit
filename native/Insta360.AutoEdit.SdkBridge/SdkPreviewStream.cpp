// File playback through the proven layout-0 SDK path. No intermediate video file.
#include "SdkRealtimeInput.h"
#include <windows.h>
#include <io.h>
#undef ERROR
extern "C" {
#include <libavcodec/avcodec.h>
#include <libavutil/opt.h>
#include <libavutil/spherical.h>
#include <libavutil/stereo3d.h>
}

static HANDLE mediaPipe=INVALID_HANDLE_VALUE;
struct Output {
    HANDLE pipe=INVALID_HANDLE_VALUE;
    AVFormatContext* mux=nullptr; AVCodecContext* encoder=nullptr;
    AVIOContext* io=nullptr; AVFrame* frame=nullptr; AVPacket* packet=av_packet_alloc();
    SwsContext* scaler=nullptr; AVStream* stream=nullptr; AVStream* audio=nullptr;
    int64_t origin=-1, last=-1; int frames=0; bool failed=false;
    std::mutex mutex;
    static int write(void* opaque,const uint8_t* bytes,int count) {
        auto& self=*static_cast<Output*>(opaque); DWORD written=0;
        if(!WriteFile(self.pipe,bytes,count,&written,nullptr)||written!=DWORD(count)) {self.failed=true;return AVERROR(EIO);}
        return count;
    }
    Output(const char* path, AVRational fps, AVStream* sourceAudio) {
        pipe=mediaPipe;
        if(pipe==INVALID_HANDLE_VALUE)throw std::runtime_error("Preview pipe unavailable: Windows error "+std::to_string(GetLastError()));
        const AVCodec* codec=avcodec_find_encoder(AV_CODEC_ID_MPEG4);
        if(!codec)throw std::runtime_error("MPEG4 preview encoder unavailable");
        encoder=avcodec_alloc_context3(codec); encoder->width=1280;encoder->height=640;
        encoder->pix_fmt=AV_PIX_FMT_YUV420P;encoder->time_base=av_inv_q(fps);
        encoder->framerate=fps;encoder->bit_rate=6000000;encoder->gop_size=15;
        encoder->max_b_frames=0;encoder->flags|=AV_CODEC_FLAG_GLOBAL_HEADER;
        encoder->thread_count=2;
        if(avcodec_open2(encoder,codec,nullptr)<0)throw std::runtime_error("Preview encoder initialization failed");
        if(avformat_alloc_output_context2(&mux,nullptr,"mp4",nullptr)<0)throw std::runtime_error("Preview muxer unavailable");
        mux->strict_std_compliance=FF_COMPLIANCE_UNOFFICIAL;
        stream=avformat_new_stream(mux,nullptr);stream->time_base=encoder->time_base;
        avcodec_parameters_from_context(stream->codecpar,encoder);
        auto* side=av_packet_side_data_new(&stream->codecpar->coded_side_data,&stream->codecpar->nb_coded_side_data,
            AV_PKT_DATA_SPHERICAL,sizeof(AVSphericalMapping),0);
        if(!side)throw std::bad_alloc();
        auto* sphere=reinterpret_cast<AVSphericalMapping*>(side->data);
        memset(sphere,0,sizeof(*sphere));sphere->projection=AV_SPHERICAL_EQUIRECTANGULAR;
        auto* stereoSide=av_packet_side_data_new(&stream->codecpar->coded_side_data,&stream->codecpar->nb_coded_side_data,
            AV_PKT_DATA_STEREO3D,sizeof(AVStereo3D),0);
        if(!stereoSide)throw std::bad_alloc();
        auto* stereo=reinterpret_cast<AVStereo3D*>(stereoSide->data);
        memset(stereo,0,sizeof(*stereo));stereo->type=AV_STEREO3D_2D;
        io=avio_alloc_context(static_cast<unsigned char*>(av_malloc(32768)),32768,1,this,nullptr,write,nullptr);
        mux->pb=io;mux->flags|=AVFMT_FLAG_CUSTOM_IO;mux->max_interleave_delta=100000;
        if(sourceAudio) {
            audio=avformat_new_stream(mux,nullptr);audio->time_base=sourceAudio->time_base;
            avcodec_parameters_copy(audio->codecpar,sourceAudio->codecpar);audio->codecpar->codec_tag=0;
        }
        AVDictionary* options=nullptr;
        av_dict_set(&options,"movflags","empty_moov+frag_keyframe+default_base_moof",0);
        // Short fragments keep first-picture latency independent of recording length.
        av_dict_set(&options,"frag_duration","100000",0);
        int result=avformat_write_header(mux,&options);av_dict_free(&options);
        if(result<0)throw std::runtime_error("Preview stream header failed");
        avio_flush(io);
        frame=av_frame_alloc();frame->format=encoder->pix_fmt;frame->width=1280;frame->height=640;
        if(av_frame_get_buffer(frame,32)<0)throw std::bad_alloc();
    }
    void receive() {
        while(avcodec_receive_packet(encoder,packet)==0) {
            av_packet_rescale_ts(packet,encoder->time_base,stream->time_base);packet->stream_index=stream->index;
            if(av_interleaved_write_frame(mux,packet)<0)failed=true;
            av_packet_unref(packet);
        }
        avio_flush(io);
    }
    void image(uint8_t* data[4],int strides[4],int w,int h,int format,int64_t timestamp,int64_t requested) {
        std::lock_guard<std::mutex> guard(mutex);
        if(failed||timestamp<requested)return;
        if(format!=0||!data[0]||data[1]||data[2]||strides[0]<w*4){failed=true;return;}
        if(origin<0)origin=requested;
        int64_t pts=av_rescale_q(timestamp-origin,AVRational{1,1000000},encoder->time_base);
        if(pts<=last)return;
        scaler=sws_getCachedContext(scaler,w,h,AV_PIX_FMT_RGBA,1280,640,encoder->pix_fmt,SWS_BILINEAR,nullptr,nullptr,nullptr);
        if(!scaler||av_frame_make_writable(frame)<0){failed=true;return;}
        sws_scale(scaler,data,strides,0,h,frame->data,frame->linesize);frame->pts=pts;last=pts;
        if(avcodec_send_frame(encoder,frame)<0){failed=true;return;}
        receive();
        if(frames++==0)std::cerr<<"FIRST_FRAME source_us="<<timestamp<<std::endl;
    }
    void sound(AVPacket* sound,AVRational sourceTime,int64_t requested) {
        if(!audio)return;
        std::lock_guard<std::mutex> guard(mutex);if(failed)return;
        int64_t originPts=av_rescale_q(requested,AVRational{1,1000000},sourceTime);
        if(sound->pts==AV_NOPTS_VALUE||sound->pts<originPts)return;
        sound->pts-=originPts;if(sound->dts!=AV_NOPTS_VALUE)sound->dts-=originPts;
        av_packet_rescale_ts(sound,sourceTime,audio->time_base);sound->stream_index=audio->index;
        if(av_interleaved_write_frame(mux,sound)<0)failed=true;
    }
    ~Output() {
        if(encoder&&mux&&!failed){avcodec_send_frame(encoder,nullptr);receive();av_write_trailer(mux);}
        sws_freeContext(scaler);av_frame_free(&frame);av_packet_free(&packet);avcodec_free_context(&encoder);
        avformat_free_context(mux);
        if(io){av_freep(&io->buffer);avio_context_free(&io);}
        if(pipe!=INVALID_HANDLE_VALUE)CloseHandle(pipe);
    }
};

int wmain(int argc,wchar_t**wide) {
    std::vector<std::string> arguments;
    std::vector<char*> narrow;
    for(int index=0;index<argc;++index) {
        int size=WideCharToMultiByte(CP_UTF8,WC_ERR_INVALID_CHARS,wide[index],-1,nullptr,0,nullptr,nullptr);
        if(size<=0)return 2;
        std::string value(size,'\0');
        WideCharToMultiByte(CP_UTF8,WC_ERR_INVALID_CHARS,wide[index],-1,value.data(),size,nullptr,nullptr);
        value.pop_back();arguments.push_back(std::move(value));
    }
    for(auto& value:arguments)narrow.push_back(value.data());
    char** argv=narrow.data();
    if(argc!=5){std::cerr<<"input.lrv pipe start-us accessory; stdin=camera-name newline calibration\n";return 2;}
    try {
        // The inherited stdout pipe carries media only. SDK/C-runtime logging
        // is redirected to stderr before SDK initialization; no named-pipe ACLs.
        mediaPipe=GetStdHandle(STD_OUTPUT_HANDLE);
        HANDLE mediaCopy=INVALID_HANDLE_VALUE;
        if(!DuplicateHandle(GetCurrentProcess(),mediaPipe,GetCurrentProcess(),&mediaCopy,0,FALSE,DUPLICATE_SAME_ACCESS))
            throw std::runtime_error("Cannot own media pipe");
        mediaPipe=mediaCopy;
        _dup2(_fileno(stderr),_fileno(stdout));SetStdHandle(STD_OUTPUT_HANDLE,GetStdHandle(STD_ERROR_HANDLE));
        std::string cameraName,calibration;std::getline(std::cin,cameraName);std::getline(std::cin,calibration);
        if(cameraName.empty()||calibration.empty())throw std::runtime_error("Recording calibration missing");
        int64_t start=std::stoll(argv[3]);if(start<0)throw std::runtime_error("Invalid seek");
        Input input(argv[1]);
        if(start>0){
            int64_t ts=av_rescale_q(start,AVRational{1,1000000},input.format->streams[input.video]->time_base);
            if(av_seek_frame(input.format,input.video,ts,AVSEEK_FLAG_BACKWARD)<0)throw std::runtime_error("Seek failed");
            av_bsf_flush(input.filter);
        }
        AVRational fps=av_guess_frame_rate(input.format,input.format->streams[input.video],nullptr);
        if(fps.num<=0||fps.den<=0)throw std::runtime_error("Unknown recording frame rate");
        AVFormatContext* soundInput=nullptr;int audioIndex=-1;
        if(avformat_open_input(&soundInput,argv[1],nullptr,nullptr)>=0 && avformat_find_stream_info(soundInput,nullptr)>=0)
            audioIndex=av_find_best_stream(soundInput,AVMEDIA_TYPE_AUDIO,-1,-1,nullptr,0);
        if(audioIndex>=0&&start>0)
            av_seek_frame(soundInput,audioIndex,av_rescale_q(start,AVRational{1,1000000},soundInput->streams[audioIndex]->time_base),AVSEEK_FLAG_BACKWARD);
        struct AudioOwner {AVFormatContext*& p;~AudioOwner(){avformat_close_input(&p);}} audioOwner{soundInput};
        Output output(argv[2],fps,audioIndex>=0?soundInput->streams[audioIndex]:nullptr);
        AVPacket* sound=av_packet_alloc();bool soundReady=false,soundDone=audioIndex<0;
        struct PacketOwner {AVPacket*& p;~PacketOwner(){av_packet_free(&p);}} packetOwner{sound};
        ins::InitEnv(); ins::SetLogLevel(ins::InsLogLevel::ERR);
        ins::CameraInfo camera;camera.cameraName=cameraName;
        auto* parameters=input.format->streams[input.video]->codecpar;
        camera.decode_type=parameters->codec_id==AV_CODEC_ID_HEVC?ins::VideoDecodeType::kH265:ins::VideoDecodeType::kH264;
        camera.SetCalibration({calibration},parameters->width,parameters->height,parameters->width,parameters->height,0,0);
        ins::RealTimeStitcher stitcher;
        stitcher.SetCameraInfo(camera);stitcher.SetCameraAccessoryType(static_cast<ins::CameraAccessoryType>(std::stoi(argv[4])));
        stitcher.SetStitchType(ins::STITCH_TYPE::TEMPLATE);stitcher.SetOutputSize(1280,640);
        stitcher.EnableFlowState(false);stitcher.SetVideoDelayMs(0);stitcher.SetSoftwareCodecUsage(true,true);
        std::atomic<int> error=0;
        stitcher.SetStitchStateCallback([&](int code,const char* message){if(code){error=code;std::cerr<<"SDK "<<code<<" "<<(message?message:"")<<std::endl;}});
        stitcher.SetStitchRealTimeDataCallback([&](uint8_t* d[4],int s[4],int w,int h,int f,int64_t t){output.image(d,s,w,h,f,t,start);});
        stitcher.StartStitch();auto clock=std::chrono::steady_clock::now();int64_t first=-1;
        while(input.next()) {
            int64_t decode=input.time(true);if(first<0)first=decode;
            // Decode keyframe preroll immediately; thereafter feed in real time.
            auto due=clock+std::chrono::microseconds((std::max)(int64_t(0),decode-(std::max)(first,start)-200000));
            std::this_thread::sleep_until(due);
            {std::lock_guard<std::mutex> lock(output.mutex);if(output.failed)break;}
            if(error)break;
            auto now=std::chrono::steady_clock::now();
            if(now-due>std::chrono::milliseconds(500))clock+=now-due;
            stitcher.HandleVideoData(input.packet->data,input.packet->size,input.time(),0x20,0);
            while(!soundDone) {
                if(!soundReady) {
                    av_packet_unref(sound);
                    int code=av_read_frame(soundInput,sound);
                    if(code<0){soundDone=true;break;}
                    if(sound->stream_index!=audioIndex)continue;
                    soundReady=true;
                }
                int64_t at=av_rescale_q(sound->pts,soundInput->streams[audioIndex]->time_base,AVRational{1,1000000});
                if(at>decode)break;
                output.sound(sound,soundInput->streams[audioIndex]->time_base,start);soundReady=false;
            }
        }
        std::this_thread::sleep_for(std::chrono::milliseconds(750));stitcher.CancelStitch();
        std::cerr<<"FRAMES "<<output.frames<<" error="<<error<<std::endl;
        return output.frames>0&&!error?0:1;
    }catch(const std::exception&error){std::cerr<<error.what()<<std::endl;return 1;}
}
