#define SDK_BRIDGE_IMPORT
#include "SdkBridge.h"
#include <windows.h>
#include <wincodec.h>
#include <wrl/client.h>
#include <filesystem>
#include <fstream>
#include <vector>
#include <limits>
#include <iostream>
#include <string>
#include "OpenCvRgbResize.h"

static void check(HRESULT result) {
    if (FAILED(result)) throw std::runtime_error("Windows image decode failed: " + std::to_string(static_cast<unsigned long>(result)));
}
static void save_rgb(const std::filesystem::path& image_path, const std::filesystem::path& rgb,
    int width, int height, int target_width, int target_height, OpenCvRgbResize* resizer) {
    HRESULT initialized = CoInitializeEx(nullptr, COINIT_MULTITHREADED);
    check(initialized);
    struct Cleanup { ~Cleanup() { CoUninitialize(); } } cleanup;
    using Microsoft::WRL::ComPtr;
    ComPtr<IWICImagingFactory> factory;
    check(CoCreateInstance(CLSID_WICImagingFactory, nullptr, CLSCTX_INPROC_SERVER, IID_PPV_ARGS(&factory)));
    ComPtr<IWICBitmapDecoder> decoder;
    check(factory->CreateDecoderFromFilename(image_path.c_str(), nullptr, GENERIC_READ, WICDecodeMetadataCacheOnLoad, &decoder));
    ComPtr<IWICBitmapFrameDecode> image;
    check(decoder->GetFrame(0, &image));
    UINT actual_width, actual_height;
    check(image->GetSize(&actual_width, &actual_height));
    if (actual_width != static_cast<UINT>(width) || actual_height != static_cast<UINT>(height))
        throw std::runtime_error("SDK image dimensions do not match request");
    size_t byte_count = static_cast<size_t>(width) * height * 3;
    if (byte_count > (std::numeric_limits<UINT>::max)()) throw std::runtime_error("SDK image too large");
    ComPtr<IWICFormatConverter> converter;
    check(factory->CreateFormatConverter(&converter));
    check(converter->Initialize(image.Get(), GUID_WICPixelFormat24bppRGB, WICBitmapDitherTypeNone, nullptr, 0, WICBitmapPaletteTypeCustom));
    std::vector<unsigned char> pixels(byte_count);
    check(converter->CopyPixels(nullptr, width * 3, static_cast<UINT>(byte_count), pixels.data()));
    if (width != target_width || height != target_height) {
        if (!resizer) throw std::runtime_error("Missing APEI image resizer");
        pixels = resizer->run(pixels, width, height, target_width, target_height);
    }
    std::ofstream output(rgb, std::ios::binary);
    output.write(reinterpret_cast<const char*>(pixels.data()), pixels.size());
    if (!output) throw std::runtime_error("Could not write RGB panorama");
}

