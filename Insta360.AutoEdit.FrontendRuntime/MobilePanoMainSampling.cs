namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Highlight NeedFrame0x48bae20 uses stored float FPS widened to double;
/// PanoAEFront Init0x48c0330 uses integer FPS, float multiplication and round-away.
/// The two gates must not be collapsed, even when they coincide for common FPS.</summary>
public sealed class MobilePanoMainSampling
{
    public const string AlgorithmRevision="pano-highlight-main-union-feed-v1";
    public float SourceFramesPerSecond { get; }
    public int ConfigFramesPerSecond { get; }
    public int EditorSourceInterval { get; }
    public int ApeiSourceInterval { get; }
    public int EditorFrontInterval { get; }
    public int ApeiFrontInterval { get; }
    public MobilePanoMainSampling(double sourceFramesPerSecond)
    {
        if (!double.IsFinite(sourceFramesPerSecond) || sourceFramesPerSecond<=0 || sourceFramesPerSecond>10000)
            throw new ArgumentOutOfRangeException(nameof(sourceFramesPerSecond));
        SourceFramesPerSecond=(float)sourceFramesPerSecond;
        ConfigFramesPerSecond=(int)SourceFramesPerSecond;
        EditorSourceInterval=(int)Math.Round((double)SourceFramesPerSecond*.2,MidpointRounding.AwayFromZero);
        ApeiSourceInterval=(int)Math.Round((double)SourceFramesPerSecond*.5,MidpointRounding.AwayFromZero);
        EditorFrontInterval=(int)MathF.Round((float)ConfigFramesPerSecond*.2f,MidpointRounding.AwayFromZero);
        ApeiFrontInterval=(int)MathF.Round((float)ConfigFramesPerSecond*.5f,MidpointRounding.AwayFromZero);
    }
    // ARM SDIV by zero yields zero; MSUB then leaves the original numerator.
    private static bool Multiple(int index,int divisor)=>divisor==0 ? index==0 : index%divisor==0;
    public bool NeedsSourceFrame(int sourceIndex,bool editor,bool apei)
    {
        if (sourceIndex<0) throw new ArgumentOutOfRangeException(nameof(sourceIndex));
        return (editor && Multiple(sourceIndex,EditorSourceInterval)) || (apei && Multiple(sourceIndex,ApeiSourceInterval));
    }
    public bool FeedsEditor(int sourceIndex,int minimumFrame=0) => sourceIndex>=minimumFrame && Multiple(sourceIndex,EditorFrontInterval);
    public bool FeedsApei(int sourceIndex,int minimumFrame=0) => sourceIndex>=minimumFrame && Multiple(sourceIndex,ApeiFrontInterval);

    /// <summary>Original Highlight source union followed by PanoAEFront's
    /// Editor gate. APEI can admit a source frame which also reaches Editor;
    /// applying only the outer MAIN gate loses that native route.</summary>
    public int[] EditorSourceIndices(int frameCount,bool apeiEnabled)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(frameCount);
        return Enumerable.Range(0,frameCount)
            .Where(index=>NeedsSourceFrame(index,true,apeiEnabled)&&FeedsEditor(index))
            .ToArray();
    }
}
