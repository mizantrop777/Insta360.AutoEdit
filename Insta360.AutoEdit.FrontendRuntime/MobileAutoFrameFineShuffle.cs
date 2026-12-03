using System.Numerics;
using System.Security.Cryptography;
using System.Buffers.Binary;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original FineShots shuffle paths. TrueRandomShuffle uses MT19937,
/// unlike RandomSamples' minstd engine, and consumes entropy even for empty input.</summary>
public static class MobileAutoFrameFineShuffle
{
    public static int[] Indices(int count,bool fixedChoices=false,Func<uint>? entropy=null)
    {
        if(fixedChoices)return Interleave(count);
        uint seed;
        if(entropy is not null)seed=entropy();
        else {Span<byte> bytes=stackalloc byte[4];RandomNumberGenerator.Fill(bytes);seed=BinaryPrimitives.ReadUInt32LittleEndian(bytes);}
        return Random(count,seed);
    }
    public static float Between(float start,float end,uint seed)
    {
        uint value=seed,first=0;
        for(uint i=1;i<=397;i++){value=unchecked(1812433253u*(value^(value>>30))+i);if(i==1)first=value;}
        uint sample=value^(((seed&0x80000000u)|(first&0x7ffffffeu))>>1)^((first&1)!=0?0x9908b0dfu:0u);
        sample^=sample>>11;sample^=(sample<<7)&0x9d2c5680u;sample^=(sample<<15)&0xefc60000u;sample^=sample>>18;
        float fraction=(float)((double)sample/4294967296d);
        return MathF.FusedMultiplyAdd(end-start,fraction,start);
    }
    public static float Between(float start,float end,Func<uint>? entropy=null)
    {
        uint seed;
        if(entropy is not null)seed=entropy();
        else {Span<byte> bytes=stackalloc byte[4];RandomNumberGenerator.Fill(bytes);seed=BinaryPrimitives.ReadUInt32LittleEndian(bytes);}
        return Between(start,end,seed);
    }
    public static int[] Interleave(int count)
    {
        if(count<0||count>1000000)throw new ArgumentOutOfRangeException(nameof(count));
        var output=new List<int>(count);int half=count/2;
        for(int i=0;i<Math.Max(half,count-half);i++){if(i<half)output.Add(i);if(i+half<count)output.Add(i+half);}
        return output.ToArray();
    }
    public static int[] Random(int count,uint seed)
    {
        if(count<0||count>1000000)throw new ArgumentOutOfRangeException(nameof(count));
        var state=new uint[624];state[0]=seed;for(int i=1;i<624;i++)state[i]=unchecked(1812433253u*(state[i-1]^(state[i-1]>>30))+(uint)i);
        int cursor=624;
        uint Next()
        {
            if(cursor==624)
            {
                for(int i=0;i<624;i++){uint value=(state[i]&0x80000000u)|(state[(i+1)%624]&0x7fffffffu);state[i]=state[(i+397)%624]^(value>>1)^((value&1)!=0?0x9908b0dfu:0u);}
                cursor=0;
            }
            uint sample=state[cursor++];sample^=sample>>11;sample^=(sample<<7)&0x9d2c5680u;sample^=(sample<<15)&0xefc60000u;return sample^(sample>>18);
        }
        uint Uniform(uint range)
        {
            if(range==1)return 0;
            int bits=BitOperations.Log2(range-1)+1;uint mask=uint.MaxValue>>(32-bits);
            uint value;do{value=Next()&mask;}while(value>=range);return value;
        }
        var output=Enumerable.Range(0,count).ToArray();
        for(int i=0;i+1<count;i++){int other=i+(int)Uniform((uint)(count-i));if(other!=i)(output[i],output[other])=(output[other],output[i]);}
        return output;
    }
}
