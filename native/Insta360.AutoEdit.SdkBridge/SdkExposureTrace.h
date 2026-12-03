#pragma once
// Research-only observer for the supplied MediaSDK 3.1.5. Never used by the app
// bridge: enabled explicitly in the isolated file-input probe via an env path.
#include <windows.h>
#include <cstdint>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <iomanip>
#include <mutex>
#include <stdexcept>

class SdkExposureTrace {
    using Mapper = double(__fastcall*)(void*, const void*);
    using TimeMs = double(__fastcall*)(const void*);
    inline static SdkExposureTrace* active_ = nullptr;
    Mapper original_ = nullptr;
    TimeMs time_ms_ = nullptr;
    void** cell_ = nullptr;
    std::ofstream output_;
    std::mutex gate_;
    unsigned count_ = 0;

    template<class T> static T read(const void* address) {
        T value; std::memcpy(&value, address, sizeof(value)); return value;
    }
    template<class T> void vector(const char* name, const char* address) {
        auto begin = read<uintptr_t>(address);
        auto end = read<uintptr_t>(address + 8);
        auto cap = read<uintptr_t>(address + 16);
        output_ << ",\"" << name << "\":[";
        if (begin <= end && end <= cap && (end - begin) % sizeof(T) == 0 && (end - begin) / sizeof(T) <= 128) {
            MEMORY_BASIC_INFORMATION memory{};
            bool valid = begin == end || (VirtualQuery(reinterpret_cast<void*>(begin), &memory, sizeof(memory)) &&
                memory.State == MEM_COMMIT && !(memory.Protect & (PAGE_GUARD | PAGE_NOACCESS)) &&
                end <= reinterpret_cast<uintptr_t>(memory.BaseAddress) + memory.RegionSize);
            if (valid) for (auto pos = begin; pos < end; pos += sizeof(T)) {
                if (pos != begin) output_ << ',';
                output_ << read<T>(reinterpret_cast<void*>(pos));
            }
        }
        output_ << ']';
    }
    static double __fastcall observe(void* self, const void* timed) {
        auto* trace = active_;
        double value = trace->original_(self, timed);
        std::lock_guard<std::mutex> lock(trace->gate_);
        if (trace->count_++ < 192) {
            auto* object = static_cast<const char*>(self);
            auto* time = static_cast<const char*>(timed);
            trace->output_ << std::setprecision(17) << "{\"segment\":" << read<int32_t>(time)
                << ",\"ptsMs\":" << trace->time_ms_(time + 8)
                << ",\"systemTimestampMs\":" << value
                << ",\"frameRate\":" << read<double>(object + 8)
                << ",\"hasFrameRate\":" << (read<unsigned char>(object + 16) ? "true" : "false")
                << ",\"timestampCoefficient\":" << read<double>(object + 64);
            trace->vector<double>("exposureOffsetsMs", object + 24);
            trace->vector<int32_t>("firstFrameIndices", object + 72);
            trace->output_ << "}\n";
            trace->output_.flush();
        }
        return value;
    }
public:
    SdkExposureTrace() {
        const wchar_t* path = _wgetenv(L"INSTA360_SDK_EXPOSURE_TRACE");
        if (!path || !*path) return;
        auto base = reinterpret_cast<uintptr_t>(GetModuleHandleW(L"MediaSDK.dll"));
        if (!base) throw std::runtime_error("MediaSDK module not loaded");
        auto* dos = reinterpret_cast<const IMAGE_DOS_HEADER*>(base);
        auto* headers = reinterpret_cast<const IMAGE_NT_HEADERS64*>(base + dos->e_lfanew);
        if (headers->OptionalHeader.SizeOfImage < 0x58D52E8)
            throw std::runtime_error("Unsupported SDK image size; observer not installed");
        cell_ = reinterpret_cast<void**>(base + 0x58D52E0);
        original_ = reinterpret_cast<Mapper>(*cell_);
        if (reinterpret_cast<uintptr_t>(original_) != base + 0x3B41E50)
            throw std::runtime_error("Unsupported SDK exposure implementation; observer not installed");
        time_ms_ = reinterpret_cast<TimeMs>(base + 0x40E9700);
        output_.open(std::filesystem::path(path));
        if (!output_) throw std::runtime_error("Cannot open SDK exposure trace");
        DWORD protection = 0;
        if (!VirtualProtect(cell_, sizeof(void*), PAGE_READWRITE, &protection))
            throw std::runtime_error("Cannot observe SDK exposure dispatch");
        active_ = this;
        *cell_ = reinterpret_cast<void*>(&observe);
        DWORD ignored = 0;
        VirtualProtect(cell_, sizeof(void*), protection, &ignored);
    }
    ~SdkExposureTrace() {
        if (active_ != this) return;
        DWORD protection = 0;
        if (VirtualProtect(cell_, sizeof(void*), PAGE_READWRITE, &protection)) {
            *cell_ = reinterpret_cast<void*>(original_);
            DWORD ignored = 0;
            VirtualProtect(cell_, sizeof(void*), protection, &ignored);
        }
        active_ = nullptr;
    }
    SdkExposureTrace(const SdkExposureTrace&) = delete;
    SdkExposureTrace& operator=(const SdkExposureTrace&) = delete;
};
