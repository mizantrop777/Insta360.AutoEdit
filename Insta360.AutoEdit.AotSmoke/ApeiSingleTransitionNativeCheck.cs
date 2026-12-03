using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.FrontendRuntime;
internal static class ApeiSingleTransitionNativeCheck
{
    internal static int Run(string fixture)
    {
        bool stored=true;int expectedCount=126;
        var doc=StrictJson.Parse(File.ReadAllText(fixture));int count=0;
        foreach(var row in doc.Required("rows").ArrayItems())
        {
            var major=new MobilePanoMainProposal(17,1280,640,30){VideoName="input.insv"};for(int frame=120;frame<420;frame++)major.Append(frame,new(200+frame*.1,100+frame*.05,100,100),"input.insv",3,new Dictionary<int,float>{{6,1},{7,8.125f}},false,[]);
            if(stored)major.ReplacePositions(major.Positions.Select(p=>p with{StoredRenderView=new Insta360.AutoEdit.MobileCompat.FlatBuffers.MobilePanoStoredRenderView(true,p.FrameIndex,Array.AsReadOnly(new[]{(float)(p.FrameIndex/30d*1000d),40f,-80f,20f,30f,.7f,.5f}))}));
            var forward=new MobilePanoMainProposal(-3,1280,640,30){VideoName="input.insv"};for(int frame=0;frame<2000;frame++)forward.Append(frame,new(100,200,100,100),"input.insv",3,new Dictionary<int,float>{{6,1},{7,8.125f}},false,[]);
            int reads=0;uint Seed()=>BitConverter.ToUInt32(Convert.FromHexString(row.Required("entropy").ArrayItem(reads++).StringValue()!));
            string name=row.Required("name").StringValue()!;var actual=MobileAutoFrameSingleTransition.Apply(name,major,forward,"travel",stored?row.Required("category").StringValue()!:"landscape",randomize:row.Required("randomize").BooleanValue(),entropy:Seed);
            Equal(row.Required("status").Int32Value(),actual.Status);Equal(row.Required("entropy").ArrayCount(),reads);
            void Compare(JToken expected,JToken result,string path)
            {
                Check(Kind(expected)==Kind(result),$"{name} {path}: expected {expected.Type}, got {result.Type}");
                switch(Kind(expected))
                {
                    case 0:
                        var keys=expected.ObjectProperties().Select(p=>p.Name).Order().ToArray();Equal(keys,result.ObjectProperties().Select(p=>p.Name).Order());foreach(string key in keys)Compare(expected.Required(key),result.Required(key),path+"."+key);break;
                    case 1:
                        Equal(expected.ArrayCount(),result.ArrayCount());for(int i=0;i<expected.ArrayCount();i++)Compare(expected.ArrayItem(i),result.ArrayItem(i),path+"["+i+"]");break;
                    case 2:Check(expected.DoubleValue()==result.DoubleValue(),$"{name} {path}: original {expected.DoubleValue():R}, actual {result.DoubleValue():R}");break;
                    case 3:Equal(expected.StringValue(),result.StringValue());break;
                    case 4:Equal(expected.BooleanValue(),result.BooleanValue());break;
                }
            }
            if(actual.Status==0)Compare(row.Required("animation"),actual.Animation!,"animation");else Check(actual.Animation is null,"Failed transition returned animation");count++;
        }
        Equal(expectedCount,count);
        Console.WriteLine("PASS Native AOT 126 original APEI transitions / all JSON fields and numeric values / entropy / 63 templates x2 categories");return 0;
    }
    private static int Kind(JToken t)=>t.Type switch { JTokenType.Object=>0,JTokenType.Array=>1,JTokenType.Integer or JTokenType.Float=>2,JTokenType.String=>3,JTokenType.Boolean=>4,JTokenType.Null=>5,_=>throw new InvalidDataException("Unexpected animation token kind.")};
    private static void Check(bool condition,string message){if(!condition)throw new InvalidDataException(message);}
    private static void Equal<T>(T expected,T actual){if(expected is System.Collections.IEnumerable left&&actual is System.Collections.IEnumerable right&&expected is not string){if(!left.Cast<object>().SequenceEqual(right.Cast<object>()))throw new InvalidDataException("Sequence mismatch");return;}if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new InvalidDataException($"Expected {expected}; actual {actual}");}
    private static void Equal<T>(IEnumerable<T> expected,IEnumerable<T> actual){if(!expected.SequenceEqual(actual))throw new InvalidDataException("Sequence mismatch");}
}
