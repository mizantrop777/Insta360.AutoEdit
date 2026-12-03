namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

public readonly record struct MobileModelRotation(float X, float Y, float Z, float W);

/// <summary>Original BMG EulersToModelRotation0x455aa88. Keeps matrix multiplication,
/// native GLM inverse and largest-component quaternion conversion in that order.</summary>
public static class MobileBmgCameraRotation
{
    public static MobileModelRotation FromRadians(float tilt, float pan, float rotate)
    {
        if (!float.IsFinite(tilt) || !float.IsFinite(pan) || !float.IsFinite(rotate))
            throw new ArgumentException("Нефинитный угол камеры.");
        // Match the declared oracle host sincosf shims, not unverified Android libm.
        float ct = (float)Math.Cos(tilt), st = (float)Math.Sin(tilt);
        float cp = (float)Math.Cos(pan), sp = (float)Math.Sin(pan);
        float cr = (float)Math.Cos(rotate), sr = (float)Math.Sin(rotate);
        float[] baseMatrix = [cp, 0, -sp, 0, st * sp, ct, st * cp, 0, ct * sp, -st, ct * cp, 0, 0, 0, 0, 1];
        float[] rollMatrix = [cr, sr, 0, 0, -sr, cr, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1];
        return FromMatrix(Inverse(Multiply(baseMatrix, rollMatrix)));
    }

    internal static MobileModelRotation FromLookAngles(float tilt, float pan)
    {
        float ct = (float)Math.Cos(tilt), st = (float)Math.Sin(tilt);
        float cp = (float)Math.Cos(pan), sp = (float)Math.Sin(pan);
        float[] matrix = [cp, 0, -sp, 0, st * sp, ct, st * cp, 0, ct * sp, -st, ct * cp, 0, 0, 0, 0, 1];
        return FromMatrix(Inverse(matrix));
    }

    private static float[] Multiply(float[] a, float[] b)
    {
        float[] result = new float[16];
        for (int c = 0; c < 4; c++) for (int r = 0; r < 4; r++)
        {
            float first = a[r] * b[c * 4], second = a[4 + r] * b[c * 4 + 1];
            float third = a[8 + r] * b[c * 4 + 2], fourth = a[12 + r] * b[c * 4 + 3];
            result[c * 4 + r] = ((first + second) + third) + fourth;
        }
        return result;
    }

    private static float[] Inverse(float[] m)
    {
        float M(int c, int r) => m[c * 4 + r];
        float Cofactor(int c0, int r0, int c1, int r1) => MathF.FusedMultiplyAdd(M(c0, r0), M(c1, r1), -(M(c1, r0) * M(c0, r1)));
        float c00 = Cofactor(2, 2, 3, 3), c02 = Cofactor(1, 2, 3, 3), c03 = Cofactor(1, 2, 2, 3);
        float c04 = Cofactor(2, 1, 3, 3), c06 = Cofactor(1, 1, 3, 3), c07 = Cofactor(1, 1, 2, 3);
        float c08 = Cofactor(2, 1, 3, 2), c10 = Cofactor(1, 1, 3, 2), c11 = Cofactor(1, 1, 2, 2);
        float c12 = Cofactor(2, 0, 3, 3), c14 = Cofactor(1, 0, 3, 3), c15 = Cofactor(1, 0, 2, 3);
        float c16 = Cofactor(2, 0, 3, 2), c18 = Cofactor(1, 0, 3, 2), c19 = Cofactor(1, 0, 2, 2);
        float c20 = Cofactor(2, 0, 3, 1), c22 = Cofactor(1, 0, 3, 1), c23 = Cofactor(1, 0, 2, 1);
        float[][] fac = [[c00,c00,c02,c03], [c04,c04,c06,c07], [c08,c08,c10,c11],
            [c12,c12,c14,c15], [c16,c16,c18,c19], [c20,c20,c22,c23]];
        float[][] v = [[M(1,0),M(0,0),M(0,0),M(0,0)], [M(1,1),M(0,1),M(0,1),M(0,1)],
            [M(1,2),M(0,2),M(0,2),M(0,2)], [M(1,3),M(0,3),M(0,3),M(0,3)]];
        float[] raw = new float[16];
        for (int i = 0; i < 4; i++)
        {
            raw[i] = (v[1][i] * fac[0][i] - v[2][i] * fac[1][i]) + v[3][i] * fac[2][i];
            raw[4+i] = (v[0][i] * fac[0][i] - v[2][i] * fac[3][i]) + v[3][i] * fac[4][i];
            raw[8+i] = (v[0][i] * fac[1][i] - v[1][i] * fac[3][i]) + v[3][i] * fac[5][i];
            raw[12+i] = (v[0][i] * fac[2][i] - v[1][i] * fac[4][i]) + v[2][i] * fac[5][i];
        }
        float det = (m[0] * raw[0] - m[1] * raw[4]) + (m[2] * raw[8] - m[3] * raw[12]);
        float reciprocal = 1f / det;
        float[] result = new float[16];
        for (int c = 0; c < 4; c++) for (int r = 0; r < 4; r++)
        {
            float signed = ((c + r) & 1) == 0 ? raw[c * 4 + r] : -raw[c * 4 + r];
            result[c * 4 + r] = signed * reciprocal;
        }
        return result;
    }

    private static MobileModelRotation FromMatrix(float[] m)
    {
        float[] candidates = [(m[0] + m[5]) + m[10], (m[0] - m[5]) - m[10],
            (m[5] - m[0]) - m[10], (m[10] - m[0]) - m[5]];
        int biggest = 0;
        for (int i = 1; i < 4; i++) if (candidates[i] > candidates[biggest]) biggest = i;
        float component = MathF.Sqrt(candidates[biggest] + 1f) * .5f;
        float scale = .25f / component;
        return biggest switch
        {
            0 => new((m[6] - m[9]) * scale, (m[8] - m[2]) * scale, (m[1] - m[4]) * scale, component),
            1 => new(component, (m[1] + m[4]) * scale, (m[8] + m[2]) * scale, (m[6] - m[9]) * scale),
            2 => new((m[1] + m[4]) * scale, component, (m[6] + m[9]) * scale, (m[8] - m[2]) * scale),
            _ => new((m[8] + m[2]) * scale, (m[6] + m[9]) * scale, component, (m[1] - m[4]) * scale)
        };
    }
}
