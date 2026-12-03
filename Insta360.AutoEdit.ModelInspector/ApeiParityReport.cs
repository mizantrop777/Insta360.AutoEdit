using Insta360.AutoEdit.Core.Services;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

/// <summary>Compares saved results without decoding video or running a model.</summary>
internal static class ApeiParityReport
{
    public static int Write(string referencePath, string actualPath)
    {
        byte[] referenceBytes = File.ReadAllBytes(referencePath);
        byte[] actualBytes = File.ReadAllBytes(actualPath);
        var reference = MobileApeiFrontendResultCodec.Load(referencePath);
        var actual = MobileApeiFrontendResultCodec.Load(actualPath);
        var expectedFrames = Frames(reference);
        var actualFrames = Frames(actual);
        var score = new Errors();
        var viewScore = new Errors();
        var attrs = new Errors();
        var sfovs = new Errors();
        var highScoreSfovs = new Errors();
        var highScoreValues = new Errors();
        var perFrame = new List<object>();
        int compared = 0, labelMismatches = 0, candidateCountMismatches = 0;
        foreach (int key in expectedFrames.Keys.Intersect(actualFrames.Keys).Order())
        {
            var expected = expectedFrames[key].Value;
            var generated = actualFrames[key].Value;
            candidateCountMismatches += Math.Abs(expected.Count - generated.Count);
            var frameScores = new Errors();
            var frameSfovs = new Errors();
            var frameHighScoreSfovs = new Errors();
            int count = Math.Min(expected.Count, generated.Count);
            for (int index = 0; index < count; index++)
            {
                var e = expected[index];
                var a = generated[index];
                compared++;
                if (e.Labels != a.Labels) labelMismatches++;
                score.Add(a.Scores, e.Scores);
                frameScores.Add(a.Scores, e.Scores);
                viewScore.Add(a.ViewScores, e.ViewScores);
                attrs.Add(a.Attrs, e.Attrs);
                sfovs.Add(a.Sfovs, e.Sfovs);
                frameSfovs.Add(a.Sfovs, e.Sfovs);
                // All 100 slots are stored, including almost-zero scores. Report the
                // union above native's ordinary .5 threshold separately, without filtering the diff.
                if (e.Scores > .5 || a.Scores > .5)
                {
                    highScoreValues.Add(a.Scores, e.Scores);
                    highScoreSfovs.Add(a.Sfovs, e.Sfovs);
                    frameHighScoreSfovs.Add(a.Sfovs, e.Sfovs);
                }
            }
            // Diagnostic only: these are model candidate slots, not final montage selections.
            int[] expectedTop = Top(expected);
            int[] actualTop = Top(generated);
            perFrame.Add(new JObject{["frame"]=InspectorValue.Wrap(key),["referenceCandidates"]=InspectorValue.Wrap(expected.Count),["actualCandidates"]=InspectorValue.Wrap(generated.Count),["score"]=InspectorValue.Wrap(frameScores.Snapshot()),["sfovs"]=InspectorValue.Wrap(frameSfovs.Snapshot()),["referenceTopScoreSlots"]=InspectorValue.Wrap(expectedTop),["actualTopScoreSlots"]=InspectorValue.Wrap(actualTop),["topScoreSlotOverlap"]=InspectorValue.Wrap(expectedTop.Intersect(actualTop).Count()),["referenceHighScoreCount"]=InspectorValue.Wrap(expected.Count(candidate => candidate.Scores > .5)),["actualHighScoreCount"]=InspectorValue.Wrap(generated.Count(candidate => candidate.Scores > .5)),["highScoreUnionSfovs"]=InspectorValue.Wrap(frameHighScoreSfovs.Snapshot() )});
        }
        bool messageEqual = reference.Equals(actual);
        Console.WriteLine(InspectorJson.Serialize(new JObject{["reference"]=InspectorValue.Wrap(referencePath),["actual"]=InspectorValue.Wrap(actualPath),["referenceSha256"]=InspectorValue.Wrap(Convert.ToHexString(SHA256.HashData(referenceBytes))),["actualSha256"]=InspectorValue.Wrap(Convert.ToHexString(SHA256.HashData(actualBytes))),["byteIdentical"]=InspectorValue.Wrap(referenceBytes.AsSpan().SequenceEqual(actualBytes)),["parsedMessageEqual"]=InspectorValue.Wrap(messageEqual),["videoInfoEqual"]=InspectorValue.Wrap(Equals(reference.VideoInfo, actual.VideoInfo)),["referenceModel"]=InspectorValue.Wrap(reference.ResultMap?.ModelVersion),["actualModel"]=InspectorValue.Wrap(actual.ResultMap?.ModelVersion),["referenceComeFrom"]=InspectorValue.Wrap(reference.ResultMap?.ComeFrom),["actualComeFrom"]=InspectorValue.Wrap(actual.ResultMap?.ComeFrom),["missingFrames"]=InspectorValue.Wrap(expectedFrames.Keys.Except(actualFrames.Keys).Order().ToArray()),["extraFrames"]=InspectorValue.Wrap(actualFrames.Keys.Except(expectedFrames.Keys).Order().ToArray()),["comparedCandidates"]=InspectorValue.Wrap(compared),["candidateCountMismatches"]=InspectorValue.Wrap(candidateCountMismatches),["labelMismatches"]=InspectorValue.Wrap(labelMismatches),["score"]=InspectorValue.Wrap(score.Snapshot()),["viewScore"]=InspectorValue.Wrap(viewScore.Snapshot()),["attrs"]=InspectorValue.Wrap(attrs.Snapshot()),["sfovs"]=InspectorValue.Wrap(sfovs.Snapshot()),["highScoreUnionScore"]=InspectorValue.Wrap(highScoreValues.Snapshot()),["highScoreUnionSfovs"]=InspectorValue.Wrap(highScoreSfovs.Snapshot()),["perFrame"]=InspectorValue.Wrap(perFrame)}, Formatting.Indented));
        // A successful comparison run with differences is deliberately not a parity pass.
        return messageEqual ? 0 : 1;
    }

