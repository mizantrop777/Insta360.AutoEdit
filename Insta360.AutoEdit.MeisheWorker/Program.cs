using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.MobileCompat.Templates;
internal static class Program
{
    private static int Main(string[] args)
    {
        if(!OperatingSystem.IsWindows()||args.Length!=2||args[0]!="--filter-stream")return 2;
        try
        {
            var job=MeisheFilterStreamJobCodec.Read(File.ReadAllBytes(Path.GetFullPath(args[1])));
            if(job.Version is not (1 or 2 or 3)||job.Width<=0||job.Height<=0||job.Width>7680||job.Height>7680||job.Width%2!=0||job.Height%2!=0||
                job.FrameRate<=0||job.FrameRate>120||job.TotalFrames<=0||job.BitRate<=0)throw new InvalidDataException("Invalid Meishe stream dimensions/timing.");
            if(File.Exists(job.OutputPath))throw new IOException("Meishe stream output already exists.");
            foreach(var effect in job.Effects)
                if(string.IsNullOrWhiteSpace(effect.InstanceId)||string.IsNullOrWhiteSpace(effect.PackageId)||
                    !double.IsFinite(effect.StartMilliseconds)||!double.IsFinite(effect.EndMilliseconds)||effect.EndMilliseconds<=effect.StartMilliseconds)
                    throw new InvalidDataException("Invalid Meishe effect interval.");
            foreach(var transition in job.Transitions??[])
                if(job.Version<2||string.IsNullOrWhiteSpace(transition.InstanceId)||string.IsNullOrWhiteSpace(transition.PackageId)||!double.IsFinite(transition.StartMilliseconds)||transition.DurationMilliseconds<=0)
                    throw new InvalidDataException("Invalid Meishe transition.");
            if(job.Effects.Any(e=>e.Caption is not null)&&job.Version!=3)throw new InvalidDataException("Caption frames require stream protocol3.");
            Directory.CreateDirectory(job.WorkDirectory);Directory.SetCurrentDirectory(job.WorkDirectory);
            using var sdk=new MeisheSdkSession(job);
            using var writer=new NativeVideoWriter(job.OutputPath,job.Width,job.Height,job.FrameRate,job.BitRate);
            using var input=Console.OpenStandardInput();
            byte[] rgb=new byte[checked(job.Width*job.Height*3)],a=new byte[checked(job.Width*job.Height*4)],b=new byte[a.Length],second=new byte[a.Length],secondRgb=new byte[rgb.Length];
            Console.WriteLine(MeisheStreamMessageCodec.Ready());Console.Out.Flush();
            for(int index=0;index<job.TotalFrames;index++)
            {
                input.ReadExactly(rgb);
                for(int pixel=0,source=0;source<rgb.Length;pixel+=4,source+=3)
                {a[pixel]=rgb[source];a[pixel+1]=rgb[source+1];a[pixel+2]=rgb[source+2];a[pixel+3]=255;}
                double milliseconds=index*1000d/job.FrameRate;
                long clock=checked((long)Math.Round(index*1_000_000d/job.FrameRate,MidpointRounding.AwayFromZero));
                var activeTransitions=(job.Transitions??[]).Where(t=>t.IncludesFrame(index,job.FrameRate)).ToArray();
                if(activeTransitions.Length>1)throw new InvalidDataException("Overlapping transitions are not a valid dual-input frame.");
                var activeReuseKeys=new HashSet<string>(StringComparer.Ordinal);
                var activeEffects=job.Effects.Where(effect=>MobileMeisheEffectTiming.Includes(effect.StartMilliseconds,effect.EndMilliseconds,milliseconds,effect.RightOpen)&&
                    (effect.Caption is not null||string.IsNullOrEmpty(effect.ReuseKey)||activeReuseKeys.Add(effect.ReuseKey))).ToArray();
                sdk.Synchronize(activeEffects,activeTransitions.SingleOrDefault());
                if(activeTransitions.Length==1)
                {
                    input.ReadExactly(secondRgb);
                    for(int pixel=0,source=0;source<secondRgb.Length;pixel+=4,source+=3)
                    {second[pixel]=secondRgb[source];second[pixel+1]=secondRgb[source+1];second[pixel+2]=secondRgb[source+2];second[pixel+3]=255;}
                    var transition=activeTransitions[0];long relative=clock-checked((long)(transition.StartMilliseconds*1000));
                    if(relative>5_000_000)relative=clock;
                    sdk.ApplyTransition(transition,a,second,b,job.Width,job.Height,relative);(a,b)=(b,a);
                }
                foreach(var effect in activeEffects)
                {
                    sdk.Apply(effect,a,b,job.Width,job.Height,effect.Caption is null?MobileMeisheEffectTiming.GetRelativeMicroseconds(clock,effect.StartMilliseconds):clock);(a,b)=(b,a);
                }
                for(int pixel=0,destination=0;destination<rgb.Length;pixel+=4,destination+=3)
                {rgb[destination]=a[pixel];rgb[destination+1]=a[pixel+1];rgb[destination+2]=a[pixel+2];}
                writer.WriteRgb24(rgb);Console.WriteLine(MeisheStreamMessageCodec.Frame(index+1));Console.Out.Flush();
            }
            writer.Finish();Console.WriteLine(MeisheStreamMessageCodec.Done(job.TotalFrames));Console.Out.Flush();return 0;
        }
        catch(Exception error)
        {
            Console.Error.WriteLine(error);Console.WriteLine(MeisheStreamMessageCodec.Error(error.Message));Console.Out.Flush();return 1;
        }
    }
}
