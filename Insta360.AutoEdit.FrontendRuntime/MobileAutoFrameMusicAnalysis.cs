namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameMusicFeatureSet(float[] Rms,float[] RmsTimes,float[] Onset,float[] PeakTimes,float[] PeakWeights);
/// <summary>MusicTemplateGenerator feature order before WaveBeat inference and BeatPick.</summary>
public static class MobileAutoFrameMusicAnalysis
{
    public static MobileAutoFrameMusicFeatureSet PrepareFeatures(ReadOnlySpan<float> samples,CancellationToken cancellationToken=default)
    {
        if(samples.Length==0) throw new InvalidDataException("MusicTemplateGenerator: empty music (200).");
        float total=0;foreach(float value in samples)total=total+MathF.Abs(value);
        if(total/samples.Length<.001d)throw new InvalidDataException("MusicTemplateGenerator: silent music (200).");
        cancellationToken.ThrowIfCancellationRequested();
        var rms=MobileAutoFrameMusicFeatures.Rms(samples);var rmsTimes=MobileAutoFrameMusicFeatures.TimesLike(rms.Length);
        var onset=MobileAutoFrameMusicFeatures.OnsetStrength(samples,cancellationToken);var onsetTimes=MobileAutoFrameMusicFeatures.TimesLike(onset.Length);
        var peaks=MobileAutoFrameMusicFeatures.PeakPick(onset);
        return new(rms,rmsTimes,onset,peaks.Select(i=>onsetTimes[i]).ToArray(),peaks.Select(i=>onset[i]).ToArray());
    }
}
