using System.Globalization;
using Insta360.AutoEdit.MobileCompat.AutoDirection;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Finish2 dense source-frame loop: increment 1/AssetInfoFPS until
/// last timestamp exclusively, interpolate final System directions, then original
/// getNumber fixed decimal formatting (float input, precision4 time/8 xyz).</summary>
public static class MobilePanoForwardResampler
{
    public static MobilePanoForwardDenseSample[] Resample(IReadOnlyList<double> times,
        IReadOnlyList<MobileAutoDirectionVector> directions,double assetFramesPerSecond)
    {
        if(!double.IsFinite(assetFramesPerSecond)||assetFramesPerSecond<=0||assetFramesPerSecond>1000)throw new ArgumentOutOfRangeException(nameof(assetFramesPerSecond));
        var track=new MobileAutoDirectionWorldTrack(times,directions);var result=new List<MobilePanoForwardDenseSample>();
        double step=1/assetFramesPerSecond;
        for(double time=times[0];time<times[^1];time+=step)
        {
            if(result.Count>=10000000)throw new InvalidDataException("Forward dense sequence exceeds supported size.");
            var d=track.At(time);
            result.Add(new(Number((float)time,4),Number((float)d.X,8),Number((float)d.Y,8),Number((float)d.Z,8)));
        }
        return result.ToArray();
    }
    // Original getNumber formats through std::ostringstream fixed + precision,
    // then parses with stof. Rounding binary doubles directly is not equivalent.
    private static float Number(float value,int digits)=>float.Parse(value.ToString("F"+digits,CultureInfo.InvariantCulture),CultureInfo.InvariantCulture);
}
