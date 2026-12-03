using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
internal static class ApeiEmptyInitializationNativeCheck
{
    internal static int Run(string fixture)
    {
        int count=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(fixture)).Required("rows").ArrayItems())
        {
            var maps=new[]{new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>(),new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>()};
            var orders=new[]{new MobilePanoNativeCategoryMapOrder(),new MobilePanoNativeCategoryMapOrder()};
            for(int map=0;map<2;map++)foreach(var category in row.Required("insertions").ArrayItem(map).ArrayItems())
            {string key=category.StringValue()!;maps[map][key]=Array.Empty<MobilePanoFilterShot>();orders[map].Insert(key);}
            if(row.Required("removePrimaryCutted").BooleanValue()){maps[0].Remove("cutted_forward");orders[0].Remove("cutted_forward");}
            foreach(var stale in row.Required("stale").ArrayItems())
            {
                var p=new MobilePanoMainProposal(999,1280,640,30);for(int f=12;f<19;f++)p.Append(f,new(100,200,100,80),"input.insv",3,new Dictionary<int,float>(),false,[]);
                maps[stale.Required("map").Int32Value()][stale.Required("category").StringValue()!]=new[]{new MobilePanoFilterShot(999,p,"travel","apei_focus",0,7f/30)};
            }
            var input=new MobilePanoFilterShotCoreResult(maps[0],maps[1]){NativePrimaryOrder=orders[0],NativeSecondaryOrder=orders[1]};
            var actual=MobilePanoFilterApeiInitialization.WithoutSegments(input);
            var values=new[]{actual.Primary,actual.Secondary};var order=new[]{actual.NativePrimaryOrder!,actual.NativeSecondaryOrder!};
            for(int map=0;map<2;map++)
            {
                var expected=row.Required("after").ArrayItem(map);
                if(order[map].BucketCount!=expected.Required("bucketCount").Int32Value()||!order[map].Snapshot().SequenceEqual(expected.Required("order").ArrayItems().Select(v=>v.StringValue()!)))throw new InvalidDataException($"EmptyAPEI native order mismatchcase{count}/{map}");
                var expectedCounts=expected.Required("counts").ObjectProperties().ToArray();if(values[map].Count!=expectedCounts.Length)throw new InvalidDataException("EmptyAPEI map count mismatch.");
                foreach(var e in expectedCounts)if(values[map][e.Name].Count!=e.Value.Int32Value())throw new InvalidDataException("EmptyAPEI category was not cleared.");
            }
            count++;
        }
        if(count!=16)throw new InvalidDataException("Expected16original empty ProcessAPEI controls.");
        Console.WriteLine("PASS16whole original empty ProcessAPEI initialization / stale clear / landscape-focus creation / native container history");return 0;
    }
}
