namespace Insta360.AutoEdit.Desktop.ViewModels;
public sealed partial class MainViewModel
{
    private string _exportResolution="1080 × 1920";
    private bool _automaticExportBitrate=true;
    private bool _exportColorPlus;
    public bool ExportColorPlus {get=>_exportColorPlus;set=>SetProperty(ref _exportColorPlus,value);}
    private double _exportBitrateMbps=25;
    public IReadOnlyList<string> ExportResolutionOptions {get;}=["720 × 1280","1080 × 1920","1440 × 2560"];
    public string ExportResolution
    {
        get=>_exportResolution;
        set{if(!ExportResolutionOptions.Contains(value))return;if(SetProperty(ref _exportResolution,value))RaiseExportSettings();}
    }
    public bool AutomaticExportBitrate
    {
        get=>_automaticExportBitrate;
        set{if(SetProperty(ref _automaticExportBitrate,value))RaiseExportSettings();}
    }
    public double ExportBitrateMbps
    {
        get=>_exportBitrateMbps;
        set{if(!double.IsFinite(value))return;if(SetProperty(ref _exportBitrateMbps,Math.Clamp(value,1,150)))RaiseExportSettings();}
    }
    public int ExportWidth=>ExportResolution.StartsWith("720",StringComparison.Ordinal)?720:ExportResolution.StartsWith("1440",StringComparison.Ordinal)?1440:1080;
    public int ExportHeight=>ExportWidth==720?1280:ExportWidth==1440?2560:1920;
    public long? ExportVideoBitrate=>AutomaticExportBitrate?null:checked((long)Math.Round(ExportBitrateMbps*1000000));
    public string ExportBitrateCaption=>AutomaticExportBitrate?$"Авто · {Math.Max(2000000,(long)ExportWidth*ExportHeight*6)/1000000d:0.#} Мбит/с":$"{ExportBitrateMbps:0.#} Мбит/с";
    public string ExportEstimatedSize=>"Примерный размер: "+(((ExportVideoBitrate??Math.Max(2000000,(long)ExportWidth*ExportHeight*6))+192000)*PlanDurationSeconds/8/1024/1024).ToString("0.#")+" МБ";
    private void RaiseExportSettings(){RaisePropertyChanged(nameof(ExportBitrateCaption));RaisePropertyChanged(nameof(ExportEstimatedSize));}
}
