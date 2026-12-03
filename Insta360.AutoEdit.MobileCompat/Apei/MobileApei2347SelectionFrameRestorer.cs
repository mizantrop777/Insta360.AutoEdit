using Insta360.AutoEdit.MobileCompat.ApeiProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Typed-cache projection of 2.34.7 RestoreResults (0x4691acc).
/// The caller supplies the original trim offset; it is not a sampling ordinal.
/// Native-only movement fields absent from the cache schema are outside this
/// projection. This helper does not construct a complete Hybrid selection.</summary>
public static class MobileApei2347SelectionFrameRestorer
{
    public static VideoSectionResult Restore(VideoSectionResult selection, int sourceFrameOffset)
    {
        ArgumentNullException.ThrowIfNull(selection);
        var result = selection.Clone();
        foreach (var section in result.Sections)
        {
            section.StFrame = unchecked(section.StFrame + sourceFrameOffset);
            section.EdFrame = unchecked(section.EdFrame + sourceFrameOffset);
            if (section.MoveType != MoveType.Normal)
            {
                section.StMoveFrame = unchecked(section.StMoveFrame + sourceFrameOffset);
                section.EdMoveFrame = unchecked(section.EdMoveFrame + sourceFrameOffset);
            }
            var views = section.ViewList.ToArray();
            section.ViewList.Clear();
            foreach (var pair in views.OrderBy(p => unchecked(p.Key + sourceFrameOffset)))
            {
                foreach (var view in pair.Value.RatioViews.Values)
                    view.FrameId = unchecked(view.FrameId + sourceFrameOffset);
                section.ViewList.Add(unchecked(pair.Key + sourceFrameOffset), pair.Value);
            }
            // Original RestoreResults leaves idx2view_score in its existing
            // index domain. Model/video metadata and total_frames also stay.
        }
        return result;
    }
}
