#include <windows.h>
#include <opencv2/core.hpp>
#include <opencv2/imgproc.hpp>
#include <cmath>
#include <new>
#include <stdexcept>
// Public OpenCV4.7 headers match the shipped DLLs. No OpenCV library is rebuilt.
// Bind the verified MSVC x64 constructor/destructor exports dynamically; callers
// pass already-loaded SDK module handles, retaining the installed CRT selection.
class MatView {
    alignas(cv::Mat) unsigned char storage_[sizeof(cv::Mat)];
    using Construct=cv::Mat*(__cdecl*)(void*,int,int,int,void*,size_t);
    using Destroy=void(__cdecl*)(void*);
    Destroy destroy_;
public:
    MatView(HMODULE core,int w,int h,void* data) {
        auto construct=reinterpret_cast<Construct>(GetProcAddress(core,"??0Mat@cv@@QEAA@HHHPEAX_K@Z"));
        destroy_=reinterpret_cast<Destroy>(GetProcAddress(core,"??1Mat@cv@@QEAA@XZ"));
        if (!construct || !destroy_) throw std::runtime_error("OpenCV Mat exports unavailable");
        construct(storage_,h,w,CV_8UC3,data,static_cast<size_t>(w)*3);
    }
    ~MatView() { destroy_(storage_); }
    cv::Mat& get() { return *std::launder(reinterpret_cast<cv::Mat*>(storage_)); }
    MatView(const MatView&)=delete;
};
extern "C" __declspec(dllexport) int ia_cv_resize_rgb_fx(void* core,void* imgproc,const unsigned char* source,
    int w,int h,unsigned char* output,int tw,int th,double fx,double fy) noexcept {
    try {
        if (!core || !imgproc || !source || !output || w<1 || h<1 || tw<1 || th<1 ||
            !std::isfinite(fx) || !std::isfinite(fy) || fx<=0 || fy<=0 ||
            std::nearbyint(w*fx)!=tw || std::nearbyint(h*fy)!=th) return 1;
        using Resize=void(__cdecl*)(const cv::_InputArray&,const cv::_OutputArray&,cv::Size,double,double,int);
        auto resize=reinterpret_cast<Resize>(GetProcAddress(static_cast<HMODULE>(imgproc),"?resize@cv@@YAXAEBV_InputArray@1@AEBV_OutputArray@1@V?$Size_@H@1@NNH@Z"));
        if (!resize) return 2;
        MatView a(static_cast<HMODULE>(core),w,h,const_cast<unsigned char*>(source)),b(static_cast<HMODULE>(core),tw,th,output);
        resize(a.get(),b.get(),cv::Size(),fx,fy,cv::INTER_LINEAR);
        return 0;
    } catch (...) { return 3; }
}
extern "C" __declspec(dllexport) int ia_cv_rgb_to_hsv(void* core,void* imgproc,const unsigned char* source,
    int w,int h,unsigned char* output) noexcept {
    try {
        if (!core || !imgproc || !source || !output || w<1 || h<1) return 1;
        using Convert=void(__cdecl*)(const cv::_InputArray&,const cv::_OutputArray&,int,int);
        auto convert=reinterpret_cast<Convert>(GetProcAddress(static_cast<HMODULE>(imgproc),"?cvtColor@cv@@YAXAEBV_InputArray@1@AEBV_OutputArray@1@HH@Z"));
        if (!convert) return 2;
        MatView a(static_cast<HMODULE>(core),w,h,const_cast<unsigned char*>(source)),b(static_cast<HMODULE>(core),w,h,output);
        convert(a.get(),b.get(),cv::COLOR_RGB2HSV,0);return 0;
    } catch (...) { return 3; }
}
// The recovery decision uses the original normalize-and-filter2D sequence,
// including OpenCV's constant-image and DFT behavior. A pointwise distance is
// not equivalent to the maximum spatial correlation returned by this route.
extern "C" __declspec(dllexport) int ia_cv_recovery_patch_similarity(void* core,void* imgproc,
    const unsigned char* current,const unsigned char* initial,int w,int h,double* result) noexcept {
    try {
        if (!core || !imgproc || !current || !initial || !result || w<1 || h<1 ||
            core!=GetModuleHandleW(L"opencv_core470.dll") || imgproc!=GetModuleHandleW(L"opencv_imgproc470.dll")) return 1;
        cv::Mat a(h,w,CV_8UC3,const_cast<unsigned char*>(current)),b(h,w,CV_8UC3,const_cast<unsigned char*>(initial));
        cv::Mat ga,gb,mean,sd,filtered;
        cv::cvtColor(a,ga,cv::COLOR_RGB2GRAY);cv::cvtColor(b,gb,cv::COLOR_RGB2GRAY);
        ga.convertTo(ga,CV_32F);gb.convertTo(gb,CV_32F);
        cv::meanStdDev(ga,mean,sd);ga=(ga-mean)/sd;
        cv::meanStdDev(gb,mean,sd);gb=(gb-mean)/sd;
        cv::filter2D(ga,filtered,-1,gb,cv::Point(-1,-1),0,cv::BORDER_CONSTANT);
        double maximum=0;cv::minMaxLoc(filtered,nullptr,&maximum);
        *result=maximum/static_cast<double>(w*h);return 0;
    } catch (...) { return 3; }
}

