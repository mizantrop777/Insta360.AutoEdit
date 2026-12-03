namespace Insta360.AutoEdit.MobileCompat.Templates;
public sealed record MobileTemplateLayeredEffect(MobileTemplateScheduledEffect Effect,int Priority);
/// <summary>Original MeisheStickerListHelper: grouped filter insertion order, separate ten-lane
/// sets per kind, first fit, stable start-time sort. Asymmetric endpoint comparisons are preserved.</summary>
public static class MobileTemplateEffectLayers
{
    public static IReadOnlyList<MobileTemplateLayeredEffect> Assign(IReadOnlyList<MobileTemplateScheduledEffect> effects)
    {
        var result=new List<MobileTemplateLayeredEffect>();
        foreach(string type in new[]{"videoFilter","sticker","compoundCaption"})
        {
            IEnumerable<MobileTemplateScheduledEffect> items=effects.Where(e=>e.Type==type);
            if(type=="videoFilter")items=items.GroupBy(e=>Path.GetFileName(e.Resource.FxFileName??string.Empty).Split('.')[0],StringComparer.Ordinal).SelectMany(g=>g);
            var lanes=Enumerable.Range(0,10).Select(_=>new List<MobileTemplateScheduledEffect>()).ToArray();
            foreach(var item in items)
            {
                foreach(var lane in lanes)
                {
                    if(!Fits(item,lane))continue;
                    lane.Add(item);var sorted=lane.OrderBy(e=>e.StartMilliseconds).ToArray();lane.Clear();lane.AddRange(sorted);break;
                }
            }
            for(int i=0;i<lanes.Length;i++)result.AddRange(lanes[i].Select(e=>new MobileTemplateLayeredEffect(e,i)));
        }
        return result;
    }
    private static bool Fits(MobileTemplateScheduledEffect item,List<MobileTemplateScheduledEffect> lane)
    {
        if(lane.Count==0)return true;
        double start=item.StartMilliseconds,end=item.EndMilliseconds;
        foreach(var existing in lane)
            if((start>=existing.StartMilliseconds&&start<existing.EndMilliseconds)||
               (end>=existing.StartMilliseconds&&end<existing.EndMilliseconds)||
               (existing.StartMilliseconds>=start&&existing.EndMilliseconds<=end))return false;
        var next=lane.FirstOrDefault(e=>e.StartMilliseconds>=start);
        var previous=lane.LastOrDefault(e=>e.StartMilliseconds<start);
        if(next is not null&&previous is not null)return end-start<=next.StartMilliseconds-previous.EndMilliseconds;
        return next is not null||previous is null||start>=previous.EndMilliseconds;
    }
}
