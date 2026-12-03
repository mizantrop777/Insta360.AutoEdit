#pragma once
// Read-only stabilizer queries, pinned to the SDK validated by MobileApeiSdkContract.
// Runs in a separate worker pass so these queries cannot change analysis pixels.
#include <windows.h>
#include <array>
#include <cmath>
#include <cstdint>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <iomanip>
#include <map>
#include <mutex>
#include <stdexcept>
#include <string>
#include <vector>

class SdkMotionMetadata {
    using Commit=bool(__fastcall*)(void*);
    using Quaternion=void*(__fastcall*)(void*,void*,double);
    using RenderTime=double(__fastcall*)(void*,const void*,bool);
    using FromMs=void*(__fastcall*)(void*,double,int64_t);
    struct Sample { uint64_t frame; int64_t source,gyro; double render; std::array<float,4> q; };
    struct Capture { size_t source_frames; std::vector<Sample> samples; int gyro_type=-1; std::array<double,4> mean{}; std::vector<std::array<double,5>> ahrs; std::vector<std::array<double,2>> parser_times; };
    inline static SdkMotionMetadata* active_=nullptr;
    uintptr_t base_=0;
    void** cell_=nullptr;
    Commit original_=nullptr;
    std::vector<uint64_t> indices_;
    unsigned fps_;
    bool capture_ahrs_;
    std::mutex gate_;
    std::map<void*,Capture> captures_;
    std::string failure_;
    template<class T>static T read(const void*p){T value;std::memcpy(&value,p,sizeof(value));return value;}
    static bool __fastcall observe(void* self) {
        auto* capture=active_;
        bool result=capture->original_(self);
        if(result) {
            std::lock_guard<std::mutex> lock(capture->gate_);
            try { capture->collect(self); }
            catch(const std::exception& e){capture->failure_=e.what();}
            catch(...){capture->failure_="Unknown SDK motion capture failure";}
        }
        return result;
    }
    void collect(void* self) {
        if(read<uintptr_t>(self)!=base_+0x588f4b0)throw std::runtime_error("Unsupported motion stabilizer instance");
        auto* converter=read<const unsigned char*>(static_cast<unsigned char*>(self)+0x38);
        if(!converter||read<uintptr_t>(converter)!=base_+0x58da8f0)throw std::runtime_error("Unsupported motion time converter");
        auto* table=read<const unsigned char*>(converter+8);
        auto count=table?read<size_t>(table+24):0;
        if(!count||count>10000000||indices_.back()>=count)throw std::runtime_error("Motion frame indices exceed SDK video timeline");
        auto fromMs=reinterpret_cast<FromMs>(base_+0x40e9410);
        auto renderTime=reinterpret_cast<RenderTime>(base_+0x3a7fa30);
        auto quaternion=reinterpret_cast<Quaternion>(base_+0x3a7d7b0);
        Capture output{count,{}};output.samples.reserve(indices_.size());
        for(auto index:indices_){
            Sample sample{};sample.frame=index;
            sample.source=static_cast<int64_t>(static_cast<double>(index)/fps_*1000.0);
            alignas(8) std::array<unsigned char,56> timed{};
            fromMs(timed.data()+8,static_cast<double>(sample.source),9000000);
            fromMs(timed.data()+32,-1.0,9000000);
            sample.render=renderTime(self,timed.data(),false);
            if(!std::isfinite(sample.render)||sample.render<=static_cast<double>(INT64_MIN)||sample.render>=static_cast<double>(INT64_MAX))
                throw std::runtime_error("Nonfinite/out-of-range SDK gyro timestamp");
            sample.gyro=static_cast<int64_t>(sample.render);
            quaternion(self,sample.q.data(),static_cast<double>(sample.gyro));
            double norm=0;
            for(auto x:sample.q){if(!std::isfinite(x))throw std::runtime_error("Nonfinite SDK quaternion");norm+=double(x)*x;}
            if(norm<1e-12)throw std::runtime_error("Zero SDK quaternion");
            output.samples.push_back(sample);
        }

        if(capture_ahrs_){
            using TimeItem=const double*(__fastcall*)(const void*,size_t);
            auto timeItem=reinterpret_cast<TimeItem>(base_+0x3a77240);
            output.parser_times.reserve(count);
            for(size_t i=0;i<count;++i){
                double pts=*timeItem(table,i);
                if(!std::isfinite(pts)||(i&&pts<output.parser_times.back()[0]))throw std::runtime_error("Invalid SDK source PTS timeline");
                // Original FrameTimeEntity first int is the file/group index,
                // zero for this single original. It is not the sample number.
                alignas(8) std::array<unsigned char,56> timed{};
                fromMs(timed.data()+8,pts,9000000);fromMs(timed.data()+32,-1.0,9000000);
                double gyro=renderTime(self,timed.data(),false);
                if(!std::isfinite(gyro))throw std::runtime_error("Invalid SDK Parser gyro time");
                output.parser_times.push_back({pts,gyro});
            }
            auto* res=read<const unsigned char*>(static_cast<unsigned char*>(self)+0x28);
            if(!res)throw std::runtime_error("Missing SDK stabilizer resource");
            output.gyro_type=read<int>(res+0x224);
            if(output.gyro_type<0||output.gyro_type>65535)throw std::runtime_error("Invalid SDK gyro type");
            std::memcpy(output.mean.data(),res+0x150,32);
            auto* times=read<const unsigned char*>(res+0x1d0);
            auto* quats=read<const unsigned char*>(res+0x1b0);
            if(!times||!quats)throw std::runtime_error("Missing SDK AHRS tables");
            auto count=read<size_t>(times+24),qcount=read<size_t>(quats+24),capacity=read<size_t>(quats+16),start=read<size_t>(quats+32);
            auto* buffer=read<const unsigned char*>(quats+8);
            if(count<1||count!=qcount||count>3000000||capacity<count||start>=capacity||!buffer)throw std::runtime_error("Invalid SDK AHRS tables");
            using Item=const double*(__fastcall*)(const void*,size_t);
            auto item=reinterpret_cast<Item>(base_+0x3a77240);output.ahrs.reserve(count);
            for(size_t i=0;i<count;++i){
                std::array<double,5> value{};value[0]=*item(times,i);
                std::memcpy(value.data()+1,buffer+32*((start+i)%capacity),32);
                for(auto number:value)if(!std::isfinite(number))throw std::runtime_error("Nonfinite SDK AHRS sample");
                if(i&&value[0]<=output.ahrs.back()[0])throw std::runtime_error("Unordered SDK AHRS time");
                output.ahrs.push_back(value);
            }
        }
        captures_[self]=std::move(output);
    }
public:
    SdkMotionMetadata(const uint64_t* frames,int count,int fps,bool capture_ahrs=false):fps_(fps),capture_ahrs_(capture_ahrs){
        if(!frames||count<1||count>100000||fps<1||fps>1000)throw std::invalid_argument("Invalid motion metadata request");
        indices_.assign(frames,frames+count);
        for(size_t i=1;i<indices_.size();++i)if(indices_[i]<=indices_[i-1])throw std::invalid_argument("Motion indices must increase");
        base_=reinterpret_cast<uintptr_t>(GetModuleHandleW(L"MediaSDK.dll"));
        if(!base_)throw std::runtime_error("MediaSDK not loaded for motion capture");
        auto* dos=reinterpret_cast<const IMAGE_DOS_HEADER*>(base_);
        auto* nt=reinterpret_cast<const IMAGE_NT_HEADERS64*>(base_+dos->e_lfanew);
        if(nt->OptionalHeader.SizeOfImage<0x58da918)throw std::runtime_error("Unsupported SDK motion image");
        auto* vtable=reinterpret_cast<uintptr_t*>(base_+0x588f4b0);
        if(vtable[3]!=base_+0x3a7d7b0||vtable[9]!=base_+0x3a7fa30||vtable[41]!=base_+0x3a79f70||active_)
            throw std::runtime_error("Unsupported SDK motion dispatch");
        cell_=reinterpret_cast<void**>(vtable+41);original_=reinterpret_cast<Commit>(*cell_);
        DWORD protection;
        if(!VirtualProtect(cell_,sizeof(void*),PAGE_READWRITE,&protection))throw std::runtime_error("Cannot attach SDK motion capture");
        active_=this;*cell_=reinterpret_cast<void*>(&observe);
        DWORD ignored;VirtualProtect(cell_,sizeof(void*),protection,&ignored);
    }
    ~SdkMotionMetadata(){
        if(active_!=this)return;
        DWORD protection,ignored;
        if(VirtualProtect(cell_,sizeof(void*),PAGE_READWRITE,&protection)){
            *cell_=reinterpret_cast<void*>(original_);VirtualProtect(cell_,sizeof(void*),protection,&ignored);
        }
        active_=nullptr;
    }
    void write(const char* directory){
        std::lock_guard<std::mutex> lock(gate_);
        if(!failure_.empty())throw std::runtime_error(failure_);
        if(captures_.size()!=1)throw std::runtime_error("Expected one uniquely identified SDK motion stabilizer");
        auto& result=captures_.begin()->second;
        std::ofstream output(std::filesystem::u8path(directory)/"forward-motion.json",std::ios::binary);
        output<<std::setprecision(17)<<"{\"schema\":1,\"provider\":\"sdk-native-mobile-timeline-v1\",\"roundedFps\":"<<fps_
            <<",\"sourceFrameCount\":"<<result.source_frames
            <<",\"quaternionLayout\":\"raw-sdk-float4\",\"samples\":[";
        if(capture_ahrs_){
            std::ofstream timeline(std::filesystem::u8path(directory)/"forward-parser-timeline.bin",std::ios::binary);
            const char ptsMagic[8]={'I','A','P','T','S','1',0,0};uint64_t ptsCount=result.parser_times.size();
            timeline.write(ptsMagic,8);timeline.write(reinterpret_cast<const char*>(&ptsCount),8);
            timeline.write(reinterpret_cast<const char*>(result.parser_times.data()),static_cast<std::streamsize>(ptsCount*16));timeline.flush();
            if(!timeline)throw std::runtime_error("Cannot save SDK Parser timeline");
            std::ofstream ahrs(std::filesystem::u8path(directory)/"forward-ahrs.bin",std::ios::binary);
            const char magic[8]={'I','A','A','H','R','S','1',0};uint64_t count=result.ahrs.size();int32_t type=result.gyro_type,reserved=0;
            ahrs.write(magic,8);ahrs.write(reinterpret_cast<const char*>(&count),8);ahrs.write(reinterpret_cast<const char*>(&type),4);
            ahrs.write(reinterpret_cast<const char*>(&reserved),4);ahrs.write(reinterpret_cast<const char*>(result.mean.data()),32);
            ahrs.write(reinterpret_cast<const char*>(result.ahrs.data()),static_cast<std::streamsize>(count*40));ahrs.flush();
            if(!ahrs)throw std::runtime_error("Cannot save SDK AHRS state");
        }
        bool first=true;
        for(auto& s:result.samples){
            if(!first)output<<',';first=false;
            output<<"{\"frameIndex\":"<<s.frame<<",\"sourceTimestampMs\":"<<s.source<<",\"renderTimeMs\":"<<s.render
                <<",\"gyroTimestampMs\":"<<s.gyro<<",\"rawQuaternion\":[";
            for(unsigned j=0;j<4;++j){if(j)output<<',';output<<s.q[j];}output<<"]}";
        }
        output<<"]}\n";output.flush();
        if(!output)throw std::runtime_error("Cannot save SDK motion metadata");
    }
    SdkMotionMetadata(const SdkMotionMetadata&)=delete;
    SdkMotionMetadata& operator=(const SdkMotionMetadata&)=delete;
};
