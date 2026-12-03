#pragma once
// Mobile APEI primary renderer contract, pinned to the supplied MediaSDK build.
// Android RenderFactory's default offset strategy keeps only the fisheye model;
// its RenderTool reads NV12 before AVFrameToRGBA. No reference frame is consumed.
#include <windows.h>
#include <bcrypt.h>
#include <array>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <memory>
#include <mutex>
#include <stdexcept>
#include <string>
#include <vector>
#pragma comment(lib,"bcrypt.lib")

class MobileApeiSdkContract {
    using Offset=uintptr_t(__fastcall*)(void*,const std::string&);
    using Render=bool(__fastcall*)(void*,const void*,void*);
    using Convert=bool(__fastcall*)(const void*,void*,int);
    class Patch {
        unsigned char*at_;std::vector<unsigned char>saved_;
    public:
        Patch(unsigned char*at,const unsigned char*expected,const unsigned char*replacement,size_t n):at_(at),saved_(at,at+n){
            if(std::memcmp(at,expected,n))throw std::runtime_error("Unsupported MediaSDK mobile instruction sequence");
            DWORD old;if(!VirtualProtect(at,n,PAGE_EXECUTE_READWRITE,&old))throw std::runtime_error("Cannot apply mobile render contract");
            std::memcpy(at,replacement,n);DWORD ignored;VirtualProtect(at,n,old,&ignored);FlushInstructionCache(GetCurrentProcess(),at,n);
        }
        ~Patch(){DWORD old,ignored;if(VirtualProtect(at_,saved_.size(),PAGE_EXECUTE_READWRITE,&old)){
            std::memcpy(at_,saved_.data(),saved_.size());VirtualProtect(at_,saved_.size(),old,&ignored);FlushInstructionCache(GetCurrentProcess(),at_,saved_.size());}}
    };
    class Hook {
        unsigned char*thunk_=nullptr;std::unique_ptr<Patch>patch_;
    public:
        Hook(unsigned char*at,const std::array<unsigned char,16>&expected,const void*target){
            if(std::memcmp(at,expected.data(),16))throw std::runtime_error("Unsupported MediaSDK mobile hook prologue");
            thunk_=static_cast<unsigned char*>(VirtualAlloc(nullptr,64,MEM_COMMIT|MEM_RESERVE,PAGE_EXECUTE_READWRITE));
            if(!thunk_)throw std::runtime_error("Cannot allocate mobile render adapter");
            std::memcpy(thunk_,at,16);jump(thunk_+16,at+16);
            std::array<unsigned char,16>replacement=expected;jump(replacement.data(),target);
            try{patch_=std::make_unique<Patch>(at,expected.data(),replacement.data(),16);}
            catch(...){VirtualFree(thunk_,0,MEM_RELEASE);thunk_=nullptr;throw;}
        }
        ~Hook(){patch_.reset();if(thunk_)VirtualFree(thunk_,0,MEM_RELEASE);}
        void*original()const{return thunk_;}
    };
    inline static MobileApeiSdkContract*active_=nullptr;
    std::unique_ptr<Hook>offset_,render_;std::unique_ptr<Patch>request_;
    int width_=1280,height_=640;
    Convert convert_=nullptr;std::mutex gate_;std::string failure_;size_t frames_=0;
    std::vector<std::unique_ptr<unsigned char[]>>retained_;
    template<class T>static T read(const void*p){T v;std::memcpy(&v,p,sizeof(v));return v;}
    static void jump(unsigned char*p,const void*t){const unsigned char op[]={0xff,0x25,0,0,0,0};std::memcpy(p,op,6);std::memcpy(p+6,&t,8);}
    static void verify_binary(HMODULE module){
        static std::once_flag checked;
        std::call_once(checked,[&]{
            std::array<wchar_t,32768>path{};DWORD n=GetModuleFileNameW(module,path.data(),static_cast<DWORD>(path.size()));
            if(!n||n>=path.size())throw std::runtime_error("Cannot identify loaded MediaSDK");
            struct Hash {BCRYPT_ALG_HANDLE alg=nullptr;BCRYPT_HASH_HANDLE hash=nullptr;std::vector<unsigned char>object;~Hash(){if(hash)BCryptDestroyHash(hash);if(alg)BCryptCloseAlgorithmProvider(alg,0);}}state;
            auto check=[](NTSTATUS status){if(status<0)throw std::runtime_error("Cannot verify MediaSDK SHA256");};
            check(BCryptOpenAlgorithmProvider(&state.alg,BCRYPT_SHA256_ALGORITHM,nullptr,0));
            DWORD size=0,copied=0;check(BCryptGetProperty(state.alg,BCRYPT_OBJECT_LENGTH,reinterpret_cast<PUCHAR>(&size),sizeof(size),&copied,0));
            state.object.resize(size);check(BCryptCreateHash(state.alg,&state.hash,state.object.data(),size,nullptr,0,0));
            std::ifstream input{std::filesystem::path(path.data()),std::ios::binary};if(!input)throw std::runtime_error("Cannot read loaded MediaSDK");
            std::array<unsigned char,65536>chunk{};
            while(input){input.read(reinterpret_cast<char*>(chunk.data()),chunk.size());auto count=input.gcount();if(count)check(BCryptHashData(state.hash,chunk.data(),static_cast<ULONG>(count),0));}
            if(!input.eof())throw std::runtime_error("Cannot finish MediaSDK verification");
            std::array<unsigned char,32>digest{};check(BCryptFinishHash(state.hash,digest.data(),static_cast<ULONG>(digest.size()),0));
            const std::array<unsigned char,32>expected={0xf3,0xf7,0x3a,0xaa,0x33,0x3c,0xf0,0xef,0xa9,0x78,0x03,0x32,0xe6,0x61,0xbf,0x50,0x69,0x78,0x11,0xeb,0xd8,0xd7,0x9b,0x26,0x6e,0xba,0x3f,0x8c,0x8c,0xf1,0xd1,0x64};
            if(digest!=expected)throw std::runtime_error("Mobile APEI requires the validated MediaSDK 3.1.5 binary");
        });
    }
    static uintptr_t __fastcall apply_offset(void*self,const std::string&value){
        auto*t=active_;auto result=reinterpret_cast<Offset>(t->offset_->original())(self,value);
        // Equivalent retained state to Android CreateFisheyeModel -> SetFisheyeModel.
        // SDK's own setter still derives the calibration from this video's metadata.
        auto*p=static_cast<unsigned char*>(self);
        for(size_t field:{0x78u,0x98u,0xb8u})reinterpret_cast<std::string*>(p+field)->clear();
        // Android RenderModelType constructor: mask/alpha false, fixed box -1.
        // RenderFactory RenderUsage1 explicitly sets tempDisableCodeChange true.
        // These are primary render defaults, independent of lens accessory state.
        p[0x188+0x15]=0;p[0x188+0x16]=0;p[0x188+0xc0]=1;
        const float fixed_box=-1.0f;std::memcpy(p+0x64,&fixed_box,sizeof(fixed_box));
        return result;
    }
    static bool __fastcall render_frame(void*self,const void*shared,void*callback){
        auto*t=active_;bool ok=reinterpret_cast<Render>(t->render_->original())(self,shared,callback);if(!ok)return false;
        std::lock_guard<std::mutex>lock(t->gate_);
        try{
            auto*sample=read<unsigned char*>(shared);auto*f=sample?read<unsigned char*>(sample+16):nullptr;
            if(!f||read<int>(f+104)!=t->width_||read<int>(f+108)!=t->height_||read<int>(f+116)!=23)
                throw std::runtime_error("Mobile APEI expected a real 1280x640 NV12 render");
            if(t->frames_>=128)throw std::runtime_error("Mobile APEI frame limit exceeded");
            auto rgba=std::make_unique<unsigned char[]>(static_cast<size_t>(t->width_)*t->height_*4);const void*frame[]={f,nullptr};
            if(!t->convert_(frame,rgba.get(),t->width_*4))throw std::runtime_error("Mobile APEI native NV12 conversion failed");
            auto*data=rgba.get();t->retained_.push_back(std::move(rgba));
            // PNG consumer needs RGBA. Keep data alive past stitcher destruction;
            // existing AVBufferRefs retain ownership of the original NV12 buffers.
            int stride=t->width_*4,format=26;std::memcpy(f,&data,8);std::memcpy(f+64,&stride,4);std::memcpy(f+116,&format,4);
            ++t->frames_;return true;
        }catch(const std::exception&e){t->failure_=e.what();return false;}
    }
public:
    explicit MobileApeiSdkContract(bool enable,int width=1280,int height=640):width_(width),height_(height){
        if(!enable)return;
        auto module=GetModuleHandleW(L"MediaSDK.dll");if(!module)throw std::runtime_error("MediaSDK is not loaded");
        verify_binary(module);if(active_)throw std::runtime_error("Concurrent mobile render adapters are not supported");
        auto*b=reinterpret_cast<unsigned char*>(module);
        const std::array<unsigned char,16>offset_signature={0x48,0x8b,0xc4,0x48,0x89,0x58,0x08,0x48,0x89,0x68,0x10,0x48,0x89,0x70,0x18,0x57};
        const std::array<unsigned char,16>render_signature={0x48,0x89,0x5c,0x24,0x20,0x55,0x56,0x57,0x48,0x8d,0xac,0x24,0x50,0xff,0xff,0xff};
        const unsigned char before[]={0x41,0xb9,0x1a,0,0,0},after[]={0x41,0xb9,0x17,0,0,0};
        convert_=reinterpret_cast<Convert>(b+0x301e2e0);active_=this;
        try{
            offset_=std::make_unique<Hook>(b+0x3183b70,offset_signature,reinterpret_cast<const void*>(&apply_offset));
            render_=std::make_unique<Hook>(b+0x318d090,render_signature,reinterpret_cast<const void*>(&render_frame));
            request_=std::make_unique<Patch>(b+0x2f2eaae,before,after,sizeof(before));
        }catch(...){request_.reset();render_.reset();offset_.reset();active_=nullptr;throw;}
    }
    ~MobileApeiSdkContract(){if(active_==this){request_.reset();render_.reset();offset_.reset();active_=nullptr;}}
    void verify_frames(size_t expected){std::lock_guard<std::mutex>lock(gate_);
        if(!failure_.empty())throw std::runtime_error(failure_);
        if(frames_!=expected)throw std::runtime_error("Mobile APEI rendered frame count mismatch");}
};