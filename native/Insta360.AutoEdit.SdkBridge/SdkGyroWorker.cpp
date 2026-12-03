// Independent process using the supplied official metadata decoder.
#include <metaData.h>
#include <windows.h>
#include <cmath>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <vector>
static std::string utf8(const wchar_t* value){
    int count=WideCharToMultiByte(CP_UTF8,WC_ERR_INVALID_CHARS,value,-1,nullptr,0,nullptr,nullptr);
    if(!count)throw std::runtime_error("Invalid Unicode path");std::string result(count,0);
    WideCharToMultiByte(CP_UTF8,WC_ERR_INVALID_CHARS,value,-1,result.data(),count,nullptr,nullptr);result.pop_back();return result;
}
int wmain(int argc,wchar_t**argv){
    if(argc!=3){std::cerr<<"Usage: source.insv output-gyro.bin\n";return 2;}
    try{
        ins_metadata::MetaDataParser parser;
        if(!parser.Parse(utf8(argv[1])))throw std::runtime_error("Metadata parse failed");
        std::vector<GyroDataItem_t> values;
        if(!parser.GetGyroData(values)||values.empty()||values.size()>3000000)throw std::runtime_error("Invalid raw gyro data");
        static_assert(sizeof(GyroDataItem_t)==56);
        for(size_t i=0;i<values.size();++i){
            auto& v=values[i];if(i&&v.timestamp<=values[i-1].timestamp)throw std::runtime_error("Unordered raw gyro time");
            for(int j=0;j<3;++j)if(!std::isfinite(v.acceleration[j])||!std::isfinite(v.rotation[j]))throw std::runtime_error("Nonfinite raw gyro data");
        }
        std::ofstream output(std::filesystem::path(argv[2]),std::ios::binary);
        const char magic[8]={'I','A','G','Y','R','O','1',0};uint64_t count=values.size();int64_t first=parser.GetFirstTimeStamp();
        output.write(magic,8);output.write(reinterpret_cast<const char*>(&count),8);output.write(reinterpret_cast<const char*>(&first),8);
        output.write(reinterpret_cast<const char*>(values.data()),static_cast<std::streamsize>(count*56));output.flush();
        if(!output)throw std::runtime_error("Cannot save raw gyro data");
        std::cout<<"Raw gyro samples="<<count<<"\n";return 0;
    }catch(const std::exception&e){std::cerr<<e.what()<<'\n';return 1;}
}
