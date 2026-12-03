using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MediaRuntime;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Audio features in MusicTemplateGenerator's original sample/time domains.</summary>
public static class MobileAutoFrameMusicFeatures
{
    private static readonly Lazy<float[]> Hann=new(()=>ReadTable("music-hann-2048-native.json").Required("window").ArrayItems().Select(v=>v.SingleValue()).ToArray());
    private static readonly Lazy<(int Bin,float Weight)[][]> Mel=new(()=>ReadTable("music-mel-filter-22050-native.json").Required("weights").ArrayItems().Select(row=>row.ArrayItems().Select(v=>(v.ArrayItem(0).Int32Value(),v.ArrayItem(1).SingleValue())).ToArray()).ToArray());
    private static JToken ReadTable(string name)
    {
        using var stream=typeof(MobileAutoFrameMusicFeatures).Assembly.GetManifestResourceStream("Insta360.AutoEdit.MusicTables."+name)??throw new InvalidDataException("Missing original music coefficients.");
        using var reader=new StreamReader(stream);return StrictJson.Parse(reader.ReadToEnd());
    }
    /// <summary>Native median onset_strength defaults: 2048 Hann, 512 hop, constant center pad,
    /// 128 original Slaney mel filters, power2/dB, positive lag1 differences, median, three-frame pad.</summary>
    public static float[] OnsetStrength(ReadOnlySpan<float> samples,CancellationToken cancellationToken=default)
    {
        if(samples.Length==0) throw new ArgumentException("Music is empty.");
        int count=1+samples.Length/512;var db=new float[count][];var window=Hann.Value;var filters=Mel.Value;var input=new float[2048];
        for(int frame=0;frame<count;frame++)
        {
            cancellationToken.ThrowIfCancellationRequested();int start=frame*512-1024;
            for(int j=0;j<2048;j++){int index=start+j;input[j]=window[j]*(index>=0 && index<samples.Length?samples[index]:0);}
            var fft=NativeAudioFourier.RealTransform(input);var power=new float[1025];
            for(int j=0;j<1025;j++){float magnitude=float.Hypot(fft[j*2],fft[j*2+1]);power[j]=MathF.Pow(magnitude,2);}
            var bands=new float[128];
            for(int band=0;band<128;band++)
            {
                float sum=0;foreach(var coefficient in filters[band])sum=MathF.FusedMultiplyAdd(coefficient.Weight,power[coefficient.Bin],sum);
                bands[band]=10*MathF.Log10(MathF.Max(1e-10f,MathF.Abs(sum)));
            }
            db[frame]=bands;
        }
        // Native power_to_db takes the maximum of the lexicographically greatest row.
        int greatest=0;
        for(int frame=1;frame<count;frame++)
            for(int band=0;band<128;band++){if(db[greatest][band]<db[frame][band]){greatest=frame;break;}if(db[greatest][band]!=db[frame][band])break;}
        float floor=db[greatest].Max()-80;
        foreach(var bands in db) for(int band=0;band<128;band++)bands[band]=MathF.Max(bands[band],floor);
        var output=new float[count];var differences=new float[128];
        for(int frame=0;frame<count-3;frame++)
        {
            for(int band=0;band<128;band++)differences[band]=MathF.Max(0,db[frame+1][band]-db[frame][band]);
            Array.Sort(differences);output[frame+3]=(differences[63]+differences[64])*.5f;
        }
        return output;
    }

    public static float[] Rms(ReadOnlySpan<float> samples,int frame=2048,int hop=512,bool center=true)
    {
        if(frame<=0 || hop<=0) throw new ArgumentOutOfRangeException(nameof(frame));
        int pad=center?frame/2:0,padded=checked(samples.Length+2*pad);
        if(padded<frame) throw new ArgumentException("Input shorter than the uncentered frame.");
        int count=1+(padded-frame)/hop;var output=new float[count];
        for(int i=0;i<count;i++)
        {
            float sum=0;int start=i*hop-pad;
            for(int j=0;j<frame;j++){int index=start+j;float value=index>=0 && index<samples.Length?samples[index]:0;sum=MathF.FusedMultiplyAdd(value,value,sum);}
            output[i]=MathF.Sqrt(sum/frame);
        }
        return output;
    }
    public static int[] PeakPick(IReadOnlyList<float> onset,int preMax=3,int postMax=3,int preAvg=3,int postAvg=5,int wait=10,float delta=.5f)
    {
        if(preMax<0 || preAvg<0 || postMax<=0 || postAvg<=0 || wait<0 || delta<0) throw new ArgumentOutOfRangeException(nameof(preMax));
        if(onset.Count==0) throw new ArgumentException("Native peak_pick requires nonempty envelope.");
        var result=new List<int>();int last=int.MinValue;
        for(int i=0;i<onset.Count;i++)
        {
            float maximum=onset[Math.Max(0,i-preMax)];
            for(int j=Math.Max(0,i-preMax)+1;j<Math.Min(onset.Count,i+postMax);j++) maximum=MathF.Max(maximum,onset[j]);
            if(onset[i]!=maximum || onset[i]==0) continue;
            float mean;
            if(i<preAvg || i>=Math.Max(0,onset.Count-postAvg))
            {
                int start=Math.Max(0,i-preAvg),end=Math.Min(onset.Count,i+postAvg);float sum=0;
                for(int j=start;j<end;j++) sum=sum+onset[j];mean=sum/(end-start);
            }
            else
            {
                double sum=0;for(int j=i-preAvg;j<i+postAvg;j++) sum+=onset[Math.Clamp(j,0,onset.Count-1)];
                mean=(float)(sum/(preAvg+postAvg));
            }
            if(onset[i]<mean+delta) continue;
            if(i>unchecked(last+wait)){result.Add(i);last=i;}
        }
        return result.ToArray();
    }

    public static float[] TimesLike(int count,int rate=22050,int hop=512)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rate);
        float step=(float)hop/rate;var times=new float[count];for(int i=0;i<count;i++) times[i]=step*i;return times;
    }
}
