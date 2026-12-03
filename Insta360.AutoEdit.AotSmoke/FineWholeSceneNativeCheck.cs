using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
internal static class FineWholeSceneNativeCheck
{
    internal static int Run(string fixture,int expectedCount=112)
    {
        var doc=StrictJson.Parse(File.ReadAllText(fixture));int count=0;
        foreach(var row in doc.Required("rows").ArrayItems())
        {
            string activity=row.TryProperty("activity",out var scene)?scene.StringValue()!:row.Required("riding").BooleanValue()?"riding":"travel";
            string shotActivity=row.TryProperty("activity",out _)?activity:"riding";
            bool onChest=row.TryProperty("onChest",out var chest)&&chest.BooleanValue();
            bool withHero=row.Required("withHero").BooleanValue();
            MobilePanoMainProposal Track(int ident,int begin,int end,float score,IReadOnlyList<float> histogram)
            {var p=new MobilePanoMainProposal(ident,1280,640,5){VideoName="input.insv"};for(int f=begin;f<=end;f++)p.Append(f,new(100,200,100,100),"input.insv",score,withHero?new Dictionary<int,float>{{6,1},{7,8.125f}}:row.TryProperty("activity",out _)?new Dictionary<int,float>{{99,1},{7,8.125f}}:new Dictionary<int,float>{{7,8.125f}},false,histogram,auxiliaryScore:.25f,forward:ident==-6);return p;}
            var forward=Track(-3,0,1999,3,[]);
            var pools=row.Required("inputs").ArrayItems().Select(pool=>(IReadOnlyList<MobilePanoFilterShot>)pool.ArrayItems().Select(r=>
            {var p=Track(r.Required("proposalId").Int32Value(),r.Required("begin").Int32Value(),r.Required("end").Int32Value(),r.Required("score").SingleValue(),r.Required("histogram").ArrayItems().Select(v=>v.SingleValue()).ToArray());return new MobilePanoFilterShot(r.Required("id").Int32Value(),p,shotActivity,r.Required("category").StringValue()!,r.Required("priority").Int32Value(),MobilePanoFilterShotCore.Duration(p)){AssociatedCategory=r.TryProperty("associated",out var associated)?associated.StringValue()!:string.Empty};}).ToArray()).ToArray();
            var source=new MobilePanoFilterShot(902,forward,shotActivity,"forward_orient",2,400);
            var raw=new MobilePanoFilterShotCoreResult(new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>{{"forward_orient",new[]{source}}},new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>());
            var rawShots=pools.SelectMany(p=>p).ToDictionary(s=>s.Id);rawShots.Add(902,source);
            if(withHero){var hero=new MobilePanoFilterShot(901,Track(-6,0,1999,3,[]),shotActivity,"hero",2,400);rawShots.Add(901,hero);raw=new(new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>{{"forward_orient",new[]{source}},{"hero",new[]{hero}}},raw.Secondary);}
            var prepared=MobileAutoFrameFinePreparation.Prepare(new(pools[0],pools[1],pools[2],pools[3]),raw,new Dictionary<int,MobilePanoMainProposal>{{-3,forward}},activity,onChest);
            int reads=0;uint Seed()=>BitConverter.ToUInt32(Convert.FromHexString(row.Required("entropy").ArrayItem(reads++).StringValue()!));
            var core=MobileAutoFrameFineCore.Select(prepared,activity,row.Required("firstCut").BooleanValue(),row.Required("fixed").BooleanValue(),Seed,onChest:onChest,hasSourcePrimaryApei:pools[1].Count>0);
            var actual=MobileAutoFrameFineCompletion.Complete(core,raw,rawShots,new Dictionary<int,MobilePanoMainProposal>{{-3,forward}},activity,row.Required("firstCut").BooleanValue(),keepStatic:row.Required("keepStatic").BooleanValue(),fixedChoices:row.Required("fixed").BooleanValue(),entropy:Seed,onChest:onChest);
            Equal(row.Required("entropy").ArrayCount(),reads);Equal(row.Required("maxSeconds").SingleValue(),core.MaximumSeconds);
            var expected=row.Required("output").ArrayItems().ToArray();Check(expected.Length==actual.Count,$"case {count}: expected {string.Join(",",expected.Select(r=>r.Required("id").Int32Value()))}; actual {string.Join(",",actual.Select(r=>r.Id))}");
            for(int i=0;i<expected.Length;i++){Equal(expected[i].Required("id").Int32Value(),actual[i].Id);Equal(expected[i].Required("duration").SingleValue(),actual[i].Duration);Equal(expected[i].Required("category").StringValue(),actual[i].Category);Equal(expected[i].Required("priority").Int32Value(),actual[i].Priority);Equal(expected[i].Required("shotType").Int32Value(),actual[i].ShotType);Equal(expected[i].Required("renderSpeed").SingleValue(),actual[i].Proposal.RenderSpeed);Equal(expected[i].Required("frames").ArrayItems().Select(v=>v.Int32Value()),actual[i].Proposal.Positions.Select(v=>v.FrameIndex));}count++;
        }
        Equal(expectedCount,count);
        Console.WriteLine($"PASS Native AOT {count} original whole FineShots plans through return");
        return 0;
    }
    private static void Check(bool value,string message){if(!value)throw new InvalidDataException(message);}
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new InvalidDataException($"Expected {expected}; actual {actual}");}
    private static void Equal<T>(IEnumerable<T> expected,IEnumerable<T> actual){if(!expected.SequenceEqual(actual))throw new InvalidDataException("Sequence mismatch");}
}
