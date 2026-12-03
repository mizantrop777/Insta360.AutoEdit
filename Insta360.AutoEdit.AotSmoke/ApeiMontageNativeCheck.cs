using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
internal static class ApeiMontageNativeCheck
{
    private static string _fixturesDirectory=string.Empty;
    internal static int Run(string fixturesDirectory)
    {
        _fixturesDirectory=fixturesDirectory;
        OriginalUpgradeUsesAssociatedCategoryForApei();WholeOriginalApeiCutUsesSpecialDurationScoreOrderAndAssociatedCap();ApeiFlagsSurviveSourceCopiesCutFragmentsAndExplicitJsonMirror();
        Console.WriteLine("PASS288original APEI priority /128whole APEI cuts including flags / live and explicitJson flag retention");return 0;
    }

    private static void OriginalUpgradeUsesAssociatedCategoryForApei()
    {
        int count=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(Path.Combine(_fixturesDirectory,"montage-upgrade-apei-native.json"))).Required("rows").ArrayItems())
        {
            var p=new MobilePanoMainProposal(17,1280,640,30);string activity=row.Required("activity").StringValue()!;
            var shot=new MobilePanoFilterShot(count,p,activity,row.Required("category").StringValue()!,row.Required("before").Int32Value(),0){AssociatedCategory=row.Required("associated").StringValue()!};
            MobileAutoFrameMontagePreparation.UpgradePriorities(new[]{shot},activity);Equal(row.Required("after").Int32Value(),shot.Priority);count++;
        }
        Equal(288,count);
    }
    private static void WholeOriginalApeiCutUsesSpecialDurationScoreOrderAndAssociatedCap()
    {
        int count=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(Path.Combine(_fixturesDirectory,"montage-cut-apei-native.json"))).Required("rows").ArrayItems())
        {
            var p=new MobilePanoMainProposal(row.Required("id").Int32Value(),1280,640,row.Required("framesPerSecond").Int32Value());int frame=0;
            foreach(var score in row.Required("scores").ArrayItems())p.Append(frame++,new(100,200,100,100),"source.insv",score.SingleValue(),new Dictionary<int,float>(),false,[]);
            p.ClipType=row.Required("clipType").Int32Value();string activity=row.Required("activity").StringValue()!;
            var shot=new MobilePanoFilterShot(row.Required("shotId").Int32Value(),p,activity,row.Required("category").StringValue()!,0,MobilePanoFilterShotCore.Duration(p)){AssociatedCategory=row.Required("associated").StringValue()!,TransitionName=row.Required("transition").StringValue()!,NativeApeiFlags=new(true,true,false,false)};
            if(row.Required("picked").BooleanValue())shot.Pick();
            var raw=new MobilePanoFilterShotCoreResult(new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>(),new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>());
            var actual=MobileAutoFrameShotCutter.Cut(new[]{shot},raw,activity,true);var expected=row.Required("output").ArrayItems().ToArray();
            Check(expected.Length==actual.Count,$"APEIcutcase{count}: native{expected.Length}/own{actual.Count}");
            for(int i=0;i<expected.Length;i++)
            {
                var e=expected[i];var s=actual[i];Equal(e.Required("id").Int32Value(),s.Id);Equal(e.Required("category").StringValue(),s.Category);
                Equal(e.Required("associated").StringValue(),s.AssociatedCategory);
                var f=s.NativeApeiFlags!.Value;Equal(e.Required("flags").ArrayItems().Select(v=>v.Int32Value()),new[]{f.IsCompose?1:0,f.IsAsteroid?1:0,f.IsApeiShot?1:0,f.IsLowScore?1:0,s.IsStatic?1:0});Equal(e.Required("priority").Int32Value(),s.Priority);Equal(e.Required("duration").SingleValue(),s.Duration);
                Equal(e.Required("frames").ArrayItems().Select(v=>v.Int32Value()),s.Proposal.Positions.Select(v=>v.FrameIndex));
            }
            count++;
        }
        Equal(128,count);
    }
    private static void ApeiFlagsSurviveSourceCopiesCutFragmentsAndExplicitJsonMirror()
    {
        var p=new MobilePanoMainProposal(17,1280,640,30);for(int i=0;i<120;i++)p.Append(i,new(100,200,100,80),"input.insv",3,new Dictionary<int,float>(),false,[]);
        var shot=new MobilePanoFilterShot(42,p,"riding","apei_focus",1,4){AssociatedCategory="hero",NativeApeiFlags=new(true,true,true,true)};
        var core=new MobilePanoFilterShotCoreResult(new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>{{"apei_focus",new[]{shot}}},new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>());
        var copied=MobileAutoFrameSourceSelector.Select(core,true,false).PrimaryApei.Single();Equal(shot.NativeApeiFlags,copied.NativeApeiFlags);NotSame(shot,copied);
        var cut=MobileAutoFrameShotCutter.Cut(new[]{copied},core,"riding",true).Single();
        var plan=new MobileAutoFrameTransitionPlan(new[]{new MobileAutoFramePlannedTransition(cut,StrictJson.Parse("{}"))},0,new HashSet<string>());
        var snapshot=MobileAutoFrameMusicMirrorCodec.Write(plan,new Dictionary<int,MobilePanoFilterShot>{{42,shot}},null);
        var restored=MobileAutoFrameMusicMirrorCodec.Read(snapshot);Equal(shot.NativeApeiFlags,restored.Plan.Shots.Single().Shot.NativeApeiFlags);
        Equal(snapshot.CompactJson(),MobileAutoFrameMusicMirrorCodec.Write(restored).CompactJson());
    }
    private static void Check(bool value,string message){if(!value)throw new InvalidDataException(message);}
    private static void Same(object expected,object actual)=>Check(ReferenceEquals(expected,actual),"Shared raw-shot identity changed.");
    private static void Equal<T>(T expected,T actual)
    {
        if(expected is System.Collections.IEnumerable left && actual is System.Collections.IEnumerable right && expected is not string)
        {Check(left.Cast<object?>().SequenceEqual(right.Cast<object?>()),"Original collection differs.");return;}
        Check(EqualityComparer<T>.Default.Equals(expected,actual),$"Original value differs: expected={expected}, actual={actual}");
    }
    private static void NotSame(object a,object b)=>Check(!ReferenceEquals(a,b),"Source selection must copy shots.");
}