    private static Dictionary<int, ApeiResultEntry> Frames(ApeiFrontEndResult result)
    {
        if (result.VideoInfo is null || result.ResultMap is null || result.ResultMap.Entries.Count == 0)
            throw new InvalidDataException("APEI parity requires video_info and nonempty result_map.");
        var frames = new Dictionary<int, ApeiResultEntry>();
        foreach (var entry in result.ResultMap.Entries)
            if (!frames.TryAdd(entry.Key, entry))
                throw new InvalidDataException($"Duplicate APEI frame key: {entry.Key}.");
        return frames;
    }

    private static int[] Top(IList<ApeiModelResult> candidates) => Enumerable.Range(0, candidates.Count)
        .OrderByDescending(index => candidates[index].Scores).ThenBy(index => index).Take(5).ToArray();

    private sealed class Errors
    {
        private int _count, _missing, _nonFinite;
        private double _absolute, _squared, _maximum;
        public void Add(double actual, double expected)
        {
            if (!double.IsFinite(actual) || !double.IsFinite(expected)) { _nonFinite++; return; }
            double error = Math.Abs(actual - expected);
            _count++;
            _absolute += error;
            _squared += error * error;
            _maximum = Math.Max(_maximum, error);
        }
        public void Add(IList<double> actual, IList<double> expected)
        {
            _missing += Math.Abs(actual.Count - expected.Count);
            for (int i = 0; i < Math.Min(actual.Count, expected.Count); i++) Add(actual[i], expected[i]);
        }
        public object Snapshot() => new JObject{["count"]=InspectorValue.Wrap(_count),["missing"]=InspectorValue.Wrap(_missing),["nonFinite"]=InspectorValue.Wrap(_nonFinite),["meanAbsoluteError"]=InspectorValue.Wrap(_count == 0 ? (double?)null : _absolute / _count),["rootMeanSquareError"]=InspectorValue.Wrap(_count == 0 ? (double?)null : Math.Sqrt(_squared / _count)),["maximumAbsoluteError"]=InspectorValue.Wrap(_count == 0 ? (double?)null : _maximum )};
    }
}
