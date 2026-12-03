namespace Insta360.AutoEdit.MobileCompat.OneClick;

public sealed record MobileOneClickMedia<TWork, TVideoParameters>(
    string Name,
    TWork Work,
    TVideoParameters VideoParameters,
    bool SupportsApei,
    bool HasApeiCache);

public sealed record MobileOneClickFailure(
    int ErrorCode,
    string Description,
    string Name = "",
    string Domain = "");

public sealed record MobileOneClickTaskResult<T>(
    T? Value,
    MobileOneClickFailure? Failure)
{
    public bool IsSuccess => Failure is null;

    public static MobileOneClickTaskResult<T> Success(T value) => new(value, null);

    public static MobileOneClickTaskResult<T> Error(
        int errorCode,
        string description,
        string name = "",
        string domain = "") =>
        new(default, new MobileOneClickFailure(errorCode, description, name, domain));
}

public sealed record MobileOneClickRunResult<THybridResult>(
    THybridResult? HybridResult,
    MobileOneClickFailure? Failure,
    IReadOnlyDictionary<string, MobileOneClickFailure> SkippedMedia,
    MobileOneClickExecutionPlan ExecutionPlan)
{
    public bool IsSuccess => Failure is null;
}

public delegate Task<MobileOneClickTaskResult<bool>> MobileApeiRunner<TWork, TVideoParameters>(
    MobileOneClickMedia<TWork, TVideoParameters> media,
    IProgress<double>? progress,
    CancellationToken cancellationToken);

public delegate Task<MobileOneClickTaskResult<THybridResult>> MobileHybridRunner<TWork, TVideoParameters, THybridResult>(
    IReadOnlyList<MobileOneClickMedia<TWork, TVideoParameters>> media,
    IProgress<double>? progress,
    CancellationToken cancellationToken);

/// <summary>
/// Reproduces the execution order in editor2 OneClickFilmWholeTask.runInner.
/// Native APEI and Hybrid Edit execution are injected at the two mobile task boundaries.
/// </summary>
public sealed class MobileOneClickCoordinator<TWork, TVideoParameters, THybridResult>(
    MobileApeiRunner<TWork, TVideoParameters> runApei,
    MobileHybridRunner<TWork, TVideoParameters, THybridResult> runHybrid)
{
    public async Task<MobileOneClickRunResult<THybridResult>> RunAsync(
        IReadOnlyList<MobileOneClickMedia<TWork, TVideoParameters>> media,
        IProgress<double>? progress = null,
        Action<int, double>? apeiProgress = null,
        Action<double>? hybridProgress = null,
        double skipMediaPercent = MobileOneClickExecutionRules.DefaultSkipMediaPercent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(media);

        MobileOneClickExecutionPlan plan = MobileOneClickExecutionRules.BuildPlan(
            media.Select(item => new MobileOneClickMediaState(
                item.Name,
                item.SupportsApei,
                item.HasApeiCache)).ToArray());
        var skipped = new Dictionary<string, MobileOneClickFailure>(StringComparer.Ordinal);

        for (int index = 0; index < plan.ApeiWorkNames.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string candidateName = plan.ApeiWorkNames[index];
            MobileOneClickMedia<TWork, TVideoParameters> candidate = media.First(
                item => string.Equals(item.Name, candidateName, StringComparison.Ordinal));
            var itemProgress = new CallbackProgress(value =>
            {
                double clamped = Math.Clamp(value, 0d, 1d);
                apeiProgress?.Invoke(index, clamped);
                progress?.Report((index * plan.ApeiProgressWeightPerItem) +
                    (clamped * plan.ApeiProgressWeightPerItem));
            });

            MobileOneClickTaskResult<bool> result = await runApei(
                candidate,
                itemProgress,
                cancellationToken).ConfigureAwait(false);
            if (result.IsSuccess)
            {
                continue;
            }

            MobileOneClickFailure failure = result.Failure!;
            if (!MobileOneClickExecutionRules.CanSkipApeiFailure(
                    media.Count,
                    skipped.Count,
                    failure.ErrorCode,
                    skipMediaPercent))
            {
                var terminalFailure = failure with
                {
                    Name = candidate.Name,
                    Description =
                        $"too many media apei failed, cannot be skipped,skipped:{skipped.Count},total:{media.Count}"
                };
                return new MobileOneClickRunResult<THybridResult>(
                    default,
                    terminalFailure,
                    skipped,
                    plan);
            }

            skipped[MobileOneClickExecutionRules.NormalizeMediaName(candidate.Name)] = failure with
            {
                Name = MobileOneClickExecutionRules.NormalizeMediaName(candidate.Name)
            };
        }

        HashSet<string> skippedNames = skipped.Keys.ToHashSet(StringComparer.Ordinal);
        MobileOneClickMedia<TWork, TVideoParameters>[] hybridMedia = media
            .Where(item => !MobileOneClickExecutionRules.IsSkipped(item.Name, skippedNames))
            .ToArray();
        var hybridTaskProgress = new CallbackProgress(value =>
        {
            double clamped = Math.Clamp(value, 0d, 1d);
            hybridProgress?.Invoke(clamped);
            progress?.Report(plan.ApeiProgressWeight + (clamped * plan.HybridProgressWeight));
        });
        MobileOneClickTaskResult<THybridResult> hybridResult = await runHybrid(
            hybridMedia,
            hybridTaskProgress,
            cancellationToken).ConfigureAwait(false);

        return new MobileOneClickRunResult<THybridResult>(
            hybridResult.Value,
            hybridResult.Failure,
            skipped,
            plan);
    }

    private sealed class CallbackProgress(Action<double> callback) : IProgress<double>
    {
        public void Report(double value) => callback(value);
    }
}
