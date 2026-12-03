using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MobileCompat.FlatBuffers;
internal static class ApeiSfovNativeCheck
{
    internal static int Run(string fixture, bool statusMap = false)
    {
        var document=StrictJson.Parse(File.ReadAllBytes(fixture));int count=0;
        foreach(var row in document.Required("rows").ArrayItems())
        {
            var view=row.Required("storedView").ArrayItems().Select(v=>v.SingleValue()).ToArray();var box=row.Required("box").ArrayItems().Select(v=>v.DoubleValue()).ToArray();
            MobilePanoMainProposal Track(string range,bool stored)
            {
                var p=new MobilePanoMainProposal(stored?101:17,1280,640,30){VideoName="input.insv"};var limits=row.Required(range).ArrayItems().Select(v=>v.Int32Value()).ToArray();
                for(int frame=limits[0];frame<=limits[1];frame++)
                {
                    var position=p.Append(frame,new(box[0],box[1],box[2],box[3]),"Rider",3,new Dictionary<int,float>(),false,[]);
                    if(stored)
                    {
                        var values=(float[])view.Clone();values[0]=(float)(frame/30d*1000d);
                        p.ReplacePositions(p.Positions.Take(p.Positions.Count-1).Append(position with{StoredRenderView=new MobilePanoStoredRenderView(true,frame,Array.AsReadOnly(values))}));
                    }
                }
                return p;
            }
            string activity=row.Required("activity").StringValue()!;
            var a=Track("rangeA",true);var b=Track("rangeB",false);
            var left=new MobilePanoFilterShot(101,a,activity,"apei_focus",2,2);
            var right=new MobilePanoFilterShot(statusMap?row.Required("ordinaryId").Int32Value():17,b,activity,row.Required("category").StringValue()!,2,2);
            var actual=MobilePanoApeiViewOverlap.Compare(left,right);
            Equal(row.Required("returnS0S1S2").ArrayItems().Select(v=>v.SingleValue()),new[]{actual.Seconds,actual.Coverage,actual.Similarity});
            if(statusMap)
            {
                var map=MobilePanoApeiViewOverlap.BuildStatusMap([left],Enumerable.Repeat(right,row.Required("ordinaryCount").Int32Value()).ToArray());
                var expected=row.Required("statusMap").ObjectProperties().ToArray();
                Equal(expected.Length,map.Count);
                foreach(var outer in expected)
                {
                    var inner=map[int.Parse(outer.Name,System.Globalization.CultureInfo.InvariantCulture)];
                    var entries=outer.Value.ObjectProperties().ToArray();Equal(entries.Length,inner.Count);
                    foreach(var entry in entries)
                    {
                        var v=inner[int.Parse(entry.Name,System.Globalization.CultureInfo.InvariantCulture)];
                        Equal(entry.Value.ArrayItems().Select(x=>x.SingleValue()),new[]{v.Seconds,v.Coverage,v.Similarity});
                    }
                }
            }
            count++;
        }
        Equal(48,count);Console.WriteLine(statusMap ? "PASS Native AOT 48 original bidirectional status maps / sentinel / empty / duplicate entries" : "PASS Native AOT 48 original SFov matches / exact triple / stored views / categories");return 0;
    }
    private static void Check(bool value,string message){if(!value)throw new InvalidDataException(message);}
    private static void Equal<T>(T expected,T actual){if(expected is System.Collections.IEnumerable left&&actual is System.Collections.IEnumerable right&&expected is not string){if(!left.Cast<object>().SequenceEqual(right.Cast<object>()))throw new InvalidDataException("Sequence mismatch");return;}if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new InvalidDataException($"Expected {expected}; actual {actual}");}
    private static void Equal<T>(IEnumerable<T> expected,IEnumerable<T> actual){if(!expected.SequenceEqual(actual))throw new InvalidDataException("Sequence mismatch");}
}
