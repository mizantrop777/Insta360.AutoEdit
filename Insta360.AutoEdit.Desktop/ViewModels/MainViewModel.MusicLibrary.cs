using System.Collections.ObjectModel;
using Avalonia.Threading;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.Desktop.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.MobileCompat.Templates;
namespace Insta360.AutoEdit.Desktop.ViewModels;
public sealed partial class MainViewModel
{
    private readonly HttpClient _musicLibraryHttp=new(){Timeout=TimeSpan.FromSeconds(30)};
    private readonly HttpClient _musicDownloadHttp=new(){Timeout=TimeSpan.FromMinutes(3)};
    private readonly CancellationTokenSource _musicLibraryLifetime=new();
    private CancellationTokenSource? _musicListOperation,_musicDownloadOperation;
    private MusicLibraryRepository? _musicLibraryRepository;
    private VideoPlaybackService? _musicAudition;
    private MusicLibraryTrackViewModel? _auditionTrack;
    private bool _showMusicLibrary,_isMusicLibraryLoading,_isMusicTrackDownloading,_musicLibraryDisposed;
    private string _musicLibraryStatus="Выберите категорию музыки";
    private MusicLibraryCategory? _selectedMusicCategory;
    private readonly List<MusicLibraryTrackViewModel> _categoryMusicTracks=[];
    private string _musicLibrarySearch="";
    private MusicLibraryTrackViewModel? _selectedMusicLibraryTrack;
    public string MusicLibrarySearch {get=>_musicLibrarySearch;set{if(SetProperty(ref _musicLibrarySearch,value))FilterMusicLibrary();}}
    public MusicLibraryTrackViewModel? SelectedMusicLibraryTrack
    {
        get=>_selectedMusicLibraryTrack;
        set{if(SetProperty(ref _selectedMusicLibraryTrack,value))RaisePropertyChanged(nameof(HasMusicLibrarySelection));}
    }
    public bool HasMusicLibrarySelection=>SelectedMusicLibraryTrack is not null;
    public string SoundtrackDisplayName=>SoundtrackCaption.Replace('_',' ');
    private void FilterMusicLibrary()
    {
        var selected=SelectedMusicLibraryTrack;MusicLibraryTracks.Clear();
        foreach(var row in _categoryMusicTracks)if(string.IsNullOrWhiteSpace(MusicLibrarySearch)||row.Name.Contains(MusicLibrarySearch,StringComparison.CurrentCultureIgnoreCase)||row.Details.Contains(MusicLibrarySearch,StringComparison.CurrentCultureIgnoreCase))MusicLibraryTracks.Add(row);
        SelectedMusicLibraryTrack=selected is not null&&MusicLibraryTracks.Contains(selected)?selected:MusicLibraryTracks.FirstOrDefault();
        MusicLibraryStatus=string.IsNullOrWhiteSpace(MusicLibrarySearch)?$"Треков: {MusicLibraryTracks.Count}":$"Найдено: {MusicLibraryTracks.Count}";
    }
    public ObservableCollection<MusicLibraryCategory> MusicCategories {get;}=[];
    public ObservableCollection<MusicLibraryTrackViewModel> MusicLibraryTracks {get;}=[];
    public bool ShowMusicLibrary {get=>_showMusicLibrary;private set=>SetProperty(ref _showMusicLibrary,value);}
    public bool IsMusicLibraryLoading {get=>_isMusicLibraryLoading;private set=>SetProperty(ref _isMusicLibraryLoading,value);}
    public bool IsMusicTrackDownloading
    {
        get=>_isMusicTrackDownloading;
        private set{if(SetProperty(ref _isMusicTrackDownloading,value)){RaisePropertyChanged(nameof(CanChooseMusic));RaisePropertyChanged(nameof(CanReeditMusic));RaisePropertyChanged(nameof(CanUseTemplateMusic));RaisePropertyChanged(nameof(CanRebuildMusicMirror));RefreshMusicLibraryRows();}}
    }
    public string MusicLibraryStatus {get=>_musicLibraryStatus;private set=>SetProperty(ref _musicLibraryStatus,value);}
    public MusicLibraryCategory? SelectedMusicCategory
    {
        get=>_selectedMusicCategory;
        set{if(SetProperty(ref _selectedMusicCategory,value)&&value is not null)_=LoadMusicLibraryTracksAsync(value);}
    }
    private MusicLibraryRepository MusicLibrary=>_musicLibraryRepository??=new(Path.Combine(ApplicationStoragePaths.Root,"music-library"),new MusicLibraryApiClient(_musicLibraryHttp),_musicDownloadHttp);
    public async Task ToggleMusicLibraryAsync()
    {
        ShowMusicLibrary=!ShowMusicLibrary;if(!ShowMusicLibrary){StopMusicAudition();return;}
        if(MusicCategories.Count>0)return;
        IsMusicLibraryLoading=true;MusicLibraryStatus="Загрузка музыкального каталога…";
        try
        {
            var result=await MusicLibrary.CategoriesAsync(_musicLibraryLifetime.Token);
            if(_musicLibraryDisposed)return;
            MusicCategories.Clear();foreach(var category in result.Value.Categories.OrderBy(c=>c.Sort))MusicCategories.Add(category);
            MusicLibraryStatus=result.RefreshError is null?"Выберите категорию":"Нет связи с сервером. Показан сохранённый каталог.";
            SelectedMusicCategory=MusicCategories.FirstOrDefault();
        }
        catch(OperationCanceledException){}
        catch(Exception e){if(!_musicLibraryDisposed)MusicLibraryStatus=e.Message;}
        finally{if(!_musicLibraryDisposed&&_musicListOperation is null)IsMusicLibraryLoading=false;}
    }
    private async Task LoadMusicLibraryTracksAsync(MusicLibraryCategory category)
    {
        _musicListOperation?.Cancel();using var request=CancellationTokenSource.CreateLinkedTokenSource(_musicLibraryLifetime.Token);_musicListOperation=request;
        IsMusicLibraryLoading=true;MusicLibraryStatus="Загрузка списка музыки…";StopMusicAudition();SelectedMusicLibraryTrack=null;_categoryMusicTracks.Clear();MusicLibraryTracks.Clear();
        try
        {
            var result=await MusicLibrary.ItemsAsync(category.Id,request.Token);
            if(_musicLibraryDisposed||request.IsCancellationRequested||!ReferenceEquals(_musicListOperation,request))return;
            _categoryMusicTracks.Clear();foreach(var track in result.Value.Items.OrderBy(i=>i.Sort??int.MaxValue))_categoryMusicTracks.Add(new(track,this));FilterMusicLibrary();
            MusicLibraryStatus=result.RefreshError is null?$"Треков: {MusicLibraryTracks.Count}":"Нет связи с сервером. Показан сохранённый список.";
        }
        catch(OperationCanceledException){}
        catch(Exception e){if(!_musicLibraryDisposed&&ReferenceEquals(_musicListOperation,request))MusicLibraryStatus=e.Message;}
        finally{if(ReferenceEquals(_musicListOperation,request)){_musicListOperation=null;if(!_musicLibraryDisposed)IsMusicLibraryLoading=false;}}
    }
    private async Task<string?> DownloadLibraryTrackAsync(MusicLibraryTrackViewModel choice)
    {
        if(!CanChooseMusic||!HasRenderedMontage||_musicLibraryDisposed)return null;
        using var request=CancellationTokenSource.CreateLinkedTokenSource(_musicLibraryLifetime.Token);_musicDownloadOperation=request;
        IsMusicTrackDownloading=true;MusicLibraryStatus=choice.IsDownloaded?"Проверка музыки…":"Загрузка музыки…";
        try
        {
            var progress=new Progress<double>(value=>{if(!_musicLibraryDisposed&&ReferenceEquals(_musicDownloadOperation,request))MusicLibraryStatus=$"Загрузка «{choice.Name}» · {(int)(value*100)}%";});
            string path=await MusicLibrary.DownloadAsync(choice.Info,progress,request.Token);
            try{await Task.Run(()=>NativeAudioPcm.ReadMono22050(path),request.Token);}
            catch(NativeMediaException){MusicLibrary.InvalidateDownloadedFile(choice.Info);throw;}
            request.Token.ThrowIfCancellationRequested();MusicLibraryStatus="Музыка загружена";return path;
        }
        catch(OperationCanceledException){if(!_musicLibraryDisposed)MusicLibraryStatus="Загрузка отменена";return null;}
        catch(Exception e){if(!_musicLibraryDisposed)MusicLibraryStatus=e.Message;return null;}
        finally{if(ReferenceEquals(_musicDownloadOperation,request))_musicDownloadOperation=null;if(!_musicLibraryDisposed){IsMusicTrackDownloading=false;RefreshMusicLibraryRows();}}
    }
    public async Task ApplyMusicLibraryTrackAsync(MusicLibraryTrackViewModel choice)
    {
        StopMusicAudition();string? path=await DownloadLibraryTrackAsync(choice);if(path is null||_musicLibraryDisposed||!CanChooseMusic||!HasRenderedMontage)return;
        await ReplaceMontageMusicAsync(async token=>
        {
            var pcm=await Task.Run(()=>NativeAudioPcm.ReadMono22050(path),token);
            return new MobileMontageSoundtrack(path,choice.Name,pcm.Samples.Count/22050d,0,1);
        });
        RefreshMusicLibraryRows();
    }
    public async Task AuditionMusicLibraryTrackAsync(MusicLibraryTrackViewModel choice)
    {
        if(ReferenceEquals(_auditionTrack,choice)){StopMusicAudition();return;}
        StopMusicAudition();string? path=await DownloadLibraryTrackAsync(choice);if(path is null||_musicLibraryDisposed||!CanChooseMusic||!HasRenderedMontage)return;
        _videoPlayback.Pause();_videoTimer.Stop();IsPreviewPlaying=false;
        await CapturePausedVideoPosterAsync(PreviewPositionSeconds+_videoSourceOffset);
        try
        {
            if(_musicAudition is null)
            {
                _musicAudition=new VideoPlaybackService("--no-video");
                _musicAudition.PlaybackEnded+=OnMusicAuditionEnded;
                _musicAudition.PlaybackFailed+=OnMusicAuditionFailed;
            }
            _musicAudition.Open(path);_musicAudition.Play();_auditionTrack=choice;choice.IsAuditioning=true;
            MusicLibraryStatus="Прослушивание: "+choice.Name;
        }
        catch(Exception e){StopMusicAudition();MusicLibraryStatus="Не удалось воспроизвести музыку: "+e.Message;}
    }
    private void OnMusicAuditionEnded()=>Dispatcher.UIThread.Post(()=>{if(!_musicLibraryDisposed){StopMusicAudition();MusicLibraryStatus="Прослушивание завершено";}});
    private void OnMusicAuditionFailed()=>Dispatcher.UIThread.Post(()=>{if(!_musicLibraryDisposed){StopMusicAudition();MusicLibraryStatus="Не удалось воспроизвести музыку";}});
    public void CancelMusicLibraryDownload()=>_musicDownloadOperation?.Cancel();
    public void StopMusicAudition(){_musicAudition?.Clear();if(_auditionTrack is not null){_auditionTrack.IsAuditioning=false;MusicLibraryStatus="Прослушивание остановлено";}_auditionTrack=null;}
    internal bool IsLibraryTrackDownloaded(MusicInfo info)=>MusicLibrary.IsDownloaded(info);
    internal bool IsLibraryTrackApplied(MusicInfo info)=>string.Equals(_activeMontage?.Movie.MusicPath,MusicLibrary.LocalPath(info),StringComparison.OrdinalIgnoreCase);
    private void RefreshMusicLibraryRows(){foreach(var row in _categoryMusicTracks)row.Refresh();RaisePropertyChanged(nameof(SoundtrackDisplayName));}
    private void DisposeMusicLibrary()
    {
        _musicLibraryDisposed=true;_musicLibraryLifetime.Cancel();_musicListOperation?.Cancel();_musicDownloadOperation?.Cancel();
        _musicAudition?.Dispose();_musicAudition=null;_musicLibraryHttp.Dispose();_musicDownloadHttp.Dispose();_musicLibraryLifetime.Dispose();
    }
}
public sealed class MusicLibraryTrackViewModel(MusicInfo info,MainViewModel owner):ViewModelBase
{
    public MusicInfo Info=>info;
    public string Name=>MusicLibraryText.Name(info);
    public string Details=>MusicLibraryText.Localize(info.MusicAuthor,"")+" · "+(info.Duration is >0 and <864000?TimeSpan.FromSeconds(info.Duration.Value).ToString(@"m\:ss"):"--:--");
    public bool IsDownloaded=>owner.IsLibraryTrackDownloaded(info);
    public bool IsApplied=>owner.IsLibraryTrackApplied(info);
    public bool CanApply=>owner.CanChooseMusic&&owner.HasRenderedMontage;
    public bool HasAvailability=>IsApplied||IsDownloaded;
    public string Availability=>IsApplied?"Применён":IsDownloaded?"Загружен":"";
    public string ApplyText=>IsApplied?"Применён":IsDownloaded?"Применить":"Загрузить";
    private bool _isAuditioning;
    public bool IsAuditioning {get=>_isAuditioning;set{if(SetProperty(ref _isAuditioning,value))RaisePropertyChanged(nameof(AuditionText));}}
    public string AuditionText=>IsAuditioning?"Остановить":"Прослушать";
    public void Refresh(){RaisePropertyChanged(nameof(IsDownloaded));RaisePropertyChanged(nameof(IsApplied));RaisePropertyChanged(nameof(ApplyText));RaisePropertyChanged(nameof(Availability));RaisePropertyChanged(nameof(HasAvailability));RaisePropertyChanged(nameof(CanApply));}
}
