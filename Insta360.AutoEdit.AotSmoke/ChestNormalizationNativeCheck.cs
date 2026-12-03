using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Newtonsoft.Json.Linq;
internal static class ChestNormalizationNativeCheck
{
    internal static int Run(string fixture)
    {
        var document=StrictJson.Parse(File.ReadAllBytes(fixture));int count=0;
        foreach(var row in document.Required("rows").ArrayItems())
        {
            IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> Map(JToken value)=>value.ObjectProperties().ToDictionary(pair=>pair.Name,pair=>(IReadOnlyList<MobilePanoFilterShot>)pair.Value.ArrayItems().Select(shot=>
            {
                var proposal=new MobilePanoMainProposal(shot.Required("id").Int32Value(),1280,640,30){VideoName="source.insv"};
                foreach(var position in shot.Required("positions").ArrayItems())
                {
                    var box=position.Required("box").ArrayItems().Select(v=>v.DoubleValue()).ToArray();
                    proposal.Append(position.Required("frame").Int32Value(),new(box[0],box[1],box[2],box[3]),"",3,new Dictionary<int,float>(),false,[]);
                }
                return new MobilePanoFilterShot(shot.Required("id").Int32Value(),proposal,"riding",shot.Required("category").StringValue()!,2,MobilePanoFilterShotCore.Duration(proposal)){AssociatedCategory=shot.Required("associated").StringValue()!};
            }).ToArray());
            var before=row.Required("before");var result=MobilePanoFilterChestNormalization.Apply(new(Map(before.ArrayItem(0)),Map(before.ArrayItem(2))),Map(before.ArrayItem(1)),row.Required("onChest").BooleanValue());
            Equal(row.Required("code").Int32Value(),result.Status);
            var actual=new[]{result.Core.Primary,result.Display,result.Core.Secondary};
            for(int map=0;map<3;map++)
            {
                var expected=row.Required("after").ArrayItem(map);Equal(expected.ObjectProperties().Select(p=>p.Name).Order(),actual[map].Keys.Order());
                foreach(var pair in expected.ObjectProperties())
                {
                    var shots=actual[map][pair.Name];var values=pair.Value.ArrayItems().ToArray();Equal(values.Length,shots.Count);
                    for(int i=0;i<values.Length;i++)
                    {
                        var value=values[i];var shot=shots[i];Equal(value.Required("id").Int32Value(),shot.Id);Equal(value.Required("category").StringValue(),shot.Category);Equal(value.Required("associated").StringValue(),shot.AssociatedCategory);
                        var positions=value.Required("positions").ArrayItems().ToArray();Equal(positions.Length,shot.Proposal.Positions.Count);
                        for(int j=0;j<positions.Length;j++)
                        {
                            var box=shot.Proposal.Positions[j].Box;Equal(positions[j].Required("frame").Int32Value(),shot.Proposal.Positions[j].FrameIndex);
                            Equal(positions[j].Required("box").ArrayItems().Select(v=>v.DoubleValue()),new[]{box.X,box.Y,box.Width,box.Height});
                        }
                    }
                }
            }
            count++;
        }
        Equal(32,count);Console.WriteLine("PASS Native AOT 32 original on-chest normalization controls / every box / status");return 0;
    }
    private static void Check(bool value,string message){if(!value)throw new InvalidDataException(message);}
    private static void Equal<T>(T expected,T actual){if(expected is System.Collections.IEnumerable left&&actual is System.Collections.IEnumerable right&&expected is not string){if(!left.Cast<object>().SequenceEqual(right.Cast<object>()))throw new InvalidDataException("Sequence mismatch");return;}if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new InvalidDataException($"Expected {expected}; actual {actual}");}
    private static void Equal<T>(IEnumerable<T> expected,IEnumerable<T> actual){if(!expected.SequenceEqual(actual))throw new InvalidDataException("Sequence mismatch");}
}
