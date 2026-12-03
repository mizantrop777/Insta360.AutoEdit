using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;

internal static class P0ApeiViewConverterNativeCheck
{

    internal static int Run(string fixture)
    {
        var root=StrictJson.Parse(File.ReadAllText(fixture));int cases=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            int count=row.Required("count").Int32Value(),mode=row.Required("attributeMode").Int32Value(),kind=row.Required("rangeKind").Int32Value();bool hasRange=row.Required("hasRange").BooleanValue();
            var views=Enumerable.Range(0,count).Select(i=>new MobilePanoApeiExpandedView(i,[10+i*.01,-5,60,.7,2,.25],.9,mode==3&&i%3!=0,mode==0?[]:[mode==1?0:5])).ToArray();
            MobilePanoApeiFrameRange[] primary=hasRange?[new(0,count-1)]:[],secondary=[];
            if(kind==1){primary=[];secondary=[new(0,count-1)];}
            else if(kind==2)secondary=[new(0,count-1)];
            else if(kind==3){primary=[new(0,count/2-1)];secondary=[new(count/2,count-1)];}
            var actual=MobilePanoApeiViewConverter.Convert([new(0,views,primary,secondary)],30,1280,640,count,"controlled.insv",30);
            var expected=row.Required("output");Equal(expected.ArrayCount(),actual.Count);
            for(int i=0;i<actual.Count;i++)
            {
                var e=expected.ArrayItem(i);var a=actual[i];Equal(e.Required("id").Int32Value(),a.Proposal.Id);Equal(e.Required("cursor").Int32Value(),a.Proposal.Cursor);
                Equal(e.Required("category").StringValue(),a.Category);Equal(e.Required("isAsteroid").BooleanValue(),a.IsAsteroid);Equal(e.Required("isLowScore").BooleanValue(),a.IsLowScore);
                Equal(e.Required("sourceName").StringValue(),a.Proposal.VideoName);Equal(e.Required("width").Int32Value(),a.Proposal.SourceWidth);Equal(e.Required("height").Int32Value(),a.Proposal.SourceHeight);Equal(e.Required("fps").Int32Value(),a.Proposal.FramesPerSecond);
                var ep=e.Required("positions");Equal(ep.ArrayCount(),a.Proposal.Positions.Count);
                for(int j=0;j<a.Proposal.Positions.Count;j++)
                {
                    var p=a.Proposal.Positions[j];var n=ep.ArrayItem(j);Equal(n.Required("frame").Int32Value(),p.FrameIndex);Equal(n.Required("weight").SingleValue(),p.Weight);Equal(n.Required("auxiliaryScore").SingleValue(),p.AuxiliaryScore);
                    Equal(n.Required("matchDetectionId").Int32Value(),p.MatchDetectionId);Equal(n.Required("decayCount").Int32Value(),p.DecayCount);
                    Equal(n.Required("box").ArrayItems().Select(v=>v.DoubleValue()),new[]{p.Box.X,p.Box.Y,p.Box.Width,p.Box.Height});
                    Equal(n.Required("flags").ArrayItems().Select(v=>v.Int32Value()!=0),new[]{p.Usable,p.SourceFlag,p.Forward});
                    var view=n.Required("storedView");Require(p.StoredRenderView!.IsPresent);Equal(view.ArrayItem(0).Int32Value(),p.StoredRenderView.Int32Field0);Equal(view.ArrayItems().Skip(1).Select(v=>v.SingleValue()),p.StoredRenderView.FloatFields1To7);
                }
            }
            cases++;
        }
        Equal(64,cases);Console.WriteLine("PASS actual NativeAOT original View2APEIResult64: proposals, frame bounds, view fields, categories and flags; backend conversion only");return 0;
    }
    private static void Require(bool value){if(!value)throw new InvalidDataException("Original APEI presence differs.");}
    private static void Equal<T>(T expected,T actual)
    {
        bool equal=expected is IEnumerable<float> ef&&actual is IEnumerable<float> af?ef.SequenceEqual(af):
            expected is IEnumerable<double> ed&&actual is IEnumerable<double> ad?ed.SequenceEqual(ad):
            expected is IEnumerable<bool> eb&&actual is IEnumerable<bool> ab?eb.SequenceEqual(ab):EqualityComparer<T>.Default.Equals(expected,actual);
        if(!equal)throw new InvalidDataException("Original APEI converter field differs.");
    }
}