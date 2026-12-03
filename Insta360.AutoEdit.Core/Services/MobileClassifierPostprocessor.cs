using Insta360.AutoEdit.Core.Models;

namespace Insta360.AutoEdit.Core.Services;

public static class MobileClassifierPostprocessor
{
    public static float[] Softmax(ReadOnlySpan<float> logits)
    {
        if (logits.IsEmpty)
        {
            throw new ArgumentException("At least one logit is required.", nameof(logits));
        }

        float maximum = logits[0];
        for (int index = 1; index < logits.Length; index++)
        {
            maximum = Math.Max(maximum, logits[index]);
        }

        var result = new float[logits.Length];
        float sum = 0;
        for (int index = 0; index < logits.Length; index++)
        {
            float value = MathF.Exp(logits[index] - maximum);
            result[index] = value;
            sum += value;
        }

        for (int index = 0; index < result.Length; index++)
        {
            result[index] /= sum;
        }

        return result;
    }

    public static MobileClassificationResult[] Label(
        MobileClassificationProfile profile,
        ReadOnlySpan<float> logits)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (logits.Length != profile.Classes.Length)
        {
            throw new ArgumentException(
                $"Task {profile.Task} expects {profile.Classes.Length} values, received {logits.Length}.",
                nameof(logits));
        }

        float[] probabilities = Softmax(logits);
        int topIndex = 0;
        for (int index = 1; index < probabilities.Length; index++)
        {
            if (probabilities[index] > probabilities[topIndex])
            {
                topIndex = index;
            }
        }

        var results = new MobileClassificationResult[probabilities.Length];
        for (int index = 0; index < results.Length; index++)
        {
            results[index] = new MobileClassificationResult(
                profile.Classes[index],
                probabilities[index],
                index == topIndex);
        }

        Array.Sort(
            results,
            static (left, right) => right.Score.CompareTo(left.Score));

        return results;
    }
}
