#pragma once
// Isolated probe observer at offline RenderToSample. No SDK file is modified.
#include <windows.h>
#include <intrin.h>
#include <cstdint>
#include <array>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <mutex>
#include <string>
#include <stdexcept>
#include <vector>
class SdkPixelTrace {
    using Render=bool(__fastcall*)(void*,const void*,void*);
    using Convert=bool(__fastcall*)(const void*,void*,int);
    inline static SdkPixelTrace* active_=nullptr;
    unsigned char* entry_=nullptr;unsigned char* thunk_=nullptr;unsigned char* format_=nullptr;
    std::array<unsigned char,16>saved_{};std::filesystem::path directory_;
    unsigned count_=0;std::mutex gate_;Convert convert_=nullptr;bool nv12_=false;
    std::vector<std::vector<char>> retained_rgba_;
    template<class T>static T read(const void*p){T v;std::memcpy(&v,p,sizeof(v));return v;}
    static void jump(unsigned char*p,const void*t){const unsigned char op[]={0xff,0x25,0,0,0,0};std::memcpy(p,op,6);std::memcpy(p+6,&t,8);}
    void capture(const unsigned char*f,const std::vector<char>&rgba,int before,uintptr_t caller){
        int w=read<int>(f+104),h=read<int>(f+108),fmt=read<int>(f+116);
        auto prefix=directory_/std::to_string(count_++);std::ofstream meta(prefix.wstring()+L".json");
        meta<<"{\"width\":"<<w<<",\"height\":"<<h<<",\"format\":"<<fmt
            <<",\"callerRva\":"<<caller<<",\"inputFormatBeforeRender\":"<<before<<",\"colorRange\":"<<read<int>(f+320)<<",\"colorSpace\":"<<read<int>(f+332)
            <<",\"colorPrimaries\":"<<read<int>(f+324)<<",\"colorTrc\":"<<read<int>(f+328)<<",\"lineSizes\":[";
        for(int i=0;i<3;++i){if(i)meta<<',';meta<<read<int>(f+64+4*i);}meta<<"]}";
        std::ofstream planes(prefix.wstring()+L".planes",std::ios::binary);
        int channels=fmt==23?2:fmt==0?3:fmt==26||fmt==28?1:0;
        for(int i=0;i<channels;++i){int rows=i?h/2:h,n=(fmt==26||fmt==28)?w*4:(fmt==0&&i)?w/2:w;
            auto*data=read<const char*>(f+8*i);int pitch=read<int>(f+64+4*i);
            if(!data||pitch<n)throw std::runtime_error("Unsupported pixel stride");
            for(int row=0;row<rows;++row)planes.write(data+static_cast<size_t>(row)*pitch,n);
        }
        std::ofstream output(prefix.wstring()+L".rgba",std::ios::binary);output.write(rgba.data(),rgba.size());
    }
    static bool __fastcall observe(void*self,const void*shared,void*callback){
        uintptr_t caller=reinterpret_cast<uintptr_t>(_ReturnAddress())-reinterpret_cast<uintptr_t>(GetModuleHandleW(L"MediaSDK.dll"));
        auto*t=active_;auto*input_sample=read<unsigned char*>(shared);
        auto*input_frame=input_sample?read<unsigned char*>(input_sample+16):nullptr;
        int before=input_frame?read<int>(input_frame+116):-1;
        bool result=reinterpret_cast<Render>(t->thunk_)(self,shared,callback);
        if(!result)return result;
        auto*sample=read<unsigned char*>(shared);if(!sample)return result;
        auto*f=read<unsigned char*>(sample+16);if(!f)return result;
        int w=read<int>(f+104),h=read<int>(f+108),fmt=read<int>(f+116);
        if(w!=1280||h!=640)return result;
        if(t->nv12_ && (before!=23 || caller!=0x2f2eb55))
            throw std::runtime_error("Unexpected NV12 request path");
        if(fmt!=0&&fmt!=23&&fmt!=26&&fmt!=28)throw std::runtime_error("Unsupported final frame format");
        std::lock_guard<std::mutex>lock(t->gate_);if(t->count_>=128)return result;
        const void*frame_shared[]={f,nullptr};std::vector<char>rgba(static_cast<size_t>(w)*h*4);
        if(!t->convert_(frame_shared,rgba.data(),w*4))throw std::runtime_error("Native RGBA conversion failed");
        t->capture(f,rgba,before,caller);
        if(fmt!=26){
            // The PNG consumer expects RGBA. Keep its data alive until after the
            // stitcher is destroyed. AVFrame buf refs still own the original YUV.
            t->retained_rgba_.push_back(std::move(rgba));auto*data=t->retained_rgba_.back().data();
            std::memcpy(f,&data,8);int stride=w*4,format=26;
            std::memcpy(f+64,&stride,4);std::memcpy(f+116,&format,4);
        }
        return result;
    }
public:
    SdkPixelTrace(){
        const wchar_t*path=_wgetenv(L"INSTA360_SDK_PIXEL_TRACE");if(!path||!*path)return;
        directory_=path;std::filesystem::create_directories(directory_);
        auto*base=reinterpret_cast<unsigned char*>(GetModuleHandleW(L"MediaSDK.dll"));if(!base)throw std::runtime_error("SDK not loaded");
        entry_=base+0x318d090;
        const unsigned char sig[]={0x48,0x89,0x5c,0x24,0x20,0x55,0x56,0x57,0x48,0x8d,0xac,0x24,0x50,0xff,0xff,0xff};
        if(std::memcmp(entry_,sig,16))throw std::runtime_error("Unsupported offline RenderToSample");
        convert_=reinterpret_cast<Convert>(base+0x301e2e0);
        const unsigned char csig[]={0x48,0x89,0x5c,0x24,0x20,0x55,0x56,0x57};
        if(std::memcmp(reinterpret_cast<const void*>(convert_),csig,8))throw std::runtime_error("Unsupported pixel converter");
        auto*request=base+0x2f2eaae;const unsigned char fsig[]={0x41,0xb9,0x1a,0,0,0};
        bool nv12=nv12_=_wgetenv(L"INSTA360_SDK_NV12_READBACK")!=nullptr;
        if(nv12&&std::memcmp(request,fsig,6))throw std::runtime_error("Unsupported offline readback request");
        std::memcpy(saved_.data(),entry_,16);thunk_=static_cast<unsigned char*>(VirtualAlloc(nullptr,64,MEM_COMMIT|MEM_RESERVE,PAGE_EXECUTE_READWRITE));
        if(!thunk_)throw std::runtime_error("Pixel trace allocation failed");std::memcpy(thunk_,entry_,16);jump(thunk_+16,entry_+16);
        DWORD prior;if(!VirtualProtect(entry_,16,PAGE_EXECUTE_READWRITE,&prior)){VirtualFree(thunk_,0,MEM_RELEASE);thunk_=nullptr;throw std::runtime_error("Pixel trace install failed");}
        active_=this;jump(entry_,reinterpret_cast<const void*>(&observe));DWORD ignored;VirtualProtect(entry_,16,prior,&ignored);FlushInstructionCache(GetCurrentProcess(),entry_,16);
        if(nv12){
            auto*byte=request+2;
            if(!VirtualProtect(byte,1,PAGE_EXECUTE_READWRITE,&prior)){
                if(VirtualProtect(entry_,16,PAGE_EXECUTE_READWRITE,&prior)){
                    std::memcpy(entry_,saved_.data(),16);VirtualProtect(entry_,16,prior,&ignored);
                    FlushInstructionCache(GetCurrentProcess(),entry_,16);
                }
                active_=nullptr;VirtualFree(thunk_,0,MEM_RELEASE);thunk_=nullptr;
                throw std::runtime_error("Readback control failed");
            }
            format_=byte;*format_=23;VirtualProtect(format_,1,prior,&ignored);
            FlushInstructionCache(GetCurrentProcess(),format_,1);
        }
    }
    ~SdkPixelTrace(){if(active_!=this)return;DWORD prior,ignored;
        if(format_&&VirtualProtect(format_,1,PAGE_EXECUTE_READWRITE,&prior)){*format_=26;VirtualProtect(format_,1,prior,&ignored);FlushInstructionCache(GetCurrentProcess(),format_,1);}
        if(VirtualProtect(entry_,16,PAGE_EXECUTE_READWRITE,&prior)){std::memcpy(entry_,saved_.data(),16);VirtualProtect(entry_,16,prior,&ignored);FlushInstructionCache(GetCurrentProcess(),entry_,16);}
        active_=nullptr;VirtualFree(thunk_,0,MEM_RELEASE);
    }
};