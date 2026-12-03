namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Factory type7 BoxKFTrackerPNM initialization and Propagate used by
/// LongTermLightMbTracker. Its seven-value state is advanced before each model
/// update, although this observed LongTerm branch never consumes GetState.</summary>
public sealed class MobilePanoMainTrackerPredictor
{
    private double[] _mean,_covariance;
    private readonly double[] _transition=new double[49],_noise=new double[49];
    public ReadOnlySpan<double> Mean=>_mean;
    public ReadOnlySpan<double> Covariance=>_covariance;
    public ReadOnlySpan<double> Transition=>_transition;
    public ReadOnlySpan<double> ProcessNoise=>_noise;
    public MobilePanoMainTrackerPredictor(MobilePanoMainCropBox box)
    {
        _mean=[Math.FusedMultiplyAdd(box.Width,.5,box.X),Math.FusedMultiplyAdd(box.Height,.5,box.Y),box.Width*box.Height,box.Width/box.Height,0,0,0];
        _covariance=new double[49];
        for (int i=0;i<7;i++)
        {
            _transition[i*7+i]=i<2 ? 100:1;
            _noise[i*7+i]=i<4 ? 1:i<6 ? .01:.0001;
            _covariance[i*7+i]=i<4 ? 10:10000;
        }
        _transition[4]=1;_transition[12]=1;_transition[20]=1;
    }
    public void Propagate()
    {
        if (!(_mean[2]+_mean[6]>=0)) _mean[6]=0;
        var mean=new double[7];
        for (int row=0;row<7;row++) for (int k=0;k<7;k++) mean[row]=Math.FusedMultiplyAdd(_transition[row*7+k],_mean[k],mean[row]);
        var intermediate=new double[49];var covariance=new double[49];
        for (int row=0;row<7;row++) for (int col=0;col<7;col++)
            for (int k=0;k<7;k++) intermediate[row*7+col]=Math.FusedMultiplyAdd(_transition[row*7+k],_covariance[k*7+col],intermediate[row*7+col]);
        for (int row=0;row<7;row++) for (int col=0;col<7;col++)
        {
            double value=0;for (int k=0;k<7;k++) value=Math.FusedMultiplyAdd(intermediate[row*7+k],_transition[col*7+k],value);
            covariance[row*7+col]=value+_noise[row*7+col];
        }
        _mean=mean;_covariance=covariance;
    }
}
