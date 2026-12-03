using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Selection;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Insta360.AutoEdit.Desktop.ViewModels;

namespace Insta360.AutoEdit.Desktop;

public sealed partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();
    private bool _isRotatingSphere;
    private Point _lastPointerPosition;

    private async void MusicLibrary_OnClick(object? sender,Avalonia.Interactivity.RoutedEventArgs e)
    { if(DataContext is MainViewModel vm)await vm.ToggleMusicLibraryAsync(); }
    private void CancelMusicLibrary_OnClick(object? sender,Avalonia.Interactivity.RoutedEventArgs e)
    { if(DataContext is MainViewModel vm)vm.CancelMusicLibraryDownload(); }
    private async void ApplyMusicLibrary_OnClick(object? sender,Avalonia.Interactivity.RoutedEventArgs e)
    { if(DataContext is MainViewModel vm&&sender is Avalonia.Controls.Button {Tag:MusicLibraryTrackViewModel choice})await vm.ApplyMusicLibraryTrackAsync(choice); }
    private async void AuditionMusicLibrary_OnClick(object? sender,Avalonia.Interactivity.RoutedEventArgs e)
    { if(DataContext is MainViewModel vm&&sender is Avalonia.Controls.Button {Tag:MusicLibraryTrackViewModel choice})await vm.AuditionMusicLibraryTrackAsync(choice); }
    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
    }

    private async void ChooseFolder_OnClick(object? sender, RoutedEventArgs eventArgs) =>
        await ExecuteUiActionAsync(async () =>
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "Папка с видео", AllowMultiple = false
            });
            string? path = folders.FirstOrDefault()?.TryGetLocalPath();
            if (path is not null) await _viewModel.OpenFolderAsync(path);
        });

    private async void Thumbnail_OnClick(object? sender, RoutedEventArgs eventArgs) =>
        await ExecuteUiActionAsync(async () =>
        {
            if (sender is Button { DataContext: MediaItemViewModel item })
            {
                _viewModel.SelectedMedia = item;
                await _viewModel.OpenSelectedRecordingAsync();
            }
        });

    private async void RemoveVideo_OnClick(object? sender, RoutedEventArgs eventArgs) =>
        await ExecuteUiActionAsync(() => _viewModel.RemoveMediaAsync(_viewModel.SelectedMedia));

    private async void ChooseMusic_OnClick(object? sender, RoutedEventArgs eventArgs)
    {
        await ExecuteUiActionAsync(async () =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Выбрать музыку",
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new FilePickerFileType("Аудио")
                    {
                        Patterns = ["*.mp3", "*.m4a", "*.aac", "*.wav", "*.flac", "*.ogg"]
                    }
                ]
            });
            if (files.Count > 0)
            {
                await _viewModel.ChooseMusicAsync(files[0].Path.LocalPath);
            }
        });
    }

    private async void ChooseOutput_OnClick(object? sender, RoutedEventArgs eventArgs)
    {
        await ExecuteUiActionAsync(async () =>
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Сохранить готовое видео",
                SuggestedFileName = $"AutoEdit-{DateTime.Now:yyyyMMdd-HHmm}.mp4",
                DefaultExtension = "mp4",
                FileTypeChoices = [new FilePickerFileType("Видео MP4") { Patterns = ["*.mp4"] }]
            });
            if (file is not null)
            {
                _viewModel.OutputPath = file.Path.LocalPath;
            }
        });
    }

    private async void Analyze_OnClick(object? sender, RoutedEventArgs eventArgs) =>
        await ExecuteUiActionAsync(_viewModel.AnalyzeAsync);

    private async void OpenRecording_OnClick(object? sender, RoutedEventArgs eventArgs) =>
        await ExecuteUiActionAsync(_viewModel.OpenSelectedRecordingAsync);

    private async void PreviewSeek_OnValueChanged(object? sender, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs eventArgs)
    {
        if (Math.Abs(eventArgs.NewValue - _viewModel.PreviewPositionSeconds) > 0.01)
            await ExecuteUiActionAsync(() => _viewModel.SeekPreviewAsync(eventArgs.NewValue));
    }

    private ExportWindow? _exportWindow;
    private async void Render_OnClick(object? sender, RoutedEventArgs eventArgs) =>
        await ExecuteUiActionAsync(async()=>
        {
            if(!_viewModel.CanRender)return;
            if(_exportWindow is not null){_exportWindow.Activate();return;}
            if(_viewModel.IsPreviewPlaying)await _viewModel.TogglePreviewAsync();
            _viewModel.StopMusicAudition();
            var dialog=new ExportWindow(_viewModel);_exportWindow=dialog;
            try{await dialog.ShowDialog(this);}finally{_exportWindow=null;}
        });
    private async void EditorTabs_OnSelectionChanged(object? sender,SelectionChangedEventArgs args)
    {
        if(!ReferenceEquals(args.Source,EditorTabs)||DataContext is not MainViewModel vm)return;
        if(EditorTabs.SelectedIndex==1)
        {
            if(!vm.ShowMusicLibrary)await ExecuteUiActionAsync(vm.ToggleMusicLibraryAsync);
        }
        else vm.StopMusicAudition();
    }

    private void Cancel_OnClick(object? sender, RoutedEventArgs eventArgs) => _viewModel.Cancel();

    private void BackToImport_OnClick(object? sender, RoutedEventArgs eventArgs) => _viewModel.ReturnToImport();

    private async void Preview_OnClick(object? sender, RoutedEventArgs eventArgs) =>
        await ExecuteUiActionAsync(_viewModel.TogglePreviewAsync);

    private void SourceVideo_OnPointerPressed(object? sender, PointerPressedEventArgs eventArgs)
    {
        if (!_viewModel.IsSource360Video || sender is not Control control || !eventArgs.GetCurrentPoint(control).Properties.IsLeftButtonPressed) return;
        _isRotatingSphere = true; _lastPointerPosition = eventArgs.GetPosition(control);
        eventArgs.Pointer.Capture(control); eventArgs.Handled = true;
    }

    private void SourceVideo_OnPointerMoved(object? sender, PointerEventArgs eventArgs)
    {
        if (!_isRotatingSphere || !_viewModel.IsSource360Video || sender is not Control control) return;
        Point current = eventArgs.GetPosition(control);
        _viewModel.RotateSphere(current.X - _lastPointerPosition.X, current.Y - _lastPointerPosition.Y, control.Bounds.Width, control.Bounds.Height);
        _lastPointerPosition = current; eventArgs.Handled = true;
    }

    private void PreviewSurface_OnPointerPressed(object? sender, PointerPressedEventArgs eventArgs)
    {
        if (!_viewModel.CanRotateSphere || !eventArgs.GetCurrentPoint(PreviewSurface).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _isRotatingSphere = true;
        _lastPointerPosition = eventArgs.GetPosition(PreviewSurface);
        eventArgs.Pointer.Capture(PreviewSurface);
        eventArgs.Handled = true;
    }

    private void PreviewSurface_OnPointerMoved(object? sender, PointerEventArgs eventArgs)
    {
        if (!_isRotatingSphere)
        {
            return;
        }

        Point current = eventArgs.GetPosition(PreviewSurface);
        _viewModel.RotateSphere(
            current.X - _lastPointerPosition.X,
            current.Y - _lastPointerPosition.Y,
            PreviewSurface.Bounds.Width,
            PreviewSurface.Bounds.Height);
        _lastPointerPosition = current;
        eventArgs.Handled = true;
    }

    private void PreviewSurface_OnPointerReleased(object? sender, PointerReleasedEventArgs eventArgs)
    {
        StopSphereRotation(eventArgs.Pointer);
        eventArgs.Handled = true;
    }

    private void PreviewSurface_OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs eventArgs) =>
        _isRotatingSphere = false;

    private void PreviewSurface_OnPointerWheelChanged(object? sender, PointerWheelEventArgs eventArgs)
    {
        if (!_viewModel.CanRotateSphere)
        {
            return;
        }

        _viewModel.ZoomSphere(eventArgs.Delta.Y);
        eventArgs.Handled = true;
    }

    private void ResetSphericalView_OnClick(object? sender, RoutedEventArgs eventArgs) =>
        _viewModel.ResetSphericalView();

    private void StopSphereRotation(IPointer pointer)
    {
        if (!_isRotatingSphere)
        {
            return;
        }

        _isRotatingSphere = false;
        pointer.Capture(null);
    }

    private async void ClipList_OnSelectionChanged(object? sender, SelectionChangedEventArgs eventArgs)
    {
        if (ClipList.SelectedItem is ClipItemViewModel clip)
        {
            await ExecuteUiActionAsync(() => _viewModel.SelectClipAsync(clip));
        }
    }

    private async void MoveClipEarlier_OnClick(object? sender, RoutedEventArgs eventArgs) =>
        await ExecuteUiActionAsync(()=>_viewModel.MoveSelectedClipAsync(-1));

    private async void MoveClipLater_OnClick(object? sender, RoutedEventArgs eventArgs) =>
        await ExecuteUiActionAsync(()=>_viewModel.MoveSelectedClipAsync(1));

    private async void RemoveClip_OnClick(object? sender, RoutedEventArgs eventArgs) =>
        await ExecuteUiActionAsync(_viewModel.RemoveSelectedClipAsync);

    private async void EditingStyle_OnClick(object? sender, RoutedEventArgs eventArgs)
    {
        if (sender is Button { Tag: EditingStyleViewModel style })
        {
            await ExecuteUiActionAsync(() => _viewModel.ApplyEditingStyleAsync(style));
        }
    }

    private async void ReloadTemplates_OnClick(object? sender,RoutedEventArgs args)=>
        await ExecuteUiActionAsync(_viewModel.LoadTemplatesAsync);
    private async void TemplateCategory_OnSelectionChanged(object? sender,SelectionChangedEventArgs args)=>
        await ExecuteUiActionAsync(_viewModel.LoadTemplateCategoryAsync);
    private async void RebuildAutoEdit_OnClick(object? sender,RoutedEventArgs args)=>
        await ExecuteUiActionAsync(_viewModel.RebuildAutoEditAsync);
    private async void RebuildMusicMirror_OnClick(object? sender,RoutedEventArgs args)=>
        await ExecuteUiActionAsync(_viewModel.RebuildMusicMirrorAsync);
    private async void ReeditMusic_OnClick(object? sender,RoutedEventArgs args)=>
        await ExecuteUiActionAsync(_viewModel.ReeditCurrentMusicAsync);
    private async void UseTemplateMusic_OnClick(object? sender,RoutedEventArgs args)=>
        await ExecuteUiActionAsync(_viewModel.UseTemplateMusicAsync);

    private async void Template_OnClick(object? sender,RoutedEventArgs args)
    {
        if(sender is Button{Tag:TemplateChoiceViewModel choice})await ExecuteUiActionAsync(()=>_viewModel.DownloadTemplateAsync(choice));
    }

    private async Task ExecuteUiActionAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            DesktopErrorLog.Write("UI action failed", exception);
            _viewModel.ReportUiError(exception);
        }
    }

    private void Window_OnClosing(object? sender, WindowClosingEventArgs eventArgs) => _viewModel.Dispose();
}

