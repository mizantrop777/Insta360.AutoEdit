using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.Desktop.ViewModels;
public sealed partial class MainViewModel
{
    public bool CanChooseMusic=>!IsBusy&&!IsTemplateDownloading&&!IsMusicTrackDownloading;
    public bool CanRebuildMusicMirror=>CanChooseMusic&&IsMusicMirrorMissing&&_mainFrontend is not null&&_montageSource is not null;
    public bool HasMusicMirror=>_activeMontage?.Movie.Raw.TryProperty("desktop_pre_music_mirror",out _) == true;
    public bool CanReeditMusic=>CanChooseMusic&&HasRenderedMontage&&HasMusicMirror;
    public bool IsMusicMirrorMissing=>HasRenderedMontage&&!HasMusicMirror;
    public bool CanUseTemplateMusic=>CanChooseMusic&&HasRenderedMontage&&_activeTemplate is not null;
    public string SoundtrackCaption=>_activeMontage is null?"Выберите музыку":MobileMontageSoundtracks.Read(_activeMontage.Movie)?.Name??Path.GetFileNameWithoutExtension(_activeMontage.Movie.MusicPath);
    public async Task ChooseMusicAsync(string path)
    {
        if(!CanChooseMusic)return;
        if(!HasRenderedMontage){MusicPath=path;return;}
        await ReplaceMontageMusicAsync(async token=>
        {
            var decoded=await Task.Run(()=>NativeAudioPcm.ReadMono22050(path),token);
            token.ThrowIfCancellationRequested();
            return new MobileMontageSoundtrack(Path.GetFullPath(path),Path.GetFileNameWithoutExtension(path),decoded.Samples.Count/22050d,0,1);
        });
    }
    public async Task UseTemplateMusicAsync()
    {
        if(!CanUseTemplateMusic)return;
        await ReplaceMontageMusicAsync(async token=>
        {
            EnsureTemplateServices();
            var item=await _templateCache!.LoadServerDataAsync(_activeTemplate!.TemplateId,token)??throw new InvalidDataException("Описание шаблона недоступно.");
            var bundle=await _templateDownloader!.TryLoadCachedAsync(item,token)??throw new InvalidDataException("Музыка шаблона недоступна.");
            var timeline=MobileMontageSoundtracks.ApplyTemplate(_activeMontage!,bundle);
            return MobileMontageSoundtracks.Read(timeline.Movie)??throw new InvalidDataException("В шаблоне нет музыки.");
        });
    }
    public async Task RebuildMusicMirrorAsync()
    {
        if(!CanRebuildMusicMirror)return;
        SelectedMedia=Media.FirstOrDefault(m=>m.Bundle?.RecordingKey==_montageSource!.RecordingKey);
        await AnalyzeMainInputAsync(ignoreCompletedMontage:true);
    }
    public async Task ReeditCurrentMusicAsync()
    {
        if(!CanReeditMusic||_activeMontage is null||_montageSource is null)return;
        var previous=_activeMontage;var template=_activeTemplate;
        var selected=Media.FirstOrDefault(m=>m.Bundle?.RecordingKey==_montageSource.RecordingKey)
            ??throw new InvalidOperationException("Исходная запись недоступна.");
        StopPreview();BeginOperation();var operation=_operation!;
        WorkspaceStage=AutoEditWorkspaceStage.Analyzing;SetAnalysisStep(0);AnalysisProgress=0;
        try
        {
            Stage="Подготовка музыки";Status="Подготовка звука для анализа ритма…";
            string workspace=Path.Combine(ApplicationStoragePaths.Work,"music-reedit",Guid.NewGuid().ToString("N"));
            var prepared=await Task.Run(()=>MobileAutoFrameMusicPreparation.Prepare(previous.Movie.MusicPath,workspace,cancellationToken:operation.Token),operation.Token);
            Stage="Анализ музыкальных акцентов";
            var features=await Task.Run(()=>MobileAutoFrameMusicAnalysis.PrepareFeatures(prepared.Samples,operation.Token),operation.Token);
            Stage="Анализ ритма музыки";
            var progress=new Progress<float>(value=>
            {
                if(!ReferenceEquals(operation,_operation)||operation.IsCancellationRequested)return;
                AnalysisProgress=value*100;Status=$"Анализ ритма музыки · {(int)(value*100)}%";
            });
            var beats=await Task.Run(()=>
            {
                using var model=new MobileAutoFrameWaveBeatModel(MobileAutoFrameMusicPreparation.ModelPath);
                return MobileAutoFrameWaveBeatSections.Track(prepared.Samples,prepared.SampleRate,model.Infer,
                    progress:value=>((IProgress<float>)progress).Report(value),cancellationToken:operation.Token);
            },operation.Token);
            Stage="Монтаж сцен под музыку";AnalysisProgress=100;
            var movie=await Task.Run(()=>MobileAutoFrameMusicReediting.Apply(previous.Movie,prepared,features,beats,cancellationToken:operation.Token),operation.Token);
            var timeline=MobileAutoFrameTimeline.CreateFinal(movie);
            template=template?.Reapply(timeline);
            operation.Token.ThrowIfCancellationRequested();WorkspaceStage=AutoEditWorkspaceStage.Synthesizing;SynthesisProgress=0;
            var options=MediaSdkOptions.Discover() with{FrameWorkspaceDirectory=Path.Combine(workspace,"frames")};
            await PrepareMontagePreviewAsync(selected,timeline,options,operation.Token,template,_montageAnalysisRevision);
            Stage="Монтаж готов";Status="Сцены смонтированы под ритм выбранной музыки";
        }
        catch(OperationCanceledException){Status="Монтаж под музыку отменён";}
        catch(Exception error){Status=error.Message;}
        finally{EndOperation();WorkspaceStage=AutoEditWorkspaceStage.Editor;RaisePlanState();}
    }
    private async Task PrepareSoundtrackPreviewAsync(MediaItemViewModel selected,MobileAutoFrameTimeline timeline,
        MobileMontageSoundtrack track,MobileMeisheTemplatePlan? template,CancellationToken token)
    {
        string input=_renderedMontagePath??throw new InvalidOperationException("Готовое видео недоступно.");
        string folder=Path.Combine(ApplicationStoragePaths.Cache,"montage-preview",selected.Bundle!.CacheDirectoryName);
        Directory.CreateDirectory(folder);string output=Path.Combine(folder,Guid.NewGuid().ToString("N")+".mp4");bool committed=false;
        try
        {
            Stage="Замена звуковой дорожки";Status="Подготовка музыки и копирование готового видео…";
            await NativeAudioMux.AddSelectedMusicAsync(input,track.Path,output,track.SourceDurationSeconds,track.StartSeconds,timeline.DurationSeconds,track.Gain,
                template?.StartVideo?.Path,template?.StartVideo?.DurationSeconds??0,template?.StartVideo?.Volume??1,token);
            await DesktopMontagePreviewCache.SaveAsync(folder,selected.Bundle,selected.CalibrationState.Selection,timeline,output,token,template,_montageAnalysisRevision);
            committed=true;SynthesisProgress=100;
            await ShowGeneratedMontageAsync(selected,timeline,output,token,template,_montageAnalysisRevision);
        }
        finally{if(!committed&&File.Exists(output))File.Delete(output);}
    }
    private async Task ReplaceMontageMusicAsync(Func<CancellationToken,Task<MobileMontageSoundtrack>> prepare)
    {
        if(_activeMontage is null||_montageSource is null)return;
        var selected=Media.FirstOrDefault(m=>m.Bundle?.RecordingKey==_montageSource.RecordingKey)??throw new InvalidOperationException("Исходная запись недоступна.");
        var previousTimeline=_activeMontage;var previousTemplate=_activeTemplate;string previousMusic=MusicPath;
        StopPreview();BeginOperation();WorkspaceStage=AutoEditWorkspaceStage.Synthesizing;SynthesisProgress=0;
        try
        {
            Stage="Подготовка музыки";Status="Подготовка новой звуковой дорожки…";
            var track=await prepare(_operation!.Token);
            var timeline=MobileMontageSoundtracks.Apply(previousTimeline,track);
            await PrepareSoundtrackPreviewAsync(selected,timeline,track,previousTemplate,_operation.Token);
            Status=$"Музыка применена: {track.Name}";
        }
        catch(OperationCanceledException){Status="Замена музыки отменена";MusicPath=previousMusic;}
        catch(Exception error){Status=error.Message;MusicPath=previousMusic;}
        finally{EndOperation();WorkspaceStage=AutoEditWorkspaceStage.Editor;RaisePropertyChanged(nameof(SoundtrackCaption));}
    }
}
