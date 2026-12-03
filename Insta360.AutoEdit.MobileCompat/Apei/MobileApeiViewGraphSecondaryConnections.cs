namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiSecondaryConnectionResult(MobileApeiTrajectoryLink[] Ordered,
    MobileApeiTrajectoryLink[] AfterShortSections,MobileApeiTrajectoryLink[] Connections);

/// <summary>Current secondary MergeFrameToDets preprocessing before its frame-map stage.</summary>
public static class MobileApeiViewGraphSecondaryConnections
{
    public static MobileApeiSecondaryConnectionResult Filter(IReadOnlyList<MobileApeiTrajectoryLink> connections,
        IReadOnlyList<int> frameIds,IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> tracks,
        IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> referenceFrames,
        IReadOnlyDictionary<int,IReadOnlyList<double>> scores,int shortSectionSamples,int angularThreshold)
    {
        ArgumentNullException.ThrowIfNull(connections);ArgumentNullException.ThrowIfNull(frameIds);
        ArgumentNullException.ThrowIfNull(tracks);ArgumentNullException.ThrowIfNull(referenceFrames);ArgumentNullException.ThrowIfNull(scores);
        var ordered=connections.OrderBy(c=>c.First).ToArray();
        var rotations=tracks.ToDictionary(p=>p.Key,p=>p.Value.Select(v=>MobileApeiViewGraphRotation.FromView(v.Sfovs)).ToArray());
        var removed=new HashSet<int>();
        // Native deliberately skips the triple pass when there are exactly three connections.
        if(ordered.Length>3)
            for(int i=0;i<ordered.Length-2;i++)
            {
                var a=ordered[i];var b=ordered[i+1];var c=ordered[i+2];
                if(b.Last-b.First>shortSectionSamples)continue;
                double abMiddle=Mean(a.TrackId,b.TrackId,b.First,b.Last),acMiddle=Mean(a.TrackId,c.TrackId,b.First,b.Last);
                double abRight=Mean(a.TrackId,b.TrackId,c.First,c.Last),acRight=Mean(a.TrackId,c.TrackId,c.First,c.Last);
                if(acMiddle<abMiddle && acRight<abRight && abMiddle>angularThreshold && abRight>angularThreshold)removed.Add(i+1);
            }
        var afterShort=ordered.Where((_,i)=>!removed.Contains(i)).ToArray();removed.Clear();
        if(afterShort.Length>=3)
            for(int i=0;i<afterShort.Length-1;i++)
            {
                var left=afterShort[i];var right=afterShort[i+1];if(left.TrackId==right.TrackId)continue;
                double leftSum=0,rightSum=0,angleSum=0;
                for(int j=right.First;j<right.Last;j++)
                {
                    leftSum=leftSum+scores[left.TrackId][j];rightSum=rightSum+scores[right.TrackId][j];
                    var reference=MobileApeiViewGraphRotation.FromView(referenceFrames[frameIds[j]][0].Sfovs);
                    angleSum=angleSum+MobileApeiViewGraphRotation.RelativeAngle(rotations[left.TrackId][j],reference)*180.0/Math.PI;
                }
                int length=right.Last-right.First;
                if(leftSum/length>rightSum/length && angleSum/length>angularThreshold)removed.Add(i+1);
            }
        return new(ordered,afterShort,afterShort.Where((_,i)=>!removed.Contains(i)).ToArray());
        double Mean(int a,int b,int first,int last)
        {
            double sum=0;
            for(int i=first;i<last;i++)sum=sum+MobileApeiViewGraphRotation.RelativeAngle(rotations[a][i],rotations[b][i])*180.0/Math.PI;
            return sum/(last-first);
        }
    }
}
