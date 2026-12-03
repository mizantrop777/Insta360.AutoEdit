using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Newtonsoft.Json.Linq;
internal static class ApeiPlaybackNativeCheck
{
    internal static int Run(string fixture,int expectedSuccessful,int total=42)
    {
        var doc=StrictJson.Parse(File.ReadAllBytes(fixture));
        int successful=0,early=0;
        foreach(var row in doc.Required("rows").ArrayItems())
        {
            if(row.Required("status").Int32Value()!=0)
            {
                Equal(368,row.Required("status").Int32Value());Equal(JTokenType.Null,row.Required("animation").Type);early++;continue;
            }
            if(row.TryProperty("jniStatus",out var jni))Equal(0,jni.Int32Value());
            var raw=row.Required("animation");
            var shot=new MobileAutoFrameShot(0,1,row.Required("category").StringValue()!,"travel","normal",true,10,raw.Required("startTime").DoubleValue(),raw.Required("endTime").DoubleValue(),"input.insv",raw,raw);
            var animation=MobileAutoFrameAnimation.Read(shot);var camera=new MobileAutoFrameCameraSpline(animation);var obj=new MobileAutoFrameObjectSpline(animation);
            foreach(var sample in row.Required("values").ArrayItems())
            {
                var actual=camera.Evaluate(sample.Required("t").DoubleValue());
                Check(sample,new double[]{actual.FovRadians,actual.Distance,actual.PreRollRadians,actual.PitchRadians,actual.YawRadians,actual.Rotation.X,actual.Rotation.Y,actual.Rotation.Z,actual.Rotation.W},true,row.Required("file").StringValue()!);
            }
            foreach(var sample in row.Required("objects").ArrayItems())
            {
                var actual=obj.Evaluate(sample.Required("t").DoubleValue());
                Check(sample,new double[]{actual.PreRollRadians,actual.PitchRadians,actual.YawRadians,actual.Rotation.X,actual.Rotation.Y,actual.Rotation.Z,actual.Rotation.W},false,row.Required("file").StringValue()!);
            }
            successful++;
        }
        Equal(expectedSuccessful,successful);Equal(total-expectedSuccessful,early);Console.WriteLine($"PASS original APEI camera/object playback: {successful} animations x8samples x2curves, {early} original status368; tolerance3e-5");return 0;
    }
    private static void Check(JToken sample,double[] actual,bool camera,string file)
    {
        double[] orientation=[sample.Required("preRoll").DoubleValue(),sample.Required("pitch").DoubleValue(),sample.Required("yaw").DoubleValue(),..sample.Required("quaternion").ArrayItems().Select(v=>v.DoubleValue())];
        double[] expected=camera?[sample.Required("fov").DoubleValue(),sample.Required("distance").DoubleValue(),..orientation]:orientation;
        for(int k=0;k<expected.Length;k++)Check(Math.Abs(actual[k]-expected[k])<=.00003,$"{file}/{(camera?"camera":"object")} t{sample.Required("t")} component{k}: native {expected[k]:R}, own {actual[k]:R}");
    }
    private static void Check(bool value,string message){if(!value)throw new InvalidDataException(message);}
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new InvalidDataException($"Expected {expected}, actual {actual}");}
}