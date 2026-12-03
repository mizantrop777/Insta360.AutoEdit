using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
internal static class ApeiMotionNativeCheck
{
    internal static int Run(string fixture)
    {
        int count=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(fixture)).Required("rows").ArrayItems())
        {
            var forward=new MobilePanoMainProposal(-3,1280,640,30);int frame=0;
            foreach(var value in row.Required("values").ArrayItems())forward.Append(frame++,new(100,200,100,100),"input.insv",3,new Dictionary<int,float>{{7,value.SingleValue()}},false,[]);
            var pools=row.Required("source").ArrayItems().Select(pool=>(IReadOnlyList<MobilePanoFilterShot>)pool.ArrayItems().Select(value=>
            {
                var proposal=new MobilePanoMainProposal(17,1280,640,30);
                foreach(string name in new[]{"begin","end"})proposal.Append(value.Required(name).Int32Value(),new(100,200,100,100),"input.insv",3,new Dictionary<int,float>(),false,[]);
                var flags=value.Required("flags").ArrayItems().Select(v=>v.Int32Value()!=0).ToArray();
                return new MobilePanoFilterShot(value.Required("id").Int32Value(),proposal,"riding",value.Required("category").StringValue()!,0,MobilePanoFilterShotCore.Duration(proposal))
                {AssociatedCategory=value.Required("associated").StringValue()!,NativeApeiFlags=flags[0]||flags[1]||flags[2]||flags[3]?new(flags[0],flags[2],flags[1],flags[3]):null};
            }).ToArray()).ToArray();
            var raw=new MobilePanoFilterShotCoreResult(new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>{{"forward_orient",new[]{new MobilePanoFilterShot(100,forward,"riding","forward_orient",0,0)}}},new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>());
            var actual=MobileAutoFrameMotionSelector.Select(new(pools[0],pools[1],pools[2],pools[3]),raw,"riding");Equal(row.Required("keepStatic").BooleanValue(),actual.KeepStaticFallback);
            var output=new[]{actual.Pools.Primary,actual.Pools.PrimaryApei,actual.Pools.Secondary,actual.Pools.SecondaryApei};
            for(int pool=0;pool<4;pool++)
            {
                var expected=row.Required("output").ArrayItem(pool).ArrayItems().ToArray();Equal(expected.Length,output[pool].Count);
                for(int i=0;i<expected.Length;i++)
                {
                    var s=output[pool][i];var e=expected[i];Equal(e.Required("id").Int32Value(),s.Id);Equal(e.Required("associated").StringValue(),s.AssociatedCategory);Equal(e.Required("isStatic").BooleanValue(),s.IsStatic);
                    var f=s.NativeApeiFlags??default;Equal(e.Required("flags").ArrayItems().Select(v=>v.Int32Value()),new[]{f.IsCompose?1:0,f.IsAsteroid?1:0,f.IsApeiShot?1:0,f.IsLowScore?1:0,s.IsStatic?1:0});
                }
            }
            count++;
        }
        Equal(32,count);Console.WriteLine("PASS32whole original motion / realAPEI associations and allflags /4pools / static fallback");return 0;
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
