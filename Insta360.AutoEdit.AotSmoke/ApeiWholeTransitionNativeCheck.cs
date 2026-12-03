using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Newtonsoft.Json.Linq;
internal static class ApeiWholeTransitionNativeCheck
{
    internal static int Run(string fixture,int expectedCount=12)
    {
        var doc=StrictJson.Parse(File.ReadAllText(fixture));int caseIndex=0;
        foreach(var row in doc.Required("rows").ArrayItems())
        {
            bool onChest=row.Required("onChest").BooleanValue();int nativeCase=row.Required("case").Int32Value();string activity=row.Required("activity").StringValue()!;bool fixedChoices=row.Required("fixed").BooleanValue();var categories=row.Required("inputs").ArrayItems().Select(v=>v.StringValue()!).ToArray();var input=new List<MobilePanoFilterShot>();
            for(int index=0;index<categories.Length;index++)
            {
                var p=new MobilePanoMainProposal(index==0?-6:index==3?-3:index+17,1280,640,30){VideoName="input.insv",ClipType=row.Required("details").ArrayItem(index).Required("clipType").Int32Value(),RenderSpeed=row.Required("details").ArrayItem(index).Required("renderSpeed").SingleValue()};
                for(int frame=120+index*180;frame<270+index*180;frame++)p.Append(frame,new(100+(index%6)*150,200,100,100),"input.insv",3,new Dictionary<int,float>{{6,1},{7,1}},false,[],forward:index==0);
                if(categories[index].StartsWith("apei",StringComparison.Ordinal))p.ReplacePositions(p.Positions.Select(v=>v with{StoredRenderView=new Insta360.AutoEdit.MobileCompat.FlatBuffers.MobilePanoStoredRenderView(true,v.FrameIndex,Array.AsReadOnly(new[]{(float)(v.FrameIndex/30d*1000d),40f,-80f,20f,30f,.7f,.5f}))}));
                input.Add(new(index,p,activity,categories[index],2,5){ShotType=index==0?1:index==categories.Length-1?2:index==3&&nativeCase%3==0?3:0,IsStatic=row.Required("details").ArrayItem(index).Required("isStatic").BooleanValue()});
            }
            var forward=new MobilePanoMainProposal(-3,1280,640,30){VideoName="input.insv"};for(int frame=0;frame<2000;frame++)forward.Append(frame,new(100,200,100,100),"input.insv",3,new Dictionary<int,float>(),false,[]);
            int reads=0;uint Seed(){Check(reads<row.Required("entropy").ArrayCount(),$"case{caseIndex}: unexpected entropy read{reads}");return BitConverter.ToUInt32(Convert.FromHexString(row.Required("entropy").ArrayItem(reads++).StringValue()!));}
            var result=MobileAutoFrameTransitionPlanner.Plan(input,forward,activity,fixedChoices,Seed,onChest:onChest);
            Equal(row.Required("entropy").ArrayCount(),reads);var output=row.Required("output");Equal(output.ArrayCount(),result.Shots.Count);
            for(int i=0;i<result.Shots.Count;i++){Equal(output[i].Required("transition").StringValue(),result.Shots[i].Shot.TransitionName);Compare(output[i].Required("animation"),result.Shots[i].Animation,$"case{caseIndex}.shot{i}");}caseIndex++;
        }
        Equal(expectedCount,caseIndex);Console.WriteLine($"PASS Native AOT {caseIndex} original APEI UniTrans whole plans / onChest false+true / all animation JSON numeric values / entropy");return 0;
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
    private static void Check(bool value,string message){if(!value)throw new InvalidDataException(message);}
    private static void Equal<T>(T expected,T actual){if(expected is System.Collections.IEnumerable left&&actual is System.Collections.IEnumerable right&&expected is not string){if(!left.Cast<object>().SequenceEqual(right.Cast<object>()))throw new InvalidDataException("Sequence mismatch");return;}if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new InvalidDataException($"Expected {expected}; actual {actual}");}
    private static void Equal<T>(IEnumerable<T> expected,IEnumerable<T> actual){if(!expected.SequenceEqual(actual))throw new InvalidDataException("Sequence mismatch");}
}
