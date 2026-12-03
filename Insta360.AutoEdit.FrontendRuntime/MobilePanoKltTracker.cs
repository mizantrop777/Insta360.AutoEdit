using Insta360.AutoEdit.MobileCompat.AutoDirection;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoKltTrackResult(MobileAutoDirectionPoint[] Points,byte[] Status,float[] Error);

/// <summary>Actual pano KLT track: forward/backward SDK LK, mobile checks,
/// custom mobile corner refinement, optional proximity rejection.</summary>
public sealed class MobilePanoKltTracker(SdkOpenCvRgbResizer opencv)
{
    public MobileAutoDirectionPointInitialization Initialize(byte[] gray,int width,int height,byte[]? mask,
        IReadOnlyList<MobileAutoDirectionPoint> existing,int requested=0)
    {
        return MobileAutoDirectionPointInitializer.Initialize(width,height,mask,existing,requested,
            ()=>ToPairs(opencv.GoodFeatures(gray,width,height,mask)),
            tile=>
            {
                byte[] image=new byte[checked(tile.Width*tile.Height)];
                for(int y=0;y<tile.Height;y++) gray.AsSpan((tile.Y+y)*width+tile.X,tile.Width).CopyTo(image.AsSpan(y*tile.Width));
                return opencv.FastFeatures(image,tile.Width,tile.Height).Select(p=>new MobileAutoDirectionKeypoint(p.X,p.Y,p.Size,p.Angle,p.Response,p.Octave,p.ClassId)).ToArray();
            },points=>MobileAutoDirectionCorners.Refine(gray,width,height,points));
    }
    private static MobileAutoDirectionPoint[] ToPairs(float[] values)=>Enumerable.Range(0,values.Length/2).Select(i=>new MobileAutoDirectionPoint(values[2*i],values[2*i+1])).ToArray();

    public MobilePanoKltTrackResult Track(byte[] previous,byte[] next,int width,int height,
        IReadOnlyList<MobileAutoDirectionPoint> points,bool rejectNearby)
    {
        if(points.Count==0) return new([],[],[]);
        float[] source=points.SelectMany(p=>new[]{p.X,p.Y}).ToArray();
        var forward=opencv.KltFlow(previous,next,width,height,source);
        var backward=opencv.KltFlow(next,previous,width,height,forward.Points);
        static MobileAutoDirectionPoint[] Pairs(float[] values)=>Enumerable.Range(0,values.Length/2).Select(i=>new MobileAutoDirectionPoint(values[2*i],values[2*i+1])).ToArray();
        var moved=Pairs(forward.Points);
        MobileAutoDirectionKltChecks.ApplyFlowChecks(points,moved,Pairs(backward.Points),forward.Status,backward.Status,width);
        var refined=MobileAutoDirectionCorners.Refine(next,width,height,moved);
        if(rejectNearby) MobileAutoDirectionKltChecks.RejectNearbyRefinedPoints(refined,forward.Status,10d);
        return new(refined,forward.Status,forward.Error);
    }
}
