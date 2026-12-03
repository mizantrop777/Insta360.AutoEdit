using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MobileCompat.FlatBuffers;
internal static class ApeiCoreCallerNativeCheck
{
    internal static int Run(string fixture)
    {
        int count=0,gaps=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(fixture)).Required("rows").ArrayItems())
        {
            string activity=row.Required("activity").StringValue()!;bool onChest=row.Required("onChest").BooleanValue();
            var sources=Enumerable.Range(0,3).Select(index=>
            {
                var p=new MobilePanoMainProposal(17+index,1280,640,30){VideoName="input.insv"};
                foreach(int frame in new[]{240,299})p.Append(frame,new(100,200,100,80),"input.insv",3,new Dictionary<int,float>(),false,[]);return p;
            }).ToArray();
            var maps=row.Required("mapping").ArrayItems().Select(map=>map.ObjectProperties().ToDictionary(v=>v.Name,v=>(IReadOnlyList<MobilePanoFilterProposalInfo>)Array.AsReadOnly(v.Value.ArrayItems().Select(index=>new MobilePanoFilterProposalInfo(1280,640,900,-1,-1,18,sources[index.Int32Value()])).ToArray()),StringComparer.Ordinal)).ToArray();
            var core=MobilePanoFilterShotCore.Build(maps[0],maps[1],activity,30,900);
            Check(row.Required("firstApeiShotId").Int32Value()==core.NativeNextShotId,"Original next-shot counter differs.");
            if(core.Primary.Values.Concat(core.Secondary.Values).SelectMany(v=>v).Select(v=>v.Id).DefaultIfEmpty(-1).Max()+1!=core.NativeNextShotId)gaps++;
            var inputs=new List<MobilePanoApeiSegmentInput>();
            for(int index=0;index<2;index++)
            {
                var p=new MobilePanoMainProposal(100+index,1280,640,30){VideoName="input.insv"};
                var pos=p.Append(60,new(100,200,100,80),"input.insv",3,new Dictionary<int,float>(),false,[]);
                p.ReplacePositions(new[]{pos with{StoredRenderView=new MobilePanoStoredRenderView(true,60,Array.AsReadOnly(new float[]{2000,0,0,90,60,.5f,0}))}});
                inputs.Add(new(p,index==0?"apei_landscape":"apei_focus",false,false));
            }
            var actual=MobilePanoFilterShotPostprocess.Complete(core,activity,30,900,onChest,inputs);
            var expected=row.Required("final").ArrayItems().ToArray();var pools=new[]{actual.Core.Primary,actual.Core.Secondary};
            for(int pool=0;pool<2;pool++)
            {
                Equal(expected[pool].ObjectProperties().Select(v=>v.Name).Order(),pools[pool].Keys.Order());
                foreach(var category in expected[pool].ObjectProperties())
                {
                    var native=category.Value.ArrayItems().ToArray();var own=pools[pool][category.Name];Equal(native.Length,own.Count);
                    for(int i=0;i<native.Length;i++)
                    {
                        Equal(native[i].Required("id").Int32Value(),own[i].Id);Equal(native[i].Required("proposalId").Int32Value(),own[i].Proposal.Id);
                        Equal(native[i].Required("frames").ArrayItems().Select(v=>v.Int32Value()),own[i].Proposal.Positions.Select(v=>v.FrameIndex));
                        Equal(native[i].Required("duration").SingleValue(),own[i].Duration);Equal(native[i].Required("priority").Int32Value(),own[i].Priority);
                    }
                }
            }
            foreach(var category in row.Required("display").ObjectProperties())Equal(category.Value.ArrayItems().Select(v=>v.Required("id").Int32Value()),actual.Display[category.Name].Select(v=>v.Id));
            Equal(row.Required("project").ArrayItems().Select(v=>v.Int32Value()),actual.ProjectShots.Select(v=>v.Id));count++;
        }
        Equal(24,count);Equal(12,gaps);
        Console.WriteLine("PASS24whole Proposal2Shot caller / actual monotonic IDs including12discarded-max cases / extraction→association→display→chest→project");return 0;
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
