namespace Insta360.AutoEdit.MobileCompat.AutoDirection;

/// <summary>Custom KLT cornerSubPixel/initializeMask/cornerLocationOptimization
/// for the actual pano window5x5, zeroZone(-1,-1), criteria(3,10,.001).</summary>
public static class MobileAutoDirectionCorners
{
    public static MobileAutoDirectionPoint[] Refine(byte[] gray,int width,int height,IReadOnlyList<MobileAutoDirectionPoint> points)
    {
        if(width<15 || height<15 || gray.Length!=checked(width*height)) throw new ArgumentException("Invalid KLT gray image.");
        const int window=5, side=11;
        var mask=new float[side*side];
        for(int y=0;y<side;y++) for(int x=0;x<side;x++)
        {
            float dy=(float)(y-window)/window,dx=(float)(x-window)/window;
            mask[y*side+x]=MathF.Exp(-(dy*dy))*MathF.Exp(-(dx*dx));
        }
        var result=points.ToArray();
        for(int index=0;index<result.Length;index++)
        {
            var initial=result[index];var current=initial;int iteration=0;double error=0;
            do
            {
                float[] patch=Sample(gray,width,height,13,13,current);
                double aa=0,ab=0,bb=0,bx=0,by=0;
                for(int y=0;y<side;y++)
                {
                    double py=y-window;
                    for(int start=0;start<side;)
                    {
                        int lanes=start<8 ? 4:1;
                        for(int lane=0;lane<lanes;lane++)
                        {
                            int x=start+lane,p=(y+1)*13+x+1;
                            double gx=(float)(patch[p+1]-patch[p-1]);
                            double gy=(float)(patch[p+13]-patch[p-13]);
                            float m=mask[y*side+x];double a=gx*gx*m,b=gx*gy*m,c=gy*gy*m,px=x-window;
                            aa=aa+a;ab=ab+b;bb=bb+c;
                            bx=bx+Math.FusedMultiplyAdd(px,a,b*py);by=by+Math.FusedMultiplyAdd(px,b,c*py);
                        }
                        start+=lanes;
                    }
                }
                double determinant=Math.FusedMultiplyAdd(aa,bb,-(ab*ab));
                if(Math.Abs(determinant)<=4.93038066e-32d) break;
                double inverse=1d/determinant,off=inverse*-ab;
                float nextX=(float)Math.FusedMultiplyAdd(off,by,Math.FusedMultiplyAdd(bb*inverse,bx,current.X));
                float nextY=(float)Math.FusedMultiplyAdd(aa*inverse,by,Math.FusedMultiplyAdd(off,bx,current.Y));
                float dx=nextX-current.X,dy=nextY-current.Y;
                error=MathF.FusedMultiplyAdd(dx,dx,dy*dy);current=new(nextX,nextY);
                if(nextX<0 || nextX>=width || nextY<0 || nextY>=height) break;
                iteration++;
                if(iteration>=10) break;
            } while(error>.001d*.001d);
            if(MathF.Abs(current.X-initial.X)>window || MathF.Abs(current.Y-initial.Y)>window) current=initial;
            result[index]=current;
        }
        return result;
    }

    // Original GetRectSubPixel byte->float one-channel path. The complete
    // interior uses its recurrence and minimum alpha; borders replicate pixels.
    public static float[] Sample(byte[] gray,int width,int height,int patchWidth,int patchHeight,MobileAutoDirectionPoint center)
    {
        float ox=center.X-(patchWidth-1)*.5f,oy=center.Y-(patchHeight-1)*.5f;
        int ix=(int)MathF.Floor(ox),iy=(int)MathF.Floor(oy);
        float ax=ox-ix,ay=oy-iy;var output=new float[checked(patchWidth*patchHeight)];
        if(ix>=0 && iy>=0 && ix+patchWidth<width && iy+patchHeight<height)
        {
            if(ax<.0001d) ax=.0001f;
            double ratio=(1d-ax)/ax;
            float bottom=ay*ax,top=ax*(float)(1d-ay),left=(float)(1d-ax);
            for(int y=0;y<patchHeight;y++)
            {
                int pos=(iy+y)*width+ix;
                float carried=left*MathF.FusedMultiplyAdd(1f-ay,gray[pos],ay*gray[pos+width]);
                for(int x=0;x<patchWidth;x++)
                {
                    float contribution=MathF.FusedMultiplyAdd(top,gray[pos+x+1],bottom*gray[pos+width+x+1]);
                    output[y*patchWidth+x]=carried+contribution;
                    carried=(float)(ratio*(double)contribution);
                }
            }
        }
        else
        {
            float a00=(1f-ax)*(1f-ay),a01=ax*(1f-ay),a10=(1f-ax)*ay,a11=ax*ay;
            int first=Math.Clamp(-ix,0,patchWidth),last=Math.Clamp(width-1-ix,0,patchWidth);
            for(int y=0;y<patchHeight;y++)
            {
                int top=Math.Clamp(iy+y,0,height-1)*width,bottom=Math.Clamp(iy+y+1,0,height-1)*width;
                for(int x=0;x<patchWidth;x++)
                {
                    int sx=Math.Clamp(ix+x,0,width-1),right=Math.Clamp(ix+x+1,0,width-1);
                    float value;
                    if(x<first || x>=last) value=MathF.FusedMultiplyAdd(gray[top+sx],1f-ay,ay*gray[bottom+sx]);
                    else
                        value=MathF.FusedMultiplyAdd(a11,gray[bottom+right],MathF.FusedMultiplyAdd(a10,gray[bottom+sx],MathF.FusedMultiplyAdd(a00,gray[top+sx],a01*gray[top+right])));
                    output[y*patchWidth+x]=value;
                }
            }
        }
        return output;
    }
}
