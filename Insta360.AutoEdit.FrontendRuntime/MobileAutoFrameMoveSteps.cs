namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original LinSpace and base CamMover roll/zoom steps. LinSpace
/// always emits both endpoints, even for requested counts below two.</summary>
public static class MobileAutoFrameMoveSteps
{
    public static float[] LinSpace(float start,float end,int count)
    {
        if(count>1000000)throw new ArgumentOutOfRangeException(nameof(count));
        var result=new float[Math.Max(2,count)];result[0]=start;result[^1]=end;
        if(count>2)
        {
            float step=(end-start)/(count-1);
            for(int i=1;i<count-1;i++)result[i]=MathF.FusedMultiplyAdd(step,i,start);
        }
        return result;
    }
    public static float[] Zoom(float start,float end,int count)=>LinSpace(start,end,count);
    public static float[] Roll(float startDegrees,float endDegrees,int count,int direction)
    {
        float pi=BitConverter.Int32BitsToSingle(0x40490fdb);
        float start=startDegrees/360f;start+=start;start*=pi;start*=direction;
        float end=endDegrees/360f;end+=end;end*=pi;end*=direction;
        return LinSpace(start,end,count);
    }
    public static float[] TargetZoom(int count,double firstFraction,double middleFraction,float peakScale=.8f)
    {
        if(count<0||count>1000000)throw new ArgumentOutOfRangeException(nameof(count));
        int first=(int)((firstFraction+0d)*count),second=(int)((firstFraction+0d+middleFraction)*count);
        return Zoom(1,1,first+1)[..^1].Concat(Zoom(1,peakScale,second-first+1)[..^1]).Concat(Zoom(peakScale,1,count-second)).ToArray();
    }
    public static (int Code,float[] Values) TargetRoll(int count,double firstFraction,double middleFraction,float angleDegrees,int direction)
    {
        if(count<0||count>1000000)throw new ArgumentOutOfRangeException(nameof(count));
        if(count==0)return(-1,[]);
        int first=(int)((firstFraction+0d)*count),second=(int)((firstFraction+0d+middleFraction)*count);
        return(0,Roll(angleDegrees,0,first+1,direction)[..^1].Concat(Roll(0,-angleDegrees,second-first+1,direction)[..^1]).Concat(Roll(-angleDegrees,0,count-second,direction)).ToArray());
    }
}
