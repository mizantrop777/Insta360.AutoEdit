using Insta360.AutoEdit.Core.Models;

namespace Insta360.AutoEdit.Core.Services;

public sealed class AutoEditEngine(
    MediaProbeService probeService,
    VideoAnalysisService analysisService,
    EditPlanner planner)
{
    public async Task<(IReadOnlyList<MediaSource> Sources, EditPlan Plan)> AnalyzeAsync(
        IReadOnlyList<string> paths,
        AutoEditSettings settings,
        IProgress<AutoEditProgress>? progress = null,
        CancellationToken cancellationToken = default) =>
        await AnalyzeAsync(
            paths.Select(AutoEditInput.Regular).ToArray(),
            settings,
            progress,
            cancellationToken).ConfigureAwait(false);

    public async Task<(IReadOnlyList<MediaSource> Sources, EditPlan Plan)> AnalyzeAsync(
        IReadOnlyList<AutoEditInput> inputs,
        AutoEditSettings settings,
        IProgress<AutoEditProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (inputs.Count == 0)
        {
            throw new ArgumentException("Добавьте хотя бы один видеофайл.", nameof(inputs));
        }

        var sources = new List<MediaSource>(inputs.Count);
        var analyses = new List<IReadOnlyList<AnalysisSample>>(inputs.Count);
        for (var index = 0; index < inputs.Count; index++)
        {
            AutoEditInput input = inputs[index];
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(new AutoEditProgress(
                "Чтение",
                index / (double)inputs.Count,
                $"Читаю {Path.GetFileName(input.Path)}"));
            var source = await probeService.ProbeAsync(input.Path, cancellationToken).ConfigureAwait(false);
            sources.Add(source);

            var sourceProgress = new Progress<AutoEditProgress>(item =>
                progress?.Report(item with
                {
                    Fraction = (index + item.Fraction) / inputs.Count,
                    Message = $"{index + 1}/{inputs.Count}: {item.Message}"
                }));
            analyses.Add(await analysisService.AnalyzeAsync(
                source,
                input.Bundle,
                input.Calibration,
                sourceProgress,
                cancellationToken).ConfigureAwait(false));
        }

        progress?.Report(new AutoEditProgress("Монтаж", 0.98, "Выбираю и упорядочиваю лучшие сцены"));
        var plan = planner.BuildPlan(sources, analyses, settings);
        progress?.Report(new AutoEditProgress("Готово", 1, $"Выбрано сцен: {plan.Clips.Count}"));
        return (sources, plan);
    }
}

