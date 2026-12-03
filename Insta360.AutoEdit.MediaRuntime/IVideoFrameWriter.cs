namespace Insta360.AutoEdit.MediaRuntime;
/// <summary>One owned video stream. Implementations finish or discard their own output.</summary>
public interface IVideoFrameWriter : IDisposable
{
    void WriteRgb24(byte[] rgb24);
    void Finish();
}
