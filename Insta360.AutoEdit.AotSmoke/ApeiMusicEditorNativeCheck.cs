using Newtonsoft.Json;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Newtonsoft.Json.Linq;
internal static class ApeiMusicEditorNativeCheck
{
    internal static int Run(string fixture,int expectedCases=8)
    {
        var doc=StrictJson.Parse(File.ReadAllText(fixture));int cases=0;
        foreach(var row in doc.Required("rows").ArrayItems())
        {
            var shots=new List<MobileAutoFramePlannedTransition>();var raw=new Dictionary<int,MobilePanoFilterShot>();int index=0;
            foreach(var input in row.Required("input").ArrayItems())
            {
                int id=input.Required("id").Int32Value();var major=new MobilePanoMainProposal(id,1280,640,30){VideoName="input.insv"};
                for(int frame=120+index*180;frame<300+index*180;frame++)major.Append(frame,new(200+frame*.1,100+frame*.05,100,100),"input.insv",3,new Dictionary<int,float>{{6,1},{7,8.125f}},false,[]);
                if(input.Required("apei").BooleanValue())major.TransformPositions(p=>p with{StoredRenderView=new(true,p.FrameIndex,[(float)(p.FrameIndex/30d*1000),40,-80,20,30,.7f,.5f])});
                var shot=new MobilePanoFilterShot(id,major,"riding",input.Required("category").StringValue()!,2,6){NativeApeiFlags=input.Required("apei").BooleanValue()?new(true,true,false,false):null,TransitionName=input.TryProperty("transitionField",out var field)?field.StringValue()!:"no_movement-normal"};shot.Pick();raw.Add(id,shot);shots.Add(new(shot,input.Required("animation").DeepClone()));index++;
            }
            var supplied=row.Required("provided").ArrayItems().Select(v=>v.SingleValue()).ToArray();
            var plan=new MobileAutoFrameTransitionPlan(shots,0,new HashSet<string>());
            var result=MobileAutoFrameMusicEditing.Apply(plan,new(supplied[0],supplied[^1],1,supplied,[],[]),raw,null,minimumDuration:row.Required("minimum").SingleValue(),clipWhitelist:row.Required("clipWhitelist").ArrayItems().Select(v=>v.Int32Value()).ToArray());
            Equal(row.Required("musicStart").SingleValue(),result.Music.Start);Equal(row.Required("musicEnd").SingleValue(),result.Music.End);Equal(row.Required("musicBeats").ArrayItems().Select(v=>v.SingleValue()),result.Music.Beats);
            Equal(row.Required("output").ArrayCount(),result.Plan.Shots.Count);
            for(int i=0;i<result.Plan.Shots.Count;i++)
            {
                var expected=row.Required("output").ArrayItem(i);var actual=result.Plan.Shots[i];
                Equal(expected.Required("first").Int32Value(),actual.Shot.Proposal.Positions[0].FrameIndex);Equal(expected.Required("last").Int32Value(),actual.Shot.Proposal.Positions[^1].FrameIndex);
                if(expected.TryProperty("duration",out var nativeDuration))Equal(nativeDuration.SingleValue(),actual.Shot.Duration);
                if(expected.TryProperty("picked",out var nativePicked))Equal(nativePicked.BooleanValue(),actual.Shot.Picked);
                if(expected.TryProperty("edited",out var nativeEdited))Equal(nativeEdited.BooleanValue(),actual.Shot.IsEdited);
                if(expected.TryProperty("transitionField",out var nativeName))Equal(nativeName.StringValue(),actual.Shot.TransitionName);
                Compare(expected.Required("animation"),actual.Animation,$"case{cases}.shot{i}");
            }
            cases++;
        }
        Equal(expectedCases,cases);Console.WriteLine($"PASS Native AOT{cases}whole original APEI/ordinary EditFollowMusic controls at explicit BeatCutter boundary, all animationJSON exact");return 0;
    }
    internal static int RunEdges(string fixture)
    {
        var doc=StrictJson.Parse(File.ReadAllBytes(fixture));int count=0;
        foreach(var row in doc.Required("rows").ArrayItems())
        {
            var proposal=new MobilePanoMainProposal(17,1280,640,30){VideoName="input.insv"};
            foreach(var position in row.Required("positions").ArrayItems())
                proposal.Append(position.Required("frame").Int32Value(),new(100,200,100,100),"input.insv",3,new Dictionary<int,float>(),false,[]);
            if(row.Required("viewMode").Int32Value()!=0)
            {
                int index=0;proposal.TransformPositions(p=>
                {
                    var stored=row.Required("positions").ArrayItem(index++).Required("stored");
                    return p with{StoredRenderView=new(true,stored.ArrayItem(0).Int32Value(),stored.ArrayItems().Skip(1).Select(v=>v.SingleValue()).ToArray())};
                });
            }
            var before=row.Required("before");string untouched=before.CompactJson();
            var actual=MobileAutoFrameApeiMusicUpdate.Update(before,proposal);Compare(row.Required("output"),actual,"update"+count);
            Equal(untouched,before.CompactJson());count++;
        }
        Equal(36,count);Console.WriteLine("PASS Native AOT36whole UpdateApeiUnitrans edgecontrols: empty/singleton/nullJSON/sentinel/rampedviews/dense+sparse/ordinaltiming");return 0;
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
