using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Verified legacy selection_imple_more primary portrait path through SectionSotBigboom.
/// This is not the full 2.34.7 PanoFilter OneShot backend (MultiSot/ViewGraph/smoothing).
/// The caller supplies the declared video frame count; an interrupted phone cache is not a shorter video.</summary>
public static class MobileApeiOneShotTrackPipeline
{
    public static MobileApeiSotTrack[] Build(ApeiFrontEndResult frontEnd, int totalFrames,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(frontEnd);
        if (totalFrames <= 0) throw new ArgumentOutOfRangeException(nameof(totalFrames));
        var info = frontEnd.VideoInfo ?? throw new ArgumentException("Missing video metadata.", nameof(frontEnd));
        if (info.VideoFps <= 0 || info.SampleFps <= 0) throw new ArgumentException("Video and sample rates must be positive.", nameof(frontEnd));
        var prepared = MobileApeiTemporalPreparation.PrepareSelectionMore(frontEnd, true, cancellationToken);
        var temporal = MobileApeiTrackPostprocessor.Build(prepared, info.VideoFps, info.SampleFps,
            (double)totalFrames / info.VideoFps, cancellationToken);
        var frameMap = prepared.Frames.ToDictionary(frame => frame.FrameIndex);
        var tracks = temporal.Select(track => new MobileApeiSotTrack(track.Id, track.Views.Select(view => {
            int index = Array.IndexOf(frameMap[view.FrameIndex].OriginalSlots, view.OriginalSlot);
            if (index < 0) throw new InvalidOperationException("Temporal view lost its selected frame slot.");
            return new MobileApeiSotView(view.FrameIndex, track.Id, index,
                MobileApeiFovByteTracker.GetTrackKind(view.AttributeIndices), view.Score, view.ViewScore, view.IsAsteroid,
                (double[])view.Sfovs.Clone(), (int[])view.AttributeIndices.Clone(), (double[])view.Attributes.Clone());
        }).ToArray())).ToArray();
        var all = frontEnd.ResultMap.Entries.OrderBy(entry => entry.Key).Select(entry => {
            cancellationToken.ThrowIfCancellationRequested();
            var input = entry.Value.ToArray();
            var slots = MobileApeiAspectScreening.Select(input, [8]);
            return new MobileApeiSotFrame(entry.Key, slots.Select(slot =>
                FromModel(input[slot.OriginalIndex], entry.Key, 0, false)).ToArray());
        }).ToArray();
        var preferred = prepared.Frames.Select(frame => new MobileApeiSotFrame(frame.FrameIndex,
            frame.Candidates.Select((row, index) => FromModel(row, frame.FrameIndex, index,
                frame.Views[index].NativeFlag128)).ToArray())).ToArray();
        var tracker = new MobileApeiFovByteTracker(info.VideoFps, prepared.TrackerConfig);
        var config = MobileApeiSotProfile.Apply(prepared.NativeVersionKey, true, 1,
            MobileApeiSotConfig.OneShotBaseline) with {
                VideoFps=info.VideoFps };
        return MobileApeiSectionSot.Build(tracker, all, preferred, tracks, true, config, cancellationToken);
    }

    private static MobileApeiSotView FromModel(ApeiModelResult model, int frame, int index, bool asteroid)
    {
        var attributes = MobileApeiOneShotCandidatePreprocessor.PrepareAttributes(model);
        return new(frame, 0, index, MobileApeiFovByteTracker.GetTrackKind(attributes.Indices), model.Scores,
            model.ViewScores, asteroid, model.Sfovs.ToArray(), attributes.Indices, attributes.Values);
    }
}
