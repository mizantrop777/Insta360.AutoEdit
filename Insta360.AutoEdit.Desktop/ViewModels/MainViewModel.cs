using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia.Media;
using Avalonia.Threading;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.Desktop.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.Stitching;
using Insta360.AutoEdit.MobileCompat.Templates;

namespace Insta360.AutoEdit.Desktop.ViewModels;

public enum AutoEditWorkspaceStage
{
    Import,
    RecordingPreview,
    Analyzing,
    Synthesizing,
    Editor,
    Exporting
}

public sealed partial class MainViewModel : ViewModelBase, IDisposable
{
    private readonly VideoPlaybackService _videoPlayback=new();
    private readonly DispatcherTimer _videoTimer=new(){Interval=TimeSpan.FromMilliseconds(100)};
    private double _videoSourceOffset;
    public LibVLCSharp.Shared.MediaPlayer? VideoPlayer=>_videoPlayback.Player;
    public bool HasVideoPreview=>_videoPlayback.Path is not null;
    // VLC owns a native child window. Hide it during processing so its HWND cannot
    // cover Avalonia's progress and cancellation controls (Windows airspace).
    public bool IsVideoSurfaceVisible=>HasVideoPreview&&!_showPausedVideoPoster&&!IsProcessingStage&&!IsExportingStage;
    public bool IsPreviewPosterVisible=>!IsVideoSurfaceVisible;
    private static readonly string VideoRoot=Path.GetFullPath("K:/video");
    private readonly MediaProbeService? _probeService;
    private readonly AutoEditEngine? _engine;
    private readonly MobileApeiFrontendSession? _apeiFrontend;
    private readonly MobilePanoMainAnalysisService? _mainFrontend;
    private readonly Dictionary<string,MobilePanoMainAnalysisRunResult> _mainResults=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobilePanoCyclingResult> _cyclingResults=new(StringComparer.OrdinalIgnoreCase);
    private readonly MobilePanoCyclingAnalysis? _cyclingFrontend;
    private readonly MobilePanoForwardTrackAnalysis _forwardFrontend=new(Path.Combine(ApplicationStoragePaths.Analysis,"forward"),preferProxy:true);
    private readonly Dictionary<string,MobilePanoFilterPreparationResult> _filterInputs=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobilePanoFilterCategoryRunResult> _filterCategories=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobilePanoFilterInitialPostprocessResult> _filterPostprocess=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobileAutoFrameMontageCandidates> _montageCandidates=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobileAutoFrameFineCoreResult> _fineSelection=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,IReadOnlyList<MobilePanoFilterShot>> _fineShots=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobileAutoFramePreparedMusic> _preparedMusic=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,Insta360.AutoEdit.MobileCompat.AutoFrame.MobileAutoFrameTimeline> _autoFrameTimelines=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobileAutoFrameMusicEditedPlan> _musicEdits=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobileAutoFrameMusicBeatTemplate> _musicTemplates=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobileAutoFrameWaveBeatSectionsResult> _musicBeats=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobileAutoFrameTransitionPlan> _transitionPlans=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobileAutoFrameTransitionConfiguration> _transitionConfiguration=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobileAutoFrameFineCandidates> _fineCandidates=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobileAutoFrameTargetPlanningResult> _montageTargets=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobileAutoFrameMotionPools> _montageMotion=new(StringComparer.OrdinalIgnoreCase);
    private readonly MobilePanoForwardProposalAnalysis _forwardProposalFrontend=new(Path.Combine(ApplicationStoragePaths.Analysis,"forward-proposals"));
    private readonly Dictionary<string,MobilePanoForwardProposalResult> _forwardProposalResults=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,MobilePanoForwardTrackResult> _forwardResults=new(StringComparer.OrdinalIgnoreCase);
    private readonly NativeVideoRenderService _renderer = new();
    private readonly MediaSdkPanoramaProvider _panoramaProvider;
    private readonly PreviewFrameService _previewFrames;
    private readonly Insta360MediaBundleResolver _bundleResolver = new();
    private readonly HashSet<string> _selectedInputPaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, MobileApeiFrontendRunResult> _apeiResults =
        new(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource? _operation;
    private CancellationTokenSource? _previewOperation;
    private CancellationTokenSource? _viewRefreshOperation;
    private CancellationTokenSource? _seekOperation;
    private CancellationTokenSource? _thumbnailOperation;
    private string _videoFolder = string.Empty;
    private EditPlan? _plan;
    private IReadOnlyList<MediaSource> _planSources = [];
    private AutoEditWorkspaceStage _workspaceStage = AutoEditWorkspaceStage.Import;
    private bool _isBusy;
    private bool _isPreviewPlaying;
    private bool _isPreviewLoading;
    private long _previewGeneration;
    private bool _automaticDuration;
    private double _targetSeconds = 60;
    private string _selectedAspect = "16:9";
    private string _selectedPace = "Сбалансированный";
    private string _musicPath = string.Empty;
    private string _outputPath = Path.Combine(ApplicationStoragePaths.Root, "exports", "AutoEdit.mp4");
    private string _status = "Выберите папку с видео";
    private string _stage = "Ожидание";
    private string _aiAnalysisSummary = "ИИ-монтаж панорамных записей";
    private double _progress;
    private double _analysisProgress;
    private double _synthesisProgress;
    private bool _hasSynthesisProgress;
    private bool _keepOriginalAudio = true;
    private bool _preferHardwareEncoding = true;
    private IImage? _previewImage;
    private ClipItemViewModel? _selectedClip;
    private ClipItemViewModel? _displayedClip;
    private bool _populatingClips;
    private MediaItemViewModel? _selectedMedia;
    private StitchCalibrationOptionViewModel? _selectedCalibrationOption;
    private double _previewPositionSeconds;
    private string _previewTime = "00:00 / 00:00";
    private SphericalView _sphericalView = SphericalView.Default;

    public MainViewModel():this(null) { }

    public MainViewModel(MobilePanoMainExecutionProfile? execution)
    {
        PropertyChanged+=(_,e)=>{if(e.PropertyName is nameof(IsBusy) or nameof(IsTemplateDownloading) or nameof(MusicPath) or nameof(HasRenderedMontage))RefreshMusicLibraryRows();};
        _videoTimer.Tick+=(_,_)=>
        {
            if(!HasVideoPreview || VideoPlayer is null)return;
            if(VideoPlayer.State==LibVLCSharp.Shared.VLCState.Ended)PreviewPositionSeconds=PlanDurationSeconds;
            else if(VideoPlayer.Time>=0)PreviewPositionSeconds=Math.Clamp(VideoPlayer.Time/1000d-_videoSourceOffset,0,Math.Max(0,PlanDurationSeconds));
            if (_source360Video && VideoPlayer.Time > 0)
            {
                IsPreviewLoading = false;
                if (_sourceViewpointPending)
                    _sourceViewpointPending = !VideoPlayer.UpdateViewpoint((float)ViewYaw, (float)ViewPitch, (float)ViewRoll, (float)ViewFieldOfView, true);
            }
            IsPreviewPlaying=VideoPlayer.IsPlaying;UpdatePreviewTime();
        };
        _videoPlayback.PlaybackFailed+=()=>Dispatcher.UIThread.Post(()=>{IsPreviewLoading=false;Status="Не удалось воспроизвести видео. Проверьте журнал плеера и формат файла.";});
        _probeService = new MediaProbeService();
        _panoramaProvider = new MediaSdkPanoramaProvider();
        _previewFrames = new PreviewFrameService(_panoramaProvider);
        var analysis = new VideoAnalysisService(_panoramaProvider);
        _engine = new AutoEditEngine(_probeService, analysis, new EditPlanner());

        MobileApeiModelFiles? models = MobileApeiModelLocator.FindStandard(AppContext.BaseDirectory);
        if (models is not null)
        {
            string cacheDirectory = Path.Combine(ApplicationStoragePaths.Cache,"apei");
            _apeiFrontend = new MobileApeiFrontendSession(models, cacheDirectory);
            if (IsResearchFallbackEnabled) _aiAnalysisSummary = $"APEI Standard · {models.ModelVersion}";
        }
        string? mainModels=MobilePanoMainModelLocator.Find(AppContext.BaseDirectory);
        if (mainModels is not null)
        {
            _mainFrontend=new(mainModels,Path.Combine(ApplicationStoragePaths.Analysis,"main"),execution,preferProxy:true,panoHighlightApeiEnabled:true);
            _cyclingFrontend=new(mainModels,execution?.Cpu);
            if (!IsResearchFallbackEnabled) _aiAnalysisSummary="ИИ-анализ готов к запуску";
        }
        _aiAnalysisSummary += IsResearchFallbackEnabled
            ? " · исследовательский монтаж по метрикам"
            : " · анализ, монтаж под музыку и экспорт";
    }

    public ObservableCollection<MediaItemViewModel> Media { get; } = [];
    public ObservableCollection<ClipItemViewModel> PlanClips { get; } = [];
    public ObservableCollection<StitchCalibrationOptionViewModel> CalibrationOptions { get; } = [];
    public IReadOnlyList<string> AspectOptions { get; } = ["16:9", "9:16", "1:1", "Как в исходнике"];
    public IReadOnlyList<string> PaceOptions { get; } = ["Спокойный", "Сбалансированный", "Динамичный"];
    public IReadOnlyList<EditingStyleViewModel> EditingStyles { get; } =
    [
        new("История", "Больше контекста и плавные сцены", "Спокойный"),
        new("Сбалансированный", "Универсальный ритм без резких обрывов", "Сбалансированный"),
        new("Драйв", "Короткие сцены и более быстрый темп", "Динамичный")
    ];

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RaiseCommandState();
            }
        }
    }

    public AutoEditWorkspaceStage WorkspaceStage
    {
        get => _workspaceStage;
        private set
        {
            if (!SetProperty(ref _workspaceStage, value))
            {
                return;
            }

            RaisePropertyChanged(nameof(IsImportStage));
            RaisePropertyChanged(nameof(IsAnalyzingStage));
            RaisePropertyChanged(nameof(IsSynthesizingStage));
            RaisePropertyChanged(nameof(IsProcessingStage));
            RaisePropertyChanged(nameof(IsVideoSurfaceVisible));
            RaisePropertyChanged(nameof(IsPreviewPosterVisible));
            if (value == AutoEditWorkspaceStage.Synthesizing) _hasSynthesisProgress = false;
            RaisePropertyChanged(nameof(ProcessingHint));
            RaisePropertyChanged(nameof(AnalysisStepCaption));
            RaisePropertyChanged(nameof(ProcessingTitle));
            RaisePropertyChanged(nameof(ProcessingCaption));
            RaisePropertyChanged(nameof(ProcessingValue));
            RaisePropertyChanged(nameof(IsProcessingIndeterminate));
            RaisePropertyChanged(nameof(IsSourcePreviewContext));
            RaisePropertyChanged(nameof(IsEditorStage));
            RaisePropertyChanged(nameof(CanRebuildAutoEdit));
            RaisePropertyChanged(nameof(IsRecordingPreviewStage));
            RaisePropertyChanged(nameof(IsPreviewWorkspace));
            RaisePropertyChanged(nameof(WorkspaceTitle));
            RaisePropertyChanged(nameof(IsExportingStage));
            RaisePropertyChanged(nameof(IsExportProgressIndeterminate));
        }
    }

    public bool IsImportStage => WorkspaceStage == AutoEditWorkspaceStage.Import;
    public bool IsRecordingPreviewStage => WorkspaceStage == AutoEditWorkspaceStage.RecordingPreview;
    public bool IsPreviewWorkspace => IsRecordingPreviewStage || IsEditorStage || IsProcessingStage;
    public bool IsSourcePreviewContext => IsRecordingPreviewStage || IsAnalyzingStage;
    public string WorkspaceTitle => IsRecordingPreviewStage ? SelectedMedia?.FileName ?? "Просмотр записи" : "Auto Edit";
    public bool IsAnalyzingStage => WorkspaceStage == AutoEditWorkspaceStage.Analyzing;
    public bool IsSynthesizingStage => WorkspaceStage == AutoEditWorkspaceStage.Synthesizing;
    public bool IsProcessingStage => IsAnalyzingStage || IsSynthesizingStage;
    private int _analysisStep;
    private double? _analysisStepFraction;
    public string AnalysisStepCaption=>_analysisStep>0?$"Анализ · этап {_analysisStep} из 7":"Анализ";
    public string ProcessingHint=>IsAnalyzingStage?"Процент текущего этапа. Этапы занимают разное время.":"Обработка продолжается. Это окно можно оставить открытым.";
    private void SetAnalysisStep(int step,double? fraction=null)
    {
        _analysisStep=step;_analysisStepFraction=fraction.HasValue&&double.IsFinite(fraction.Value)?Math.Clamp(fraction.Value,0,1):null;
        RaisePropertyChanged(nameof(AnalysisStepCaption));RaisePropertyChanged(nameof(ProcessingValue));
        RaisePropertyChanged(nameof(ProcessingCaption));RaisePropertyChanged(nameof(IsProcessingIndeterminate));
    }
    public string ProcessingTitle => IsSynthesizingStage ? "Синтезирование эффектов…" : "Идет анализ…";
    public bool IsProcessingIndeterminate => IsAnalyzingStage ? (_analysisStep>0? !_analysisStepFraction.HasValue||_analysisStepFraction<=0:AnalysisProgress<=0) : IsSynthesizingStage && !_hasSynthesisProgress;
    public double ProcessingValue => IsSynthesizingStage ? SynthesisProgress : _analysisStep>0?(_analysisStepFraction??0)*100:AnalysisProgress;
    public string ProcessingCaption => IsProcessingIndeterminate ? ProcessingTitle : $"{ProcessingTitle} {(int)ProcessingValue}%"+(IsAnalyzingStage?" этапа":string.Empty);
    public double AnalysisProgress
    {
        get => _analysisProgress;
        private set
        {
            if (!SetProperty(ref _analysisProgress, Math.Clamp(value, 0, 100))) return;
            RaisePropertyChanged(nameof(ProcessingValue));
            RaisePropertyChanged(nameof(ProcessingCaption));
            RaisePropertyChanged(nameof(IsProcessingIndeterminate));
        }
    }
    public double SynthesisProgress
    {
        get => _synthesisProgress;
        private set
        {
            SetProperty(ref _synthesisProgress, Math.Clamp(value, 0, 100));
            RaisePropertyChanged(nameof(ProcessingValue));
            if (IsSynthesizingStage)
            {
                _hasSynthesisProgress |= _synthesisProgress>0;
                RaisePropertyChanged(nameof(IsProcessingIndeterminate));
                RaisePropertyChanged(nameof(ProcessingCaption));
            }
        }
    }
    public bool IsEditorStage => WorkspaceStage == AutoEditWorkspaceStage.Editor;
    public bool IsExportingStage => WorkspaceStage == AutoEditWorkspaceStage.Exporting;
    public bool IsResearchFallbackEnabled => _mainFrontend is null &&
        Environment.GetCommandLineArgs().Contains("--research-fallback",StringComparer.Ordinal) &&
        Environment.GetEnvironmentVariable("INSTA360_ENABLE_RESEARCH_FALLBACK") == "1";
    public bool CanAnalyze => !IsBusy && SelectedMedia is not null &&
        ((IsResearchFallbackEnabled && _engine is not null) ||
         (!IsResearchFallbackEnabled && _mainFrontend is not null && SelectedMedia.Bundle is {HasCompleteDualLensOriginal:true}));
    public bool CanOpenRecording => !IsBusy && SelectedMedia is not null;
    public bool CanRender => !IsBusy && !IsTemplateDownloading && _plan is { Clips.Count: > 0 } && (HasRenderedMontage ||
        _plan.Clips.All(clip => clip.SourceIndex >= 0 && clip.SourceIndex < _planSources.Count && FindMedia(clip) is { IsInsta360Bundle: false }));
    public bool IsPreviewLoading
    {
        get => _isPreviewLoading;
        private set => SetProperty(ref _isPreviewLoading, value);
    }
    public string AutoEditDescription => IsResearchFallbackEnabled
        ? "Исследовательский монтаж по метрикам. Это временный алгоритм, не Insta360 Auto Edit."
        : _mainFrontend is not null
            ? "ИИ-анализ, монтаж под музыку, предпросмотр и экспорт видео."
            : "Не найдены модели ИИ. Откройте запись для просмотра и настройки ракурса.";
    public bool HasMedia => Media.Count > 0;
    public bool HasPlan => _plan is { Clips.Count: > 0 };
    public bool CanEditClip => !IsBusy&&!IsTemplateDownloading&&SelectedClip is not null&&
        (HasRenderedMontage?(_activeMontage is not null&&(SelectedGeneratedIndex==-1&&_activeTemplate?.StartVideo is not null||SelectedGeneratedIndex>=0&&_activeMontage.Clips.Count>1)):PlanClips.Count>1);
    private int SelectedGeneratedIndex=>SelectedClip is null?-2:PlanClips.IndexOf(SelectedClip)-(_activeTemplate?.StartVideo is null?0:1);
    public bool CanMoveClipEarlier=>CanEditClip&&(HasRenderedMontage?SelectedGeneratedIndex>0:PlanClips.IndexOf(SelectedClip!)>0);
    public bool CanMoveClipLater=>CanEditClip&&(HasRenderedMontage?SelectedGeneratedIndex>=0&&SelectedGeneratedIndex<_activeMontage!.Clips.Count-1:PlanClips.IndexOf(SelectedClip!)<PlanClips.Count-1);

    public string AiAnalysisSummary
    {
        get => _aiAnalysisSummary;
        private set => SetProperty(ref _aiAnalysisSummary, value);
    }

    public bool AutomaticDuration
    {
        get => _automaticDuration;
        set => SetProperty(ref _automaticDuration, value);
    }

    public double TargetSeconds
    {
        get => _targetSeconds;
        set => SetProperty(ref _targetSeconds, Math.Max(5, value));
    }

    public string SelectedAspect
    {
        get => _selectedAspect;
        set => SetProperty(ref _selectedAspect, value);
    }

    public string SelectedPace
    {
        get => _selectedPace;
        set => SetProperty(ref _selectedPace, value);
    }

    public string MusicPath
    {
        get => _musicPath;
        set => SetProperty(ref _musicPath, value);
    }

    public string OutputPath
    {
        get => _outputPath;
        set => SetProperty(ref _outputPath, value);
    }

    public bool KeepOriginalAudio
    {
        get => _keepOriginalAudio;
        set => SetProperty(ref _keepOriginalAudio, value);
    }

    public bool PreferHardwareEncoding
    {
        get => _preferHardwareEncoding;
        set => SetProperty(ref _preferHardwareEncoding, value);
    }

    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public string Stage
    {
        get => _stage;
        private set => SetProperty(ref _stage, value);
    }

    public bool IsExportProgressIndeterminate => IsExportingStage && Progress <= 0;
    public string ExportProgressCaption=>$"{(int)Progress}%";
    public double Progress
    {
        get => _progress;
        private set
        {
            if (SetProperty(ref _progress, value)){RaisePropertyChanged(nameof(ProcessingCaption));RaisePropertyChanged(nameof(ExportProgressCaption));RaisePropertyChanged(nameof(IsExportProgressIndeterminate));}
        }
    }

    public IImage? PreviewImage
    {
        get => _previewImage;
        private set
        {
            IImage? old = _previewImage;
            if (SetProperty(ref _previewImage, value) && !ReferenceEquals(old, value))
            {
                (old as IDisposable)?.Dispose();
                RaisePropertyChanged(nameof(CanRotateSphere));
            }
        }
    }

    public ClipItemViewModel? SelectedClip
    {
        get => _selectedClip;
        set
        {
            if (SetProperty(ref _selectedClip, value))
            {
                RaisePropertyChanged(nameof(CanEditClip));RaisePropertyChanged(nameof(CanMoveClipEarlier));RaisePropertyChanged(nameof(CanMoveClipLater));
                if (value is not null)
                {
                    var media = FindMedia(value.Clip);
                    _sphericalView = (value.Clip.CameraView ?? SphericalView.Default).Normalize();
                    RaiseSphericalViewState();
                    if (media is not null && value.Clip.Calibration is { } calibration)
                        media.CalibrationState = calibration.Source == StitchCalibrationSelectionSource.User
                            ? media.CalibrationState.ApplyUserSelection(calibration.Profile)
                            : media.CalibrationState.UseAutomaticSelection();
                    bool sameMedia = ReferenceEquals(SelectedMedia, media);
                    SelectedMedia = media;
                    if (sameMedia) RefreshCalibrationEditor();
                }
            }
        }
    }

    public MediaItemViewModel? SelectedMedia
    {
        get => _selectedMedia;
        set
        {
            if (SetProperty(ref _selectedMedia, value))
            {
                RefreshCalibrationEditor();
                RaisePropertyChanged(nameof(CanRotateSphere));
                RaisePropertyChanged(nameof(CanOpenRecording));
                RaisePropertyChanged(nameof(CanAnalyze));
                RaisePropertyChanged(nameof(WorkspaceTitle));
            }
        }
    }

    public bool Is360MediaSelected => SelectedMedia?.IsInsta360Bundle == true;
    public bool CanRotateSphere => Is360MediaSelected && (PreviewImage is not null || _source360Video);

    public string CalibrationTitle => SelectedMedia is null
        ? "Калибровка сшивки"
        : $"Калибровка · {SelectedMedia.FileName}";

    public string CalibrationSummary => SelectedMedia?.CalibrationState.Selection.Source switch
    {
        StitchCalibrationSelectionSource.User => "Выбрано вручную",
        StitchCalibrationSelectionSource.AutoDetected => "Определено автоматически",
        _ => "Авто: профиль выбирает MediaSDK"
    };

    public StitchCalibrationOptionViewModel? SelectedCalibrationOption
    {
        get => _selectedCalibrationOption;
        set
        {
            if (!SetProperty(ref _selectedCalibrationOption, value) || value is null || SelectedMedia is null)
            {
                return;
            }

            SelectedMedia.CalibrationState = value.Profile is { } profile
                ? SelectedMedia.CalibrationState.ApplyUserSelection(profile)
                : SelectedMedia.CalibrationState.UseAutomaticSelection();
            RaisePropertyChanged(nameof(CalibrationSummary));
            StitchCalibrationSelection selection = SelectedMedia.CalibrationState.Selection;
            SaveSelectedClipSettings();
            Status = _previewFrames.SupportsCalibration(selection)
                ? value.Profile is null
                    ? "Калибровка защитных линз: авто"
                    : $"Калибровка защитных линз: {value.Name}"
                : "Профиль сохранён. Для его применения нужен официальный MediaSDK backend.";
            if (IsRecordingPreviewStage) _ = RestartSourceVideoAsync();
            else QueueSphericalPreviewReload();
        }
    }

    public double ViewYaw
    {
        get => _sphericalView.YawDegrees;
        set => SetSphericalView(_sphericalView with { YawDegrees = value });
    }

    public double ViewPitch
    {
        get => _sphericalView.PitchDegrees;
        set => SetSphericalView(_sphericalView with { PitchDegrees = value });
    }

    public double ViewRoll
    {
        get => _sphericalView.RollDegrees;
        set => SetSphericalView(_sphericalView with { RollDegrees = value });
    }

    public double ViewFieldOfView
    {
        get => _sphericalView.FieldOfViewDegrees;
        set => SetSphericalView(_sphericalView with { FieldOfViewDegrees = value });
    }

    public string SphericalViewSummary =>
        $"Поворот {ViewYaw:0}°  ·  Наклон {ViewPitch:0}°  ·  FOV {ViewFieldOfView:0}°";

    public bool IsPreviewPlaying
    {
        get => _isPreviewPlaying;
        private set
        {
            if (SetProperty(ref _isPreviewPlaying, value))
            {
                RaisePropertyChanged(nameof(PreviewButtonText));
            }
        }
    }

    public string PreviewButtonText => IsPreviewPlaying ? "Пауза" : "Воспроизвести";

    public double PreviewPositionSeconds
    {
        get => _previewPositionSeconds;
        private set => SetProperty(ref _previewPositionSeconds, value);
    }

    public double PlanDurationSeconds => _plan?.Duration.TotalSeconds ?? 0;

    public string PreviewTime
    {
        get => _previewTime;
        private set => SetProperty(ref _previewTime, value);
    }

    public string Summary => _plan is null
        ? $"{Media.Count} видео"
        : $"{_plan.Clips.Count} сцен, {_plan.Duration:mm\\:ss}";

    public string VideoFolder
    {
        get => _videoFolder;
        private set => SetProperty(ref _videoFolder, value);
    }

    public async Task OpenFolderAsync(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        if (IsBusy) return;
        string fullPath = System.IO.Path.GetFullPath(folder);
        string[] paths = await Task.Run(() => Directory.EnumerateFiles(fullPath)
            .Where(path => new[] { ".mp4", ".mov", ".mkv", ".avi", ".m4v", ".insv", ".lrv" }
                .Contains(System.IO.Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray());
        _thumbnailOperation?.Cancel();
        _selectedInputPaths.Clear();
        InvalidatePlan();
        VideoFolder = fullPath;
        if (paths.Length == 0)
        {
            foreach (MediaItemViewModel item in Media) item.Dispose();
            Media.Clear();
            SelectedMedia = null;
            Status = "В выбранной папке нет видео";
            RaisePropertyChanged(nameof(Summary));
            RaiseCommandState();
            return;
        }
        await AddMediaAsync(paths);
        _thumbnailOperation?.Dispose();
        _thumbnailOperation = new CancellationTokenSource();
        _ = LoadGalleryThumbnailsAsync(_thumbnailOperation.Token);
    }

    private async Task LoadGalleryThumbnailsAsync(CancellationToken cancellationToken)
    {
        try
        {
            foreach (MediaItemViewModel item in Media.Where(item => item.Thumbnail is null).ToArray())
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var bitmap = await _previewFrames.ReadThumbnailAsync(item.Media, item.Bundle,
                        item.CalibrationState.Selection, cancellationToken);
                    if (cancellationToken.IsCancellationRequested || !Media.Contains(item)) bitmap.Dispose();
                    else item.Thumbnail = bitmap;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
                catch (Exception exception) { item.ThumbnailError = exception.Message; }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
    }

    public async Task AddMediaAsync(IEnumerable<string> paths)
    {
        if (_probeService is null)
        {
            return;
        }

        string[] uniquePaths = _bundleResolver.ExpandRecordingFiles(paths.Where(File.Exists))
            .Select(Path.GetFullPath)
            .Where(path => !_selectedInputPaths.Contains(path))
            .ToArray();
        if (uniquePaths.Length == 0)
        {
            return;
        }

        IsBusy = true;
        try
        {
            foreach (string path in uniquePaths)
            {
                _selectedInputPaths.Add(path);
            }

            await RebuildMediaListAsync();
            InvalidatePlan();
            Status = $"Добавлено видео: {Media.Count}";
        }
        catch (Exception exception)
        {
            Status = exception.Message;
        }
        finally
        {
            IsBusy = false;
            RaiseCommandState();
        }
    }

    public async Task RemoveMediaAsync(MediaItemViewModel? item)
    {
        if (item is null || IsBusy)
        {
            return;
        }

        foreach (string path in item.InputPaths)
        {
            _selectedInputPaths.Remove(path);
        }
        await RebuildMediaListAsync();
        InvalidatePlan();
        Status = Media.Count == 0 ? "Добавьте видео для начала" : $"Видео в проекте: {Media.Count}";
        RaiseCommandState();
    }

    public async Task AnalyzeAsync()
    {
        if (!IsResearchFallbackEnabled)
        {
            await AnalyzeMainInputAsync();return;
        }
        if (_engine is null || !CanAnalyze)
        {
            return;
        }

        StopPreview();
        AutoEditWorkspaceStage returnStage = WorkspaceStage;
        AnalysisProgress = 0;
        SynthesisProgress = 0;
        WorkspaceStage = AutoEditWorkspaceStage.Analyzing;
        BeginOperation();
        try
        {
            MediaItemViewModel[] inputs = SelectedMedia is { } selected ? [selected] : [];
            int exactAnalysisCount = await AnalyzeApeiInputsAsync(inputs, _operation!.Token);
            var result = await _engine.AnalyzeAsync(
                inputs.Select(item => new AutoEditInput(
                    item.Path,
                    item.Bundle,
                    item.CalibrationState.Selection)).ToArray(),
                BuildSettings(),
                CreateProgress(exactAnalysisCount > 0 ? 0.45 : 0, exactAnalysisCount > 0 ? 0.55 : 1),
                _operation!.Token);
            _planSources = result.Sources;
            _plan = result.Plan;
            PopulatePlanClips();
            WorkspaceStage = AutoEditWorkspaceStage.Editor;
            string planStatus = _plan.Warnings.Count == 0
                ? $"План готов: {_plan.Clips.Count} сцен"
                : string.Join(" ", _plan.Warnings);
            Status = exactAnalysisCount == 0
                ? planStatus
                : $"{AiAnalysisSummary}. {planStatus}. Выбор плавных APEI-траекторий ещё не подменяется эвристикой.";
            RaisePlanState();
            await ShowClipAsync(PlanClips.FirstOrDefault());
        }
        catch (OperationCanceledException)
        {
            Status = "Операция отменена";
            WorkspaceStage = HasPlan ? returnStage : AutoEditWorkspaceStage.Import;
        }
        catch (Exception exception)
        {
            Status = exception.Message;
            WorkspaceStage = HasPlan ? returnStage : AutoEditWorkspaceStage.Import;
        }
        finally
        {
            EndOperation();
        }
    }

    private async Task AnalyzeMainInputAsync(bool ignoreCompletedMontage=false)
    {
        if (!CanAnalyze || _mainFrontend is null || SelectedMedia is not {Bundle:{HasCompleteDualLensOriginal:true}} selected) return;
        StopPreview();AutoEditWorkspaceStage returnStage=WorkspaceStage;
        SetAnalysisStep(1);AnalysisProgress=0;SynthesisProgress=0;WorkspaceStage=AutoEditWorkspaceStage.Analyzing;BeginOperation();
        var operation=_operation!;
        try
        {
            Stage="Проверка сохранённого монтажа";Status="Проверяю сохранённый проект и видео…";
            if(!ignoreCompletedMontage&&await TryResumeMontageAsync(selected,operation.Token))return;
            Stage="ИИ-анализ";
            var progress=new Progress<MobilePanoMainAnalysisProgress>(value=>
            {
                if (!ReferenceEquals(operation,_operation) || operation.IsCancellationRequested) return;
                SetAnalysisStep(1,value.Fraction);AnalysisProgress=Progress=value.Fraction*90;Stage=value.Phase;
                Status=$"{selected.FileName}: {value.ProcessedSamples} из {value.TotalSamples} кадров · {value.Phase}";
            });
            var options=MediaSdkOptions.Discover() with {FrameWorkspaceDirectory=Path.Combine(ApplicationStoragePaths.Work,"main")};
            // Current mobile AnalyzeCore feeds Forward then MAIN from one prepared
            // frame. A MAIN cache hit leaves this observer unstarted and retains
            // the independent Forward cache/run path below.
            var sharedProgress=new Progress<MobilePanoForwardProgress>(value=>
            {
                if(!ReferenceEquals(operation,_operation)||operation.IsCancellationRequested)return;
                Stage=value.Phase;Status=$"{selected.FileName}: {value.Phase} · {value.Completed} из {value.Total} кадров";
            });
            MobilePanoMainAnalysisRunResult result;MobilePanoForwardTrackResult? sharedForwardResult;
            await using(var shared=_forwardFrontend.ObservePreparedFrames(selected.Bundle!,selected.CalibrationState.Selection,options,sharedProgress))
            {
                result=await _mainFrontend.AnalyzeWithPreparedFramesAsync(selected.Bundle!,selected.CalibrationState.Selection,options,progress,shared.ObserveAsync,operation.Token);
                sharedForwardResult=await shared.CompleteAsync(operation.Token);
            }
            _mainResults[selected.Bundle!.RecordingKey]=result;
            SetAnalysisStep(2);AnalysisProgress=Progress=90;Stage="Классификация сцены";
            if(_cyclingFrontend is null) throw new InvalidOperationException("Модели классификации сцены недоступны.");
            var cyclingProgress=new Progress<double>(fraction=>
            {
                if(!ReferenceEquals(operation,_operation) || operation.IsCancellationRequested) return;
                SetAnalysisStep(2,fraction);AnalysisProgress=Progress=90+5*fraction;Stage="Классификация сцены";
                Status=$"{selected.FileName}: классификация сцены · {(int)(fraction*5)} из 5 кадров";
            });
            var cycling=await _cyclingFrontend.AnalyzeAcceptedAsync(selected.Bundle!,selected.CalibrationState.Selection,options,cyclingProgress,operation.Token);
            _cyclingResults[selected.Bundle!.RecordingKey]=cycling;
            SetAnalysisStep(3);AnalysisProgress=Progress=95;Stage="Направление движения";
            var forwardProgress=new Progress<MobilePanoForwardProgress>(value=>
            {
                if(!ReferenceEquals(operation,_operation)||operation.IsCancellationRequested)return;
                SetAnalysisStep(3,value.Fraction);AnalysisProgress=Progress=95+3*value.Fraction;Stage=value.Phase;
                Status=$"{selected.FileName}: {value.Phase} · {value.Completed} из {value.Total} кадров";
            });
            var forward=sharedForwardResult??await _forwardFrontend.AnalyzeAcceptedAsync(selected.Bundle!,selected.CalibrationState.Selection,options,forwardProgress,operation.Token);
            if(sharedForwardResult is not null)
            {SetAnalysisStep(3,1);Stage="Направление движения готово";Status="Расчёт направления выполнен в общем проходе кадров.";}
            _forwardResults[selected.Bundle!.RecordingKey]=forward;
            SetAnalysisStep(4);AnalysisProgress=Progress=98;Stage="Инерциальные интервалы и предложения направления";
            var proposalProgress=new Progress<string>(phase=>
            {
                if(!ReferenceEquals(operation,_operation)||operation.IsCancellationRequested)return;
                Stage=phase;Status=$"{selected.FileName}: {phase}";
            });
            var forwardProposal=await _forwardProposalFrontend.AnalyzeAsync(selected.Bundle!,forward,selected.CalibrationState.Selection,options,proposalProgress,operation.Token);
            _forwardProposalResults[selected.Bundle!.RecordingKey]=forwardProposal;
            if(result.EditorBufferPath is null||result.EditorBufferSha256 is null)throw new InvalidDataException("MAIN did not return its proposal buffer.");
            var prepared=await MobilePanoFilterPreparation.PrepareAsync(result.EditorBufferPath,result.EditorBufferSha256,forwardProposal,result.SourceFramesPerSecond,
                Path.Combine(ApplicationStoragePaths.Analysis,"filter-inputs"),proposalProgress,operation.Token);
            _filterInputs[selected.Bundle!.RecordingKey]=prepared;
            var sourceGeometry=forwardProposal.InputProposal??throw new InvalidDataException("Forward source geometry is missing.");
            SetAnalysisStep(5);AnalysisProgress=Progress=98;Stage="APEI · анализ ракурсов";
            var apeiProgress=new Progress<MobileApeiFrontendProgress>(value=>
            {
                if(!ReferenceEquals(operation,_operation)||operation.IsCancellationRequested)return;
                SetAnalysisStep(5,value.Fraction);AnalysisProgress=Progress=98+.5*value.Fraction;
                Stage="APEI · анализ ракурсов";Status=$"{selected.FileName}: APEI · кадр {value.ProcessedFrameCount} из {value.TotalFrameCount}";
            });
            var apei=await AnalyzeMainApeiAsync(selected,sourceGeometry,forwardProposal.ParserFrameCount,cycling.IsCycling,options,apeiProgress,operation.Token);
            SetAnalysisStep(6);AnalysisProgress=Progress=99;Stage="Отбор фрагментов";
            var filterProgress=new Progress<(string Category,int Completed,int Total)>(value=>
            {
                if(!ReferenceEquals(operation,_operation)||operation.IsCancellationRequested)return;
                int categoryIndex=Array.IndexOf(MobilePanoFilterCategoryLoop.Order.ToArray(),value.Category);
                SetAnalysisStep(6,(categoryIndex+(double)value.Completed/Math.Max(1,value.Total))/MobilePanoFilterCategoryLoop.Order.Count);
                AnalysisProgress=Progress=99+.5*(categoryIndex+(double)value.Completed/Math.Max(1,value.Total))/MobilePanoFilterCategoryLoop.Order.Count;
                Status=$"Отбор фрагментов · этап {categoryIndex+1} из {MobilePanoFilterCategoryLoop.Order.Count} · {value.Completed} из {value.Total}";
            });
            var filterInfos=prepared.Proposals.Select(p=>new MobilePanoFilterProposalInfo(sourceGeometry.SourceWidth,sourceGeometry.SourceHeight,
                forwardProposal.ParserFrameCount,-1,-1,MobilePanoFilterProposalInfo.InitializedSmoothingWindowSize,p)).ToArray();
            var categories=await Task.Run(()=>MobilePanoFilterCategoryLoop.Run(filterInfos,
                prepared.Proposals.Single(p=>p.Id==-5).Positions.Select(p=>p.DisplayName).ToArray(),
                prepared.Proposals.SingleOrDefault(p=>p.Id==-3),MobilePanoFilterCategorySettings.Original,
                (category,done,total)=>((IProgress<(string,int,int)>)filterProgress).Report((category,done,total)),operation.Token),operation.Token);
            _filterCategories[selected.Bundle!.RecordingKey]=categories;
            SetAnalysisStep(7);AnalysisProgress=Progress=99.5;Stage="Уточнение выбранных фрагментов";
            var post=await Task.Run(()=>MobilePanoFilterInitialPostprocess.Run(filterInfos,categories,forwardProposal.BottomPoints,proposalProgress,operation.Token,apei.Segments),operation.Token);
            _filterPostprocess[selected.Bundle!.RecordingKey]=post;
            SetAnalysisStep(7,1);AnalysisProgress=Progress=100;Stage="Анализ завершён";
            AiAnalysisSummary=$"ИИ-анализ · {result.ProcessedSamples} кадров · {post.ProjectShots.Count} фрагментов проекта"+(result.LoadedFromCache ? " · MAIN из кэша":"");
            WorkspaceStage=AutoEditWorkspaceStage.Synthesizing;Stage="Подготовка музыки";
            EnsureTemplateServices();
            var initialTemplatePrefetch=new Insta360.AutoEdit.MobileCompat.Templates.MobileInitialTemplateLoader(_templateApi!,_templateDownloader!).StartAsync(operation.Token);
            bool defaultBgm=string.IsNullOrWhiteSpace(MusicPath);
            string bgmTag=MobileAutoFrameInitialMusic.SceneTag(true,post.Display.Values.SelectMany(s=>s).Select(s=>(string?)s.Activity).ToArray(),[]);
            Stage="Подбор музыки";
            var initialMusic=defaultBgm?await MobileAutoFrameInitialMusic.ResolveAsync(bgmTag,new MusicLibraryApiClient(_musicLibraryHttp),MusicLibrary,
                MobileAutoFrameMusicPreparation.DefaultBgmPath,System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable(),operation.Token):
                new MobileAutoFrameInitialMusicSelection(Path.GetFullPath(MusicPath),0,0,.7f,null,bgmTag,null);
            Stage="Подготовка музыки";
            var preparedMusic=await Task.Run(()=>MobileAutoFrameMusicPreparation.Prepare(
                initialMusic.Path,ApplicationStoragePaths.Analysis,initialMusic.RequestedDurationSeconds,operation.Token),operation.Token);
            _preparedMusic[selected.Bundle!.RecordingKey]=preparedMusic;
            Stage="Подготовка монтажных фрагментов";
            // Fresh Auto Edit has no explicit user-picked filter IDs. Java unpicks
            // raw sources before first-cut native selection; ProjectShots are not
            // substituted for the raw synthesis pools.
            var candidates=await Task.Run(()=>MobileAutoFrameMontagePreparation.Prepare(post.ShotCore,post.Activity,
                new HashSet<int>(),true,post.OnChest,operation.Token),operation.Token);
            if(candidates.Status!=0)throw new InvalidDataException($"После отбора не осталось фрагментов для монтажа ({candidates.Status}).");
            _montageCandidates[selected.Bundle!.RecordingKey]=candidates;
            Stage="Отбор фрагментов по движению";
            var motion=await Task.Run(()=>MobileAutoFrameMotionSelector.Refine(candidates.Cut,post.ShotCore,post.Activity),operation.Token);
            _montageMotion[selected.Bundle!.RecordingKey]=motion;
            Stage="Переходы камеры между объектами";
            var targetProgress=new Progress<(int Completed,int Total)>(value=>
            {
                if(operation.IsCancellationRequested)return;
                Status=$"Переходы камеры · {value.Completed} из {value.Total} кандидатов";
            });
            var targets=await Task.Run(()=>MobileAutoFrameTargetPlanning.Run(motion.Pools,post.ShotCore,
                progress:(done,total)=>((IProgress<(int,int)>)targetProgress).Report((done,total)),cancellationToken:operation.Token),operation.Token);
            _montageTargets[selected.Bundle!.RecordingKey]=targets;
            Stage="Уточнение границ монтажных фрагментов";
            var fineCandidates=await Task.Run(()=>MobileAutoFrameFinePreparation.Prepare(targets.Pools,post.ShotCore,
                post.Generated.Proposals,post.Activity,post.OnChest,operation.Token),operation.Token);
            _fineCandidates[selected.Bundle!.RecordingKey]=fineCandidates;
            Stage="Сборка последовательности фрагментов";
            var fineEntropy=new FineEntropyAudit();
            var fineSelection=await Task.Run(()=>MobileAutoFrameFineCore.Select(fineCandidates,post.Activity,true,
                entropy:()=>fineEntropy.Next("FineCore"),cancellationToken:operation.Token,onChest:post.OnChest,
                hasSourcePrimaryApei:targets.Pools.PrimaryApei.Count>0),operation.Token);
            _fineSelection[selected.Bundle!.RecordingKey]=fineSelection;
            Stage="Подготовка начала и конца фильма";
            var rawShots=post.ShotCore.Primary.Values.Concat(post.ShotCore.Secondary.Values)
                .SelectMany(shots=>shots).ToDictionary(shot=>shot.Id);
            var story=await Task.Run(()=>
            {
                operation.Token.ThrowIfCancellationRequested();
                return MobileAutoFrameFineCompletion.Complete(fineSelection,post.ShotCore,rawShots,
                    post.Generated.Proposals,post.Activity,true,motion.KeepStaticFallback,
                    entropy:()=>fineEntropy.Next("FineCompletion"),
                    stage:phase=>((IProgress<string>)proposalProgress).Report(phase),cancellationToken:operation.Token,onChest:post.OnChest);
            },operation.Token);
            _fineShots[selected.Bundle!.RecordingKey]=story;
            Stage="Подготовка движений камеры";
            await Task.Run(()=>MobileAutoFrameTransitionTemplates.ParsedAssets,operation.Token);
            _transitionConfiguration[selected.Bundle!.RecordingKey]=MobileAutoFrameTransitionSetup.ForMovie(story,post.Activity,post.OnChest);
            Stage="Расчёт анимаций камеры";
            var transitions=await Task.Run(()=>MobileAutoFrameTransitionPlanner.Plan(story,
                prepared.Proposals.SingleOrDefault(p=>p.Id==-3),post.Activity,
                smoothWindow:MobilePanoFilterProposalInfo.InitializedSmoothingWindowSize,cancellationToken:operation.Token,onChest:post.OnChest),operation.Token);
            Stage="Завершение монтажного проекта";
            var finished=await Task.Run(()=>MobileAutoFrameMontageFinalization.Complete(transitions,rawShots,
                forwardSourceCategories:["cutted_forward","forward_orient"],rawForward:post.ShotCore.Primary.TryGetValue("forward_orient",out var rawForwards)?rawForwards.FirstOrDefault():null,
                smoothWindow:MobilePanoFilterProposalInfo.InitializedSmoothingWindowSize,cancellationToken:operation.Token),operation.Token);
            transitions=finished.Plan;
            _fineShots[selected.Bundle!.RecordingKey]=transitions.Shots.Select(s=>s.Shot).ToArray();
            _transitionPlans[selected.Bundle!.RecordingKey]=transitions;
            string montageDirectory=Path.Combine(ApplicationStoragePaths.Analysis,"montage",selected.Bundle!.CacheDirectoryName);
            Directory.CreateDirectory(montageDirectory);
            await File.WriteAllTextAsync(Path.Combine(montageDirectory,"fine-entropy.json"),
                fineEntropy.Manifest(selected.Bundle!.RecordingKey).ToString(Newtonsoft.Json.Formatting.Indented),operation.Token);
            await File.WriteAllBytesAsync(Path.Combine(montageDirectory,"initial-music.json"),initialMusic.Manifest().Utf8Json(),operation.Token);
            string transitionCache=Path.Combine(montageDirectory,"unitrans.json");
            await File.WriteAllTextAsync(transitionCache+".tmp",AutoEditDiagnosticJson.BeforeMusic(post.Activity,transitions,finished.FineShotCounter),operation.Token);
            File.Move(transitionCache+".tmp",transitionCache,true);
            var musicMirror=await Task.Run(()=>MobileAutoFrameMusicMirrorCodec.Write(transitions,rawShots,
                prepared.Proposals.SingleOrDefault(p=>p.Id==-3)),operation.Token);
            Stage="Анализ музыкальных акцентов";
            var musicFeatures=await Task.Run(()=>MobileAutoFrameMusicAnalysis.PrepareFeatures(preparedMusic.Samples,operation.Token),operation.Token);
            Stage="Анализ ритма музыки";
            var musicProgress=new Progress<float>(value=>
            {
                if(!ReferenceEquals(operation,_operation)||operation.IsCancellationRequested)return;
                Status=$"Анализ ритма музыки · {(int)(value*100)}%";
            });
            var beats=await Task.Run(()=>
            {
                using var model=new MobileAutoFrameWaveBeatModel(MobileAutoFrameMusicPreparation.ModelPath);
                return MobileAutoFrameWaveBeatSections.Track(preparedMusic.Samples,preparedMusic.SampleRate,model.Infer,
                    progress:value=>((IProgress<float>)musicProgress).Report(value),cancellationToken:operation.Token);
            },operation.Token);
            if(beats.Status!=0)throw new InvalidDataException($"Музыкальный анализ вернул код {beats.Status}.");
            _musicBeats[selected.Bundle!.RecordingKey]=beats;
            await File.WriteAllTextAsync(Path.Combine(montageDirectory,"music-events.json"),AutoEditDiagnosticJson.MusicEvents(preparedMusic,beats,musicFeatures),operation.Token);
            Stage="Выбор музыкальных границ";
            var musicTemplate=await Task.Run(()=>MobileAutoFrameMusicBeatCutter.Select(transitions,musicFeatures,beats,preparedMusic.Samples.Length,preparedMusic.SampleRate,(float)initialMusic.StartSeconds,preparedMusic.Samples),operation.Token);
            _musicTemplates[selected.Bundle!.RecordingKey]=musicTemplate;
            await File.WriteAllTextAsync(Path.Combine(montageDirectory,"music-template-before-clip-edit.json"),AutoEditDiagnosticJson.SelectedMusic(musicTemplate),operation.Token);
            Stage="Монтаж сцен под музыку";
            var musicEdit=await Task.Run(()=>MobileAutoFrameMusicEditing.Apply(transitions,musicTemplate,rawShots,prepared.Proposals.SingleOrDefault(p=>p.Id==-3),randomize:true,cancellationToken:operation.Token),operation.Token);
            _musicEdits[selected.Bundle!.RecordingKey]=musicEdit;
            _fineShots[selected.Bundle!.RecordingKey]=musicEdit.Plan.Shots.Select(s=>s.Shot).ToArray();
            await File.WriteAllTextAsync(Path.Combine(montageDirectory,"music-edited-scenes.json"),AutoEditDiagnosticJson.EditedMusic(musicEdit),operation.Token);
            var movie=MobileAutoFrameDesktopProject.CreateMovie(musicEdit,preparedMusic.SourcePath,preparedMusic.WavPath);
            movie=MobileAutoFrameInitialMusic.AttachMetadata(movie,initialMusic);
            movie=MobileAutoFrameMusicMirrorCodec.Attach(movie,musicMirror);
            var timeline=Insta360.AutoEdit.MobileCompat.AutoFrame.MobileAutoFrameTimeline.CreateFinal(movie);
            Stage="Подготовка камеры";
            Status="Построение непрерывных кривых камеры для смонтированных сцен";
            await Task.Run(()=>
            {
                foreach(var clip in timeline.Clips)
                {
                    operation.Token.ThrowIfCancellationRequested();
                    _=clip.CameraSpline;_=clip.ObjectSpline;
                }
            },operation.Token);
            _autoFrameTimelines[selected.Bundle!.RecordingKey]=timeline;
            await File.WriteAllTextAsync(Path.Combine(montageDirectory,"desktop-project.json"),movie.Raw.CompactJson(),operation.Token);
            var initialSelection=await Insta360.AutoEdit.MobileCompat.Templates.MobileInitialTemplateLoader.WaitForPreviewAsync(initialTemplatePrefetch,operation.Token);
            MobileMeisheTemplatePlan? initialPlan=null;string? initialTemplateIssue=null;
            if(initialSelection is not null)
            {
                try{var withTemplateMusic=MobileMontageSoundtracks.ApplyTemplate(timeline,initialSelection.Bundle);initialPlan=MobileMeisheTemplatePlan.Create(initialSelection.Item,initialSelection.Bundle,
                    new Insta360.AutoEdit.MobileCompat.Templates.TemplateCachePaths(Path.Combine(ApplicationStoragePaths.Root,"templates")),withTemplateMusic,checkExistingInserts:true);timeline=withTemplateMusic;}
                catch(Exception error)when(error is NotSupportedException or InvalidDataException){initialTemplateIssue=error.Message;}
            }
            await PrepareMontagePreviewAsync(selected,timeline,options,operation.Token,initialPlan,CurrentAnalysisRevision);
            if(initialTemplateIssue is not null)TemplateStatus="Автоматический шаблон пока не применён: "+initialTemplateIssue;
        }
        catch (OperationCanceledException) {Status="Анализ отменён";WorkspaceStage=returnStage;}
        catch (Exception error) {DesktopErrorLog.Write(Stage,error);Status=error.Message;WorkspaceStage=returnStage;}
        finally {EndOperation();}
    }

    public async Task OpenSelectedRecordingAsync()
    {
        if (!CanOpenRecording || SelectedMedia is not { } selected) return;
        _thumbnailOperation?.Cancel();
        StopPreview();
        InvalidatePlan();
        _planSources = [selected.Media];
        const int sourceIndex = 0;
        var clip = new EditClip(sourceIndex, selected.Media.Path, TimeSpan.Zero, selected.Media.Duration, 0, TimeSpan.Zero);
        _plan = new EditPlan([clip], clip.Duration, ["Ручной просмотр исходной записи"]);
        PopulatePlanClips();
        WorkspaceStage = AutoEditWorkspaceStage.RecordingPreview;
        Status = selected.IsInsta360Bundle
            ? "Подготовка непрерывного 360° видеопредпросмотра"
            : "Ручной просмотр исходной записи";
        RaisePlanState();
        await ShowClipAsync(PlanClips[0]);
        if (!_source360Video && PreviewImage is not null)
            Status = selected.IsInsta360Bundle
                ? "MediaSDK: кадр готов. Меняйте ракурс, калибровку и позицию ползунком."
                : "Ручной просмотр исходной записи";
    }

    public async Task ApplyEditingStyleAsync(EditingStyleViewModel? style)
    {
        if (style is null || !CanAnalyze)
        {
            return;
        }

        SelectedPace = style.Pace;
        Status = $"Применяю стиль «{style.Name}»";
        await AnalyzeAsync();
    }

    public async Task RenderAsync()
    {
        if (_plan is null || !CanRender)
        {
            return;
        }

        if (HasRenderedMontage)
        {
            await ExportMontageAsync();return;
        }
        if (_plan.Clips.Any(clip => FindMedia(clip)?.IsInsta360Bundle == true))
        {
            Status = "Экспорт 360° временно заблокирован: несшитый LRV не будет выдан за готовое видео. " +
                     "Нужна интеграция официального MediaSDK.";
            return;
        }

        BeginExportOperation();
        try
        {
            await _renderer.RenderAsync(
                _plan,
                _planSources,
                BuildSettings(),
                OutputPath,
                CreateProgress(),
                _operation!.Token);
            Status = $"Видео сохранено: {OutputPath}";
        }
        catch (OperationCanceledException)
        {
            Status = "Экспорт отменён";
        }
        catch (Exception exception)
        {
            Status = exception.Message;
        }
        finally
        {
            EndOperation();
            WorkspaceStage = AutoEditWorkspaceStage.Editor;
        }
    }

    public async Task ShowClipAsync(ClipItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        StopPreview();
        _displayedClip=item;
        SelectedClip = item;
        PreviewPositionSeconds = item.Clip.TimelineStart.TotalSeconds;
        UpdatePreviewTime();
        if(HasRenderedMontage)
        {
            _source360Video=false;RaisePropertyChanged(nameof(IsSource360Video));_videoSourceOffset=0;_videoPlayback.Open(_renderedMontagePath!);
            RaisePropertyChanged(nameof(VideoPlayer));RaisePropertyChanged(nameof(HasVideoPreview));RaisePropertyChanged(nameof(IsVideoSurfaceVisible));RaisePropertyChanged(nameof(IsPreviewPosterVisible));
            await Dispatcher.UIThread.InvokeAsync(_videoPlayback.Play,DispatcherPriority.Background);
            _videoPlayback.Seek(item.Clip.TimelineStart.TotalSeconds);_videoTimer.Start();return;
        }
        if(FindMedia(item.Clip)?.Bundle is null && _plan?.Clips.Count==1)
        {
            _videoSourceOffset=item.Clip.SourceStart.TotalSeconds;_videoPlayback.Open(item.Clip.SourcePath);
            RaisePropertyChanged(nameof(VideoPlayer));RaisePropertyChanged(nameof(HasVideoPreview));RaisePropertyChanged(nameof(IsVideoSurfaceVisible));RaisePropertyChanged(nameof(IsPreviewPosterVisible));
            await Dispatcher.UIThread.InvokeAsync(_videoPlayback.Play,DispatcherPriority.Background);
            if(_videoSourceOffset>0)_videoPlayback.Seek(_videoSourceOffset);
            _videoTimer.Start();return;
        }
        if (FindMedia(item.Clip) is { Bundle: not null } source && IsRecordingPreviewStage)
        {
            await OpenSourceVideoAsync(source, item.Clip); return;
        }
        await LoadPreviewFrameAsync(item.Clip, item.Clip.SourceStart);
    }

    public async Task SeekPreviewAsync(double seconds)
    {
        if (_plan is null || IsBusy || !double.IsFinite(seconds)) return;
        if (IsRecordingPreviewStage && (IsSource360Video || _sourceVideoPreparing))
        {
            PreviewPositionSeconds = Math.Clamp(seconds, 0, Math.Max(0, PlanDurationSeconds - .001));
            UpdatePreviewTime(); await RestartSourceVideoAsync(); return;
        }
        if(HasVideoPreview)
        {
            PreviewPositionSeconds=Math.Clamp(seconds,0,Math.Max(0,PlanDurationSeconds-.001));
            _videoPlayback.Seek(PreviewPositionSeconds+_videoSourceOffset);UpdatePreviewTime();
            if(_pausedVideoPosterRequested)await CapturePausedVideoPosterAsync(PreviewPositionSeconds+_videoSourceOffset);
            return;
        }
        StopPreview();
        _seekOperation?.Cancel();
        _seekOperation?.Dispose();
        _seekOperation = new CancellationTokenSource();
        CancellationToken token = _seekOperation.Token;
        double target = Math.Clamp(seconds, 0, Math.Max(0, PlanDurationSeconds - 0.001));
        PreviewPositionSeconds = target;
        UpdatePreviewTime();
        EditClip clip = _plan.Clips.Last(candidate => candidate.TimelineStart.TotalSeconds <= target);
        try
        {
            await Task.Delay(180, token);
            SelectedClip = PlanClips.FirstOrDefault(item => item.Clip == clip);
            await LoadPreviewFrameAsync(clip, clip.SourceStart + TimeSpan.FromSeconds(target - clip.TimelineStart.TotalSeconds), token);
        }
        catch (OperationCanceledException) { }
    }

    public async Task TogglePreviewAsync()
    {
        StopMusicAudition();
        if (IsSource360Video && VideoPlayer?.State == LibVLCSharp.Shared.VLCState.Ended)
        { PreviewPositionSeconds = 0; await RestartSourceVideoAsync(); return; }
        if(HasVideoPreview && VideoPlayer is not null)
        {
            if(VideoPlayer.IsPlaying)
            {
                _videoPlayback.Pause();_videoTimer.Stop();IsPreviewPlaying=false;
                if(VideoPlayer.Time>=0)PreviewPositionSeconds=Math.Clamp(VideoPlayer.Time/1000d-_videoSourceOffset,0,PlanDurationSeconds);
                UpdatePreviewTime();await CapturePausedVideoPosterAsync(PreviewPositionSeconds+_videoSourceOffset);
            }
            else
            {
                ClearPausedVideoPoster();
                await Dispatcher.UIThread.InvokeAsync(_videoPlayback.Play,DispatcherPriority.Background);
                _videoTimer.Start();
            }
        }
        else if(_plan is not null)
            Status="Для воспроизведения монтажа требуется подготовить видео с его камерой и эффектами.";
    }

    public void MoveSelectedClip(int offset)
    {
        if (HasRenderedMontage || !CanEditClip || SelectedClip is null || offset == 0 || IsBusy)
        {
            return;
        }

        int oldIndex = PlanClips.IndexOf(SelectedClip);
        int newIndex = Math.Clamp(oldIndex + offset, 0, PlanClips.Count - 1);
        if (oldIndex == newIndex)
        {
            return;
        }

        PlanClips.Move(oldIndex, newIndex);
        RebuildPlanFromVisibleClips(newIndex);
    }

    public void RemoveSelectedClip()
    {
        if (HasRenderedMontage || !CanEditClip || SelectedClip is null)
        {
            return;
        }

        int index = PlanClips.IndexOf(SelectedClip);
        PlanClips.RemoveAt(index);
        RebuildPlanFromVisibleClips(Math.Min(index, PlanClips.Count - 1));
    }

    public void ReturnToImport()
    {
        if (IsBusy)
        {
            return;
        }

        StopPreview();
        _videoPlayback.Clear(); _source360Video = false;
        RaisePropertyChanged(nameof(IsSource360Video)); RaisePropertyChanged(nameof(HasVideoPreview));
        Status = "Выберите запись в альбоме.";
        WorkspaceStage = AutoEditWorkspaceStage.Import;
        if (_thumbnailOperation?.IsCancellationRequested == true)
        {
            _thumbnailOperation.Dispose();
            _thumbnailOperation = new CancellationTokenSource();
            _ = LoadGalleryThumbnailsAsync(_thumbnailOperation.Token);
        }
    }

    public void Cancel() { _operation?.Cancel(); _sourceVideoOperation?.Cancel(); }

    public void ReportUiError(Exception exception) =>
        Status = $"Ошибка: {exception.Message}. Подробности записаны в журнал.";

    public void Dispose()
    {
        DisposeMusicLibrary();
        DisposeTemplates();
        StopPreview();
        _videoPlayback.Dispose();
        _operation?.Cancel();
        _operation?.Dispose();
        _viewRefreshOperation?.Cancel();
        _viewRefreshOperation?.Dispose();
        _seekOperation?.Cancel();
        _seekOperation?.Dispose();
        _thumbnailOperation?.Cancel();
        _thumbnailOperation?.Dispose();
        foreach (MediaItemViewModel item in Media) item.Dispose();
        _previewFrames.Dispose();
        _apeiFrontend?.Dispose();
        (PreviewImage as IDisposable)?.Dispose();
        _previewImage = null;
    }

    private AutoEditSettings BuildSettings() => new()
    {
        TargetDuration = AutomaticDuration ? null : TimeSpan.FromSeconds(TargetSeconds),
        Aspect = SelectedAspect switch
        {
            "9:16" => OutputAspect.Portrait9x16,
            "1:1" => OutputAspect.Square1x1,
            "Как в исходнике" => OutputAspect.Source,
            _ => OutputAspect.Landscape16x9
        },
        Pace = SelectedPace switch
        {
            "Спокойный" => EditPace.Calm,
            "Динамичный" => EditPace.Dynamic,
            _ => EditPace.Balanced
        },
        MusicPath = string.IsNullOrWhiteSpace(MusicPath) ? null : MusicPath,
        KeepOriginalAudio = KeepOriginalAudio,
        PreferHardwareEncoding = PreferHardwareEncoding
    };

    private IProgress<AutoEditProgress> CreateProgress(double offset = 0, double scale = 1)
    {
        CancellationTokenSource? operation = _operation;
        return new Progress<AutoEditProgress>(item =>
        {
            if (!ReferenceEquals(operation, _operation) || operation?.IsCancellationRequested == true) return;
            Stage = item.Stage;
            Progress = Math.Clamp((offset + (item.Fraction * scale)) * 100, 0, 100);
            if (IsAnalyzingStage) AnalysisProgress = Progress;
            if (IsSynthesizingStage) SynthesisProgress = Progress;
            Status = item.Message;
        });
    }

    private async Task<int> AnalyzeApeiInputsAsync(IEnumerable<MediaItemViewModel> inputs, CancellationToken cancellationToken)
    {
        CancellationTokenSource? operation = _operation;
        MediaItemViewModel[] targets = inputs
            .Where(item => item.Bundle is not null)
            .ToArray();
        if (targets.Length == 0)
        {
            return 0;
        }

        if (_apeiFrontend is null)
        {
            AiAnalysisSummary = "APEI-модель не найдена; задайте INSTA360_MODEL_DIRECTORY";
            return 0;
        }

        _apeiResults.Clear();
        int cacheHits = 0;
        for (int index = 0; index < targets.Length; index++)
        {
            MediaItemViewModel item = targets[index];
            int sourceOrdinal = index;
            Stage = "APEI-анализ";
            Status = $"ИИ-анализ {item.FileName}: подготовка панорамы и распознавание сцен";
            var progress = new Progress<MobileApeiFrontendProgress>(value =>
            {
                if (!ReferenceEquals(operation, _operation) || cancellationToken.IsCancellationRequested) return;
                Progress = ((sourceOrdinal + value.Fraction) / targets.Length) * 45;
                AnalysisProgress = Progress;
                Status = $"{item.FileName}: кадр {value.ProcessedFrameCount} из {value.TotalFrameCount}";
            });
            var frameOptions = MediaSdkOptions.Discover() with
            {
                FrameWorkspaceDirectory = Path.Combine(ApplicationStoragePaths.Work,"apei")
            };
            MobileApeiFrontendRunResult result = await _apeiFrontend.AnalyzeAcceptedAsync(
                item.Bundle!, item.CalibrationState.Selection, frameOptions,
                progress,
                cancellationToken);
            _apeiResults[item.Bundle!.RecordingKey] = result;
            if (result.LoadedFromCache)
            {
                cacheHits++;
            }
        }

        int analyzedFrames = _apeiResults.Values.Sum(
            result => result.AnalyzedFrameCount);
        AiAnalysisSummary =
            $"APEI Standard · {_apeiResults.Count} клип. · {analyzedFrames} кадров" +
            (cacheHits > 0 ? $" · из кэша: {cacheHits}" : string.Empty);
        return _apeiResults.Count;
    }

    public void RotateSphere(double horizontalPixels, double verticalPixels, double viewportWidth, double viewportHeight)
    {
        if (!CanRotateSphere || viewportWidth <= 0 || viewportHeight <= 0)
        {
            return;
        }

        if (!_source360Video) StopPreview();
        double horizontalDegrees = -(horizontalPixels / viewportWidth) * ViewFieldOfView;
        double verticalFov = ViewFieldOfView * viewportHeight / viewportWidth;
        double verticalDegrees = (verticalPixels / viewportHeight) * verticalFov;
        SetSphericalView(_sphericalView with
        {
            YawDegrees = ViewYaw + horizontalDegrees,
            PitchDegrees = ViewPitch + verticalDegrees
        });
    }

    public void ZoomSphere(double wheelDelta) =>
        SetSphericalView(_sphericalView with
        {
            FieldOfViewDegrees = ViewFieldOfView - (wheelDelta * 5)
        });

    public void ResetSphericalView() => SetSphericalView(SphericalView.Default);

    private async Task LoadPreviewFrameAsync(
        EditClip clip,
        TimeSpan position,
        CancellationToken cancellationToken = default)
    {
        long generation = Interlocked.Increment(ref _previewGeneration);
        IsPreviewLoading = true;
        try
        {
            CancellationToken token = cancellationToken;
            if (!token.CanBeCanceled)
            {
                _previewOperation?.Cancel();
                _previewOperation?.Dispose();
                _previewOperation = new CancellationTokenSource();
                token = _previewOperation.Token;
            }

            if (clip.SourceIndex < 0 || clip.SourceIndex >= _planSources.Count)
            {
                throw new InvalidOperationException("Сцена ссылается на неизвестный исходник.");
            }

            MediaItemViewModel item = FindMedia(clip) ?? throw new InvalidDataException("Исходник сцены отсутствует в альбоме.");
            var bitmap = await _previewFrames.ReadAsync(
                _planSources[clip.SourceIndex],
                clip.Recording ?? item?.Bundle,
                clip.Calibration ?? item?.CalibrationState.Selection ?? new StitchCalibrationSelection(
                    StitchCalibrationProfile.Original,
                    StitchCalibrationSelectionSource.OriginalDefault),
                position,
                _sphericalView,
                token);
            if (token.IsCancellationRequested || generation != Volatile.Read(ref _previewGeneration))
            {
                bitmap.Dispose();
                return;
            }
            PreviewImage = bitmap;
            RaisePropertyChanged(nameof(CanRotateSphere));
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            if (generation == Volatile.Read(ref _previewGeneration))
                Status = $"Кадр предпросмотра недоступен: {exception.Message}";
        }
        finally
        {
            if (generation == Volatile.Read(ref _previewGeneration)) IsPreviewLoading = false;
        }
    }

    private void SetSphericalView(SphericalView value)
    {
        SphericalView normalized = value.Normalize();
        if (_sphericalView == normalized)
        {
            return;
        }

        _sphericalView = normalized;
        SaveSelectedClipSettings();
        RaiseSphericalViewState();
        if (_source360Video && VideoPlayer is not null)
        {
            VideoPlayer.UpdateViewpoint((float)ViewYaw, (float)ViewPitch, (float)ViewRoll, (float)ViewFieldOfView, true);
            return;
        }
        QueueSphericalPreviewReload();
    }

    private void RaiseSphericalViewState()
    {
        RaisePropertyChanged(nameof(ViewYaw));
        RaisePropertyChanged(nameof(ViewPitch));
        RaisePropertyChanged(nameof(ViewRoll));
        RaisePropertyChanged(nameof(ViewFieldOfView));
        RaisePropertyChanged(nameof(SphericalViewSummary));
    }

    private void SaveSelectedClipSettings()
    {
        if (_plan is null || SelectedClip is not { } selected) return;
        int index = PlanClips.IndexOf(selected);
        if (index < 0) return;
        var clip = selected.Clip with
        {
            CameraView = _sphericalView,
            Calibration = SelectedMedia?.CalibrationState.Selection ?? selected.Clip.Calibration
        };
        if (clip == selected.Clip) return;
        var wrapper = new ClipItemViewModel(clip, selected.SourceName);
        PlanClips[index] = wrapper;
        _selectedClip = wrapper;
        _plan = _plan with { Clips = PlanClips.Select(item => item.Clip).ToArray() };
        RaisePropertyChanged(nameof(SelectedClip));
    }

    private void QueueSphericalPreviewReload()
    {
        if (_sourceVideoPreparing || _source360Video) return;
        if (!CanRotateSphere || SelectedClip is null)
        {
            return;
        }

        _viewRefreshOperation?.Cancel();
        _viewRefreshOperation?.Dispose();
        _viewRefreshOperation = new CancellationTokenSource();
        _ = ReloadSphericalPreviewAsync(SelectedClip.Clip, _viewRefreshOperation.Token);
    }

    private async Task ReloadSphericalPreviewAsync(EditClip clip, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(60, cancellationToken);
            await LoadPreviewFrameAsync(
                clip,
                clip.SourceStart + TimeSpan.FromSeconds(Math.Clamp(
                    PreviewPositionSeconds - clip.TimelineStart.TotalSeconds, 0, clip.Duration.TotalSeconds)),
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void StopPreview()
    {
        _sourceVideoOperation?.Cancel();
        ClearPausedVideoPoster();
        _videoPlayback.Pause();
        _videoTimer.Stop();
        _seekOperation?.Cancel();
        _previewOperation?.Cancel();
        _previewOperation?.Dispose();
        _previewOperation = null;
        IsPreviewPlaying = false;
    }

    private void UpdatePreviewTime()
    {
        TimeSpan current = TimeSpan.FromSeconds(Math.Max(0, PreviewPositionSeconds));
        TimeSpan total = _plan?.Duration ?? TimeSpan.Zero;
        PreviewTime = $"{current:mm\\:ss} / {total:mm\\:ss}";
    }

    private MediaItemViewModel? FindMedia(EditClip clip) => Media.FirstOrDefault(item =>
        string.Equals(item.Path, clip.SourcePath, StringComparison.OrdinalIgnoreCase));

    public Task SelectClipAsync(ClipItemViewModel item)=>
        _populatingClips||IsBusy||ReferenceEquals(_displayedClip,item)?Task.CompletedTask:ShowClipAsync(item);

    private void PopulatePlanClips()
    {
        _populatingClips=true;
        try
        {
        PlanClips.Clear();
        if (_plan is null)
        {
            return;
        }

        _plan = _plan with
        {
            Clips = _plan.Clips.Select(clip => clip with
            {
                Recording = clip.Recording ?? FindMedia(clip)?.Bundle,
                CameraView = clip.CameraView ?? SphericalView.Default,
                Calibration = clip.Calibration ?? FindMedia(clip)?.CalibrationState.Selection
            }).ToArray()
        };
        foreach (EditClip clip in _plan.Clips)
        {
            PlanClips.Add(new ClipItemViewModel(clip, HasRenderedMontage?$"Сцена {PlanClips.Count+1}":FindMedia(clip)?.FileName ?? Path.GetFileName(clip.SourcePath)));
        }

        SelectedClip = PlanClips.FirstOrDefault();
        }
        finally{_populatingClips=false;}
    }

    private void RebuildPlanFromVisibleClips(int selectedIndex)
    {
        TimeSpan cursor = TimeSpan.Zero;
        var rebuilt = new List<EditClip>(PlanClips.Count);
        var wrappers = new List<ClipItemViewModel>(PlanClips.Count);
        foreach (ClipItemViewModel item in PlanClips)
        {
            EditClip clip = item.Clip with { TimelineStart = cursor };
            rebuilt.Add(clip);
            wrappers.Add(new ClipItemViewModel(clip, item.SourceName));
            cursor += clip.Duration;
        }

        _plan = new EditPlan(rebuilt, cursor, _plan?.Warnings ?? []);
        PlanClips.Clear();
        foreach (ClipItemViewModel item in wrappers)
        {
            PlanClips.Add(item);
        }

        SelectedClip = selectedIndex >= 0 && selectedIndex < PlanClips.Count ? PlanClips[selectedIndex] : null;
        PreviewPositionSeconds = SelectedClip?.Clip.TimelineStart.TotalSeconds ?? 0;
        UpdatePreviewTime();
        RaisePlanState();
    }

    private void BeginExportOperation()
    {
        StopPreview();
        Stage = "Подготовка экспорта";
        Status = "Подготовка рендера видео…";
        BeginOperation();
        WorkspaceStage = AutoEditWorkspaceStage.Exporting;
    }

    private void BeginOperation()
    {
        CancelMusicLibraryDownload();
        StopMusicAudition();
        _operation?.Dispose();
        _operation = new CancellationTokenSource();
        IsBusy = true;
        Progress = 0;
    }

    private void EndOperation()
    {
        _operation?.Dispose();
        _operation = null;
        IsBusy = false;
        RaiseCommandState();
    }

    private void InvalidatePlan()
    {
        CancelMusicLibraryDownload();
        StopMusicAudition();
        ShowMusicLibrary=false;
        _source360Video = false; RaisePropertyChanged(nameof(IsSource360Video));
        _videoPlayback.Clear();_videoSourceOffset=0;RaisePropertyChanged(nameof(HasVideoPreview));RaisePropertyChanged(nameof(IsVideoSurfaceVisible));RaisePropertyChanged(nameof(IsPreviewPosterVisible));
        StopPreview();
        _displayedClip=null;_renderedMontagePath=null;_activeTemplate=null;_activeMontage=null;_montageSource=null;_montageCalibration=null;
        RaisePropertyChanged(nameof(HasRenderedMontage));
        _plan = null;
        _planSources = [];
        _apeiResults.Clear();
        _mainResults.Clear();
        _forwardResults.Clear();
        _forwardProposalResults.Clear();
        _filterInputs.Clear();
        _filterCategories.Clear();
        _filterPostprocess.Clear();
        _montageCandidates.Clear();
        _montageMotion.Clear();
        _montageTargets.Clear();
        _fineCandidates.Clear();
        _fineSelection.Clear();
        _fineShots.Clear();
        _transitionConfiguration.Clear();
        _transitionPlans.Clear();
        _preparedMusic.Clear();
        _musicBeats.Clear();
        _musicTemplates.Clear();
        _musicEdits.Clear();
        _autoFrameTimelines.Clear();
        _cyclingResults.Clear();
        PlanClips.Clear();
        SelectedClip = null;
        PreviewImage = null;
        PreviewPositionSeconds = 0;
        UpdatePreviewTime();
        RaisePlanState();
    }

    private async Task RebuildMediaListAsync()
    {
        if (_probeService is null)
        {
            return;
        }

        var previousCalibration = Media
            .Where(item => item.Bundle is not null)
            .ToDictionary(item => item.Bundle!.RecordingKey, item => item.CalibrationState, StringComparer.OrdinalIgnoreCase);
        var rebuilt = new List<MediaItemViewModel>();
        var claimedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Insta360MediaBundle bundle in _bundleResolver.ResolveFiles(_selectedInputPaths))
        {
            string? analysisPath = bundle.PreferredAnalysisPath;
            if (analysisPath is null)
            {
                continue;
            }

            Status = $"Читаю 360° клип {bundle.ClipId}";
            MediaSource media = await _probeService.ProbeAsync(analysisPath);
            previousCalibration.TryGetValue(bundle.RecordingKey, out StitchCalibrationEditorState? calibration);
            rebuilt.Add(new MediaItemViewModel(media, bundle, calibration));
            claimedPaths.UnionWith(bundle.AllPaths);
        }

        foreach (string path in _selectedInputPaths
                     .Where(path => !claimedPaths.Contains(path))
                     .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            Status = $"Читаю {Path.GetFileName(path)}";
            rebuilt.Add(new MediaItemViewModel(await _probeService.ProbeAsync(path)));
        }

        foreach (MediaItemViewModel item in Media) item.Dispose();
        Media.Clear();
        foreach (MediaItemViewModel item in rebuilt)
        {
            Media.Add(item);
        }
        SelectedMedia = Media.FirstOrDefault();
    }

    private void RefreshCalibrationEditor()
    {
        CalibrationOptions.Clear();
        _selectedCalibrationOption = null;

        if (SelectedMedia?.IsInsta360Bundle == true)
        {
            CalibrationOptions.Add(new StitchCalibrationOptionViewModel(null, "Авто"));
            foreach (StitchCalibrationProfile profile in SelectedMedia.CalibrationState.AvailableProfiles)
            {
                CalibrationOptions.Add(new StitchCalibrationOptionViewModel(profile, GetCalibrationName(profile)));
            }

            StitchCalibrationProfile? manual = SelectedMedia.CalibrationState.UserProfile;
            _selectedCalibrationOption = CalibrationOptions.First(option => option.Profile == manual);
        }

        RaisePropertyChanged(nameof(SelectedCalibrationOption));
        RaisePropertyChanged(nameof(Is360MediaSelected));
        RaisePropertyChanged(nameof(CalibrationTitle));
        RaisePropertyChanged(nameof(CalibrationSummary));
    }

    private static string GetCalibrationName(StitchCalibrationProfile profile) => profile switch
    {
        StitchCalibrationProfile.Original => "Без аксессуара",
        StitchCalibrationProfile.ProtectorFasten => "Защита, защёлкивающаяся",
        StitchCalibrationProfile.ProtectorAdhere => "Защита, наклеиваемая",
        StitchCalibrationProfile.ProtectorA => "Защитные линзы A",
        StitchCalibrationProfile.ProtectorS => "Защитные линзы S",
        StitchCalibrationProfile.ProtectorAsAverage => "Защитные линзы A/S, усреднённо",
        StitchCalibrationProfile.DivingWater => "Дайв-бокс, под водой",
        StitchCalibrationProfile.DivingAir => "Дайв-бокс, над водой",
        StitchCalibrationProfile.DivingInvisibleWater => "Невидимый дайв-бокс, под водой",
        StitchCalibrationProfile.DivingInvisibleAir => "Невидимый дайв-бокс, над водой",
        StitchCalibrationProfile.Waterproof => "Водозащитный бокс",
        StitchCalibrationProfile.FilterNd16 => "ND16",
        StitchCalibrationProfile.FilterNd32 => "ND32",
        StitchCalibrationProfile.FilterNd64 => "ND64",
        StitchCalibrationProfile.FilterNd128 => "ND128",
        StitchCalibrationProfile.DivingWaterPro => "Дайв-бокс Pro, под водой",
        StitchCalibrationProfile.DivingAirPro => "Дайв-бокс Pro, над водой",
        _ => profile.ToString()
    };

    private void RaisePlanState()
    {
        RaisePropertyChanged(nameof(Summary));
        RaisePropertyChanged(nameof(PlanDurationSeconds));
        RaisePropertyChanged(nameof(HasPlan));
        RaiseCommandState();
    }

    private void RaiseCommandState()
    {
        RaisePropertyChanged(nameof(HasMedia));
        RaisePropertyChanged(nameof(CanAnalyze));
        RaisePropertyChanged(nameof(CanOpenRecording));
        RaisePropertyChanged(nameof(CanRender));
        RaisePropertyChanged(nameof(CanChooseMusic));
        RaisePropertyChanged(nameof(CanRebuildAutoEdit));
        RaisePropertyChanged(nameof(CanUseTemplateMusic));
        RaisePropertyChanged(nameof(CanRebuildMusicMirror));RaisePropertyChanged(nameof(HasMusicMirror));RaisePropertyChanged(nameof(CanReeditMusic));RaisePropertyChanged(nameof(IsMusicMirrorMissing));
        RaisePropertyChanged(nameof(CanEditClip));RaisePropertyChanged(nameof(CanMoveClipEarlier));RaisePropertyChanged(nameof(CanMoveClipLater));
    }
}

public sealed class MediaItemViewModel : ViewModelBase, IDisposable
{
    private IImage? _thumbnail;
    private string? _thumbnailError;
    public IImage? Thumbnail
    {
        get => _thumbnail;
        set
        {
            if (ReferenceEquals(_thumbnail, value)) return;
            (_thumbnail as IDisposable)?.Dispose();
            SetProperty(ref _thumbnail, value);
        }
    }
    public string? ThumbnailError { get => _thumbnailError; set => SetProperty(ref _thumbnailError, value); }
    public void Dispose() { (_thumbnail as IDisposable)?.Dispose(); _thumbnail = null; }

    public MediaItemViewModel(
        MediaSource media,
        Insta360MediaBundle? bundle = null,
        StitchCalibrationEditorState? calibrationState = null)
    {
        Media = media;
        Bundle = bundle;
        CalibrationState = calibrationState ?? StitchCalibrationEditorState.Create(Insta360CameraModel.Unknown);
    }

    public MediaSource Media { get; }
    public Insta360MediaBundle? Bundle { get; }
    public StitchCalibrationEditorState CalibrationState { get; set; }
    public string DurationLabel => Media.Duration.TotalHours >= 1 ? Media.Duration.ToString(@"hh\:mm\:ss") : Media.Duration.ToString(@"mm\:ss");
    public string Path => Media.Path;
    public string FileName => Bundle is null ? Media.FileName : $"360° · {Bundle.ClipId}";
    public IReadOnlyList<string> InputPaths => Bundle?.AllPaths ?? [Media.Path];
    public bool IsInsta360Bundle => Bundle is not null;
    public override string ToString() => FileName;
    public string Details => Bundle is null
        ? $"{Media.Duration:hh\\:mm\\:ss}  ·  {Media.Resolution}  ·  {Media.FrameRate:0.#} fps"
        : $"{Media.Duration:hh\\:mm\\:ss}  ·  {Bundle.AllPaths.Count} файла  ·  " +
          (Bundle.HasCompleteDualLensOriginal ? "обе линзы" : "неполный оригинал");
}

public sealed record ClipItemViewModel(EditClip Clip, string SourceName)
{
    public override string ToString() => SourceName;
    public string Time => $"{Clip.TimelineStart:mm\\:ss}–{Clip.TimelineEnd:mm\\:ss}";
    public string Details => $"{SourceName}  ·  {Clip.SourceStart:mm\\:ss}";
}

public sealed record EditingStyleViewModel(string Name, string Description, string Pace)
{
    public override string ToString() => Name;
}

public sealed record StitchCalibrationOptionViewModel(StitchCalibrationProfile? Profile, string Name)
{
    public override string ToString() => Name;
}
