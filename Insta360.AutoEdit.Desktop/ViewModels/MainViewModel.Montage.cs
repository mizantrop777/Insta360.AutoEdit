using Insta360.AutoEdit.MobileCompat.Templates;
using Avalonia.Threading;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.Desktop.ViewModels;

public sealed partial class MainViewModel
{
    private string? _renderedMontagePath;
    private string? _montageAnalysisRevision;
    private MobileMeisheTemplatePlan? _activeTemplate;
    private MobileAutoFrameTimeline? _activeMontage;
    private Insta360MediaBundle? _montageSource;
    private StitchCalibrationSelection? _montageCalibration;
    public string TemplateResourceNotice=>string.Join(" · ",_activeTemplate?.ResourceNotices??[]);
    public bool HasTemplateResourceNotice=>!string.IsNullOrEmpty(TemplateResourceNotice);
    public bool HasRenderedMontage=>_renderedMontagePath is not null;
    

    private async Task RenderMontageWithMusicAsync(MobileAutoFrameTimeline timeline,Insta360MediaBundle bundle,
        StitchCalibrationSelection calibration,string output,int width,int height,MediaSdkOptions options,
        bool exporting,CancellationToken cancellationToken,MobileMeisheTemplatePlan? template=null)
    {
        if(template is not null)
        {
            EnsureTemplateServices();
            var item=await _templateCache!.LoadServerDataAsync(template.TemplateId,cancellationToken)??throw new InvalidDataException("Описание шаблона недоступно.");
            var resources=await _templateDownloader!.DownloadAsync(item,cancellationToken:cancellationToken);
            if(resources?.IsUsable!=true)throw new InvalidDataException($"Ресурсы шаблона не прошли проверку ({resources?.Status}).");
            template=template.WithProtectedLicenses();
        }
        if(timeline.Movie.MusicLoopTimes!=1)throw new NotSupportedException("Повтор музыкального интервала ещё не перенесён.");
        string video=Path.Combine(ApplicationStoragePaths.Work,"montage-render",Guid.NewGuid().ToString("N")+".mp4");
        Directory.CreateDirectory(Path.GetDirectoryName(video)!);
        try
        {
            Stage=exporting?"Рендер видео":"Подготовка видеопредпросмотра";
            var progress=new Progress<MobileAutoFrameRenderProgress>(value=>
            {
                if(cancellationToken.IsCancellationRequested)return;
                double percent=95d*value.CompletedFrames/value.TotalFrames;
                if(exporting)Progress=percent;else SynthesisProgress=percent;
                Status=value.ClipIndex<0?$"Вступление · кадр {value.CompletedFrames} из {value.TotalFrames}":$"Сцена {value.ClipIndex+1} из {timeline.Clips.Count} · кадр {value.CompletedFrames} из {value.TotalFrames}";
            });
            Func<string,int,int,int,long,IVideoFrameWriter>? writerFactory=null;
            if(template is not null)
            {
                var sdk=BundledMeisheRuntime.FromApplicationDirectory(AppContext.BaseDirectory);
                writerFactory=(path,w,h,fps,bps)=>new MeisheFilterStreamWriter(
                    Path.Combine(AppContext.BaseDirectory,"runtime","meishe","studio-exporter-service.exe"),
                    new(template.Effects.Any(e=>e.Caption is not null)?3:2,sdk.LibraryPath,sdk.LicensePath,
                        Path.Combine(ApplicationStoragePaths.Work,"meishe",Guid.NewGuid().ToString("N")),path,w,h,fps,
                        checked((int)Math.Ceiling(template.DurationSeconds(timeline)*fps)),bps,template.Effects,template.Transitions),cancellationToken);
            }
            await MobileAutoFrameVideoRenderer.RenderVideoOnlyAsync(timeline,bundle,calibration,video,width,height,options,progress,cancellationToken,writerFactory,template?.Transitions,template?.StartVideo,bitRate:exporting?ExportVideoBitrate:null,colorPlus:exporting&&ExportColorPlus,highQuality:exporting,previewPanoramaWidth:exporting?1280:3840);
            Stage="Подготовка звука";
            if(MobileMontageSoundtracks.Read(timeline.Movie) is {} soundtrack)
                await NativeAudioMux.AddSelectedMusicAsync(video,soundtrack.Path,output,soundtrack.SourceDurationSeconds,soundtrack.StartSeconds,
                    timeline.DurationSeconds,soundtrack.Gain,template?.StartVideo?.Path,template?.StartVideo?.DurationSeconds??0,template?.StartVideo?.Volume??1,cancellationToken);
            else if(template?.StartVideo is {} intro)
                await NativeAudioMux.AddIntroAndMusicAsync(video,intro.Path,timeline.Movie.MusicPath,output,
                    intro.DurationSeconds,timeline.Movie.MusicStartSeconds,timeline.DurationSeconds,intro.Volume,.7f,cancellationToken);
            else
                await NativeAudioMux.AddMusicAsync(video,timeline.Movie.MusicPath,output,
                    timeline.Movie.MusicStartSeconds,timeline.DurationSeconds,.7f,cancellationToken);
            if(exporting)Progress=100;else SynthesisProgress=100;
        }
        finally{if(File.Exists(video))File.Delete(video);}
    }

