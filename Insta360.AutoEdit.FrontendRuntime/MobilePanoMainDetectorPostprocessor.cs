namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>MAIN detector prefix through original module-specific filters.
/// Does not choose the Observer scheduling order or generate tracked proposals.
/// Building/Sculpture requires the Person observations selected by the caller's
/// actual Observer sequence; this class does not guess their frame ownership.</summary>
public sealed class MobilePanoMainDetectorPostprocessor
{
    public MobilePanoMainPersonState PersonState { get; } = new();
    private static readonly string[] Buildings = ["Building","Castle","Skyscraper","Tower","Lighthouse","Ancient building","Art building"];

    public IReadOnlyList<MobilePanoMainDetection> Process(MobilePanoMainModelRole role,
        IReadOnlyDictionary<string,float[]> outputs, IReadOnlyList<MobilePanoMainDetection>? personObservations = null)
    {
        if (role == MobilePanoMainModelRole.BuildingSculpture && personObservations is null)
            throw new ArgumentNullException(nameof(personObservations),"Observer must supply the relevant Person observations.");
        var contract = MobilePanoMainModelContract.ObservedMainModels.Single(c => c.Role == role);
        var profile = MobilePanoMainDetectorProfile.For(role);
        var raw = MobilePanoMainYoloX.DecodeBeforeNms(contract,outputs);
        var kept = MobilePanoMainYoloX.SelectMultiClassNms(raw,1280,profile.MinimumScore,
            MobilePanoMainDetectorProfile.ModelNmsThreshold,MobilePanoMainDetectorProfile.TopK);
        var mapped = kept.Select(i => MobilePanoMainYoloX.RemapPano(raw[i],640)).ToArray();
        if (role == MobilePanoMainModelRole.Person)
            mapped = PersonState.Update(mapped,640).Select(i => mapped[i]).ToArray();
        var detections = mapped.Select(d => new MobilePanoMainDetection(profile.ClassNames[d.ClassIndex],d)).ToArray();
        var pano = MobilePanoMainGeometry.SelectPanoNms(detections,MobilePanoMainDetectorProfile.PanoramaNmsThreshold);
        return role switch
        {
            MobilePanoMainModelRole.Person => MobilePanoMainPersonHandling.Apply(RemoveInvalidSize(pano,.15f)),
            MobilePanoMainModelRole.BuildingSculpture => RemoveFalseBuildings(
                RemoveInvalidSize(RemoveInvalidSize(pano,.3f,Buildings),.15f,["Sculpture"]),personObservations!),
            MobilePanoMainModelRole.VehicleSport => RemoveCars(pano),
            _ => pano
        };
    }

    /// <summary>Original RemoveSmallDet. NmsPano has exactly one label per
    /// retained detection; optional label selection therefore matches FindClsName.</summary>
    public static IReadOnlyList<MobilePanoMainDetection> RemoveInvalidSize(IReadOnlyList<MobilePanoMainDetection> detections,
        float minimumViewExtent, IReadOnlyList<string>? labelsToCheck = null)
    {
        float threshold = minimumViewExtent == -1f ? .12f : minimumViewExtent;
        return detections.Where(d => labelsToCheck is { Count: > 0 } && !labelsToCheck.Contains(d.ClassName,StringComparer.Ordinal) ||
            MobilePanoMainGeometry.ValidateBox(d.Candidate,1280,640,threshold) == MobilePanoMainBoxValidation.Valid).ToArray();
    }

    /// <summary>Original RemoveFalseDet0x3b81268, bbox1 normalization and
    /// float overlap compared with float0.8, preserving the boundary.</summary>
    public static IReadOnlyList<MobilePanoMainDetection> RemoveFalseBuildings(IReadOnlyList<MobilePanoMainDetection> buildings,
        IReadOnlyList<MobilePanoMainDetection> personObservations) => buildings.Where(b => !personObservations.Any(p =>
            MobilePanoMainGeometry.Overlap(b.Candidate,p.Candidate,1280,640,MobilePanoOverlapMode.LeftBox) > .8f)).ToArray();

    /// <summary>Original RemoveVehicleDet0x3b80d10 removes only Car.</summary>
    public static IReadOnlyList<MobilePanoMainDetection> RemoveCars(IReadOnlyList<MobilePanoMainDetection> detections)
        => detections.Where(d => d.ClassName != "Car").ToArray();
}
