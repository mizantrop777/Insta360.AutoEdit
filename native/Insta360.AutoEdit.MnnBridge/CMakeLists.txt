cmake_minimum_required(VERSION 3.20)
project(Insta360MnnBridge LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

set(MNN_ROOT "${CMAKE_CURRENT_LIST_DIR}/../../runtime/mnn" CACHE PATH "MNN headers and libraries")
option(INSTA360_MNN_BRIDGE_STATIC "Build a static bridge for Native AOT" OFF)
if(INSTA360_MNN_BRIDGE_STATIC)
    set(MNN_BUILD_DIR "${MNN_ROOT}/lib/static" CACHE PATH "MNN static library directory")
else()
    set(MNN_BUILD_DIR "${MNN_ROOT}/lib/shared" CACHE PATH "MNN import library directory")
endif()
set(MNN_RUNTIME_DLL "${MNN_ROOT}/bin/MNN.dll" CACHE FILEPATH "MNN runtime DLL")

if(INSTA360_MNN_BRIDGE_STATIC)
    add_library(Insta360MnnBridge STATIC Insta360MnnBridge.cpp)
    target_compile_definitions(Insta360MnnBridge PRIVATE INSTA360_MNN_BRIDGE_STATIC)
    if(MSVC)
        set_property(TARGET Insta360MnnBridge PROPERTY MSVC_RUNTIME_LIBRARY "MultiThreaded")
    endif()
else()
    add_library(Insta360MnnBridge SHARED Insta360MnnBridge.cpp)
endif()
target_compile_definitions(Insta360MnnBridge PRIVATE INSTA360_MNN_BRIDGE_EXPORTS WIN32_LEAN_AND_MEAN)
target_include_directories(Insta360MnnBridge PRIVATE
    "${MNN_ROOT}/include"
    "${MNN_ROOT}/schema/current"
    "${MNN_ROOT}/3rd_party/flatbuffers/include")
target_link_libraries(Insta360MnnBridge PRIVATE "${MNN_BUILD_DIR}/MNN.lib")

if(NOT INSTA360_MNN_BRIDGE_STATIC)
    add_custom_command(TARGET Insta360MnnBridge POST_BUILD
        COMMAND ${CMAKE_COMMAND} -E copy_if_different
            "${MNN_RUNTIME_DLL}"
            "$<TARGET_FILE_DIR:Insta360MnnBridge>/MNN.dll")
endif()

