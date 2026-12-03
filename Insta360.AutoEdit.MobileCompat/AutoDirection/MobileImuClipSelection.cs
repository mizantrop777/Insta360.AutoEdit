namespace Insta360.AutoEdit.MobileCompat.AutoDirection;
public readonly record struct MobileImuInterval(double Start,double End);
public sealed record MobileImuClipSelectionResult(int Code,MobileImuInterval[] Intervals);
/// <summary>GyroProcessImpl::ImuSelectClips0x6ee7314, normal whole-buffer route.
/// Requires the raw parsed gyro records and the stabilizer's smoothed AHRS query.</summary>
public static class MobileImuClipSelection
{
    public static MobileImuClipSelectionResult Select(IReadOnlyList<double[]> records,int gyroType,
        int ahrsCount,Func<double,MobileAutoDirectionQuaternion> smoothedQuaternion,double threshold,
        Action<int,MobileAutoDirectionVector>? observePreprocessed=null)
    {
        if(records.Count<5000)return new(-1,[]);
        if(ahrsCount<5000)return new(-2,[]);
        int count=records.Count-2;
        var rotated=new MobileAutoDirectionVector[count];var times=new double[count];
        for(int i=0;i<count;i++)
        {
            var input=MobileGyroAxes.Align(records[i+1],gyroType);double time=input[9]+.001;times[i]=time;
            var q=smoothedQuaternion(time);
            var forward=MobileAutoDirectionQuaternionMath.Rotate(new(-q.X,-q.Y,-q.Z,q.W),new(1,0,0));
            double angle=Math.Atan2(forward.Y,forward.X)*-.5,sine=Math.Sin(angle),cosine=Math.Cos(angle);
            var adjusted=new MobileAutoDirectionQuaternion(-cosine*q.X+sine*q.Y,-cosine*q.Y-sine*q.X,
                q.W*sine-cosine*q.Z,cosine*q.W+sine*q.Z);
            rotated[i]=MobileAutoDirectionQuaternionMath.Rotate(adjusted,new(-input[0],-input[1],-input[2]));
            observePreprocessed?.Invoke(i,rotated[i]);
        }
        var average=new MobileAutoDirectionVector[count];double sx=0,sy=0,sz=0;
        for(int i=0;i<=2000;i++){sx+=rotated[i].X;sy+=rotated[i].Y;sz+=rotated[i].Z;}
        for(int i=0;i<count;i++)
        {
            if(i>=1001&&i<count-1000)
            {
                sx+=rotated[i+1000].X-rotated[i-1001].X;sy+=rotated[i+1000].Y-rotated[i-1001].Y;
                sz=sz+rotated[i+1000].Z-rotated[i-1001].Z;
            }
            average[i]=new(sx/2001,sy/2001,sz/2001);
        }
        var ratios=new double[count];double total=0;
        for(int i=0;i<count;i++)
        {
            int start=i<=1000?0:i>=count-1000?count-2001:i-1000;
            int end=start+2000;double sum=0,product=1;int samples=0;
            for(int j=start;j<=end;j+=50){double value=Math.Abs(average[j].Z-1)+.1;sum+=value;product*=value;samples++;}
            ratios[i]=Math.Pow(product,1d/samples)/(sum/samples);total+=ratios[i];
        }
        double mean=total/count;var flags=new bool[count];int vectorEnd=count&~3;
        for(int i=0;i<count;i++){double value=i<vectorEnd?ratios[i]+(threshold-mean):ratios[i]+threshold-mean;flags[i]=value<=0;}
        var intervals=new List<MobileImuInterval>();bool inside=false;int first=0;
        for(int i=0;i<count;i++)
        {
            if(!inside){if(flags[i]){inside=true;first=i;}continue;}
            if(flags[i])continue;
            int end=Math.Min(i+1500,count-1);bool reconnect=false;
            for(int j=i;j<end;j++)if(flags[j]){reconnect=true;break;}
            if(reconnect)continue;
            if(i-first>=2101)intervals.Add(new(times[first],times[i]));
            inside=false;
        }
        // Original discards a run still open at the end of the buffer.
        return new(0,intervals.ToArray());
    }
}
