using System.Net;
using System.Text;
using Insta360.AutoEdit.MobileCompat.Templates;
internal static class MusicRecommendationNativeCheck
{
    internal static async Task<int> Run(string fixture)
    {
        var handler=new Handler(await File.ReadAllTextAsync(fixture));using var http=new HttpClient(handler);
        var response=await new MusicLibraryApiClient(http).RecommendedAsync("riding_autoedit");
        if(response.Items.Count!=11||response.Items[0].MusicIdString!="23715"||response.Items[0].MusicSource!="server"||response.Items[0].AuditionBegin!=100||response.Items[0].Duration!=159)
            throw new InvalidDataException("Official recommendation envelope differs.");
        if(handler.Uri?.PathAndQuery!="/app/service/music/recommend?tag=riding_autoedit&musicSource=all")throw new InvalidDataException("Original request contract differs.");
        Console.WriteLine("PASS native Json.NET official music recommendations:11items, data.musics, opaqueID/source, audition100/duration159; transport only, no initial selection integration claimed");return 0;
    }
    private sealed class Handler(string body):HttpMessageHandler
    {
        internal Uri? Uri;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();Uri=request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(body,Encoding.UTF8,"application/json")});
        }
    }
}