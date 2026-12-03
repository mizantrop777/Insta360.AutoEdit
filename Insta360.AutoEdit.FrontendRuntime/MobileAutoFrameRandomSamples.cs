using System.Numerics;
using System.Security.Cryptography;
using System.Buffers.Binary;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original RandomSamples: OS entropy seeds minstd48271, native
/// independent-bit uniform draws drive forward Fisher-Yates, subset then sort.</summary>
public static class MobileAutoFrameRandomSamples
{
    public static int[] Sample(int population,int count)
    {
        if(population<=count)return Sample(population,count,0);
        Span<byte> bytes=stackalloc byte[4];RandomNumberGenerator.Fill(bytes);
        return Sample(population,count,BinaryPrimitives.ReadUInt32LittleEndian(bytes));
    }
    public static int[] Sample(int population,int count,uint entropySeed)
    {
        if(population<0||population>1000000)throw new ArgumentOutOfRangeException(nameof(population));
        if(count<0)throw new ArgumentOutOfRangeException(nameof(count));
        var values=Enumerable.Range(0,population).ToArray();if(population<=count)return values;
        ulong state=entropySeed%2147483647u;if(state<=1)state=1;
        uint Uniform(uint range)
        {
            if(range==1)return 0;
            int bits=BitOperations.Log2(range-1)+1;ulong mask=(1UL<<bits)-1,limit=2147483646UL&~mask;
            while(true)
            {
                state=state*48271%2147483647;ulong value=state-1;
                if(value>=limit)continue;
                uint sample=(uint)(value&mask);if(sample<range)return sample;
            }
        }
        for(int i=0;i+1<population;i++)
        {int offset=(int)Uniform((uint)(population-i));if(offset!=0)(values[i],values[i+offset])=(values[i+offset],values[i]);}
        var output=values.Take(count).ToArray();Array.Sort(output);return output;
    }
}
