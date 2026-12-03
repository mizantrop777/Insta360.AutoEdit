using Insta360.AutoEdit.MobileCompat.Templates;

namespace Insta360.AutoEdit.MobileCompat.Pipeline;

public sealed class OneClickFilmPipeline(
    IOneClickFilmFrontend frontend,
    IOneClickFilmHybridAnalyzer hybridAnalyzer,
    IOneClickFilmTemplateProvider templateProvider)
{
    public async Task<OneClickFilmProject> AnalyzeFirstAsync(
        IEnumerable<OneClickFilmInput> sourceInputs,
        int? requiredClipCount,
        IProgress<OneClickFilmProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<OneClickFilmInput> inputs = OneClickFilmInputPreparer.Prepare(sourceInputs);
        progress?.Report(new OneClickFilmProgress(OneClickFilmStage.Detection, 0));

        var frontendProgress = new ForwardingProgress<double>(value => progress?.Report(
            new OneClickFilmProgress(OneClickFilmStage.Frontend, Clamp01(value) * 0.5)));
        OneClickFilmFrontendOutput frontendOutput = await frontend.AnalyzeAsync(
            inputs,
            frontendProgress,
            cancellationToken).ConfigureAwait(false);

        var hybridProgress = new ForwardingProgress<double>(value => progress?.Report(
            new OneClickFilmProgress(OneClickFilmStage.HybridAnalysis, 0.5 + (Clamp01(value) * 0.5))));
        OneClickFilmAnalysisPayload analysis = await hybridAnalyzer.AnalyzeAsync(
            inputs,
            frontendOutput,
            hybridProgress,
            cancellationToken).ConfigureAwait(false);

        var recommendation = new RecommendTemplateParameters(
            analysis.Scene,
            requiredClipCount,
            analysis.Ratio,
            analysis.SectionDuration,
            inputs.Select(input => input.CameraModel).Distinct(StringComparer.Ordinal).ToArray(),
            inputs.Select(input => input.MaterialType).Distinct(StringComparer.Ordinal).ToArray());
        progress?.Report(new OneClickFilmProgress(OneClickFilmStage.TemplateRecommendation, 1));
        TemplateItemData? template = await templateProvider.GetRecommendedTemplateAsync(
            recommendation,
            cancellationToken).ConfigureAwait(false);
        if (template is null)
        {
            throw new OneClickFilmTemplateException("The mobile template service did not return a template.");
        }

        var templateProgress = new ForwardingProgress<double>(value => progress?.Report(
            new OneClickFilmProgress(OneClickFilmStage.TemplateDownload, Clamp01(value))));
        TemplateEffectData? details = await templateProvider.DownloadTemplateAndMusicAsync(
            template,
            templateProgress,
            cancellationToken).ConfigureAwait(false);
        if (details is null)
        {
            throw new OneClickFilmTemplateException("The selected mobile template is not usable.");
        }

        progress?.Report(new OneClickFilmProgress(OneClickFilmStage.Completed, 1));
        return new OneClickFilmProject(inputs, analysis, template, details);
    }

    private static double Clamp01(double value) => Math.Clamp(value, 0, 1);

    private sealed class ForwardingProgress<T>(Action<T> callback) : IProgress<T>
    {
        public void Report(T value) => callback(value);
    }
}
