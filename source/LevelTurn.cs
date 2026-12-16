using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lilac {
// A positive yaw faces screen right. All drawing guides are in the original
// 192 x 208 cel coordinates; left-facing guides mirror geometry, not artwork.
sealed class LevelTurn {
    const int W=192,H=208;
    readonly BitmapSource[,] cells;
    readonly uint[,][] images=new uint[11,8][];
    readonly uint[] output=new uint[W*H];
    readonly WriteableBitmap surface=new WriteableBitmap(W,H,96,96,PixelFormats.Pbgra32,null);
    // Guides across the hair silhouette, ear, near eye, nose and far eye.
    // At the profile key the far side of the face is behind the fringe.
    static readonly double[] front={0,49,61,72,82,92,96,109,120,141,192};
    static readonly double[] quarter={0,51,72,87,99,108,114,120,128,139,192};
    static readonly double[] leftQuarter={0,51,71,84,94,103,110,118,127,139,192};
    static readonly double[] profile={0,53,84,105,115,124,129,131,133,138,192};
    static readonly double[] leftProfile={0,53,86,107,117,126,130,132,134,139,192};
    static readonly double[] sprint={0,68,100,123,132,141,146,148,151,157,192};
    static readonly double[] torso={0,40,57,73,84,93,98,109,121,147,192};
    static readonly double[] tucked={0,49,62,76,87,96,101,113,124,142,192};
    static readonly double[] stride={0,35,55,78,94,106,112,126,140,155,192};
    // The eight distinct footfalls do not end at the same height. Synchronise
    // each running pose to the same neck and ground guides before the cut.
    static readonly double[,] irisX={{133,129,136,132,131,131,134,134},{134,135,135,137,135,136,137,135}};
    static readonly double[,] irisY={{83.4,85.8,85.4,84.7,88.7,84.2,85.1,83.3},{87.2,87.6,86.6,88,85.2,87,86.9,86}};
    static readonly int[,] footY={{190,191,188,187,192,192,191,184},{191,192,193,193,193,191,189,193}};
    readonly double[] src=new double[11],dst=new double[11];
    public LevelTurn(BitmapSource[,] source,ImageSource face){
        cells=source;
        if(face==null)return;
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen())dc.DrawImage(face,new Rect(0,0,W,H));
        var snap=new RenderTargetBitmap(W,H,96,96,PixelFormats.Pbgra32);
        snap.Render(visual);snap.Freeze();
        cells[0,0]=snap;
    }
    uint[] Pixels(int row,int col){
        var buf=images[row,col];
        if(buf==null){
            buf=images[row,col]=new uint[W*H];
            new FormatConvertedBitmap(cells[row,col],PixelFormats.Pbgra32,null,0).CopyPixels(buf,W*4,0);
        }
        return buf;
    }
    static double Blend(double a,double b,double k){return a+(b-a)*k;}
    static double Ease(double k){k=Math.Max(0,Math.Min(1,k));return k*k*(3-2*k);}
    static uint Pixel(uint[] p,double x,double y){
        int i=(int)x,j=(int)y;
        if(x<0||y<0||i>=W-1||j>=H-1)return 0;
        int pos=j*W+i;
        uint f=(uint)((x-i)*256);
        return IdleMotion.Mix(IdleMotion.Mix(p[pos],p[pos+1],f),
            IdleMotion.Mix(p[pos+W],p[pos+W+1],f),(uint)((y-j)*256));
    }
    // Project the gaze keys onto the horizontal eye plane. Each eye has
    // its own height; the ear, horn roots, chin and neck stay independent.
    uint[] Level(int row,int col,bool threeQuarter){
        var original=Pixels(row,col);
        var level=new uint[W*H];
        bool right=row==9;
        var neutral=Pixels(0,0);
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            int i=right?x:191-x;
            double near=right?99:94;
            double lift=threeQuarter?
                (right?13.2+5*Ease((x-near)/21):7.2+.3*Ease((x-near)/24)):
                (right?9.7:-1.8);
            double cheek=Ease((x-(threeQuarter?65:76))/31.0);
            double offset=lift*cheek*Ease((y-42)/37.0);
            double jaw=threeQuarter?(right?7.4+4*Ease((x-96)/30.0):0):(right?6:-3);
            offset=Blend(offset,cheek*jaw,Ease((y-94)/10.0))*Ease((122-y)/14.0);
            if(right&&!threeQuarter)offset+=.19*(x-115)*Ease((x-95)/16.0)*Ease((y-65)/14.0)*Ease((105-y)/14.0);
            uint p=Pixel(original,i,y-offset);
            if(threeQuarter){
                // Retain the resting mouth and cheek colour through the turn.
                double mx=x-(right?115:109);
                double mask=Ease((10-Math.Abs(mx))/4)*Ease((y-91)/3.0)*Ease((103-y)/3.0);
                if(mask>0)p=IdleMotion.Mix(p,Pixel(neutral,95.5+(right?mx:-mx),y+.5),(uint)(mask*256));
            }
            level[y*W+i]=p;
        }
        return level;
    }
    readonly uint[,][] corrected=new uint[2,2][];
    uint[] Art(int key,bool right,int index){
        if(key==0)return Pixels(0,0);
        if(key==3)return Pixels(right?1:2,index);
        int n=right?0:1;
        return corrected[n,key-1]??(corrected[n,key-1]=Level(right?9:10,key==1?(right?2:6):4,key==1));
    }
    public ImageSource Draw(double yaw,int index,double velocity){
        bool right=yaw>=0;
        double u=Math.Abs(yaw);
        if(u>=.99999)return cells[right?1:2,index];
        if(u<.00001)return cells[0,0];
        var sit=right?profile:leftProfile;
        var three=right?quarter:leftQuarter;
        // Expose one cel per silhouette, never cross-fade two sets of eyes
        // or horns. Interpolate the feature guides between exposures.
        int key=u<.19?0:u<.52?1:u<.83?2:3;
        var art=Art(key,right,index);
        var head=key==0?front:key==1?three:key==2?sit:sprint;
        var chest=key==0?torso:key==3?stride:tucked;
        int n=right?0:1;
        double brake=Ease((1-u)/.17);
        double heel=Ease((u-.67)/.16);
        for(int y=0;y<H;y++){
            double body=Ease((y-98)/29.0);
            double hair=Ease((77-y)/51.0);
            double angle=u-velocity*(body*.085+hair*.05)*4*u*(1-u);
            double crown=1-.58*hair;
            double feet=Ease((y-125)/59.0);
            double sampleY=y;
            if(key==3)sampleY-=brake*Blend(86.6-irisY[n,index],193-footY[n,index],body*feet);
            // Pull the extended legs under the hips; the final contact cel
            // keeps a slightly broader stance before the dress settles.
            double span=key==3?1-.28*brake*feet:key==2?1+.16*heel*feet:1;
            for(int j=0;j<dst.Length;j++){
                double hk=angle<.36?Blend(front[j],three[j],angle/.36):
                    angle<.67?Blend(three[j],sit[j],(angle-.36)/.31):Blend(sit[j],sprint[j],(angle-.67)/.33);
                double bk=angle<.36?Blend(torso[j],tucked[j],angle/.36):
                    Blend(tucked[j],stride[j],Math.Max(0,(angle-.67)/.33));
                double rail=j>=3&&j<=5?1:j==2||j>=6&&j<=8?.5:0;
                double eyeShift=rail*(irisX[n,index]-132)*(1-body)*crown;
                src[j]=Blend(front[j],Blend(head[j],chest[j],body),crown)+(key==3?eyeShift:0);
                double guide=Blend(front[j],Blend(hk,bk,body),crown)+eyeShift*Math.Max(0,(angle-.67)/.33);
                dst[j]=96+(guide-96)*span;
            }
            src[0]=dst[0]=0;src[10]=dst[10]=W;
            for(int j=0;j<dst.Length-1;j++){
                double scale=(src[j+1]-src[j])/(dst[j+1]-dst[j]);
                int end=(int)Math.Ceiling(dst[j+1]);
                for(int x=(int)Math.Ceiling(dst[j]);x<end;x++){
                    double ax=src[j]+scale*(x-dst[j]);
                    output[y*W+(right?x:191-x)]=Pixel(art,right?ax:191-ax,sampleY);
                }
            }
        }
        surface.WritePixels(new Int32Rect(0,0,W,H),output,W*4,0);return surface;
    }
}
}
