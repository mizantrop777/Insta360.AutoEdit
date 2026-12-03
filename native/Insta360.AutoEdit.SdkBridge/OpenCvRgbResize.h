#pragma once
#include <windows.h>
#include <vector>
#include <stdexcept>

// Use the C API exported by the OpenCV 4.7 runtime supplied with MediaSDK 3.1.5.
// Opaque CvMat headers avoid depending on the private C++ cv::Mat ABI.
class OpenCvRgbResize {
    HMODULE core_ = nullptr, imgproc_ = nullptr;
    using Create = void* (__cdecl*)(int, int, int);
    using SetData = void (__cdecl*)(void*, void*, int);
    using Release = void (__cdecl*)(void**);
    using Resize = void (__cdecl*)(const void*, void*, int);
    Create create_ = nullptr;
    SetData set_data_ = nullptr;
    Release release_ = nullptr;
    Resize resize_ = nullptr;
public:
    OpenCvRgbResize() {
        core_ = LoadLibraryW(L"opencv_core470.dll");
        imgproc_ = LoadLibraryW(L"opencv_imgproc470.dll");
        if (core_) {
            create_ = reinterpret_cast<Create>(GetProcAddress(core_, "cvCreateMatHeader"));
            set_data_ = reinterpret_cast<SetData>(GetProcAddress(core_, "cvSetData"));
            release_ = reinterpret_cast<Release>(GetProcAddress(core_, "cvReleaseMat"));
        }
        if (imgproc_) resize_ = reinterpret_cast<Resize>(GetProcAddress(imgproc_, "cvResize"));
        if (!create_ || !set_data_ || !release_ || !resize_) {
            if (imgproc_) FreeLibrary(imgproc_);
            if (core_) FreeLibrary(core_);
            throw std::runtime_error("SDK OpenCV RGB resize API is unavailable");
        }
    }
    ~OpenCvRgbResize() { FreeLibrary(imgproc_); FreeLibrary(core_); }
    OpenCvRgbResize(const OpenCvRgbResize&) = delete;
    OpenCvRgbResize& operator=(const OpenCvRgbResize&) = delete;
    std::vector<unsigned char> run(std::vector<unsigned char>& source, int width, int height,
        int target_width, int target_height) {
        if (source.size() != static_cast<size_t>(width) * height * 3 ||
            width <= 0 || height <= 0 || target_width <= 0 || target_height <= 0)
            throw std::invalid_argument("Invalid RGB resize dimensions");
        std::vector<unsigned char> output(static_cast<size_t>(target_width) * target_height * 3);
        void* a = nullptr;
        void* b = nullptr;
        try {
            a = create_(height, width, 16); // CV_8UC3
            b = create_(target_height, target_width, 16);
            if (!a || !b) throw std::runtime_error("Could not allocate OpenCV image headers");
            set_data_(a, source.data(), width * 3);
            set_data_(b, output.data(), target_width * 3);
            resize_(a, b, 1); // INTER_LINEAR, mobile GeneralModelPreprocess.
        } catch (...) { if (b) release_(&b); if (a) release_(&a); throw; }
        release_(&b);
        release_(&a);
        return output;
    }
};
