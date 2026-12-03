namespace Insta360.AutoEdit.Core.Models;

public enum MobileClassificationTask
{
    Emotion = 13,
    Occlusion = 14,
    Places = 17,
    Pov = 26,
    Highlight = 32
}

public sealed record MobileClassificationProfile(
    MobileClassificationTask Task,
    string InputName,
    string OutputName,
    int[] InputShape,
    string[] Classes)
{
    public int InputWidth => InputShape[^1];

    public int InputHeight => InputShape[^2];

    public bool IsSingleRgbImage =>
        InputShape.Length == 4 && InputShape[0] == 1 && InputShape[1] == 3;

    public static MobileClassificationProfile Emotion { get; } =
        new(MobileClassificationTask.Emotion, "input", "probs", [1, 3, 128, 128], ["expressive", "neutral"]);

    public static MobileClassificationProfile Occlusion { get; } =
        new(MobileClassificationTask.Occlusion, "input", "probs", [1, 3, 224, 224], ["clean", "heavy", "light"]);

    public static MobileClassificationProfile Places { get; } =
        new(MobileClassificationTask.Places, "image", "outTensor", [1, 3, 224, 224], ["indoor", "outdoor"]);

    public static MobileClassificationProfile Pov { get; } =
        new(MobileClassificationTask.Pov, "image", "feature", [1, 3, 224, 224], ["arm", "hand", "selfie", "other"]);

    public static MobileClassificationProfile Highlight { get; } =
        new(MobileClassificationTask.Highlight, "images", "score", [8, 3, 224, 224], ["no", "yes"]);
}

public sealed record MobileClassificationResult(string ClassName, float Score, bool IsTopClass);
