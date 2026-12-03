#pragma once
// Windows execution of the frozen recipe. Original source-dependent GPU maps
// are computed afresh; no recorded map or reference image is substituted.
// MobileApeiSdkContract must have SHA-verified the SDK before construction.
#include <windows.h>
#include <GL/gl.h>
#include <array>
#include <vector>
#include <memory>
#include <mutex>
#include <cstring>
#include <cmath>
#include <stdexcept>
#include <intrin.h>
#include <fstream>
#include <filesystem>
class MobileAcceptedGpuContract {
    using Create=void*(__fastcall*)(void*,void*,const void*,unsigned);
    using Convert=bool(__fastcall*)(void*,void*,void*);
    using Image=void(WINAPI*)(GLenum,GLint,GLint,GLsizei,GLsizei,GLint,GLenum,GLenum,const void*);
    class Hook {
        unsigned char*entry_; unsigned char*relay_=nullptr; std::vector<unsigned char> saved_;
        static void jump(unsigned char*p,const void*t){const unsigned char op[]={0xff,0x25,0,0,0,0};std::memcpy(p,op,6);std::memcpy(p+6,&t,8);}
    public:
        Hook(unsigned char*entry,const unsigned char*signature,size_t length,const void*target):entry_(entry),saved_(entry,entry+length){
            if(std::memcmp(entry,signature,length))throw std::runtime_error("Accepted GPU contract signature changed");
            relay_=static_cast<unsigned char*>(VirtualAlloc(nullptr,64,MEM_COMMIT|MEM_RESERVE,PAGE_EXECUTE_READWRITE));
            if(!relay_)throw std::runtime_error("Accepted GPU relay allocation failed");
            std::memcpy(relay_,entry,length);jump(relay_+length,entry+length);FlushInstructionCache(GetCurrentProcess(),relay_,length+14);
            DWORD prior;
            if(!VirtualProtect(entry,length,PAGE_EXECUTE_READWRITE,&prior)){VirtualFree(relay_,0,MEM_RELEASE);relay_=nullptr;throw std::runtime_error("Accepted GPU hook installation failed");}
            jump(entry,target);DWORD ignored;VirtualProtect(entry,length,prior,&ignored);FlushInstructionCache(GetCurrentProcess(),entry,length);
        }
        ~Hook(){if(!relay_)return;DWORD prior,ignored;if(VirtualProtect(entry_,saved_.size(),PAGE_EXECUTE_READWRITE,&prior)){std::memcpy(entry_,saved_.data(),saved_.size());VirtualProtect(entry_,saved_.size(),prior,&ignored);FlushInstructionCache(GetCurrentProcess(),entry_,saved_.size());}VirtualFree(relay_,0,MEM_RELEASE);}
        void* original()const{return relay_;}
    };
    inline static MobileAcceptedGpuContract*active_=nullptr;
    std::unique_ptr<Hook>create_,convert_;
    void**imageSlot_=nullptr; Image imageOriginal_=nullptr;
    std::mutex gate_; std::vector<unsigned>gray_; unsigned grayCalls_=0,frames_=0;
    int width_=1280,height_=640;
    bool lrv_=false;
    GLuint packedTexture_=0; std::string failure_,vendor_,renderer_;
    template<class T>static T read(const void*p){T value;std::memcpy(&value,p,sizeof(value));return value;}
    static void*__fastcall shader(void*self,void*result,const void*code,unsigned size){
        auto*t=active_;const void*chosen=code;unsigned bytes=size;
        try{
            auto base=reinterpret_cast<uintptr_t>(GetModuleHandleW(L"MediaSDK.dll"));
            if(size==8940 && reinterpret_cast<uintptr_t>(_ReturnAddress())==base+0x50a559f){
                std::lock_guard<std::mutex>lock(t->gate_);
                if(t->gray_.empty()){
                    const auto*words=static_cast<const unsigned*>(code);t->gray_.assign(words,words+size/4);
                    if(t->gray_[0]!=0x07230203)throw std::runtime_error("Invalid accepted gray SPIR-V");
                    unsigned boolType=0,firstFunction=0,patches=0,newId=t->gray_[3]++;
                    for(size_t i=5;i<t->gray_.size();){unsigned count=t->gray_[i]>>16,op=t->gray_[i]&65535;
                        if(!count||i+count>t->gray_.size())throw std::runtime_error("Invalid accepted gray instruction");
                        if(op==20)boolType=t->gray_[i+1];if(op==54&&!firstFunction)firstFunction=unsigned(i);
                        if(op==184){if(count!=5||t->gray_[i+1]!=boolType)throw std::runtime_error("Accepted gray comparison changed");t->gray_[i]=(5u<<16)|166u;t->gray_[i+3]=newId;t->gray_[i+4]=newId;++patches;}i+=count;
                    }
                    if(patches!=1||!firstFunction||!boolType)throw std::runtime_error("Accepted gray branch missing");
                    const unsigned constantTrue[]={(3u<<16)|41u,boolType,newId};
                    t->gray_.insert(t->gray_.begin()+firstFunction,constantTrue,constantTrue+3);
                }
                ++t->grayCalls_;chosen=t->gray_.data();bytes=static_cast<unsigned>(t->gray_.size()*4);
            }
            return reinterpret_cast<Create>(t->create_->original())(self,result,chosen,bytes);
        }catch(const std::exception&e){std::lock_guard<std::mutex>lock(t->gate_);t->failure_=e.what();return nullptr;}
    }
    static void WINAPI image(GLenum target,GLint level,GLint format,GLsizei w,GLsizei h,GLint border,GLenum layout,GLenum type,const void*data){
        auto*t=active_;
        if(target==GL_TEXTURE_2D&&level==0&&format==0x8058&&w==t->width_/4&&h==t->height_*3/2&&!data){
            // Preserve original packed shaders and sampling. Quantize their float
            // result explicitly, since desktop UNORM stores round differently.
            format=0x8814;GLint texture=0;glGetIntegerv(GL_TEXTURE_BINDING_2D,&texture);t->packedTexture_=texture;
        }
        t->imageOriginal_(target,level,format,w,h,border,layout,type,data);
    }
    static bool __fastcall convert(void*self,void*frame,void*pass){
        auto*t=active_;bool ok=reinterpret_cast<Convert>(t->convert_->original())(self,frame,pass);if(!ok)return false;
        std::lock_guard<std::mutex>lock(t->gate_);
        try{
            auto*f=read<unsigned char*>(frame);
            if(!f||read<int>(f+104)!=t->width_||read<int>(f+108)!=t->height_||read<int>(f+116)!=23||!t->packedTexture_)
                throw std::runtime_error("Accepted packed NV12 output missing");
            GLint pbo=0;glGetIntegerv(0x88ed,&pbo);if(pbo)throw std::runtime_error("Unexpected accepted readback PBO");
            GLint texture=0;glGetIntegerv(GL_TEXTURE_BINDING_2D,&texture);glBindTexture(GL_TEXTURE_2D,t->packedTexture_);
            GLint width=0,height=0,format=0;glGetTexLevelParameteriv(GL_TEXTURE_2D,0,GL_TEXTURE_WIDTH,&width);glGetTexLevelParameteriv(GL_TEXTURE_2D,0,GL_TEXTURE_HEIGHT,&height);glGetTexLevelParameteriv(GL_TEXTURE_2D,0,GL_TEXTURE_INTERNAL_FORMAT,&format);
            if(width!=t->width_/4||height!=t->height_*3/2||format!=0x8814){glBindTexture(GL_TEXTURE_2D,texture);throw std::runtime_error("Accepted packed texture layout changed");}
            const GLenum packs[]={GL_PACK_ALIGNMENT,GL_PACK_ROW_LENGTH,GL_PACK_SKIP_ROWS,GL_PACK_SKIP_PIXELS};GLint prior[4]{};
            std::vector<float>values(static_cast<size_t>(t->width_)*t->height_*3/2);
            for(int i=0;i<4;++i){glGetIntegerv(packs[i],&prior[i]);glPixelStorei(packs[i],i==0?1:0);}
            glGetTexImage(GL_TEXTURE_2D,0,GL_RGBA,GL_FLOAT,values.data());
            for(int i=0;i<4;++i)glPixelStorei(packs[i],prior[i]);glBindTexture(GL_TEXTURE_2D,texture);
            if(glGetError()!=GL_NO_ERROR)throw std::runtime_error("Accepted packed readback failed");
            size_t index=0;
            for(int plane=0;plane<2;++plane){auto*data=read<unsigned char*>(f+plane*8);int pitch=read<int>(f+64+plane*4);
                if(!data||pitch<t->width_)throw std::runtime_error("Accepted NV12 stride changed");
                for(int y=0;y<(plane?t->height_/2:t->height_);++y)for(int x=0;x<t->width_;++x){float v=values[index++];if(!std::isfinite(v))throw std::runtime_error("Nonfinite accepted GPU pixel");float q=std::floor(v*255.0f+0.5f);data[static_cast<size_t>(y)*pitch+x]=static_cast<unsigned char>(q<0?0:q>255?255:q);}
            }
            auto*vendor=glGetString(GL_VENDOR);auto*renderer=glGetString(GL_RENDERER);
            if(!vendor||!renderer)throw std::runtime_error("Accepted GPU identification missing");
            t->vendor_=reinterpret_cast<const char*>(vendor);t->renderer_=reinterpret_cast<const char*>(renderer);
            ++t->frames_;return true;
        }catch(const std::exception&e){t->failure_=e.what();return false;}
    }
    void restoreImage(){if(!imageSlot_)return;DWORD prior,ignored;if(VirtualProtect(imageSlot_,8,PAGE_READWRITE,&prior)){*imageSlot_=reinterpret_cast<void*>(imageOriginal_);VirtualProtect(imageSlot_,8,prior,&ignored);}imageSlot_=nullptr;}
public:
    explicit MobileAcceptedGpuContract(bool enabled,int width=1280,int height=640,bool lrv=false):width_(width),height_(height),lrv_(lrv){
        if(!enabled)return;if(active_)throw std::runtime_error("Concurrent accepted GPU contracts");
        auto*b=reinterpret_cast<unsigned char*>(GetModuleHandleW(L"MediaSDK.dll"));if(!b)throw std::runtime_error("SDK missing");
        auto*dos=reinterpret_cast<IMAGE_DOS_HEADER*>(b);auto*nt=reinterpret_cast<IMAGE_NT_HEADERS64*>(b+dos->e_lfanew);
        auto*imports=reinterpret_cast<IMAGE_IMPORT_DESCRIPTOR*>(b+nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT].VirtualAddress);
        for(;imports->Name;++imports){if(_stricmp(reinterpret_cast<char*>(b+imports->Name),"opengl32.dll"))continue;
            auto*names=reinterpret_cast<IMAGE_THUNK_DATA64*>(b+imports->OriginalFirstThunk);auto*addresses=reinterpret_cast<IMAGE_THUNK_DATA64*>(b+imports->FirstThunk);
            for(;names->u1.AddressOfData;++names,++addresses){if(IMAGE_SNAP_BY_ORDINAL64(names->u1.Ordinal))continue;auto*name=reinterpret_cast<IMAGE_IMPORT_BY_NAME*>(b+names->u1.AddressOfData);if(!std::strcmp(reinterpret_cast<char*>(name->Name),"glTexImage2D")){imageSlot_=reinterpret_cast<void**>(&addresses->u1.Function);break;}}
        }
        if(!imageSlot_)throw std::runtime_error("Accepted texture import missing");imageOriginal_=reinterpret_cast<Image>(*imageSlot_);
        if(reinterpret_cast<void*>(imageOriginal_)!=reinterpret_cast<void*>(GetProcAddress(GetModuleHandleW(L"opengl32.dll"),"glTexImage2D")))throw std::runtime_error("Accepted texture import changed");
        const unsigned char cs[]={0x40,0x55,0x53,0x56,0x57,0x41,0x54,0x41,0x55,0x41,0x56,0x41,0x57,0x48,0x8d,0xac,0x24,0xd8,0xfe,0xff,0xff};
        const unsigned char rs[]={0x48,0x89,0x5c,0x24,0x20,0x55,0x56,0x57,0x41,0x54,0x41,0x55,0x41,0x56,0x41,0x57};
        active_=this;
        try{create_=std::make_unique<Hook>(b+0x3f225f0,cs,sizeof(cs),reinterpret_cast<const void*>(&shader));convert_=std::make_unique<Hook>(b+0x39dba10,rs,sizeof(rs),reinterpret_cast<const void*>(&convert));
            DWORD prior,ignored;if(!VirtualProtect(imageSlot_,8,PAGE_READWRITE,&prior))throw std::runtime_error("Accepted texture import protection failed");*imageSlot_=reinterpret_cast<void*>(&image);VirtualProtect(imageSlot_,8,prior,&ignored);
        }catch(...){restoreImage();convert_.reset();create_.reset();active_=nullptr;throw;}
    }
    ~MobileAcceptedGpuContract(){if(active_==this){restoreImage();convert_.reset();create_.reset();active_=nullptr;}}
    void write_provenance(const char*directory){
        auto quoted=[](const std::string&value){std::string out="\"";for(unsigned char c:value){if(c=='"'||c=='\\')out+='\\';if(c>=32)out+=c;}return out+"\"";};
        std::ofstream f(std::filesystem::u8path(directory)/"preparation.json");
        f<<"{\"preparationId\":\""<<(lrv_?"mobile-995365-recipe-lrv-windows-v1":width_==1280&&height_==640?"mobile-995365-recipe-windows-v1":"originals-export-highres-v2-aiflow-fusion")<<"\",\"renderWidth\":"<<width_<<",\"renderHeight\":"<<height_<<",\"completedFrameCount\":"<<frames_
         <<",\"grayNearest\":true,\"packedReadbackNearest\":true,\"flowState\":\"computed-on-desktop-gpu\",\"gpuVendor\":"<<quoted(vendor_)<<",\"gpuRenderer\":"<<quoted(renderer_)
         <<",\"phonePixelParityClaimed\":false}";
        if(!f)throw std::runtime_error("Could not write accepted recipe provenance");
    }
    void verify(size_t expected){std::lock_guard<std::mutex>lock(gate_);if(!failure_.empty())throw std::runtime_error(failure_);if(!grayCalls_||frames_!=expected)throw std::runtime_error("Accepted GPU recipe did not execute completely");}
};
