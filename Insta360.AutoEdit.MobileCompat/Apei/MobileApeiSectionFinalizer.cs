namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Whole original section-finalization closure464a344. Wide sections additionally
/// produce anamorphic and square views, irrespective of the original requested aspect mask.</summary>
public static class MobileApeiSectionFinalizer
{
    public static MobileApeiOneShotAspectViews[] Finalize(IReadOnlyList<MobileApeiSmoothTrack> chunks,
        int aspect, int bufferFrames, string nativeVersionKey, bool includeSecondary, int platform,
        IReadOnlyList<MobileApeiOneShotAspectViews>? existing = null)
    {
        if (chunks.Count == 0) return existing?.ToArray() ?? [];
        bool portrait = aspect == 8;
        var parameters = MobileApeiSmoothingProfiles.Apply(MobileApeiSmoothingProfiles.CreateDefaults(),
            nativeVersionKey, 0, portrait, false, false);
        var joined = MobileApeiChunkConnector.Connect(chunks, parameters, portrait, bufferFrames).Tracks;
        var output = MobileApeiSmoothToOneShotConverter.Convert(joined, aspect, includeSecondary, platform, existing);
        if (aspect == 1)
            foreach (int additional in new[] { 4, 16 })
                output = MobileApeiSmoothToOneShotConverter.Convert(MobileApeiTargetResolution.Transform(joined, additional),
                    additional, includeSecondary, platform, output);
        return output;
    }
}
