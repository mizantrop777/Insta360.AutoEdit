using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

public sealed record MobileAutoFrameShot(
    int FineShotId, int FilterId, string FilterName, string SceneName, string ShotType,
    bool IsApeiShot, double RenderDurationSeconds, double SourceStartMilliseconds,
    double SourceEndMilliseconds, string SourceVideoName, JToken Animation, JToken Raw);

public sealed record MobileAutoFrameMovie(
    IReadOnlyList<MobileAutoFrameShot> Shots, string MusicPath,
    double MusicStartSeconds, double MusicEndSeconds, int MusicLoopTimes,
    IReadOnlyList<double> Beats, JToken Raw)
{
    public bool HasMusicEdit => MusicEndSeconds > MusicStartSeconds;
    public double DurationSeconds => Shots.Sum(shot => shot.RenderDurationSeconds);
}
