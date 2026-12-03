using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original final whole-proposal gates for Animal and Landscape.
/// Their threshold inclusivity differs; preserve native FLOAT ratios and
/// double epsilon comparisons. Native constructors set both ratios to0.5.</summary>
public static class MobilePanoFilterBasicResults
{
    private static float Fraction(IReadOnlyList<int> flags)
    {
        if(flags.Count==0)return 0;
        int sum=0;foreach(int f in flags)sum=unchecked(sum+f);
        return (float)sum/flags.Count;
    }
    public static bool Animal(IReadOnlyList<int> frames,int fps,IReadOnlyList<int> flags)
        =>(double)Fraction(flags)-.5f>0.000001
          &&(double)MobilePanoFilterPositiveDuration.Calculate(frames,fps,flags)-2.0>0.000001;
    public static bool Landscape(IReadOnlyList<int> flags)=>(double).5f-Fraction(flags)<=0.000001;
    // Activity is the native public-data string, not the detector scene label.
    // Caller must derive both role sets through the preceding original filters.
    public static bool TravelPartners(IReadOnlyList<int> frames,int fps,IReadOnlyList<int> flags,
        string activity,bool mainRole,bool secondaryRole)
        =>activity=="travel"&&mainRole&&!secondaryRole
          &&5.0-MobilePanoFilterPositiveDuration.Calculate(frames,fps,flags)<=0.000001;
    public static bool SkiingPartners(IReadOnlyList<int> frames,int fps,IReadOnlyList<int> flags,
        string activity,bool secondaryRole)
        =>activity=="ski"&&!secondaryRole
          &&(double)MobilePanoFilterPositiveDuration.Calculate(frames,fps,flags)-3.0>0.000001;
    public static bool DivingPartners(IReadOnlyList<int> frames,int fps,IReadOnlyList<int> flags,
        string activity,bool secondaryRole)
        =>activity=="diving"&&!secondaryRole&&flags.Count>0
          &&(double)MobilePanoFilterPositiveDuration.Calculate(frames,fps,flags)-3.0>0.000001
          &&(double)Fraction(flags)-(double)0.1f>0.000001;
    public static bool BabyKid(IReadOnlyList<int> frames,int fps,IReadOnlyList<int> kid,
        IReadOnlyList<int> near,IReadOnlyList<int> noOtherKid)
        =>3.0-MobilePanoFilterPositiveDuration.Calculate(frames,fps,kid)<=0.000001
          &&.5-(double)Fraction(kid)<=0.000001
          &&(3.0-MobilePanoFilterPositiveDuration.Calculate(frames,fps,near)<=0.000001
             ||3.0-MobilePanoFilterPositiveDuration.Calculate(frames,fps,noOtherKid)<=0.000001);
    public static bool SpecialBuilding(MobilePanoMainProposal proposal,IReadOnlyList<int> flags,
        float minimumFraction,float minimumDuration)
    {
        var positions=proposal.Positions;
        float duration=MobilePanoFilterPositiveDuration.Calculate(positions.Select(v=>v.FrameIndex).ToArray(),proposal.FramesPerSecond,flags);
        var transform=MobilePanoViewTransformer.ForSpecialBuilding(proposal.SourceWidth,proposal.SourceHeight);
        float sum=0;
        foreach(var position in positions)
        {
            var b=position.Box;
            sum+=transform.Transform(b.X,b.Y,b.Width,b.Height,true).HorizontalFovHalfTurnFraction;
        }
        if(positions.Count>0&&(double)(sum/positions.Count)-1.0>0.000001)return false;
        return (double)minimumFraction-Fraction(flags)<=0.000001
            &&(double)(minimumDuration-duration)<=0.000001;
    }
}




