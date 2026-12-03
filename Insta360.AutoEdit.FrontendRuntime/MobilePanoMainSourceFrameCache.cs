namespace Insta360.AutoEdit.FrontendRuntime;

public readonly record struct MobilePanoMainCachedSourceFrame(int SourceFrameIndex,ReadOnlyMemory<byte> Rgb24);

/// <summary>Normal-mode source ring of FrameCache0x48c899c. Physical slots,
/// copy ownership and reset behavior follow native push/reset/GetTrackerFrame.
/// Object score crops are a separate part of FrameCache, not implemented here.</summary>
public sealed class MobilePanoMainSourceFrameCache
{
    public const int Capacity=5;
    private readonly byte[][] _frames;
    private readonly int[] _indices=[-1,-1,-1,-1,-1];
    public int Width { get; }
    public int Height { get; }
    public int WriteSlot { get; private set; }
    public int LatestSlot { get; private set; }
    public MobilePanoMainSourceFrameCache(int width=1280,int height=640)
    {
        if (width<=0 || height<=0) throw new ArgumentOutOfRangeException(nameof(width));
        int count=checked(width*height*3);
        Width=width;Height=height;
        _frames=Enumerable.Range(0,Capacity).Select(_=>new byte[count]).ToArray();
    }
    public void Push(ReadOnlySpan<byte> rgb24,int sourceFrameIndex)
    {
        if (rgb24.Length!=_frames[0].Length) throw new ArgumentException("Incomplete source RGB24 frame.",nameof(rgb24));
        if (sourceFrameIndex<0) throw new ArgumentOutOfRangeException(nameof(sourceFrameIndex));
        rgb24.CopyTo(_frames[WriteSlot]);_indices[WriteSlot]=sourceFrameIndex;
        LatestSlot=WriteSlot;WriteSlot=(WriteSlot+1)%Capacity;
    }
    /// <summary>Native reset retains IDs, pixel storage and latest-frame pointer.</summary>
    public void ResetWindow()=>WriteSlot=0;
    public MobilePanoMainCachedSourceFrame GetTrackerFrame(int physicalSlot)
    {
        if (physicalSlot is < 0 or >= Capacity) throw new ArgumentOutOfRangeException(nameof(physicalSlot));
        return new(_indices[physicalSlot],_frames[physicalSlot]);
    }
}
