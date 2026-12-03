namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Normal FrameCache::CropCacheFrame0x48c8cc8 temporal object buffers.
/// The supplied resize must be actual OpenCV INTER_LINEAR (SdkOpenCvRgbResizer).
/// Object positions are physical selected-list slots, as in the original cache.
/// The caller owns detector result selection and source Push/Reset sequencing.</summary>
public sealed class MobilePanoMainObjectScoreCache
{
    private readonly Func<byte[],int,int,int,int,byte[]> _resize;
    private readonly byte[]?[][] _small=Enumerable.Range(0,3).Select(_=>new byte[]?[10]).ToArray();
    private readonly byte[]?[][] _big=Enumerable.Range(0,3).Select(_=>new byte[]?[8]).ToArray();
    public int ReadSlot { get; private set; }
    public int SmallFrameCount { get; private set; }
    public int BigFrameCounter { get; private set; }
    // Native counter144 can reach9 although only8bigframes are written.
    public int AvailableBigFrameCount=>Math.Min(BigFrameCounter,8);
    public MobilePanoMainObjectScoreCache(Func<byte[],int,int,int,int,byte[]> resize)=>_resize=resize ?? throw new ArgumentNullException(nameof(resize));
    public void ResetWindow() { ReadSlot=0;SmallFrameCount=0;BigFrameCounter=0; }
    public void CropNext(MobilePanoMainSourceFrameCache source,IReadOnlyList<MobilePanoMainCropBox> objects)
    {
        ArgumentNullException.ThrowIfNull(source);ArgumentNullException.ThrowIfNull(objects);
        if (objects.Count>3) throw new ArgumentException("Native FrameCache supports3selectedobjects.",nameof(objects));
        if (SmallFrameCount>=10) throw new InvalidOperationException("FrameCache window must be reset before further crops.");
        var frame=source.GetTrackerFrame(ReadSlot);
        if (frame.SourceFrameIndex<0) throw new InvalidDataException("Uninitialized source slot before object crop.");
        bool writeBig=BigFrameCounter<8 && SmallFrameCount-BigFrameCounter==1;
        for (int i=0;i<objects.Count;i++)
        {
            var box=MobilePanoMainObjectCrop.ResizeBox(objects[i],1.25f,true);
            var crop=MobilePanoMainObjectCrop.LoopCrop(frame.Rgb24.Span,source.Width,source.Height,box)
                ?? throw new InvalidDataException("Original object LoopCrop returned355.");
            _small[i][SmallFrameCount]=Resize(crop,112);
            if (writeBig) _big[i][BigFrameCounter]=Resize(crop,224);
        }
        ReadSlot=(ReadSlot+1)%5;
        if (SmallFrameCount-BigFrameCounter==1) BigFrameCounter++;
        SmallFrameCount++;
    }
    private byte[] Resize(MobilePanoMainCrop crop,int size)
    {
        byte[] result=_resize(crop.Rgb24,crop.Width,crop.Height,size,size);
        if (result.Length!=size*size*3) throw new InvalidDataException("Incomplete OpenCV object crop.");
        return result;
    }
    public byte[] OrientFrame(int objectIndex)=>Frame(_big,objectIndex,4).ToArray();
    public IReadOnlyList<byte[]> HighlightFrames(int objectIndex)=>Enumerable.Range(0,8).Select(i=>Frame(_big,objectIndex,i).ToArray()).ToArray();
    public IReadOnlyList<byte[]> DoingFrames(int objectIndex)=>Enumerable.Range(0,10).Select(i=>Frame(_small,objectIndex,i).ToArray()).ToArray();
    public ReadOnlyMemory<byte> SmallFrame(int objectIndex,int index)=>Frame(_small,objectIndex,index);
    public ReadOnlyMemory<byte> BigFrame(int objectIndex,int index)=>Frame(_big,objectIndex,index);
    private static byte[] Frame(byte[]?[][] buffers,int objectIndex,int index)
    {
        if (objectIndex is <0 or >2 || index<0 || index>=buffers[objectIndex].Length) throw new ArgumentOutOfRangeException(nameof(objectIndex));
        return buffers[objectIndex][index] ?? throw new InvalidDataException("Object score frame has not been initialized by native-equivalent cache sequence.");
    }
}
