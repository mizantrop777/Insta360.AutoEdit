cmake_minimum_required(VERSION 3.24)
project(Insta360MediaBridge LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

option(INSTA360_MEDIA_BRIDGE_STATIC "Build a static bridge for Native AOT" ON)

find_path(FFMPEG_INCLUDE_DIR libavformat/avformat.h REQUIRED)
find_library(AVFORMAT_LIBRARY NAMES avformat REQUIRED)
find_library(AVCODEC_LIBRARY NAMES avcodec REQUIRED)
find_library(AVUTIL_LIBRARY NAMES avutil REQUIRED)
find_library(SWSCALE_LIBRARY NAMES swscale REQUIRED)
find_library(SWRESAMPLE_LIBRARY NAMES swresample REQUIRED)

if(INSTA360_MEDIA_BRIDGE_STATIC)
    add_library(Insta360MediaBridge STATIC Insta360MediaBridge.cpp)
    target_compile_definitions(Insta360MediaBridge PRIVATE INSTA360_MEDIA_BRIDGE_STATIC)
    if(MSVC)
        set_property(TARGET Insta360MediaBridge PROPERTY MSVC_RUNTIME_LIBRARY "MultiThreaded")
    endif()
else()
    add_library(Insta360MediaBridge SHARED Insta360MediaBridge.cpp)
endif()

target_compile_definitions(Insta360MediaBridge PRIVATE
    INSTA360_MEDIA_BRIDGE_EXPORTS
    WIN32_LEAN_AND_MEAN
    NOMINMAX)

target_include_directories(Insta360MediaBridge PUBLIC
    "${CMAKE_CURRENT_LIST_DIR}"
    "${FFMPEG_INCLUDE_DIR}")

target_link_libraries(Insta360MediaBridge PRIVATE
    "${AVFORMAT_LIBRARY}"
    "${AVCODEC_LIBRARY}"
    "${AVUTIL_LIBRARY}"
    "${SWSCALE_LIBRARY}"
    "${SWRESAMPLE_LIBRARY}"
    secur32
    ncrypt
    crypt32
    ws2_32
    mfuuid
    strmiids
    ole32
    user32
    bcrypt)

