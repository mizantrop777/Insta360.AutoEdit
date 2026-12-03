namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>
/// Android PanoBatchL1Similarity, 0x3b2a548; scalar row body 0x3b332ec..0x3b3355c.
/// This is the native OneShot similarity, not a rectangle IoU approximation.
/// </summary>
public static class MobileApeiPanoSimilarity
{
    public static double Compare(IReadOnlyList<double> a, IReadOnlyList<double> b,
        bool weightedMode, double mixingCoefficient)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        if (a.Count < 6 || b.Count < 6)
            throw new ArgumentException("Native panorama similarity requires six SFOV components.");
        double ay = (a[0] + 180) * Math.PI / 180;
        double by = (b[0] + 180) * Math.PI / 180;
        if (Math.Abs(ay - by) - Math.PI > .000001)
        {
            if (by - ay > .000001) ay += 2 * Math.PI;
            else by += 2 * Math.PI;
        }
        double yawDistance = Math.Abs(ay - by);
        double ap = (a[1] - 90) * Math.PI / 180;
        double bp = (b[1] - 90) * Math.PI / 180;
        double pitchDistance = Math.Abs(bp - ap);
        double av = a[3] * Math.PI / 180;
        double bv = b[3] * Math.PI / 180;
        double verticalDistance = Math.Abs(av - bv);
        double fourthDistance = Math.Abs(a[4] - b[4]);
        double ar = (a[5] + 180) * Math.PI / 180;
        double br = (b[5] + 180) * Math.PI / 180;
        double remainderWeight = (1 - mixingCoefficient) * .5;
        double shapeWeight = weightedMode ? .1 : 1;
        double pitchWeight = weightedMode ? 1.5 : 1;
        // Preserve native operation order and the unclamped sine of component 5.
        // Component 2 is deliberately absent from this native similarity formula.
        double shape = ((fourthDistance + verticalDistance) * shapeWeight) * remainderWeight;
        double yaw = mixingCoefficient * yawDistance;
        double pitch = mixingCoefficient * (pitchDistance * pitchWeight);
        double angle = Math.Sin(Math.Abs(ar - br)) * remainderWeight;
        return 1 / ((((yaw + 1) + pitch) + shape) + angle);
    }

    public static double[][] CompareBatch(IReadOnlyList<double[]> a, IReadOnlyList<double[]> b,
        bool weightedMode, double mixingCoefficient)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        if (a.Count == 0 || b.Count == 0) return [];
        var matrix = new double[a.Count][];
        for (int i = 0; i < a.Count; i++)
        {
            matrix[i] = new double[b.Count];
            for (int j = 0; j < b.Count; j++)
                matrix[i][j] = Compare(a[i], b[j], weightedMode, mixingCoefficient);
        }
        return matrix;
    }
}
