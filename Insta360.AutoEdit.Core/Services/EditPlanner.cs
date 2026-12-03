using Insta360.AutoEdit.Core.Models;

namespace Insta360.AutoEdit.Core.Services;

public sealed class EditPlanner
{
    public EditPlan BuildPlan(
        IReadOnlyList<MediaSource> sources,
        IReadOnlyList<IReadOnlyList<AnalysisSample>> analyses,
        AutoEditSettings settings)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(analyses);
        ArgumentNullException.ThrowIfNull(settings);
        if (sources.Count == 0 || sources.Count != analyses.Count)
        {
            throw new ArgumentException("Для каждого исходника необходим результат анализа.");
        }

        var candidates = sources
            .SelectMany((source, index) => BuildCandidates(index, source, analyses[index], settings))
            .OrderByDescending(x => x.Score)
            .ToList();

        if (candidates.Count == 0)
        {
            return new EditPlan([], TimeSpan.Zero, ["Не найдено пригодных фрагментов."]);
        }

        var target = settings.TargetDuration;
        var selected = SelectDiverseCandidates(candidates, sources.Count, target, settings.TransitionDuration);
        var ordered = ArrangeForVariety(selected);
        var clips = new List<EditClip>(ordered.Count);
        var timeline = TimeSpan.Zero;
        foreach (var candidate in ordered)
        {
            clips.Add(new EditClip(
                candidate.SourceIndex,
                sources[candidate.SourceIndex].Path,
                candidate.Start,
                candidate.Duration,
                candidate.Score,
                timeline));
            timeline += candidate.Duration;
            if (clips.Count > 1)
            {
                timeline -= settings.TransitionDuration;
            }
        }

        var warnings = new List<string>();
        if (target.HasValue && timeline < target.Value * 0.8)
        {
            warnings.Add("Качественных неповторяющихся фрагментов меньше заданной длительности.");
        }

        return new EditPlan(clips, timeline, warnings);
    }

    private static IEnumerable<CandidateSegment> BuildCandidates(
        int sourceIndex,
        MediaSource source,
        IReadOnlyList<AnalysisSample> samples,
        AutoEditSettings settings)
    {
        if (samples.Count == 0 || source.Duration <= TimeSpan.Zero)
        {
            yield break;
        }

        var clipSeconds = settings.Pace switch
        {
            EditPace.Calm => Math.Min(settings.MaximumClipDuration.TotalSeconds, 5.5),
            EditPace.Dynamic => Math.Max(settings.MinimumClipDuration.TotalSeconds, 3.0),
            _ => Math.Clamp(4.2, settings.MinimumClipDuration.TotalSeconds, settings.MaximumClipDuration.TotalSeconds)
        };
        var clipDuration = TimeSpan.FromSeconds(clipSeconds);
        var accepted = samples.Count < 3
            ? samples.Select((sample, index) => (sample, index))
            : samples.Select((sample, index) => (sample, index))
                .Where(x => x.index == 0 || x.index == samples.Count - 1 ||
                    (x.sample.QualityScore >= samples[x.index - 1].QualityScore &&
                     x.sample.QualityScore >= samples[x.index + 1].QualityScore));

        foreach (var (sample, _) in accepted)
        {
            var start = sample.Position - TimeSpan.FromTicks(clipDuration.Ticks / 2);
            start = start < TimeSpan.Zero ? TimeSpan.Zero : start;
            if (start + clipDuration > source.Duration)
            {
                start = source.Duration - clipDuration;
            }

            if (start < TimeSpan.Zero)
            {
                start = TimeSpan.Zero;
            }

            var duration = source.Duration - start < clipDuration ? source.Duration - start : clipDuration;
            if (duration >= settings.MinimumClipDuration)
            {
                yield return new CandidateSegment(
                    sourceIndex,
                    start,
                    duration,
                    sample.QualityScore,
                    sample.Motion,
                    sample.Stability);
            }
        }
    }

    private static List<CandidateSegment> SelectDiverseCandidates(
        IReadOnlyList<CandidateSegment> candidates,
        int sourceCount,
        TimeSpan? target,
        TimeSpan transition)
    {
        var selected = new List<CandidateSegment>();
        var total = TimeSpan.Zero;

        // One strong clip per source prevents a long file from suppressing all others.
        for (var sourceIndex = 0; sourceIndex < sourceCount; sourceIndex++)
        {
            var first = candidates.FirstOrDefault(x => x.SourceIndex == sourceIndex);
            if (first is not null && !OverlapsAny(first, selected))
            {
                selected.Add(first);
                total += first.Duration;
            }
        }

        foreach (var candidate in candidates)
        {
            if (selected.Contains(candidate) || OverlapsAny(candidate, selected))
            {
                continue;
            }

            if (target.HasValue && selected.Count > 0 && total - (transition * selected.Count) >= target.Value)
            {
                break;
            }

            selected.Add(candidate);
            total += candidate.Duration;
        }

        return selected;
    }

    private static bool OverlapsAny(CandidateSegment candidate, IEnumerable<CandidateSegment> selected) =>
        selected.Any(existing => existing.SourceIndex == candidate.SourceIndex &&
            candidate.Start < existing.End + TimeSpan.FromSeconds(1) &&
            candidate.End + TimeSpan.FromSeconds(1) > existing.Start);

    private static List<CandidateSegment> ArrangeForVariety(IReadOnlyList<CandidateSegment> selected)
    {
        var queues = selected
            .GroupBy(x => x.SourceIndex)
            .ToDictionary(
                group => group.Key,
                group => new Queue<CandidateSegment>(group.OrderBy(x => x.Start)));
        var result = new List<CandidateSegment>(selected.Count);
        int? previousSource = null;

        while (queues.Values.Any(queue => queue.Count > 0))
        {
            var next = queues
                .Where(pair => pair.Value.Count > 0 && pair.Key != previousSource)
                .OrderByDescending(pair => pair.Value.Peek().Score)
                .FirstOrDefault();

            if (next.Value is null)
            {
                next = queues.Where(pair => pair.Value.Count > 0)
                    .OrderByDescending(pair => pair.Value.Peek().Score)
                    .First();
            }

            result.Add(next.Value.Dequeue());
            previousSource = next.Key;
        }

        return result;
    }
}

