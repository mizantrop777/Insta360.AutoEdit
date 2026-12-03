using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
internal static class SourceApeiNativeCheck
{
    internal static int Run(string fixture)
    {
        int count=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(fixture)).Required("rows").ArrayItems())
        {
            var maps=new[]{new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>(),new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>()};
            foreach(var group in row.Required("inputs").ArrayItems().GroupBy(v=>(Map:v.Required("map").Int32Value(),Category:v.Required("category").StringValue()!)))
            {
                var shots=new List<MobilePanoFilterShot>();
                foreach(var v in group)
                {
                    int id=v.Required("id").Int32Value();var p=new MobilePanoMainProposal(v.Required("proposalId").Int32Value(),1280,640,30){VideoName="input.insv"};
                    foreach(var f in v.Required("frames").ArrayItems())p.Append(f.Int32Value(),new(100,200,100,80),"input.insv",3,new Dictionary<int,float>(),false,[]);
                    var s=new MobilePanoFilterShot(id,p,"riding",group.Key.Category,0,MobilePanoFilterShotCore.Duration(p)){AssociatedCategory=v.Required("associated").StringValue()!};
                    if(row.Required("selected").BooleanValue()&&id%3==0)s.Pick();else s.UnPick();shots.Add(s);
                }
                maps[group.Key.Map][group.Key.Category]=shots;
            }
            var actual=MobileAutoFrameSourceSelector.Select(new(maps[0],maps[1]),row.Required("firstCut").BooleanValue(),row.Required("onChest").BooleanValue());
            var pools=new[]{actual.Primary,actual.PrimaryApei,actual.Secondary,actual.SecondaryApei};int pool=0;
            foreach(var expected in row.Required("pools").ArrayItems())
            {
                var values=expected.ArrayItems().ToArray();if(values.Length!=pools[pool].Count)throw new InvalidDataException($"Pool count case{count}/{pool}: {values.Length} vs {pools[pool].Count}");
                for(int i=0;i<values.Length;i++)
                {
                    var e=values[i];var s=pools[pool][i];
                    if(e.Required("id").Int32Value()!=s.Id||e.Required("category").StringValue()!=s.Category||e.Required("associated").StringValue()!=s.AssociatedCategory||e.Required("priority").Int32Value()!=s.Priority||e.Required("picked").BooleanValue()!=s.Picked||!e.Required("frames").ArrayItems().Select(f=>f.Int32Value()).SequenceEqual(s.Proposal.Positions.Select(f=>f.FrameIndex)))
                        throw new InvalidDataException($"Source pool mismatch case{count}/{pool}/{i}, native ID{e.Required("id")} own ID{s.Id}.");
                }
                pool++;
            }
            count++;
        }
        if(count!=64)throw new InvalidDataException("Expected 64 source-pool controls.");
        Console.WriteLine("PASS 64 whole original nonempty APEI source pools / firstCut / reedit / picks / OnChest remap");return 0;
    }
}
