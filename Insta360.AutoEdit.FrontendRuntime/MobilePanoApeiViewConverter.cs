using Insta360.AutoEdit.MobileCompat.FlatBuffers;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Dense OneShot View fields; the caller expands the backend clock to source frames before View2APEIResult.
/// Geometry retains six native doubles; it is not the frontend model's raw candidate row.</summary>
public sealed record MobilePanoApeiExpandedView(int FrameIndex,IReadOnlyList<double> Geometry,double Weight,bool IsAsteroid,IReadOnlyList<int> AttributeIndices);
public readonly record struct MobilePanoApeiFrameRange(int First,int Last);
public sealed record MobilePanoApeiExpandedTrack(int Id,IReadOnlyList<MobilePanoApeiExpandedView> Views,IReadOnlyList<MobilePanoApeiFrameRange> PrimaryRanges,IReadOnlyList<MobilePanoApeiFrameRange> SecondaryRanges);
/// <summary>Original View2APEIResult47d5cd8 after OneShot's frame expansion.
/// backendFps is the original minimum-span rate argument; proposal timing uses the source fps.
/// Inputs already carry their own primary/secondary groups, as assigned by ExpandForFilter.
/// This restores the backend-to-filter conversion, not model inference or OneShot itself.</summary>
public static class MobilePanoApeiViewConverter
{
    /// <summary>Whole-map caller of View2APEIResult47d5cd8. The native implementation looks up
    /// aspect8 explicitly (47d5d30..40); other aspect trajectories are not additional proposals.</summary>
    public static IReadOnlyList<MobilePanoApeiSegmentInput> ConvertOneShot(
        IReadOnlyList<Insta360.AutoEdit.MobileCompat.Apei.MobileApeiOneShotAspectViews> aspects,
        IReadOnlyList<Insta360.AutoEdit.MobileCompat.Apei.MobileApeiRateIntervalGroup> groups,
        int fps, int width, int height, int totalFrames, string sourceName, int backendFps)
    {
        var portrait = aspects.SingleOrDefault(a => a.Aspect == 8)
            ?? throw new InvalidDataException("View2APEIResult requires OneShot aspect8 (native map::at).");
        var tracks = portrait.Tracks.Select(t => new MobilePanoApeiExpandedTrack(t.Id,
            t.Views.Select(v => new MobilePanoApeiExpandedView(v.FrameIndex, v.Geometry, v.Weight,
                v.IsAsteroid, v.AttributeIndices)).ToArray(), [], [])).ToArray();
        var ranges = groups.ToDictionary(g => g.TrackId,
            g => (IReadOnlyList<MobilePanoApeiFrameRange>)g.Ranges.Select(r => new MobilePanoApeiFrameRange(r.First, r.Last)).ToArray());
        return Convert(MobilePanoApeiSourceFrameExpansion.ExpandForFilter(tracks, ranges, fps, backendFps),
            fps, width, height, totalFrames, sourceName, backendFps);
    }

    public static IReadOnlyList<MobilePanoApeiSegmentInput> Convert(IReadOnlyList<MobilePanoApeiExpandedTrack> tracks,
        int fps,int width,int height,int totalFrames,string sourceName,float backendFps)
    {
        if(fps<=0||width<=0||height<=0||totalFrames<=0||!float.IsFinite(backendFps)||backendFps<=0)throw new ArgumentOutOfRangeException(nameof(fps));
        var output=new List<MobilePanoApeiSegmentInput>();int lower=checked(4*fps),upper=checked(totalFrames-4*fps);
        foreach(var track in tracks.OrderBy(t=>t.Id))
        {
            int rangeIndex=0;
            foreach(var range in track.PrimaryRanges.Concat(track.SecondaryRanges))
            {
                bool low=rangeIndex++>=track.PrimaryRanges.Count;
                if(range.First>=upper||range.Last<=lower)continue;
                int first=Math.Max(range.First,lower),last=Math.Min(range.Last,upper);
                if(first<0||last<first||first>=track.Views.Count||last>=track.Views.Count)continue;
                if(track.Views[first].FrameIndex!=first||track.Views[last].FrameIndex!=last)continue;
                if((float)(last-first+1)/backendFps<3f)continue;
                var proposal=new MobilePanoMainProposal(-10-output.Count,width,height,fps){VideoName=sourceName};
                int focus=0,landscape=0,asteroids=0;var positions=new List<MobilePanoMainPosition>();
                for(int i=first;i<=last;i++)
                {
                    var view=track.Views[i];var geometry=view.Geometry;
                    if(geometry.Count!=6)throw new InvalidDataException("Expanded native View geometry must contain six doubles.");
                    if(view.AttributeIndices.Contains(0))focus++;
                    if(view.AttributeIndices.Contains(5))landscape++;
                    if(view.IsAsteroid)asteroids++;
                    positions.Add(new(view.FrameIndex,new(0,0,0,0),string.Empty,(float)view.Weight,1,0,-1,true,false,false,
                        new Dictionary<int,float>(),Array.Empty<float>(),Array.Empty<float>())
                    {StoredRenderView=new(true,view.FrameIndex,[(float)view.FrameIndex/fps*1000f,(float)geometry[1],(float)geometry[0],(float)geometry[2],(float)geometry[3],(float)geometry[4],(float)geometry[5]])});
                }
                proposal.AddPositions(positions);
                bool asteroid=(double)((float)asteroids/(last-first)-.5f)>.000001;
                output.Add(new(proposal,landscape>=focus?"apei_landscape":"apei_focus",asteroid,low));
            }
        }
        return output.AsReadOnly();
    }
}
