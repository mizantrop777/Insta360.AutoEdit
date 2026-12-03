using Insta360.AutoEdit.ModelRuntime;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Current MNNWaveBeat raw waveform inference. Dynamic input length,
/// channel-major output split and original peak processing; no spectrogram guess.</summary>
public sealed class MobileAutoFrameWaveBeatModel:IDisposable
{
    public const string FileName="wavebeat_5292e734.FP16.ins";
    private readonly MnnModel _model;
    public MobileAutoFrameWaveBeatModel(string path,int threads=4)
    {
        _model=MnnModel.LoadInsta360Model(path,threads);
        if(_model.Description.Inputs.Length!=1||_model.Description.Inputs[0].Name!="input_wavebeats"||_model.Description.Inputs[0].ScalarType!="float32"||_model.Description.Outputs.Length!=1||_model.Description.Outputs[0].Name!="output_wavebeats")
        {_model.Dispose();throw new InvalidDataException("Unexpected WaveBeat model contract.");}
    }
    public MobileAutoFrameWaveBeatSectionEvents Infer(ReadOnlyMemory<float> mono22050)
    {
        if(mono22050.Length==0)throw new ArgumentException("WaveBeat requires a nonempty audio section.",nameof(mono22050));
        _model.ResizeInput(new[]{1,1,1,mono22050.Length},"input_wavebeats");_model.SetInput(mono22050.Span,"input_wavebeats");_model.Run();var probabilities=_model.GetOutput("output_wavebeats");
        if(probabilities.Length<2||probabilities.Length%2!=0||probabilities.Any(v=>!float.IsFinite(v)))throw new InvalidDataException("Invalid WaveBeat model predictions.");
        int half=probabilities.Length/2;
        var down=MobileAutoFrameWaveBeatPeaks.FindBeats(probabilities.AsSpan(half).ToArray(),"downbeat");
        var beats=MobileAutoFrameWaveBeatPeaks.FindBeats(probabilities.AsSpan(0,half).ToArray(),"beat");
        return new(beats.Times,down.Times);
    }
    public void Dispose()=>_model.Dispose();
}
