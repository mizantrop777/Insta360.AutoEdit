using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Pano music-only regeneration from the original editor mirror;
/// no new MAIN/Filter/Montage selection and no compounding of prior cuts/FOV.</summary>
public static class MobileAutoFrameMusicReediting
{
    public static MobileAutoFrameMovie Apply(MobileAutoFrameMovie current,MobileAutoFramePreparedMusic prepared,
        MobileAutoFrameMusicFeatureSet features,MobileAutoFrameWaveBeatSectionsResult rhythm,
        bool randomize=true,Func<uint>? entropy=null,CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if(!string.Equals(Path.GetFullPath(current.MusicPath),Path.GetFullPath(prepared.SourcePath),StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Music analysis belongs to a different soundtrack.");
        if(rhythm.Status!=0)throw new InvalidDataException($"Музыкальный анализ вернул код {rhythm.Status}.");
        var mirror=MobileAutoFrameMusicMirrorCodec.ReadFromMovie(current)
            ??throw new NotSupportedException("В этом проекте не сохранены исходные сцены до музыкальной нарезки. Требуется заново создать монтаж.");
        var snapshot=MobileAutoFrameMusicMirrorCodec.Write(mirror);
        var selected=MobileAutoFrameMusicBeatCutter.Select(mirror.Plan,features,rhythm,prepared.Samples.Length,prepared.SampleRate,(float)current.MusicStartSeconds,prepared.Samples);
        var edited=MobileAutoFrameMusicEditing.Apply(mirror.Plan,selected,mirror.RawPicked,mirror.Forward,randomize:randomize,entropy:entropy,cancellationToken:cancellationToken);
        var movie=MobileAutoFrameDesktopProject.CreateMovie(edited,prepared.SourcePath,prepared.WavPath);
        movie=MobileAutoFrameMusicMirrorCodec.Attach(movie,snapshot);
        var root=(JObject)movie.Raw.DeepClone();
        // Retain chosen track identity/gain without clearing the freshly measured beats.
        foreach(string key in new[]{"desktop_soundtrack","desktop_audio","desktop_initial_bgm"})
            if(current.Raw.TryProperty(key,out var value))root[key]=value.DeepClone();
        return MobileAutoFrameMovieCodec.Read(root.Utf8Json());
    }
}
