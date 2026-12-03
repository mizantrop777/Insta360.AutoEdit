namespace Insta360.AutoEdit.MobileCompat.AutoDirection;
/// <summary>Original Eigen two-sided Jacobi order/sign conventions.</summary>
public static class MobileAutoDirectionJacobiSvd
{
    public static double[] SmallestRightSingularVector(double[] columnMajor) =>
        MobileAutoDirectionSquareSvd.Decompose(columnMajor,3).Right.AsSpan(6,3).ToArray();
    public static double[] DominantLeftSingularVector4x4(double[] columnMajor) =>
        MobileAutoDirectionSquareSvd.Decompose(columnMajor,4).Left.AsSpan(0,4).ToArray();
}
