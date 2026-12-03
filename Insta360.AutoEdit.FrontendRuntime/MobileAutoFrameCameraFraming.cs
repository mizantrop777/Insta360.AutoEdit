namespace Insta360.AutoEdit.FrontendRuntime;
public readonly record struct MobileAutoFrameFraming(float VerticalBias,float Distance);
/// <summary>Original assistant framing branch. PosPano InClsGroup uses ordinal
/// substring membership; it does not use Filter's lowercased classname parser.</summary>
public static class MobileAutoFrameCameraFraming
{
    private static readonly string[] Person=["Person","Rider","Baby","Kids","Camholder"];
    public static MobileAutoFrameFraming Select(string activity,string category,string displayName)
        =>activity=="riding"&&category=="hero"?new(-.15f,.75f):new(Person.Any(p=>displayName.Contains(p,StringComparison.Ordinal))?-.25f:0,.5f);
}
