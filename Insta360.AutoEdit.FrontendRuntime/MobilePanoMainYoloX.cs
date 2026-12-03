namespace Insta360.AutoEdit.FrontendRuntime;

public readonly record struct MobilePanoMainCandidate(int ClassIndex, float Score, double X, double Y, double Width, double Height);

/// <summary>Original YOLOX head0x3896338 before MultiClassNMS/remapping and
/// detector-specific pano filtering. These candidates are NOT final tracks.</summary>
public static class MobilePanoMainYoloX
{
    public static MobilePanoMainCandidate DecodeCandidate(ReadOnlySpan<float> classLogits,
        float objectLogit, ReadOnlySpan<float> boxLogits, ReadOnlySpan<float> prior)
    {
        if (classLogits.IsEmpty || boxLogits.Length != 4 || prior.Length != 4)
            throw new ArgumentException("Incomplete YOLOX candidate.");
        int best = 0;
        for (int c = 1; c < classLogits.Length; c++) if (classLogits[c] > classLogits[best]) best = c;
        float score = Sigmoid(classLogits[best]) * Sigmoid(objectLogit);
        float centerX = MathF.FusedMultiplyAdd(prior[2],boxLogits[0],prior[0]);
        float centerY = MathF.FusedMultiplyAdd(prior[3],boxLogits[1],prior[1]);
        float width = prior[2] * Exp(boxLogits[2]);
        float height = prior[3] * Exp(boxLogits[3]);
        float halfWidth = width * -0.5f, halfHeight = height * -0.5f;
        return new(best,score,centerX + halfWidth,centerY + halfHeight,width,height);
    }

    public static IReadOnlyList<MobilePanoMainCandidate> DecodeBeforeNms(MobilePanoMainModelContract contract,
        IReadOnlyDictionary<string,float[]> outputs)
    {
        if (contract.ClassCount is < 1 or > 64 || !contract.IsDetector || contract.InputWidth != 1280 || contract.InputHeight != 640)
            throw new ArgumentException("Requires the observed wide MAIN detector contract.",nameof(contract));
        var result = new List<MobilePanoMainCandidate>(16800);
        Span<float> logits = stackalloc float[contract.ClassCount];
        Span<float> box = stackalloc float[4];
        Span<float> prior = stackalloc float[4];
        for (int level = 0, stride = 8; level < 3; level++,stride *= 2)
        {
            int w = contract.InputWidth / stride, h = contract.InputHeight / stride, count = w * h;
            float[] cls = outputs[$"cls_{level}"], obj = outputs[$"obj_{level}"], det = outputs[$"det_{level}"];
            if (cls.Length != count * contract.ClassCount || obj.Length != count || det.Length != count * 4)
                throw new InvalidDataException("Incorrect YOLOX logical tensor lengths.");
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int p = y * w + x;
                for (int c = 0; c < logits.Length; c++) logits[c] = cls[c * count + p];
                for (int c = 0; c < 4; c++) box[c] = det[c * count + p];
                prior[0] = x * stride; prior[1] = y * stride; prior[2] = prior[3] = stride;
                result.Add(DecodeCandidate(logits,obj[p],box,prior));
            }
        }
        return result;
    }

    /// <summary>DataProcess::PostProcess0x3875340 default MAIN detector tasks,
    /// pano=true. Horizontal seam coordinates remain unbounded. Preserves the
    /// original mixed float/double and inclusive endpoint arithmetic.</summary>
    public static MobilePanoMainCandidate RemapPano(MobilePanoMainCandidate candidate,
        int sourceHeight, float scaleX = 1f, float scaleY = 1f, float padX = 0f, float padY = 0f)
    {
        if (sourceHeight <= 0 || !float.IsFinite(scaleX) || scaleX <= 0 || !float.IsFinite(scaleY) || scaleY <= 0 ||
            !float.IsFinite(padX) || !float.IsFinite(padY)) throw new ArgumentException("Invalid native pano remapping parameters.");
        float ox = MathF.Floor(padX), oy = MathF.Floor(padY);
        float x = (float)candidate.X, y = (float)candidate.Y;
        float left = (x - ox) / scaleX;
        float right = (((x + (float)candidate.Width) - 1f) - ox) / scaleX;
        float top = MathF.Max((y - oy) / scaleY,0f);
        float bottom = (((y + (float)candidate.Height) - 1f) - oy) / scaleY;
        float lastRow = (float)sourceHeight - 1f;
        if (bottom >= lastRow) bottom = lastRow;
        double height = (double)bottom - top + 1.0;
        if (height + top > sourceHeight) height = sourceHeight - (double)top;
        return candidate with { X=left,Y=top,Width=(double)right - left + 1.0,Height=height };
    }

    /// <summary>BaseHead::MultiClassNMS0x387b60c + original OpenCV4.7 NMSBoxes.
    /// Parameters must come from the selected native detector configuration;
    /// this does not include CheckChest, remapping or BaseContext::NmsPano.</summary>
    public static IReadOnlyList<int> SelectMultiClassNms(IReadOnlyList<MobilePanoMainCandidate> candidates,
        int classOffsetWidth, float scoreThreshold, float nmsThreshold, int topK)
    {
        if (classOffsetWidth <= 0 || topK < 0 || !float.IsFinite(scoreThreshold) || scoreThreshold < 0 ||
            !float.IsFinite(nmsThreshold) || nmsThreshold < 0) throw new ArgumentException("Invalid native NMS configuration.");
        var order = candidates.Select((candidate,index) => (candidate,index))
            .Where(item => item.candidate.Score > scoreThreshold)
            .OrderByDescending(item => item.candidate.Score).Select(item => item.index);
        if (topK > 0) order = order.Take(topK);
        var kept = new List<int>();
        foreach (int index in order)
        {
            bool keep = true;
            foreach (int previous in kept)
                if (Overlap(candidates[index],candidates[previous],classOffsetWidth) > nmsThreshold) { keep = false; break; }
            if (keep) kept.Add(index);
        }
        return kept;
    }

    private static float Overlap(MobilePanoMainCandidate a, MobilePanoMainCandidate b, int classOffsetWidth)
    {
        double ax = a.X + unchecked(a.ClassIndex * classOffsetWidth);
        double bx = b.X + unchecked(b.ClassIndex * classOffsetWidth);
        double areaSum = a.Width * a.Height + b.Width * b.Height;
        if (areaSum <= 2.2204460492503131e-16) return 1f;
        double w = Math.Max(0,Math.Min(ax + a.Width,bx + b.Width) - Math.Max(ax,bx));
        double h = Math.Max(0,Math.Min(a.Y + a.Height,b.Y + b.Height) - Math.Max(a.Y,b.Y));
        double intersection = w * h;
        // Original dnn overlap is1.f - float(jaccardDistance), not float(IoU).
        float distance = (float)(1.0 - intersection / (areaSum - intersection));
        return 1f - distance;
    }

    // Reproducible host-libm execution, not an Android libm parity assertion.
    private static float Exp(float value) => (float)Math.Exp(value);
    private static float Sigmoid(float value) => 1.0f / (Exp(-value) + 1.0f);
}
