namespace Insta360.AutoEdit.FrontendRuntime;
public readonly record struct MobilePanoForwardDenseSample(float Time,float X,float Y,float Z);
public readonly record struct MobilePanoForwardFlag(float Time,float Value);
// Raw record layout fields used by TransformForwardData: timestamp at+72,
// norm-gate vector doubles at+24,+32,+40. Sensor semantics belong to its parser.
public readonly record struct MobilePanoForwardGyroGate(double RawTimestamp,double X,double Y,double Z);
public readonly record struct MobilePanoForwardInterval(double Start,double End);

/// <summary>Original TransformForwardData 0x4ae47a4. Its gyro and clip interval
/// inputs must come from the original preceding IMU stages, not guessed flags.</summary>
public static class MobilePanoForwardTransformer
{
    public static MobilePanoMainProposal Transform(IReadOnlyList<MobilePanoForwardDenseSample> directions,
        IReadOnlyList<MobilePanoForwardFlag> flags,IReadOnlyList<MobilePanoForwardGyroGate> gyro,
        float startMicroseconds,string videoName,float fps,int width,int height,
        IReadOnlyList<MobilePanoForwardInterval> intervals,int gyroTimeBase)
    {
        if(directions.Count==0||!float.IsFinite(fps)||fps<=0||width<1||height<1||gyroTimeBase<1)throw new ArgumentException("Invalid Forward transformation inputs.");
        int step=(int)MathF.Round(fps*.6f,MidpointRounding.AwayFromZero);
        if(step<1)throw new ArgumentException("Forward sample step is zero.");
        var result=new MobilePanoMainProposal(-3,width,height,(int)fps){TrackerId=-3,VideoName=videoName};
        int frame=(int)((double)fps*directions[0].Time),flagIndex=0,gyroIndex=0;
        double rawOffset=(double)startMicroseconds/1000000.0;
        float offset=(float)rawOffset;
        var clipFrames=new HashSet<int>();
        for(int i=0;i<directions.Count;i+=step,frame+=step)
        {
            var sample=directions[i];
            if((int)MathF.Round(sample.Time*fps,MidpointRounding.AwayFromZero)<0)continue;
            float pitch=(float)Math.Asin(sample.Z);
            float yaw=(float)(Math.Tau-(float)Math.Atan2(sample.Y,sample.X));
            double wrapped=yaw%Math.Tau;
            float flag=0;
            if(flags.Count>0)
            {
                while(flagIndex+1<flags.Count&&flags[flagIndex].Time<sample.Time)flagIndex++;
                flag=(int)flags[flagIndex].Value;
            }
            bool gate=false;
            if(gyro.Count>0)
            {
                float Time(int index)=>(float)(gyro[index].RawTimestamp*1000.0*1000.0)/(float)gyroTimeBase;
                while(gyroIndex+1<gyro.Count&&Time(gyroIndex)<(float)(rawOffset+sample.Time))gyroIndex++;
                var g=gyro[gyroIndex];float x=(float)g.X,y=(float)g.Y,z=(float)g.Z;
                float norm=(float)Math.Sqrt((x*x+y*y)+z*z);gate=norm>.1;
            }
            double positionTime=(float)((float)frame/fps);
            bool clip=false;
            foreach(var range in intervals)
            {
                double begin=(float)(range.Start-offset),end=(float)(range.End-offset);
                if((positionTime>begin||Math.Abs(positionTime-begin)<1e-6)&&
                    (positionTime<end||Math.Abs(positionTime-end)<1e-6)){clip=true;clipFrames.Add(frame);break;}
            }
            float longitude=(float)wrapped;
            float latitude=(float)(Math.PI*.5-pitch);
            double boxWidth=MathF.Round((float)width*.335f,MidpointRounding.AwayFromZero);
            double boxHeight=Math.Round(boxWidth*.5625,MidpointRounding.AwayFromZero);
            float centerX=(float)((double)longitude/Math.Tau*width);
            float centerY=(float)((double)latitude/Math.PI*height);
            var box=new MobilePanoMainCropBox(centerX-boxWidth*.5,centerY-boxHeight*.5,boxWidth,boxHeight);
            var weights=new Dictionary<int,float>{{6,flag},{7,gate?1:0},{12,clip?1:0}};
            result.Append(frame,box,"forward",3,weights,false,[]);
        }
        result.TransformPositions(p=>clipFrames.Contains(p.FrameIndex)?p with{Weights=new Dictionary<int,float>(p.Weights){[12]=1}}:p);
        return result;
    }
}
