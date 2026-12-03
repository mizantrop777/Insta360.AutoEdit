namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterShotPostprocessResult(MobilePanoFilterShotCoreResult Core,
    IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> Display,IReadOnlyList<MobilePanoFilterShot> ProjectShots,
    MobilePanoApeiSegmentExtractionResult ApeiExtraction);
/// <summary>Original Proposal2Shot0x47f9f00 tail: ExtractAPEISegments,
/// ProcessAPEI, GenDisplayFilterOutput, ProcessHeroForwardOnChest, GenProjectShots.
/// Source proposals/category filters and native SetAPEIResult precede this API.</summary>
public static class MobilePanoFilterShotPostprocess
{
    public static MobilePanoFilterShotPostprocessResult Complete(MobilePanoFilterShotCoreResult core,string activity,int fps,int totalFrames,bool onChest,
        IReadOnlyList<MobilePanoApeiSegmentInput> apeiInputs,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Erasing/replacing cutted_forward can discard the highest ordinary IDs.
        // The original passes its monotonic counter, never max(remaining IDs)+1.
        int next=core.NativeNextShotId??(apeiInputs.Count==0?0:throw new InvalidDataException("APEI extraction requires the original construction counter."));
        var extracted=MobilePanoFilterApeiSegments.Extract(apeiInputs,activity,next);
        var processed=MobilePanoFilterApeiProcessing.Process(core,extracted,onChest);
        var display=MobilePanoFilterDisplay.Generate(processed,activity,onChest,extracted.RawShots);
        var normalized=MobilePanoFilterChestNormalization.Apply(processed,display,onChest);
        if(normalized.Status!=0)throw new InvalidDataException($"Original OnChest normalization failed with status {normalized.Status}.");
        var project=MobilePanoFilterProjectShots.Generate(normalized.Core,normalized.Display,fps,totalFrames,onChest,extracted.RawShots,cancellationToken);
        return new(normalized.Core,normalized.Display,project,extracted);
    }
}
