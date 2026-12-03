namespace Insta360.AutoEdit.MobileCompat.AutoDirection;

public sealed record MobileAutoDirectionPanoFlow(MobileAutoDirectionPoint[] Points,byte[] Status);
public sealed record MobileAutoDirectionPanoTrackResult(MobileAutoDirectionFrame Frame,long[] LostIds,long[] NewIds);

/// <summary>Normal trackFramePano parent (0x3f5614c), including middle-half
/// ROI, strict surviving-point bounds, persistent IDs and feature replenishment.</summary>
public sealed class MobileAutoDirectionPanoTracker
{
    private readonly int _width,_height,_top,_roiHeight;
    private readonly double _offset;
    private MobileAutoDirectionFrame? _previous;
    public long NextId {get;private set;}
    public long FrameCount {get;private set;}
    public MobileAutoDirectionPanoTracker(int width,int height,double offset)
    {
        if(width<2 || height<4) throw new ArgumentException("Invalid pano tracking dimensions.");
        _width=width;_height=height;_offset=offset;_top=height/4;_roiHeight=height/2;
    }
    public MobileAutoDirectionPanoTrackResult Update(byte[]? roiMask,
        Func<MobileAutoDirectionPoint[],bool,MobileAutoDirectionPanoFlow> track,
        Func<MobileAutoDirectionPoint[],MobileAutoDirectionPointInitialization> initialize)
    {
        if(roiMask!=null && roiMask.Length!=checked(_width*_roiHeight)) throw new ArgumentException("Invalid pano ROI mask.");
        var frame=new MobileAutoDirectionFrame(_width,_height,_offset);
        var surviving=new List<MobileAutoDirectionPoint>();var lost=new List<long>();var added=new List<long>();
        if(_previous!=null)
        {
            var previous=_previous.Points.Select(p=>new MobileAutoDirectionPoint(p.X,p.Y-_top)).ToArray();
            var flow=track(previous,FrameCount%10==0);
            if(flow.Points.Length!=previous.Length || flow.Status.Length!=previous.Length) throw new ArgumentException("Incomplete pano optical flow result.");
            for(int i=0;i<previous.Length;i++)
            {
                var p=flow.Points[i];
                bool valid=flow.Status[i]!=0 && p.X>0 && p.X<_width-1 && p.Y>0 && p.Y<_roiHeight-1;
                if(valid && roiMask!=null) valid=roiMask[(int)p.Y*_width+(int)p.X]!=0;
                if(valid) {frame.Append(_previous.Ids[i],new(p.X,p.Y+_top));surviving.Add(p);}
                else lost.Add(_previous.Ids[i]);
            }
        }
        var fresh=initialize(surviving.ToArray());
        foreach(var p in fresh.Points)
        {
            long id=NextId++;frame.Append(id,new(p.X,p.Y+_top));added.Add(id);
        }
        _previous=frame;FrameCount++;
        return new(frame,lost.ToArray(),added.ToArray());
    }
}
