using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
internal static class ApeiSegmentsNativeCheck
{
    internal static int Run(string fixture)
    {
        var document=StrictJson.Parse(File.ReadAllBytes(fixture));int count=0;
        foreach(var row in document.Required("rows").ArrayItems())
        {
            var inputs=row.Required("inputs").ArrayItems().Select((value,index)=>
            {
                var proposal=new MobilePanoMainProposal(value.Required("proposalId").Int32Value(),1280,640,30){VideoName="input.insv"};
                foreach(var frame in value.Required("frames").ArrayItems())proposal.Append(frame.Int32Value(),new(100+index,200,100,80),"input.insv",3,new Dictionary<int,float>(),false,[]);
                return new MobilePanoApeiSegmentInput(proposal,value.Required("category").StringValue()!,value.Required("firstFlag").BooleanValue(),value.Required("secondFlag").BooleanValue());
            }).ToArray();
            var result=MobilePanoFilterApeiSegments.Extract(inputs,row.Required("activity").StringValue()!,row.Required("nextShotId").Int32Value());
            var pools=new[]{result.Landscape,result.Focus};int accepted=0;
            for(int pool=0;pool<2;pool++)
            {
                var expected=row.Required("output").ArrayItem(pool).ArrayItems().ToArray();Equal(expected.Length,pools[pool].Count);
                for(int i=0;i<expected.Length;i++)
                {
                    var value=expected[i];var actual=pools[pool][i];var shot=actual.Shot;accepted++;
                    Equal(value.Required("id").Int32Value(),shot.Id);Equal(value.Required("proposalId").Int32Value(),shot.Proposal.Id);
                    Equal(value.Required("activity").StringValue(),shot.Activity);Equal(value.Required("category").StringValue(),shot.Category);Equal(value.Required("associated").StringValue(),shot.AssociatedCategory);
                    Equal(value.Required("priority").Int32Value(),shot.Priority);Equal(value.Required("duration").SingleValue(),shot.Duration);Equal(value.Required("picked").BooleanValue(),shot.Picked);Equal(value.Required("editStatus").BooleanValue(),shot.IsEdited);
                    Equal(value.Required("frames").ArrayItems().Select(v=>v.Int32Value()),shot.Proposal.Positions.Select(p=>p.FrameIndex));
                    Equal(value.Required("flags").ArrayItems().Select(v=>v.Int32Value()),new[]{actual.IsCompose?1:0,actual.IsAsteroid?1:0,actual.IsApeiShot?1:0,actual.IsLowScore?1:0,shot.IsStatic?1:0});
                    Check(ReferenceEquals(actual,result.RawShots[shot.Id]),"raw shot identity");Check(!ReferenceEquals(shot.Proposal,result.RawProposals[shot.Proposal.Id]),"independent proposal");
                }
            }
            Equal(accepted,result.RawShots.Count);Equal(row.Required("nextShotId").Int32Value()+accepted,result.NextShotId);count++;
        }
        Equal(24,count);Console.WriteLine("PASS Native AOT 24 original APEI extraction controls / flags / scene gates / every frame");return 0;
    }
    private static void Check(bool value,string message){if(!value)throw new InvalidDataException(message);}
    private static void Equal<T>(T expected,T actual){if(expected is System.Collections.IEnumerable left&&actual is System.Collections.IEnumerable right&&expected is not string){if(!left.Cast<object>().SequenceEqual(right.Cast<object>()))throw new InvalidDataException("Sequence mismatch");return;}if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new InvalidDataException($"Expected {expected}; actual {actual}");}
    private static void Equal<T>(IEnumerable<T> expected,IEnumerable<T> actual){if(!expected.SequenceEqual(actual))throw new InvalidDataException("Sequence mismatch");}
}
