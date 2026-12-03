namespace Insta360.AutoEdit.MobileCompat.AutoDirection;

public sealed record MobileAutoDirectionSystemResult(MobileAutoDirectionWorldTrack Track,MobileAutoDirectionInfo[] Info,MobileAutoDirectionVector[] Directions);
/// <summary>System processFrames state consumed by normal Finish2: times,
/// input orientations, raw directions, and rotated normalized world directions.
/// Viewport EK state is independent of these Finish2 inputs.</summary>
public sealed class MobileAutoDirectionSystemState
{
    private readonly List<double> _times=[];
    private readonly List<MobileAutoDirectionQuaternion> _quaternions=[];
    private readonly List<MobileAutoDirectionVector> _raw=[],_world=[];
    public IReadOnlyList<double> Times=>_times;
    public IReadOnlyList<MobileAutoDirectionQuaternion> Quaternions=>_quaternions;
    public IReadOnlyList<MobileAutoDirectionVector> Raw=>_raw;
    public IReadOnlyList<MobileAutoDirectionVector> World=>_world;
    public void Append(double time,MobileAutoDirectionVector raw,MobileAutoDirectionQuaternion quaternion)
    {
        if(!double.IsFinite(time) || (_times.Count>0 && time<=_times[^1]))throw new ArgumentException("Forward timestamps must increase.");
        var world=MobileAutoDirectionQuaternionMath.Rotate(quaternion,raw);
        double square=world.Z*world.Z+(world.X*world.X+world.Y*world.Y);
        if(square>0){double length=Math.Sqrt(square);world=new(world.X/length,world.Y/length,world.Z/length);}
        _times.Add(time);_quaternions.Add(quaternion);_raw.Add(raw);_world.Add(world);
    }
    public MobileAutoDirectionSystemResult Finish()
    {
        if(_times.Count<2)throw new InvalidOperationException("Forward requires at least two samples.");
        var refined=MobileAutoDirectionRefinement.Run(_times,_raw,_world,_quaternions,30);
        var smoothed=MobileAutoDirectionSmoothing.Run(refined.Directions,5,1);
        return new(new(_times,smoothed.Directions),refined.Info,smoothed.Directions);
    }
}
