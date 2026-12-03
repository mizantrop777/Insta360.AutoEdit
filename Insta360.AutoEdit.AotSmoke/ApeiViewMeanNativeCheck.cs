using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
internal static class ApeiViewMeanNativeCheck
{
    internal static int Run(string fixture)
    {
        var document=StrictJson.Parse(File.ReadAllBytes(fixture));int count=0;
        foreach(var row in document.Required("rows").ArrayItems())
        {
            var pools=row.Required("inputs").ArrayItems().Select(pool=>pool.ArrayItems().Select(vector=>
            {
                var a=vector.ArrayItems().Select(v=>v.SingleValue()).ToArray();return new MobilePanoTargetRenderView(0,0,a[1],a[0],a[2],a[3],a[4],a[5]);
            }).ToArray()).ToArray();
            var actual=MobilePanoViewSimilarity.Mean(pools[0],pools[1],row.Required("weight").SingleValue());
            Check(row.Required("value").SingleValue()==actual,$"case{count}: original{row.Required("value").SingleValue():R}; actual{actual:R}");count++;
        }
        Equal(64,count);Console.WriteLine("PASS Native AOT 64 original mean FOV controls / exact floats");return 0;
    }
    private static void Check(bool value,string message="Original view mismatch"){if(!value)throw new InvalidDataException(message);}
    private static void Equal<T>(T expected,T actual){if(expected is System.Collections.IEnumerable left&&actual is System.Collections.IEnumerable right&&expected is not string){if(!left.Cast<object>().SequenceEqual(right.Cast<object>()))throw new InvalidDataException("Sequence mismatch");return;}if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new InvalidDataException($"Expected {expected}; actual {actual}");}
    private static void Equal<T>(IEnumerable<T> expected,IEnumerable<T> actual){if(!expected.SequenceEqual(actual))throw new InvalidDataException("Sequence mismatch");}
}
