using Insta360.AutoEdit.ModelRuntime;

namespace Insta360.AutoEdit.FrontendRuntime;

public enum MobilePanoMainModelRole { Person, BuildingSculpture, Landscape, Animal, VehicleSport, Transition, Scene }

/// <summary>Models named by the observed2.34.7 MAIN configuration. This is not
/// the separate APEI model group or the older square person detector.</summary>
public sealed record MobilePanoMainModelContract(MobilePanoMainModelRole Role, string FileName,
    string InputName, int InputWidth, int InputHeight, int ClassCount, bool IsDetector)
{
    public static IReadOnlyList<MobilePanoMainModelContract> ObservedMainModels { get; } = Array.AsReadOnly(new[]
    {
        new MobilePanoMainModelContract(MobilePanoMainModelRole.Person, "det_person_rbkc_7880M_94d45304.op11.FP16.ins", "img",1280,640,5,true),
        new(MobilePanoMainModelRole.BuildingSculpture, "det_building_sculpture_7880M_a6ed42cf.op11.FP16.ins", "img",1280,640,8,true),
        new(MobilePanoMainModelRole.Landscape, "det_landscape_6080M_41138f9d.op11.FP16.ins", "img",1280,640,1,true),
        new(MobilePanoMainModelRole.Animal, "det_animal_3740M_6b2f64e6.FP16.ins", "img",1280,640,4,true),
        new(MobilePanoMainModelRole.VehicleSport, "det_vehicle_sport_13G_3e0ac5c9.op11.FP16.ins", "img",1280,640,14,true),
        new(MobilePanoMainModelRole.Transition, "trans_multi_label_20240517_1a4c6850.FP16.ins", "input_1x3x224x224",224,224,37,false),
        new(MobilePanoMainModelRole.Scene, "cls_pano_scene_220M_0444a68.FP16.ins", "input",448,224,6,false)
    });

    public void Validate(MnnModelDescription description)
    {
        if (!description.Ok || description.Inputs.Length != 1 || description.Inputs[0] is not { } input ||
            input.Name != InputName || input.ScalarType != "float32" ||
            !input.Shape.SequenceEqual(new[] { 1,3,InputHeight,InputWidth }))
            throw new InvalidDataException($"Неверный вход модели MAIN {Role}.");
        var expected = new Dictionary<string, int[]>(StringComparer.Ordinal);
        if (IsDetector)
        {
            for (int i = 0, stride = 8; i < 3; i++, stride *= 2)
            {
                expected.Add($"cls_{i}", [1,ClassCount,InputHeight / stride,InputWidth / stride]);
                expected.Add($"det_{i}", [1,4,InputHeight / stride,InputWidth / stride]);
                expected.Add($"obj_{i}", [1,1,InputHeight / stride,InputWidth / stride]);
            }
        }
        else expected.Add(Role == MobilePanoMainModelRole.Scene ? "output" : "output_1x37",
            Role == MobilePanoMainModelRole.Scene ? [1,ClassCount] : [1,ClassCount,1,1]);
        if (description.Outputs.Length != expected.Count || description.Outputs.Any(t => t.ScalarType != "float32" ||
            !expected.TryGetValue(t.Name, out int[]? shape) || !t.Shape.SequenceEqual(shape)) ||
            description.Outputs.Select(t => t.Name).Distinct(StringComparer.Ordinal).Count() != expected.Count)
            throw new InvalidDataException($"Неверные выходы модели MAIN {Role}.");
    }
}

/// <summary>Raw inference only. Callers must supply the ORIGINAL model-specific
/// prepared NCHW tensor. Does not guess RGB normalization, labels, NMS or sections.</summary>
public sealed class MobilePanoMainModelRunner : IDisposable
{
    private readonly MnnModel _model;
    private bool _disposed;
    public MobilePanoMainModelContract Contract { get; }

    public MobilePanoMainModelRunner(MobilePanoMainModelContract contract, string modelDirectory,
        int threadCount = 1, MnnExecutionOptions? execution = null)
    {
        Contract = contract ?? throw new ArgumentNullException(nameof(contract));
        string path = Path.Combine(Path.GetFullPath(modelDirectory), contract.FileName);
        _model = MnnModel.LoadInsta360Model(path, threadCount, execution);
        try { contract.Validate(_model.Description); }
        catch { _model.Dispose(); throw; }
    }

    /// <summary>Shared MAIN detector preparation only. Scene/transition have
    /// different spatial preparation and must not pass through this entry point.</summary>
    public IReadOnlyDictionary<string, float[]> RunDetectorRgb24(ReadOnlySpan<byte> rgb24)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!Contract.IsDetector) throw new InvalidOperationException("This entry point requires a MAIN detector.");
        return RunPreparedTensor(MobilePanoMainTensorPreprocessor.FromRgb24(rgb24, Contract.InputWidth, Contract.InputHeight));
    }

    public IReadOnlyDictionary<string, float[]> RunPreparedTensor(ReadOnlySpan<float> nchw)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (nchw.Length != checked(3 * Contract.InputWidth * Contract.InputHeight))
            throw new ArgumentException("Неполный NCHW-вход MAIN.", nameof(nchw));
        foreach (float value in nchw) if (!float.IsFinite(value)) throw new ArgumentException("Нефинитный вход MAIN.", nameof(nchw));
        _model.SetInput(nchw, Contract.InputName);
        _model.Run();
        return _model.Description.Outputs.ToDictionary(t => t.Name, t => _model.GetOutput(t.Name), StringComparer.Ordinal);
    }

    public void Dispose() { if (!_disposed) { _disposed = true; _model.Dispose(); } }
}
