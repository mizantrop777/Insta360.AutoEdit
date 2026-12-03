namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Primary (-1) branch of MultiSmoothForTracks467400c: source geometry caches,
/// asteroid-majority runs, restoration and smoothing around joins, and optional final Bak pass.</summary>
public static class MobileApeiPrimaryTrajectorySmoothing
{
    public static MobileApeiSmoothView[] Process(IReadOnlyList<MobileApeiSmoothTrack> tracks,int primaryIndex,
        int maximumFrame,int paddingFrames,string mode,bool portrait,bool secondPass,MobileApeiSmoothingParameters parameters,Action<int>? progress=null,int progressStart=0,int progressLength=100)
    {
        var result=tracks[primaryIndex].Views.Select(Clone).ToArray();var original=result.Select(Clone).ToArray();
        var runs=MobileApeiZeroTrajectorySmoothing.Runs(result);
        var caches=new Dictionary<int,Cache>();
        foreach(var run in runs)
        {
            if(!caches.TryGetValue(run.DetectionIndex,out var cache))
            {
                int sourceIndex=-1;for(int i=0;i<tracks.Count;i++)if(tracks[i].Id==run.DetectionIndex){sourceIndex=i;break;}
                if(sourceIndex<0)throw new InvalidDataException("Original primary source id has no trajectory.");
                var source=sourceIndex==primaryIndex?result:tracks[sourceIndex].Views;
                source=MobileApeiAsteroidPostProcess.Process(MobileApeiTrajectoryPostProcess.Process(source,"fov","quat",maximumFrame));
                source=Smooth(source,parameters,!portrait);
                var geometry=new List<double[]>();var flags=new Queue<bool>();
                foreach(var range in runs.Where(v=>v.DetectionIndex==run.DetectionIndex))
                {
                    if(range.Last>source.Length)throw new InvalidDataException("Native primary source indexing is outside its prepared domain.");
                    double asteroidCount=0;
                    for(int i=range.First;i<range.Last;i++){geometry.Add((double[])source[i].Sfovs.Clone());if(source[i].IsAsteroid)asteroidCount++;}
                    flags.Enqueue(asteroidCount/(range.Last-range.First)>.5);
                }
                cache=new(geometry.ToArray(),flags);caches.Add(run.DetectionIndex,cache);
            }
            int length=run.Last-run.First;bool asteroid=cache.Flags.Dequeue();
            var region=new MobileApeiSmoothView[length];
            // Native majority-asteroid branch copies the current primary run directly
            // before Bak smoothing; only the ordinary branch substitutes cached source geometry.
            for(int i=0;i<length;i++)region[i]=asteroid?Clone(result[run.First+i]):
                Clone(result[run.First+i]) with { Sfovs=(double[])cache.Geometry[cache.Consumed+i].Clone() };
            if(asteroid)region=Smooth(region,parameters,!portrait);
            for(int i=0;i<length;i++)result[run.First+i]=region[i];
            cache.Consumed+=length;
            if(run.First!=0)
            {
                int first=Math.Max(0,run.First-paddingFrames),last=Math.Min(run.Last,run.First+paddingFrames);
                for(int i=first;i<last;i++)result[i]=Clone(original[i]);
                int contextFirst=Math.Max(0,first-paddingFrames),contextLast=Math.Min(result.Length,Math.Min(run.Last,last+paddingFrames));
                var local=parameters with { Euler=parameters.Euler with { Core=parameters.Euler.Core with { Window=last-first } } };
                var blended=Smooth(result.Skip(contextFirst).Take(contextLast-contextFirst).ToArray(),local,!portrait);
                for(int i=0;i<blended.Length;i++)result[contextFirst+i]=blended[i];
            }
        }
        progress?.Invoke(progressStart+4*progressLength/5);
        if(secondPass && runs.Length>=2)
        {
            var final=MobileApeiSmoothingProfiles.Apply(MobileApeiSmoothingProfiles.CreateDefaults(),mode,0,portrait,true,false);
            result=Smooth(result,final,!portrait);
        }
        progress?.Invoke(progressStart+progressLength);
        return result;
    }
    private sealed class Cache(double[][] geometry,Queue<bool> flags)
    {
        internal double[][] Geometry { get; }=geometry;
        internal Queue<bool> Flags { get; }=flags;
        internal int Consumed { get; set; }
    }
    private static MobileApeiSmoothView[] Smooth(IReadOnlyList<MobileApeiSmoothView> values,MobileApeiSmoothingParameters p,bool wide)=>
        MobileApeiTrajectorySmoothing.SmoothWithBak(values,p.Fov,p.Euler.ToBak(),wide);
    private static MobileApeiSmoothView Clone(MobileApeiSmoothView view)=>view with
        { Sfovs=(double[])view.Sfovs.Clone(),AttributeIndices=(int[])view.AttributeIndices.Clone() };
}
