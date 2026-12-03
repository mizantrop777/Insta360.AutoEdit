using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameCameraPoseResult(int Status,IReadOnlyList<MobileAutoFrameCameraInput> Inputs);
/// <summary>Original ordinary-trajectory sampling and strict single forward
/// state resolution. Multitarget and transition-proposal preprocessing precede it.</summary>
public static class MobileAutoFrameCameraPoseSelection
{
    public static MobileAutoFrameCameraPoseResult ResolveSingle(MobileAutoFrameFixedTemplate template,MobilePanoMainProposal major,MobilePanoMainProposal? forward,string activity,string category,IReadOnlyList<MobilePanoMainProposal>? materials=null)
    {
        var output=new List<MobileAutoFrameCameraInput>();if(major.Positions.Count==0)return new(363,output.AsReadOnly());
        foreach(var state in template.States)
        {
            int index=MobilePanoViewTransformer.OriginalRound(state.TimeRatio*(major.Positions.Count-1));
            if(index<0||index>=major.Positions.Count)throw new InvalidDataException("Camera template samples outside the source proposal.");
            var pose=major.Positions[index];
            if(materials is {Count:>0})
            {
                if(state.TargetId<1||state.TargetId>materials.Count)return new(368,output.AsReadOnly());
                var selected=materials[state.TargetId-1];
                if(selected.Positions.Count==0||pose.FrameIndex<selected.Positions[0].FrameIndex||pose.FrameIndex>selected.Positions[^1].FrameIndex)return new(368,output.AsReadOnly());
                int selectedIndex=pose.FrameIndex-selected.Positions[0].FrameIndex;
                if(selectedIndex<0||selectedIndex>=selected.Positions.Count)throw new InvalidDataException("Additional camera material requires the original dense frame trajectory.");
                pose=selected.Positions[selectedIndex];
            }
            if(state.Types.Count==1&&state.Types[0]=="forward")
            {
                if(forward is null||forward.Positions.Count==0)return new(368,output.AsReadOnly());
                pose=MobilePanoProposalPositionLookup.Find(forward,pose.FrameIndex,false);if(pose is null||pose.FrameIndex==-1)return new(368,output.AsReadOnly());
            }
            var framing=MobileAutoFrameCameraFraming.Select(activity,category,pose.DisplayName);output.Add(new(state,pose.Box,framing.VerticalBias,framing.Distance));
        }
        return new(0,output.AsReadOnly());
    }
}
