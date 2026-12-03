using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameMusicMirror(MobileAutoFrameTransitionPlan Plan,IReadOnlyDictionary<int,bool> RawPicked,MobilePanoMainProposal? Forward);
/// <summary>Desktop snapshot of the immutable pre-music editor mirror. Preserve
/// full proposals, metadata aliasing, animation and render factors; a completed
/// movie's trimmed proposals cannot stand in for this original state.</summary>
public static class MobileAutoFrameMusicMirrorCodec
{
    public static JToken Write(MobileAutoFrameTransitionPlan plan,IReadOnlyDictionary<int,MobilePanoFilterShot> raw,MobilePanoMainProposal? forward)=>
        Write(new(plan,raw.ToDictionary(v=>v.Key,v=>v.Value.Picked),forward));
    public static JToken Write(MobileAutoFrameMusicMirror mirror)
    {
        var proposals=new List<JToken>();var indices=new Dictionary<MobilePanoMainProposal,int>(ReferenceEqualityComparer.Instance);
        var groups=new Dictionary<object,int>(ReferenceEqualityComparer.Instance);
        int Add(MobilePanoMainProposal p)
        {
            if(indices.TryGetValue(p,out int known))return known;
            if(!groups.TryGetValue(p.MetadataIdentity,out int group)){group=groups.Count;groups.Add(p.MetadataIdentity,group);}
            int index=proposals.Count;indices.Add(p,index);proposals.Add(new JObject{["Group"]=group,["Value"]=AnalysisJsonContracts.Write(p)});return index;
        }
        var shots=mirror.Plan.Shots.Select(item=>
        {
            var s=item.Shot;return new JObject{["Proposal"]=Add(s.Proposal),["Animation"]=item.Animation.DeepClone(),["RenderFactor"]=item.RenderFactor,["Shot"]=AnalysisJsonContracts.ShotMetadata(s)};
        }).ToArray();
        int forwardIndex=mirror.Forward is null?-1:Add(mirror.Forward);
        return StrictJson.Parse(new JObject{["Version"]=1,["RemainingBudget"]=mirror.Plan.RemainingBudget,["Used"]=new JArray(mirror.Plan.Used.Order(StringComparer.Ordinal)),["Proposals"]=new JArray(proposals),["Shots"]=new JArray(shots),["Forward"]=forwardIndex,["RawPicked"]=new JObject(mirror.RawPicked.OrderBy(v=>v.Key).Select(v=>new JProperty(v.Key.ToString(System.Globalization.CultureInfo.InvariantCulture),v.Value)))}.CompactJson());
    }
    private static int Int(JToken e,string key)=>e.Required(key).Int32Value();
    private static float Float(JToken e,string key)=>e.Required(key).SingleValue();
    private static bool Bool(JToken e,string key)=>e.Required(key).BooleanValue();
    private static string Str(JToken e,string key)=>e.Required(key).StringValue()!;
    private static int[] Ints(JToken e,string key)=>e.Required(key).ArrayItems().Select(v=>v.Int32Value()).ToArray();
    private static string[] Strings(JToken e,string key)=>e.Required(key).ArrayItems().Select(v=>v.StringValue()!).ToArray();
    private static Dictionary<int,bool> Flags(JToken e,string key)=>e.Required(key).ObjectProperties().ToDictionary(p=>int.Parse(p.Name,System.Globalization.CultureInfo.InvariantCulture),p=>p.Value.BooleanValue());
    public static MobileAutoFrameMusicMirror Read(JToken root)
    {
        if(root.Required("Version").Int32Value()!=1)throw new NotSupportedException("Unknown pre-music mirror version.");
        var groups=new Dictionary<int,MobilePanoMainProposal>();var proposals=new List<MobilePanoMainProposal>();
        foreach(var entry in root.Required("Proposals").ArrayItems())
        {
            if(proposals.Count>=10000)throw new InvalidDataException("Too many mirror proposals.");
            var e=entry.Required("Value");int group=Int(entry,"Group");
            var p=new MobilePanoMainProposal(Int(e,"Id"),Int(e,"SourceWidth"),Int(e,"SourceHeight"),Int(e,"FramesPerSecond"))
            {
                IsActive=Bool(e,"IsActive"),TrackerId=Int(e,"TrackerId"),MatchDetectionId=Int(e,"MatchDetectionId"),DecayCount=Int(e,"DecayCount"),
                UnmatchedWeightDecay=Float(e,"UnmatchedWeightDecay"),StopStatus=Int(e,"StopStatus"),PathProposalIds=Ints(e,"PathProposalIds"),
                ClipType=Int(e,"ClipType"),ClipIndex=Int(e,"ClipIndex"),CamMoverType=Int(e,"CamMoverType"),RenderSpeed=Float(e,"RenderSpeed"),
                CfoStatus=Int(e,"CfoStatus"),OnChest=Bool(e,"OnChest"),VideoName=Str(e,"VideoName"),SaveFlag=Bool(e,"SaveFlag"),RunEndFlag=Bool(e,"RunEndFlag"),FirstLastFlag=Bool(e,"FirstLastFlag")
            };
            var positions=e.Required("Positions");if(positions.ArrayCount()>1000000)throw new InvalidDataException("Too many mirror positions.");
            p.AddPositions(positions.ArrayItems().Select(AnalysisJsonContracts.ReadMobilePanoMainPosition).ToArray());
            if(groups.TryGetValue(group,out var representative))p.RestoreSnapshotState(Int(e,"Cursor"),representative);
            else{p.RestoreSnapshotState(Int(e,"Cursor"));groups.Add(group,p);}
            proposals.Add(p);
        }
        var planned=new List<MobileAutoFramePlannedTransition>();
        foreach(var item in root.Required("Shots").ArrayItems())
        {
            int index=Int(item,"Proposal");if(index<0||index>=proposals.Count)throw new InvalidDataException("Mirror refers to a missing proposal.");
            var s=item.Required("Shot");var shot=new MobilePanoFilterShot(Int(s,"Id"),proposals[index],Str(s,"Activity"),Str(s,"Category"),Int(s,"Priority"),Float(s,"Duration"))
            {
                NativeApeiFlags=s.TryProperty("ApeiFlags",out var nativeFlags)?AnalysisJsonContracts.ReadApeiFlags(nativeFlags):null,
                FineShotId=Int(s,"FineShotId"),TransitionName=Str(s,"TransitionName"),AssociatedCategory=Str(s,"AssociatedCategory"),IsStatic=Bool(s,"IsStatic"),
                IsEdited=Bool(s,"IsEdited"),ShotType=Int(s,"ShotType"),MergedFilterIds=Ints(s,"MergedFilterIds"),TargetToTargetIndices=Ints(s,"TargetToTargetIndices")
            };
            if(Bool(s,"Picked"))shot.Pick();shot.Priority=Int(s,"Priority");
            planned.Add(new(shot,item.Required("Animation").DeepClone()){RenderFactor=Float(item,"RenderFactor")});
        }
        int forward=Int(root,"Forward");if(forward < -1||forward>=proposals.Count)throw new InvalidDataException("Mirror refers to a missing forward proposal.");
        return new(new(planned.AsReadOnly(),Int(root,"RemainingBudget"),new HashSet<string>(Strings(root,"Used"),StringComparer.Ordinal)),Flags(root,"RawPicked"),forward<0?null:proposals[forward]);
    }
    public static MobileAutoFrameMovie Attach(MobileAutoFrameMovie movie,JToken snapshot)
    {
        var root=(JObject)movie.Raw.DeepClone();root["desktop_pre_music_mirror"]=snapshot.DeepClone();
        return MobileAutoFrameMovieCodec.Read(root.Utf8Json());
    }
    public static MobileAutoFrameMusicMirror? ReadFromMovie(MobileAutoFrameMovie movie)=>
        movie.Raw.TryProperty("desktop_pre_music_mirror",out var value)?Read(value):null;
}
