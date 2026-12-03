using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoMainBboxResult(IReadOnlyList<MobilePanoMainDetection> Detections,IReadOnlyList<int> PersonIndices);

/// <summary>Original Decider::PostProccessBbox0x48d6cf8 and HoiLinker.
/// Invoked after BOTH detector halves, before choosing object-scoring crops.
/// Keeps original gear-consumption and failed-merge mutation behavior.</summary>
public static class MobilePanoMainBboxPostprocessor
{
    private static readonly string[] People=["Person","Rider","Baby","Kids","Camholder"];
    private static readonly string[] Animals=["Bird","Mammal","Reptile","Aquatic animal"];
    private static readonly string[] Gear=["Surfboard","Skateboard","Ski","Parachute","Racket","Bow and arrow","Cart","Bicycle","Motorcycle","Segway","Wheelchair","Snowmobile","Golf cart","Jet ski"];
    private static bool Has(MobilePanoMainDetection d,string[] labels)=>d.Classifications.Any(c=>labels.Contains(c.ClassName,StringComparer.Ordinal));
    private static MobilePanoMainDetection[] AreaSort(IEnumerable<MobilePanoMainDetection> input,int width,int height)
    {
        var values=input.ToArray();foreach(var d in values)d.Weights.Set(0,(float)(d.Candidate.Width*d.Candidate.Height/unchecked(width*height)*100d));
        return MobileApeiNativeSort.DescendingIndices(values.Select(d=>(double)d.Weights.Items[0]).ToArray()).Select(i=>values[i]).ToArray();
    }
    public static MobilePanoMainBboxResult Process(IReadOnlyList<MobilePanoMainDetection> input,int width=1280,int height=640)
    {
        var values=AreaSort(input.Select(d=>d with{Weights=d.Weights.Clone()}),width,height);
        var people=new List<int>();var animals=new List<int>();var gear=new List<int>();var others=new List<int>();
        for(int i=0;i<values.Length;i++)
        {if(Has(values[i],People))people.Add(i);else if(Has(values[i],Animals))animals.Add(i);else if(Has(values[i],Gear))gear.Add(i);else others.Add(i);}
        var candidates=people.Concat(animals).ToArray();var output=new List<MobilePanoMainDetection>();
        if(candidates.Length==0)output.AddRange(others.Select(i=>values[i]));
        else
        {
            var consumed=new HashSet<int>();
            foreach(int i in people)foreach(int j in gear)
            {
                if(Interactive(values[i],values[j],true,width,height))values[i]=Merge(values[i],values[j],false,width,height);
                // The original consumes this gear observation even when the distance test fails.
                consumed.Add(j);
            }
            for(int i=0;i+1<candidates.Length;i++)
            {
                int source=candidates[i];if(consumed.Contains(source))continue;
                var current=values[source];bool merged=false;
                for(int j=i+1;j<candidates.Length;j++)
                {
                    int other=candidates[j];if(consumed.Contains(other))continue;
                    if(!Interactive(current,values[other],animals.Contains(source)||animals.Contains(other),width,height))continue;
                    current=Merge(current,values[other],true,width,height);
                    // Failed validation does not restore the previous temporary rectangle.
                    if(MobilePanoMainGeometry.ValidateBox(current.Candidate,width,height,.12f)!=MobilePanoMainBoxValidation.Valid)continue;
                    consumed.Add(other);merged=true;
                }
                if(merged){consumed.Add(source);output.Add(current);}
            }
            for(int i=0;i<values.Length;i++)if(!consumed.Contains(i))output.Add(values[i]);
        }
        var result=AreaSort(output,width,height);
        return new(Array.AsReadOnly(result),Array.AsReadOnly(Enumerable.Range(0,result.Length).Where(i=>Has(result[i],People)).Take(3).ToArray()));
    }
    private static bool Interactive(MobilePanoMainDetection a,MobilePanoMainDetection b,bool distance,int width,int height)
    {
        var x=a.Candidate;var y=b.Candidate;float aa=(float)(x.Width*x.Height),bb=(float)(y.Width*y.Height);
        if(MathF.Max(aa,bb)/MathF.Min(aa,bb)>10f)return false;
        if(!distance)return MobilePanoMainGeometry.Overlap(x,y,width,height)>=.2f;
        float gap=Distance(x,y,width,height);float ratio=(float)((double)gap/Math.Max(x.Width,x.Height));
        return ratio<=.25f;
    }
    private static float Distance(MobilePanoMainCandidate a,MobilePanoMainCandidate b,int width,int height)
    {
        var x=MobilePanoTargetGeometry.BoundingBoxCenter(a.X,a.Y,a.Width,a.Height,width,height,true);
        var y=MobilePanoTargetGeometry.BoundingBoxCenter(b.X,b.Y,b.Width,b.Height,width,height,true);
        if(MathF.Abs(x.X-y.X)>width*.5f){if(x.X<y.X)x=x with{X=x.X+width};else y=y with{X=y.X+width};}
        float dx=MathF.Abs(x.X-y.X),dy=MathF.Abs(x.Y-y.Y),hx=(float)((a.Width+b.Width)*.5),hy=(float)((a.Height+b.Height)*.5);
        if(dx<hx)return dy<hy?-1f:dy-hy;
        float gx=dx-hx;if(dy<hy)return gx;
        float gy=dy-hy;return MathF.Sqrt(MathF.FusedMultiplyAdd(gx,gx,gy*gy));
    }
    private static MobilePanoMainDetection Merge(MobilePanoMainDetection a,MobilePanoMainDetection b,bool union,int width,int height)
    {
        var box=a.Candidate;
        if(union)
        {
            var x=MobilePanoTargetGeometry.BoundingBoxCenter(box.X,box.Y,box.Width,box.Height,width,height,true);
            var y=MobilePanoTargetGeometry.BoundingBoxCenter(b.Candidate.X,b.Candidate.Y,b.Candidate.Width,b.Candidate.Height,width,height,true);
            if(x.X<width*.5f && box.X>=width*.5f)x=x with{X=x.X+width};
            if(y.X<width*.5f && b.Candidate.X>=width*.5f)y=y with{X=y.X+width};
            if(MathF.Abs(x.X-y.X)>width*.5f){if(x.X<y.X)x=x with{X=x.X+width};else y=y with{X=y.X+width};}
            double ax=(double)x.X-box.Width*.5,ay=(double)x.Y-box.Height*.5;
            double bx=(double)y.X-b.Candidate.Width*.5,by=(double)y.Y-b.Candidate.Height*.5;
            float left=(float)Math.Min(ax,bx),top=(float)Math.Min(ay,by);
            float right=(float)Math.Max(ax+box.Width,bx+b.Candidate.Width),bottom=(float)Math.Max(ay+box.Height,by+b.Candidate.Height);
            box=box with{X=left,Y=top,Width=right-left,Height=bottom-top};
        }
        var weights=new MobilePanoMainDetectionWeights();
        for(int i=0;i<6;i++)weights.Set(i,MathF.Max(a.Weights.Items[i],b.Weights.Items[i]));
        return a with{Candidate=box,Weights=weights,Classifications=Array.AsReadOnly(a.Classifications.Concat(b.Classifications).ToArray())};
    }
}
