namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiGraphConnectionResult(MobileApeiViewGraphPipelineResult Graph,MobileApeiSmoothTrack[] Tracks);

/// <summary>Prepared MultiConnectTrajs branch: classify source geometry, run the graph, append selected tracks.
/// Constructor profile selection and downstream smoothing remain separate stages.</summary>
public static class MobileApeiViewGraphConnector
{
    public static MobileApeiGraphConnectionResult Connect(IReadOnlyList<MobileApeiSmoothTrack> input,IReadOnlyList<int> frameIds,
        IReadOnlyList<int> eligibleTrackIds,MobileApeiViewGraphParameters parameters,int scene,int sampleFps,int finalFrameId,
        bool secondaryEnabled,bool preserveInputTracks=true,int scoreThreshold=-1,int minimumAverage=0)
    {
        ArgumentNullException.ThrowIfNull(input);
        var classified=input.Select(t=>new MobileApeiSmoothTrack(t.Id,t.Views.Select(v=>v with {
            IsAsteroid=v.IsAsteroid||MobileApeiViewKindClassifier.IsAsteroid(v.Sfovs),
            Sfovs=(double[])v.Sfovs.Clone(),AttributeIndices=(int[])v.AttributeIndices.Clone()}).ToArray())).ToArray();
        var graph=MobileApeiViewGraphPipeline.Run(frameIds,classified.ToDictionary(t=>t.Id,t=>(IReadOnlyList<MobileApeiSmoothView>)t.Views),
            eligibleTrackIds,parameters,scene,sampleFps,finalFrameId,secondaryEnabled,scoreThreshold,minimumAverage);
        var output=preserveInputTracks?classified.ToList():new List<MobileApeiSmoothTrack>();
        output.Add(new(0,Flatten(graph.Branches.Primary.Primary.FrameViews)));
        if(graph.Branches.Secondary is not null)output.Add(new(-1,Flatten(graph.Branches.Secondary.FrameViews)));
        return new(graph,output.ToArray());
    }
    private static MobileApeiSmoothView[] Flatten(IReadOnlyDictionary<int,MobileApeiSmoothView[]> frames)
    {
        var views=frames.OrderBy(p=>p.Key).SelectMany(p=>p.Value).ToArray();
        return MobileApeiNativeSort.DescendingIndices(views.Select(v=>-(double)v.FrameIndex).ToArray()).Select(i=>views[i]).ToArray();
    }
}