static std::string utf8(const wchar_t* value) {
    int count = WideCharToMultiByte(CP_UTF8, WC_ERR_INVALID_CHARS, value, -1, nullptr, 0, nullptr, nullptr);
    if (count == 0) throw std::runtime_error("Invalid Unicode argument");
    std::string result(count, '\0');
    WideCharToMultiByte(CP_UTF8, WC_ERR_INVALID_CHARS, value, -1, result.data(), count, nullptr, nullptr);
    result.pop_back();
    return result;
}
int wmain(int argc, wchar_t** argv) {
    try {
        char message[4096]{};
        if (argc == 2 && std::wstring(argv[1]) == L"--version") {
            int status = ia_sdk_version(message, sizeof(message));
            std::cout << message << std::endl;
            return status == 0 ? 0 : 1;
        }
        if (argc == 10 && std::wstring(argv[1]) == L"--preview-video") {
            std::string back = std::wstring(argv[3]) == L"-" ? "" : utf8(argv[3]);
            int status = ia_sdk_export_preview_video(utf8(argv[2]).c_str(), back.c_str(), utf8(argv[4]).c_str(),
                std::stoi(argv[5]), std::stoi(argv[6]), std::stoi(argv[7]), utf8(argv[8]).c_str(), std::stoi(argv[9]), message, sizeof(message));
            if (status) std::cerr << message << std::endl;
            return status == 0 ? 0 : 1;
        }
        if(argc==12 && (std::wstring(argv[1])==L"--forward-motion"||std::wstring(argv[1])==L"--forward-imu-state"||std::wstring(argv[1])==L"--forward-lrv-motion")) {
            if(std::stoi(argv[5])!=1280||std::stoi(argv[6])!=640||std::stoi(argv[9])!=1)
                throw std::invalid_argument("Forward motion requires accepted 1280x640 FlowState contract");
            std::ifstream manifest{std::filesystem::path(argv[7])};
            if(!manifest)throw std::runtime_error("Cannot read motion frame manifest");
            std::vector<uint64_t> indices;std::string line;
            while(std::getline(manifest,line)){
                if(indices.size()>=100000||line.empty()||line.find_first_not_of("0123456789")!=std::string::npos)
                    throw std::runtime_error("Invalid motion frame manifest");
                indices.push_back(std::stoull(line));
            }
            const wchar_t* models_env=_wgetenv(L"INSTA360_MEDIASDK_MODELS");
            auto models=models_env?utf8(models_env):std::string();
            bool lrv_motion=std::wstring(argv[1])==L"--forward-lrv-motion";
            if(lrv_motion&&std::wstring(argv[3])!=L"-")throw std::invalid_argument("LRV motion requires dash back path");
            int status=std::wstring(argv[1])==L"--forward-imu-state"
                ?ia_sdk_export_forward_imu_state(utf8(argv[2]).c_str(),utf8(argv[3]).c_str(),utf8(argv[4]).c_str(),std::stoi(argv[8]),models.c_str(),std::stoi(argv[10]),message,sizeof(message))
                :(lrv_motion?ia_sdk_export_forward_lrv_motion:ia_sdk_export_forward_motion)(utf8(argv[2]).c_str(),lrv_motion?nullptr:utf8(argv[3]).c_str(),utf8(argv[4]).c_str(),
                indices.data(),static_cast<int>(indices.size()),std::stoi(argv[11]),std::stoi(argv[8]),models.c_str(),
                std::stoi(argv[10]),message,sizeof(message));
            if(status!=0)std::cerr<<"MediaSDK motion error "<<status<<": "<<message<<std::endl;
            if(status==0)std::filesystem::remove(std::filesystem::path(argv[4])/L"0.png");
            return status==0?0:1;
        }
        bool export_hq=argc==11&&(std::wstring(argv[1])==L"--export-frames"||std::wstring(argv[1])==L"--export-colorplus-frames");
        bool color_plus = argc == 11 && (std::wstring(argv[1]) == L"--accepted-colorplus-frames"||std::wstring(argv[1])==L"--export-colorplus-frames");
        bool accepted_lrv=argc==11&&std::wstring(argv[1])==L"--accepted-lrv-frames";
        bool accepted = accepted_lrv || argc == 11 && (std::wstring(argv[1]) == L"--accepted-frames" || color_plus || export_hq);
        bool apei = accepted || argc == 11 && (std::wstring(argv[1]) == L"--apei-frames" ||
            std::wstring(argv[1]) == L"--apei-lrv-frames");
        bool single_input = accepted_lrv || apei && std::wstring(argv[1]) == L"--apei-lrv-frames";
        bool batch = argc == 11 && (std::wstring(argv[1]) == L"--frames" || apei);
        if (argc != 11 || (!batch && std::wstring(argv[1]) != L"--frame")) {
            std::cerr << "Usage: --frame|--frames|--apei-frames|--apei-lrv-frames|--accepted-frames source back-or-dash output-dir width height frame-index|indices-file accessory flowstate timeout-ms\n";
            return 2;
        }
        std::vector<uint64_t> frames;
        if (batch) {
            std::ifstream manifest{std::filesystem::path(argv[7])};
            if (!manifest) throw std::runtime_error("Cannot read frame manifest");
            std::string line;
            while (std::getline(manifest, line)) {
                if (frames.size() >= 128 || line.empty() || line.find_first_not_of("0123456789") != std::string::npos)
                    throw std::runtime_error("Invalid frame manifest");
                frames.push_back(std::stoull(line));
            }
        } else frames.push_back(std::stoull(argv[7]));
        const wchar_t* models_env = _wgetenv(L"INSTA360_MEDIASDK_MODELS");
        std::string models = models_env ? utf8(models_env) : std::string();
        int target_width = std::stoi(argv[5]), target_height = std::stoi(argv[6]);
        if(export_hq&&(target_width<2560||target_width>8192||target_width%8!=0||target_height*2!=target_width))throw std::invalid_argument("Invalid high resolution export dimensions");
        if (apei && !export_hq && (target_width != 896 || target_height != 448) && !(accepted && target_width == 1280 && target_height == 640))
            throw std::invalid_argument("Mobile APEI output must be 896x448");
        if (single_input && std::wstring(argv[3]) != L"-")
            throw std::invalid_argument("Single LRV input requires dash for back path");
        int render_width = apei && !export_hq ? 1280 : target_width;
        int render_height = apei && !export_hq ? 640 : target_height;
        std::unique_ptr<OpenCvRgbResize> resizer;
        if (apei) resizer = std::make_unique<OpenCvRgbResize>();
        int status = apei
            ? (accepted_lrv ? ia_sdk_export_accepted_lrv_frames : color_plus ? ia_sdk_export_accepted_colorplus_frames : accepted ? ia_sdk_export_accepted_frames : ia_sdk_export_apei_frames)(utf8(argv[2]).c_str(), single_input ? nullptr : utf8(argv[3]).c_str(),
                utf8(argv[4]).c_str(), render_width, render_height,
                frames.data(), static_cast<int>(frames.size()), std::stoi(argv[8]), std::stoi(argv[9]),
                models.c_str(), std::stoi(argv[10]), message, sizeof(message))
            : ia_sdk_export_frames(utf8(argv[2]).c_str(), utf8(argv[3]).c_str(), utf8(argv[4]).c_str(),
                render_width, render_height, frames.data(), static_cast<int>(frames.size()), std::stoi(argv[8]),
                std::stoi(argv[9]), models.c_str(), std::stoi(argv[10]), message, sizeof(message));
        if (status != 0) std::cerr << "MediaSDK error " << status << ": " << message << std::endl;
        if (status == 0) {
            std::filesystem::path directory(argv[4]);
            bool bitmap=std::filesystem::is_regular_file(directory/L"image-transport.json");
            for (uint64_t index : frames) {
                std::wstring frame = std::to_wstring(index);
                auto image_path=directory/(frame+(bitmap?L".bmp":L".png"));
                save_rgb(image_path, directory / (frame + L".rgb"), render_width, render_height,
                    target_width, target_height, resizer.get());
                if (batch) std::filesystem::remove(image_path);
            }
        }
        return status == 0 ? 0 : 1;
    } catch (const std::exception& e) { std::cerr << e.what() << std::endl; return 2; }
}
