using Insta360.AutoEdit.MobileCompat.Apei;

namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoMainClassification(string ClassName,float Score);

/// <summary>Original ClassifierProcess::Postprocess0x37fbf98, tasks39/40.
/// Transition preserves37 native class slots with independent sigmoid scores;
/// Scene uses softmax, descending native sort and top5, then its wrapper takesfirst.
/// Host double-exp/float rounding is controlled, not Android libm parity.</summary>
public static class MobilePanoMainClassificationPostprocessor
{
    public static IReadOnlyList<string> TransitionClasses { get; } = Array.AsReadOnly(new string[]
    {
"no_movement","slow_push","fast_push","slow_pull","fast_pull","move_up","move_down","forward_push_and_pull","slowly_browsing","asteroid","highlight_push_and_pull","highlight_pull_and_push","rotate_roll_axis_to_follow","forward_acceleration","freeze","look_up_and_shuttle_building","rotate_roll_axis","interactive_camera","forward_overturn","look_follow_the_trend","look_against_the_trend","asteroid_unfold","region_watching","forward_change_asteroids","forward_and_backward_change","follow_focus_surrounding_target","follow_focus","surrounding","protagonist_from_north_pole","follow_focus_with_speed_change_surrounding_target","point_out","focus_change_asteroids","forward_up_rotate","super_camera_movement_of_forward","change_target_during_highlight","three_steps","flip_down"
    });
    public static IReadOnlyList<string> SceneClasses { get; } = Array.AsReadOnly(new string[]
    {
"onroad","underwater","snow","inthesky","others","waterside"
    });

    public static IReadOnlyList<MobilePanoMainClassification> Transition(ReadOnlySpan<float> logits)
    {
        Check(logits,37);
        var result = new MobilePanoMainClassification[37];
        for (int i = 0; i < 37; i++)
            result[i] = new(TransitionClasses[i],1f / ((float)Math.Exp(-logits[i]) + 1f));
        return result;
    }

    public static IReadOnlyList<MobilePanoMainClassification> Scene(ReadOnlySpan<float> logits)
    {
        return Softmax(logits,SceneClasses,5);
    }

    internal static IReadOnlyList<MobilePanoMainClassification> Softmax(ReadOnlySpan<float> logits,
        IReadOnlyList<string> classes,int topK)
    {
        Check(logits,classes.Count);
        float max=logits[0];
        for (int i=1;i<logits.Length;i++) if (logits[i]>max) max=logits[i];
        var probabilities=new float[logits.Length];float sum=0;
        for (int i=0;i<logits.Length;i++) { probabilities[i]=(float)Math.Exp(logits[i]-max);sum+=probabilities[i]; }
        for (int i=0;i<logits.Length;i++) probabilities[i]/=sum;
        return MobileApeiNativeSort.DescendingIndices(probabilities.Select(p=>(double)p).ToArray()).Take(topK)
            .Select(i=>new MobilePanoMainClassification(classes[i],probabilities[i])).ToArray();
    }

    private static void Check(ReadOnlySpan<float> logits,int expected)
    {
        if (logits.Length != expected) throw new ArgumentException("Incorrect MAIN classifier output length.",nameof(logits));
        foreach (float value in logits) if (!float.IsFinite(value)) throw new InvalidDataException("Non-finite MAIN classifier output.");
    }
}
