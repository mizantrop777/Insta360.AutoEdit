# OpenCV public header dependency

Only the public headers needed to call the existing MediaSDK OpenCV 4.7 DLLs are used. The DLL implementations are not rebuilt or replaced. `manifest.json` pins fetched files to the official OpenCV 4.7.0 tag. `opencv_modules.hpp` is a small generated declaration enabling core/imgproc headers; OpenCV internal generated CPU configuration is not used.

Rebuild native/Insta360.AutoEdit.CvBridge with CMake/Ninja in the MSVC x64 developer environment. Its exports accept already-loaded SDK module handles so the managed loader retains System32 CRT dependency resolution. Header version and decorated constructor/destructor/resize/cvtColor exports were checked against the actual SDK DLLs. DLLs must remain compatible with this pinned API.

The exact factor-based resize is required by LongTermLightMbTracker::GetNormPatchHist. Replacing its requested `fx/fy` with rounded target dimensions changes interpolation. Native Android whole-pipeline controls currently match all four histogram fixtures exactly on the SDK Windows implementation.

The bridge also exposes the original recovery patch similarity route (gray conversion, float normalization, spatial filter2D with constant border, maximum divided by pixel count). For these C++ expressions CMake generates import libraries from the actual SDK DLL exports using GenerateImports.ps1. It links the supplied DLLs; it does not rebuild OpenCV. The managed owner loads the pinned SDK core/imgproc modules with the established System32 CRT policy before loading this bridge. Eight original Android pipeline fixtures, including 128x128 DFT processing, agree within 1e-6.
