using System;
using System.Windows;
using System.Windows.Media;

namespace Lilac {
static class Breeze {
    static readonly Geometry petal=Geometry.Parse("M -5,0 Q -1,-5 4,-2 L 3,-0.2 L 5,0.4 Q 2,4 -5,0 Z");
    static readonly Geometry fold=Geometry.Parse("M -5,0 Q -1,0 3,-0.2 L 5,0.4 Q 2,4 -5,0 Z");
    static readonly Brush pale=new SolidColorBrush(Color.FromRgb(255,215,233));
    static readonly Brush lilac=new SolidColorBrush(Color.FromRgb(229,216,255));
    static readonly Brush blush=new SolidColorBrush(Color.FromRgb(247,146,188));
    static readonly Brush violet=new SolidColorBrush(Color.FromRgb(173,149,225));
    static readonly Pen outline=new Pen(new SolidColorBrush(Color.FromArgb(170,161,99,150)),.55);
    static readonly Pen trail=new Pen(new SolidColorBrush(Color.FromArgb(169,255,255,255)),1.04);
    static readonly RectangleGeometry clip=new RectangleGeometry(new Rect(0,0,192,208));
    // Prevent even a partially transparent face pixel picking up a passing trail.
    static readonly Geometry behind=new CombinedGeometry(GeometryCombineMode.Exclude,clip,new RectangleGeometry(new Rect(64,60,64,40)));
    static double Clamp(double x){return Math.Min(1,Math.Max(0,x));}
    static void Drifts(DrawingContext g,double t,bool front){
        // Petals behind the head, with two drifting across the lower skirt.
        for(int j=0;j<7;j++){
            if((j==2||j==5)!=front)continue;
            double age=t-.16-j*.624,duration=2.04+.21*(j%4);
            if(age<0||age>duration)continue;
            double u=age/duration,phase=age*4.8+j*1.7;
            double x=-11+215*u+4*Math.Sin(phase);
            double y=(front?116+j*5:21+(j*43)%102)+22*u+10*Math.Sin(phase*.81);
            g.PushOpacity(.92*Clamp(age*4)*Clamp((duration-age)*4));
            g.PushTransform(new TranslateTransform(x,y));
            g.PushTransform(new RotateTransform(44*Math.Cos(phase)+age*80));
            double size=front?1.02:.77+.12*(j%3);
            g.PushTransform(new ScaleTransform(size,size*(.2+.8*Math.Abs(Math.Sin(phase)))));
            g.DrawGeometry(j%3==0?lilac:pale,outline,petal);
            g.DrawGeometry(j%3==0?violet:blush,null,fold);
            g.Pop();g.Pop();g.Pop();g.Pop();
        }
    }
    public static ImageSource Paint(ImageSource character,double t,int direction){
        var group=new DrawingGroup();
        using(var g=group.Open()){
            g.PushClip(clip);
            var flip=direction<0?new ScaleTransform(-1,1,96,104):new ScaleTransform(1,1);
            g.PushClip(behind);
            g.PushTransform(flip);
            for(int i=0;i<5;i++){
                double age=t-.35-i*.95;
                if(age<=0||age>1.83)continue;
                double x=age*151-75,y=46+(i*47)%111+7*Math.Sin(age*4+i);
                var arc=new StreamGeometry();
                using(var path=arc.Open()){
                    path.BeginFigure(new Point(x,y),false,false);
                    path.BezierTo(new Point(x+24,y+5),new Point(x+45,y-14),new Point(x+67,y-9),true,true);
                }
                g.PushOpacity(.8*Math.Sin(Math.PI*age/1.83));
                g.DrawGeometry(null,trail,arc);g.Pop();
            }
            Drifts(g,t,false);g.Pop();g.Pop();
            g.DrawImage(character,new Rect(0,0,192,208));
            g.PushTransform(flip);Drifts(g,t,true);g.Pop();
            g.Pop();
        }
        return new DrawingImage(group);
    }
}
}
