using System.Globalization;
namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original TopObjectsTracker::DecayPos and observer label/weight helpers.
/// Class removal recomputes the temporary total before the Sculpture threshold;
/// it does not replace the stored map until DecayWeight completes.</summary>
public static class MobilePanoMainPositionDecay
{
    private sealed record Label(string Name,float Score);
    public static MobilePanoMainPosition Apply(MobilePanoMainPosition position,float multiplier,float sculptureThreshold=4f)
    {
        var labels=Parse(position.DisplayName);var remaining=labels.Where(l=>l.Name!="Camholder").ToArray();
        string displayName=position.DisplayName;float weight=position.Weight;
        if (remaining.Length==0 && labels.Count>0)
            remaining=labels.Select(l=>l.Name=="Camholder" ? l with {Name="Person"}:l).ToArray();
        if (remaining.Length>0)
        {
            var temporary=Weights(position.Weights,1f);temporary.Complete(remaining.Select(l=>l.Name));weight=temporary.Total;
            displayName=string.Join(",",remaining.Select(l=>l.Name+"("+((int)(l.Score*100f)).ToString(CultureInfo.InvariantCulture)+")"));
        }
        float decay=multiplier;
        if (displayName.Contains("Sculpture",StringComparison.Ordinal) && weight>sculptureThreshold) decay*=decay;
        var reparsed=Parse(displayName);
        if (reparsed.Count==0) return position with {DisplayName=displayName,Weight=weight};
        var final=Weights(position.Weights,decay);final.Complete(reparsed.Select(l=>l.Name));
        return position with {DisplayName=displayName,Weight=final.Total,
            Weights=new System.Collections.ObjectModel.ReadOnlyDictionary<int,float>(final.Items.ToDictionary(p=>p.Key,p=>p.Value))};
    }
    private static MobilePanoMainDetectionWeights Weights(IReadOnlyDictionary<int,float> items,float multiplier)
    {
        var result=new MobilePanoMainDetectionWeights {SourceMultiplier=multiplier};
        foreach (var pair in items) result.Set(pair.Key,pair.Value);return result;
    }
    private static List<Label> Parse(string text)
    {
        var result=new List<Label>();int start=0;
        while (start<text.Length)
        {
            int open=text.IndexOf('(',start);if (open<0) break;
            int close=text.IndexOf(')',open+1);
            float score=0;
            if (close>=0) score=(float)((float)int.Parse(text.AsSpan(open+1,close-open-1),NumberStyles.Integer,CultureInfo.InvariantCulture)/100d);
            result.Add(new(text[start..open],score));if (close<0) break;start=close+2;
        }
        return result;
    }
}
