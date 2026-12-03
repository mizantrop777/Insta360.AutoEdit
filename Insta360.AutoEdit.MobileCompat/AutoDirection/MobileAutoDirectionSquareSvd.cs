namespace Insta360.AutoEdit.MobileCompat.AutoDirection;

/// <summary>Square 3x3 specialization of the original Eigen two-sided Jacobi
/// SVD. Keeps its rotation/sign convention, including equal-depth sign ties.</summary>
internal static class MobileAutoDirectionSquareSvd
{
    public static (double[] Left,double[] Right) Decompose(double[] columnMajor,int size)
    {
        if(columnMajor.Length!=size*size || columnMajor.Any(x=>!double.IsFinite(x))) throw new ArgumentException("A finite 3x3 matrix is required.");
        double scale=columnMajor.Max(Math.Abs);if(scale==0) scale=1;
        double[] a=columnMajor.Select(x=>x/scale).ToArray();
        double[] v=Enumerable.Range(0,size*size).Select(i=>i%size==i/size ? 1d:0d).ToArray();
        double[] u=v.ToArray();
        double maxDiagonal=Enumerable.Range(0,size).Max(i=>Math.Abs(a[i*size+i]));
        const double minimum=2.2250738585072014e-308,precision=4.440892098500626e-16;
        bool finished;
        do
        {
            finished=true;
            for(int p=1;p<size;p++) for(int q=0;q<p;q++)
            {
                double lower=a[q*size+p],upper=a[p*size+q];
                double bound=Math.Max(maxDiagonal*precision,minimum);
                if(Math.Abs(lower)<=bound && Math.Abs(upper)<=bound) continue;
                double d=a[p*size+p],x=a[q*size+q],c1,s1;
                if(Math.Abs(upper-lower)>=minimum)
                {
                    double tau=(d+x)/(upper-lower),root=Math.Sqrt(tau*tau+1);
                    s1=1/root;c1=tau/root;
                }
                else {s1=0;c1=1;}
                if(s1!=0 || c1!=1)
                {
                    double b=x*s1+c1*lower;
                    d=upper*s1+c1*d;x=x*c1-s1*lower;lower=b;
                }
                double s2,c2;
                double absolute=Math.Abs(lower);
                if(absolute+absolute>=minimum)
                {
                    double tau=(d-x)/(absolute+absolute),root=Math.Sqrt(tau*tau+1);
                    if(tau<=0) root=-root;
                    double t=1/(tau+root);
                    c2=1/Math.Sqrt(t*t+1);
                    s2=Math.Abs(t)*-((t<=0 ? -1d:1d)*(lower/absolute))*c2;
                }
                else {s2=0;c2=1;}
                double leftC=s1*s2+c1*c2,leftS=s1*c2-c1*s2;
                if(leftC!=1 || leftS!=0)
                {
                    for(int col=0;col<size;col++)
                    {
                        double aq=a[col*size+q],ap=a[col*size+p];
                        a[col*size+q]=leftC*aq-leftS*ap;
                        a[col*size+p]=leftS*aq+leftC*ap;
                    }
                    for(int row=0;row<size;row++)
                    {
                        double uq=u[q*size+row],up=u[p*size+row];
                        u[q*size+row]=leftC*uq-leftS*up;u[p*size+row]=leftS*uq+leftC*up;
                    }
                }
                if(s2!=0 || c2!=1)
                    for(int row=0;row<size;row++)
                    {
                        double aq=a[q*size+row],ap=a[p*size+row];
                        a[q*size+row]=c2*aq+s2*ap;a[p*size+row]=aq*-s2+c2*ap;
                        double vq=v[q*size+row],vp=v[p*size+row];
                        v[q*size+row]=c2*vq+s2*vp;v[p*size+row]=vq*-s2+c2*vp;
                    }
                maxDiagonal=Math.Max(maxDiagonal,Math.Max(Math.Abs(a[p*size+p]),Math.Abs(a[q*size+q])));
                finished=false;
            }
        } while(!finished);
        double[] singular=Enumerable.Range(0,size).Select(i=>Math.Abs(a[i*size+i])*scale).ToArray();
        for(int i=0;i<size;i++) if(a[i*size+i]<0)
            for(int row=0;row<size;row++) u[i*size+row]=-u[i*size+row];
        for(int i=0;i<size;i++)
        {
            int largest=i;
            for(int j=i+1;j<size;j++) if(singular[j]>singular[largest]) largest=j;
            if(singular[largest]==0) break;
            if(largest==i) continue;
            (singular[i],singular[largest])=(singular[largest],singular[i]);
            for(int row=0;row<size;row++)
            {
                (v[i*size+row],v[largest*size+row])=(v[largest*size+row],v[i*size+row]);
                (u[i*size+row],u[largest*size+row])=(u[largest*size+row],u[i*size+row]);
            }
        }
        return (u,v);
    }
}
