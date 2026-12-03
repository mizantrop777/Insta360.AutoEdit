namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiQuaternionAverageResult(double[] Quaternion,double[] Covariance,
    double[] Eigenvalues,int Status);

/// <summary>Current weighted46141bc / unweighted460b374 quaternion averages.
/// Retains the original covariance, Householder tridiagonalization and implicit-shift QR algorithm.
/// Floating point accumulation in the portable Eigen stages may differ in the last bits.</summary>
public static class MobileApeiQuaternionAverage
{
    public static double[] Average(IReadOnlyList<double[]> values,IReadOnlyList<double>? weights=null)=>Analyze(values,weights).Quaternion;
    public static MobileApeiQuaternionAverageResult Analyze(IReadOnlyList<double[]> values,IReadOnlyList<double>? weights=null)
    {
        ArgumentNullException.ThrowIfNull(values);
        if(values.Count==0 || values.Any(q=>q.Length!=4 || q.Any(v=>!double.IsFinite(v))))throw new ArgumentException("A quaternion average requires nonempty finite four-component inputs.",nameof(values));
        if(weights is not null && (weights.Count!=values.Count || weights.Any(w=>!double.IsFinite(w) || w<0)))throw new ArgumentException("Weights must match the inputs and be finite and nonnegative.",nameof(weights));
        var covariance=new double[16];double total=0;
        for(int i=0;i<values.Count;i++)
        {
            var v=values[i];double[] q=weights is null?[v[3],v[0],v[1],v[2]]:v;double weight=weights is null?1:weights[i];total+=weight;
            for(int col=0;col<4;col++)for(int row=col;row<4;row++)covariance[col*4+row]=covariance[col*4+row]+(q[row]*weight)*q[col];
        }
        if(!(total>0))throw new ArgumentException("Quaternion weights must have a positive sum.",nameof(weights));
        double maximum=0;
        for(int i=0;i<16;i++){covariance[i]/=total;maximum=Math.Max(maximum,Math.Abs(covariance[i]));}
        if(maximum==0)maximum=1;for(int i=0;i<16;i++)covariance[i]/=maximum;
        var a=new double[4,4];for(int c=0;c<4;c++)for(int r=0;r<4;r++)a[r,c]=covariance[c*4+r];
        var tau=new double[3];
        for(int i=0;i<3;i++)
        {
            int size=3-i;var v=new double[size];double tail=0;for(int j=0;j<size;j++){v[j]=a[i+1+j,i];if(j>0)tail+=v[j]*v[j];}
            double c0=v[0],beta,t;
            if(tail<=2.2250738585072014e-308){beta=c0;t=0;Array.Clear(v);v[0]=1;}
            else
            {
                beta=Math.Sqrt(c0*c0+tail);if(c0>=0)beta=-beta;
                for(int j=1;j<size;j++)v[j]/=c0-beta;v[0]=1;t=(beta-c0)/beta;
            }
            tau[i]=t;
            if(t!=0)
            {
                var w=new double[size];
                for(int r=0;r<size;r++)
                {
                    double sum=0;for(int c=0;c<size;c++)sum+=a[i+1+Math.Max(r,c),i+1+Math.Min(r,c)]*v[c];w[r]=t*sum;
                }
                double dot=0;for(int j=0;j<size;j++)dot+=v[j]*w[j];double alpha=-.5*t*dot;
                for(int j=0;j<size;j++)w[j]+=alpha*v[j];
                for(int c=0;c<size;c++)for(int r=c;r<size;r++)a[i+1+r,i+1+c]-=v[r]*w[c]+w[r]*v[c];
            }
            for(int r=i+2;r<4;r++)a[r,i]=v[r-i-1];a[i+1,i]=beta;
        }
        var qmat=new double[4,4];for(int i=0;i<4;i++)qmat[i,i]=1;
        for(int i=2;i>=0;i--)
        {
            if(tau[i]==0)continue;var v=new double[3-i];v[0]=1;for(int r=i+2;r<4;r++)v[r-i-1]=a[r,i];
            for(int c=i+1;c<4;c++)
            {
                double sum=0;for(int r=i+1;r<4;r++)sum+=v[r-i-1]*qmat[r,c];sum=tau[i]*sum;
                for(int r=i+1;r<4;r++)qmat[r,c]-=v[r-i-1]*sum;
            }
        }
        var d=new double[4];var e=new double[3];for(int i=0;i<4;i++)d[i]=a[i,i];for(int i=0;i<3;i++)e[i]=a[i+1,i];
        int status=Solve(d,e,qmat),column=3;
        if(weights is null){column=0;for(int i=1;i<4;i++)if(d[i]>d[column])column=i;}
        double[] result=Enumerable.Range(0,4).Select(r=>qmat[r,column]).ToArray();
        if(weights is null)result=[result[1],result[2],result[3],result[0]];
        return new(result,covariance,d,status);
    }
    private static int Solve(double[] d,double[] e,double[,] q)
    {
        int end=3,iterations=0;
        while(true)
        {
            for(int i=0;i<end;i++)if(Math.Abs(e[i])<=Math.Max(2.2250738585072014e-308,(Math.Abs(d[i])+Math.Abs(d[i+1]))*4.440892098500626e-16))e[i]=0;
            while(end>0 && e[end-1]==0)end--;if(end==0)break;
            if(iterations==120)return 2;iterations++;int start=end-1;while(start>0 && e[start-1]!=0)start--;
            double delta=(d[end-1]-d[end])*.5,ev=e[end-1],shift;
            if(delta==0)shift=d[end]-Math.Abs(ev);
            else
            {
                double high=Math.Max(Math.Abs(delta),Math.Abs(ev)),low=Math.Min(Math.Abs(delta),Math.Abs(ev)),ratio=low/high,h=high*Math.Sqrt(ratio*ratio+1);
                shift=ev*ev==0?d[end]-ev/(delta+(delta>0?1:-1))*(ev/h):d[end]-ev*ev/(delta+(delta>0?h:-h));
            }
            double f=d[start]-shift,z=e[start];
            for(int k=start;k<end;k++)
            {
                double c,s;
                if(z==0){c=f>=0?1:-1;s=0;}
                else if(f==0){c=0;s=z>=0?-1:1;}
                else if(Math.Abs(f)<=Math.Abs(z))
                {
                    double t=f/z,u=Math.Sqrt(t*t+1);if(z<0)u=-u;s=-1/u;c=-(t*s);
                }
                else
                {
                    double t=z/f,u=Math.Sqrt(t*t+1);if(f<0)u=-u;c=1/u;s=-(t*c);
                }
                double sd=e[k],a=-s*sd+c*d[k],b=c*sd-s*d[k+1],cc=c*sd+s*d[k],dd=c*d[k+1]+s*sd;
                d[k]=c*a-s*b;d[k+1]=c*dd+s*cc;f=c*cc-s*dd;e[k]=f;
                if(k>start)e[k-1]=z*(-s)+c*e[k-1];
                if(k<end-1){z=e[k+1]*(-s);e[k+1]=c*e[k+1];}
                if(c!=1 || s!=0)for(int r=0;r<4;r++)
                {
                    double left=q[r,k],right=q[r,k+1];q[r,k]=right*(-s)+c*left;q[r,k+1]=c*right+s*left;
                }
            }
        }
        for(int i=0;i<3;i++)
        {
            int index=i;for(int j=i+1;j<4;j++)if(d[j]<d[index])index=j;
            if(index==i)continue;(d[i],d[index])=(d[index],d[i]);for(int r=0;r<4;r++)(q[r,i],q[r,index])=(q[r,index],q[r,i]);
        }
        return 0;
    }
}
