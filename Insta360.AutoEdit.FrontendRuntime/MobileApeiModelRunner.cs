using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.ModelRuntime;

namespace Insta360.AutoEdit.FrontendRuntime;

public enum MobileApeiInferencePipeline
{
    Primary,
    Split
}

public interface IMobileApeiInferenceRunner : IDisposable
{
    MobileApeiAlgorithmType ModelType { get; }

    MobileApeiModelOutput[] AnalyzeRgb24(
        ReadOnlySpan<byte> rgb24,
        float scoreThreshold = MobileApeiModelProfile.DefaultScoreThreshold);
}

public sealed class MobileApeiModelRunner : IMobileApeiInferenceRunner
{
    private readonly MnnModel? _primary;
    private readonly MnnModel? _backbone;
    private readonly MnnModel? _transformer;
    private bool _disposed;

    private MobileApeiModelRunner(
        MobileApeiAlgorithmType modelType,
        MnnModel? primary,
        MnnModel? backbone,
        MnnModel? transformer)
    {
        ModelType = modelType;
        _primary = primary;
        _backbone = backbone;
        _transformer = transformer;
        Pipeline = primary is null ? MobileApeiInferencePipeline.Split : MobileApeiInferencePipeline.Primary;
        ValidateModels();
    }

    public MobileApeiAlgorithmType ModelType { get; }

    public MobileApeiInferencePipeline Pipeline { get; }

    public MnnModelDescription? ExecutionDescription => _primary?.Description;

    public static MobileApeiModelRunner LoadPrimary(
        MobileApeiAlgorithmType modelType,
        string encryptedModelPath,
        int threadCount = 1,
        MnnExecutionOptions? execution = null)
    {
        MnnModel model = MnnModel.LoadInsta360Model(encryptedModelPath, threadCount, execution);
        try
        {
            return new MobileApeiModelRunner(modelType, model, null, null);
        }
        catch
        {
            model.Dispose();
            throw;
        }
    }

    public static MobileApeiModelRunner LoadSplit(
        MobileApeiAlgorithmType modelType,
        string encryptedBackbonePath,
        string encryptedTransformerPath,
        int threadCount = 1)
    {
        MnnModel backbone = MnnModel.LoadInsta360Model(encryptedBackbonePath, threadCount);
        try
        {
            MnnModel transformer = MnnModel.LoadInsta360Model(encryptedTransformerPath, threadCount);
            try
            {
                return new MobileApeiModelRunner(modelType, null, backbone, transformer);
            }
            catch
            {
                transformer.Dispose();
                throw;
            }
        }
        catch
        {
            backbone.Dispose();
            throw;
        }
    }

    public MobileApeiModelOutput[] AnalyzeRgb24(
        ReadOnlySpan<byte> rgb24,
        float scoreThreshold = MobileApeiModelProfile.DefaultScoreThreshold)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return AnalyzeTensor(MobileApeiTensorPreprocessor.ToNchwRgb24(rgb24), scoreThreshold);
    }

    public MobileApeiModelOutput[] AnalyzeTensor(
        ReadOnlySpan<float> input,
        float scoreThreshold = MobileApeiModelProfile.DefaultScoreThreshold)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        int expected = MobileApeiModelProfile.InputChannels *
            MobileApeiModelProfile.InputHeight *
            MobileApeiModelProfile.InputWidth;
        if (input.Length != expected)
        {
            throw new ArgumentException($"Expected {expected} APEI input values.", nameof(input));
        }

        MnnModel outputModel;
        if (_primary is not null)
        {
            _primary.SetInput(input, MobileApeiModelProfile.InputName);
            _primary.Run();
            outputModel = _primary;
        }
        else
        {
            _backbone!.SetInput(input, MobileApeiModelProfile.InputName);
            _backbone.Run();
            float[] cache = _backbone.GetOutput(MobileApeiModelProfile.CacheName);
            _transformer!.SetInput(cache, MobileApeiModelProfile.CacheName);
            _transformer.Run();
            outputModel = _transformer;
        }

        return MobileApeiPostprocessor.Process(
            ModelType,
            outputModel.GetOutput(MobileApeiModelProfile.SfovsOutputName),
            outputModel.GetOutput(MobileApeiModelProfile.LogitsOutputName),
            outputModel.GetOutput(MobileApeiModelProfile.AttributesOutputName),
            outputModel.GetOutput(MobileApeiModelProfile.ScoresOutputName),
            scoreThreshold);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _primary?.Dispose();
        _backbone?.Dispose();
        _transformer?.Dispose();
        _disposed = true;
    }

    private void ValidateModels()
    {
        if (_primary is not null)
        {
            ValidateInput(_primary, MobileApeiModelProfile.InputName, [1, 3, 448, 896]);
            ValidateOutputs(_primary);
            return;
        }

        if (_backbone is null || _transformer is null)
        {
            throw new InvalidOperationException("A split APEI runner requires both models.");
        }

        ValidateInput(_backbone, MobileApeiModelProfile.InputName, [1, 3, 448, 896]);
        ValidateOutput(_backbone, MobileApeiModelProfile.CacheName, [1, 2048, 14, 28]);
        ValidateInput(_transformer, MobileApeiModelProfile.CacheName, [1, 2048, 14, 28]);
        ValidateOutputs(_transformer);
    }

    private void ValidateOutputs(MnnModel model)
    {
        ValidateOutput(model, MobileApeiModelProfile.SfovsOutputName, [1, 100, 6]);
        ValidateOutput(
            model,
            MobileApeiModelProfile.LogitsOutputName,
            [1, 100, MobileApeiModelProfile.GetLogitCount(ModelType)]);
        ValidateOutput(model, MobileApeiModelProfile.AttributesOutputName, [1, 100, 8]);
        ValidateOutput(model, MobileApeiModelProfile.ScoresOutputName, [1, 100, 1]);
    }

    private static void ValidateInput(MnnModel model, string name, int[] shape) =>
        ValidateTensor(model.Description.Inputs, name, shape, "input");

    private static void ValidateOutput(MnnModel model, string name, int[] shape) =>
        ValidateTensor(model.Description.Outputs, name, shape, "output");

    private static void ValidateTensor(
        IReadOnlyList<MnnTensorInfo> tensors,
        string name,
        int[] shape,
        string kind)
    {
        MnnTensorInfo? tensor = tensors.SingleOrDefault(
            candidate => string.Equals(candidate.Name, name, StringComparison.Ordinal));
        if (tensor is null || !tensor.Shape.SequenceEqual(shape))
        {
            throw new InvalidOperationException(
                $"APEI {kind} tensor '{name}' does not match [{string.Join(',', shape)}].");
        }
    }
}
