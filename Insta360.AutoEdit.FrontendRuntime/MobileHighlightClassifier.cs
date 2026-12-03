using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.ModelRuntime;

namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>
/// Runs the mobile eight-frame TSM highlight model. Frames must already have
/// the native center-square crop and 224x224 bilinear resize applied.
/// </summary>
public sealed class MobileHighlightClassifier : IDisposable
{
    private readonly MnnModel _model;
    private bool _disposed;

    private MobileHighlightClassifier(MnnModel model)
    {
        _model = model;
        ValidateModel();
    }

    public static MobileHighlightClassifier Load(string encryptedModelPath, int threadCount = 1)
    {
        MnnModel model = MnnModel.LoadInsta360Model(encryptedModelPath, threadCount);
        try
        {
            return new MobileHighlightClassifier(model);
        }
        catch
        {
            model.Dispose();
            throw;
        }
    }

    public MobileClassificationResult[] ClassifyRgb24Frames(IReadOnlyList<byte[]> rgbFrames)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        float[] input = MobileHighlightTensorPreprocessor.ToNchw(rgbFrames);
        _model.SetInput(input, MobileClassificationProfile.Highlight.InputName);
        _model.Run();
        float[] logits = _model.GetOutput(MobileClassificationProfile.Highlight.OutputName);
        return MobileClassifierPostprocessor.Label(MobileClassificationProfile.Highlight, logits);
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
        MobileClassificationProfile profile = MobileClassificationProfile.Highlight;
        MnnTensorInfo? input = _model.Description.Inputs.SingleOrDefault(
            tensor => string.Equals(tensor.Name, profile.InputName, StringComparison.Ordinal));
        if (input is null || !input.Shape.SequenceEqual(profile.InputShape))
        {
            throw new InvalidOperationException("Highlight model has an unexpected input tensor.");
        }

        MnnTensorInfo? output = _model.Description.Outputs.SingleOrDefault(
            tensor => string.Equals(tensor.Name, profile.OutputName, StringComparison.Ordinal));
        if (output is null || output.ElementCount != profile.Classes.Length)
        {
            throw new InvalidOperationException("Highlight model has an unexpected output tensor.");
        }
    }
}
