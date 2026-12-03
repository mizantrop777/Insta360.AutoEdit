namespace Insta360.AutoEdit.FrontendRuntime;

public enum MobilePanoMainObjectScoreRole { Highlight=32,Doing=33,Orient=34 }

public static class MobilePanoMainObjectScorePostprocessor
{
    public static IReadOnlyList<MobilePanoMainClassification> Classify(MobilePanoMainObjectScoreRole role,ReadOnlySpan<float> logits)
    {
        string[] classes=role switch
        {
            MobilePanoMainObjectScoreRole.Highlight=>["no","yes"],
            MobilePanoMainObjectScoreRole.Doing=>["doing","idle"],
            MobilePanoMainObjectScoreRole.Orient=>["back","side","front"],
            _=>throw new ArgumentOutOfRangeException(nameof(role))
        };
        return MobilePanoMainClassificationPostprocessor.Softmax(logits,classes,5);
    }
    // Original GetScore wrappers. Decider assigns weight keys2(HL),3(Doing),5(Orient).
    public static float Weight(MobilePanoMainObjectScoreRole role,IReadOnlyList<MobilePanoMainClassification> classes)
    {
        if (role==MobilePanoMainObjectScoreRole.Orient)
            return classes.FirstOrDefault()?.ClassName switch { "back"=>-1f,"front"=>1f,_=>0f };
        string name=role switch { MobilePanoMainObjectScoreRole.Highlight=>"yes",MobilePanoMainObjectScoreRole.Doing=>"doing",_=>throw new ArgumentOutOfRangeException(nameof(role)) };
        return (classes.FirstOrDefault(c=>c.ClassName==name)?.Score ?? 0f)*10f;
    }
}
