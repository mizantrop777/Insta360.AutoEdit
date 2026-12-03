#pragma once
// Research-only observer for the supplied SDK; never included by SdkBridge.
// Optionally test Android's documented default night-mode value. The original
// SDK methods still perform all filtering and rendering in this isolated process.
#include <windows.h>
#include <cstdint>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <mutex>
#include <stdexcept>
#include <string>
#include <iomanip>

class SdkStabilizerTrace {
    using Commit = bool(__fastcall*)(void*);
    using Night = void(__fastcall*)(void*, bool);
    using Quaternion = void*(__fastcall*)(void*, void*, double);
    inline static SdkStabilizerTrace* active_ = nullptr;
    Commit original_ = nullptr;
    Night night_ = nullptr;
    void** cell_ = nullptr;
    void** quaternion_cell_ = nullptr;
    Quaternion quaternion_original_ = nullptr;
    bool override_night_ = false;
    std::ofstream output_;
    std::mutex gate_;
    unsigned count_ = 0;
    unsigned quaternion_count_ = 0;
    uintptr_t base_ = 0;
    size_t image_size_ = 0;
    template<class T> static T read(const void* p) {
        T v; std::memcpy(&v,p,sizeof(v)); return v;
    }
    void describe(const char* name, const void* object) {
        output_ << ",\"" << name << "\":";
        MEMORY_BASIC_INFORMATION memory{};
        if (!object || !VirtualQuery(object,&memory,sizeof(memory)) || memory.State != MEM_COMMIT ||
            (memory.Protect & (PAGE_GUARD|PAGE_NOACCESS))) { output_ << "null"; return; }
        auto vtable = read<uintptr_t>(object);
        if (vtable < base_+8 || vtable+0x28 >= base_+image_size_) { output_ << "null"; return; }
        auto locator = read<uintptr_t>(reinterpret_cast<void*>(vtable-8));
        if (locator < base_ || locator+24 >= base_+image_size_) { output_ << "null"; return; }
        auto descriptor = base_+read<uint32_t>(reinterpret_cast<void*>(locator+12));
        if (descriptor < base_ || descriptor+256 >= base_+image_size_) { output_ << "null"; return; }
        const char* type = reinterpret_cast<const char*>(descriptor+16);
        if (strnlen(type,240) >= 240) { output_ << "null"; return; }
        output_ << "{\"rtti\":\"" << type << "\",\"vtableRva\":" << vtable-base_ << ",\"slots\":[";
        for (unsigned i=0;i<5;++i) {
            if (i) output_ << ',';
            auto entry=read<uintptr_t>(reinterpret_cast<void*>(vtable+8*i));
            output_ << (entry >= base_ && entry < base_+image_size_ ? entry-base_ : 0);
        }
        output_ << "]}";
    }
    void time_tables(const void* self) {
        auto* converter = read<const unsigned char*>(static_cast<const unsigned char*>(self)+0x38);
        if (!converter || read<uintptr_t>(converter) != base_+0x58da8f0) return;
        using Item = const double*(__fastcall*)(const void*, size_t);
        auto item = reinterpret_cast<Item>(base_+0x3a77240);
        output_ << std::setprecision(17) << ",\"runtimeTimeTables\":{\"defaultDelayMs\":" << read<double>(converter+0x50)
            << ",\"hasDelayOverride\":" << unsigned(converter[0x90])
            << ",\"overrideDelayMs\":";
        if (converter[0x90]) output_ << read<double>(converter+0x88); else output_ << "null";
        for (unsigned field : {8u,24u}) {
            auto* table = read<const unsigned char*>(converter+field);
            auto count = table ? read<size_t>(table+0x18) : 0;
            output_ << (field==8?",\"videoPtsMs\":[":",\"videoGyroTimeMs\":[");
            if (count >= 192 && count < 10000000) for (unsigned index=0;index<192;++index) {
                if (index) output_ << ',';
                output_ << *item(table,index);
            }
            output_ << ']';
        }
        output_ << '}';
    }
    void raw_ahrs(const void* self) {
        // ReconstructFilter/constructor pass res+0x1D0 and res+0x1B0 to
        // GyroStabilizer::setAhrsData. SDK ring getters use this exact header:
        // buffer+8,capacity+16,size+24,logicalStart+32 (stride8/32 respectively).
        auto* res=read<const unsigned char*>(static_cast<const unsigned char*>(self)+0x28);
        if (!res) return;
        auto* times=read<const unsigned char*>(res+0x1d0);
        auto* quats=read<const unsigned char*>(res+0x1b0);
        if (!times || !quats) return;
        auto count=read<size_t>(times+24);
        auto qcount=read<size_t>(quats+24);
        auto capacity=read<size_t>(quats+16);
        auto start=read<size_t>(quats+32);
        auto* buffer=read<const unsigned char*>(quats+8);
        if (!count || count!=qcount || count>3000000 || capacity<count || start>=capacity || !buffer) return;
        using Item=const double*(__fastcall*)(const void*,size_t);
        auto item=reinterpret_cast<Item>(base_+0x3a77240);
        auto quat=[&](size_t i){return buffer+32*((start+i)%capacity);};
        output_ << std::setprecision(17) << ",\"rawAhrs\":{\"count\":" << count
            << ",\"firstTimeS\":" << *item(times,0) << ",\"lastTimeS\":" << *item(times,count-1)
            << ",\"meanRawFourDoubles\":[";
        for(unsigned j=0;j<4;++j) {if(j)output_<<',';output_<<read<double>(res+0x150+8*j);}
        output_ << "],\"samples\":[";
        for(unsigned frame=0;frame<=180;frame+=15) {
            auto* converter=read<const unsigned char*>(static_cast<const unsigned char*>(self)+0x38);
            auto* videoTimes=read<const void*>(converter+24);
            auto target=*item(videoTimes,frame)/1000.0;
            size_t low=0,high=count;
            while(low<high) {auto mid=low+(high-low)/2; if(*item(times,mid)<target)low=mid+1;else high=mid;}
            auto index=low<count?low:count-1;
            if(index && target-*item(times,index-1)<*item(times,index)-target)--index;
            if(frame)output_<<',';
            output_ << "{\"frame\":" << frame << ",\"index\":" << index << ",\"timeS\":" << *item(times,index)
                << ",\"rawFourDoubles\":[";
            for(unsigned j=0;j<4;++j){if(j)output_<<',';output_<<read<double>(quat(index)+8*j);}
            output_ << "]}";
        }
        output_ << "]}";
    }
    void resource_strings(const void* self) {
        // Observe bounded MSVC string objects in this SDK's RuntimeStabRes.
        // Offsets are reported as raw offsets, without assuming Android layout.
        auto* res=read<const unsigned char*>(static_cast<const unsigned char*>(self)+0x28);
        MEMORY_BASIC_INFORMATION object_memory{};
        if (!res || !VirtualQuery(res,&object_memory,sizeof(object_memory)) ||
            object_memory.State!=MEM_COMMIT || (object_memory.Protect&(PAGE_GUARD|PAGE_NOACCESS)) ||
            res+0x400>static_cast<unsigned char*>(object_memory.BaseAddress)+object_memory.RegionSize) return;
        output_ << ",\"runtimeResLongStringsByByteOffset\":{";
        bool first=true;
        for (unsigned offset=0;offset+32<=0x400;offset+=8) {
            auto length=read<size_t>(res+offset+16);
            auto capacity=read<size_t>(res+offset+24);
            if (length<16 || length>4096 || capacity<length || capacity>16384) continue;
            auto pointer=read<uintptr_t>(res+offset);
            if (!pointer || pointer+length<pointer) continue;
            MEMORY_BASIC_INFORMATION memory{};
            if (!VirtualQuery(reinterpret_cast<void*>(pointer),&memory,sizeof(memory)) ||
                memory.State!=MEM_COMMIT || (memory.Protect&(PAGE_GUARD|PAGE_NOACCESS)) ||
                pointer+length>=reinterpret_cast<uintptr_t>(memory.BaseAddress)+memory.RegionSize) continue;
            auto* value=reinterpret_cast<const unsigned char*>(pointer);
            bool ascii=value[length]==0;
            for (size_t i=0;ascii && i<length;++i) ascii=value[i]>=32 && value[i]<127;
            if (!ascii) continue;
            if(!first) output_<<',';
            first=false;
            output_<<'"'<<offset<<"\":\"";
            for(size_t i=0;i<length;++i) {
                if(value[i]=='"' || value[i]=='\\')output_<<'\\';
                output_<<static_cast<char>(value[i]);
            }
            output_<<'"';
        }
        output_<<'}';
    }
    static bool __fastcall observe(void* self) {
        auto* trace = active_;
        auto* filter = read<const unsigned char*>(static_cast<const unsigned char*>(self)+0x160);
        const auto before_night = read<uint16_t>(filter+0x162);
        if (trace->override_night_) trace->night_(self, false);
        // Read only fields independently located from setters in this SDK.
        auto type = read<int32_t>(filter+0x94);
        auto gl = read<uint16_t>(filter+0x166);
        auto night = read<uint16_t>(filter+0x162);
        auto gravity = read<uint16_t>(filter+0x168);
        bool result = trace->original_(self);
        std::lock_guard<std::mutex> lock(trace->gate_);
        if (trace->count_++ < 64) {
            trace->output_ << "{\"runtimeClass\":\"arvrender::RuntimeStabilization\",\"stabType\":" << type
                << ",\"openGLValue\":" << (gl&255) << ",\"hasOpenGL\":" << (gl>>8)
                << ",\"nightBeforeOverride\":" << (before_night&255)
                << ",\"nightValue\":" << (night&255) << ",\"hasNight\":" << (night>>8)
                << ",\"gravityValue\":" << (gravity&255) << ",\"hasGravity\":" << (gravity>>8)
                << ",\"nightOverride\":" << (trace->override_night_?"true":"false")
                << ",\"commitResult\":" << (result?"true":"false");
            trace->describe("timeConverter",read<void*>(static_cast<unsigned char*>(self)+0x38));
            trace->time_tables(self);
            trace->raw_ahrs(self);
            trace->resource_strings(self);
            trace->output_ << "}\n";
            trace->output_.flush();
        }
        return result;
    }
    static void* __fastcall observe_quaternion(void* self, void* output, double pts) {
        auto* trace = active_;
        void* result = trace->quaternion_original_(self,output,pts);
        std::lock_guard<std::mutex> lock(trace->gate_);
        if (trace->quaternion_count_++ < 768) {
            trace->output_ << std::setprecision(17) << "{\"kind\":\"stabilizerQuaternion\",\"queryTimeMs\":" << pts
                << ",\"rawFourFloats\":[";
            for (unsigned i=0;i<4;++i) {
                if (i) trace->output_ << ',';
                trace->output_ << read<float>(static_cast<const char*>(output)+4*i);
            }
            trace->output_ << "]}\n";
            trace->output_.flush();
        }
        return result;
    }
public:
    SdkStabilizerTrace() {
        const wchar_t* path = _wgetenv(L"INSTA360_SDK_STABILIZER_TRACE");
        if (!path || !*path) return;
        const wchar_t* mode = _wgetenv(L"INSTA360_SDK_STABILIZER_CONTROL");
        if (mode && *mode) {
            if (std::wstring(mode) != L"android-default-night-off")
                throw std::runtime_error("Unsupported stabilizer control");
            override_night_ = true;
        }
        auto base = reinterpret_cast<uintptr_t>(GetModuleHandleW(L"MediaSDK.dll"));
        if (!base) throw std::runtime_error("MediaSDK module not loaded");
        auto* dos = reinterpret_cast<const IMAGE_DOS_HEADER*>(base);
        auto* nt = reinterpret_cast<const IMAGE_NT_HEADERS64*>(base+dos->e_lfanew);
        base_ = base;
        image_size_ = nt->OptionalHeader.SizeOfImage;
        if (nt->OptionalHeader.SizeOfImage < 0x588f600)
            throw std::runtime_error("Unsupported SDK image size");
        cell_ = reinterpret_cast<void**>(base+0x588f4b0+0x148);
        original_ = reinterpret_cast<Commit>(*cell_);
        if (reinterpret_cast<uintptr_t>(original_) != base+0x3a79f70)
            throw std::runtime_error("Unsupported SDK stabilizer commit");
        quaternion_cell_ = reinterpret_cast<void**>(base+0x588f4b0+0x18);
        quaternion_original_ = reinterpret_cast<Quaternion>(*quaternion_cell_);
        if (reinterpret_cast<uintptr_t>(quaternion_original_) != base+0x3a7d7b0)
            throw std::runtime_error("Unsupported SDK quaternion getter");
        night_ = reinterpret_cast<Night>(base+0x3a7bf10);
        output_.open(std::filesystem::path(path));
        if (!output_) throw std::runtime_error("Cannot open stabilizer trace");
        DWORD protection;
        if (!VirtualProtect(cell_, sizeof(void*), PAGE_READWRITE, &protection))
            throw std::runtime_error("Cannot observe stabilizer dispatch");
        active_ = this;
        *cell_ = reinterpret_cast<void*>(&observe);
        DWORD ignored;
        VirtualProtect(cell_,sizeof(void*),protection,&ignored);
        if (!VirtualProtect(quaternion_cell_,sizeof(void*),PAGE_READWRITE,&protection)) {
            // Construction cannot leave the first dispatch patched on failure.
            VirtualProtect(cell_,sizeof(void*),PAGE_READWRITE,&ignored);
            *cell_=reinterpret_cast<void*>(original_);
            VirtualProtect(cell_,sizeof(void*),protection,&ignored);
            active_=nullptr;
            throw std::runtime_error("Cannot observe quaternion dispatch");
        }
        *quaternion_cell_=reinterpret_cast<void*>(&observe_quaternion);
        VirtualProtect(quaternion_cell_,sizeof(void*),protection,&ignored);
    }
    ~SdkStabilizerTrace() {
        if (active_ != this) return;
        DWORD protection;
        if (VirtualProtect(cell_,sizeof(void*),PAGE_READWRITE,&protection)) {
            *cell_ = reinterpret_cast<void*>(original_);
            DWORD ignored;
            VirtualProtect(cell_,sizeof(void*),protection,&ignored);
        }
        if (VirtualProtect(quaternion_cell_,sizeof(void*),PAGE_READWRITE,&protection)) {
            *quaternion_cell_=reinterpret_cast<void*>(quaternion_original_);
            DWORD ignored;
            VirtualProtect(quaternion_cell_,sizeof(void*),protection,&ignored);
        }
        active_ = nullptr;
    }
    SdkStabilizerTrace(const SdkStabilizerTrace&) = delete;
    SdkStabilizerTrace& operator=(const SdkStabilizerTrace&) = delete;
};
