using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiVideoInfo(
    int TotalFrameCount,
    int VideoFps,
    int SampleFps);

public sealed record MobileApeiModelOutput(
    int Label,
    double Score,
    double ViewScore,
    IReadOnlyList<double> Attributes,
    IReadOnlyList<double> Sfovs);

public static class MobileApeiFrontendResultBuilder
{
    public static ApeiFrontEndResult Build(
        IReadOnlyDictionary<int, IReadOnlyList<MobileApeiModelOutput>> results,
        MobileApeiVideoInfo videoInfo,
        string modelVersion,
        bool isFromCamera)
    {
        ArgumentNullException.ThrowIfNull(results);
        ArgumentNullException.ThrowIfNull(videoInfo);
        ArgumentNullException.ThrowIfNull(modelVersion);

        var output = new ApeiFrontEndResult
        {
            VideoInfo = new VideoInfo
            {
                TotalFrameCount = videoInfo.TotalFrameCount,
                VideoFps = videoInfo.VideoFps,
                SampleFps = videoInfo.SampleFps,
            },
            ResultMap = new ApeiResultMap
            {
                ModelVersion = modelVersion,
                ComeFrom = isFromCamera ? 0 : 1,
            },
        };

        foreach ((int key, IReadOnlyList<MobileApeiModelOutput> values) in results.OrderBy(pair => pair.Key))
        {
            var entry = new ApeiResultEntry { Key = key };
            foreach (MobileApeiModelOutput value in values)
            {
                var model = new ApeiModelResult
                {
                    Labels = value.Label,
                    Scores = value.Score,
                    ViewScores = value.ViewScore,
                };
                model.Attrs.Add(value.Attributes.Select(QuantizeToSingle));
                model.Sfovs.Add(value.Sfovs.Select(QuantizeToSingle));
                entry.Value.Add(model);
            }

            output.ResultMap.Entries.Add(entry);
        }

        return output;
    }

    private static double QuantizeToSingle(double value) => (float)value;
}
