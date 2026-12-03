using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Newtonsoft.Json.Linq;
internal static class MusicHighlightNativeCheck
{
    internal static int Run(string fixture)
    {
        var root=StrictJson.Parse(File.ReadAllText(fixture));int count=0,trackers=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var actual=MobileAutoFrameMusicHighlight.Find(Floats(row.Required("values")),Floats(row.Required("times")),row.Required("duration").SingleValue(),row.Required("window").SingleValue(),row.Required("percent").SingleValue());
            Equal(row,actual);count++;
        }
        foreach(var row in root.Required("trackerRows").ArrayItems())
        {
            int status=MobileAutoFrameMusicHighlight.Track(Floats(row.Required("values")),row.Required("window").SingleValue(),out var actual,row.Required("rate").Int32Value(),row.Required("frame").Int32Value(),row.Required("hop").Int32Value());
            if(status!=row.Required("status").Int32Value())throw new InvalidDataException("Original tracker status differs.");
            if(status==0)Equal(row,actual);trackers++;
        }
        if(count!=256||trackers!=28)throw new InvalidDataException("Original highlight coverage differs.");
        Console.WriteLine($"PASS actual NativeAOT original RMS highlight:{count}, wholePCMTracker:{trackers}; exact interval/status, not phone decoder or MNN parity");return 0;
    }
    private static void Equal(JToken row,(float Start,float End) actual)
    {
        if(actual.Start!=row.Required("interval").ArrayItem(0).SingleValue()||actual.End!=row.Required("interval").ArrayItem(1).SingleValue())throw new InvalidDataException("Original highlight interval differs: "+row.Required("case").CompactJson());
    }
    private static float[] Floats(JToken value)=>value.ArrayItems().Select(v=>v.SingleValue()).ToArray();
}
