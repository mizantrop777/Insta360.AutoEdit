using System.Buffers.Binary;
using Google.FlatBuffers;
using Insta360.AutoEdit.MobileCompat.FlatBuffers;
using FbFeatInfo = Insta360.AutoEdit.MobileCompat.FlatBuffers.FeatInfo;
using FbFeatItem = Insta360.AutoEdit.MobileCompat.FlatBuffers.FeatItem;
using FbFrontendResult = Insta360.AutoEdit.MobileCompat.FlatBuffers.FrontendResult;
using FbScoreInfo = Insta360.AutoEdit.MobileCompat.FlatBuffers.ScoreInfo;
using FbVideoInfo = Insta360.AutoEdit.MobileCompat.FlatBuffers.VideoInfo;

namespace Insta360.AutoEdit.MobileCompat.Serialization;

public static class MobileFrontendBufferCodec
{
    public const int FormatMarker = 20221115;

    public static byte[] Serialize(MobileFrontendBuffer value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var builder = new FlatBufferBuilder(1024);
        Offset<FbScoreInfo> motion = CreateScoreInfo(builder, value.Motion);
        Offset<FbScoreInfo> occlusion = CreateScoreInfo(builder, value.Occlusion);
        Offset<FbScoreInfo> relic = CreateScoreInfo(builder, value.Relic);
        Offset<FbScoreInfo> highlight = CreateScoreInfo(builder, value.Highlight);
        Offset<FbScoreInfo> animal = CreateScoreInfo(builder, value.Animal);
        Offset<FbScoreInfo> baby = CreateScoreInfo(builder, value.Baby);
        Offset<FbScoreInfo> emotion = CreateScoreInfo(builder, value.Emotion);
        Offset<FbScoreInfo> doing = CreateScoreInfo(builder, value.Doing);
        Offset<FbScoreInfo> person = CreateScoreInfo(builder, value.Person);
        Offset<FbScoreInfo> voiceActivity = CreateScoreInfo(builder, value.VoiceActivity);
        Offset<FbScoreInfo> places = CreateScoreInfo(builder, value.Places);
        Offset<FbScoreInfo> pov = CreateScoreInfo(builder, value.Pov);
        Offset<FbScoreInfo> face = CreateScoreInfo(builder, value.Face);
        Offset<FbFeatInfo> dedupFeatures = CreateFeatureInfo(builder, value.DedupFeatures);
        Offset<FbVideoInfo> videoInfo = FbVideoInfo.CreateVideoInfo(builder, PackVideoInfo(value.VideoInfo));

        FbFrontendResult.StartFrontendResult(builder);
        FbFrontendResult.AddVideoInfo(builder, videoInfo);
        FbFrontendResult.AddFlag2(builder, value.Flag2);
        FbFrontendResult.AddFlag1(builder, value.Flag1);
        FbFrontendResult.AddFlag0(builder, value.Flag0);
        FbFrontendResult.AddDedupFeat(builder, dedupFeatures);
        FbFrontendResult.AddFace(builder, face);
        FbFrontendResult.AddPov(builder, pov);
        FbFrontendResult.AddPlaces(builder, places);
        FbFrontendResult.AddVad(builder, voiceActivity);
        FbFrontendResult.AddPerson(builder, person);
        FbFrontendResult.AddDoing(builder, doing);
        FbFrontendResult.AddEmotion(builder, emotion);
        FbFrontendResult.AddBaby(builder, baby);
        FbFrontendResult.AddAnimal(builder, animal);
        FbFrontendResult.AddHighlight(builder, highlight);
        FbFrontendResult.AddRelic(builder, relic);
        FbFrontendResult.AddOcclusion(builder, occlusion);
        FbFrontendResult.AddMotion(builder, motion);
        FbFrontendResult.AddFormatMarker2(builder, FormatMarker);
        FbFrontendResult.AddFormatMarker1(builder, FormatMarker);
        FbFrontendResult.AddFormatMarker0(builder, FormatMarker);
        Offset<FbFrontendResult> result = FbFrontendResult.EndFrontendResult(builder);
        FbFrontendResult.FinishFrontendResultBuffer(builder, result);

        return builder.SizedByteArray();
    }

