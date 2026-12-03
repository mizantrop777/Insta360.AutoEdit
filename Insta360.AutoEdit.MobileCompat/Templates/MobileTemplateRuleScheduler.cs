namespace Insta360.AutoEdit.MobileCompat.Templates;

public sealed record MobileTemplateScheduledEffect(string Rule,string Type,TemplateResourceItemData Resource,
    double StartMilliseconds,double EndMilliseconds,string? EffectIdOverride=null);
public sealed record MobileTemplateScheduledTransition(int ClipIndex,TemplateResourceItemData? Resource,int DurationMilliseconds);
public sealed record MobileTemplateRuleSchedule(IReadOnlyList<MobileTemplateScheduledEffect> Effects,
    IReadOnlyList<MobileTemplateScheduledTransition> Transitions);

/// <summary>2.34.7 MeisheV2Parser rule intervals and CutsceneV2Parser boundary selection.
/// This is the rule stage, before MeisheStickerListHelper lane assignment and SDK rendering.
/// All times are milliseconds. Mobile's sum+1 endpoint is deliberately preserved.</summary>
public static class MobileTemplateRuleScheduler
{
    public static MobileTemplateRuleSchedule Schedule(TemplateEffectData template,IReadOnlyList<double> normalClipDurations,
        double startVideoDuration=0,double endVideoDuration=0,Func<int,int>? nextRandomInt=null)
    {
        ArgumentNullException.ThrowIfNull(template);ArgumentNullException.ThrowIfNull(normalClipDurations);
        if(normalClipDurations.Count==0||normalClipDurations.Any(d=>!double.IsFinite(d)||d<=0))
            throw new ArgumentException("Positive clip durations are required.",nameof(normalClipDurations));
        if(!double.IsFinite(startVideoDuration)||!double.IsFinite(endVideoDuration)||startVideoDuration<0||endVideoDuration<0)
            throw new ArgumentOutOfRangeException(nameof(startVideoDuration));
        var durations=new List<double>();if(startVideoDuration>0)durations.Add(startVideoDuration);
        durations.AddRange(normalClipDurations);if(endVideoDuration>0)durations.Add(endVideoDuration);
        double Sum(IEnumerable<double> values){double result=0;foreach(double value in values)result+=value;return result;}
        double sum=Sum(durations),whole=sum+1;
        var effects=new List<MobileTemplateScheduledEffect>();
        double ClipStart(int index)=>index==0?0:index>=durations.Count?whole:Sum(durations.GetRange(0,index));
        void Add(TemplateEffectRuleData rule,double start,double end,bool reuseFilter=false)
        {
            foreach(var resource in rule.Effects??[])
            {
                if(resource.Type is not ("videoFilter" or "sticker" or "compoundCaption"))continue;
                foreach(var item in resource.Items??[])
                    effects.Add(new(rule.Rule!,resource.Type,item,start,end,reuseFilter&&resource.Type=="videoFilter"?item.PackageId:null));
            }
        }
        foreach(var rule in template.Rules??[])
        {
            double start=rule.StartTimeMilliseconds??0,duration=rule.DurationMilliseconds??1000,end;
            switch(rule.Rule)
            {
                case "timestamp":
                    end=start+duration;if(start<=whole&&end<=whole)Add(rule,start,end);break;
                case "backwards":
                    start=(sum-start)-duration;end=duration+start;
                    if(start<=sum&&end<=sum&&start>=0)Add(rule,start,end);break;
                case "clip":
                    if(rule.ApplyToClipIndex is not {} index||index>=durations.Count)break;
                    start=ClipStart(index)+start;end=rule.Paragraph==-1?ClipStart(index+1):start+duration;
                    if(start<=whole&&end<=whole)Add(rule,start,end);break;
                case "middle":
                    int middle=durations.Count-1;
                    for(int i=0;i<durations.Count;i++)if(ClipStart(i)>whole/2){middle=i-1;break;}
                    start=ClipStart(middle);end=rule.Paragraph==-1?ClipStart(middle+1):start+duration;
                    if(start<=whole&&end<=whole)Add(rule,start,end);break;
                case "cycle":
                    // Mobile does not advance for non-positive durations; reject malformed
                    // resources here instead of entering an infinite loop on the desktop.
                    if(!double.IsFinite(duration)||duration<=0)throw new InvalidDataException("Template cycle duration must be positive.");
                    start=startVideoDuration+Math.Max(0,start);double limit=whole-endVideoDuration;
                    int count=0;
                    while(start<limit)
                    {
                        if(++count>100000)throw new InvalidDataException("Template cycle exceeds the bounded desktop schedule.");
                        end=Math.Min(start+duration,limit);if(end<=start)throw new InvalidDataException("Template cycle cannot advance.");
                        Add(rule,start,end,end!=limit);start=end;
                    }
                    break;
                case "effectCycle":
                    if(start==-1)start=0;double fromEnd=rule.EndTimeMilliseconds??0;if(fromEnd==-1)fromEnd=0;
                    start+=startVideoDuration;double last=whole-endVideoDuration;end=last-fromEnd;
                    if(startVideoDuration<=start&&start<=last&&startVideoDuration<=end&&end<=last&&start<end)Add(rule,start,end);
                    break;
            }
        }
        // fixRule removes only clip/timestamp rules overlapping backwards rules, across
        // filter/sticker/caption types. Touching endpoints do not intersect.
        var backwards=effects.Where(e=>e.Rule=="backwards").ToArray();
        effects=effects.Where(e=>e.Rule is not ("clip" or "timestamp")||!backwards.Any(b=>b.StartMilliseconds<e.EndMilliseconds&&e.StartMilliseconds<b.EndMilliseconds)).ToList();
        return new(effects,ScheduleTransitions(template.Transition,normalClipDurations,nextRandomInt??Random.Shared.Next));
    }

    private static IReadOnlyList<MobileTemplateScheduledTransition> ScheduleTransitions(TemplateEffectRuleData? rule,
        IReadOnlyList<double> durations,Func<int,int> nextRandomInt)
    {
        if(rule?.Rule is not ("cycle" or "random"))return [];
        var resources=(rule.Effects??[]).Where(e=>e.Type=="transition"&&e.CutsceneEffect is not null).Select(e=>e.CutsceneEffect!).ToArray();
        if(resources.Length==0)return [];
        var result=new List<MobileTemplateScheduledTransition>();int cycle=0;
        bool Meet(double d)=>d==-1||d>1500;
        for(int i=0;i<durations.Count-1;i++)
        {
            int selected;
            if(rule.Rule=="cycle")selected=cycle++%resources.Length;
            else
            {
                int draw=nextRandomInt(resources.Length+1);
                if(draw<0||draw>resources.Length)throw new InvalidDataException("Random source returned an invalid bound.");
                selected=Math.Min(draw,resources.Length-1);
            }
            var resource=resources[selected];int duration=resource.DurationMilliseconds??1000;
            if(rule.Rule=="cycle"&&duration==0)continue;
            if(Meet(i==0?-1:durations[i-1])&&Meet(durations[i])&&Meet(durations[i+1]))
                result.Add(new(i,resource,duration));
        }
        // BaseCutsceneRule explicitly assigns NONE to the final clip.
        result.Add(new(durations.Count-1,null,0));return result;
    }
}
