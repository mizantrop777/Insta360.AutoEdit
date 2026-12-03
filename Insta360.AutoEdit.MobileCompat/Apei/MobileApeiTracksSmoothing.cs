namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Whole SmoothForTracks4679100, preserving vector order and ids.
/// Native fps/mode/second-flag arguments do not affect this function's computations;
/// its aspect flag selects the ordinary Euler/FOV callbacks.</summary>
public static class MobileApeiTracksSmoothing
{
    public static MobileApeiSmoothTrack[] Smooth(IReadOnlyList<MobileApeiSmoothTrack> tracks,
        int maximumFrame, MobileApeiSmoothingParameters parameters, bool wide = false)
    {
        var result = new MobileApeiSmoothTrack[tracks.Count];
        for (int i = 0; i < tracks.Count; i++)
        {
            var views = MobileApeiTrajectoryPostProcess.Process(tracks[i].Views, "fov", "quat", maximumFrame);
            views = MobileApeiAsteroidPostProcess.Process(views);
            views = MobileApeiTrajectorySmoothing.Smooth(views, parameters.Fov, parameters.Euler.Core, wide);
            result[i] = new(tracks[i].Id, views);
        }
        return result;
    }
}
