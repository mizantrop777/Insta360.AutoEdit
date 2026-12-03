using System.Buffers.Binary;
namespace Insta360.AutoEdit.MobileCompat.Container;
/// <summary>GyroUtils::ParseGyroDataWithMemOptimized0x4cce094 record decoding.
/// Parameters are asset metadata ranges; no camera-name defaults are guessed.</summary>
public static class MobileGyroRawParser
{
    public static double[][] Parse(ReadOnlySpan<byte> payload,bool packed,uint accelerationRange,uint gyroRange)
    {
        int stride=packed?20:56;
        if(payload.Length%stride!=0||payload.Length/stride>3000000)throw new InvalidDataException("Invalid raw gyro record length.");
        if(accelerationRange==0||gyroRange==0||accelerationRange>1000000||gyroRange>1000000)throw new ArgumentException("Invalid gyro sensor ranges.");
        var records=new double[payload.Length/stride][];
        for(int i=0;i<records.Length;i++)
        {
            var source=payload.Slice(i*stride,stride);var value=new double[10];
            if(packed)
            {
                for(int j=0;j<6;j++)
                {
                    int raw=BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(8+j*2))-32768;
                    int scaled=unchecked(raw*(int)(j<3?accelerationRange:gyroRange));
                    double number=(double)scaled/32768;
                    value[j]=j<3?number:number*Math.PI/180;
                }
                value[9]=((double)BinaryPrimitives.ReadUInt64LittleEndian(source)*.001)*.001;
            }
            else
            {
                for(int j=0;j<6;j++)value[j]=BinaryPrimitives.ReadDoubleLittleEndian(source.Slice(8+j*8));
                value[9]=(double)BinaryPrimitives.ReadInt64LittleEndian(source)*.001;
            }
            records[i]=value;
        }
        return records;
    }
}
