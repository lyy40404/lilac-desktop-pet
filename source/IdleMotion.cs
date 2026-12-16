using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lilac {
// The breathing clock is independent of expression and action timers.
// All displacements are evaluated from the original premultiplied pixels.
sealed partial class IdleMotion {
    const int S=3, Width=192*S, Height=208*S;
    const double TAU=2*Math.PI;
    public const double WindLength=6.8;
    readonly uint[] rest=new uint[Width*Height],live=new uint[Width*Height];
    readonly int[] pixels=new int[192*208];
    readonly double[] chest=new double[Width],sleeve=new double[Width];
    readonly double[] side=new double[Width],hem=new double[Width],curl=new double[Width];
    readonly double[] upper=new double[Height],lower=new double[Height];
    readonly WriteableBitmap surface=new WriteableBitmap(Width,Height,96,96,PixelFormats.Pbgra32,null);
    readonly DrawingImage frame;
    BitmapSource last;
    bool wasWind;
    public int Updates {get;private set;}
    static double Ease(double x){
        x=Math.Max(0,Math.Min(x,1));return x*x*(3-2*x);
    }
    static double Band(double x,double start,double a,double b,double end){
        return Ease((x-start)/(a-start))*Ease((end-x)/(end-b));
    }
    public IdleMotion(){
        for(int i=0;i<Width;i++){
            double x=i/(double)S,d=Math.Abs(x-96);
            reach[i]=Ease((d-20)/40);
            arm[i]=Band(d,13,25,31,40);
            chest[i]=Ease((37-d)/20);
            sleeve[i]=Band(d,9,25,32,46);
            side[i]=Ease((d-37)/21);
            hem[i]=Ease((d-18)/27);
            curl[i]=Band(x,78,87,110,120);
        }
        for(int j=0;j<Height;j++){
            double y=j/(double)S;
            upper[j]=Band(y,99,109,115,145);
            lower[j]=Band(y,103,113,119,149);
        }
        var group=new DrawingGroup();
        RenderOptions.SetBitmapScalingMode(group,BitmapScalingMode.Linear);
        group.Children.Add(new ImageDrawing(surface,new Rect(0,0,192,208)));
        frame=new DrawingImage(group);
    }
    void Prepare(BitmapSource pose){
        BitmapSource source=pose;
        if(pose.Format!=PixelFormats.Pbgra32)source=new FormatConvertedBitmap(pose,PixelFormats.Pbgra32,null,0);
        source.CopyPixels(pixels,192*4,0);
        for(int y=0;y<208;y++){
            int start=y*S*Width;
            for(int x=0;x<Width;x++)rest[start+x]=(uint)pixels[y*192+x/S];
            for(int j=1;j<S;j++)Array.Copy(rest,start,rest,start+Width*j,Width);
        }
        last=pose;
    }
    public static double Breath(double t){
        // A shorter inhale, a softer release and no hold at either end.
        double p=TAU*t/4.38+.145*Math.Sin(TAU*t/16.7)+.055*Math.Sin(TAU*t/7.74);
        double flow=.5-.5*Math.Cos(p+.20*(1-Math.Cos(p)));
        return flow*(.82+.060*Math.Sin(TAU*t/12.7)+.036*Math.Sin(TAU*t/8.1));
    }
    internal static uint Mix(uint a,uint b,uint w){
        const uint m=0xFF00FF;
        uint u=256-w;
        uint rb=((a&m)*u+(b&m)*w+0x800080)>>8;
        uint ga=(((a>>8)&m)*u+((b>>8)&m)*w+0x800080);
        return (rb&m)|(ga&0xFF00FF00);
    }
    static double Push(double t){
        // Two soft fronts with a little flutter on the trailing edge.
        return Ease(t/1.42)*Ease((5.94-t)/1.85)*
            (.67+.23*Math.Sin(t*2.6-1.28)+.087*Math.Sin(t*5.9)+.032*Math.Sin(t*9.6));
    }
    public ImageSource Frame(BitmapSource pose,double seconds,double wind=-1,int direction=1,bool idle=false){
        bool blowing=wind>=0&&wind<WindLength;
        bool changed=last!=pose || pose is WriteableBitmap;
        bool redraw=changed||wasWind||blowing||idle||restAmount>0;
        if(changed)Prepare(pose);
        if(redraw)Array.Copy(rest,live,rest.Length);
        wasWind=blowing;
        double chestRise=S*Breath(seconds),shoulderRise=S*.60*Breath(seconds-.19);
        // Shoulder lag keeps the posture alive even as the centre changes direction.
        for(int j=99*S;j<149*S;j++){
            double a=upper[j]*chestRise,b=lower[j]*shoulderRise;
            int start=j*Width;
            for(int i=50*S;i<142*S;i++){
                double lift=a*chest[i]+b*sleeve[i];
                int n=(int)lift,k=start+i+n*Width;
                live[start+i]=Mix(rest[k],rest[k+Width],(uint)((lift-n)*256+.5));
            }
        }
        if(blowing){
            for(int j=12*S;j<194*S;j++){
                double y=j/(double)S;
                double h=Push(wind-.006*Math.Max(0,y-54))*Band(y,52,89,111,145)*4.7;
                double skirt=Push(wind-.21-.006*(y-130))*Band(y,127,164,180,194)*4.2;
                double tail=Push(wind-.54-.004*(y-142))*Band(y,142,156,167,184)*2.0;
                double top=Push(wind-.009*(47-y))*Band(y,13,23,31,47)*3.25;
                if(h==0&&skirt==0&&tail==0&&top==0)continue;
                int start=j*Width;
                for(int i=12*S;i<180*S;i++){
                    double dx=side[i]*(h+(i<65*S?tail:0))+hem[i]*skirt+curl[i]*top;
                    if(dx<=.001)continue;
                    double pos=i-direction*dx*S;
                    int k=(int)pos,idx=start+k;
                    live[start+i]=Mix(rest[idx],rest[idx+1],(uint)((pos-k)*256+.5));
                }
            }
        }
        uint[] result=Relax(seconds,idle);
        if(redraw)surface.WritePixels(new Int32Rect(0,0,Width,Height),result,Width*4,0);
        else surface.WritePixels(new Int32Rect(50*S,99*S,92*S,50*S),live,Width*4,50*S,99*S);
        Updates++;
        return blowing?Breeze.Paint(frame,wind,direction):frame;
    }
}
}
