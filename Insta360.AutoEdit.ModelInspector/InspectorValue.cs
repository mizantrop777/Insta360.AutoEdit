// Explicit diagnostic DTO writer generated once from source symbols; no runtime reflection.
using System.Collections;using System.Globalization;using Newtonsoft.Json.Linq; internal static class InspectorValue { internal static JToken Wrap(object? value) { switch(value) {
case null:return JValue.CreateNull();case JToken token:return token.DeepClone();case string s:return new JValue(s);case bool b:return new JValue(b);case char c:return new JValue(c.ToString());case byte[] bytes:return new JValue(Convert.ToBase64String(bytes));
case byte scalar:return new JValue(scalar);
case sbyte scalar:return new JValue(scalar);
case short scalar:return new JValue(scalar);
case ushort scalar:return new JValue(scalar);
case int scalar:return new JValue(scalar);
case uint scalar:return new JValue(scalar);
case long scalar:return new JValue(scalar);
case ulong scalar:return new JValue(scalar);
case float scalar:return new JValue(scalar);
case double scalar:return new JValue(scalar);
case decimal scalar:return new JValue(scalar);
case Half scalar:return new JValue((float)scalar);case DateTime date:return new JValue(date);case DateTimeOffset date:return new JValue(date);case TimeSpan duration:return new JValue(duration.ToString("c",CultureInfo.InvariantCulture));case Guid id:return new JValue(id.ToString());case Enum enumeration:return new JValue(Convert.ToInt64(enumeration,CultureInfo.InvariantCulture));
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoCyclingFrame v0:return new JObject {
["SourceFrameIndex"]=Wrap(v0.@SourceFrameIndex),
["RgbSha256"]=Wrap(v0.@RgbSha256),
["Classes"]=Wrap(v0.@Classes),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoCyclingResult v1:return new JObject {
["IsCycling"]=Wrap(v1.@IsCycling),
["RiderFrames"]=Wrap(v1.@RiderFrames),
["VehicleFrames"]=Wrap(v1.@VehicleFrames),
["PreparationId"]=Wrap(v1.@PreparationId),
["Frames"]=Wrap(v1.@Frames),
["Models"]=Wrap(v1.@Models),
["PreparationReceipts"]=Wrap(v1.@PreparationReceipts),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainAnalysisArtifact v2:return new JObject {
["FileName"]=Wrap(v2.@FileName),
["Sha256"]=Wrap(v2.@Sha256),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainCandidate v3:return new JObject {
["ClassIndex"]=Wrap(v3.@ClassIndex),
["Score"]=Wrap(v3.@Score),
["X"]=Wrap(v3.@X),
["Y"]=Wrap(v3.@Y),
["Width"]=Wrap(v3.@Width),
["Height"]=Wrap(v3.@Height),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainClassification v4:return new JObject {
["ClassName"]=Wrap(v4.@ClassName),
["Score"]=Wrap(v4.@Score),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainCropBox v5:return new JObject {
["X"]=Wrap(v5.@X),
["Y"]=Wrap(v5.@Y),
["Width"]=Wrap(v5.@Width),
["Height"]=Wrap(v5.@Height),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainDetection v6:return new JObject {
["ClassName"]=Wrap(v6.@ClassName),
["Candidate"]=Wrap(v6.@Candidate),
["Weights"]=Wrap(v6.@Weights),
["Classifications"]=Wrap(v6.@Classifications),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainDetectionWeights v7:return new JObject {
["Items"]=Wrap(v7.@Items),
["SourceMultiplier"]=Wrap(v7.@SourceMultiplier),
["Total"]=Wrap(v7.@Total),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainDetectorWindowResult v8:return new JObject {
["SourceFrameIndex"]=Wrap(v8.@SourceFrameIndex),
["Detections"]=Wrap(v8.@Detections),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainLongTermFrame v9:return new JObject {
["Status"]=Wrap(v9.@Status),
["Box"]=Wrap(v9.@Box),
["MaxRawConfidence"]=Wrap(v9.@MaxRawConfidence),
["HistogramCorrelation"]=Wrap(v9.@HistogramCorrelation),
["SpatialCorrelation"]=Wrap(v9.@SpatialCorrelation),
["TemplateRefreshed"]=Wrap(v9.@TemplateRefreshed),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainObjectScoreResult v10:return new JObject {
["Role"]=Wrap(v10.@Role),
["Classifications"]=Wrap(v10.@Classifications),
["Weight"]=Wrap(v10.@Weight),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainPaddedTrackerFrame v11:return new JObject {
["Status"]=Wrap(v11.@Status),
["Position"]=Wrap(v11.@Position),
["PaddedBox"]=Wrap(v11.@PaddedBox),
["InnerFrame"]=Wrap(v11.@InnerFrame),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainPosition v12:return new JObject {
["FrameIndex"]=Wrap(v12.@FrameIndex),
["Box"]=Wrap(v12.@Box),
["DisplayName"]=Wrap(v12.@DisplayName),
["Weight"]=Wrap(v12.@Weight),
["AuxiliaryScore"]=Wrap(v12.@AuxiliaryScore),
["MatchDetectionId"]=Wrap(v12.@MatchDetectionId),
["DecayCount"]=Wrap(v12.@DecayCount),
["Usable"]=Wrap(v12.@Usable),
["SourceFlag"]=Wrap(v12.@SourceFlag),
["Forward"]=Wrap(v12.@Forward),
["Weights"]=Wrap(v12.@Weights),
["Histogram"]=Wrap(v12.@Histogram),
["AuxiliaryFeatures"]=Wrap(v12.@AuxiliaryFeatures),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainProposal v13:return new JObject {
["IsActive"]=Wrap(v13.@IsActive),
["Id"]=Wrap(v13.@Id),
["SourceWidth"]=Wrap(v13.@SourceWidth),
["SourceHeight"]=Wrap(v13.@SourceHeight),
["FramesPerSecond"]=Wrap(v13.@FramesPerSecond),
["TrackerId"]=Wrap(v13.@TrackerId),
["MatchDetectionId"]=Wrap(v13.@MatchDetectionId),
["DecayCount"]=Wrap(v13.@DecayCount),
["UnmatchedWeightDecay"]=Wrap(v13.@UnmatchedWeightDecay),
["StopStatus"]=Wrap(v13.@StopStatus),
["PathProposalIds"]=Wrap(v13.@PathProposalIds),
["ClipType"]=Wrap(v13.@ClipType),
["ClipIndex"]=Wrap(v13.@ClipIndex),
["CamMoverType"]=Wrap(v13.@CamMoverType),
["RenderSpeed"]=Wrap(v13.@RenderSpeed),
["CfoStatus"]=Wrap(v13.@CfoStatus),
["OnChest"]=Wrap(v13.@OnChest),
["VideoName"]=Wrap(v13.@VideoName),
["Cursor"]=Wrap(v13.@Cursor),
["SaveFlag"]=Wrap(v13.@SaveFlag),
["RunEndFlag"]=Wrap(v13.@RunEndFlag),
["FirstLastFlag"]=Wrap(v13.@FirstLastFlag),
["Positions"]=Wrap(v13.@Positions),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainProposalResult v14:return new JObject {
["Id"]=Wrap(v14.@Id),
["TrackerId"]=Wrap(v14.@TrackerId),
["SaveFlag"]=Wrap(v14.@SaveFlag),
["RunEndFlag"]=Wrap(v14.@RunEndFlag),
["StopReason"]=Wrap(v14.@StopReason),
["PathProposalIds"]=Wrap(v14.@PathProposalIds),
["Positions"]=Wrap(v14.@Positions),
["OnChest"]=Wrap(v14.@OnChest),
["UnknownIntegers96"]=Wrap(v14.@UnknownIntegers96),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainTopTrackerFrame v15:return new JObject {
["SourceFrameIndex"]=Wrap(v15.@SourceFrameIndex),
["TrackerSlot"]=Wrap(v15.@TrackerSlot),
["Result"]=Wrap(v15.@Result),
["TrackerFrame"]=Wrap(v15.@TrackerFrame),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainTrackerObject v16:return new JObject {
["FrameDetectionId"]=Wrap(v16.@FrameDetectionId),
["Box"]=Wrap(v16.@Box),
["DisplayName"]=Wrap(v16.@DisplayName),
["Weight"]=Wrap(v16.@Weight),
["WeightItems"]=Wrap(v16.@WeightItems),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainTrackerPoint v17:return new JObject {
["X"]=Wrap(v17.@X),
["Y"]=Wrap(v17.@Y),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainTrackerPosition v18:return new JObject {
["Box"]=Wrap(v18.@Box),
["Center"]=Wrap(v18.@Center),
["Contours"]=Wrap(v18.@Contours),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainTrackerResponse v19:return new JObject {
["ClassificationLogits"]=Wrap(v19.@ClassificationLogits),
["Regression"]=Wrap(v19.@Regression),
};
case global::Insta360.AutoEdit.FrontendRuntime.MobilePanoMainTrackerUpdate v20:return new JObject {
["Box"]=Wrap(v20.@Box),
["PositiveLogitMean"]=Wrap(v20.@PositiveLogitMean),
["NextWidth"]=Wrap(v20.@NextWidth),
["NextHeight"]=Wrap(v20.@NextHeight),
["SelectedCell"]=Wrap(v20.@SelectedCell),
["MaxRawLogit"]=Wrap(v20.@MaxRawLogit),
};
case global::Insta360.AutoEdit.MobileCompat.Apei.MobileApeiFovTrackerConfig v21:return new JObject {
["MaxLostTimeInSecond"]=Wrap(v21.@MaxLostTimeInSecond),
["HighScoreThreshold"]=Wrap(v21.@HighScoreThreshold),
["LowScoreThreshold"]=Wrap(v21.@LowScoreThreshold),
["MinimumViewScore"]=Wrap(v21.@MinimumViewScore),
["NewTrackScoreThreshold"]=Wrap(v21.@NewTrackScoreThreshold),
["FirstMatchThreshold"]=Wrap(v21.@FirstMatchThreshold),
["SecondMatchThreshold"]=Wrap(v21.@SecondMatchThreshold),
["MixingCoefficient"]=Wrap(v21.@MixingCoefficient),
["KindMismatchPenalty"]=Wrap(v21.@KindMismatchPenalty),
["NativeFlag72"]=Wrap(v21.@NativeFlag72),
};
case global::Insta360.AutoEdit.MobileCompat.Apei.MobileApeiGeometryRank v22:return new JObject {
["Score"]=Wrap(v22.@Score),
["NativeFlag128"]=Wrap(v22.@NativeFlag128),
};
case global::Insta360.AutoEdit.MobileCompat.Apei.MobileApeiObjectTrack v23:return new JObject {
["Id"]=Wrap(v23.@Id),
["Activated"]=Wrap(v23.@Activated),
["StartFrame"]=Wrap(v23.@StartFrame),
["Frame"]=Wrap(v23.@Frame),
["Length"]=Wrap(v23.@Length),
["State"]=Wrap(v23.@State),
["Kind"]=Wrap(v23.@Kind),
["Score"]=Wrap(v23.@Score),
["ViewScore"]=Wrap(v23.@ViewScore),
["Asteroid"]=Wrap(v23.@Asteroid),
["DetectionIndex"]=Wrap(v23.@DetectionIndex),
["Sfovs"]=Wrap(v23.@Sfovs),
};
case global::Insta360.AutoEdit.MobileCompat.Apei.MobileApeiSotTrack v24:return new JObject {
["Id"]=Wrap(v24.@Id),
["Views"]=Wrap(v24.@Views),
};
case global::Insta360.AutoEdit.MobileCompat.Apei.MobileApeiSotView v25:return new JObject {
["FrameIndex"]=Wrap(v25.@FrameIndex),
["TrackId"]=Wrap(v25.@TrackId),
["DetectionIndex"]=Wrap(v25.@DetectionIndex),
["Kind"]=Wrap(v25.@Kind),
["Score"]=Wrap(v25.@Score),
["ViewScore"]=Wrap(v25.@ViewScore),
["IsAsteroid"]=Wrap(v25.@IsAsteroid),
["Sfovs"]=Wrap(v25.@Sfovs),
["AttributeIndices"]=Wrap(v25.@AttributeIndices),
["Attributes"]=Wrap(v25.@Attributes),
["NativeTag"]=Wrap(v25.@NativeTag),
};
case global::Insta360.AutoEdit.MobileCompat.Apei.MobileApeiVideoInfo v26:return new JObject {
["TotalFrameCount"]=Wrap(v26.@TotalFrameCount),
["VideoFps"]=Wrap(v26.@VideoFps),
["SampleFps"]=Wrap(v26.@SampleFps),
};
case global::Insta360.AutoEdit.ModelRuntime.MnnModelDescription v27:return new JObject {
["Ok"]=Wrap(v27.@Ok),
["Inputs"]=Wrap(v27.@Inputs),
["Outputs"]=Wrap(v27.@Outputs),
["RequestedBackend"]=Wrap(v27.@RequestedBackend),
["RequestedPrecision"]=Wrap(v27.@RequestedPrecision),
["ExecutionBackends"]=Wrap(v27.@ExecutionBackends),
["RequestedGpuMode"]=Wrap(v27.@RequestedGpuMode),
};
case global::Insta360.AutoEdit.ModelRuntime.MnnTensorInfo v28:return new JObject {
["Name"]=Wrap(v28.@Name),
["DimensionType"]=Wrap(v28.@DimensionType),
["ScalarType"]=Wrap(v28.@ScalarType),
["TypeCode"]=Wrap(v28.@TypeCode),
["TypeBits"]=Wrap(v28.@TypeBits),
["Lanes"]=Wrap(v28.@Lanes),
["Bytes"]=Wrap(v28.@Bytes),
["Shape"]=Wrap(v28.@Shape),
["ElementCount"]=Wrap(v28.@ElementCount),
};
case IDictionary map:var result=new JObject();foreach(DictionaryEntry entry in map)result[Convert.ToString(entry.Key,CultureInfo.InvariantCulture)??throw new InvalidDataException("Null JSON dictionary key.")]=Wrap(entry.Value);return result;case IEnumerable values:var array=new JArray();foreach(var item in values)array.Add(Wrap(item));return array;default:throw new NotSupportedException("Unregistered diagnostic JSON type: "+value.GetType().FullName);}}}
