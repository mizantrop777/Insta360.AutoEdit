using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Insta360.AutoEdit.Desktop.ViewModels;
namespace Insta360.AutoEdit.Desktop;
public sealed partial class ExportWindow:Window
{
    private MainViewModel? _viewModel;
    private bool _exportRunning;
    public ExportWindow(){InitializeComponent();}
    public ExportWindow(MainViewModel viewModel):this(){_viewModel=viewModel;DataContext=viewModel;}
    private async void ChooseOutput_OnClick(object? sender,RoutedEventArgs args)
    {
        if(_viewModel is null||_exportRunning)return;
        var files=await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title="Сохранить готовое видео",SuggestedFileName=Path.GetFileName(_viewModel.OutputPath),DefaultExtension="mp4",
            FileTypeChoices=[new FilePickerFileType("Видео MP4"){Patterns=["*.mp4"]}]
        });
        if(files?.TryGetLocalPath() is {} path)_viewModel.OutputPath=path;
    }
    private async void StartExport_OnClick(object? sender,RoutedEventArgs args)=>await StartExportAsync();
    public async Task StartExportAsync()
    {
        if(_viewModel is null||_exportRunning||!_viewModel.CanRender)return;
        _exportRunning=true;SettingsPanel.IsVisible=false;ProgressPanel.IsVisible=true;StartExportButton.IsVisible=false;CancelExportButton.Content="Отменить экспорт";
        try
        {
            await _viewModel.RenderAsync();
            bool complete=_viewModel.Status.StartsWith("Видео сохранено:",StringComparison.Ordinal);
            CompletedPanel.IsVisible=complete;SettingsPanel.IsVisible=!complete;
            if(!complete){ErrorText.Text=_viewModel.Status;ErrorText.IsVisible=true;}
            StartExportButton.IsVisible=!complete;CancelExportButton.Content=complete?"Готово":"Закрыть";
        }
        catch(Exception e){SettingsPanel.IsVisible=true;ErrorText.Text=e.Message;ErrorText.IsVisible=true;StartExportButton.IsVisible=true;CancelExportButton.Content="Закрыть";}
        finally{_exportRunning=false;ProgressPanel.IsVisible=false;}
    }
    private void Cancel_OnClick(object? sender,RoutedEventArgs args){if(_exportRunning)_viewModel?.Cancel();else Close();}
    private void ExportWindow_OnClosing(object? sender,WindowClosingEventArgs args){if(_exportRunning){args.Cancel=true;_viewModel?.Cancel();}}
}
