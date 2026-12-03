using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Newtonsoft.Json.Linq;
internal static class ApeiFinishedNativeCheck
{
    internal static int Run(string fixture)
    {
        int count=0,nonempty=0,early=0;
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
            Equal(row.Required("status").Int32Value(),prepared.Status);
            if(prepared.Status!=0)
            {
                Equal(357,prepared.Status);False(row.Required("reachedUniTrans").BooleanValue());Equal(0,row.Required("output").ArrayCount());early++;count++;continue;
            }
            Check(row.Required("reachedUniTrans").BooleanValue());
            var motion=MobileAutoFrameMotionSelector.Refine(prepared.Cut,raw,activity);
            Equal(row.Required("keepStatic").BooleanValue(),motion.KeepStaticFallback);
            var targets=MobileAutoFrameTargetPlanning.Run(motion.Pools,raw,fixedChoices:true);
            // These caller controls exercise pass-through/eligibility, with no generated merge;
            // actual generated merges are independently covered by32original whole-runner controls.
            Check(targets.Generated.Count==0,"Unexpected generated merge in bounded caller controls.");
            var proposalKeys=row.Required("rawProposalsBefore").ObjectProperties().Select(v=>int.Parse(v.Name,System.Globalization.CultureInfo.InvariantCulture)).ToHashSet();
            var originals=raw.Primary.Values.Concat(raw.Secondary.Values).SelectMany(v=>v).Where(v=>proposalKeys.Contains(v.Proposal.Id)).GroupBy(v=>v.Proposal.Id).ToDictionary(v=>v.Key,v=>v.First().Proposal);
            foreach(var original in row.Required("rawProposalsBefore").ObjectProperties())Equal(original.Value.ArrayItems().Select(v=>v.Int32Value()),originals[int.Parse(original.Name,System.Globalization.CultureInfo.InvariantCulture)].Positions.Select(v=>v.FrameIndex));
            var rawShots=raw.Primary.Values.Concat(raw.Secondary.Values).SelectMany(v=>v).ToDictionary(v=>v.Id);
            var finePrepared=MobileAutoFrameFinePreparation.Prepare(targets.Pools,raw,originals,activity,row.Required("onChest").BooleanValue());
            int reads=0;uint Entropy()=>BitConverter.ToUInt32(Convert.FromHexString(row.Required("entropy").ArrayItem(reads++).StringValue()!));
            bool first=row.Required("firstCut").BooleanValue(),chest=row.Required("onChest").BooleanValue();
            var fine=MobileAutoFrameFineCore.Select(finePrepared,activity,first,true,Entropy,onChest:chest,hasSourcePrimaryApei:targets.Pools.PrimaryApei.Count>0);
            var story=MobileAutoFrameFineCompletion.Complete(fine,raw,rawShots,originals,activity,first,motion.KeepStaticFallback,true,Entropy,onChest:chest);
            var forward=raw.Primary.TryGetValue("forward_orient",out var forwardShots)&&forwardShots.Count>0?forwardShots[0].Proposal:null;
            var plan=MobileAutoFrameTransitionPlanner.Plan(story,forward,activity,true,Entropy,onChest:chest);
            var rawForward=raw.Primary.TryGetValue("forward_orient",out var originalForwards)?originalForwards.FirstOrDefault():null;
            var finished=MobileAutoFrameMontageFinalization.Complete(plan,rawShots,forwardSourceCategories:row.Required("forwardSourceCategories").ArrayItems().Select(v=>v.StringValue()!).ToArray(),rawForward:rawForward);plan=finished.Plan;Equal(row.Required("fineShotCounter").Int32Value(),finished.FineShotCounter);
            Check(row.Required("returnedUniTrans").BooleanValue());
            Equal(row.Required("entropy").ArrayCount(),reads);Equal(row.Required("maxSeconds").SingleValue(),fine.MaximumSeconds);
            var expected=row.Required("output").ArrayItems().ToArray();
            Check(expected.Length==plan.Shots.Count,$"WholeFinecase{count}: native{expected.Length}/own{plan.Shots.Count}");
            if(expected.Length>0)nonempty++;
            for(int i=0;i<expected.Length;i++)
            {
                var e=expected[i];var item=plan.Shots[i];var shot=item.Shot;Equal(e.Required("fineShotId").Int32Value(),shot.FineShotId);Equal(e.Required("clipIndex").Int32Value(),shot.Proposal.ClipIndex);Equal(e.Required("picked").BooleanValue(),shot.Picked);
                Equal(e.Required("transition").StringValue(),shot.TransitionName);Compare(e.Required("animation"),item.Animation,$"case{count}.shot{i}");Equal(e.Required("id").Int32Value(),shot.Id);Equal(e.Required("proposalId").Int32Value(),shot.Proposal.Id);
                Equal(e.Required("category").StringValue(),shot.Category);Equal(e.Required("associated").StringValue(),shot.AssociatedCategory);Equal(e.Required("priority").Int32Value(),shot.Priority);
                Equal(e.Required("duration").SingleValue(),shot.Duration);Equal(e.Required("shotType").Int32Value(),shot.ShotType);Equal(e.Required("renderSpeed").SingleValue(),shot.Proposal.RenderSpeed);
                var flags=shot.NativeApeiFlags??default;Equal(e.Required("flags").ArrayItems().Select(v=>v.Int32Value()),new[]{flags.IsCompose?1:0,flags.IsAsteroid?1:0,flags.IsApeiShot?1:0,flags.IsLowScore?1:0,shot.IsStatic?1:0});
                Check(e.Required("positions").ArrayItems().Select(v=>v.Required("frame").Int32Value()).SequenceEqual(shot.Proposal.Positions.Select(v=>v.FrameIndex)),$"WholeFinecase{count}/shot{i}/ID{shot.Id}: nativeframes{e.Required("positions").ArrayItem(0).Required("frame").Int32Value()}..{e.Required("positions").ArrayItems().Last().Required("frame").Int32Value()}, own{shot.Proposal.Positions[0].FrameIndex}..{shot.Proposal.Positions[^1].FrameIndex}");
            }
            foreach(var picked in row.Required("rawPickedAfter").ObjectProperties())Equal(picked.Value.BooleanValue(),rawShots[int.Parse(picked.Name,System.Globalization.CultureInfo.InvariantCulture)].Picked);
            count++;
        }
        Equal(16,count);Equal(2,early);Check(nonempty>0,"Native prefix did not reach nonempty cuts.");
        Console.WriteLine($"PASS{count}whole original Montage through full Fine+camera UniTrans animations /14reachedUniTrans+2early357 / entropy / durations / frames / flags");return 0;
    }
    private static void Compare(JToken expected,JToken actual,string path)
    {
        bool Number(JToken value)=>value.Type is JTokenType.Integer or JTokenType.Float;
        Check(expected.Type==actual.Type||(Number(expected)&&Number(actual)),path+": JSON types differ");
        switch(expected.Type)
        {
            case JTokenType.Object:
                var keys=expected.ObjectProperties().Select(p=>p.Name).Order().ToArray();Equal(keys,actual.ObjectProperties().Select(p=>p.Name).Order());foreach(string key in keys)Compare(expected.Required(key),actual.Required(key),path+"."+key);break;
            case JTokenType.Array:Equal(expected.ArrayCount(),actual.ArrayCount());for(int i=0;i<expected.ArrayCount();i++)Compare(expected.ArrayItem(i),actual.ArrayItem(i),path+"["+i+"]");break;
            case JTokenType.Integer:case JTokenType.Float:Check(expected.DoubleValue()==actual.DoubleValue(),$"{path}: original {expected.DoubleValue():R}, actual {actual.DoubleValue():R}");break;
            case JTokenType.String:Equal(expected.StringValue(),actual.StringValue());break;
            case JTokenType.Boolean:Equal(expected.BooleanValue(),actual.BooleanValue());break;
            case JTokenType.Null:break;
            default:throw new InvalidDataException(path+": unsupported JSON type");
        }
    }
    private static void Check(bool value,string message="Original control differs."){if(!value)throw new InvalidDataException(message);}
    private static void Same(object expected,object actual)=>Check(ReferenceEquals(expected,actual),"Shared raw-shot identity changed.");
    private static void Equal<T>(T expected,T actual)
    {
        if(expected is System.Collections.IEnumerable left && actual is System.Collections.IEnumerable right && expected is not string)
        {Check(left.Cast<object?>().SequenceEqual(right.Cast<object?>()),"Original collection differs.");return;}
        Check(EqualityComparer<T>.Default.Equals(expected,actual),$"Original value differs: expected={expected}, actual={actual}");
    }
    private static void Equal<T>(IEnumerable<T> expected,IEnumerable<T> actual)=>Check(expected.SequenceEqual(actual),"Original sequence differs.");
    private static void False(bool value)=>Check(!value,"Original reached-stage marker differs.");
}
