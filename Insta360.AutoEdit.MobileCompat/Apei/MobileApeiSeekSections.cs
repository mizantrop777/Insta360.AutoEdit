namespace Insta360.AutoEdit.MobileCompat.Apei;

public readonly record struct MobileApeiSeekSection(
    int StartFrame, int EndSampleFrame, int StartSampleIndex, int EndSampleIndex, int FrameCount);

/// <summary>GetSeekSection0x3b87274. Boundaries are inclusive and adjacent sections share one sample.</summary>
public static class MobileApeiSeekSections
{
    public static MobileApeiSeekSection[] Create(IReadOnlyList<int> frameIndices, int finalFrame, double sectionRate)
    {
        ArgumentNullException.ThrowIfNull(frameIndices);
        // __one_shot_section supplies a fixed30 or60 depending on the variant;
        // this argument must not silently be replaced with video/sample fps.
        double minuteSamples = sectionRate * 60;
        double spanValue = minuteSamples + minuteSamples;
        if (!double.IsFinite(spanValue) || spanValue < 1 || spanValue > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(sectionRate));
        int span = (int)spanValue;
        // This is the literal native sample-count threshold, even for sample rates
        // where it differs from a duration expressed in seconds.
        int remaining = frameIndices.Count / span + (frameIndices.Count % span > 1200 ? 1 : 0);
        var result = new List<MobileApeiSeekSection>(remaining);
        int last = frameIndices.Count - 1;
        for (int first = 0; remaining > 0; first = checked(first + span), remaining--)
        {
            int start = Math.Min(last, first);
            int end = remaining == 1 ? last : (int)Math.Min(last, (long)first + span);
            int startFrame = frameIndices[start], endFrame = frameIndices[end];
            int durationEnd = remaining == 1 ? finalFrame : endFrame;
            result.Add(new(startFrame, endFrame, start, end, checked(durationEnd - startFrame + 1)));
        }
        // An empty result is deliberate: __one_shot_section handles the short-recording path.
        return result.ToArray();
    }
}
