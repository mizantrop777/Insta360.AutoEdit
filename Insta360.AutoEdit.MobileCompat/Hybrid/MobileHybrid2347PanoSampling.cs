using System.Collections.ObjectModel;

namespace Insta360.AutoEdit.MobileCompat.Hybrid;

public readonly record struct MobileHybridPanoSection(int Id, int StartFrame, int EndFrameExclusive);
public readonly record struct MobileHybridFrameRange(int StartFrame, int EndFrame);
public readonly record struct MobileHybridSectionBoundary(int StartFrame, int EndFrame, int SectionId);
public sealed record MobileHybridFlattenedFrames(
    IReadOnlyList<int> SourceFrameIndices,
    IReadOnlyDictionary<int, int> SectionIdsBySamplePosition);

/// <summary>Executed 2.34.7/2.35.5 Refact PanoVideo.ParsePanoSections and
/// SectionHelper contracts. Source-frame indices and flattened sample positions
/// are distinct. This preparation does not enable a Hybrid model backend.</summary>
public static class MobileHybrid2347PanoSampling
{
    public const string AlgorithmRevision = "hybrid-pano-refact-section-samples-v1";

    /// <summary>PanoVideo.FeedFrame creates FrameItem with the source index
    /// relative to the active section. It does not divide by sampling stride
    /// or substitute the flattened list position.</summary>
    public static int GetSectionRelativeFrameIndex(int sourceFrameIndex, int sectionStartFrame) =>
        unchecked(sourceFrameIndex - sectionStartFrame);

    public static IReadOnlyDictionary<int, IReadOnlyList<int>> CreateFrameLists(
        float sourceFramesPerSecond, IEnumerable<MobileHybridPanoSection> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        // The executed native fixture domain is FPS >= 5. Reject unsupported
        // inputs instead of inventing a clamp for the original zero stride.
        if (!float.IsFinite(sourceFramesPerSecond) || sourceFramesPerSecond < 5 || sourceFramesPerSecond > 10000)
            throw new ArgumentOutOfRangeException(nameof(sourceFramesPerSecond));
        int interval = checked((int)MathF.Round(sourceFramesPerSecond / 5f, MidpointRounding.AwayFromZero));
        var result = new SortedDictionary<int, IReadOnlyList<int>>();
        foreach (var section in sections)
        {
            // Original unordered_map.emplace keeps the first value, including
            // an empty vector. Subsequent flattening uses an ordered map.
            if (result.ContainsKey(section.Id)) continue;
            var indices = new List<int>();
            for (long frame = section.StartFrame; frame < section.EndFrameExclusive; frame += interval)
            {
                // Avoid the original int32 loop's unsupported overflow case.
                if (frame + interval > int.MaxValue)
                    throw new ArgumentOutOfRangeException(nameof(sections), "Section frame increment overflows Int32.");
                indices.Add((int)frame);
            }
            result.Add(section.Id, indices.AsReadOnly());
        }
        return new ReadOnlyDictionary<int, IReadOnlyList<int>>(result);
    }

    public static MobileHybridFlattenedFrames Flatten(IReadOnlyDictionary<int, IReadOnlyList<int>> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        var frames = new List<int>();
        var positions = new SortedDictionary<int, int>();
        foreach (var section in sections.OrderBy(pair => pair.Key))
        {
            if (section.Value.Count == 0) continue;
            positions[frames.Count] = section.Key;
            frames.AddRange(section.Value);
        }
        return new(frames.AsReadOnly(), new ReadOnlyDictionary<int, int>(positions));
    }

    public static IReadOnlyList<MobileHybridSectionBoundary> CreateBoundaries(
        IReadOnlyDictionary<int, IReadOnlyList<int>> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        var result = new List<MobileHybridSectionBoundary>();
        foreach (var section in sections.OrderBy(pair => pair.Key))
        {
            if (section.Value.Count == 0)
                throw new ArgumentException("The native SectionHelper constructor requires nonempty section vectors.", nameof(sections));
            result.Add(new(section.Value[0], section.Value[^1], section.Key));
        }
        return result.AsReadOnly();
    }

    public static int GetSectionId(IReadOnlyDictionary<int, int> sectionsByPosition, int samplePosition)
    {
        int result = -1;
        foreach (var section in sectionsByPosition.OrderBy(pair => pair.Key))
        {
            if (section.Key > samplePosition) break;
            result = section.Value;
        }
        return result;
    }

    public static bool TrySectionStart(IReadOnlyList<MobileHybridSectionBoundary> boundaries,
        int sourceFrameIndex, ref MobileHybridFrameRange range, int sectionId = 0)
    {
        foreach (var boundary in boundaries)
            if (boundary.StartFrame == sourceFrameIndex && (sectionId == 0 || boundary.SectionId == sectionId))
            {
                range = new(boundary.StartFrame, boundary.EndFrame);
                return true;
            }
        return false;
    }

    public static bool TrySectionEnd(IReadOnlyList<MobileHybridSectionBoundary> boundaries,
        int sourceFrameIndex, ref MobileHybridFrameRange range, int? sectionId = null)
    {
        foreach (var boundary in boundaries)
            if (boundary.EndFrame == sourceFrameIndex && (sectionId is null || boundary.SectionId == sectionId))
            {
                range = new(boundary.StartFrame, boundary.EndFrame);
                return true;
            }
        return false;
    }
}
