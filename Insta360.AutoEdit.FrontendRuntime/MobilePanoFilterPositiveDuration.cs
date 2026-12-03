namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original filter_utils47e11fc: mode of consecutive frame gaps
/// (last encountered wins ties) divided by FPS, multiplied by flag sum.
/// It does not measure the span from first to last selected frame.</summary>
public static class MobilePanoFilterPositiveDuration
{
    public static float Calculate(IReadOnlyList<int> frames,int fps,IReadOnlyList<int> flags)
    {
        float step=-1;
        if(frames.Count>=2)
        {
            int mode=frames[0];var counts=new Dictionary<int,int>();
            for(int i=1;i<frames.Count;i++)
            {
                int gap=unchecked(frames[i]-frames[i-1]);
                counts.TryGetValue(gap,out int count);counts[gap]=unchecked(count+1);
                counts.TryGetValue(mode,out int best);
                if(best<=counts[gap])mode=gap;
            }
            step=mode;
        }
        int sum=0;foreach(int value in flags)sum=unchecked(sum+value);
        return (step/fps)*sum;
    }
}