    private async Task<bool> TryResumeMontageAsync(MediaItemViewModel selected,CancellationToken token)
    {
        string folder=Path.Combine(ApplicationStoragePaths.Cache,"montage-preview",selected.Bundle!.CacheDirectoryName);
        var cached=await DesktopMontagePreviewCache.TryLoadAsync(folder,selected.Bundle,selected.CalibrationState.Selection,MusicPath,token,CurrentAnalysisRevision);
        if(cached is null)return false;
        using(var media=NativeMediaFile.Open(cached.PreviewPath))
        {
            if(media.Info.Width<720||media.Info.Height<1280)
            {
                WorkspaceStage=AutoEditWorkspaceStage.Synthesizing;SynthesisProgress=0;
                Stage="Улучшение предпросмотра";
                Status="Подготовка HD-предпросмотра из оригиналов без повторного AI-анализа.";
                await PrepareMontagePreviewAsync(selected,cached.Timeline,MediaSdkOptions.Discover(),token,cached.Template,cached.AnalysisRevision);
                return true;
            }
        }
        await ShowGeneratedMontageAsync(selected,cached.Timeline,cached.PreviewPath,token,cached.Template,cached.AnalysisRevision);return true;
    }

    public bool CanRebuildAutoEdit=>CanChooseMusic&&HasRenderedMontage&&IsEditorStage&&_mainFrontend is not null&&
        _montageSource is not null&&Media.Any(m=>m.Bundle?.RecordingKey==_montageSource.RecordingKey);
    public async Task RebuildAutoEditAsync()
    {
        if(!CanRebuildAutoEdit)return;
        SelectedMedia=Media.First(m=>m.Bundle?.RecordingKey==_montageSource!.RecordingKey);
        // Retain the completed movie until its replacement has rendered and committed.
        await AnalyzeMainInputAsync(ignoreCompletedMontage:true);
    }

    private async Task PrepareMontagePreviewAsync(MediaItemViewModel selected,MobileAutoFrameTimeline timeline,
        MediaSdkOptions options,CancellationToken cancellationToken,MobileMeisheTemplatePlan? template=null,string? analysisRevision=null)
    {
        string folder=Path.Combine(ApplicationStoragePaths.Cache,"montage-preview",selected.Bundle!.CacheDirectoryName);
        Directory.CreateDirectory(folder);string output=Path.Combine(folder,Guid.NewGuid().ToString("N")+".mp4");
        bool committed=false;
        try
        {
            await RenderMontageWithMusicAsync(timeline,selected.Bundle,selected.CalibrationState.Selection,
                output,720,1280,options,false,cancellationToken,template);
            await DesktopMontagePreviewCache.SaveAsync(folder,selected.Bundle,selected.CalibrationState.Selection,timeline,output,cancellationToken,template,analysisRevision);
            committed=true;
            await ShowGeneratedMontageAsync(selected,timeline,output,cancellationToken,template,analysisRevision);
        }
        finally{if(!committed&&File.Exists(output))File.Delete(output);}
    }

