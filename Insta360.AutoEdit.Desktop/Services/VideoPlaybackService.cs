using LibVLCSharp.Shared;
namespace Insta360.AutoEdit.Desktop.Services;
/// <summary>Real native video/audio playback; all generated previews are ordinary local media files.</summary>
public sealed class VideoPlaybackService(params string[] engineOptions):IDisposable
{
    private LibVLC? _engine;private Media? _media;
    private StreamMediaInput? _streamInput; private IDisposable? _streamOwner;
    private readonly System.Collections.Concurrent.ConcurrentQueue<string> _diagnostics=new();
    private long _pendingSeekMilliseconds=-1;private int _seekQueued;private bool _disposed;
    public MediaPlayer? Player {get;private set;}
    public string? Path {get;private set;}
    public event Action? PlaybackFailed;
    public event Action? PlaybackEnded;
    public void Open(string path)
    {
        if(!File.Exists(path))throw new FileNotFoundException("Video preview is missing.",path);
        string full=System.IO.Path.GetFullPath(path);
        if(string.Equals(Path,full,StringComparison.OrdinalIgnoreCase))return;
        EnsureEngine();
        ReleaseStream();
        Player!.Stop();Interlocked.Exchange(ref _pendingSeekMilliseconds,-1);var previous=_media;
        _media=new Media(_engine!,new Uri(full));Player.Media=_media;previous?.Dispose();Path=full;
    }
    private void EnsureEngine()
    {
        if(_engine is null)
        {
            LibVLCSharp.Shared.Core.Initialize();_engine=new LibVLC(new[]{"--no-video-title-show","--no-osd","--codec=avcodec"}.Concat(engineOptions).ToArray());
            _engine.Log+=(_,e)=>{if(e.Level==LogLevel.Error){_diagnostics.Enqueue(e.FormattedLog);while(_diagnostics.Count>32)_diagnostics.TryDequeue(out string? discarded);}};
            // The decoder flag must be set on MediaPlayer: it overrides engine media options.
            // Software playback avoids the observed D3D11VA crash on this RDP host.
            Player=new MediaPlayer(_engine){EnableHardwareDecoding=false};Player.EndReached+=OnEnded;Player.EncounteredError+=OnError;Player.Playing+=OnPlaying;Player.TimeChanged+=OnTimeChanged;
        }
    }
    public void OpenStream(Stream stream, IDisposable owner)
    {
        EnsureEngine(); ReleaseStream(); Player!.Stop();
        Interlocked.Exchange(ref _pendingSeekMilliseconds,-1);
        var previous=_media;
        _streamInput=new StreamMediaInput(stream); _streamOwner=owner;
        _media=new Media(_engine!,_streamInput);
        _media.AddOption(":demux=mp4"); _media.AddOption(":network-caching=150");
        Player.Media=_media; previous?.Dispose(); Path="sdk-live-stream";
    }
    private void ReleaseStream()
    {
        _streamOwner?.Dispose(); _streamOwner=null;
        Player?.Stop(); _streamInput?.Dispose(); _streamInput=null;
    }
    // Start only after VideoView has attached the native window handle.
    public void Play()
    {
        if(Player is null||Path is null)throw new InvalidOperationException("No media is loaded.");
        if(Player.State==VLCState.Ended){Player.Stop();Interlocked.Exchange(ref _pendingSeekMilliseconds,0);}
        if(!Player.Play())throw new InvalidOperationException("Native player could not start the preview.");
    }
    public void Pause()=>Player?.SetPause(true);
    public void Seek(double seconds)
    {
        if(Player is null||Path is null||!double.IsFinite(seconds))return;
        long target=checked((long)(Math.Max(0,seconds)*1000));
        Interlocked.Exchange(ref _pendingSeekMilliseconds,target);
        if(Player.State is VLCState.Ended or VLCState.Stopped){Player.Stop();Play();}
        ApplyPendingSeek();
    }
    // Native events may hold libvlc locks. Never call back into libvlc there.
    private void OnPlaying(object? sender,EventArgs args)=>QueuePendingSeek();
    private void OnTimeChanged(object? sender,MediaPlayerTimeChangedEventArgs args)=>QueuePendingSeek();
    private void QueuePendingSeek()
    {
        if(_disposed||Interlocked.Read(ref _pendingSeekMilliseconds)<0||Interlocked.Exchange(ref _seekQueued,1)!=0)return;
        _=Task.Run(()=>{try{ApplyPendingSeek();}finally{Interlocked.Exchange(ref _seekQueued,0);}});
    }
    private void ApplyPendingSeek()
    {
        try
        {
            if(_disposed||Interlocked.Read(ref _pendingSeekMilliseconds)<0||Player is null||!Player.IsSeekable)return;
            long target=Interlocked.Exchange(ref _pendingSeekMilliseconds,-1);
            if(target>=0)Player.Time=target;
        }
        catch(ObjectDisposedException){}
    }
    public void Clear(){ReleaseStream();Player?.Stop();Interlocked.Exchange(ref _pendingSeekMilliseconds,-1);Path=null;}
    private void OnEnded(object? sender,EventArgs args)=>PlaybackEnded?.Invoke();
    private void OnError(object? sender,EventArgs args){DesktopErrorLog.Write("VLC playback failed",new InvalidOperationException(string.Join(Environment.NewLine,_diagnostics)));PlaybackFailed?.Invoke();}
    public void Dispose()
    {
        _disposed=true; ReleaseStream();
        if(Player is not null){Player.EndReached-=OnEnded;Player.EncounteredError-=OnError;Player.Playing-=OnPlaying;Player.TimeChanged-=OnTimeChanged;Player.Stop();Player.Dispose();Player=null;}
        _media?.Dispose();_media=null;_engine?.Dispose();_engine=null;Path=null;
    }
}

