using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MediaRuntime;

namespace Insta360.AutoEdit.Core.Services;

public sealed class NativeVideoRenderService
{
    public const int OutputFrameRate = 30;

    public Task RenderAsync(
        EditPlan plan,
        IReadOnlyList<MediaSource> sources,
        AutoEditSettings settings,
        string outputPath,
        IProgress<AutoEditProgress>? progress = null,
        CancellationToken cancellationToken = default) =>
        Task.Run(
            () => Render(plan, sources, settings, outputPath, progress, cancellationToken),
            cancellationToken);

    public static (int Width, int Height) ResolveDimensions(AutoEditSettings settings) => settings.Aspect switch
    {
        OutputAspect.Portrait9x16 => (MakeEven(settings.OutputHeight), MakeEven(settings.OutputWidth)),
        OutputAspect.Square1x1 => (MakeEven(Math.Min(settings.OutputWidth, settings.OutputHeight)),
            MakeEven(Math.Min(settings.OutputWidth, settings.OutputHeight))),
        _ => (MakeEven(settings.OutputWidth), MakeEven(settings.OutputHeight))
    };

    private static void Render(
        EditPlan plan,
        IReadOnlyList<MediaSource> sources,
        AutoEditSettings settings,
        string outputPath,
        IProgress<AutoEditProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        if (plan.Clips.Count == 0)
        {
            throw new ArgumentException("План монтажа не содержит сцен.", nameof(plan));
        }
        if (plan.Clips.Any(clip => clip.Recording is not null))
            throw new NotSupportedException("Экспорт 360° требует сшивки и применения сохранённой камеры проекта.");

        string fullOutputPath = Path.GetFullPath(outputPath);
        string? outputDirectory = Path.GetDirectoryName(fullOutputPath);
        if (outputDirectory is not null)
        {
            Directory.CreateDirectory(outputDirectory);
        }

        string partialPath = fullOutputPath + $".{Guid.NewGuid():N}.partial.mp4";
        var dimensions = ResolveDimensions(settings);
        long bitRate = Math.Clamp((long)dimensions.Width * dimensions.Height * 6L, 4_000_000L, 24_000_000L);
        int totalFrames = plan.Clips.Sum(clip => Math.Max(1, (int)Math.Round(clip.Duration.TotalSeconds * OutputFrameRate)));
        int writtenFrames = 0;

        try
        {
            using (var writer = new NativeVideoWriter(
                partialPath,
                dimensions.Width,
                dimensions.Height,
                OutputFrameRate,
                bitRate))
            {
                for (int clipIndex = 0; clipIndex < plan.Clips.Count; clipIndex++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    EditClip clip = plan.Clips[clipIndex];
                    if (clip.SourceIndex < 0 || clip.SourceIndex >= sources.Count)
                    {
                        throw new InvalidOperationException("Монтажный план ссылается на неизвестный исходник.");
                    }

                    progress?.Report(new AutoEditProgress(
                        "Экспорт",
                        writtenFrames / (double)totalFrames,
                        $"Сцена {clipIndex + 1} из {plan.Clips.Count}: {Path.GetFileName(clip.SourcePath)}"));

                    using NativeMediaFile media = NativeMediaFile.Open(clip.SourcePath);
                    int clipFrames = Math.Max(1, (int)Math.Round(clip.Duration.TotalSeconds * OutputFrameRate));
                    for (int frameIndex = 0; frameIndex < clipFrames; frameIndex++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        double offsetSeconds = Math.Min(
                            clip.Duration.TotalSeconds,
                            frameIndex / (double)OutputFrameRate);
                        byte[] rgb = media.ReadRgb24Fit(
                            clip.SourceStart + TimeSpan.FromSeconds(offsetSeconds),
                            dimensions.Width,
                            dimensions.Height);
                        writer.WriteRgb24(rgb);
                        writtenFrames++;

                        if ((writtenFrames % OutputFrameRate) == 0 || writtenFrames == totalFrames)
                        {
                            progress?.Report(new AutoEditProgress(
                                "Экспорт",
                                Math.Clamp(writtenFrames / (double)totalFrames, 0, 0.999),
                                $"Готово {TimeSpan.FromSeconds(writtenFrames / (double)OutputFrameRate):mm\\:ss}"));
                        }
                    }
                }

                writer.Finish();
            }

            File.Move(partialPath, fullOutputPath, true);
            progress?.Report(new AutoEditProgress("Готово", 1, $"Сохранено: {fullOutputPath}"));
        }
        finally
        {
            if (File.Exists(partialPath))
            {
                File.Delete(partialPath);
            }
        }
    }

    private static int MakeEven(int value) => Math.Max(2, value & ~1);
}
