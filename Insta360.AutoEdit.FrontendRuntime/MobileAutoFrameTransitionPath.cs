namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original PreProcessT2TAndF2T inserts movement timing states and
/// transitions into a no_movement fixed template. Preserves native stored order,
/// including original transitions that are not rewritten by this step.</summary>
public static class MobileAutoFrameTransitionPath
{
    public static MobileAutoFrameFixedTemplate Prepare(MobileAutoFrameFixedTemplate template,MobilePanoMainProposal major,string transitionCategory,int smoothWindow)
    {
        int count=major.Positions.Count;
        if(transitionCategory!="no_movement"||count==0)return template with{Status=368};
        if(template.States.Count==0||template.Transitions.Count==0)throw new InvalidDataException("Transition path requires the generated no_movement template.");
        int first=0;
        for(int i=0;i<count;i++)if(major.Positions[i].DisplayName.Contains("move",StringComparison.Ordinal)){first=i;break;}
        int last=-1;
        for(int i=count-1;i>first;i--)if(major.Positions[i].DisplayName.Contains("move",StringComparison.Ordinal)){last=i;break;}
        int start=Math.Max(1,unchecked(first-2*smoothWindow)),end=Math.Min(count-2,unchecked(last+2*smoothWindow));
        int middle=unchecked(start+end)/2;
        var original=template.States[0];var states=template.States.ToList();
        states.InsertRange(1,new[]{original with{Id="id_move_start",TimeRatio=(float)start/count},original with{Id="id_move_mid",TimeRatio=(float)middle/count},original with{Id="id_move_end",TimeRatio=(float)end/count}});
        var transitions=template.Transitions.ToList();var firstTransition=transitions[0];
        transitions.InsertRange(1,new[]{new MobileAutoFrameTemplateTransition("id_move_start","id_move_mid",Array.AsReadOnly(new[]{.26f,0f,.6f,.2f})),new MobileAutoFrameTemplateTransition("id_move_mid","id_move_end",Array.AsReadOnly(new[]{.4f,.8f,.74f,1f})),firstTransition with{FromState="id_move_end"}});
        return template with{States=states.AsReadOnly(),Transitions=transitions.AsReadOnly()};
    }
}
