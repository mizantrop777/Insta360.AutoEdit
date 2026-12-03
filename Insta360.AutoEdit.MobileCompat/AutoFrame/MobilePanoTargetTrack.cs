using Insta360.AutoEdit.MobileCompat.FlatBuffers;

namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

/// <summary>Original Target bbox and stored-view branches through RecorderSection. A target
/// track is not yet a camera animation combined with project/player constraints.</summary>
public sealed class MobilePanoTargetTrack
{
    private readonly MobileTargetRecorderSection? _recorder;
    private readonly Dictionary<int, MobileTargetRecorderState>? _storedStates;
    private readonly double _sourceFramesPerSecond;
    private readonly int _firstFrame, _lastFrame;
    public IReadOnlyList<MobileTargetRecorderState> States { get; }
    public double BeginTimeMilliseconds { get; }
    public double EndTimeMilliseconds { get; }

    public MobilePanoTargetTrack(IReadOnlyList<MobilePanoPosition> positions, int sourceWidth, int sourceHeight,
        double sourceFramesPerSecond, bool isNewPlayer)
    {
        ArgumentNullException.ThrowIfNull(positions);
        if (!double.IsFinite(sourceFramesPerSecond) || sourceFramesPerSecond < 1 || sourceFramesPerSecond > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(sourceFramesPerSecond));
        if (positions.Count == 0) throw new ArgumentException("Пустая траектория цели.", nameof(positions));
        _sourceFramesPerSecond = sourceFramesPerSecond;
        _firstFrame = positions[0].FrameIndex;
        _lastFrame = positions[^1].FrameIndex;
        bool storedViews = positions.Any(p => p.StoredRenderView.Int32Field0 != -1);
        var viewBuilder = new MobilePanoTargetViewBuilder(sourceWidth, sourceHeight, (int)sourceFramesPerSecond);
        var states = new List<MobileTargetRecorderState>(positions.Count);
        int previousFrame = -1;
        foreach (var position in positions)
        {
            if (position.FrameIndex <= previousFrame) throw new ArgumentException("Кадры цели должны строго возрастать.", nameof(positions));
            if (storedViews)
            {
                states.Add(FromStoredView(position.StoredRenderView));
                previousFrame = position.FrameIndex;
                continue;
            }
            var view = viewBuilder.Build(position, isNewPlayer);
            var q = MobilePanoTargetGeometry.RotationFromBounds(position.Bounds, sourceWidth, sourceHeight);
            float yaw = view.YawDegrees;
            if (states.Count > 0)
            {
                // Native UnwrapAngles uses180/360 DEGREES here, before the
                // RecorderSection's separate circular interpolation.
                float previousYaw = states[^1].Angle84;
                while ((double)(yaw - previousYaw) > 180) yaw += -360f;
                while ((double)(yaw - previousYaw) < -180) yaw += 360f;
            }
            states.Add(new(view.TimestampMilliseconds, (float)((double)view.HorizontalFovDegrees / 180 * Math.PI),
                view.Distance, q.X, q.Y, q.Z, q.W, view.AuxiliaryField7, view.PitchDegrees, yaw, -1f));
            previousFrame = position.FrameIndex;
        }
        States = states.AsReadOnly();
        // The constructor uses double source FPS for bounds, but truncates FPS
        // to int for RenderViewRunner and its float timestamp. Keep both paths.
        BeginTimeMilliseconds = positions[0].FrameIndex / sourceFramesPerSecond * 1000;
        EndTimeMilliseconds = positions[^1].FrameIndex / sourceFramesPerSecond * 1000;
        // Native RecorderSection virtual GetBegin/GetEnd read the first/last
        // MODEL-STATE timestamps; its constructor's separate bounds do not override them.
        if (storedViews)
            _storedStates = positions.Select((p,i) => (p.FrameIndex, State:states[i])).ToDictionary(p => p.FrameIndex,p => p.State);
        else
            _recorder = new(states);
    }

    // Target switches the whole track once ANY stored Int32Field0 is non-sentinel.
    // It neither rebuilds individual sentinel entries nor unwraps stored yaw.
    private static MobileTargetRecorderState FromStoredView(MobilePanoStoredRenderView view)
    {
        if (view.FloatFields1To7.Count != 7)
            throw new InvalidDataException("Stored target view requires seven float slots.");
        var f = view.FloatFields1To7;
        float radians = BitConverter.UInt32BitsToSingle(0x3c8efa35);
        double pitch = (float)(f[1] * radians) * .5;
        double yaw = (float)(f[2] * radians) * .5;
        double roll = (float)(f[6] * radians) * .5;
        double cp = Math.Cos(pitch), sp = Math.Sin(pitch), cy = Math.Cos(yaw), sy = Math.Sin(yaw);
        double cr = Math.Cos(roll), sr = Math.Sin(roll);
        double a = sp * cy, b = sp * sy, c = cp * sy, d = cp * cy;
        float qx = (float)Math.FusedMultiplyAdd(a, cr, c * sr);
        float qy = (float)Math.FusedMultiplyAdd(c, cr, -(a * sr));
        float qz = (float)Math.FusedMultiplyAdd(d, sr, -(b * cr));
        float qw = (float)Math.FusedMultiplyAdd(d, cr, b * sr);
        return new(f[0], f[3] * radians, f[5], qx, qy, qz, qw, f[6], f[1], f[2], -1f);
    }

    public MobileTargetRecorderState Evaluate(double sourceMilliseconds)
    {
        if (!double.IsFinite(sourceMilliseconds)) throw new ArgumentOutOfRangeException(nameof(sourceMilliseconds));
        if (_storedStates is null) return _recorder!.Evaluate(sourceMilliseconds);
        // Original GetModelState selects GetOriginPanoView for stored tracks,
        // bypassing RecorderSection. Exact frame lookup, with endpoint clamps;
        // a missing interior frame returns the original identity state.
        double frame = sourceMilliseconds / 1000d * _sourceFramesPerSecond;
        int index = frame >= int.MaxValue ? int.MaxValue : frame <= int.MinValue ? int.MinValue : (int)frame;
        if (index <= _firstFrame) return States[0];
        if (index >= _lastFrame) return States[^1];
        return _storedStates.TryGetValue(index,out var state) ? state : new(0,0,0,0,0,0,1,0,0,0,-1);
    }
}
