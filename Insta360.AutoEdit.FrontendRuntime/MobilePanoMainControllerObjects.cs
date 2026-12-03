using System.Globalization;
using Insta360.AutoEdit.MobileCompat.Apei;

namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoMainTrackerObject(int FrameDetectionId,MobilePanoMainCropBox Box,
    string DisplayName,float Weight,IReadOnlyDictionary<int,float> WeightItems);

/// <summary>Original Controller::DetResult2DetObj0x48c97b4: sort by completed
/// weight, move boxes into panorama, validate, give Camholder ID0 at the front.
/// IDs preserve native gaps when source observations fail validation.</summary>
public static class MobilePanoMainControllerObjects
{
    public static string DisplayName(MobilePanoMainDetection detection)=>string.Join(",",
        detection.Classifications.Select(c=>c.ClassName+"("+((int)(c.Score*100f)).ToString(CultureInfo.InvariantCulture)+")"));
    public static IReadOnlyList<MobilePanoMainTrackerObject> Convert(IReadOnlyList<MobilePanoMainDetection> detections)
    {
        int[] sorted=MobileApeiNativeSort.DescendingIndices(detections.Select(d=>(double)d.Weights.Total).ToArray());
        var result=new List<MobilePanoMainTrackerObject>();MobilePanoMainTrackerObject? camholder=null;
        for (int index=0;index<sorted.Length;index++)
        {
            var d=detections[sorted[index]];var b=d.Candidate;
            var box=MobilePanoMainObjectCrop.MoveBoxIntoFrame(new(b.X,b.Y,b.Width,b.Height),1280,640);
            if (MobilePanoMainGeometry.ValidateBox(b with { X=box.X,Y=box.Y,Width=box.Width,Height=box.Height },1280,640,.12f)!=MobilePanoMainBoxValidation.Valid) continue;
            bool isCamholder=d.Classifications.Any(c=>c.ClassName=="Camholder");
            var observation=new MobilePanoMainTrackerObject(isCamholder ? 0:index+(camholder is null ? 1:0),box,
                DisplayName(d),d.Weights.Total,new SortedDictionary<int,float>(d.Weights.Items.ToDictionary(p=>p.Key,p=>p.Value)));
            if (isCamholder) camholder=observation;else result.Add(observation);
        }
        if (camholder is not null) result.Insert(0,camholder);
        return result;
    }
}
