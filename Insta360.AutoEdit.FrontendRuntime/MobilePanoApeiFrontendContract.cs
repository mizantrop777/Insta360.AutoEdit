using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.FrontendRuntime;

public enum MobileApeiFrontendRoute { Standalone2346, PanoHighlight2347 }

/// <summary>Highlight2FrontAnalyzeTask's PanoEditFrontConfig -> original
/// PanoEditHighlightAlgorithm.Feed/SaveApei. This is distinct from the standalone API.</summary>
public static class MobilePanoApeiFrontendContract
{
    public const string AlgorithmRevision = "pano-highlight2347-feed-save-v1";

    public static int SourceInterval(double framesPerSecond)
    {
        float supplied = (float)framesPerSecond; // Init S0 -> stored DOUBLE.
        if (!float.IsFinite(supplied) || supplied <= 0) throw new ArgumentOutOfRangeException(nameof(framesPerSecond));
        return checked((int)Math.Round((double)supplied * .5d, MidpointRounding.AwayFromZero));
    }

    public static MobileApeiVideoInfo VideoInfo(double durationSeconds, double framesPerSecond)
    {
        float fps=(float)framesPerSecond, seconds=(float)durationSeconds;
        if(!float.IsFinite(fps)||fps<=0)throw new ArgumentOutOfRangeException(nameof(framesPerSecond));
        if(!float.IsFinite(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        // SaveApei48bdb90: FMUL on promoted Init FLOAT values, FCVTZS count,
        // FCVTAS FPS, sample_fps=2. No standalone inclusive +1.
        return new(checked((int)((double)fps*seconds)),
            checked((int)Math.Round((double)fps,MidpointRounding.AwayFromZero)),2);
    }

    public static MobileApeiAnalysisSampling Sampling(TimeSpan duration,double framesPerSecond)
    {
        if(duration<=TimeSpan.Zero)throw new ArgumentOutOfRangeException(nameof(duration));
        int interval=SourceInterval(framesPerSecond);
        if(interval<1)throw new InvalidDataException("Pano APEI source interval is zero.");
        // Readable decoder extent is separate from SaveApei's declared count.
        int count=Math.Max(1,checked((int)Math.Round(duration.TotalSeconds*framesPerSecond,MidpointRounding.AwayFromZero)));
        var indices=new List<int>();for(long frame=0;frame<count;frame+=interval)indices.Add((int)frame);
        return new(duration,framesPerSecond,indices.AsReadOnly(),VideoInfo(duration.TotalSeconds,framesPerSecond))
            {StoredModelVersion=string.Empty,StoredComeFrom=0};
    }

    /// <summary>The session must locate legacy data using the same source/model/
    /// calibration/recipe cache identity first. Reuse only identical model inputs.</summary>
    public static ApeiFrontEndResult? AdaptVerifiedLegacyCache(ApeiFrontEndResult legacy,
        MobileApeiAnalysisSampling previous,MobileApeiAnalysisSampling current,string modelVersion)
    {
        if(!previous.IsComplete(legacy,modelVersion)||!previous.FrameIndices.SequenceEqual(current.FrameIndices))return null;
        var converted=legacy.Clone();
        converted.VideoInfo=new(){TotalFrameCount=current.VideoInfo.TotalFrameCount,VideoFps=current.VideoInfo.VideoFps,SampleFps=current.VideoInfo.SampleFps};
        converted.ResultMap.ModelVersion=current.StoredModelVersion??modelVersion;
        converted.ResultMap.ComeFrom=current.StoredComeFrom;
        return current.IsComplete(converted,modelVersion)?converted:null;
    }
}