extern "C" __declspec(dllexport) int ia_cv_klt_flow(void* core,void* video,
    const unsigned char* previous,const unsigned char* next,int width,int height,
    const float* previousPoints,int count,float* nextPoints,unsigned char* status,float* error) noexcept {
    try {
        if(!core || !video || core!=GetModuleHandleW(L"opencv_core470.dll") || video!=GetModuleHandleW(L"opencv_video470.dll") ||
            !previous || !next || !previousPoints || !nextPoints || !status || !error || width<1 || height<1 || count<1) return 1;
        using Flow=void(__cdecl*)(const cv::_InputArray&,const cv::_InputArray&,const cv::_InputArray&,
            const cv::_InputOutputArray&,const cv::_OutputArray&,const cv::_OutputArray&,cv::Size,int,cv::TermCriteria,int,double);
        auto flow=reinterpret_cast<Flow>(GetProcAddress(static_cast<HMODULE>(video),
            "?calcOpticalFlowPyrLK@cv@@YAXAEBV_InputArray@1@00AEBV_InputOutputArray@1@AEBV_OutputArray@1@2V?$Size_@H@1@HVTermCriteria@1@HN@Z"));
        if(!flow) return 2;
        cv::Mat a(height,width,CV_8UC1,const_cast<unsigned char*>(previous)),b(height,width,CV_8UC1,const_cast<unsigned char*>(next));
        cv::Mat p(count,1,CV_32FC2,const_cast<float*>(previousPoints)),q(count,1,CV_32FC2,nextPoints),s(count,1,CV_8U,status),e(count,1,CV_32F,error);
        flow(a,b,p,q,s,e,cv::Size(5,5),3,cv::TermCriteria(3,30,.01),8,.0001);
        return 0;
    } catch(...) {return 3;}
}

struct IaCvKeyPoint {float x,y,size,angle,response;int octave,classId;};
static_assert(sizeof(IaCvKeyPoint)==28);
extern "C" __declspec(dllexport) int ia_cv_klt_fast(void* core,void* features,
    const unsigned char* source,int width,int height,IaCvKeyPoint* output,int capacity,int* count) noexcept {
    try {
        if(!core || !features || core!=GetModuleHandleW(L"opencv_core470.dll") || features!=GetModuleHandleW(L"opencv_features2d470.dll") || !source || !output || !count || width<1 || height<1) return 1;
        using Fast=void(__cdecl*)(const cv::_InputArray&,std::vector<cv::KeyPoint>&,int,bool);
        auto fast=reinterpret_cast<Fast>(GetProcAddress(static_cast<HMODULE>(features),"?FAST@cv@@YAXAEBV_InputArray@1@AEAV?$vector@VKeyPoint@cv@@V?$allocator@VKeyPoint@cv@@@std@@@std@@H_N@Z"));
        if(!fast) return 2;
        cv::Mat image(height,width,CV_8UC1,const_cast<unsigned char*>(source));std::vector<cv::KeyPoint> points;
        fast(image,points,10,true);if(points.size()>static_cast<size_t>(capacity)) return 4;
        for(size_t i=0;i<points.size();i++) {const auto& p=points[i];output[i]={p.pt.x,p.pt.y,p.size,p.angle,p.response,p.octave,p.class_id};}
        *count=static_cast<int>(points.size());return 0;
    } catch(...) {return 3;}
}
extern "C" __declspec(dllexport) int ia_cv_klt_good_features(void* core,void* imgproc,
    const unsigned char* source,const unsigned char* mask,int width,int height,float* output,int capacity,int* count) noexcept {
    try {
        if(!core || !imgproc || core!=GetModuleHandleW(L"opencv_core470.dll") || imgproc!=GetModuleHandleW(L"opencv_imgproc470.dll") || !source || !output || !count || width<1 || height<1) return 1;
        cv::Mat image(height,width,CV_8UC1,const_cast<unsigned char*>(source)),maskImage;
        if(mask) maskImage=cv::Mat(height,width,CV_8UC1,const_cast<unsigned char*>(mask));
        std::vector<cv::Point2f> points;cv::goodFeaturesToTrack(image,points,180,.001,10,maskImage,3,false,.4);
        if(points.size()>static_cast<size_t>(capacity)) return 4;
        for(size_t i=0;i<points.size();i++) {output[2*i]=points[i].x;output[2*i+1]=points[i].y;}
        *count=static_cast<int>(points.size());return 0;
    } catch(...) {return 3;}
}

extern "C" __declspec(dllexport) int ia_cv_forward_gray(void* core,void* imgproc,
    const unsigned char* source,int width,int height,unsigned char* output) noexcept {
    try {
        if(!core||!imgproc||core!=GetModuleHandleW(L"opencv_core470.dll")||imgproc!=GetModuleHandleW(L"opencv_imgproc470.dll")||!source||!output||width<1||height<1)return 1;
        cv::Mat rgb(height,width,CV_8UC3,const_cast<unsigned char*>(source)),gray;
        // Input is RGB24 from WIC, whereas Android's MatPacket is BGR/BGRA.
        // Preserve channel semantics, and convert BEFORE the 512x256 resize.
        cv::cvtColor(rgb,gray,cv::COLOR_RGB2GRAY);
        cv::Mat destination(256,512,CV_8UC1,output);
        cv::resize(gray,destination,cv::Size(512,256),0,0,cv::INTER_LINEAR);
        return 0;
    } catch(...) {return 3;}
}
