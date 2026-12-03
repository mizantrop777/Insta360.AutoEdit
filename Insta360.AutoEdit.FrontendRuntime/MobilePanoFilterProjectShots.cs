namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original GenProjectShots365e468 for current Highlight2 without APEI
/// after caller-provided OnChest normalization. Original120-second groups, shared limits,
/// ordered pools, repeat pass and long-recording round-robin cap are retained.</summary>
public static class MobilePanoFilterProjectShots
{
    private static readonly string[] DisplayNativeOrder={"forward_orient","animal","doing_highlight","hero","animal_interaction","landscape","main_role_and_partners","baby_kid","baby_kid_interaction","special_building"};
    public static bool Valid(MobilePanoFilterShot shot)=>shot.Duration>=2f&&shot.Duration<=20.5f&&MathF.Abs(shot.Duration-20.5f)>=.000001&&shot.Category!="other";
    public static IReadOnlyList<MobilePanoFilterShot> WithoutApei(MobilePanoFilterShotCoreResult core,
        IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> display,int fps,int totalFrames,bool onChest,CancellationToken cancellationToken=default)
    {
        // Original GenProjectShots has no separate OnChest selection branch;
        // its caller must supply the already-normalized maps.
        foreach(string key in new[]{"apei_focus","apei_landscape"})
            if(core.Primary.TryGetValue(key,out var values)&&values.Count>0||core.Secondary.TryGetValue(key,out values)&&values.Count>0)throw new InvalidDataException("This project route requires empty APEI sources.");
        return Generate(core,display,fps,totalFrames,onChest,new Dictionary<int,MobilePanoExtractedApeiShot>(),cancellationToken);
    }
    /// <summary>Original general GenProjectShots: display, unassociated primary
    /// Focus, then reserve pools share group budgets and frame coverage.</summary>
    public static IReadOnlyList<MobilePanoFilterShot> Generate(MobilePanoFilterShotCoreResult core,
        IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> display,int fps,int totalFrames,bool onChest,
        IReadOnlyDictionary<int,MobilePanoExtractedApeiShot> rawApeiShots,CancellationToken cancellationToken=default)
    {
        bool ValidForProject(MobilePanoFilterShot shot)
        {
            float seconds=MobilePanoFilterShotCore.Duration(shot.Proposal);
            if(seconds<2f||seconds>20.5f||Math.Abs((double)(seconds-20.5f))<.000001||shot.Category=="other")return false;
            if(rawApeiShots.TryGetValue(shot.Id,out var raw))return !raw.IsAsteroid&&!raw.IsLowScore;
            if(shot.Category.Contains("apei",StringComparison.Ordinal))throw new InvalidDataException("APEI project selection requires the shared-shot flag registry.");
            return true;
        }
        float duration=(float)totalFrames/fps;int count=(int)MathF.Ceiling(duration/120f);
        IReadOnlyList<IReadOnlyList<MobilePanoFilterShot>> Group(IEnumerable<MobilePanoFilterShot> source)
        {
            var groups=Enumerable.Range(0,count).Select(_=>new List<MobilePanoFilterShot>()).ToArray();
            foreach(var shot in MobilePanoFilterProjectSort.Time(source.Where(ValidForProject).ToArray()))
            {
                int frame=shot.Proposal.Positions[0].FrameIndex;
                for(int i=0;i<count;i++)if(frame>=unchecked(i*120*fps)&&frame<unchecked((i+1)*120*fps)){groups[i].Add(shot);break;}
            }
            return groups.Select(g=>MobilePanoFilterProjectSort.Priority(g)).ToArray();
        }
        var a=Group(DisplayNativeOrder.Where(display.ContainsKey).SelectMany(k=>display[k]));
        var b=Group(core.Primary.TryGetValue("apei_focus",out var primaryFocus)?primaryFocus.Where(s=>s.AssociatedCategory.Length==0):Array.Empty<MobilePanoFilterShot>());
        var secondaryOrder=core.NativeSecondaryOrder?.Snapshot()??core.Secondary.Keys.ToArray();
        var c=Group(secondaryOrder.SelectMany(key=>core.Secondary[key]));
        var budgets=Enumerable.Repeat(4,count).ToArray();var coverage=new int[totalFrames];var used=new HashSet<int>();
        var selected=MobilePanoFilterProjectPicker.Pick(a,budgets,coverage,used,true).ToList();
        if(duration<=600f)
        {
            selected.AddRange(MobilePanoFilterProjectPicker.Pick(b,budgets,coverage,used,false));
            selected.AddRange(MobilePanoFilterProjectPicker.Pick(c,budgets,coverage,used,false));
        }
        else
        {
            foreach(var reservePool in new[]{b,c})
            {
            var indexes=new int[count];
            while(selected.Count<20)
            {
                bool scanned=false;
                for(int group=0;group<count;group++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if(indexes[group]>=reservePool[group].Count)continue;scanned=true;
                    var shot=reservePool[group][indexes[group]++];int first=shot.Proposal.Positions[0].FrameIndex,last=shot.Proposal.Positions[^1].FrameIndex,maximum=0;
                    if(first<0||last>=totalFrames)throw new InvalidDataException("Project candidate outside recording.");
                    for(int frame=first;frame<=last;frame++)maximum=Math.Max(maximum,coverage[frame]);
                    if(budgets[group]<=0||maximum>=2)continue;
                    budgets[group]--;for(int frame=first;frame<=last;frame++)coverage[frame]++;
                    selected.Add(shot);if(selected.Count>=20)break;
                }
                if(!scanned)break;
            }
            }
        }
        return MobilePanoFilterProjectSort.Time(selected);
    }
}
