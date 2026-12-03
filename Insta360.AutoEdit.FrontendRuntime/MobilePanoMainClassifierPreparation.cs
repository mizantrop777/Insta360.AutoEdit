using Insta360.AutoEdit.Stitching;

namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>ObserverFull::RunTransClassifier0x48f6240 first resizes to224x448;
/// transition then224x224, scene shares the224x448 intermediate and the generic
/// classifier resizes to its448x224 model shape. Do not collapse these resizes.</summary>
public sealed class MobilePanoMainClassifierPreparation : IDisposable
{
    private readonly SdkOpenCvRgbResizer _resizer;
    public MobilePanoMainClassifierPreparation(MediaSdkOptions options) => _resizer = new(options);
    public MobilePanoMainClassifierInputs PrepareRgb24(ReadOnlySpan<byte> rgb,int width,int height)
    {
        byte[] shared = _resizer.Resize(rgb,width,height,224,448);
        byte[] transition = _resizer.Resize(shared,224,448,224,224);
        byte[] scene = _resizer.Resize(shared,224,448,448,224);
        return new(ToClassifierTensor(transition,224,224),ToClassifierTensor(scene,448,224));
    }

    public static float[] ToClassifierTensor(ReadOnlySpan<byte> rgb,int width,int height) =>
        MobilePanoMainTensorPreprocessor.FromRgb24(rgb,width,height,1f / 255f,
            [.48500001430511475f,.4560000002384186f,.4059999883174896f],
            [4.366812229156494f,4.464285373687744f,4.44444465637207f]);
    public void Dispose() => _resizer.Dispose();
}

public sealed record MobilePanoMainClassifierInputs(float[] Transition,float[] Scene);
