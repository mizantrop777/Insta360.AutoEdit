namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiChunkConnectionResult(MobileApeiSmoothTrack[] Tracks, MobileApeiSmoothTrack[] RenumberedInput);

/// <summary>Original ConnectChunkTrajs46799cc. Preserves the original overlap and repeated smoothing order.</summary>
public static class MobileApeiChunkConnector
{
    public static MobileApeiChunkConnectionResult Connect(IReadOnlyList<MobileApeiSmoothTrack> chunks,
        MobileApeiSmoothingParameters parameters, bool portrait, int bufferFrames)
    {
        var input = chunks.Select(t => new MobileApeiSmoothTrack(t.Id, t.Views.Select(Clone).ToArray())).ToArray();
        if (input.Length <= 1) return new(input.Select(t => new MobileApeiSmoothTrack(t.Id, t.Views.Select(Clone).ToArray())).ToArray(), input);
        if (bufferFrames < 0 || input.Any(t => t.Views.Length < 2 * bufferFrames || t.Views.Length == 0))
            throw new ArgumentException("Chunk overlap exceeds the defined native input domain.", nameof(bufferFrames));
        int last = input[0].Views[^1].FrameIndex;
        for (int c = 1; c < input.Length; c++)
        {
            int frame = last;
            for (int i = 0; i < input[c].Views.Length; i++) input[c].Views[i] = input[c].Views[i] with { FrameIndex = frame++ };
            last = frame - 1;
        }
        var accumulated = input[0].Views.Take(input[0].Views.Length - bufferFrames).Select(Clone).ToList();
        for (int c = 1; c < input.Length; c++)
        {
            var previous = input[c - 1].Views;
            var current = input[c].Views;
            var tail = previous.Skip(previous.Length - bufferFrames).Take(1)
                .Concat(current.Skip(bufferFrames).Take(current.Length - bufferFrames - (c == input.Length - 1 ? 0 : bufferFrames)));
            int retained = accumulated.Count;
            var smoothed = MobileApeiTrajectorySmoothing.Smooth(accumulated.Concat(tail).ToArray(), parameters.Fov, parameters.Euler.Core, !portrait);
            accumulated.AddRange(smoothed.Skip(retained));
        }
        var output = MobileApeiTrajectorySmoothing.Smooth(accumulated, parameters.Fov, parameters.Euler.Core, !portrait);
        return new([new(input[0].Id, output)], input);
    }

    private static MobileApeiSmoothView Clone(MobileApeiSmoothView view) => view with
        { Sfovs = (double[])view.Sfovs.Clone(), AttributeIndices = (int[])view.AttributeIndices.Clone() };
}

