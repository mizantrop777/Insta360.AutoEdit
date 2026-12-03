// Research-only timing inventory. Never prints serial numbers or GPS data.
#include <metaData.h>
#include <algorithm>
#include <exception>
#include <iomanip>
#include <fstream>
#include <iostream>
#include <vector>

int main(int argc, char** argv) {
    if (argc != 2 && argc != 3) { std::cerr << "source.insv|source.lrv [exposure-prefix.json]\n"; return 2; }
    try {
        ins_metadata::MetaDataParser metadata;
        if (!metadata.Parse(argv[1])) { std::cerr << "Metadata parse failed\n"; return 1; }
        std::cout << std::setprecision(15) << "camera=" << metadata.GetCameraType()
            << " first_timestamp_raw=" << metadata.GetFirstTimeStamp() << '\n';
        std::vector<GyroDataItem_t> gyro;
        std::vector<ExposureDataItem_t> exposure;
        bool has_gyro=metadata.GetGyroData(gyro), has_exposure=metadata.GetExposureData(exposure);
        if (argc == 3) {
            std::ofstream output(argv[2]);
            if (!output) throw std::runtime_error("Cannot write exposure prefix");
            output << std::setprecision(17) << "{\"firstTimestampRaw\":" << metadata.GetFirstTimeStamp()
                << ",\"totalExposureCount\":" << exposure.size() << ",\"items\":[";
            for (size_t index=0; index<(std::min)(exposure.size(),size_t(256)); index++) {
                if (index) output << ',';
                output << "{\"timestamp\":" << exposure[index].timestamp
                    << ",\"shutterSeconds\":" << exposure[index].shutter_speed_s << '}';
            }
            output << "]}\n";
            if (!output) throw std::runtime_error("Exposure prefix write failed");
        }
        std::cout << "gyro_ok=" << has_gyro << " count=" << gyro.size() << '\n';
        if (!gyro.empty()) {
            std::cout << "gyro_first=" << gyro.front().timestamp << " last=" << gyro.back().timestamp << '\n';
            for (size_t i=0;i<(std::min)(gyro.size(),size_t(4));i++) {
                const auto& sample=gyro[i];
                std::cout << "gyro["<<i<<"] timestamp="<<sample.timestamp
                    <<" accel="<<sample.acceleration[0]<<","<<sample.acceleration[1]<<","<<sample.acceleration[2]
                    <<" rotation="<<sample.rotation[0]<<","<<sample.rotation[1]<<","<<sample.rotation[2]<<'\n';
            }
        }
        std::cout << "exposure_ok=" << has_exposure << " count=" << exposure.size() << '\n';
        if (!exposure.empty()) {
            std::cout << "exposure_first_raw=" << exposure.front().timestamp << " last_raw=" << exposure.back().timestamp << '\n';
            for (size_t i=0;i<(std::min)(exposure.size(),size_t(4));i++)
                std::cout<<"exposure["<<i<<"] timestamp_raw="<<exposure[i].timestamp<<" shutter_s="<<exposure[i].shutter_speed_s<<'\n';
        }
        return has_gyro && has_exposure && !gyro.empty() && !exposure.empty() ? 0 : 1;
    } catch (const std::exception& error) { std::cerr << error.what() << '\n'; return 1; }
}
