using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.Stitching;

/// <summary>Require actual SDK feature confirmation; never label TEMPLATE output as AI/fusion.</summary>
public static class OutputStitchingReceipt
{
    public static void Validate(string json,int width,int height,int frames)
    {
        if(string.IsNullOrWhiteSpace(json)||json.Length>16384)throw new InvalidDataException("Нет подтверждения AI-сшивки.");
        try {
            var document=StrictJson.Parse(json);var r=document;
            if(r.Required("profileId").StringValue()!="x3-output-aiflow-fusion-v1"||!r.Required("aiStitch").BooleanValue()||
               !r.Required("imageFusion").BooleanValue()||r.Required("renderWidth").Int32Value()!=width||
               r.Required("renderHeight").Int32Value()!=height||r.Required("completedFrameCount").Int32Value()!=frames)
                throw new InvalidDataException("SDK не подтвердил AI-сшивку и смешивание линз.");
        }catch(Exception e) when(e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException){throw new InvalidDataException("Повреждено подтверждение AI-сшивки.",e);}
    }
}
