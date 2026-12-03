namespace Insta360.AutoEdit.MobileCompat.Apei;

public static class MobileApeiCyclingModelCatalog
{
    public const int PersonModelId = 73;
    public const int VehicleModelId = 74;

    public const string PersonModelFileName =
        "det_person_rbkc_7880M_94d45304.op11.FP16.ins";
    public const string VehicleModelFileName =
        "det_vehicle_sport_13G_3e0ac5c9.op11.FP16.ins";

    public const float PersonScoreThreshold = 0.45f;
    public const float VehicleScoreThreshold = 0.35f;
}

public static class MobileApeiCyclingFrameIndexCalculator
{
    private static readonly double[] NativePositions = [2.5, 3.5, 4.5, 5.5, 6.5];

    public static int[] Build(int totalFrameCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(totalFrameCount);

        double interval = totalFrameCount / 9.0;
        var result = new int[NativePositions.Length];
        for (int index = 0; index < NativePositions.Length; index++)
        {
            result[index] = (int)(interval * NativePositions[index]);
        }

        return result;
    }

    public static int[] Build(double durationSeconds, double framesPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(durationSeconds);
        ArgumentOutOfRangeException.ThrowIfNegative(framesPerSecond);
        return Build(checked((int)(durationSeconds * framesPerSecond)));
    }
}

public sealed class MobileApeiCyclingClassifier
{
    public const string RiderLabel = "Rider";
    public const string MotorcycleLabel = "Motorcycle";
    public const string BicycleLabel = "Bicycle";

    public int RiderFrameCount { get; private set; }
    public int VehicleFrameCount { get; private set; }

    public void Feed(IEnumerable<string> detectionClassNames)
    {
        ArgumentNullException.ThrowIfNull(detectionClassNames);

        bool riderSeen = false;
        bool vehicleSeen = false;
        foreach (string className in detectionClassNames)
        {
            if (!riderSeen && className.Contains(RiderLabel, StringComparison.Ordinal))
            {
                riderSeen = true;
            }

            if (!vehicleSeen &&
                (className.Contains(MotorcycleLabel, StringComparison.Ordinal) ||
                 className.Contains(BicycleLabel, StringComparison.Ordinal)))
            {
                vehicleSeen = true;
            }
        }

        if (riderSeen)
        {
            RiderFrameCount++;
        }

        if (vehicleSeen)
        {
            VehicleFrameCount++;
        }
    }

    public bool GetIsRiding() =>
        RiderFrameCount >= 5 ||
        (RiderFrameCount >= 4 && VehicleFrameCount >= 1) ||
        (RiderFrameCount >= 2 && VehicleFrameCount >= 2);

    public void Reset()
    {
        RiderFrameCount = 0;
        VehicleFrameCount = 0;
    }
}
