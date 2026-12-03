using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
internal static class FineSceneNativeCheck
{
    internal static int Run(string directory)
    {
        foreach(var (fixture,expectedCount) in new[]{("fine-scene-core-native.json",80),("fine-generic-core-native.json",32),("fine-dedup-scenes-native.json",16)})
        {
        var doc=StrictJson.Parse(File.ReadAllText(Path.Combine(directory,fixture)));int count=0;
        foreach(var row in doc.Required("rows").ArrayItems())
        {
            string activity=row.TryProperty("activity",out var scene)?scene.StringValue()!:row.Required("riding").BooleanValue()?"riding":"travel";
            string shotActivity=row.TryProperty("activity",out _)?activity:"riding";
            MobilePanoMainProposal Track(int ident,int begin,int end,float score,IReadOnlyList<float> histogram)
            {var p=new MobilePanoMainProposal(ident,1280,640,5){VideoName="input.insv"};for(int f=begin;f<=end;f++)p.Append(f,new(100,200,100,100),"input.insv",score,new Dictionary<int,float>{{7,8.125f}},false,histogram,auxiliaryScore:.25f);return p;}
            var forward=Track(-3,0,1999,3,[]);
            var pools=row.Required("inputs").ArrayItems().Select(pool=>(IReadOnlyList<MobilePanoFilterShot>)pool.ArrayItems().Select(r=>
            {var p=Track(r.Required("proposalId").Int32Value(),r.Required("begin").Int32Value(),r.Required("end").Int32Value(),r.Required("score").SingleValue(),r.Required("histogram").ArrayItems().Select(v=>v.SingleValue()).ToArray());return new MobilePanoFilterShot(r.Required("id").Int32Value(),p,shotActivity,r.Required("category").StringValue()!,r.Required("priority").Int32Value(),MobilePanoFilterShotCore.Duration(p));}).ToArray()).ToArray();
            var raw=new MobilePanoFilterShotCoreResult(new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>(),new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>());
            var prepared=MobileAutoFrameFinePreparation.Prepare(new(pools[0],pools[1],pools[2],pools[3]),raw,new Dictionary<int,MobilePanoMainProposal>{{-3,forward}},activity,false);
            int reads=0;uint Seed()=>BitConverter.ToUInt32(Convert.FromHexString(row.Required("entropy").ArrayItem(reads++).StringValue()!));
            var actual=MobileAutoFrameFineCore.Select(prepared,activity,row.Required("firstCut").BooleanValue(),row.Required("fixed").BooleanValue(),Seed);
            Check(row.Required("entropy").ArrayCount()==reads,"entropy");Check(row.Required("maxSeconds").SingleValue()==actual.MaximumSeconds,"maximum");
            var expected=row.Required("output").ArrayItems().ToArray();Check(expected.Length==actual.Shots.Count,$"case {count}: expected {string.Join(",",expected.Select(r=>r.Required("id").Int32Value()))}; actual {string.Join(",",actual.Shots.Select(r=>r.Id))}");
            for(int i=0;i<expected.Length;i++){Check(expected[i].Required("id").Int32Value()==actual.Shots[i].Id,"id");Check(expected[i].Required("duration").SingleValue()==actual.Shots[i].Duration,"duration");Check(expected[i].Required("frames").ArrayItems().Select(v=>v.Int32Value()).SequenceEqual(actual.Shots[i].Proposal.Positions.Select(v=>v.FrameIndex)),"frames");}count++;
        }
        Check(count==expectedCount,"case count");
        Console.WriteLine($"PASS Native AOT {fixture}: {count} original selection prefixes");
        }
        return 0;
    }
    private static void Check(bool success,string detail)
    {if(!success)throw new InvalidDataException("Original FineShots mismatch: "+detail);}
}
