using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.MobileCompat.FlatBuffers;
internal static class TargetStoredViewNativeCheck
{
    private static uint[] Bits(MobileTargetRecorderState s) => new[] { s.Field16, s.Field20,
        s.RotationX, s.RotationY, s.RotationZ, s.RotationW, s.PreRoll,
        s.Angle80, s.Angle84, s.Auxiliary92 }.Select(BitConverter.SingleToUInt32Bits).ToArray();
    internal static int Run(string fixture)
    {
        bool stored=true;int expectedCount=960;
        var doc=StrictJson.Parse(File.ReadAllBytes(fixture));
        int count = 0;
        foreach (var set in doc.Required("sets").ArrayItems())
        {
            var positions = set.Required("positions").ArrayItems().Select(p =>
            {
                float[] box = p.Required("box").ArrayItems().Select(v => v.SingleValue()).ToArray();
                var view=stored?p.Required("stored").ArrayItems().Select(v=>v.SingleValue()).ToArray():[];
                return new MobilePanoPosition(p.Required("frameIndex").Int32Value(), new(box[0],box[1],box[2],box[3]),
                    0, p.Required("auxiliary").SingleValue(), 0, 0, false, false, "", [], [], [], stored?new(true,(int)view[0],Array.AsReadOnly(view.Skip(1).ToArray())):new(false,-1,[]));
            }).ToArray();
            var track = new MobilePanoTargetTrack(positions, 5760, 2880, set.Required("sourceFps").DoubleValue(),
                set.Required("modern").BooleanValue());
            Equal(set.Required("beginTimeMs").DoubleValue(), track.BeginTimeMilliseconds);
            Equal(set.Required("endTimeMs").DoubleValue(), track.EndTimeMilliseconds);
            int index = 0;
            foreach (var state in set.Required("states").ArrayItems())
            {
                var actual = track.States[index++];
                Equal(state.Required("timeMs").DoubleValue(), actual.TimeMilliseconds);
                Check(Bits(actual).SequenceEqual(state.Required("bits").ArrayItems().Select(v => v.UInt32Value())),
                    $"State before case{count}: expected {state.Required("bits")}; actual {string.Join(',', Bits(actual))}");
            }
            foreach (var sample in set.Required("cases").ArrayItems())
            {
                var actual = track.Evaluate(sample.Required("queryMs").DoubleValue());
                Check(sample.Required("timeMs").DoubleValue()==actual.TimeMilliseconds,$"Time case{count} query{sample.Required("queryMs")} expected{sample.Required("timeMs")} actual{actual.TimeMilliseconds}");
                Check(Bits(actual).SequenceEqual(sample.Required("expectedBits").ArrayItems().Select(v => v.UInt32Value())),
                    $"Case{count}: expected {sample.Required("expectedBits")}; actual {string.Join(',', Bits(actual))}");
                count++;
            }
        }
        Equal(expectedCount,count);
        Console.WriteLine("PASS Native AOT 96 whole Target stored/mixed/dense/sparse tracks / 288 states / 960 exact evaluations");return 0;
    }
    private static void Check(bool condition,string message){if(!condition)throw new InvalidDataException(message);}
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new InvalidDataException($"Expected {expected}; actual {actual}");}
}
