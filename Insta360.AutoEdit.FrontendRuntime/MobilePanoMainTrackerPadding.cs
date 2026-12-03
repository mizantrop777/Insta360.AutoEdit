namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original PanoTrackerPadded::EnlargeFrame/CopyBorder: quarter-frame
/// horizontal wrap plus pole extension with vertical reversal and half-turn.</summary>
public static class MobilePanoMainTrackerPadding
{
    public static byte[] EnlargeRgb(ReadOnlySpan<byte> rgb,int width,int height)
    {
        if (width<4 || height<4 || width%4!=0 || height%4!=0 || rgb.Length!=checked(width*height*3))
            throw new ArgumentException("Padded tracker requires a complete panorama with dimensions divisible by four.");
        int padX=width/4,padY=height/4,outWidth=width+2*padX,outHeight=height+2*padY;
        var output=new byte[checked(outWidth*outHeight*3)];
        for (int y=0;y<outHeight;y++)
        {
            int sourceY=y-padY;bool pole=sourceY<0 || sourceY>=height;
            if (sourceY<0) sourceY=-sourceY-1;
            else if (sourceY>=height) sourceY=2*height-sourceY-1;
            for (int x=0;x<outWidth;x++)
            {
                int sourceX=x-padX+(pole ? width/2:0);sourceX=((sourceX%width)+width)%width;
                rgb.Slice((sourceY*width+sourceX)*3,3).CopyTo(output.AsSpan((y*outWidth+x)*3,3));
            }
        }
        return output;
    }
}
