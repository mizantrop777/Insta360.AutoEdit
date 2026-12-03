namespace Insta360.AutoEdit.MobileCompat.AutoDirection;
public sealed record MobileAutoDirectionInfo(double Time,bool Valid,MobileAutoDirectionVector Direction);
public sealed record MobileAutoDirectionRefinementResult(MobileAutoDirectionVector[] Directions,MobileAutoDirectionInfo[] Info);

/// <summary>Original forceRefineDirection (0x3f47964), after motion sampling
/// and before smoothDirection. Keeps the unnormalized zero-Z projection.</summary>
public static class MobileAutoDirectionRefinement
{
    public static MobileAutoDirectionRefinementResult Run(IReadOnlyList<double> times,
        IReadOnlyList<MobileAutoDirectionVector> raw,IReadOnlyList<MobileAutoDirectionVector> world,
        IReadOnlyList<MobileAutoDirectionQuaternion> quaternions,double degrees=30)
    {
        if(times.Count!=world.Count || raw.Count!=world.Count || quaternions.Count!=world.Count) throw new ArgumentException("Forward refinement arrays have different lengths.");
        var directions=raw.ToArray();var info=new MobileAutoDirectionInfo[world.Count];
        if(world.Count<=1 || times.Count<=1)
        {
            for(int i=0;i<info.Length;i++) info[i]=new(times[i],true,world[i]);
            return new(directions,info);
        }
        var main=MobileAutoDirectionDominantDirection.Calculate(raw,world,0,world.Count).Direction;
        for(int i=0;i<directions.Length;i++)
        {
            var q=quaternions[i];
            var projected=MobileAutoDirectionQuaternionMath.Rotate(new(-q.X,-q.Y,-q.Z,q.W),main);
            directions[i]=projected with {Z=0};
        }
        double cosine=Math.Cos(degrees*(Math.PI/180));
        for(int i=0;i<info.Length;i++)
        {
            var v=world[i];double dot=v.Z*main.Z+(v.X*main.X+v.Y*main.Y);
            info[i]=new(times[i],dot>cosine,v);
        }
        return new(directions,info);
    }
}
