using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.Stitching;
using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MobileCompat.Templates;
namespace Insta360.AutoEdit.Desktop.ViewModels;

public sealed partial class MainViewModel
{
    private readonly HttpClient _templateHttp=new();
    private TemplateApiClient? _templateApi;
    private TemplateCacheRepository? _templateCache;
    private TemplateResourceDownloader? _templateDownloader;
    private CancellationTokenSource? _templateCatalogOperation,_templateItemsOperation,_templateDownloadOperation;
    private string _templateStatus="Шаблон не выбран";
    private bool _isTemplateDownloading;
    private TemplateCategory? _selectedTemplateCategory;
    public ObservableCollection<TemplateCategory> TemplateCategories {get;}=[];
    public ObservableCollection<TemplateChoiceViewModel> Templates {get;}=[];
    public TemplateCategory? SelectedTemplateCategory {get=>_selectedTemplateCategory;set=>SetProperty(ref _selectedTemplateCategory,value);}
    public string TemplateStatus {get=>_templateStatus;private set=>SetProperty(ref _templateStatus,value);}
    public bool IsTemplateDownloading
    {
        get=>_isTemplateDownloading;
        private set{if(SetProperty(ref _isTemplateDownloading,value))RaiseCommandState();}
    }
    private void EnsureTemplateServices()
    {
        if(_templateApi is not null)return;
        _templateApi=new(_templateHttp);var paths=new TemplateCachePaths(Path.Combine(ApplicationStoragePaths.Root,"templates"));
        _templateCache=new(paths);_templateDownloader=new(_templateHttp,_templateApi,_templateCache,paths);
    }
    public async Task LoadTemplatesAsync()
    {
        EnsureTemplateServices();_templateCatalogOperation?.Cancel();
        using var operation=new CancellationTokenSource();_templateCatalogOperation=operation;
        try
        {
            TemplateStatus="Загрузка каталога шаблонов…";
            IReadOnlyList<TemplateCategory> categories;
            try
            {
                categories=await _templateApi!.GetAutoFrameCategoriesAsync(operation.Token);
                await _templateCache!.SaveCategoriesAsync(categories,operation.Token);
            }
            catch(Exception e) when(e is HttpRequestException or TaskCanceledException)
            {
                operation.Token.ThrowIfCancellationRequested();categories=await _templateCache!.LoadCategoriesAsync(operation.Token);
                if(categories.Count==0)throw new InvalidOperationException("Каталог недоступен. Проверьте подключение к интернету.",e);
            }
            operation.Token.ThrowIfCancellationRequested();TemplateCategories.Clear();
            foreach(var c in categories.OrderBy(c=>c.OrderIndex))TemplateCategories.Add(c);
            SelectedTemplateCategory=TemplateCategories.FirstOrDefault();
            TemplateStatus=categories.Count==0?"Сервер не вернул шаблоны":_activeTemplate is null?"Выберите шаблон":$"Применён «{_activeTemplate.Name}»";
            if(SelectedTemplateCategory is not null)await LoadTemplateCategoryAsync();
        }
        catch(OperationCanceledException){}
        catch(Exception e){TemplateStatus=e.Message;}
        finally{if(ReferenceEquals(_templateCatalogOperation,operation))_templateCatalogOperation=null;}
    }
    public async Task LoadTemplateCategoryAsync()
    {
        if(SelectedTemplateCategory is not {} category)return;
        EnsureTemplateServices();_templateItemsOperation?.Cancel();
        using var operation=new CancellationTokenSource();_templateItemsOperation=operation;
        try
        {
            TemplateStatus="Загрузка шаблонов…";IReadOnlyList<TemplateItemData> items;
            try{items=await _templateApi!.GetAutoFrameItemsAsync(category.Id,operation.Token);await _templateCache!.SaveCategoryItemsAsync(category.Id,items,operation.Token);}
            catch(Exception e) when(e is HttpRequestException or TaskCanceledException)
            {
                operation.Token.ThrowIfCancellationRequested();items=await _templateCache!.LoadCategoryItemsAsync(category.Id,operation.Token);
                if(items.Count==0)throw new InvalidOperationException("Шаблоны этой категории недоступны.",e);
            }
            operation.Token.ThrowIfCancellationRequested();foreach(var old in Templates)old.Dispose();Templates.Clear();
            foreach(var item in items)Templates.Add(new(item));
            TemplateStatus=items.Count==0?"В категории пока нет шаблонов":_activeTemplate is null?"Выберите шаблон":$"Применён «{_activeTemplate.Name}»";
            foreach(var choice in Templates.ToArray())
            {
                operation.Token.ThrowIfCancellationRequested();
                var cached=await Task.Run(()=>_templateDownloader!.TryLoadCachedAsync(choice.Item,operation.Token),operation.Token);
                choice.SetCacheState(cached?.IsUsable==true,cached is not null);
                choice.RefreshCaption(_activeTemplate?.TemplateId);
            }
            // These are only catalog covers; no template is marked applied here.
            foreach(var choice in Templates.ToArray())
            {
                operation.Token.ThrowIfCancellationRequested();
                string? url=choice.Item.Cover;if(string.IsNullOrWhiteSpace(url))continue;
                try
                {
                    string folder=Path.Combine(ApplicationStoragePaths.Cache,"template-covers");Directory.CreateDirectory(folder);
                    string path=Path.Combine(folder,choice.Item.Id+".image");
                    if(!File.Exists(path))
                    {
                        using var response=await _templateHttp.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,operation.Token);response.EnsureSuccessStatusCode();
                        await response.Content.LoadIntoBufferAsync(4*1024*1024,operation.Token);
                        byte[] bytes=await response.Content.ReadAsByteArrayAsync(operation.Token);
                        await File.WriteAllBytesAsync(path,bytes,operation.Token);
                    }
                    try{choice.SetCover(new Bitmap(path));}
                    catch{if(File.Exists(path))File.Delete(path);throw;}
                }
                catch(Exception e) when(e is not OperationCanceledException){/* A failed cover must not hide a usable template. */}
            }
        }
        catch(OperationCanceledException){}
        catch(Exception e){TemplateStatus=e.Message;}
        finally{if(ReferenceEquals(_templateItemsOperation,operation))_templateItemsOperation=null;}
    }
    public async Task DownloadTemplateAsync(TemplateChoiceViewModel? choice)
    {
        if(choice is null||IsBusy||!HasRenderedMontage)return;EnsureTemplateServices();_templateDownloadOperation?.Cancel();
        using var operation=new CancellationTokenSource();_templateDownloadOperation=operation;IsTemplateDownloading=true;choice.IsProcessing=true;bool rendering=false;
        try
        {
            choice.Caption=choice.IsCached?"Проверка ресурсов…":"Загрузка…";TemplateStatus=$"Подготовка «{choice.Name}»";
            var progress=new Progress<double>(fraction=>
            {
                if(!choice.IsCached&&ReferenceEquals(_templateDownloadOperation,operation)&&!operation.IsCancellationRequested)choice.Caption=$"Загрузка {(int)(fraction*100)}%";
            });
            var bundle=await _templateDownloader!.DownloadAsync(choice.Item,progress,operation.Token);
            operation.Token.ThrowIfCancellationRequested();
            choice.SetCacheState(bundle?.IsUsable==true,bundle is not null);
            if(bundle?.IsUsable!=true)
            {
                var missing=bundle?.Details is {} details
                    ?new TemplateIntegrityValidator(new TemplateCachePaths(Path.Combine(ApplicationStoragePaths.Root,"templates"))).GetMissingMeisheFiles(details)
                    :Array.Empty<string>();
                string? file=missing.FirstOrDefault(p=>!p.EndsWith(".lic",StringComparison.OrdinalIgnoreCase));
                throw new InvalidDataException(file is null
                    ?$"Ресурсы шаблона «{choice.Name}» не прошли проверку ({bundle?.Status})."
                    :$"Комплект «{choice.Name}» неполон: отсутствует или повреждён {Path.GetFileName(file)} (код {bundle?.Status}).");
            }
            if(_activeMontage is null||_montageSource is null)throw new InvalidOperationException("Сначала создайте монтаж.");
            var selected=Media.FirstOrDefault(m=>m.Bundle?.RecordingKey==_montageSource.RecordingKey)
                ??throw new InvalidOperationException("Исходная запись монтажа недоступна.");
            var timeline=MobileMontageSoundtracks.ApplyTemplate(_activeMontage,bundle,choice.Name);
            var plan=MobileMeisheTemplatePlan.Create(choice.Item,bundle,new TemplateCachePaths(Path.Combine(ApplicationStoragePaths.Root,"templates")),timeline,_activeTemplate);
            StopPreview();BeginOperation();rendering=true;Status=$"Применение шаблона «{choice.Name}»…";Stage="Подготовка эффектов";WorkspaceStage=AutoEditWorkspaceStage.Synthesizing;SynthesisProgress=0;
            using var linked=CancellationTokenSource.CreateLinkedTokenSource(operation.Token,_operation!.Token);
            choice.Caption="Применение…";TemplateStatus=$"Применение «{choice.Name}»";
            var options=MediaSdkOptions.Discover() with{FrameWorkspaceDirectory=Path.Combine(ApplicationStoragePaths.Work,"template-render")};
            await PrepareMontagePreviewAsync(selected,timeline,options,linked.Token,plan,_montageAnalysisRevision);
            choice.Caption="Применён";TemplateStatus=$"Применён «{choice.Name}»";
        }
        catch(OperationCanceledException){if(ReferenceEquals(_templateDownloadOperation,operation))choice.Caption="Загрузка отменена";}
        catch(Exception e){if(ReferenceEquals(_templateDownloadOperation,operation)){choice.Caption="Повторить";TemplateStatus=e.Message;}}
        finally{choice.IsProcessing=false;choice.RefreshCaption(_activeTemplate?.TemplateId);foreach(var other in Templates)other.RefreshCaption(_activeTemplate?.TemplateId);if(rendering){EndOperation();WorkspaceStage=AutoEditWorkspaceStage.Editor;}if(ReferenceEquals(_templateDownloadOperation,operation)){_templateDownloadOperation=null;IsTemplateDownloading=false;}}
    }
    private void DisposeTemplates()
    {
        _templateCatalogOperation?.Cancel();_templateItemsOperation?.Cancel();_templateDownloadOperation?.Cancel();
        foreach(var choice in Templates)choice.Dispose();_templateHttp.Dispose();
    }
}
public sealed class TemplateChoiceViewModel(TemplateItemData item):ViewModelBase,IDisposable
{
    private string _caption="Проверка…";private bool _hasDownload;private Bitmap? _cover;private bool _disposed;
    public bool IsCached {get;private set;}
    public bool IsProcessing {get;set;}
    public void SetCacheState(bool ready,bool downloaded){IsCached=ready;_hasDownload=downloaded;}
    public void RefreshCaption(long? activeTemplateId){if(!_disposed&&!IsProcessing)Caption=Item.Id==activeTemplateId?"Применён":IsCached?"Применить":_hasDownload?"Восстановить":"Загрузить";}
    public TemplateItemData Item {get;}=item;
    public string Name=>Item.Name??Item.Id.ToString();
    public string Caption {get=>_caption;set=>SetProperty(ref _caption,value);}
    public Bitmap? Cover=>_cover;
    public void SetCover(Bitmap value){if(_disposed){value.Dispose();return;}_cover?.Dispose();_cover=value;RaisePropertyChanged(nameof(Cover));}
    public void Dispose(){_disposed=true;_cover?.Dispose();_cover=null;}
}
