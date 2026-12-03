namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiRateInput(MobileApeiRateMetadata Metadata,
    IReadOnlyDictionary<int,IReadOnlyList<int>> Auxiliary,
    MobileApeiRateTrackScores[] RawScores,double Maximum,double Minimum);

/// <summary>Current Rate.SendTrajsInput4688e5c after geometry smoothing.
/// Positive source IDs supply geometry/flags; only connected IDs0/-1 supply scores and labels.
/// This does not perform the preceding geometry smoothing.</summary>
public static class MobileApeiRateInputPreparation
{
    public static MobileApeiRateInput Prepare(
        IReadOnlyList<KeyValuePair<int,IReadOnlyList<MobileApeiSmoothView>>> tracks,int sampleFps)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        if(sampleFps<=0)throw new ArgumentOutOfRangeException(nameof(sampleFps));
        var geometry=new Dictionary<int,IReadOnlyList<double[]>>();
        var asteroid=new Dictionary<int,IReadOnlyList<bool>>();
        var detection=new Dictionary<int,IReadOnlyList<int>>();
        var auxiliary=new Dictionary<int,IReadOnlyList<int>>();
        var scores=new Dictionary<int,double[]>();var insertion=new List<int>();
        double maximum=double.NegativeInfinity,minimum=double.PositiveInfinity;
        foreach(var track in tracks)
        {
            geometry[track.Key]=track.Value.Select(v=>(double[])v.Sfovs.Clone()).ToArray();
            asteroid[track.Key]=track.Value.Select(v=>v.IsAsteroid).ToArray();
            if(track.Key is not (0 or -1))continue;
            detection[track.Key]=track.Value.Select(v=>v.DetectionIndex).ToArray();
            auxiliary[track.Key]=track.Value.Select(v=>v.NativeAuxiliary).ToArray();
            var values=MobileApeiRateScores.PrepareSelectedTrack(track.Key,track.Value,sampleFps);
            if(!scores.ContainsKey(track.Key))insertion.Add(track.Key);
            scores[track.Key]=values;
            foreach(double value in values)
            {
                if(!(maximum>=value))maximum=value;
                if(!(value>=minimum))minimum=value;
            }
        }
        // Native hash maps have at most the two connected IDs: new keys prepend.
        var raw=insertion.AsEnumerable().Reverse().Select(id=>new MobileApeiRateTrackScores(id,scores[id])).ToArray();
        return new(new(geometry,detection,asteroid),auxiliary,raw,maximum,minimum);
    }
}
