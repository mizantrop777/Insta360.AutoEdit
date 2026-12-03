// Research only. Observe existing SDK call sites; no phone process or image edits.
#pragma once
#include <windows.h>
#include <array>
#include <cstdint>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <iomanip>
#include <mutex>
#include <sstream>
#include <stdexcept>
#include <vector>
class SdkFlowstateTrace {
    using Call=void(__fastcall*)(void*,void*,const double*,const double*,const double*,unsigned char,const double*,const double*);
    inline static SdkFlowstateTrace*active_=nullptr;
    Call original_=nullptr;
    unsigned char*relay_=nullptr;
    std::array<unsigned char*,2>sites_{};
    std::array<std::array<unsigned char,5>,2>saved_{};
    unsigned installed_=0,count_=0;
    std::filesystem::path directory_;
    std::ofstream index_;
    std::mutex gate_;
    template<class T>static T read(const void*p){T v;std::memcpy(&v,p,sizeof(v));return v;}
    void blob(const std::string&name,const void*data,size_t size){
        std::ofstream f(directory_/name,std::ios::binary);if(!f)throw std::runtime_error("Cannot save FlowState trace");
        f.write(static_cast<const char*>(data),size);if(!f)throw std::runtime_error("FlowState trace write failed");
    }
    static void __fastcall observe(void*self,void*out,const double*q1,const double*q2,const double*q3,unsigned char sweep,const double*scale,const double*translation){
        auto*t=active_;auto*b=static_cast<unsigned char*>(self);
        std::unique_lock<std::mutex>lock(t->gate_);
        const unsigned number=t->count_++;
        std::ostringstream name;name<<std::setw(3)<<std::setfill('0')<<number;auto stem=name.str();
        if(number<128){
            auto tb=read<const char*>(b+208),te=read<const char*>(b+216);
            auto qb=read<const char*>(b+232),qe=read<const char*>(b+240);
            if(!tb||!qb||te-tb!=51*8||qe-qb!=51*32)throw std::runtime_error("Unexpected FlowState input vector shape");
            t->blob(stem+"-times-f64.bin",tb,51*8);t->blob(stem+"-quats-f64.bin",qb,51*32);
            std::array<double,16>input{};
            std::memcpy(input.data(),q1,32);std::memcpy(input.data()+4,q2,32);std::memcpy(input.data()+8,q3,32);
            std::memcpy(input.data()+12,scale,16);std::memcpy(input.data()+14,translation,16);
            t->blob(stem+"-call-f64.bin",input.data(),sizeof(input));
            t->blob(stem+"-initial-params.bin",b+272,168);
        }
        t->original_(self,out,q1,q2,q3,sweep,scale,translation);
        if(number<128){
            t->blob(stem+"-params.bin",b+272,168);
            t->index_<<"{\"sequence\":"<<number<<",\"stem\":\""<<stem<<"\",\"sweep\":"<<unsigned(sweep)
                <<",\"sourceWidth\":"<<read<int>(b+160)<<",\"sourceHeight\":"<<read<int>(b+164)<<",\"quaternionCount\":51}\n";
            t->index_.flush();
        }
    }
    void restore()noexcept{
        while(installed_){unsigned i=--installed_;DWORD prior,ignored;
            if(VirtualProtect(sites_[i],5,PAGE_EXECUTE_READWRITE,&prior)){
                std::memcpy(sites_[i],saved_[i].data(),5);VirtualProtect(sites_[i],5,prior,&ignored);FlushInstructionCache(GetCurrentProcess(),sites_[i],5);
            }
        }
        if(relay_)VirtualFree(relay_,0,MEM_RELEASE);relay_=nullptr;
        if(active_==this)active_=nullptr;
    }
public:
    SdkFlowstateTrace(){
        auto*path=_wgetenv(L"INSTA360_SDK_FLOWSTATE_TRACE");if(!path||!*path)return;
        directory_=path;std::filesystem::create_directories(directory_);index_.open(directory_/"index.jsonl");
        if(!index_)throw std::runtime_error("Cannot open FlowState trace index");
        auto*base=reinterpret_cast<unsigned char*>(GetModuleHandleW(L"MediaSDK.dll"));if(!base)throw std::runtime_error("SDK not loaded");
        original_=reinterpret_cast<Call>(base+0x3eba3c0);
        const size_t offsets[]={0x3ebb188,0x3ebb65b};
        for(unsigned i=0;i<2;++i){
            sites_[i]=base+offsets[i];std::memcpy(saved_[i].data(),sites_[i],5);
            if(sites_[i][0]!=0xe8||sites_[i]+5+read<int32_t>(sites_[i]+1)!=reinterpret_cast<unsigned char*>(original_))
                throw std::runtime_error("Unsupported FlowState call site");
        }
        const auto*nt=reinterpret_cast<const IMAGE_NT_HEADERS64*>(base+reinterpret_cast<const IMAGE_DOS_HEADER*>(base)->e_lfanew);
        uintptr_t start=(reinterpret_cast<uintptr_t>(base)+nt->OptionalHeader.SizeOfImage+65535)&~uintptr_t(65535);
        for(unsigned i=0;i<4096&&!relay_;++i)relay_=static_cast<unsigned char*>(VirtualAlloc(reinterpret_cast<void*>(start+uintptr_t(i)*65536),65536,MEM_COMMIT|MEM_RESERVE,PAGE_READWRITE));
        if(!relay_)throw std::runtime_error("Cannot allocate near FlowState observer relay");
        try{
            relay_[0]=0xff;relay_[1]=0x25;std::memset(relay_+2,0,4);void*fn=reinterpret_cast<void*>(&observe);std::memcpy(relay_+6,&fn,8);
            DWORD prior,ignored;if(!VirtualProtect(relay_,65536,PAGE_EXECUTE_READ,&prior))throw std::runtime_error("Cannot protect FlowState relay");
            FlushInstructionCache(GetCurrentProcess(),relay_,14);active_=this;
            for(unsigned i=0;i<2;++i){
                auto delta=reinterpret_cast<intptr_t>(relay_)-reinterpret_cast<intptr_t>(sites_[i]+5);
                if(delta<INT32_MIN||delta>INT32_MAX)throw std::runtime_error("FlowState relay out of range");
                if(!VirtualProtect(sites_[i],5,PAGE_EXECUTE_READWRITE,&prior))throw std::runtime_error("Cannot install FlowState observer");
                int32_t relative=static_cast<int32_t>(delta);sites_[i][0]=0xe8;std::memcpy(sites_[i]+1,&relative,4);++installed_;
                VirtualProtect(sites_[i],5,prior,&ignored);FlushInstructionCache(GetCurrentProcess(),sites_[i],5);
            }
        }catch(...){restore();throw;}
    }
    ~SdkFlowstateTrace(){
        const bool enabled=relay_!=nullptr;restore();
        if(enabled){bool exact=true;for(unsigned i=0;i<2;++i)exact=exact&&!std::memcmp(sites_[i],saved_[i].data(),5);
            std::ofstream f(directory_/"restoration.json");f<<"{\"callSitesRestored\":"<<(exact?"true":"false")<<",\"observedCalls\":"<<count_<<'}';}
    }
    SdkFlowstateTrace(const SdkFlowstateTrace&)=delete;
    SdkFlowstateTrace&operator=(const SdkFlowstateTrace&)=delete;
};
