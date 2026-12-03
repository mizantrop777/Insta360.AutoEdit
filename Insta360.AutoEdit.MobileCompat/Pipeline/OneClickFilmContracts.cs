using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MobileCompat.Templates;

namespace Insta360.AutoEdit.MobileCompat.Pipeline;

public enum OneClickFilmRunMode
{
    First,
    AddMaterial,
    ChangeMusic,
    ChangeTemplate,
    ChangeDuration
}

public enum OneClickFilmStage
{
    Detection,
    Frontend,
    HybridAnalysis,
    TemplateRecommendation,
    TemplateDownload,
    Completed
}

public sealed record OneClickFilmProgress(
    OneClickFilmStage Stage,
    double Fraction);

public sealed record OneClickFilmInput(
    string Path,
    TimeSpan Duration,
    bool IsApeiCompatible,
    string CameraModel,
    string MaterialType);

public sealed record OneClickFilmFrontendOutput(
    IReadOnlyList<MobileMiddleResult> MiddleResults);

public sealed record OneClickFilmAnalysisPayload(
    MobileBackendResult BackendResult,
    string Scene,
    int SectionCount,
    double SectionDuration,
    string Ratio);

public sealed record OneClickFilmProject(
    IReadOnlyList<OneClickFilmInput> Inputs,
    OneClickFilmAnalysisPayload Analysis,
    TemplateItemData Template,
    TemplateEffectData TemplateDetails);

public interface IOneClickFilmFrontend
{
    Task<OneClickFilmFrontendOutput> AnalyzeAsync(
        IReadOnlyList<OneClickFilmInput> inputs,
        IProgress<double>? progress,
        CancellationToken cancellationToken);
}

public interface IOneClickFilmHybridAnalyzer
{
    Task<OneClickFilmAnalysisPayload> AnalyzeAsync(
        IReadOnlyList<OneClickFilmInput> inputs,
        OneClickFilmFrontendOutput frontend,
        IProgress<double>? progress,
        CancellationToken cancellationToken);
}

public interface IOneClickFilmTemplateProvider
{
    Task<TemplateItemData?> GetRecommendedTemplateAsync(
        RecommendTemplateParameters parameters,
        CancellationToken cancellationToken);

    Task<TemplateEffectData?> DownloadTemplateAndMusicAsync(
        TemplateItemData template,
        IProgress<double>? progress,
        CancellationToken cancellationToken);
}

public sealed class OneClickFilmInputException(string message) : Exception(message);

public sealed class OneClickFilmTemplateException(string message) : Exception(message);
