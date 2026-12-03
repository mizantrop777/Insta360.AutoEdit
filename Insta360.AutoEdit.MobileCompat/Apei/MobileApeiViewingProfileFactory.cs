namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiViewingProfile(string NativeVersionKey, MobileApeiViewingConfig Config,
    MobileApeiNmsSortField NmsSortField, double NativeScoreScale);

/// <summary>SelectViewingCfg0x3b876b8 after its original version registry has been initialized.</summary>
public static class MobileApeiViewingProfileFactory
{
    // This API expects ExtractVersion's output, not a model filename. Task values
    // retain their native numeric identities; their semantic names are not guessed.
    public static MobileApeiViewingProfile FromNativeVersionKey(string versionKey, bool portrait, int nativeTaskType)
    {
        ArgumentNullException.ThrowIfNull(versionKey);
        string key = versionKey.Length == 0 ? "ee692947" : versionKey;
        double score = .75, asteroid = .85, ranking = .86;
        double mixing = portrait ? .5 : .4, nms = portrait ? .65 : .58;
        var nmsSort = portrait || nativeTaskType != 0 ? MobileApeiNmsSortField.Combined : MobileApeiNmsSortField.Geometry;
        var panoSort = MobileApeiNmsSortField.Score;
        double[] retries = [.65, .55, .45, .35, -1];
        switch (key)
        {
            case "ee692947":
                asteroid = .7;
                nmsSort = MobileApeiNmsSortField.Combined;
                break;
            case "50361d62":
                nmsSort = MobileApeiNmsSortField.Combined;
                if (!portrait && nativeTaskType == 0)
                { score = .77; nmsSort = MobileApeiNmsSortField.Geometry; }
                break;
            case "0d04d87f":
                score = .5;
                asteroid = .75;
                ranking = portrait ? .52 : .8;
                retries = [.35, -1];
                panoSort = MobileApeiNmsSortField.ViewScore;
                break;
        }
        return new(key, new(score, asteroid, mixing, nms, ranking, Array.AsReadOnly(retries), panoSort), nmsSort, 50);
    }
}
