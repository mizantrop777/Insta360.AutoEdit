namespace Insta360.AutoEdit.MobileCompat.AutoDirection;
public sealed record MobileAutoDirectionDominantResult(MobileAutoDirectionVector Direction,float Coverage);

/// <summary>Original GenAvrDir and countMainIMUDirection. Votes are on the
/// original spherical grid; this is not a Euclidean average of motion vectors.</summary>
public static class MobileAutoDirectionDominantDirection
{
    public static MobileAutoDirectionVector[] Grid(int steps)
    {
        if(steps<1 || steps>1024) throw new ArgumentOutOfRangeException(nameof(steps));
        var result=new List<MobileAutoDirectionVector>();double increment=Math.PI/steps;
        for(int i=0;i<=steps;i++)
        {
            double angle=increment*i,sine=Math.Sin(angle),cosine=Math.Cos(angle);
            int count=(int)Math.Max(Math.Floor(sine*steps),1d);
            for(int j=0;j<count;j++)
            {
                double phi=(Math.Tau/count)*j;
                double x=sine*Math.Sin(phi),y=cosine,z=sine*Math.Cos(phi);
                double square=z*z+(x*x+y*y);
                if(square>0) {double length=Math.Sqrt(square);x/=length;y/=length;z/=length;}
                result.Add(new(x,y,z));
            }
        }
        return result.ToArray();
    }
    public static MobileAutoDirectionDominantResult Calculate(IReadOnlyList<MobileAutoDirectionVector> raw,
        IReadOnlyList<MobileAutoDirectionVector> world,int start,int end)
    {
        if(raw.Count!=world.Count || start<0 || end<start || end>raw.Count) throw new ArgumentException("Invalid dominant direction range.");
        var grid=Grid(20);int[] counts=new int[grid.Length];int valid=0;
        for(int i=start;i<end;i++)
        {
            if(Math.Abs(raw[i].Z)>.9d) continue;
            valid++;var v=world[i];
            for(int j=0;j<grid.Length;j++)
            {
                var q=grid[j];double dot=q.Z*v.Z+(q.X*v.X+q.Y*v.Y);
                if(dot>.9510565162951535d) counts[j]++;
            }
        }
        int best=0,maximum=0;
        for(int j=0;j<counts.Length;j++) if(counts[j]>maximum) {maximum=counts[j];best=j;}
        return new(grid[best],(float)maximum/(float)valid);
    }
}
