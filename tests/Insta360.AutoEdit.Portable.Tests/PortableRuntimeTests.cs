using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Stitching;

namespace Insta360.AutoEdit.Tests;

public sealed class PortableRuntimeTests
{
    [Fact]
    public void EffectsResolveBesideApplicationWithoutInstalledStudio()
    {
        string app = Path.Combine(Path.GetTempPath(), "autoedit-portable-example");
        var files = BundledMeisheRuntime.FromApplicationDirectory(app);
        Assert.Equal(Path.Combine(app, "runtime", "meishe-sdk", "NvEffectSdkCore.dll"), files.LibraryPath);
        Assert.Equal(Path.Combine(app, "runtime", "meishe-sdk", "meishesdk.lic"), files.LicensePath);
        Assert.StartsWith(Path.GetFullPath(app), files.LibraryPath);
    }

    [Fact]
    public void SourceVideoCacheInvalidatesForInputCalibrationAndSdkChanges()
    {
        string directory = Path.Combine(Path.GetTempPath(), "autoedit-key-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string input = Path.Combine(directory, "source.insv"), sdk = Path.Combine(directory, "sdk.dll");
            File.WriteAllBytes(input, [1, 2]); File.WriteAllBytes(sdk, [3, 4]);
            var selection = new StitchCalibrationSelection(StitchCalibrationProfile.Original, StitchCalibrationSelectionSource.User);
            string Key() => MediaSdkSourceVideoPreview.CacheKey([input], selection, sdk);
            string first = Key(); Assert.Equal(first, Key());
            selection = selection with { Profile = StitchCalibrationProfile.ProtectorA };
            Assert.NotEqual(first, Key()); selection = selection with { Profile = StitchCalibrationProfile.Original };
            File.WriteAllBytes(input, [1, 2, 3]); string changedInput = Key(); Assert.NotEqual(first, changedInput);
            File.WriteAllBytes(sdk, [3, 5]); Assert.NotEqual(changedInput, Key());
        }
        finally { Directory.Delete(directory, recursive: true); }
    }
}
