#define SDK_BRIDGE_IMPORT
#include "SdkBridge.h"
#include <windows.h>
#include <array>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <iomanip>
#include <string>
#include <vector>
static std::string utf8(const wchar_t*p){int n=WideCharToMultiByte(CP_UTF8,WC_ERR_INVALID_CHARS,p,-1,nullptr,0,nullptr,nullptr);std::string s(n,'\0');WideCharToMultiByte(CP_UTF8,WC_ERR_INVALID_CHARS,p,-1,s.data(),n,nullptr,nullptr);s.pop_back();return s;}
int wmain(int argc,wchar_t**argv){
    if(argc!=6 && argc!=7){std::cerr<<"source.lrv front.insv back.insv models output [mobile-frame-manifest]\n";return 2;}
    auto module=reinterpret_cast<unsigned char*>(GetModuleHandleW(L"MediaSDK.dll"));if(!module)return 3;
    const size_t sites[]={0x3183b70,0x318d090,0x2f2eaae};std::array<std::array<unsigned char,16>,3>before{};
    for(int i=0;i<3;++i)std::memcpy(before[i].data(),module+sites[i],16);
    auto source=utf8(argv[1]),front=utf8(argv[2]),back=utf8(argv[3]),models=utf8(argv[4]);std::filesystem::path output(argv[5]);
    std::filesystem::create_directories(output);std::ofstream report(output/"native-report.json");report<<"{\"source\":"<<std::quoted(source)<<",\"flowState\":1,\"accessory\":0,\"results\":[";
    if(argc==7){
        std::ifstream manifest{std::filesystem::path(argv[6])};std::vector<uint64_t>frames;std::string line;
        if(!manifest)return 4;
        while(std::getline(manifest,line)){
            if(frames.size()>=128||line.empty()||line.find_first_not_of("0123456789")!=std::string::npos)return 4;
            auto frame=std::stoull(line);if(!frames.empty()&&frame<=frames.back())return 4;frames.push_back(frame);
        }
        if(frames.empty())return 4;
        char error[4096]{};auto raw=output.u8string();std::string out(reinterpret_cast<const char*>(raw.data()),raw.size());
        int result=ia_sdk_export_apei_frames(source.c_str(),nullptr,out.c_str(),1280,640,frames.data(),static_cast<int>(frames.size()),0,1,models.c_str(),120000,error,sizeof(error));
        bool restored=true;for(int j=0;j<3;++j)restored=restored&&!std::memcmp(before[j].data(),module+sites[j],16);
        report<<"{\"label\":\"mobile-control\",\"status\":"<<result<<",\"frameCount\":"<<frames.size()<<",\"codeRestored\":"<<(restored?"true":"false")<<"}],\"passed\":"<<(result==0&&restored?"true":"false")<<'}';
        std::cerr<<"mobile-control status="<<result<<" restored="<<restored<<" "<<error<<'\n';return result==0&&restored?0:1;
    }
    uint64_t frame=0;bool passed=true;
    const char*labels[]={"generic-before","mobile-first","invalid-mobile-dimensions","mobile-second","generic-after"};
    for(int i=0;i<5;++i){
        auto dir=output/labels[i];std::filesystem::create_directory(dir);char error[4096]{};auto path=dir.u8string();std::string out(reinterpret_cast<const char*>(path.data()),path.size());
        int result;
        if(i==0||i==4)result=ia_sdk_export_frames(front.c_str(),back.c_str(),out.c_str(),1280,640,&frame,1,0,1,models.c_str(),120000,error,sizeof(error));
        else result=ia_sdk_export_apei_frames(source.c_str(),nullptr,out.c_str(),i==2?640:1280,i==2?320:640,&frame,1,0,1,models.c_str(),120000,error,sizeof(error));
        bool restored=true;for(int j=0;j<3;++j)restored=restored&&!std::memcmp(before[j].data(),module+sites[j],16);
        passed=passed&&restored&&(i==2?result!=0:result==0);
        if(i)report<<',';report<<"{\"label\":\""<<labels[i]<<"\",\"status\":"<<result<<",\"codeRestored\":"<<(restored?"true":"false")<<'}';report.flush();
        std::cerr<<labels[i]<<" status="<<result<<" restored="<<restored<<" "<<error<<'\n';
    }
    report<<"],\"passed\":"<<(passed?"true":"false")<<'}';return passed?0:1;
}