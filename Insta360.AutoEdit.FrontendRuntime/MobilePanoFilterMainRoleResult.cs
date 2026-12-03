namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterMainRoleDecision(bool Selected,bool UpdatePublicState,bool Holder);
/// <summary>Original MainRole GetResult47da7b8 decision. Public-state updates
/// occur even after rejection, except when the observation vector is empty.</summary>
public static class MobilePanoFilterMainRoleResult
{
    public static MobilePanoFilterMainRoleDecision Evaluate(bool holder,float duration,string activity,
        IReadOnlyList<int> flags,IReadOnlyList<int> weights,float shortThreshold,float longDuration,float longThreshold)
    {
        if(flags.Count==0)return new(false,false,holder);
        bool selected;
        if(holder)selected=4.0-duration<=0.000001;
        else
        {
            float lowRatio=weights.Count==0?0:(float)weights.Count(v=>v is -1 or 0)/weights.Count;
            bool activityBypass=activity is "ski" or "riding" or "diving";
            bool durationGate=3.0-duration<=0.000001
                &&(activityBypass||5.0-duration<=0.000001||(double)lowRatio-(double).9f<=0.000001);
            int sum=0;foreach(int flag in flags)sum=unchecked(sum+flag);
            float ratio=(float)sum/flags.Count;
            float threshold=(double)longDuration-duration<=0.000001?longThreshold:shortThreshold;
            selected=durationGate&&(double)(ratio-threshold)>0.000001;
        }
        return new(selected,true,holder);
    }
}
