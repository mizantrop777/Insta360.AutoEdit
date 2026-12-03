namespace Insta360.AutoEdit.MobileCompat.AutoDirection;
public sealed record MobileAutoDirectionSmoothingResult(int Code,MobileAutoDirectionVector[] Directions);

/// <summary>Original System.smoothDirection, including its short-input status
/// and replacement of the leading window by the sample at window index.</summary>
public static class MobileAutoDirectionSmoothing
{
    public static MobileAutoDirectionSmoothingResult Run(IReadOnlyList<MobileAutoDirectionVector> input,int window=5,int passes=1)
    {
        if(window<0) throw new ArgumentOutOfRangeException(nameof(window));
        var result=input.ToArray();if(passes<1) return new(0,result);
        if(result.Length<=window)
        {
            if(result.Length>=2) Array.Fill(result,result[^1]);
            return new(10003,result);
        }
        for(int pass=0;pass<passes;pass++)
        {
            for(int i=0;i<window;i++) result[i]=result[window];
            var quaternions=result.Select(MobileAutoDirectionQuaternionMath.FromRotationVector).ToArray();
            quaternions=MobileAutoDirectionQuaternionMath.BoxFilter(quaternions,window);
            result=quaternions.Select(MobileAutoDirectionQuaternionMath.ToRotationVector).ToArray();
        }
        return new(0,result);
    }
}
