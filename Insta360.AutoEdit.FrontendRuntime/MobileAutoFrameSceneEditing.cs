using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameSceneEditResult(int Status,MobileAutoFrameMovie Movie);
/// <summary>Original Movie.MoveFineShots/PopFineShot: edit both current shots and
/// pre-music mirror, unpick the removed raw filter, retain the music clock.</summary>
public static class MobileAutoFrameSceneEditing
{
    public const int InvalidShot=357;
    public static MobileAutoFrameSceneEditResult Move(MobileAutoFrameMovie movie,int source,int target)
    {
        if(source<0||target<0||source>=movie.Shots.Count||target>=movie.Shots.Count)return new(InvalidShot,movie);
        if(source==target)return new(0,movie);
        var shots=movie.Shots.ToList();var moved=shots[source];shots.RemoveAt(source);shots.Insert(target,moved);
        var mirror=MobileAutoFrameMusicMirrorCodec.ReadFromMovie(movie);
        if(mirror is not null)
        {
            CheckMirror(movie,mirror);var original=mirror.Plan.Shots.ToList();var item=original[source];original.RemoveAt(source);original.Insert(target,item);
            mirror=mirror with{Plan=mirror.Plan with{Shots=original.AsReadOnly()}};
        }
        return new(0,Commit(movie,shots,mirror));
    }
    public static MobileAutoFrameSceneEditResult Delete(MobileAutoFrameMovie movie,int fineShotId)
    {
        int index=movie.Shots.ToList().FindIndex(shot=>shot.FineShotId==fineShotId);
        if(index<0)return new(InvalidShot,movie);
        var shots=movie.Shots.ToList();var removed=shots[index];shots.RemoveAt(index);
        var mirror=MobileAutoFrameMusicMirrorCodec.ReadFromMovie(movie);
        if(mirror is not null)
        {
            CheckMirror(movie,mirror);var original=mirror.Plan.Shots.ToList();original.RemoveAt(index);
            var picked=mirror.RawPicked.ToDictionary(v=>v.Key,v=>v.Value);
            if(picked.ContainsKey(removed.FilterId))picked[removed.FilterId]=false;
            mirror=mirror with{Plan=mirror.Plan with{Shots=original.AsReadOnly()},RawPicked=picked};
        }
        return new(0,Commit(movie,shots,mirror));
    }
    private static void CheckMirror(MobileAutoFrameMovie movie,MobileAutoFrameMusicMirror mirror)
    {
        if(!movie.Shots.Select(s=>s.FineShotId).SequenceEqual(mirror.Plan.Shots.Select(s=>s.Shot.FineShotId)))
            throw new InvalidDataException("Порядок исходных сцен не соответствует текущему монтажу.");
    }
    private static MobileAutoFrameMovie Commit(MobileAutoFrameMovie movie,IReadOnlyList<MobileAutoFrameShot> shots,MobileAutoFrameMusicMirror? mirror)
    {
        var root=(JObject)movie.Raw.DeepClone();
        root["fine_shots"]=new JArray(shots.Select(s=>s.Raw.DeepClone()).ToArray());
        root["desktop_scene_edit_revision"]=1;
        if(mirror is not null)root["desktop_pre_music_mirror"]=MobileAutoFrameMusicMirrorCodec.Write(mirror);
        // The native container permits removing its final shot. Final desktop
        // project parsing/rendering still rejects emptiness; the editor UI must
        // enforce the phone's separate last-normal-node guard before this call.
        return shots.Count==0?movie with{Shots=shots,Raw=root}:
            MobileAutoFrameMovieCodec.Read(root.Utf8Json());
    }
}
