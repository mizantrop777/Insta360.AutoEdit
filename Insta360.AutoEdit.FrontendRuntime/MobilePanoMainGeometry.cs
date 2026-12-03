using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.MobileCompat.Apei;

namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoMainDetection(string ClassName, MobilePanoMainCandidate Candidate)
{
    public MobilePanoMainDetectionWeights Weights { get; init; }=new();
    // Original DetResult keeps a label/score vector; Person handling can append
    // Camholder/Rider while retaining the selected base rectangle and label order.
    public IReadOnlyList<MobilePanoMainClassification> Classifications { get; init; } =
        new[] { new MobilePanoMainClassification(ClassName,Candidate.Score) };
}

public enum MobilePanoMainBoxValidation { Valid = 0, TooSmall = 5, TooLarge = 6 }

public enum MobilePanoOverlapMode { Union, LeftBox, RightBox }

/// <summary>Original panorama overlap used AFTER detector NMS/remapping.
/// Its seam movement, inclusive endpoints and float boundaries differ from
/// OpenCV's ordinary rectangle overlap.</summary>
public static class MobilePanoMainGeometry
{
    /// <summary>BaseContext::NmsPano0x3b7dde8, fixed MAIN1280x640 coordinates.
    /// Rider/Camholder candidates bypass suppression in the original loop.
    /// Other overlapping candidates are discarded, not merged into labels.</summary>
    public static IReadOnlyList<MobilePanoMainDetection> SelectPanoNms(IReadOnlyList<MobilePanoMainDetection> detections,
        float overlapThreshold)
    {
        if (!float.IsFinite(overlapThreshold)) throw new ArgumentOutOfRangeException(nameof(overlapThreshold));
        int[] sorted = MobileApeiNativeSort.DescendingIndices(detections.Select(d => (double)d.Candidate.Score).ToArray());
        var pending = sorted.Select(i => detections[i]).ToList();
        var result = new List<MobilePanoMainDetection>();
        while (pending.Count != 0)
        {
            var first = pending[0];
            result.Add(first);
            pending.RemoveAt(0);
            pending = pending.Where(d => d.ClassName is "Rider" or "Camholder" ||
                Overlap(first.Candidate,d.Candidate,1280,640) < overlapThreshold).ToList();
        }
        return result;
    }

    /// <summary>Original BboxValidator0x3b86048/0x3b860a0. The threshold
    /// applies to normalized panorama view extent, not rectangle pixel area.</summary>
    public static MobilePanoMainBoxValidation ValidateBox(MobilePanoMainCandidate candidate,
        int sourceWidth, int sourceHeight, float minimumViewExtent)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceHeight);
        float horizontal = (float)candidate.Width / sourceWidth;
        horizontal += horizontal;
        float vertical = (float)candidate.Height / sourceHeight;
        const float aspect = .56f;
        float limited = horizontal * aspect;
        limited = limited < vertical ? vertical : limited;
        float estimated = limited / aspect;
        estimated = estimated < horizontal ? horizontal : estimated;
        if (estimated < minimumViewExtent) return MobilePanoMainBoxValidation.TooSmall;
        return vertical > .9f || horizontal > 1.8f ? MobilePanoMainBoxValidation.TooLarge : MobilePanoMainBoxValidation.Valid;
    }

    public static float Overlap(MobilePanoMainCandidate left, MobilePanoMainCandidate right,
        int sourceWidth, int sourceHeight, MobilePanoOverlapMode mode = MobilePanoOverlapMode.Union)
    {
        var a = MobilePanoTargetGeometry.BoundingBoxCenter(left.X,left.Y,left.Width,left.Height,sourceWidth,sourceHeight,false);
        var b = MobilePanoTargetGeometry.BoundingBoxCenter(right.X,right.Y,right.Width,right.Height,sourceWidth,sourceHeight,false);
        if (MathF.Abs(a.X - b.X) > sourceWidth * .5f)
        {
            if (a.X < b.X)
            {
                float x = a.X + sourceWidth;
                left = left with {X=(double)x - left.Width * .5,Y=(double)a.Y - left.Height * .5};
            }
            else
            {
                float x = b.X + sourceWidth;
                right = right with {X=(double)x - right.Width * .5,Y=(double)b.Y - right.Height * .5};
            }
        }
        float startX = (float)Math.Max(left.X,right.X), startY = (float)Math.Max(left.Y,right.Y);
        float endX = (float)Math.Min(left.X + left.Width,right.X + right.Width);
        float endY = (float)Math.Min(left.Y + left.Height,right.Y + right.Height);
        double width = (double)(endX - startX) + 1.0;
        double height = (double)(endY - startY) + 1.0;
        float intersection = (float)((width > 0 ? width : 0.0) * (height > 0 ? height : 0.0));
        float leftArea = (float)((left.Width + 1.0) * (left.Height + 1.0));
        float rightArea = (float)((right.Width + 1.0) * (right.Height + 1.0));
        float denominator = mode switch
        {
            MobilePanoOverlapMode.Union => (leftArea + rightArea) - intersection,
            MobilePanoOverlapMode.LeftBox => leftArea,
            MobilePanoOverlapMode.RightBox => rightArea,
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
        return intersection / denominator;
    }
}
