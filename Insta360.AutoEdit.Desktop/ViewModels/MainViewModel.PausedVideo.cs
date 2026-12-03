namespace Insta360.AutoEdit.Desktop.ViewModels;

public sealed partial class MainViewModel
{
    private bool _showPausedVideoPoster;
    private bool _pausedVideoPosterRequested;
    private long _videoPosterGeneration;

    private void ClearPausedVideoPoster()
    {
        _pausedVideoPosterRequested=false;
        Interlocked.Increment(ref _videoPosterGeneration);
        if(!_showPausedVideoPoster)return;
        _showPausedVideoPoster=false;
        RaisePropertyChanged(nameof(IsVideoSurfaceVisible));RaisePropertyChanged(nameof(IsPreviewPosterVisible));
    }

    private async Task CapturePausedVideoPosterAsync(double sourceSeconds)
    {
        if (_source360Video) return;
        string? path=_videoPlayback.Path;
        if(path is null)return;
        _pausedVideoPosterRequested=true;
        long generation=Interlocked.Increment(ref _videoPosterGeneration);
        try
        {
            var bitmap=await _previewFrames.ReadVideoPosterAsync(path,TimeSpan.FromSeconds(sourceSeconds));
            if(generation!=Volatile.Read(ref _videoPosterGeneration)||!string.Equals(path,_videoPlayback.Path,StringComparison.OrdinalIgnoreCase))
            {bitmap.Dispose();return;}
            PreviewImage=bitmap;_showPausedVideoPoster=true;
            RaisePropertyChanged(nameof(IsVideoSurfaceVisible));RaisePropertyChanged(nameof(IsPreviewPosterVisible));
        }
        catch(Exception error)
        {
            // Keep the paused native surface available if poster decoding fails.
            if(generation==Volatile.Read(ref _videoPosterGeneration))
                Status=$"Кадр на паузе недоступен: {error.Message}";
        }
    }
}
