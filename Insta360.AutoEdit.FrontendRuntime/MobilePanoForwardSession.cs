using Insta360.AutoEdit.MobileCompat.AutoDirection;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Normal 512x256 pano Forward sampling session using the accepted
/// RGB provider, original mobile tracker procedure, and native SDK motion data.</summary>
public sealed class MobilePanoForwardSession(SdkOpenCvRgbResizer opencv)
{
    private readonly MobileAutoDirectionPanoTracker _tracker=new(512,256,0);
    private readonly MobilePanoKltTracker _klt=new(opencv);
    // findMovingDirectionInWorldWithTrackedPano reads setPano's vertical
    // radians-per-pixel field+840, not constructor's separate field+200.
    public const int AnalysisWidth=512,AnalysisHeight=256;
    public static double MotionThreshold=>Math.PI/(AnalysisHeight-1);
    private readonly MobileAutoDirectionMotionEstimator _motion=new(MotionThreshold);
    private readonly MobileAutoDirectionSystemState _state=new();
    private MobileAutoDirectionFrame? _previousFrame;
    private byte[]? _previousRoi;
    public MobileAutoDirectionSystemState State=>_state;
    public MobileAutoDirectionMotionResult Update(byte[] rgb,int width,int height,MediaSdkMotionSample sample)
    {
        byte[] gray=opencv.ForwardGray(rgb,width,height);
        byte[] roi=gray.AsSpan(512*64,512*128).ToArray();
        var tracked=_tracker.Update(null,(points,nearby)=>
        {
            if(_previousRoi==null)throw new InvalidOperationException("Missing previous Forward frame.");
            var flow=_klt.Track(_previousRoi,roi,512,128,points,nearby);
            return new(flow.Points,flow.Status);
        },existing=>_klt.Initialize(roi,512,128,null,existing));
        MobileAutoDirectionMotionResult motion=_previousFrame==null?new(default,0,0,0):_motion.Estimate(_previousFrame,tracked.Frame);
        var q=sample.RawQuaternion;
        if(q.Length!=4)throw new ArgumentException("Incomplete SDK quaternion.");
        _state.Append(sample.SourceTimestampMs*.001,motion.Direction,MobileAutoDirectionGyroConversion.ToForward(q[0],q[1],q[2],q[3]));
        _previousFrame=tracked.Frame;_previousRoi=roi;
        return motion;
    }
    public MobileAutoDirectionSystemResult Finish()=>_state.Finish();
}
