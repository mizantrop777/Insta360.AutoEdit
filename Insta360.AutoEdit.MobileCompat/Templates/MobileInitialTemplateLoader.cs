namespace Insta360.AutoEdit.MobileCompat.Templates;
public sealed record MobileInitialTemplateSelection(TemplateItemData Item,MobileTemplateBundle Bundle);
/// <summary>Fresh PanoAutoFrame project prefetch. Begin before generateFilm, then
/// await the existing job with a10second budget during preview initialization.
/// Saved-project restoration and manual template selection use separate paths.</summary>
public sealed class MobileInitialTemplateLoader(TemplateApiClient api,TemplateResourceDownloader downloader)
{
    public static readonly TimeSpan PreviewWaitBudget=TimeSpan.FromSeconds(10);
    public async Task<MobileInitialTemplateSelection?> StartAsync(CancellationToken token=default)
    {
        try
        {
            var item=await api.GetAutoFrameRandomAsync(token).ConfigureAwait(false);
            if(item is null)return null;
            var bundle=await downloader.DownloadAsync(item,null,token).ConfigureAwait(false);
            return bundle?.IsUsable==true?new(item,bundle):null;
        }
        catch(OperationCanceledException)when(!token.IsCancellationRequested){return null;}
        catch(Exception error)when(error is HttpRequestException or TemplateApiException or InvalidDataException or IOException or Newtonsoft.Json.JsonException){return null;}
    }
    public static async Task<MobileInitialTemplateSelection?> WaitForPreviewAsync(Task<MobileInitialTemplateSelection?> prefetch,
        CancellationToken token=default)
    {
        try{return await prefetch.WaitAsync(PreviewWaitBudget,token).ConfigureAwait(false);}
        catch(TimeoutException){return null;}
    }
}
