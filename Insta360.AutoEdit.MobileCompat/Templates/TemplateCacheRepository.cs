using Newtonsoft.Json;

namespace Insta360.AutoEdit.MobileCompat.Templates;

public sealed class TemplateCacheRepository(TemplateCachePaths paths)
{
    public Task SaveCategoriesAsync(IReadOnlyList<TemplateCategory> values,CancellationToken token=default)=>
        SaveCatalogAsync(paths.GetCategoriesPath(),values.ToList(),TemplateJsonContracts.Default.ListTemplateCategory,token);
    public Task SaveCategoryItemsAsync(int categoryId,IReadOnlyList<TemplateItemData> values,CancellationToken token=default)=>
        SaveCatalogAsync(paths.GetCategoryItemsPath(categoryId),values.ToList(),TemplateJsonContracts.Default.ListTemplateItemData,token);
    public Task<List<TemplateCategory>> LoadCategoriesAsync(CancellationToken token=default)=>
        LoadCatalogAsync(paths.GetCategoriesPath(),TemplateJsonContracts.Default.ListTemplateCategory,token);
    public Task<List<TemplateItemData>> LoadCategoryItemsAsync(int categoryId,CancellationToken token=default)=>
        LoadCatalogAsync(paths.GetCategoryItemsPath(categoryId),TemplateJsonContracts.Default.ListTemplateItemData,token);
    private static async Task SaveCatalogAsync<T>(string path,T value,TemplateWireContract<T> type,CancellationToken token)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            await File.WriteAllBytesAsync(temporary,TemplateJsonCodec.SerializeToUtf8Bytes(value,type),token).ConfigureAwait(false);
            File.Move(temporary,path,true);
        }
        finally{if(File.Exists(temporary))File.Delete(temporary);}
    }
    private static async Task<List<T>> LoadCatalogAsync<T>(string path,TemplateWireContract<List<T>> type,CancellationToken token)
    {
        if(!File.Exists(path))return [];
        await using var stream=File.OpenRead(path);
        return await TemplateJsonCodec.DeserializeAsync(stream,type,token).ConfigureAwait(false)??[];
    }

    public async Task SaveServerDataAsync(
        TemplateItemData template,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(template);
        paths.EnsureTemplateFolder(template.Id);
        await using FileStream stream = File.Create(paths.GetServerJsonPath(template.Id));
        await TemplateJsonCodec.SerializeAsync(
            stream,
            template,
            TemplateJsonContracts.Default.TemplateItemData,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task SaveDetailsAsync(
        long templateId,
        TemplateEffectData details,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(details);
        paths.EnsureTemplateFolder(templateId);
        await using FileStream stream = File.Create(paths.GetDetailJsonPath(templateId));
        await TemplateJsonCodec.SerializeAsync(
            stream,
            details,
            TemplateJsonContracts.Default.TemplateEffectData,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<TemplateItemData?> LoadServerDataAsync(
        long templateId,
        CancellationToken cancellationToken = default)
    {
        string path = paths.GetServerJsonPath(templateId);
        if (!File.Exists(path))
        {
            return null;
        }

        await using FileStream stream = File.OpenRead(path);
        return await TemplateJsonCodec.DeserializeAsync(
            stream,
            TemplateJsonContracts.Default.TemplateItemData,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<TemplateEffectData?> LoadDetailsAsync(
        long templateId,
        CancellationToken cancellationToken = default)
    {
        string path = paths.GetDetailJsonPath(templateId);
        if (!File.Exists(path))
        {
            return null;
        }

        await using FileStream stream = File.OpenRead(path);
        return await TemplateJsonCodec.DeserializeAsync(
            stream,
            TemplateJsonContracts.Default.TemplateEffectData,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task SaveMusicInfoAsync(
        long templateId,
        long musicId,
        MusicItemResult music,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(music);
        paths.EnsureTemplateFolder(templateId);
        await using FileStream stream = File.Create(paths.GetBgmInfoPath(templateId, musicId));
        await TemplateJsonCodec.SerializeAsync(
            stream,
            music,
            TemplateJsonContracts.Default.MusicItemResult,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<MusicItemResult?> LoadMusicInfoAsync(
        long templateId,
        long musicId,
        CancellationToken cancellationToken = default)
    {
        string path = paths.GetBgmInfoPath(templateId, musicId);
        if (!File.Exists(path))
        {
            return null;
        }

        await using FileStream stream = File.OpenRead(path);
        return await TemplateJsonCodec.DeserializeAsync(
            stream,
            TemplateJsonContracts.Default.MusicItemResult,
            cancellationToken).ConfigureAwait(false);
    }
}
