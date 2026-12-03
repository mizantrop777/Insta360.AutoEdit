using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
internal static class ApeiRankingNativeCheck
{
    internal static int RunAverage(string fixture)
    {
        int count=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(fixture)).Required("rows").ArrayItems())
        {
            var p=new MobilePanoMainProposal(count,1280,640,30);int frame=0;
            foreach(var v in row.Required("values").ArrayItems())p.Append(frame++,new(100,200,100,80),"input.insv",v.SingleValue(),new Dictionary<int,float>(),false,[]);
            uint actual=BitConverter.SingleToUInt32Bits(MobilePanoFilterDeduplicator.AverageScore(p));
            if(actual!=row.Required("bits").UInt32Value())throw new InvalidDataException($"AverageWeight key8 differs atcase{count}: expected{row.Required("bits")},actual{actual}");count++;
        }
        if(count!=24)throw new InvalidDataException("Expected24original average controls.");
        Console.WriteLine("PASS24original scalar key8 means / empty0 / float accumulation and cancellation / exactbits");return 0;
    }
    internal static int Run(string fixture,bool focus=false)
    {
        int count=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(fixture)).Required("rows").ArrayItems())
        {
            var input=new List<MobilePanoApeiSegmentInput>();
            foreach(var v in row.Required("inputs").ArrayItems())
            {
                var p=new MobilePanoMainProposal(v.Required("proposalId").Int32Value(),1280,640,30){VideoName="input.insv"};
                var frames=v.Required("frames").ArrayItems().Select(f=>f.Int32Value()).ToArray();var scores=v.TryProperty("positionScores",out var positions)?positions.ArrayItems().Select(f=>f.SingleValue()).ToArray():Enumerable.Repeat(v.Required("score").SingleValue(),frames.Length).ToArray();
                for(int i=0;i<frames.Length;i++)p.Append(frames[i],new(100,200,100,80),"input.insv",scores[i],new Dictionary<int,float>(),false,[]);
                input.Add(new(p,v.Required("category").StringValue()!,v.Required("firstFlag").BooleanValue(),v.Required("secondFlag").BooleanValue()));
            }
            var extracted=MobilePanoFilterApeiSegments.Extract(input,row.Required("activity").StringValue()!,row.Required("nextShotId").Int32Value());
            var originals=focus?extracted.Focus:extracted.Landscape;
            var actual=MobilePanoApeiRanking.SplitTopThree(originals.Select(v=>v.Shot).ToArray());
            var pools=new[]{actual.Primary,actual.Secondary};int pool=0;
            foreach(var map in row.Required("after").ArrayItems())
            {
                var expected=map.Required(focus?"apei_focus":"apei_landscape").ArrayItems().ToArray();
                if(expected.Length!=pools[pool].Count)throw new InvalidDataException($"Rank bucket count mismatch case{count}/{pool}");
                for(int i=0;i<expected.Length;i++)
                {
                    var e=expected[i];var s=pools[pool][i];
                    if(e.Required("id").Int32Value()!=s.Id||e.Required("proposalId").Int32Value()!=s.Proposal.Id||!e.Required("frames").ArrayItems().Select(f=>f.Int32Value()).SequenceEqual(s.Proposal.Positions.Select(f=>f.FrameIndex)))throw new InvalidDataException($"Ranking mismatch case{count}/{pool}/{i}");
                    if(!originals.Any(x=>ReferenceEquals(x.Shot,s)))throw new InvalidDataException("Ranking changed native shared shot identity.");
                }
                pool++;
            }
            count++;
        }
        if(count!=(focus?32:24))throw new InvalidDataException("Original ranking fixture count changed.");
        Console.WriteLine($"PASS {count} original whole-ProcessAPEI {(focus?"Hero/Forward focus":"landscape")} ranking buckets / scalar average weight / native equal-key sort through40candidates");return 0;
    }
}
