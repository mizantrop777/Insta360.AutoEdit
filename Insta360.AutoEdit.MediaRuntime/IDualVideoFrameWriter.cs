namespace Insta360.AutoEdit.MediaRuntime;
/// <summary>Transition input order: outgoing frame, then incoming frame.</summary>
public interface IDualVideoFrameWriter:IVideoFrameWriter
{
    void WriteRgb24Pair(byte[] outgoing,byte[] incoming);
}
