using Insta360.AutoEdit.Core.Services;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Reports output representation without inferring a particular device/backend.</summary>
internal static class ApeiPrecisionReport
{
    public static int Write(string path)
    {
        var result = MobileApeiFrontendResultCodec.Load(path);
        var attributes = new Counts();
        var viewScores = new Counts();
        var sfovScale = new Counts();
        var attributeValues = Enumerable.Range(0, MobileApeiModelProfile.AttributeCount)
            .Select(_ => new HashSet<double>()).ToArray();
        var viewScoreValues = new HashSet<double>();
        int candidates = 0;
        foreach (var frame in result.ResultMap.Entries)
            foreach (var value in frame.Value)
            {
                candidates++;
                foreach (double attribute in value.Attrs) attributes.Add(attribute, (double)(Half)(float)attribute);
                for (int index = 0; index < Math.Min(value.Attrs.Count, attributeValues.Length); index++)
                    attributeValues[index].Add(value.Attrs[index]);
                viewScoreValues.Add(value.ViewScores);
                // Native multiplies the model's float view-score output by120 in float32.
                float recovered = (float)value.ViewScores / 120f;
                viewScores.Add(value.ViewScores, (float)(Half)recovered * 120f);
                if (value.Sfovs.Count > 4) sfovScale.Add(value.Sfovs[4], (double)(Half)(float)value.Sfovs[4]);
            }
        Console.WriteLine(InspectorJson.Serialize(new JObject{["source"]=InspectorValue.Wrap(path),["sha256"]=InspectorValue.Wrap(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))),["frames"]=InspectorValue.Wrap(result.ResultMap.Entries.Count),["candidates"]=InspectorValue.Wrap(candidates),["attributes"]=InspectorValue.Wrap(attributes.Snapshot()),["viewScoresFromHalfTimes120"]=InspectorValue.Wrap(viewScores.Snapshot()),["sfovScale"]=InspectorValue.Wrap(sfovScale.Snapshot()),["uniqueAttributeValuesByDimension"]=InspectorValue.Wrap(attributeValues.Select(values => values.Count).ToArray()),["uniqueViewScores"]=InspectorValue.Wrap(viewScoreValues.Count),["interpretation"]=InspectorValue.Wrap("Exact half-value membership is output-representation evidence; it does not identify SNPE, NNAPI, HiAI or MNN by itself."
)}, Formatting.Indented));
        return 0;
    }

    private sealed class Counts
    {
        private int _total, _exact;
        private double _maxError;
        public void Add(double value, double reconstructed)
        {
            _total++;
            if (value == reconstructed) _exact++;
            _maxError = Math.Max(_maxError, Math.Abs(value-reconstructed));
        }
        public object Snapshot() => new JObject{["total"]=InspectorValue.Wrap(_total),["exactlyOnHalfLattice"]=InspectorValue.Wrap(_exact),["maximumAbsoluteResidual"]=InspectorValue.Wrap(_maxError )};
    }
}
