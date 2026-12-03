using Insta360.AutoEdit.MobileCompat.Pipeline;

namespace Insta360.AutoEdit.MobileCompat.Templates;

public sealed class TemplateApiProvider(
    TemplateApiClient apiClient,
    TemplateResourceDownloader downloader) : IOneClickFilmTemplateProvider
{
    public Task<TemplateItemData?> GetRecommendedTemplateAsync(
        RecommendTemplateParameters parameters,
        CancellationToken cancellationToken) =>
        apiClient.GetRecommendedTemplateAsync(parameters, cancellationToken: cancellationToken);

    public async Task<TemplateEffectData?> DownloadTemplateAndMusicAsync(
        TemplateItemData template,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        MobileTemplateBundle? bundle = await downloader.DownloadAsync(
            template,
            progress,
            cancellationToken).ConfigureAwait(false);
        return bundle?.IsUsable == true ? bundle.Details : null;
    }
}
