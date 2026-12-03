using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed class MobileApeiTrackIdentityContext
{
    private int _count;
    internal int Next() => checked(++_count);
}

public sealed record MobileApeiObjectTrack(int Id, bool Activated, int StartFrame, int Frame, int Length,
    int State, int Kind, double Score, double ViewScore, bool Asteroid, int DetectionIndex, IReadOnlyList<double> Sfovs);

internal sealed record MobileApeiFovMatch(MobileApeiObjectTrack Track, bool Preferred);

/// <summary>Stateful ApeiFovByteTracker.Update0x3bc0088 and SingleObjectTrack lifecycle.
/// Consumes the per-frame candidates selected by GetBigboom; does not smooth or cut sections.</summary>
public sealed class MobileApeiFovByteTracker
{
    private readonly double _videoFps;
    private readonly MobileApeiTrackIdentityContext _identities;
    private readonly bool _ignoreUnknownKind;
    private MobileApeiFovTrackerConfig _config;
    private List<Track> _tracked = [], _lost = [], _removed = [];
    private int _frame = -1;

    public MobileApeiFovByteTracker(double videoFps, MobileApeiFovTrackerConfig config,
        MobileApeiTrackIdentityContext? identities = null)
    {
        if (!double.IsFinite(videoFps) || videoFps <= 0) throw new ArgumentOutOfRangeException(nameof(videoFps));
        ArgumentNullException.ThrowIfNull(config);
        _videoFps = videoFps;
        _config = config;
        _ignoreUnknownKind = config.NativeFlag72;
        _identities = identities ?? new();
    }

    public MobileApeiObjectTrack[] Tracked => Snapshot(_tracked);
    public MobileApeiObjectTrack[] Lost => Snapshot(_lost);
    public MobileApeiObjectTrack[] Removed => Snapshot(_removed);

    public void Reset()
    {
        _tracked.Clear(); _lost.Clear(); _removed.Clear(); _frame = -1;
    }

    public void ResetConfig(MobileApeiFovTrackerConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        _config = config;
        _frame = -1;
        // Native ResetCfg updates offset72, but keeps the copied runtime flag at80.
    }

