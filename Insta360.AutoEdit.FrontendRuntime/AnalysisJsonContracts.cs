using Insta360.AutoEdit.MobileCompat.FlatBuffers;
// Explicit typed contracts generated once from the archived schema; no runtime reflection.
using System.Globalization;
using Insta360.AutoEdit.Core.Models;
using System.Text;
using System.Text.Encodings.Web;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MobileCompat.AutoDirection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.FrontendRuntime;
internal static partial class AnalysisJsonContracts
{
    internal static JToken Write(MobilePanoMainAnalysisRunResult value) => value is null ? JValue.CreateNull() : new JObject
    {
        ["SchemaVersion"] = new JValue(value.SchemaVersion),
        ["PipelineId"] = Text(value.PipelineId),
        ["CacheKey"] = Text(value.CacheKey),
        ["PreparationId"] = Text(value.PreparationId),
        ["FullRecordingAnalysisCompleted"] = new JValue(value.FullRecordingAnalysisCompleted),
        ["SourceFramesPerSecond"] = Number(value.SourceFramesPerSecond),
        ["SourceDurationSeconds"] = Number(value.SourceDurationSeconds),
        ["SourceFrameCount"] = new JValue(value.SourceFrameCount),
        ["ProcessedSamples"] = new JValue(value.ProcessedSamples),
        ["CompletedWindows"] = new JValue(value.CompletedWindows),
        ["PendingWindowFrames"] = new JValue(value.PendingWindowFrames),
        ["Inputs"] = WriteArray(value.Inputs, x => Write(x)),
        ["ModelArtifacts"] = WriteArray(value.ModelArtifacts, x => Write(x)),
        ["Results"] = WriteArray(value.Results, x => Write(x)),
        ["PreparationReceipts"] = WriteArray(value.PreparationReceipts, x => x.DeepClone()),
        ["CachePath"] = Text(value.CachePath),
        ["LoadedFromCache"] = new JValue(value.LoadedFromCache),
        ["ExecutionArtifacts"] = WriteArray(value.ExecutionArtifacts, x => Write(x)),
        ["EditorBufferPath"] = Text(value.EditorBufferPath),
        ["EditorBufferSha256"] = Text(value.EditorBufferSha256),
        ["EditorProposalCount"] = new JValue(value.EditorProposalCount),
    };
    internal static MobilePanoMainAnalysisRunResult ReadMobilePanoMainAnalysisRunResult(JToken? token)
    {
        if(token is null || token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        var value=new MobilePanoMainAnalysisRunResult(ReadInt(o["SchemaVersion"]), ReadString(o["PipelineId"])!, ReadString(o["CacheKey"])!, ReadString(o["PreparationId"])!, ReadBool(o["FullRecordingAnalysisCompleted"]), ReadDouble(o["SourceFramesPerSecond"]), ReadDouble(o["SourceDurationSeconds"]), ReadInt(o["SourceFrameCount"]), ReadInt(o["ProcessedSamples"]), ReadInt(o["CompletedWindows"]), ReadInt(o["PendingWindowFrames"]), ReadArray(o["Inputs"], x => ReadMobilePanoMainAnalysisInput(x))!, ReadArray(o["ModelArtifacts"], x => ReadMobilePanoMainAnalysisArtifact(x))!, ReadArray(o["Results"], x => ReadMobilePanoMainProposalResult(x))!, ReadArray(o["PreparationReceipts"], x => (x ?? JValue.CreateNull()).DeepClone())!, ReadString(o["CachePath"])!, ReadBool(o["LoadedFromCache"]));
        return value with {
            ExecutionArtifacts = o.ContainsKey("ExecutionArtifacts") ? ReadArray(o["ExecutionArtifacts"], x => ReadMobilePanoMainAnalysisArtifact(x))! : value.ExecutionArtifacts,
            EditorBufferPath = o.ContainsKey("EditorBufferPath") ? ReadString(o["EditorBufferPath"])! : value.EditorBufferPath,
            EditorBufferSha256 = o.ContainsKey("EditorBufferSha256") ? ReadString(o["EditorBufferSha256"])! : value.EditorBufferSha256,
            EditorProposalCount = o.ContainsKey("EditorProposalCount") ? ReadInt(o["EditorProposalCount"]) : value.EditorProposalCount,
        };
    }
    internal static JToken Write(MobilePanoMainAnalysisInput value) => value is null ? JValue.CreateNull() : new JObject
    {
        ["FullPath"] = Text(value.FullPath),
        ["Length"] = new JValue(value.Length),
        ["LastWriteTimeUtcTicks"] = new JValue(value.LastWriteTimeUtcTicks),
    };
    internal static MobilePanoMainAnalysisInput ReadMobilePanoMainAnalysisInput(JToken? token)
    {
        if(token is null || token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        var value=new MobilePanoMainAnalysisInput(ReadString(o["FullPath"])!, ReadLong(o["Length"]), ReadLong(o["LastWriteTimeUtcTicks"]));
        return value;
    }
    internal static JToken Write(MobilePanoMainAnalysisArtifact value) => value is null ? JValue.CreateNull() : new JObject
    {
        ["FileName"] = Text(value.FileName),
        ["Sha256"] = Text(value.Sha256),
    };
    internal static MobilePanoMainAnalysisArtifact ReadMobilePanoMainAnalysisArtifact(JToken? token)
    {
        if(token is null || token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        var value=new MobilePanoMainAnalysisArtifact(ReadString(o["FileName"])!, ReadString(o["Sha256"])!);
        return value;
    }
    internal static JToken Write(MobilePanoMainProposalResult value) => value is null ? JValue.CreateNull() : new JObject
    {
        ["Id"] = new JValue(value.Id),
        ["TrackerId"] = new JValue(value.TrackerId),
        ["SaveFlag"] = new JValue(value.SaveFlag),
        ["RunEndFlag"] = new JValue(value.RunEndFlag),
        ["StopReason"] = Text(value.StopReason),
        ["PathProposalIds"] = WriteArray(value.PathProposalIds, x => new JValue(x)),
        ["Positions"] = WriteArray(value.Positions, x => Write(x)),
        ["OnChest"] = new JValue(value.OnChest),
        ["UnknownIntegers96"] = WriteArray(value.UnknownIntegers96, x => new JValue(x)),
    };
    internal static MobilePanoMainProposalResult ReadMobilePanoMainProposalResult(JToken? token)
    {
        if(token is null || token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        var value=new MobilePanoMainProposalResult(ReadInt(o["Id"]), ReadInt(o["TrackerId"]), ReadBool(o["SaveFlag"]), ReadBool(o["RunEndFlag"]), ReadString(o["StopReason"])!, ReadArray(o["PathProposalIds"], x => ReadInt(x))!, ReadArray(o["Positions"], x => ReadMobilePanoMainPosition(x))!);
        return value with {
            OnChest = o.ContainsKey("OnChest") ? ReadBool(o["OnChest"]) : value.OnChest,
            UnknownIntegers96 = o.ContainsKey("UnknownIntegers96") ? ReadArray(o["UnknownIntegers96"], x => ReadInt(x))! : value.UnknownIntegers96,
        };
    }
    internal static JToken Write(MobilePanoMainPosition value)
    {
        if(value is null)return JValue.CreateNull();
        var result=new JObject
        {
        ["FrameIndex"] = new JValue(value.FrameIndex),
        ["Box"] = Write(value.Box),
        ["DisplayName"] = Text(value.DisplayName),
        ["Weight"] = Number(value.Weight),
        ["AuxiliaryScore"] = Number(value.AuxiliaryScore),
        ["MatchDetectionId"] = new JValue(value.MatchDetectionId),
        ["DecayCount"] = new JValue(value.DecayCount),
        ["Usable"] = new JValue(value.Usable),
        ["SourceFlag"] = new JValue(value.SourceFlag),
        ["Forward"] = new JValue(value.Forward),
        ["Weights"] = WriteWeights(value.Weights),
        ["Histogram"] = WriteArray(value.Histogram, x => Number(x)),
        ["AuxiliaryFeatures"] = WriteArray(value.AuxiliaryFeatures, x => Number(x)),
        };
        if(value.StoredRenderView is { } view)
            result["StoredRenderView"]=new JObject{["IsPresent"]=view.IsPresent,["Int32Field0"]=view.Int32Field0,["FloatFields1To7"]=WriteArray(view.FloatFields1To7,x=>Number(x))};
        return result;
    }
    internal static MobilePanoMainPosition ReadMobilePanoMainPosition(JToken? token)
    {
        if(token is null || token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        var value=new MobilePanoMainPosition(ReadInt(o["FrameIndex"]), ReadMobilePanoMainCropBox(o["Box"]), ReadString(o["DisplayName"])!, ReadFloat(o["Weight"]), ReadFloat(o["AuxiliaryScore"]), ReadInt(o["MatchDetectionId"]), ReadInt(o["DecayCount"]), ReadBool(o["Usable"]), ReadBool(o["SourceFlag"]), ReadBool(o["Forward"]), ReadWeights(o["Weights"])!, ReadArray(o["Histogram"], x => ReadFloat(x))!, ReadArray(o["AuxiliaryFeatures"], x => ReadFloat(x))!);
        if(o.TryProperty("StoredRenderView",out var stored)&&stored.Type!=JTokenType.Null)
        {
            var fields=stored.Required("FloatFields1To7").ArrayItems().Select(v=>v.SingleValue()).ToArray();
            if(fields.Length!=7)throw new InvalidDataException("Stored PanoRenderView requires seven float slots.");
            value=value with{StoredRenderView=new MobilePanoStoredRenderView(stored.Required("IsPresent").BooleanValue(),stored.Required("Int32Field0").Int32Value(),Array.AsReadOnly(fields))};
        }
        return value;
    }
    internal static JToken Write(MobilePanoMainCropBox value) => new JObject
    {
        ["X"] = Number(value.X),
        ["Y"] = Number(value.Y),
        ["Width"] = Number(value.Width),
        ["Height"] = Number(value.Height),
    };
    internal static MobilePanoMainCropBox ReadMobilePanoMainCropBox(JToken? token)
    {
        var o=Object(token);
        var value=new MobilePanoMainCropBox(ReadDouble(o["X"]), ReadDouble(o["Y"]), ReadDouble(o["Width"]), ReadDouble(o["Height"]));
        return value;
    }
    internal static JToken Write(MobilePanoForwardTrackResult value) => value is null ? JValue.CreateNull() : new JObject
    {
        ["PipelineId"] = Text(value.PipelineId),
        ["CacheKey"] = Text(value.CacheKey),
        ["PreparationId"] = Text(value.PreparationId),
        ["Inputs"] = WriteArray(value.Inputs, x => Write(x)),
        ["SourceFrameCount"] = new JValue(value.SourceFrameCount),
        ["RoundedFps"] = new JValue(value.RoundedFps),
        ["FrameIndices"] = WriteArray(value.FrameIndices, x => new JValue(x)),
        ["Times"] = WriteArray(value.Times, x => Number(x)),
        ["Quaternions"] = WriteArray(value.Quaternions, x => Write(x)),
        ["Raw"] = WriteArray(value.Raw, x => Write(x)),
        ["World"] = WriteArray(value.World, x => Write(x)),
        ["Directions"] = WriteArray(value.Directions, x => Write(x)),
        ["Info"] = WriteArray(value.Info, x => Write(x)),
        ["MotionProvenanceJson"] = Text(value.MotionProvenanceJson),
        ["PreparationReceipts"] = WriteArray(value.PreparationReceipts, x => x.DeepClone()),
        ["CachePath"] = Text(value.CachePath),
        ["LoadedFromCache"] = new JValue(value.LoadedFromCache),
    };
    internal static MobilePanoForwardTrackResult ReadMobilePanoForwardTrackResult(JToken? token)
    {
        if(token is null || token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        var value=new MobilePanoForwardTrackResult(ReadString(o["PipelineId"])!, ReadString(o["CacheKey"])!, ReadString(o["PreparationId"])!, ReadArray(o["Inputs"], x => ReadMobilePanoMainAnalysisInput(x))!, ReadInt(o["SourceFrameCount"]), ReadInt(o["RoundedFps"]), ReadArray(o["FrameIndices"], x => ReadLong(x))!, ReadArray(o["Times"], x => ReadDouble(x))!, ReadArray(o["Quaternions"], x => ReadMobileAutoDirectionQuaternion(x))!, ReadArray(o["Raw"], x => ReadMobileAutoDirectionVector(x))!, ReadArray(o["World"], x => ReadMobileAutoDirectionVector(x))!, ReadArray(o["Directions"], x => ReadMobileAutoDirectionVector(x))!, ReadArray(o["Info"], x => ReadMobileAutoDirectionInfo(x))!, ReadString(o["MotionProvenanceJson"])!, ReadArray(o["PreparationReceipts"], x => (x ?? JValue.CreateNull()).DeepClone())!, ReadString(o["CachePath"])!, ReadBool(o["LoadedFromCache"]));
        return value;
    }
    internal static JToken Write(MobileAutoDirectionQuaternion value) => new JObject
    {
        ["X"] = Number(value.X),
        ["Y"] = Number(value.Y),
        ["Z"] = Number(value.Z),
        ["W"] = Number(value.W),
    };
    internal static MobileAutoDirectionQuaternion ReadMobileAutoDirectionQuaternion(JToken? token)
    {
        var o=Object(token);
        var value=new MobileAutoDirectionQuaternion(ReadDouble(o["X"]), ReadDouble(o["Y"]), ReadDouble(o["Z"]), ReadDouble(o["W"]));
        return value;
    }
    internal static JToken Write(MobileAutoDirectionVector value) => new JObject
    {
        ["X"] = Number(value.X),
        ["Y"] = Number(value.Y),
        ["Z"] = Number(value.Z),
    };
    internal static MobileAutoDirectionVector ReadMobileAutoDirectionVector(JToken? token)
    {
        var o=Object(token);
        var value=new MobileAutoDirectionVector(ReadDouble(o["X"]), ReadDouble(o["Y"]), ReadDouble(o["Z"]));
        return value;
    }
    internal static JToken Write(MobileAutoDirectionInfo value) => value is null ? JValue.CreateNull() : new JObject
    {
        ["Time"] = Number(value.Time),
        ["Valid"] = new JValue(value.Valid),
        ["Direction"] = Write(value.Direction),
    };
    internal static MobileAutoDirectionInfo ReadMobileAutoDirectionInfo(JToken? token)
    {
        if(token is null || token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        var value=new MobileAutoDirectionInfo(ReadDouble(o["Time"]), ReadBool(o["Valid"]), ReadMobileAutoDirectionVector(o["Direction"]));
        return value;
    }
    internal static JToken Write(MobilePanoForwardProposalResult value) => value is null ? JValue.CreateNull() : new JObject
    {
        ["PipelineId"] = Text(value.PipelineId),
        ["TrackCacheKey"] = Text(value.TrackCacheKey),
        ["BufferPath"] = Text(value.BufferPath),
        ["BufferSha256"] = Text(value.BufferSha256),
        ["PositionCount"] = new JValue(value.PositionCount),
        ["DenseCount"] = new JValue(value.DenseCount),
        ["GyroCount"] = new JValue(value.GyroCount),
        ["AhrsCount"] = new JValue(value.AhrsCount),
        ["ImuIntervalCount"] = new JValue(value.ImuIntervalCount),
        ["AssetFramesPerSecond"] = Number(value.AssetFramesPerSecond),
        ["StartMicroseconds"] = Number(value.StartMicroseconds),
        ["MotionProvenanceJson"] = Text(value.MotionProvenanceJson),
        ["ParserFrameCount"] = new JValue(value.ParserFrameCount),
        ["BottomPointsPath"] = Text(value.BottomPointsPath),
        ["BottomPointsSha256"] = Text(value.BottomPointsSha256),
    };
    internal static MobilePanoForwardProposalResult ReadMobilePanoForwardProposalResult(JToken? token)
    {
        if(token is null || token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        var value=new MobilePanoForwardProposalResult(ReadString(o["PipelineId"])!, ReadString(o["TrackCacheKey"])!, ReadString(o["BufferPath"])!, ReadString(o["BufferSha256"])!, ReadInt(o["PositionCount"]), ReadInt(o["DenseCount"]), ReadInt(o["GyroCount"]), ReadInt(o["AhrsCount"]), ReadInt(o["ImuIntervalCount"]), ReadDouble(o["AssetFramesPerSecond"]), ReadFloat(o["StartMicroseconds"]), ReadString(o["MotionProvenanceJson"])!);
        return value with {
            ParserFrameCount = o.ContainsKey("ParserFrameCount") ? ReadInt(o["ParserFrameCount"]) : value.ParserFrameCount,
            BottomPointsPath = o.ContainsKey("BottomPointsPath") ? ReadString(o["BottomPointsPath"])! : value.BottomPointsPath,
            BottomPointsSha256 = o.ContainsKey("BottomPointsSha256") ? ReadString(o["BottomPointsSha256"])! : value.BottomPointsSha256,
        };
    }
    internal static JToken Write(MobilePanoFilterPreparationResult value) => value is null ? JValue.CreateNull() : new JObject
    {
        ["PipelineId"] = Text(value.PipelineId),
        ["BufferPath"] = Text(value.BufferPath),
        ["BufferSha256"] = Text(value.BufferSha256),
        ["ProposalCount"] = new JValue(value.ProposalCount),
        ["PositionCount"] = new JValue(value.PositionCount),
        ["InvalidBboxCount"] = new JValue(value.InvalidBboxCount),
        ["MainBufferSha256"] = Text(value.MainBufferSha256),
        ["ForwardBufferSha256"] = Text(value.ForwardBufferSha256),
    };
    internal static MobilePanoFilterPreparationResult ReadMobilePanoFilterPreparationResult(JToken? token)
    {
        if(token is null || token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        var value=new MobilePanoFilterPreparationResult(ReadString(o["PipelineId"])!, ReadString(o["BufferPath"])!, ReadString(o["BufferSha256"])!, ReadInt(o["ProposalCount"]), ReadInt(o["PositionCount"]), ReadInt(o["InvalidBboxCount"]), ReadString(o["MainBufferSha256"])!, ReadString(o["ForwardBufferSha256"])!);
        return value;
    }
    internal static JToken Write(PreparedApeiAnalysisProvenance value) => value is null ? JValue.CreateNull() : new JObject
    {
        ["SchemaVersion"] = new JValue(value.SchemaVersion),
        ["Status"] = Text(value.Status),
        ["SourceName"] = Text(value.SourceName),
        ["SourceDurationSeconds"] = Number(value.SourceDurationSeconds),
        ["SourceFramesPerSecond"] = Number(value.SourceFramesPerSecond),
        ["PreparationId"] = Text(value.PreparationId),
        ["InputManifestSha256"] = Text(value.InputManifestSha256),
        ["ModelVersion"] = Text(value.ModelVersion),
        ["ModelSha256"] = Text(value.ModelSha256),
        ["AnalyzedFrameCount"] = new JValue(value.AnalyzedFrameCount),
        ["SourceFrameIndices"] = WriteArray(value.SourceFrameIndices, x => new JValue(x)),
        ["ResultFileName"] = Text(value.ResultFileName),
        ["ResultSha256"] = Text(value.ResultSha256),
        ["CompletedUtc"] = Text(value.CompletedUtc.ToString("yyyy-MM-dd\'T\'HH:mm:ss.FFFFFFFzzz", CultureInfo.InvariantCulture)),
    };
    internal static PreparedApeiAnalysisProvenance ReadPreparedApeiAnalysisProvenance(JToken? token)
    {
        if(token is null || token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        var value=new PreparedApeiAnalysisProvenance(ReadInt(o["SchemaVersion"]), ReadString(o["Status"])!, ReadString(o["SourceName"])!, ReadDouble(o["SourceDurationSeconds"]), ReadDouble(o["SourceFramesPerSecond"]), ReadString(o["PreparationId"])!, ReadString(o["InputManifestSha256"])!, ReadString(o["ModelVersion"])!, ReadString(o["ModelSha256"])!, ReadInt(o["AnalyzedFrameCount"]), ReadArray(o["SourceFrameIndices"], x => ReadInt(x))!, ReadString(o["ResultFileName"])!, ReadString(o["ResultSha256"])!, ReadDate(o["CompletedUtc"]));
        return value;
    }
    private static JObject Object(JToken? t) => t as JObject ?? throw new JsonSerializationException("Expected analysis object.");
    private static string? ReadString(JToken? t)=>t is null?null:t.StringValue();
    private static int ReadInt(JToken? t)=>t is null?0:t.Int32Value();
    private static long ReadLong(JToken? t)=>t is null?0:t.Int64Value();
    private static bool ReadBool(JToken? t)=>t is null?false:t.BooleanValue();
    private static float ReadFloat(JToken? t)=>t is null?0:t.SingleValue();
    private static double ReadDouble(JToken? t)=>t is null?0:t.DoubleValue();
    private static DateTimeOffset ReadDate(JToken? t)=>t is null?default:DateTimeOffset.Parse(t.StringValue()!,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind);
    private static T[]? ReadArray<T>(JToken? t,Func<JToken,T> read)=>t is null||t.Type==JTokenType.Null?null:t.ArrayItems().Select(read).ToArray();
    private static IReadOnlyDictionary<int,float>? ReadWeights(JToken? t)=>t is null||t.Type==JTokenType.Null?null:Object(t).Properties().ToDictionary(p=>int.Parse(p.Name,CultureInfo.InvariantCulture),p=>p.Value.SingleValue());
    private static JToken WriteArray<T>(IEnumerable<T>? value,Func<T,JToken> write)=>value is null?JValue.CreateNull():new JArray(value.Select(write));
    private static JToken WriteWeights(IReadOnlyDictionary<int,float>? value)=>value is null?JValue.CreateNull():new JObject(value.Select(p=>new JProperty(p.Key.ToString(CultureInfo.InvariantCulture),Number(p.Value))));
    // Keep historical cache identity escaping, including non-ASCII and HTML characters.
    private static JToken Text(string? value)=>value is null?JValue.CreateNull():new JRaw("\""+JavaScriptEncoder.Default.Encode(value)+"\"");
    private static JToken Number(float value)=>float.IsFinite(value)?new JRaw(value.ToString("R",CultureInfo.InvariantCulture)):throw new JsonSerializationException("Non-finite analysis number.");
    private static JToken Number(double value)=>double.IsFinite(value)?new JRaw(value.ToString("R",CultureInfo.InvariantCulture)):throw new JsonSerializationException("Non-finite analysis number.");
    internal static string Serialize(JToken value)=>value.ToString(Formatting.None);
    internal static byte[] Bytes(JToken value)=>Encoding.UTF8.GetBytes(Serialize(value));
    internal static async Task WriteAsync(Stream stream,JToken value,CancellationToken cancellationToken)=>await stream.WriteAsync(Bytes(value),cancellationToken).ConfigureAwait(false);
    private static async Task<T?> ReadAsync<T>(Stream stream,Func<JToken,T?> read,CancellationToken cancellationToken)
    {
        using var text=new StreamReader(stream,Encoding.UTF8,detectEncodingFromByteOrderMarks:true,leaveOpen:true);
        try{return read(StrictJson.Parse(await text.ReadToEndAsync(cancellationToken).ConfigureAwait(false)));}
        catch(Exception error) when(error is InvalidOperationException or FormatException or OverflowException){throw new JsonSerializationException("Invalid analysis cache contract.",error);}
    }
    internal static Task<MobilePanoMainAnalysisRunResult?> ReadMainAsync(Stream stream,CancellationToken cancellationToken)=>ReadAsync<MobilePanoMainAnalysisRunResult>(stream,ReadMobilePanoMainAnalysisRunResult,cancellationToken);
    internal static Task<MobilePanoForwardTrackResult?> ReadForwardAsync(Stream stream,CancellationToken cancellationToken)=>ReadAsync<MobilePanoForwardTrackResult>(stream,ReadMobilePanoForwardTrackResult,cancellationToken);
    internal static string MainIdentity(string pipelineId,string preparationId,IReadOnlyList<MobilePanoMainAnalysisInput> inputs,IReadOnlyList<MobilePanoMainAnalysisArtifact> models,StitchCalibrationSelection calibration,IReadOnlyList<MobilePanoMainAnalysisArtifact>? executionArtifacts)
    {
        var root=new JObject{["PipelineId"]=Text(pipelineId),["preparationId"]=Text(preparationId),["inputs"]=WriteArray(inputs,Write),["models"]=WriteArray(models,Write),["calibration"]=new JObject{["Profile"]=(int)calibration.Profile,["Source"]=(int)calibration.Source}};
        if(executionArtifacts is not null)root["executionArtifacts"]=WriteArray(executionArtifacts,Write);
        return Serialize(root);
    }
    internal static string ForwardIdentity(string pipelineId,IReadOnlyList<MobilePanoMainAnalysisInput> inputs,StitchCalibrationSelection calibration,string cvSha,string preparation,string motion)=>Serialize(new JObject{["PipelineId"]=Text(pipelineId),["inputs"]=WriteArray(inputs,Write),["calibration"]=new JObject{["Profile"]=(int)calibration.Profile,["Source"]=(int)calibration.Source},["cvSha"]=Text(cvSha),["preparation"]=Text(preparation),["motion"]=Text(motion)});
}