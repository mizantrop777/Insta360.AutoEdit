using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original TargetToTarget default mover. Explicit discrete choices
/// allow native recorded controls; random selection is a separate caller stage.</summary>
public static class MobileAutoFrameTargetToTargetMover
{
    private static int PythonRound(float value)
    {
        float fraction=value-MathF.Floor(value);
        if(Math.Abs(.5-(double)fraction)<.000001){int integer=(int)value;return unchecked(integer+(integer&1));}
        return (int)MathF.Round(value,MidpointRounding.AwayFromZero);
    }
    public static (int Code,MobilePanoMainProposal? Proposal) Move(MobilePanoMainProposal first,MobilePanoMainProposal second,
        float peakZoom=.8f,int rollDirection=1)
        =>MoveCore(first,second,()=> (peakZoom,rollDirection));
    public static (int Code,MobilePanoMainProposal? Proposal) MoveNormal(MobilePanoMainProposal first,MobilePanoMainProposal second,
        bool fixedChoices=false,Func<uint>? entropy=null)
    {
        (float Peak,int Direction) Choose()
        {
            if(fixedChoices)return(.8f,1);
            int Pick()=>entropy is null?MobileAutoFrameRandomSamples.Sample(2,1)[0]:MobileAutoFrameRandomSamples.Sample(2,1,entropy())[0];
            int direction=Pick()==0?1:-1;float peak=Pick()==0?.8f:1.2f;return(peak,direction);
        }
        return MoveCore(first,second,Choose);
    }
    private static (int Code,MobilePanoMainProposal? Proposal) MoveCore(MobilePanoMainProposal first,MobilePanoMainProposal second,
        Func<(float Peak,int Direction)> choose)
    {
        if(first.Positions.Count==0||second.Positions.Count==0)throw new ArgumentException("Target movement needs two nonempty tracks.");
        int fps=first.FramesPerSecond,start=first.Positions[0].FrameIndex,last=first.Positions[^1].FrameIndex,
            next=second.Positions[0].FrameIndex,end=second.Positions[^1].FrameIndex;
        float gap=(float)(next-last)/fps;
        if(gap>3f||(float)(end-start)/fps<3f)return(1,null);
        float span=Math.Max(.5f,gap);
        int center=PythonRound((float)(unchecked(next+last)*.5d)),half=PythonRound((span*.5f)*fps);
        int begin=center-half,finish=center+half;
        if(start>begin||end<finish)return(1,null);
        int firstOffset=Math.Min(first.Positions.Count-1,begin-start),secondOffset=Math.Max(finish-next,0);
        var left=MobileAutoFrameProposalCuts.CopyIndices(first,0,firstOffset);
        var right=MobileAutoFrameProposalCuts.CopyIndices(second,secondOffset,-1);
        if(left.Code!=0||right.Code!=0||MobilePanoFilterShotCore.Duration(left.Proposal)<1f||MobilePanoFilterShotCore.Duration(right.Proposal)<1f)return(1,null);
        if(firstOffset<0||secondOffset>=second.Positions.Count)throw new InvalidDataException("Target mover offsets exceed sparse input.");
        var a=first.Positions[firstOffset];var b=second.Positions[secondOffset];
        var pointA=MobilePanoTargetGeometry.BoundingBoxCenter(a.Box.X,a.Box.Y,a.Box.Width,a.Box.Height,first.SourceWidth,first.SourceHeight,true);
        var pointB=MobilePanoTargetGeometry.BoundingBoxCenter(b.Box.X,b.Box.Y,b.Box.Width,b.Box.Height,second.SourceWidth,second.SourceHeight,true);
        float angle=MobileAutoFrameMoveGeometry.AngleDegrees(MobileAutoFrameMoveGeometry.PlaneToSphere(pointA,first.SourceWidth,first.SourceHeight),MobileAutoFrameMoveGeometry.PlaneToSphere(pointB,second.SourceWidth,second.SourceHeight));
        if(!(angle>=30f))return(1,null);
        var middle=MobileAutoFrameProposalCuts.CopyIndices(first,0,0).Proposal;
        void Add(MobilePanoMainProposal destination,MobilePanoMainPosition p,int frame,MobilePanoMainCropBox box,float score,float auxiliary,string label)=>
            destination.Append(frame,box,label,score,p.Weights,p.SourceFlag,p.Histogram,p.AuxiliaryFeatures,auxiliary,p.Forward);
        var offset=MobileAutoFrameMoveGeometry.OffsetPoint(pointA,pointB,first.SourceWidth,first.SourceHeight,0,1,0);
        Add(middle,a,a.FrameIndex,a.Box,a.Weight,a.AuxiliaryScore,"move");
        double width=(a.Box.Width+b.Box.Width)*.5,height=(a.Box.Height+b.Box.Height)*.5;
        int mid=(int)(unchecked(a.FrameIndex+b.FrameIndex)*.5d);
        Add(middle,a,mid,new((float)(offset.X-(float)(width*.5)),(float)(offset.Y-(float)(height*.5)),width,height),a.Weight,(a.AuxiliaryScore+b.AuxiliaryScore)*.5f,"move");
        Add(middle,b,b.FrameIndex,b.Box,b.Weight,b.AuxiliaryScore,"move");MobilePanoPreRenderCompletion.Complete(middle);
        int count=left.Proposal.Positions.Count+middle.Positions.Count+right.Proposal.Positions.Count;
        double firstFraction=(double)left.Proposal.Positions.Count/count,middleFraction=(double)middle.Positions.Count/count;
        var choices=choose();
        var zoom=MobileAutoFrameMoveSteps.TargetZoom(count,firstFraction,middleFraction,choices.Peak);
        var roll=MobileAutoFrameMoveSteps.TargetRoll(count,firstFraction,middleFraction,0,choices.Direction).Values;
        var output=middle.Copy();output.ReplacePositions([]);int index=0;
        foreach(var part in new[]{left.Proposal,middle,right.Proposal})foreach(var p in part.Positions)
        {Add(output,p,p.FrameIndex,MobileAutoFrameMoveGeometry.ZoomBox(p.Box,zoom[index]),p.Weight,roll[index],p.DisplayName);index++;}
        if(MobilePanoFilterShotCore.Duration(output)>6f)MobileAutoFrameProposalCuts.CenterCut(output,6,-1);
        MobilePanoPreRenderCompletion.Complete(output);MobilePanoProposalSmoothing.Smooth(output,18,2);output.ClipType=2;
        return(0,output);
    }
}
