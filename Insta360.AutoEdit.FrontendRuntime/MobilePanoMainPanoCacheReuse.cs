namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Sampling eligibility only. The service must separately validate the
/// exact legacy pipeline, source files, models, preparation and calibration.
/// Legacy Observer FPS only reaches proposal metadata and the unused finalizer
/// argument; raw MAIN results contain no FPS field. No score/position is changed.</summary>
public static class MobilePanoMainPanoCacheReuse
{
    public static bool HasIdenticalObserverFrames(MobilePanoMainAnalysisRunResult legacy,bool apeiEnabled)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        if(legacy.SchemaVersion!=MobilePanoMainAnalysisCacheMigration.CurrentSchemaVersion||
            !legacy.FullRecordingAnalysisCompleted||legacy.SourceFrameCount<=0||
            !double.IsFinite(legacy.SourceFramesPerSecond)||legacy.SourceFramesPerSecond<=0||
            legacy.SourceFramesPerSecond>10000||legacy.ProcessedSamples<=0)
            return false;
        int[] oldIndices=new MobilePanoMainFrontTiming(legacy.SourceFramesPerSecond).SourceIndices(legacy.SourceFrameCount);
        if(legacy.ProcessedSamples!=oldIndices.Length||legacy.CompletedWindows!=oldIndices.Length/5||
            legacy.PendingWindowFrames!=oldIndices.Length%5)
            return false;
        var pano=new MobilePanoMainSampling(legacy.SourceFramesPerSecond);
        return oldIndices.AsSpan().SequenceEqual(pano.EditorSourceIndices(legacy.SourceFrameCount,apeiEnabled));
    }
}
