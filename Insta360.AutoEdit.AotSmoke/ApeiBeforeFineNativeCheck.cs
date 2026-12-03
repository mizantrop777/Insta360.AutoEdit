using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Newtonsoft.Json.Linq;
internal static class ApeiBeforeFineNativeCheck
{
    internal static int Run(string fixture)
    {
        int count=0,nonempty=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(fixture)).Required("rows").ArrayItems())
        {
            string activity=row.Required("activity").StringValue()!;
            MobilePanoFilterShot Parse(JToken v)
            {
                var p=new MobilePanoMainProposal(v.Required("proposalId").Int32Value(),1280,640,row.Required("fps").Int32Value()){VideoName="input.insv"};
                foreach(var pos in v.Required("positions").ArrayItems())p.Append(pos.Required("frame").Int32Value(),new(100,200,100,100),"input.insv",pos.Required("weight").SingleValue(),new Dictionary<int,float>(),false,[],forward:pos.Required("forward").BooleanValue());
                var flags=v.Required("flags").ArrayItems().Select(f=>f.Int32Value()!=0).ToArray();
                var shot=new MobilePanoFilterShot(v.Required("id").Int32Value(),p,activity,v.Required("category").StringValue()!,v.Required("priority").Int32Value(),v.Required("duration").SingleValue())
                {AssociatedCategory=v.Required("associated").StringValue()!,NativeApeiFlags=flags[0]||flags[1]||flags[2]||flags[3]?new(flags[0],flags[2],flags[1],flags[3]):null,IsStatic=flags[4]};
                if(v.Required("picked").BooleanValue())shot.Pick();return shot;
            }
            IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> Map(string key)=>row.Required("raw").Required(key).ArrayItems().Select(Parse).GroupBy(s=>s.Category).ToDictionary(v=>v.Key,v=>(IReadOnlyList<MobilePanoFilterShot>)v.ToArray(),StringComparer.Ordinal);
            var raw=new MobilePanoFilterShotCoreResult(Map("primary"),Map("secondary"));
            var prepared=MobileAutoFrameMontagePreparation.Prepare(raw,activity,row.Required("selected").ArrayItems().Select(v=>v.Int32Value()).ToHashSet(),row.Required("firstCut").BooleanValue(),row.Required("onChest").BooleanValue());
            if(prepared.Status!=0)
            {
                Equal(357,prepared.Status);Check(row.Required("cut").ArrayItems().All(v=>v.ArrayCount()==0),"Early357 must not be counted as Fine entry.");count++;continue;
            }
            var motion=MobileAutoFrameMotionSelector.Refine(prepared.Cut,raw,activity);
            Equal(row.Required("keepStatic").BooleanValue(),motion.KeepStaticFallback);
            var targets=MobileAutoFrameTargetPlanning.Run(motion.Pools,raw,fixedChoices:true);
            // These caller controls exercise pass-through/eligibility, with no generated merge;
            // actual generated merges are independently covered by32original whole-runner controls.
            Check(targets.Generated.Count==0,"Unexpected generated merge in bounded caller controls.");
            var pools=new[]{targets.Pools.Primary,targets.Pools.PrimaryApei,targets.Pools.Secondary,targets.Pools.SecondaryApei};
            for(int pool=0;pool<4;pool++)
            {
                var expected=row.Required("cut").ArrayItem(pool).ArrayItems().ToArray();var shots=pools[pool];
                Check(expected.Length==shots.Count,$"MontageAPEIcase{count}/pool{pool}: native{expected.Length}/own{shots.Count}");
                if(expected.Length>0)nonempty++;
                for(int i=0;i<expected.Length;i++)
                {
                    var e=expected[i];var s=shots[i];Equal(e.Required("id").Int32Value(),s.Id);Equal(e.Required("proposalId").Int32Value(),s.Proposal.Id);
                    Equal(e.Required("category").StringValue(),s.Category);Equal(e.Required("associated").StringValue(),s.AssociatedCategory);Equal(e.Required("priority").Int32Value(),s.Priority);
                    Equal(e.Required("picked").BooleanValue(),s.Picked);Equal(e.Required("duration").SingleValue(),s.Duration);
                    var flags=s.NativeApeiFlags??default;Equal(e.Required("flags").ArrayItems().Select(v=>v.Int32Value()),new[]{flags.IsCompose?1:0,flags.IsAsteroid?1:0,flags.IsApeiShot?1:0,flags.IsLowScore?1:0,s.IsStatic?1:0});
                    Equal(e.Required("positions").ArrayItems().Select(v=>v.Required("frame").Int32Value()),s.Proposal.Positions.Select(v=>v.FrameIndex));
                    Equal(e.Required("positions").ArrayItems().Select(v=>v.Required("weight").SingleValue()),s.Proposal.Positions.Select(v=>v.Weight));
                }
            }
            count++;
        }
        Equal(16,count);Check(nonempty>0,"Native prefix did not reach nonempty cuts.");
        Console.WriteLine($"PASS{count}whole original Montage through motion/SouthPole/targets to Fine entry /4pools / OnChest / static fallback / preserved APEI flags");return 0;
    }
    private static void Check(bool value,string message="Original control differs."){if(!value)throw new InvalidDataException(message);}
    private static void Same(object expected,object actual)=>Check(ReferenceEquals(expected,actual),"Shared raw-shot identity changed.");
    private static void Equal<T>(T expected,T actual)
    {
        if(expected is System.Collections.IEnumerable left && actual is System.Collections.IEnumerable right && expected is not string)
        {Check(left.Cast<object?>().SequenceEqual(right.Cast<object?>()),"Original collection differs.");return;}
        Check(EqualityComparer<T>.Default.Equals(expected,actual),$"Original value differs: expected={expected}, actual={actual}");
    }
    private static void False(bool value)=>Check(!value,"Original reached-stage marker differs.");
}
