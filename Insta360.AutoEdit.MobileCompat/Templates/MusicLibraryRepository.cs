using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
namespace Insta360.AutoEdit.MobileCompat.Templates;
public sealed record MusicLibraryLoad<T>(T Value,bool FromCache,string? RefreshError);
/// <summary>Own metadata/download cache; input videos and template files are never changed.</summary>
public sealed class MusicLibraryRepository(string folder,MusicLibraryApiClient api,HttpClient downloads)
{
    private readonly string _root=Path.GetFullPath(folder);
    public string LocalPath(MusicInfo item)=>Path.Combine(_root,"tracks",Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(MusicLibraryText.Source(item)+"\0"+MusicLibraryText.Id(item))))+".audio");
    public bool IsDownloaded(MusicInfo item)=>File.Exists(LocalPath(item))&&new FileInfo(LocalPath(item)).Length>0;
    public Task<MusicLibraryLoad<MusicLibraryCategories>> CategoriesAsync(CancellationToken token=default)=>LoadAsync("categories.json",()=>api.CategoriesAsync(token),TemplateJsonContracts.Default.MusicLibraryCategories,token);
    public Task<MusicLibraryLoad<MusicLibraryItems>> ItemsAsync(long category,CancellationToken token=default)=>LoadAsync("category-"+category.ToString(System.Globalization.CultureInfo.InvariantCulture)+".json",()=>api.ItemsAsync(category,token),TemplateJsonContracts.Default.MusicLibraryItems,token);
    private async Task<MusicLibraryLoad<T>> LoadAsync<T>(string file,Func<Task<T>> fetch,TemplateWireContract<T> type,CancellationToken token)
    {
        string path=Path.Combine(_root,file);
        try
        {
            var value=await fetch().ConfigureAwait(false);Directory.CreateDirectory(_root);string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{await File.WriteAllTextAsync(temp,TemplateJsonCodec.Serialize(value,type),token).ConfigureAwait(false);File.Move(temp,path,true);}
            finally{if(File.Exists(temp))File.Delete(temp);}
            return new(value,false,null);
        }
        catch(Exception e)when(!token.IsCancellationRequested&&e is HttpRequestException or TaskCanceledException or IOException)
        {
            if(!File.Exists(path))throw;
            var cached=TemplateJsonCodec.Deserialize(await File.ReadAllTextAsync(path,token).ConfigureAwait(false),type)??throw new InvalidDataException("Сохранённый музыкальный каталог повреждён.");
            return new(cached,true,e.Message);
        }
    }
    public async Task<string> DownloadAsync(MusicInfo item,IProgress<double>? progress=null,CancellationToken token=default)
    {
        if(IsDownloaded(item))return LocalPath(item);
        return await DownloadResolvedAsync(item,await api.MediaUrlAsync(item,token).ConfigureAwait(false),progress,token).ConfigureAwait(false);
    }
    public async Task<string> DownloadResolvedAsync(MusicInfo item,Uri uri,IProgress<double>? progress=null,CancellationToken token=default)
    {
        string path=LocalPath(item);if(IsDownloaded(item))return path;
        if(!uri.IsAbsoluteUri||uri.Scheme is not ("http" or "https"))throw new InvalidDataException("Invalid music download URL.");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);string temp=path+"."+Guid.NewGuid().ToString("N")+".part";
        try
        {
            using var response=await downloads.GetAsync(uri,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false);response.EnsureSuccessStatusCode();
            string? content=response.Content.Headers.ContentType?.MediaType;
            if(content is "text/html" or "application/xml" or "text/xml" or "application/json")throw new InvalidDataException("Вместо музыки сервер вернул текстовый документ.");
            await using(var input=await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false))
            await using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true))
            {
                byte[] bytes=new byte[81920];long total=0;int read;long? size=response.Content.Headers.ContentLength;
                while((read=await input.ReadAsync(bytes,token).ConfigureAwait(false))>0){await output.WriteAsync(bytes.AsMemory(0,read),token).ConfigureAwait(false);total+=read;if(size>0)progress?.Report(Math.Clamp((double)total/size.Value,0,1));}
                if(total==0)throw new InvalidDataException("Загруженный музыкальный файл пуст.");
            }
            token.ThrowIfCancellationRequested();File.Move(temp,path,true);progress?.Report(1);return path;
        }
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public void InvalidateDownloadedFile(MusicInfo item)
    {
        // This deterministic path belongs exclusively to this cache, never an imported user file.
        string path=LocalPath(item);if(File.Exists(path))File.Delete(path);
    }
}
