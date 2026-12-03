namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Full MAIN Person constructor0x48ce7b0 -> CheckChest0x3b77da8
/// and GetOnChestRatio0x48d7a3c. The shorter constructor has different state;
/// it must not replace ObserverFull/Decider::InitModules initialization.</summary>
public sealed class MobilePanoMainPersonState
{
    private static ReadOnlySpan<float> Thresholds => [.6f,.6f,.45f,.45f,.45f];
    private static ReadOnlySpan<int> TrackedClasses => [0,1,4];
    private readonly int[] _classFrames = new int[5], _topFrames = new int[5];
    private readonly float[] _ratios = new float[5];
    public int FrameCount { get; private set; }

    /// <summary>Must run after model NMS/remapping, before panorama NMS.
    /// Returns original slots in original order; frame statistics use only
    /// retained detections and count a class at most once per frame.</summary>
    public IReadOnlyList<int> Update(IReadOnlyList<MobilePanoMainCandidate> detections, int sourceHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceHeight);
        var kept = new List<int>();
        for (int i = 0; i < detections.Count; i++)
        {
            var d = detections[i];
            if ((uint)d.ClassIndex < 5 && d.Score > Thresholds[d.ClassIndex]) kept.Add(i);
        }
        FrameCount++;
        float topLimit = sourceHeight * .05f;
        foreach (int c in TrackedClasses)
        {
            bool seen = false, atTop = false;
            foreach (int i in kept)
            {
                var d = detections[i];
                if (d.ClassIndex != c) continue;
                seen = true;
                if (d.Y <= topLimit) atTop = true;
            }
            if (seen) _classFrames[c]++;
            if (atTop) _topFrames[c]++;
        }
        return kept;
    }

    /// <summary>Original getter updates stored ratios only when the class
    /// has float(count/frames) promoted above double0.2. This includes the
    /// rounded float1/5; do not replace the comparison with0.2f or reset stale entries.</summary>
    public float GetOnChestRatio()
    {
        float maximum = 0;
        foreach (int c in TrackedClasses)
        {
            if (_classFrames[c] != 0 && (double)((float)_classFrames[c] / FrameCount) > .2d)
                _ratios[c] = (float)_topFrames[c] / _classFrames[c];
            if (maximum < _ratios[c]) maximum = _ratios[c];
        }
        return maximum;
    }

    public int ClassFrameCount(int classIndex) => _classFrames[classIndex];
    public int TopFrameCount(int classIndex) => _topFrames[classIndex];
    public float StoredRatio(int classIndex) => _ratios[classIndex];
}
