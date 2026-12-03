using Insta360.AutoEdit.MobileCompat.Hybrid;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiModelSet(
    int PrimaryModelId,
    string? ModelPath,
    string? ModelPathSnpe,
    int BackboneModelId,
    string? BackboneModelPath,
    int TransformerModelId,
    string? TransformerModelPath);

public sealed record MobileApeiAndroidModelDescriptor(
    int ModelId,
    string ModelFileName,
    string? SnpeModelFileName = null);

public static class MobileApeiAndroidModelCatalog
{
    public const string StandardPrimaryModelFileName = "anoMWzVUY5zYCUNVXNm.ins";
    public const string StandardPrimarySnpeModelFileName = "anoMWzVUY5zYCUNVXNm.insdsp";
    public const string StandardBackboneModelFileName =
        "anoMWzVUY5zYCUNVXNmPIn4-IqdMPRMobn4MPeRquMdPIdzvLcrzTWnW.ins";
    public const string StandardTransformerModelFileName =
        "anoMWzVUY5zYCUNVXNmPiRnd2eqRsMRPRMobn4MPeRquMdPIdzHaVNzTWnW.ins";

    public const string LightPrimaryModelFileName =
        "aQQrPMoVVPCXCQXrOePe9Mb_P3mzRMobn4Mz2obWiz2Ws.ins";
    public const string LightPrimarySnpeModelFileName =
        "aQQrPMoVVPCXCQXrOePe9Mb_P3mP2WszsWSMXzErnVNzErnrzeoVN.insdsp";
    public const string LightBackboneModelFileName =
        "aIn4-IqdMPqoiWsPnoobMPQQrPCXCQXrOezWdir.ins";
    public const string LightTransformerModelFileName =
        "aiRnd2eqRsPqoiWsPnoobMPQQrPCXCQXrOez2WszeoVN.ins";

    public static IReadOnlyList<MobileApeiAndroidModelDescriptor> GetDescriptors(
        MobileApeiAlgorithmType modelType) => modelType switch
        {
            MobileApeiAlgorithmType.Standard =>
            [
                new(MobileApeiModelSetResolver.StandardPrimaryModelId,
                    StandardPrimaryModelFileName,
                    StandardPrimarySnpeModelFileName),
                new(MobileApeiModelSetResolver.StandardBackboneModelId,
                    StandardBackboneModelFileName),
                new(MobileApeiModelSetResolver.StandardTransformerModelId,
                    StandardTransformerModelFileName)
            ],
            MobileApeiAlgorithmType.Light =>
            [
                new(MobileApeiModelSetResolver.LightPrimaryModelId,
                    LightPrimaryModelFileName,
                    LightPrimarySnpeModelFileName),
                new(MobileApeiModelSetResolver.LightBackboneModelId,
                    LightBackboneModelFileName),
                new(MobileApeiModelSetResolver.LightTransformerModelId,
                    LightTransformerModelFileName)
            ],
            _ => throw new ArgumentOutOfRangeException(
                nameof(modelType),
                modelType,
                "The mobile APEI frontend accepts only Standard (0) and Light (1).")
        };

    public static IReadOnlyList<MobileHybridModelPath> CreateModelPaths(
        string modelDirectory,
        MobileApeiAlgorithmType modelType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelDirectory);

        IReadOnlyList<MobileApeiAndroidModelDescriptor> descriptors = GetDescriptors(modelType);
        var result = new MobileHybridModelPath[descriptors.Count];
        for (int index = 0; index < descriptors.Count; index++)
        {
            MobileApeiAndroidModelDescriptor descriptor = descriptors[index];
            result[index] = new MobileHybridModelPath
            {
                ModelId = descriptor.ModelId,
                ModelPath = Path.Combine(modelDirectory, descriptor.ModelFileName),
                SnpePath = descriptor.SnpeModelFileName is null
                    ? null
                    : Path.Combine(modelDirectory, descriptor.SnpeModelFileName)
            };
        }

        return result;
    }
}

public static class MobileApeiModelSetResolver
{
    public const int StandardPrimaryModelId = 124;
    public const int StandardBackboneModelId = 125;
    public const int StandardTransformerModelId = 126;
    public const int LightPrimaryModelId = 127;
    public const int LightBackboneModelId = 128;
    public const int LightTransformerModelId = 129;

    public static MobileApeiModelSet Resolve(
        MobileApeiAlgorithmType modelType,
        IReadOnlyList<MobileHybridModelPath> modelPaths,
        string? fallbackModelPath = null,
        string? fallbackModelPathSnpe = null)
    {
        ArgumentNullException.ThrowIfNull(modelPaths);

        (int primaryId, int backboneId, int transformerId) = modelType switch
        {
            MobileApeiAlgorithmType.Standard => (
                StandardPrimaryModelId,
                StandardBackboneModelId,
                StandardTransformerModelId),
            MobileApeiAlgorithmType.Light => (
                LightPrimaryModelId,
                LightBackboneModelId,
                LightTransformerModelId),
            _ => throw new ArgumentOutOfRangeException(
                nameof(modelType),
                modelType,
                "The mobile APEI frontend accepts only Standard (0) and Light (1).")
        };

        MobileHybridModelPath? primary = Find(modelPaths, primaryId);
        MobileHybridModelPath? backbone = Find(modelPaths, backboneId);
        MobileHybridModelPath? transformer = Find(modelPaths, transformerId);

        return new MobileApeiModelSet(
            primaryId,
            primary is null ? fallbackModelPath : primary.ModelPath,
            primary is null ? fallbackModelPathSnpe : primary.SnpePath,
            backboneId,
            backbone?.ModelPath,
            transformerId,
            transformer?.ModelPath);
    }

    private static MobileHybridModelPath? Find(
        IReadOnlyList<MobileHybridModelPath> modelPaths,
        int modelId)
    {
        for (int index = 0; index < modelPaths.Count; index++)
        {
            MobileHybridModelPath candidate = modelPaths[index];
            if (candidate.ModelId == modelId)
            {
                return candidate;
            }
        }

        return null;
    }
}