    private async Task ShowGeneratedMontageAsync(MediaItemViewModel selected,MobileAutoFrameTimeline timeline,string path,
        CancellationToken cancellationToken,MobileMeisheTemplatePlan? template=null,string? analysisRevision=null)
    {
        if(_probeService is null)throw new InvalidOperationException("Media probe is unavailable.");
        var generated=await _probeService.ProbeAsync(path,cancellationToken);
        _activeTemplate=template;
        _montageAnalysisRevision=analysisRevision;
        RaisePropertyChanged(nameof(TemplateResourceNotice));RaisePropertyChanged(nameof(HasTemplateResourceNotice));
        _activeMontage=timeline;_montageSource=selected.Bundle;_montageCalibration=selected.CalibrationState.Selection;
        _renderedMontagePath=path;_planSources=[generated];
        double introDuration=template?.StartVideo?.DurationSeconds??0;
        var clips=timeline.Clips.Select(c=>new EditClip(0,path,TimeSpan.FromSeconds(introDuration+c.TimelineStartSeconds),
            TimeSpan.FromSeconds(c.DurationSeconds),0,TimeSpan.FromSeconds(introDuration+c.TimelineStartSeconds))).ToList();
        if(introDuration>0)clips.Insert(0,new EditClip(0,path,TimeSpan.Zero,TimeSpan.FromSeconds(introDuration),0,TimeSpan.Zero));
        _plan=new EditPlan(clips.ToArray(),TimeSpan.FromSeconds(timeline.DurationSeconds+introDuration),[]);
        PopulatePlanClips();SelectedAspect="9:16";MusicPath=timeline.Movie.MusicPath;KeepOriginalAudio=false;WorkspaceStage=AutoEditWorkspaceStage.Editor;
        RaisePropertyChanged(nameof(HasRenderedMontage));RaisePropertyChanged(nameof(SoundtrackCaption));RaisePlanState();
        Stage="Предпросмотр монтажа";
        Status=template is null?"Видео с музыкой готово к просмотру.":$"Видео с музыкой и шаблоном «{template.Name}» готово к просмотру.";
        TemplateStatus=template is null?"Шаблон не применён":$"Применён «{template.Name}»";
        await ShowClipAsync(PlanClips[0]);
        _=LoadTemplatesAsync();
    }

    private async Task ExportMontageAsync()
    {
        if(_activeMontage is null||_montageSource is null||_montageCalibration is null)return;
        string destination=Path.GetFullPath(OutputPath);
        if(!string.Equals(Path.GetExtension(destination),".mp4",StringComparison.OrdinalIgnoreCase))
        {Status="Выберите имя выходного файла с расширением .mp4";return;}
        if(_montageSource.AllPaths.Append(_activeMontage.Movie.MusicPath).Append(_renderedMontagePath!).Any(p=>string.Equals(Path.GetFullPath(p),destination,StringComparison.OrdinalIgnoreCase)))
        {Status="Выходной файл должен отличаться от исходных видео и музыки";return;}
        BeginExportOperation();
        try
        {
            int width=ExportWidth;
            int height=ExportHeight;
            var options=MediaSdkOptions.Discover() with{FrameWorkspaceDirectory=Path.Combine(ApplicationStoragePaths.Work,"export")};
            await RenderMontageWithMusicAsync(_activeMontage,_montageSource,_montageCalibration,OutputPath,width,height,options,true,_operation!.Token,_activeTemplate);
            Stage="Экспорт завершён";Status=$"Видео сохранено: {OutputPath}";
        }
        catch(OperationCanceledException){Stage="Экспорт отменён";Status="Экспорт отменён";}
        catch(Exception error){Stage="Ошибка экспорта";Status=error.Message;}
        finally{EndOperation();WorkspaceStage=AutoEditWorkspaceStage.Editor;}
    }
}
