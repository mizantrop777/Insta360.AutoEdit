namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiPreprocessConfiguration(int MinimumDurationSeconds, double ScoreThreshold, double ViewScoreThreshold);

/// <summary>Whole PreprocessTrajs467fbf4. Track vector order is significant: only
/// nonzero ids preceding the first primary (-1) are replacement candidates.</summary>
public static class MobileApeiTrajectoryPreprocessor
{
    public static MobileApeiSmoothTrack[] Process(IReadOnlyList<MobileApeiSmoothTrack> tracks,
        MobileApeiPreprocessConfiguration config, int paddingSeconds, int maximumFrame, double fps)
    {
        ArgumentNullException.ThrowIfNull(tracks);ArgumentNullException.ThrowIfNull(config);
        var result=tracks.Select(t=>new MobileApeiSmoothTrack(t.Id,t.Views.Select(Clone).ToArray())).ToArray();
        int primary=Array.FindIndex(result,t=>t.Id==-1);
        if(primary<0)return result;
        var candidates=result.Take(primary).Where(t=>t.Id!=0).Select(t=>t.Id).ToArray();
        var main=result[primary].Views;
        bool Low(MobileApeiSmoothView v)=>v.Score<config.ScoreThreshold && v.ViewScore<config.ViewScoreThreshold;
        var weak=main.Select(v=>Low(v)?1.0:0.0).ToArray();
        var originalAsteroids=main.Select(v=>v.IsAsteroid).ToArray();
        foreach(var (first,last) in MobileApeiGeometrySignals.Continuous(weak,1))
        {
            int length=last-first;
            float asteroidCount=0;for(int i=first;i<last;i++)asteroidCount+=(originalAsteroids[i]?1:0);
            if(asteroidCount>0 || fps*config.MinimumDurationSeconds>length)continue;
            // The original passes these stored angles straight into EulerAnglesToMatrix.
            // Do not insert a degrees conversion: its radians API is verified separately.
            var reference=MobileApeiPreprocessRotation.EulerMatrices(Angles(main,first,length));
            int selected=-2;double smallest=double.PositiveInfinity;
            foreach(int id in candidates)
            {
                var source=result.First(t=>t.Id==id).Views;
                var prepared=Prepare(source,maximumFrame);
                if(last>prepared.Length)throw new InvalidDataException("Native candidate indexing exceeds its prepared trajectory domain.");
                double lowCount=0,asteroids=0;
                for(int i=first;i<last;i++){if(Low(prepared[i]))lowCount++;if(prepared[i].IsAsteroid)asteroids++;}
                if(!(lowCount<length*.5 && asteroids==0))continue;
                var matrices=MobileApeiPreprocessRotation.EulerMatrices(Angles(prepared,first,length));
                var distances=MobileApeiPreprocessRotation.RelativeAngles(reference,matrices,false,.0001,.0001);
                double sum=0;int vectorEnd=distances.Length&~3;
                for(int i=0;i<vectorEnd;i++)sum+=distances[i]*180.0/Math.PI;
                // Original scalar remainder uses a different literal from its SIMD prefix.
                for(int i=vectorEnd;i<distances.Length;i++)sum+=distances[i]*180.0/3.14159265;
                double distance=distances.Length==0?0:sum/distances.Length;
                if(distance<smallest){smallest=distance;selected=id;}
            }
            if(selected==-2)continue;
            int end=Math.Min(maximumFrame,Math.Max(last,unchecked(first+paddingSeconds*(int)fps)));
            var replacement=result.First(t=>t.Id==selected).Views;
            if(selected is not (-1 or 0))replacement=Prepare(replacement,maximumFrame);
            end=Math.Min(end,replacement.Length);
            if(end>main.Length)throw new InvalidDataException("Native replacement indexing exceeds the primary trajectory domain.");
            for(int i=first;i<end;i++)main[i]=Clone(replacement[i]) with { DetectionIndex=selected };
        }
        return result;
    }
    private static double[][] Angles(MobileApeiSmoothView[] views,int first,int count)=>
        views.Skip(first).Take(count).Select(v=>new[]{v.Sfovs[0],v.Sfovs[1],v.Sfovs[5]}).ToArray();
    private static MobileApeiSmoothView[] Prepare(MobileApeiSmoothView[] views,int maximumFrame)=>
        MobileApeiAsteroidPostProcess.Process(MobileApeiTrajectoryPostProcess.Process(views,"fov","quat",maximumFrame));
    private static MobileApeiSmoothView Clone(MobileApeiSmoothView view)=>view with
        { Sfovs=(double[])view.Sfovs.Clone(),AttributeIndices=(int[])view.AttributeIndices.Clone() };
}
