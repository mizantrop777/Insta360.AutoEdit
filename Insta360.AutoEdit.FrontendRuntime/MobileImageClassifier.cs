using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.ModelRuntime;

namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>
/// Runs one single-frame mobile classification task using the preprocessing
/// and softmax path recovered from libarvbmg.
/// </summary>
public sealed class MobileImageClassifier : IDisposable
{
    private readonly MnnModel _model;
    private bool _disposed;

    private MobileImageClassifier(MobileClassificationProfile profile, MnnModel model)
    {
        Profile = profile;
        _model = model;
        ValidateModel();
    }

    public MobileClassificationProfile Profile { get; }

    public static MobileImageClassifier Load(
        MobileClassificationProfile profile,
        string encryptedModelPath,
        int threadCount = 1)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (!profile.IsSingleRgbImage)
        {
            throw new NotSupportedException(
                $"Task {profile.Task} consumes {string.Join('x', profile.InputShape)} and is not a single-image classifier.");
        }

        MnnModel model = MnnModel.LoadInsta360Model(encryptedModelPath, threadCount);
        try
        {
            return new MobileImageClassifier(profile, model);
        }
        catch
        {
            model.Dispose();
            throw;
        }
    }

    public MobileClassificationResult[] ClassifyRgb24(ReadOnlySpan<byte> rgb24)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        float[] input = MobileRgbTensorPreprocessor.ToNchw(
            rgb24,
            Profile.InputWidth,
            Profile.InputHeight);
        _model.SetInput(input, Profile.InputName);
        _model.Run();
        float[] logits = _model.GetOutput(Profile.OutputName);
        return MobileClassifierPostprocessor.Label(Profile, logits);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _model.Dispose();
        _disposed = true;
    }

    private void ValidateModel()
    {
        MnnTensorInfo? input = _model.Description.Inputs.SingleOrDefault(
            tensor => string.Equals(tensor.Name, Profile.InputName, StringComparison.Ordinal));
        if (input is null || !input.Shape.SequenceEqual(Profile.InputShape))
        {
            throw new InvalidOperationException(
                $"Task {Profile.Task} model has an unexpected input tensor.");
        }

        MnnTensorInfo? output = _model.Description.Outputs.SingleOrDefault(
            tensor => string.Equals(tensor.Name, Profile.OutputName, StringComparison.Ordinal));
        if (output is null || output.ElementCount != Profile.Classes.Length)
        {
            throw new InvalidOperationException(
                $"Task {Profile.Task} model has an unexpected output tensor.");
        }
    }
}
