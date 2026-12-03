namespace Insta360.AutoEdit.MobileCompat.AutoDirection;

/// <summary>StabilizerUtil::QuatToGyrostablib (0x544418c), with constants
/// initialized by original 0x5446ba8, then the AnalyzePacket float inverse.</summary>
public static class MobileAutoDirectionGyroConversion
{
    public static float[] Convert(float x,float y,float z,float w)
    {
        float s1=.5f,s2=-.5f,s3=-.5f,s4=.5f,s5=z,s0=w,s17=x,s18=y;
        float s6=s1*s0,s7=s2*s0,s16=s3*s0,s19=-(s1*s17);
        s6=MathF.FusedMultiplyAdd(s4,s17,s6);s7=MathF.FusedMultiplyAdd(s4,s18,s7);
        s16=MathF.FusedMultiplyAdd(s4,s5,s16);s0=MathF.FusedMultiplyAdd(s4,s0,s19);
        s4=MathF.FusedMultiplyAdd(s2,s5,s6);s6=MathF.FusedMultiplyAdd(s3,s17,s7);
        s7=MathF.FusedMultiplyAdd(s1,s18,s16);s0=MathF.FusedMultiplyAdd(-s2,s18,s0);
        s4=MathF.FusedMultiplyAdd(-s3,s18,s4);s6=MathF.FusedMultiplyAdd(-s1,s5,s6);
        s1=MathF.FusedMultiplyAdd(-s2,s17,s7);s7=-.5f;s16=.5f;
        s0=MathF.FusedMultiplyAdd(-s3,s5,s0);s5=.5f;s2=.5f;
        s3=-(s4*s7);s17=s2*s4;s18=s2*s6;s19=s2*s1;
        s2=MathF.FusedMultiplyAdd(s0,s2,s3);s3=MathF.FusedMultiplyAdd(s0,s7,s17);
        s17=MathF.FusedMultiplyAdd(s0,s16,s18);s0=MathF.FusedMultiplyAdd(s0,s5,s19);
        s2=MathF.FusedMultiplyAdd(-s6,s16,s2);s18=MathF.FusedMultiplyAdd(s6,s5,s3);
        s17=MathF.FusedMultiplyAdd(s1,s7,s17);s19=MathF.FusedMultiplyAdd(s4,s16,s0);
        s3=MathF.FusedMultiplyAdd(-s1,s5,s2);s0=MathF.FusedMultiplyAdd(-s1,s16,s18);
        s1=MathF.FusedMultiplyAdd(-s4,s5,s17);s2=MathF.FusedMultiplyAdd(-s6,s7,s19);
        return [s0,s1,s2,s3];
    }
    public static MobileAutoDirectionQuaternion ToForward(float x,float y,float z,float w)
    {
        float[] q=Convert(x,y,z,w);
        float norm=(q[0]*q[0]+q[1]*q[1])+(q[2]*q[2]+q[3]*q[3]);
        return new(-q[0]/norm,-q[1]/norm,-q[2]/norm,q[3]/norm);
    }
}
