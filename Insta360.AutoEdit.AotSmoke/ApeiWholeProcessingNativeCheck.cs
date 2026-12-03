using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MobileCompat.FlatBuffers;
internal static class ApeiWholeProcessingNativeCheck
{
    internal static int Run(string fixture)
    {
        int count=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(fixture)).Required("rows").ArrayItems())
        {
            string activity=row.Required("activity").StringValue()!;
            int orientation=row.TryProperty("orientationFlagCount",out var flag)?flag.Int32Value():180;
            int forwardOnes=row.TryProperty("forwardWeightOneCount",out var forward)?forward.Int32Value():(Path.GetFileName(fixture).Contains("category-",StringComparison.Ordinal)||Path.GetFileName(fixture).Contains("mixed-",StringComparison.Ordinal))?int.MaxValue:0;
            var inputs=new List<MobilePanoApeiSegmentInput>();
            foreach(var v in row.Required("inputs").ArrayItems())
            {
                var p=new MobilePanoMainProposal(v.Required("proposalId").Int32Value(),1280,640,30){VideoName="input.insv"};
                var box=v.TryProperty("bbox",out var bbox)?bbox.ArrayItems().Select(f=>f.DoubleValue()).ToArray():new double[]{100,200,100,80};
                float score=v.TryProperty("score",out var weight)?weight.SingleValue():3;
                var stored=v.Required("storedView").ArrayItems().Select(f=>f.SingleValue()).ToArray();
                foreach(int frame in v.Required("frames").ArrayItems().Select(f=>f.Int32Value()))
                {
                    var pos=p.Append(frame,new(box[0],box[1],box[2],box[3]),"input.insv",score,new Dictionary<int,float>(),false,[]);
                    var view=(float[])stored.Clone();view[0]=(float)(frame/30d*1000);
                    p.ReplacePositions(p.Positions.Take(p.Positions.Count-1).Append(pos with{StoredRenderView=new MobilePanoStoredRenderView(true,frame,Array.AsReadOnly(view))}));
                }
                inputs.Add(new(p,v.Required("category").StringValue()!,v.Required("firstFlag").BooleanValue(),v.Required("secondFlag").BooleanValue()));
            }
            var before=row.Required("before").ArrayItems().ToArray();
            var maps=new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>[2];var contexts=new MobilePanoNativeCategoryMapOrder[2];
            for(int pool=0;pool<2;pool++)
            {
                maps[pool]=before[pool].ObjectProperties().ToDictionary(v=>v.Name,v=>(IReadOnlyList<MobilePanoFilterShot>)Array.Empty<MobilePanoFilterShot>(),StringComparer.Ordinal);
                foreach(var v in row.Required("normalInputs").ArrayItems().Where(v=>v.Required("map").Int32Value()==pool))
                {
                    string category=v.Required("category").StringValue()!;int first=v.Required("begin").Int32Value(),last=v.Required("end").Int32Value();
                    var p=new MobilePanoMainProposal(v.Required("proposalId").Int32Value(),1280,640,30){VideoName="input.insv"};
                    for(int frame=first;frame<=last;frame++)p.Append(frame,new(100,200,100,80),"input.insv",3,new Dictionary<int,float>{{7,frame-first<forwardOnes?1f:0f}},false,[],forward:category=="hero"&&frame-first<orientation);
                    maps[pool][category]=new[]{new MobilePanoFilterShot(v.Required("id").Int32Value(),p,activity,category,0,MobilePanoFilterShotCore.Duration(p))};
                }
                bool reverse=row.TryProperty("reverseInsertion",out var reversed)?reversed.BooleanValue():row.TryProperty("variant",out var variant)&&variant.Int32Value()==6;
                contexts[pool]=new MobilePanoNativeCategoryMapOrder();foreach(string key in reverse?MobilePanoFilterShotCore.CategoryOrder.Reverse():MobilePanoFilterShotCore.CategoryOrder)contexts[pool].Insert(key);
                Equal(before[pool].ObjectProperties().Select(v=>v.Name),contexts[pool].Snapshot());
            }
            var core=new MobilePanoFilterShotCoreResult(maps[0],maps[1]){NativePrimaryOrder=contexts[0],NativeSecondaryOrder=contexts[1]};
            var extracted=MobilePanoFilterApeiSegments.Extract(inputs,activity,row.Required("nextShotId").Int32Value());
            var actual=MobilePanoFilterApeiProcessing.Process(core,extracted,row.Required("onChest").BooleanValue());
            var after=row.Required("after").ArrayItems().ToArray();var pools=new[]{actual.Primary,actual.Secondary};
            for(int pool=0;pool<2;pool++)foreach(var category in after[pool].ObjectProperties())
            {
                var expected=category.Value.ArrayItems().ToArray();var shots=pools[pool][category.Name];
                Check(expected.Length==shots.Count,$"case{count}/pool{pool}/{category.Name} count native{expected.Length} own{shots.Count}");
                for(int index=0;index<expected.Length;index++)
                {
                    var e=expected[index];var s=shots[index];string where=$"case{count}/pool{pool}/{category.Name}/{index}";
                    Check(e.Required("id").Int32Value()==s.Id,where+" ID");
                    Check(e.Required("associated").StringValue()==s.AssociatedCategory,where+" associated native="+e.Required("associated").StringValue()+" own="+s.AssociatedCategory);
                    Equal(e.Required("proposalId").Int32Value(),s.Proposal.Id);Equal(e.Required("priority").Int32Value(),s.Priority);
                    Equal(e.Required("duration").SingleValue(),s.Duration);Equal(e.Required("picked").BooleanValue(),s.Picked);Equal(e.Required("editStatus").BooleanValue(),s.IsEdited);
                    Equal(e.Required("frames").ArrayItems().Select(v=>v.Int32Value()),s.Proposal.Positions.Select(v=>v.FrameIndex));
                    if(extracted.RawShots.TryGetValue(s.Id,out var raw))Same(raw.Shot,s);
                }
            }
            count++;
        }
        Console.WriteLine($"PASS {count} original whole ProcessAPEI controls / both pools / associations / shared raw-shot identity");return 0;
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
