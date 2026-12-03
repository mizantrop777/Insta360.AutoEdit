using Insta360.AutoEdit.MobileCompat.ExtraMetadataProtobuf;
using Insta360.AutoEdit.MobileCompat.AutoDirection;
using Insta360.AutoEdit.MobileCompat.Container;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoForwardImuData(int GyroType,MobileSmoothedAhrs Ahrs,double[][] GyroRecords,long FirstTimestampRaw,bool Packed);
/// <summary>Bounded decoders for SDK-extracted AHRS and official raw gyro.
/// Raw timestamp conversion follows the mobile packed20 / unpacked56 branches.</summary>
public static class MobilePanoForwardImuDataReader
{
    public static MobilePanoForwardImuData Read(string ahrsPath,string originalPath)=>Read(File.ReadAllBytes(ahrsPath),originalPath);
    public static MobilePanoForwardImuData Read(byte[] ahrsData,string originalPath)
    {
        using var ahrs=new BinaryReader(new MemoryStream(ahrsData,writable:false));
        if(!ahrs.ReadBytes(8).AsSpan().SequenceEqual("IAAHRS1\0"u8))throw new InvalidDataException("Unknown AHRS binary contract.");
        ulong count=ahrs.ReadUInt64();int type=ahrs.ReadInt32();int reserved=ahrs.ReadInt32();
        if(count is <1 or >3000000 || reserved!=0 || type is <0 or >65535 || ahrs.BaseStream.Length!=56+checked((long)count*40))throw new InvalidDataException("Invalid AHRS binary length.");
        for(int j=0;j<4;j++)if(!double.IsFinite(ahrs.ReadDouble()))throw new InvalidDataException("Nonfinite AHRS mean quaternion.");
        var times=new double[checked((int)count)];var quaternions=new MobileAutoDirectionQuaternion[times.Length];
        for(int i=0;i<times.Length;i++)
        {
            times[i]=ahrs.ReadDouble();double x=ahrs.ReadDouble(),y=ahrs.ReadDouble(),z=ahrs.ReadDouble(),w=ahrs.ReadDouble();
            if(!double.IsFinite(times[i])||!double.IsFinite(x)||!double.IsFinite(y)||!double.IsFinite(z)||!double.IsFinite(w))throw new InvalidDataException("Nonfinite AHRS data.");
            quaternions[i]=new(x,y,z,w);
        }

        using var container=Insta360ExtraInfoReader.Open(originalPath);
        var packet=container.ReadFrame(3);
        var metadata=ExtraMetadata.Parser.ParseFrom(container.ReadFrame(1));
        uint accelerationRange=metadata.GyroCfgInfo?.AccRange??0;
        uint gyroRange=metadata.GyroCfgInfo?.GyroRange??0;
        // Original ExtraInfoAsset defaults and malformed-config fallback.
        if(accelerationRange==0)accelerationRange=8;if(gyroRange==0)gyroRange=2000;
        var records=MobileGyroRawParser.Parse(packet,metadata.IsRawGyro,accelerationRange,gyroRange);
        for(int i=0;i<records.Length;i++)
        {
            if(records[i].Any(v=>!double.IsFinite(v)) || (i>0&&records[i][9]<=records[i-1][9]))throw new InvalidDataException("Invalid source gyro data.");
        }
        return new(type,new(times,quaternions),records,metadata.FirstFrameTimestamp,metadata.IsRawGyro);
    }
}
