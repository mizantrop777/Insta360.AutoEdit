using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
internal static class ApeiProjectNativeCheck
{
    internal static int Run(string fixture,int expectedCount)
    {
        int count=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(fixture)).Required("rows").ArrayItems())
        {
            string activity=row.Required("activity").StringValue()!;var shots=new Dictionary<int,MobilePanoFilterShot>();var raw=new Dictionary<int,MobilePanoExtractedApeiShot>();
            foreach(var v in row.Required("inputs").ArrayItems())
            {
                int id=v.Required("id").Int32Value();string category=v.Required("category").StringValue()!;
                var p=new MobilePanoMainProposal(id,1280,640,30){VideoName="input.insv"};
                foreach(var frame in v.Required("frames").ArrayItems())p.Append(frame.Int32Value(),new(100,200,100,80),"input.insv",3,new Dictionary<int,float>(),false,[]);
                var shot=new MobilePanoFilterShot(id,p,activity,category,0,MobilePanoFilterShotCore.Duration(p)){AssociatedCategory=v.Required("associated").StringValue()!};shots.Add(id,shot);
                if(category.StartsWith("apei_",StringComparison.Ordinal))raw.Add(id,new(shot,true,true,v.TryProperty("asteroid",out var asteroid)&&asteroid.BooleanValue(),v.Required("lowScore").BooleanValue()));
            }
            var maps=row.Required("core").ArrayItems().Select(map=>map.ObjectProperties().ToDictionary(v=>v.Name,v=>(IReadOnlyList<MobilePanoFilterShot>)Array.AsReadOnly(v.Value.ArrayItems().Select(x=>shots[x.Required("id").Int32Value()]).ToArray()),StringComparer.Ordinal)).ToArray();
            var contexts=new[]{new MobilePanoNativeCategoryMapOrder(),new MobilePanoNativeCategoryMapOrder()};
            for(int pool=0;pool<2;pool++)foreach(string key in MobilePanoFilterShotCore.CategoryOrder)contexts[pool].Insert(key);
            var core=new MobilePanoFilterShotCoreResult(maps[0],maps[1]){NativePrimaryOrder=contexts[0],NativeSecondaryOrder=contexts[1]};
            var actual=MobilePanoFilterDisplay.Generate(core,activity,row.Required("onChest").BooleanValue(),raw);
            var expected=row.Required("display").ObjectProperties().ToArray();Equal(expected.Length,actual.Count);
            foreach(var category in expected)
            {
                var values=category.Value.ArrayItems().ToArray();var selected=actual[category.Name];Equal(values.Length,selected.Count);
                for(int i=0;i<values.Length;i++)
                {
                    var e=values[i];var s=selected[i];Check(e.Required("id").Int32Value()==s.Id,$"Native display differs atcase{count}/{category.Name}/{i}");
                    Equal(e.Required("category").StringValue(),s.Category);Equal(e.Required("priority").Int32Value(),s.Priority);Equal(e.Required("duration").SingleValue(),s.Duration);Same(shots[s.Id],s);
                }
            }
            var project=MobilePanoFilterProjectShots.Generate(core,actual,30,row.Required("totalFrames").Int32Value(),row.Required("onChest").BooleanValue(),raw);
            var expectedIds=row.Required("project").ArrayItems().Select(v=>v.Int32Value()).ToArray();
            Check(expectedIds.SequenceEqual(project.Select(v=>v.Id)),$"Project case{count}: native[{string.Join(',',expectedIds)}], own[{string.Join(',',project.Select(v=>v.Id))}]");
            foreach(var shot in project)Same(shots[shot.Id],shot);
            count++;
        }
        if(count!=expectedCount)throw new InvalidDataException("Original display fixture count changed.");
        Console.WriteLine($"PASS{count}whole original display→project / lowScore / asteroid / shared identity / source groups / budgets / timeline");return 0;
    }
    private static void Check(bool value,string message){if(!value)throw new InvalidDataException(message);}
    private static void Same(object expected,object actual)=>Check(ReferenceEquals(expected,actual),"Shared raw-shot identity changed.");
    private static void Equal<T>(T expected,T actual)
    {
        if(expected is System.Collections.IEnumerable left && actual is System.Collections.IEnumerable right && expected is not string)
        {Check(left.Cast<object?>().SequenceEqual(right.Cast<object?>()),"Original collection differs.");return;}
        Check(EqualityComparer<T>.Default.Equals(expected,actual),$"Original value differs: expected={expected}, actual={actual}");
    }
}