    public static MobileFrontendBuffer Deserialize(ReadOnlySpan<byte> buffer)
    {
        if (buffer.IsEmpty)
        {
            throw new MobileFrontendBufferException("Frontend buffer is empty.");
        }

        byte[] bytes = buffer.ToArray();
        var byteBuffer = new ByteBuffer(bytes);
        bool isValid;
        try
        {
            var verifier = new Verifier(byteBuffer);
            isValid = verifier.VerifyBuffer(null!, false, FrontendResultVerify.Verify);
        }
        catch (Exception exception) when (exception is ArgumentException or IndexOutOfRangeException)
        {
            throw new MobileFrontendBufferException("Frontend buffer is not a valid Insta360 FlatBuffer.");
        }

        if (!isValid)
        {
            throw new MobileFrontendBufferException("Frontend buffer is not a valid Insta360 FlatBuffer.");
        }

        FbFrontendResult result = FbFrontendResult.GetRootAsFrontendResult(byteBuffer);
        if (result.FormatMarker0 != FormatMarker ||
            result.FormatMarker1 != FormatMarker ||
            result.FormatMarker2 != FormatMarker)
        {
            throw new MobileFrontendBufferException(
                $"Unsupported frontend buffer markers: {result.FormatMarker0}, {result.FormatMarker1}, {result.FormatMarker2}.");
        }

        return new MobileFrontendBuffer(
            ReadVideoInfo(result.VideoInfo),
            ReadScoreInfo(result.Motion),
            ReadScoreInfo(result.Occlusion),
            ReadScoreInfo(result.Relic),
            ReadScoreInfo(result.Highlight),
            ReadScoreInfo(result.Animal),
            ReadScoreInfo(result.Baby),
            ReadScoreInfo(result.Emotion),
            ReadScoreInfo(result.Doing),
            ReadScoreInfo(result.Person),
            ReadScoreInfo(result.Vad),
            ReadScoreInfo(result.Places),
            ReadScoreInfo(result.Pov),
            ReadScoreInfo(result.Face),
            ReadFeatureInfo(result.DedupFeat),
            result.Flag0,
            result.Flag1,
            result.Flag2);
    }

    private static Offset<FbScoreInfo> CreateScoreInfo(FlatBufferBuilder builder, MobileScoreSeries value)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(value.FrameIds);
        ArgumentNullException.ThrowIfNull(value.Scores);

        VectorOffset frameIds = FbScoreInfo.CreateFrameIdsVectorBlock(builder, value.FrameIds);
        VectorOffset scores = FbScoreInfo.CreateScoresVectorBlock(builder, value.Scores);
        return FbScoreInfo.CreateScoreInfo(builder, frameIds, scores);
    }

    private static Offset<FbFeatInfo> CreateFeatureInfo(FlatBufferBuilder builder, MobileFeatureSeries value)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(value.FrameIds);
        ArgumentNullException.ThrowIfNull(value.Features);

        var features = new Offset<FbFeatItem>[value.Features.Length];
        for (int index = 0; index < value.Features.Length; index++)
        {
            float[] feature = value.Features[index] ?? throw new ArgumentException("Feature vectors cannot be null.", nameof(value));
            VectorOffset values = FbFeatItem.CreateValuesVectorBlock(builder, feature);
            features[index] = FbFeatItem.CreateFeatItem(builder, values);
        }

        VectorOffset featureVector = FbFeatInfo.CreateFeaturesVector(builder, features);
        VectorOffset frameIds = FbFeatInfo.CreateFrameIdsVectorBlock(builder, value.FrameIds);
        return FbFeatInfo.CreateFeatInfo(builder, frameIds, featureVector);
    }

    private static MobileScoreSeries ReadScoreInfo(FbScoreInfo? value)
    {
        if (value is not { } scoreInfo)
        {
            return MobileScoreSeries.Empty;
        }

        return new MobileScoreSeries(scoreInfo.GetFrameIdsArray(), scoreInfo.GetScoresArray());
    }

    private static MobileFeatureSeries ReadFeatureInfo(FbFeatInfo? value)
    {
        if (value is not { } featInfo)
        {
            return MobileFeatureSeries.Empty;
        }

        var features = new float[featInfo.FeaturesLength][];
        for (int index = 0; index < features.Length; index++)
        {
            FbFeatItem item = featInfo.Features(index) ?? default;
            features[index] = item.GetValuesArray();
        }

        return new MobileFeatureSeries(featInfo.GetFrameIdsArray(), features);
    }

    private static byte[] PackVideoInfo(MobilePackedVideoInfo value)
    {
        var bytes = new byte[16];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value.Value0);
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(4), BitConverter.DoubleToInt64Bits(value.Value1));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(12), BitConverter.SingleToInt32Bits(value.Value2));
        return bytes;
    }

    private static MobilePackedVideoInfo ReadVideoInfo(FbVideoInfo? value)
    {
        if (value is not { } videoInfo)
        {
            return default;
        }

        Span<byte> bytes = stackalloc byte[16];
        for (int index = 0; index < bytes.Length; index++)
        {
            bytes[index] = videoInfo.Data(index);
        }

        int value0 = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        double value1 = BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(bytes[4..]));
        float value2 = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(bytes[12..]));
        return new MobilePackedVideoInfo(value0, value1, value2);
    }
}
