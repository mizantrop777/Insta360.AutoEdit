#pragma once
// Isolated research probe only. Override the final RenderModelType::SetOffset
// argument with a captured phone string, or select its own native fisheye model.
// No file, metadata or phone is patched.
#include <windows.h>
#include <array>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <stdexcept>
#include <string>

class SdkOffsetControl {
    using Setter = uintptr_t(__fastcall*)(void*, const std::string&);
    inline static SdkOffsetControl* active_ = nullptr;
    unsigned char* entry_ = nullptr;
    unsigned char* trampoline_ = nullptr;
    std::array<unsigned char, 16> saved_{};
    std::string offset_;
    unsigned calls_ = 0;
    bool prefer_fisheye_ = false;
    bool mobile_fisheye_only_ = false;
    bool stitch_flags_ = false;
    bool temp_disable_ = false;
    bool fixed_box_ = false;
    static void jump(unsigned char* destination, const void* target) {
        const unsigned char opcode[] = {0xff,0x25,0,0,0,0};
        std::memcpy(destination, opcode, sizeof(opcode));
        std::memcpy(destination + 6, &target, sizeof(target));
    }
    static uintptr_t __fastcall apply(void* self, const std::string& offset) {
        auto* control = active_;
        ++control->calls_;
        std::cerr << "research SetOffset " << (control->mobile_fisheye_only_ ? "mobile fisheye strategy" : control->prefer_fisheye_ ? "native fisheye preference" : "phone override") << ": input=" << offset
                  << " phone=" << control->offset_ << '\n';
        auto original = reinterpret_cast<Setter>(control->trampoline_);
        // The native setter keeps several calibration versions. Its empty-input
        // branch clears them; merely adding V1 leaves the old V3 preferred.
        const std::string empty;
        uintptr_t result;
        if (control->mobile_fisheye_only_) {
            result = original(self, offset);
            // Android DefaultFisheyeOffsetStrategy creates a FisheyeModel and
            // calls SetFisheyeModel; it does not retain V2/V3/V6 strings. Clear
            // only those strings, keeping SDK-created fisheye and preference.
            // SDK empty-setter and GetOffsetInUsed prove these string offsets.
            auto*bytes=static_cast<unsigned char*>(self);
            for (size_t field : {0x78u,0x98u,0xb8u})
                reinterpret_cast<std::string*>(bytes+field)->clear();
        } else if (control->prefer_fisheye_) {
            result = original(self, offset);
            // GetOffsetInUsed RVA0x31835e6 checks self+0xd8. False puts
            // the native fisheye model before retained V2/V3/V6 strings.
            static_cast<unsigned char*>(self)[0xd8] = 0;
        } else {
            original(self, empty);
            result = original(self, control->offset_);
        }
        if (control->stitch_flags_) {
            // RenderModelType printer passes self+0x188 to DynamicStitchConfig.
            // That printer reads mask at +0x15 and alpha at +0x16.
            auto* bytes = static_cast<unsigned char*>(self);
            bytes[0x188 + 0x15] = 0;
            bytes[0x188 + 0x16] = 0;
            // The same DynamicStitchConfig printer reads this flag at +0xc0.
            if (control->temp_disable_) bytes[0x188 + 0xc0] = 1;
            // RenderModelType formatter 0x3185291 reads this float directly.
            if (control->fixed_box_) {
                const float phone_box_size = -1.0f;
                std::memcpy(bytes + 0x64, &phone_box_size, sizeof(phone_box_size));
            }
        }
        return result;
    }
public:
    SdkOffsetControl() {
        const wchar_t* file = _wgetenv(L"INSTA360_SDK_PHONE_OFFSET_INFO");
        prefer_fisheye_ = _wgetenv(L"INSTA360_SDK_PREFER_FISHEYE_OFFSET") != nullptr;
        mobile_fisheye_only_ = _wgetenv(L"INSTA360_SDK_MOBILE_FISHEYE_STRATEGY") != nullptr;
        if ((!file || !*file) && !prefer_fisheye_ && !mobile_fisheye_only_) return;
        if (file && *file) {
        std::ifstream input{std::filesystem::path(file)};
        std::string line;
        while (std::getline(input, line)) {
            const std::string prefix = " Offse using: ";
            if (line.rfind(prefix, 0) != 0) continue;
            const auto end = line.find(", version: ", prefix.size());
            if (end != std::string::npos) offset_ = line.substr(prefix.size(), end-prefix.size());
        }
        if (offset_.empty()) throw std::runtime_error("Missing captured phone offset");
        }
        stitch_flags_ = _wgetenv(L"INSTA360_SDK_PHONE_STITCH_FLAGS") != nullptr;
        if (const wchar_t* value = _wgetenv(L"INSTA360_SDK_PHONE_STITCH_FLAGS")) {
            temp_disable_ = std::wstring(value) == L"all" || std::wstring(value) == L"contract";
            fixed_box_ = std::wstring(value) == L"contract";
        }
        auto module = reinterpret_cast<unsigned char*>(GetModuleHandleW(L"MediaSDK.dll"));
        if (!module) throw std::runtime_error("SDK module not loaded");
        entry_ = module + 0x3183b70;
        const unsigned char expected[] = {0x48,0x8b,0xc4,0x48,0x89,0x58,0x08,
            0x48,0x89,0x68,0x10,0x48,0x89,0x70,0x18,0x57};
        if (std::memcmp(entry_, expected, sizeof(expected)))
            throw std::runtime_error("Unsupported SDK SetOffset prologue");
        std::memcpy(saved_.data(), entry_, saved_.size());
        trampoline_ = static_cast<unsigned char*>(VirtualAlloc(nullptr, 64,
            MEM_COMMIT | MEM_RESERVE, PAGE_EXECUTE_READWRITE));
        if (!trampoline_) throw std::runtime_error("Cannot allocate research trampoline");
        std::memcpy(trampoline_, saved_.data(), saved_.size());
        jump(trampoline_ + saved_.size(), entry_ + saved_.size());
        DWORD protection;
        if (!VirtualProtect(entry_, saved_.size(), PAGE_EXECUTE_READWRITE, &protection)) {
            VirtualFree(trampoline_, 0, MEM_RELEASE); trampoline_ = nullptr;
            throw std::runtime_error("Cannot install research SetOffset control");
        }
        active_ = this;
        jump(entry_, reinterpret_cast<const void*>(&apply));
        DWORD ignored;
        VirtualProtect(entry_, saved_.size(), protection, &ignored);
        FlushInstructionCache(GetCurrentProcess(), entry_, saved_.size());
    }
    ~SdkOffsetControl() {
        if (active_ != this) return;
        DWORD protection;
        if (VirtualProtect(entry_, saved_.size(), PAGE_EXECUTE_READWRITE, &protection)) {
            std::memcpy(entry_, saved_.data(), saved_.size());
            DWORD ignored;
            VirtualProtect(entry_, saved_.size(), protection, &ignored);
            FlushInstructionCache(GetCurrentProcess(), entry_, saved_.size());
        }
        active_ = nullptr;
        VirtualFree(trampoline_, 0, MEM_RELEASE);
        std::cerr << "research SetOffset calls=" << calls_ << '\n';
    }
};