    public MobileApeiObjectTrack[] Update(IReadOnlyList<ApeiModelResult> candidates, int frameIndex)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        _frame = frameIndex < 0 ? checked(_frame + 1) : frameIndex;
        // Native intentionally leaves tracked/lost state untouched on an empty frame.
        if (candidates.Count == 0) return [];
        var detections = candidates.Select((candidate, index) => Track.From(candidate, index)).ToArray();
        var high = detections.Where(t => t.Score >= _config.HighScoreThreshold).ToArray();
        var low = detections.Where(t => t.Score < _config.HighScoreThreshold && t.Score >= _config.LowScoreThreshold).ToArray();
        var activated = new List<Track>();
        var reactivated = new List<Track>();
        var newlyLost = new List<Track>();
        var newlyRemoved = new List<Track>();
        var unconfirmed = _tracked.Where(t => !t.Activated).ToArray();
        var pool = Joint(_tracked.Where(t => t.Activated), _lost).ToArray();
        var first = Match(pool, high, _config.FirstMatchThreshold);
        foreach (var pair in first.Matches)
        {
            Track track = pool[pair.Row];
            if (track.State == 1) { track.Update(high[pair.Column], _frame); activated.Add(track); }
            else { track.Reactivate(high[pair.Column], _frame); reactivated.Add(track); }
        }
        var remaining = first.UnmatchedRows.Select(index => pool[index]).Where(t => t.State == 1).ToArray();
        var second = Match(remaining, low, _config.SecondMatchThreshold);
        foreach (var pair in second.Matches)
        {
            Track track = remaining[pair.Row];
            if (track.State == 1) { track.Update(low[pair.Column], _frame); activated.Add(track); }
            else { track.Reactivate(low[pair.Column], _frame); reactivated.Add(track); }
        }
        foreach (int index in second.UnmatchedRows)
        {
            Track track = remaining[index];
            if (track.State != 2) { track.State = 2; newlyLost.Add(track); }
        }
        var pending = first.UnmatchedColumns.Select(index => high[index]).ToArray();
        var third = Match(unconfirmed, pending, .7);
        foreach (var pair in third.Matches)
        {
            Track track = unconfirmed[pair.Row];
            track.Update(pending[pair.Column], _frame);
            activated.Add(track);
        }
        foreach (int index in third.UnmatchedRows)
        {
            Track track = unconfirmed[index]; track.State = 3; newlyRemoved.Add(track);
        }
        foreach (int index in third.UnmatchedColumns)
        {
            Track track = pending[index];
            // Native compares each newly proposed track with the already activated
            // tracks before allocating an identity. Kind penalty is zero here.
            if (activated.Any(other => Distance(track, other, _config.MixingCoefficient, 0) < .5)) continue;
            if (track.Score < _config.NewTrackScoreThreshold || track.ViewScore <= _config.MinimumViewScore) continue;
            track.Activate(_identities.Next(), _frame);
            activated.Add(track);
        }
        foreach (Track track in _lost)
        {
            if ((double)(_frame - track.Frame) / _videoFps < _config.MaxLostTimeInSecond) continue;
            track.State = 3; newlyRemoved.Add(track);
        }
        _tracked = Joint(Joint(_tracked.Where(t => t.State == 1), activated), reactivated);
        _removed.AddRange(newlyRemoved);
        var activeIds = _tracked.Select(t => t.Id).ToHashSet();
        var removedIds = _removed.Select(t => t.Id).ToHashSet();
        _lost = _lost.Where(t => !activeIds.Contains(t.Id)).Concat(newlyLost).Where(t => !removedIds.Contains(t.Id)).ToList();
        RemoveDuplicates();
        if (_removed.Count > 1000) _removed = _removed.TakeLast(1000).ToList();
        return Snapshot(_tracked.Where(t => t.State == 1));
    }

    private MobileApeiTrackAssignmentResult Match(Track[] tracks, Track[] detections, double threshold)
    {
        double[][] matrix = tracks.Select(track => detections.Select(detection =>
            Distance(track, detection, _config.MixingCoefficient, _config.KindMismatchPenalty)).ToArray()).ToArray();
        return MobileApeiTrackAssignment.Solve(matrix, detections.Length, threshold);
    }

    /// <summary>TrackFov0x3bc4530: match one seed against preferred candidates, then fallback candidates.
    /// Native reconstructs the seed on each call, without allocating a track identity or changing its lists.</summary>
    public MobileApeiObjectTrack[] TrackFov(ApeiModelResult seed, IReadOnlyList<ApeiModelResult> fallbackCandidates,
        IReadOnlyList<ApeiModelResult> preferredCandidates, int frameIndex, double preferredThreshold, double fallbackThreshold)
    {
        var match = TrackFovWithSource(seed, fallbackCandidates, preferredCandidates, frameIndex, preferredThreshold, fallbackThreshold);
        return match is null ? [] : [match.Track];
    }

    internal MobileApeiFovMatch? TrackFovWithSource(ApeiModelResult seed, IReadOnlyList<ApeiModelResult> fallbackCandidates,
        IReadOnlyList<ApeiModelResult> preferredCandidates, int frameIndex, double preferredThreshold, double fallbackThreshold)
    {
        ArgumentNullException.ThrowIfNull(seed);
        ArgumentNullException.ThrowIfNull(fallbackCandidates);
        ArgumentNullException.ThrowIfNull(preferredCandidates);
        _frame = frameIndex;
        // This guard precedes the preferred branch in the original function.
        if (fallbackCandidates.Count == 0) return null;
        Track source = Track.From(seed, 0);
        source.Activated = true;
        foreach (var (candidates, threshold, preferred) in new[] {
            (preferredCandidates, preferredThreshold, true), (fallbackCandidates, fallbackThreshold, false) })
        {
            Track[] detections = candidates.Select((candidate, index) => Track.From(candidate, index)).ToArray();
            var assignment = Match([source], detections, threshold);
            if (assignment.Matches.Length == 0) continue;
            source.Reactivate(detections[assignment.Matches[0].Column], frameIndex);
            return new(Snapshot([source])[0], preferred);
        }
        return null;
    }

    private double Distance(Track a, Track b, double mixing, double kindPenalty)
    {
        double value = 1 - MobileApeiPanoSimilarity.Compare(a.Sfovs, b.Sfovs, false, mixing);
        if (a.Kind == 3 && _ignoreUnknownKind) return value;
        if (a.Kind != b.Kind) value += kindPenalty;
        if (a.Asteroid != b.Asteroid) value += .2;
        return value;
    }

    private void RemoveDuplicates()
    {
        var removeTracked = new HashSet<int>();
        var removeLost = new HashSet<int>();
        for (int i = 0; i < _tracked.Count; i++)
            for (int j = 0; j < _lost.Count; j++)
            {
                Track a = _tracked[i], b = _lost[j];
                if (1 - MobileApeiPanoSimilarity.Compare(a.Sfovs, b.Sfovs, false, .5) >= .15) continue;
                if (a.Frame - a.Start > b.Frame - b.Start) removeLost.Add(j);
                else removeTracked.Add(i);
            }
        _tracked = _tracked.Where((_, index) => !removeTracked.Contains(index)).ToList();
        _lost = _lost.Where((_, index) => !removeLost.Contains(index)).ToList();
    }

    private static List<Track> Joint(IEnumerable<Track> a, IEnumerable<Track> b)
    {
        var result = a.ToList();
        var ids = result.Select(t => t.Id).ToHashSet();
        foreach (Track track in b) if (ids.Add(track.Id)) result.Add(track);
        return result;
    }

    private static MobileApeiObjectTrack[] Snapshot(IEnumerable<Track> tracks) => tracks.Select(t =>
        new MobileApeiObjectTrack(t.Id, t.Activated, t.Start, t.Frame, t.Length, t.State, t.Kind,
            t.Score, t.ViewScore, t.Asteroid, t.DetectionIndex, Array.AsReadOnly((double[])t.Sfovs.Clone()))).ToArray();

    internal static int GetTrackKind(IReadOnlyCollection<int> indices) => indices.Contains(7) ? 2 :
        indices.Any(i => i is 5 or 6) ? 1 : indices.Any(i => i is >= 0 and <= 4) ? 0 : 3;

    private sealed class Track
    {
        public int Id, Start, Frame, Length, State, Kind, DetectionIndex;
        public bool Activated, Asteroid;
        public double Score, ViewScore;
        public double[] Sfovs = [];

        public static Track From(ApeiModelResult candidate, int index)
        {
            var attrs = MobileApeiOneShotCandidatePreprocessor.PrepareAttributes(candidate);
            int kind = GetTrackKind(attrs.Indices);
            return new() { Kind=kind, DetectionIndex=index, Score=candidate.Scores, ViewScore=candidate.ViewScores,
                Sfovs=candidate.Sfovs.ToArray(), Asteroid=MobileApeiViewKindClassifier.IsAsteroid(candidate.Sfovs) };
        }

        public void Activate(int id, int frame)
        {
            Id = id; Length = 0; State = 1; Activated = Start == 0; Start = Frame = frame;
        }

        public void Reactivate(Track detection, int frame)
        {
            Activated = true; Length = 0; State = 1; Frame = frame; Copy(detection);
        }

        public void Update(Track detection, int frame)
        {
            Activated = true; Length++; State = 1; Frame = frame; Copy(detection);
        }

        private void Copy(Track detection)
        {
            Kind=detection.Kind; DetectionIndex=detection.DetectionIndex; Score=detection.Score;
            ViewScore=detection.ViewScore; Sfovs=detection.Sfovs;
            // Native Update/ReActivate keep the original asteroid byte at56.
        }
    }
}
