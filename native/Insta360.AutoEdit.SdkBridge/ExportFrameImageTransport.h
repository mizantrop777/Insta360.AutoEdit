#pragma once
#include <windows.h>
#include <string>
#include <vector>
#include <filesystem>
#include <fstream>
#include <mutex>
#include <cstdlib>
#include <cstring>
#include <stdexcept>

// Lossless high-resolution EXPORT transport only. The frozen1280 AI path is
// excluded by the caller. SDK imencode produces a BMP buffer; after completion
// files receive their correct .bmp suffix and the owned worker decodes with WIC.
class ExportFrameImageTransport {
    using Encode=bool(*)(const std::string&,const void*,std::vector<unsigned char>&,const std::vector<int>&);
    inline static ExportFrameImageTransport* active_=nullptr;
    void** slot_=nullptr;Encode original_=nullptr;int width_,height_;size_t frames_=0;
    std::mutex mutex_;std::string failure_;
    template<class T>static T read(const unsigned char* data){T value;std::memcpy(&value,data,sizeof(value));return value;}
    static bool encode(const std::string& extension,const void* image,std::vector<unsigned char>& bytes,const std::vector<int>& parameters){
        auto*t=active_;if(extension!=".png")return t->original_(extension,image,bytes,parameters);
        try{
            if(!parameters.empty())throw std::runtime_error("SDK PNG parameters changed");
            if(!t->original_(".bmp",image,bytes,parameters))return false;
            if(bytes.size()<54||bytes[0]!='B'||bytes[1]!='M'||read<int>(bytes.data()+18)!=t->width_||
                (read<int>(bytes.data()+22)!=t->height_&&read<int>(bytes.data()+22)!=-t->height_))
                throw std::runtime_error("Unexpected SDK BMP transport layout");
            auto bits=read<unsigned short>(bytes.data()+28);if(bits!=24&&bits!=32)throw std::runtime_error("Unexpected SDK BMP pixel depth");
            std::lock_guard<std::mutex> lock(t->mutex_);++t->frames_;return true;
        }catch(const std::exception&e){std::lock_guard<std::mutex> lock(t->mutex_);t->failure_=e.what();return false;}
    }
    void restore()noexcept{
        if(!slot_)return;DWORD prior,ignored;
        if(VirtualProtect(slot_,sizeof(void*),PAGE_READWRITE,&prior)){*slot_=reinterpret_cast<void*>(original_);VirtualProtect(slot_,sizeof(void*),prior,&ignored);}
        slot_=nullptr;
    }
public:
    explicit ExportFrameImageTransport(bool enabled,int width,int height):width_(width),height_(height){
        if(!enabled)return;
        const char* mode=std::getenv("INSTA360_EXPORT_IMAGE_FORMAT");if(mode&&!std::strcmp(mode,"png"))return;
        if(mode&&std::strcmp(mode,"bmp"))throw std::runtime_error("Unknown export image transport");
        if(active_)throw std::runtime_error("Concurrent export image transports");
        auto*b=reinterpret_cast<unsigned char*>(GetModuleHandleW(L"MediaSDK.dll"));if(!b)throw std::runtime_error("SDK missing for export transport");
        auto*dos=reinterpret_cast<IMAGE_DOS_HEADER*>(b);auto*nt=reinterpret_cast<IMAGE_NT_HEADERS64*>(b+dos->e_lfanew);
        auto*imports=reinterpret_cast<IMAGE_IMPORT_DESCRIPTOR*>(b+nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT].VirtualAddress);
        for(;imports->Name;++imports){if(_stricmp(reinterpret_cast<char*>(b+imports->Name),"opencv_imgcodecs470.dll"))continue;
            auto*names=reinterpret_cast<IMAGE_THUNK_DATA64*>(b+imports->OriginalFirstThunk);auto*addresses=reinterpret_cast<IMAGE_THUNK_DATA64*>(b+imports->FirstThunk);
            for(;names->u1.AddressOfData;++names,++addresses){if(IMAGE_SNAP_BY_ORDINAL64(names->u1.Ordinal))continue;
                auto*n=reinterpret_cast<IMAGE_IMPORT_BY_NAME*>(b+names->u1.AddressOfData);const char*name=reinterpret_cast<const char*>(n->Name);
                if(std::strncmp(name,"?imencode@cv@@",sizeof("?imencode@cv@@")-1))continue;
                auto*module=GetModuleHandleW(L"opencv_imgcodecs470.dll");void*function=reinterpret_cast<void*>(GetProcAddress(module,name));
                if(!function||function!=reinterpret_cast<void*>(addresses->u1.Function))throw std::runtime_error("SDK image encoder import changed");
                slot_=reinterpret_cast<void**>(&addresses->u1.Function);original_=reinterpret_cast<Encode>(function);break;
            }
        }
        if(!slot_)throw std::runtime_error("SDK image encoder import missing");
        DWORD prior,ignored;if(!VirtualProtect(slot_,sizeof(void*),PAGE_READWRITE,&prior)){slot_=nullptr;throw std::runtime_error("Export transport protection failed");}
        active_=this;*slot_=reinterpret_cast<void*>(&encode);VirtualProtect(slot_,sizeof(void*),prior,&ignored);
    }
    ~ExportFrameImageTransport(){if(active_==this){restore();active_=nullptr;}}
    void complete(const char* output,const std::vector<uint64_t>& indices){
        if(active_!=this)return;
        std::lock_guard<std::mutex> lock(mutex_);
        if(!failure_.empty())throw std::runtime_error(failure_);
        if(frames_!=indices.size())throw std::runtime_error("Export transport frame count differs");
        auto directory=std::filesystem::u8path(output);
        for(auto index:indices){auto from=directory/(std::to_string(index)+".png");auto to=directory/(std::to_string(index)+".bmp");
            if(!std::filesystem::is_regular_file(from)||std::filesystem::exists(to))throw std::runtime_error("Export transport files differ");
            std::filesystem::rename(from,to);
        }
        std::ofstream receipt(directory/"image-transport.json");
        receipt<<"{\"transportId\":\"lossless-bmp-export-v1\",\"renderWidth\":"<<width_<<",\"renderHeight\":"<<height_<<",\"completedFrameCount\":"<<frames_<<",\"encodedFormat\":\"BMP\",\"decodedFormat\":\"RGB24\"}";
        if(!receipt)throw std::runtime_error("Could not write export transport receipt");
    }
};
