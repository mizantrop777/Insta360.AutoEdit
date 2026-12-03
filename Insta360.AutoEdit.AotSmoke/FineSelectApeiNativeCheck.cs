using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
internal static class FineSelectApeiNativeCheck
{
    internal static int Run(string fixture)
    {
        int count=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(fixture)).Required("rows").ArrayItems())
        {
            var input=new List<IReadOnlyList<MobilePanoFilterShot>>();
            foreach(var pool in row.Required("inputs").ArrayItems())
            {
                var shots=new List<MobilePanoFilterShot>();
                foreach(var v in pool.ArrayItems())
                {
                    int id=v.Required("id").Int32Value();var p=new MobilePanoMainProposal(v.Required("proposalId").Int32Value(),1280,640,30){VideoName="input.insv"};
                    foreach(var f in v.Required("frames").ArrayItems())p.Append(f.Int32Value(),new(100,200,100,80),"input.insv",3,new Dictionary<int,float>(),false,[]);
                    var s=new MobilePanoFilterShot(id,p,"riding",v.Required("category").StringValue()!,v.Required("priority").Int32Value(),MobilePanoFilterShotCore.Duration(p)){AssociatedCategory=v.Required("associated").StringValue()!};
                    if(v.Required("picked").BooleanValue())s.Pick();shots.Add(s);
                }
                input.Add(shots);
            }
            var actual=MobileAutoFrameFineSelection.Select(new(input[0],input[1],input[2],input[3]));
            var pools=new[]{actual.Primary,actual.PrimaryApei,actual.Secondary,actual.SecondaryApei};int poolIndex=0;
            foreach(var expected in row.Required("output").ArrayItems())
            {
                var values=expected.ArrayItems().ToArray();if(values.Length!=pools[poolIndex].Count)throw new InvalidDataException($"SelectClips count case{count}/{poolIndex}: {values.Length} vs {pools[poolIndex].Count}");
                for(int i=0;i<values.Length;i++)
                {
                    var e=values[i];var s=pools[poolIndex][i];
                    if(e.Required("id").Int32Value()!=s.Id||e.Required("category").StringValue()!=s.Category||e.Required("associated").StringValue()!=s.AssociatedCategory||e.Required("priority").Int32Value()!=s.Priority||e.Required("picked").BooleanValue()!=s.Picked||!e.Required("frames").ArrayItems().Select(f=>f.Int32Value()).SequenceEqual(s.Proposal.Positions.Select(f=>f.FrameIndex)))
                        throw new InvalidDataException($"SelectClips mismatch case{count}/{poolIndex}/{i}, native ID{e.Required("id")} own ID{s.Id}.");
                }
                poolIndex++;
            }
            count++;
        }
        if(count!=64)throw new InvalidDataException("Expected 64 SelectClips controls.");
        Console.WriteLine("PASS 64 whole original nonempty APEI SelectClips / HandleShots / temporal overlap / associated categories / priorities");return 0;
    }
}
