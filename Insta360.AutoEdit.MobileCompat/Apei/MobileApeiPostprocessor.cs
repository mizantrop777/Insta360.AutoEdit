namespace Insta360.AutoEdit.MobileCompat.Apei;

public static class MobileApeiPostprocessor
{
    public const string AlgorithmRevision = "apei-postprocess-rad2deg-f32-mul-f64-pi-v2";
    // ELF0x16ab238: 0x400921fb54442d18 (full double pi).
    private const double NativePi = Math.PI;

    public static MobileApeiModelOutput[] Process(
        MobileApeiAlgorithmType modelType,
        ReadOnlySpan<float> sfovs,
        ReadOnlySpan<float> logits,
        ReadOnlySpan<float> attributes,
        ReadOnlySpan<float> viewScores,
        float scoreThreshold = MobileApeiModelProfile.DefaultScoreThreshold)
    {
        if (!float.IsFinite(scoreThreshold))
        {
            throw new ArgumentOutOfRangeException(nameof(scoreThreshold));
        }

        int logitCount = MobileApeiModelProfile.GetLogitCount(modelType);
        ValidateLength(sfovs, MobileApeiModelProfile.CandidateCount * MobileApeiModelProfile.SfovCount, nameof(sfovs));
        ValidateLength(logits, MobileApeiModelProfile.CandidateCount * logitCount, nameof(logits));
        ValidateLength(attributes, MobileApeiModelProfile.CandidateCount * MobileApeiModelProfile.AttributeCount, nameof(attributes));
        ValidateLength(viewScores, MobileApeiModelProfile.CandidateCount, nameof(viewScores));

        var results = new List<MobileApeiModelOutput>();
        var probabilities = new float[logitCount];
        for (int candidate = 0; candidate < MobileApeiModelProfile.CandidateCount; candidate++)
        {
            ReadOnlySpan<float> candidateLogits = logits.Slice(candidate * logitCount, logitCount);
            float score = CalculateNativeScore(candidateLogits, probabilities);
            if (score <= scoreThreshold)
            {
                continue;
            }

            results.Add(new MobileApeiModelOutput(
                Label: 1,
                Score: score,
                ViewScore: (float)(viewScores[candidate] * 120f),
                Attributes: CopyAsDoubles(attributes.Slice(
                    candidate * MobileApeiModelProfile.AttributeCount,
                    MobileApeiModelProfile.AttributeCount)),
                Sfovs: ConvertSfovs(sfovs.Slice(
                    candidate * MobileApeiModelProfile.SfovCount,
                    MobileApeiModelProfile.SfovCount))));
        }

        return [.. results];
    }

    private static float CalculateNativeScore(ReadOnlySpan<float> logits, Span<float> probabilities)
    {
        float maximum = logits[0];
        for (int index = 1; index < logits.Length; index++)
        {
            maximum = MathF.Max(maximum, logits[index]);
        }

        float sum = 0;
        for (int index = 0; index < logits.Length; index++)
        {
            float value = MathF.Exp(logits[index] - maximum);
            probabilities[index] = value;
            sum += value;
        }

        for (int index = 0; index < logits.Length; index++)
        {
            probabilities[index] /= sum;
        }

        return 1f - probabilities[logits.Length - 1];
    }

    private static double[] ConvertSfovs(ReadOnlySpan<float> sfovs)
    {
        var result = new double[sfovs.Length];
        for (int index = 0; index < sfovs.Length; index++)
        {
            result[index] = index == sfovs.Length - 2
                ? sfovs[index]
                // Android Rad2Deg0x3af36e4 first rounds FMUL in float32,
                // then widens for the double division and narrows again.
                : (float)((double)(sfovs[index] * 180f) / NativePi);
        }

        result[0] -= 180d;
        if (result.Length > 1)
        {
            result[1] = result.Length == 2
                ? result[1] - 180d
                : 90d - result[1];
        }

        if (result.Length > 2)
        {
            result[^1] -= 180d;
        }

        return result;
    }

    private static double[] CopyAsDoubles(ReadOnlySpan<float> values)
    {
        var result = new double[values.Length];
        for (int index = 0; index < values.Length; index++)
        {
            result[index] = values[index];
        }

        return result;
    }

    private static void ValidateLength(ReadOnlySpan<float> values, int expected, string parameterName)
    {
        if (values.Length != expected)
        {
            throw new ArgumentException($"Expected {expected} values, got {values.Length}.", parameterName);
        }
    }
}
