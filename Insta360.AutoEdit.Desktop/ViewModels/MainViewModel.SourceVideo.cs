using Avalonia.Threading;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.Stitching;

namespace Insta360.AutoEdit.Desktop.ViewModels;

public sealed partial class MainViewModel
{
    private bool _source360Video;
    private bool _sourceViewpointPending;
    private bool _sourceVideoPreparing;
    private CancellationTokenSource? _sourceVideoOperation;
    private int _sourceVideoPreparationProgress;
    public bool IsSourceVideoPreparing => _sourceVideoPreparing;
    public int SourceVideoPreparationProgress => _sourceVideoPreparationProgress;
    public bool IsSource360Video => _source360Video && IsRecordingPreviewStage;
    public string PreviewLoadingText => _sourceVideoPreparing ? "Открытие потокового 360° видео…" : "Подготовка кадра…";

    private async Task OpenSourceVideoAsync(MediaItemViewModel selected, EditClip clip)
    {
        _sourceVideoOperation?.Cancel();
        using var operation = new CancellationTokenSource();
        _sourceVideoOperation = operation;
        _sourceVideoPreparing = true; _sourceVideoPreparationProgress = 0;
        RaisePropertyChanged(nameof(IsSourceVideoPreparing)); RaisePropertyChanged(nameof(SourceVideoPreparationProgress));
        IsPreviewLoading = true;
        RaisePropertyChanged(nameof(PreviewLoadingText));
        try
        {
            double sourceStart = PreviewPositionSeconds;
            var stream = await Services.SdkSourceVideoStream.OpenAsync(selected.Bundle!, selected.CalibrationState.Selection,
                sourceStart, operation.Token);
            if (operation.IsCancellationRequested) { stream.Dispose(); operation.Token.ThrowIfCancellationRequested(); }
            _videoSourceOffset = -sourceStart;
            _source360Video = true; _sourceViewpointPending = true;
            _videoPlayback.OpenStream(stream.Stream, stream);
            RaisePropertyChanged(nameof(VideoPlayer)); RaisePropertyChanged(nameof(HasVideoPreview));
            RaisePropertyChanged(nameof(IsVideoSurfaceVisible)); RaisePropertyChanged(nameof(IsPreviewPosterVisible)); RaisePropertyChanged(nameof(CanRotateSphere)); RaisePropertyChanged(nameof(IsSource360Video));
            await Dispatcher.UIThread.InvokeAsync(_videoPlayback.Play, DispatcherPriority.Background);


            _videoTimer.Start();
            Status = "360° LRV · VLC · без FlowState · оригиналы используются при экспорте";
        }
        catch (OperationCanceledException) when (operation.IsCancellationRequested) { }
        finally
        {
            if (ReferenceEquals(_sourceVideoOperation, operation))
            {
                _sourceVideoOperation = null; _sourceVideoPreparing = false; if (!_source360Video) IsPreviewLoading = false; RaisePropertyChanged(nameof(IsSourceVideoPreparing));
                RaisePropertyChanged(nameof(PreviewLoadingText));
            }
        }
    }
    private async Task RestartSourceVideoAsync()
    {
        if (!IsRecordingPreviewStage || SelectedMedia is not { Bundle: not null } source || SelectedClip is not { } clip) return;
        _sourceVideoOperation?.Cancel();
        _videoPlayback.Clear(); _source360Video = false;
        RaisePropertyChanged(nameof(HasVideoPreview)); RaisePropertyChanged(nameof(IsSource360Video));
        RaisePropertyChanged(nameof(IsVideoSurfaceVisible)); RaisePropertyChanged(nameof(IsPreviewPosterVisible));
        try { await OpenSourceVideoAsync(source, clip.Clip); }
        catch (Exception error) { DesktopErrorLog.Write("Source video preview failed", error); ReportUiError(error); }
    }

}
