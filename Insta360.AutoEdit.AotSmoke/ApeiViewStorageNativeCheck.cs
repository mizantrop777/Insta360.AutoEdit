using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
internal static class ApeiViewStorageNativeCheck
{
    internal static int Run(string root)
    {
        var document=StrictJson.Parse(File.ReadAllBytes(Path.Combine(root,"apei-stored-view-native.json")));int count=0;
        foreach(var row in document.Required("rows").ArrayItems())
        {
            var bytes=File.ReadAllBytes(Path.Combine(root,row.Required("nativeBuffer").StringValue()!));
            Equal(row.Required("nativeBufferSha256").StringValue(),Convert.ToHexStringLower(SHA256.HashData(bytes)));
            bool rejected=false;try{MobilePanoMainBufferReader.ParsePreRender(bytes);}catch(InvalidDataException){rejected=true;}Check(rejected,"Pre-render route accepted stored cameras");
            var proposal=MobilePanoMainBufferReader.ParseWithStoredViews(bytes).Single();Equal(60,proposal.Positions.Count);
            var expected=row.Required("storedView").ArrayItems().Select(v=>v.SingleValue()).ToArray();
            foreach(var position in proposal.Positions)
            {
                var view=position.StoredRenderView??throw new InvalidDataException("Native stored view was lost");Check(view.IsPresent);Equal(position.FrameIndex,view.Int32Field0);
                Equal((float)(position.FrameIndex/30d*1000d),view.FloatFields1To7[0]);
                Equal(expected.Skip(1),view.FloatFields1To7.Skip(1));
            }
            var copy=proposal.Copy();var shot=new MobilePanoFilterShot(42,copy,"travel","apei_focus",0,2);
            var mirror=new MobileAutoFrameMusicMirror(new([new(shot,new JObject())],0,new HashSet<string>()),new Dictionary<int,bool>(),proposal);
            var written=MobileAutoFrameMusicMirrorCodec.Write(mirror);var restored=MobileAutoFrameMusicMirrorCodec.Read(written);
            Equal(written.CompactJson(),MobileAutoFrameMusicMirrorCodec.Write(restored).CompactJson());
            Check(!ReferenceEquals(proposal,restored.Plan.Shots[0].Shot.Proposal));
            Check(restored.Plan.Shots[0].Shot.Proposal.Positions.All(p=>p.StoredRenderView is not null));
            var cut=MobileAutoFrameProposalCuts.CopyIndices(restored.Plan.Shots[0].Shot.Proposal,10,30).Proposal;
            Check(cut.Positions.Count>0);Check(cut.Positions.All(p=>p.StoredRenderView is not null));count++;
        }
        Equal(2,count);Console.WriteLine("PASS Native AOT original stored views / 120 positions / parser-copy-JSON-range");return 0;
    }
    private static void Check(bool value,string message="Original view mismatch"){if(!value)throw new InvalidDataException(message);}
    private static void Equal<T>(T expected,T actual){if(expected is System.Collections.IEnumerable left&&actual is System.Collections.IEnumerable right&&expected is not string){if(!left.Cast<object>().SequenceEqual(right.Cast<object>()))throw new InvalidDataException("Sequence mismatch");return;}if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new InvalidDataException($"Expected {expected}; actual {actual}");}
    private static void Equal<T>(IEnumerable<T> expected,IEnumerable<T> actual){if(!expected.SequenceEqual(actual))throw new InvalidDataException("Sequence mismatch");}
}
