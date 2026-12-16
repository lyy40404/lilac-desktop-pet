using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.IO;
using System.Globalization;

namespace Lilac {
// Times are in seconds. The original character poses remain unmodified.
static class Tricks {
    public static readonly string[] Titles={
        "追蝴蝶","打瞌睡","敲完收工","开心两连跳","哼小曲","探头张望",
        "目送纸飞机","双手比心","接雪花","追萤火虫","灵光一闪","撒花庆祝"
    };
    public static readonly double[] Duration={4.4,5.7,4.5,2.5,4.6,3.8,3.6,3.3,5.4,4.7,3.35,3.25};
    static readonly double[] poster={.36,3.5,2.87,1.26,2.25,1.88,2.35,1.92,2.45,2.29,2.12,1.55};
    static readonly Dictionary<string,Brush> inks=new Dictionary<string,Brush>();
    static Brush Ink(string s){
        Brush b;
        if(!inks.TryGetValue(s,out b)){b=(Brush)new BrushConverter().ConvertFromString(s);b.Freeze();inks.Add(s,b);}
        return b;
    }
    static void Tile(DrawingContext g,string color,double x,double y,double w,double h){
        g.DrawRectangle(Ink(color),null,new Rect(x,y,w,h));
    }
    static readonly Dictionary<string[],Dictionary<string,DrawingImage>> icons=new Dictionary<string[],Dictionary<string,DrawingImage>>();
    static void Pixel(DrawingContext g,double x,double y,int size,string[] rows,string a,string b,string c){
        Dictionary<string,DrawingImage> variants;
        if(!icons.TryGetValue(rows,out variants)){
            variants=new Dictionary<string,DrawingImage>();icons.Add(rows,variants);
        }
        string key=a+b+c;
        DrawingImage glyph;
        if(!variants.TryGetValue(key,out glyph)){
            var group=new DrawingGroup();
            RenderOptions.SetEdgeMode(group,EdgeMode.Aliased);
            using(var pen=group.Open()){
                pen.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,rows[0].Length,rows.Length));
                for(int k=0;k<rows.Length;k++)for(int j=0;j<rows[k].Length;j++){
                    char ch=rows[k][j];
                    if(ch!='.')Tile(pen,ch=='1'?a:ch=='2'?b:c,j,k,1,1);
                }
            }
            glyph=new DrawingImage(group);glyph.Freeze();variants.Add(key,glyph);
        }
        double w=rows[0].Length*size,h=rows.Length*size;
        g.DrawImage(glyph,new Rect(x-w/2,y-h/2,w,h));
    }
    static readonly string[] Heart={".11..11.","12211221","12322221","12222221",".122221.","..1221..","...11..."};
    static readonly string[] Note={"...1111","...1221","...1..1","...1..1","...1.11",".111.11","1221...","111...."};
    static readonly string[] Z={"11111","...1.","..1..",".1...","11111"};
    static readonly string[] Star={"...1...","...2...","..232..","1233321","..232..","...2...","...1..."};
    static readonly string[] Bug={"11.....11","121...121","1231.1321",".1221221.","..21112..",".1211121.",".11.1.11."};
    static readonly string[] Fold={"..1.1..","..1.1..","..212..","..212..",".12121.",".12.21.","..1.1.."};
    static readonly string[] Bulb={"...111...","..12221..",".1223321.","122332221","122222221",".1222221.","..12221..","..13331..","..11111..","...111..."};
    static readonly string[] Plane={".........111","......111231","...11123321.","11123333221.",".112332121..","...1121221..","....12211...","....121.1...","....11......"};
    static readonly string[] Check={"......11",".....121","1...121.","12.121..",".1211...","..11...."};
    static readonly string[] Question={".111.","12221","1..21","..11.",".11..",".....",".11.."};
    static double Clamp(double u){return Math.Max(0,Math.Min(1,u));}
    static double Ease(double u){u=Clamp(u);return u*u*(3-2*u);}
    static double Arc(double t,double start,double duration){double u=Clamp((t-start)/duration);return 4*u*(1-u);}
    static int Eye(double x,double y){return ((int)Math.Round(Math.Atan2(x-96,81-y)*8/Math.PI)+16)%16;}
    static double AboveFace(double x,double y){
        return Math.Min(y,16+90*Ease((Math.Abs(x-96)-18)/43));
    }
    static void Spark(DrawingContext g,double x,double y,double strength){
        if(strength>0)Pixel(g,x,y,strength>.6?2:1,Star,"#AC6F2F","#FFCA60","#FFFAD2");
    }
    // One drawing per time step, independent of the refresh rate of the desktop.
    public static ImageSource Draw(BitmapSource[,] cells,int id,double t,Func<BitmapSource,ImageSource> render=null,ImageSource puppet=null){
        var group=new DrawingGroup();
        int row=0,col=0,look=-1;
        double x=0,y=0,px=0,py=0;
        int beat=(int)(t*8);
        switch(id){
            case 0:
                px=96+73*Math.Cos(1.36*t);py=AboveFace(px,70+32*Math.Sin(3.1*t)-42*Ease((t-3.2)/.96));
                if(t>.22&&t<3.94)look=Eye(px,py);
                if(t>3.94){row=3;col=t<4.2?2:3;}
                break;
            case 1:
                row=5;
                col=t<.34?0:t<.57?1:t<.82?2:t<1.18?3:t<1.42?2:t<1.65?1:t<1.95?2:t<2.15?3:t<4.6?4:t<4.9?5:t<5.1?6:7;
                if(t>=2.15&&t<4.6)y=1.6*Math.Sin((t-2.15)*Math.PI*1.63);
                break;
            case 2:
                if(t<.38)look=8;
                else if(t<3.3){row=7;col=t<2.8?beat%6:5;}
                else{row=8;col=Math.Min(5,(int)((t-3.3)*5));}
                break;
            case 3:
                if(puppet==null)y=-14*Arc(t,.38,.54)-10*Arc(t,1.105,.43);
                row=8;col=t<.23?0:t<.42?1:t<.96?2:t<1.04?0:t<1.49?4:t<1.68?3:t<2.05?2:5;
                break;
            case 4:
                row=6;col=new[]{0,1,2,1,0,3,4,5}[(int)(t/.267)%8];
                x=2.5*Math.Sin(t*3.68);y=-1.6*Math.Abs(Math.Sin(t*3.68));
                if(t>4.27){row=0;col=3;}
                break;
            case 5:
                x=10*Ease(t/.6)-20*Ease((t-1.3)/.67)+10*Ease((t-2.8)/.58);
                if(t<1.25)look=4;
                else if(t<1.6){row=0;col=2;}
                else if(t<2.85)look=12;
                else{row=6;col=Math.Min(5,(int)((t-2.85)*6));}
                break;
            case 6:
                px=-15+232*Clamp((t-.1)/3.1);py=105-93*Math.Sin(Clamp((t-.1)/3.1)*Math.PI);
                if(t<3.08)look=Eye(px,py);else{row=4;col=Math.Min(4,(int)((t-3.08)*10));}
                break;
            case 7:
                if(t<.85){row=6;col=Math.Min(5,(int)(t*7));}
                else{row=8;col=t<1.2?0:t<1.48?1:t<2.52?2:t<2.95?4:5;}
                break;
            case 8:
                if(t<2.86)look=(t<.85?15:t<1.88?0:1);
                else if(t<4.4){row=3;col=(beat/2)%4;}
                else{row=0;col=t<5.05?3:5;}
                break;
            case 9:
                px=96+72*Math.Sin(1.82*t);py=AboveFace(px,76+46*Math.Cos(t*2.74));
                if(t<4.2)look=Eye(px,py);else{row=6;col=1;}
                break;
            case 10:
                if(t<1.58){row=6;col=t<.4?0:t<1.22?1:2;}
                else if(t<2.42)look=2;
                else{row=8;col=Math.Min(5,(int)((t-2.42)*6.4));}
                break;
            case 11:
                row=8;col=t<.5?0:t<.68?1:t<1.6?2:t<2.7?1+beat%4:5;
                y=-11*Arc(t,.57,.53);
                break;
        }
        if(look>=0){row=9+look/8;col=look%8;}
        using(var g=group.Open()){
            g.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,192,208));
            g.PushClip(new RectangleGeometry(new Rect(0,0,192,208)));
            double settle=Ease(t/.18)*Ease((Duration[id]-t)/.18);
            x*=settle;y*=settle;
            var pose=puppet==null?cells[row,col]:null;
            g.DrawImage(puppet??(render==null?pose:render(pose)),new Rect(x,y,192,208));
            g.PushOpacity(Ease(t*5)*Ease((Duration[id]-t)*4));
            switch(id){
                case 0:
                    Pixel(g,px,py,2,beat%2==0?Bug:Fold,"#633A93","#BD86FA","#FAEBFF");
                    break;
                case 1:
                    for(int j=0;j<3;j++){
                        double f=(t-1.98-j*.52)/1.65;
                        if(f>=0&&f<1)Pixel(g,144+24*f,64-44*f,f<.4?1:2,Z,"#665991","","");
                    }break;
                case 2:
                    if(t<2.8){
                        for(int j=0;j<3;j++)Tile(g,(beat/2)%3==j?"#F4F9FF":"#8E76CD",139+8*j,98,5,5);
                    }else if(t<3.9)Pixel(g,153,73-10*(t-2.8),2,Check,"#167464","#6BEABF","");
                    break;
                case 3:
                    for(int j=0;j<2;j++){
                        double q=Arc(t,j==0?.92:1.535,.45);
                        if(q>0)for(int s=-1;s<=1;s+=2)Spark(g,96+s*(39+18*q),188-11*q,q);
                    }break;
                case 4:
                    for(int j=0;j<6;j++){
                        double f=(t-j*.62)/1.38;
                        if(f>0&&f<1)Pixel(g,96+(j%2==0?1:-1)*(50+25*f),95-66*f,2,Note,j%2==0?"#7551AA":"#227D8F","#D9BCFF","");
                    }break;
                case 5:
                    if(t>.53&&t<1.23)Pixel(g,167,52,2,Question,"#655495","#DAC7FF","");
                    if(t>1.78&&t<2.72)Pixel(g,24,46,2,Question,"#655495","#DAC7FF","");
                    break;
                case 6:
                    for(int j=1;j<=6;j++)Tile(g,"#97B5D9",px-9-j*6,py+2+j*1.7,3,2);
                    Pixel(g,px,py,2,Plane,"#436689","#9AC4EB","#F9FCFF");break;
                case 7:
                    for(int j=0;j<5;j++){
                        double f=(t-.94-j*.21)/1.36;
                        if(f>0&&f<1)Pixel(g,96+(j%2==0?-1:1)*(21+51*f),111-78*f+5*j,f<.2||f>.84?1:2,Heart,"#BA3564","#FF80A3","#FFF0F0");
                    }break;
                case 8:
                    for(int j=0;j<16;j++){
                        double f=(t*.31+j*.237)%1;
                        double cx=10+(j*53)%166+7*Math.Sin(t*2+j),cy=5+f*190;
                        if(Math.Abs(cx-96)<43 && cy>52&&cy<105)continue;
                        Pixel(g,cx,cy,j%4==0?2:1,Star,"#669CC5","#BDE6FB","#FFFFFF");
                    }break;
                case 9:
                    for(int j=1;j<6;j++){
                        double a=t-j*.055;
                        double tx=96+72*Math.Sin(1.82*a);
                        Tile(g,"#E9BC40",tx,AboveFace(tx,76+46*Math.Cos(a*2.74)),2,2);
                    }
                    g.DrawEllipse(Ink("#55FFF373"),null,new Point(px,py),11,11);
                    Spark(g,px,py,.67+.33*Math.Sin(t*11));break;
                case 10:
                    if(t>.42&&t<1.42)Pixel(g,34,40,2,Question,"#655495","#DAC7FF","");
                    if(t>=1.6){Pixel(g,154,38,2,Bulb,"#92571C","#FFD54A","#FFFFDA");Spark(g,172,23,1);Spark(g,141,17,.3);}break;
                case 11:
                    string[] colors={"#EF568F","#FFBD31","#50CBB7","#8162CB","#4E98E3"};
                    for(int j=0;j<34;j++){
                        double f=(t-.45-j%6*.09)/2.32;
                        if(f<0||f>1)continue;
                        double cx=96+(j%2==0?-1:1)*(24+(j*31%66)*f+5*Math.Sin(f*12+j));
                        double cy=125-(340+j*23%125)*f+505*f*f;
                        if(Math.Abs(cx-96)>43||cy<52||cy>100)Tile(g,colors[j%5],cx,cy,beat%2==j%2?5:2,beat%2==j%2?2:5);
                    }break;
            }
            g.Pop();g.Pop();
        }
        var frame=new DrawingImage(group);
        if(render==null && puppet==null)frame.Freeze();
        return frame;
    }
    public static void Verify(BitmapSource[,] cells,string output){
        for(int i=0;i<Titles.Length;i++)for(double t=0;t<Duration[i];t+=.05)Draw(cells,i,t);
        SavePage(cells,output,-1);
    }
    public static void SavePage(BitmapSource[,] cells,string output,double seconds){
        var page=new DrawingVisual();
        using(var g=page.RenderOpen()){
            g.DrawRectangle(Ink("#F6F5FA"),null,new Rect(0,0,900,790));
            for(int i=0;i<Titles.Length;i++){
                int x=18+(i%4)*218,y=16+(i/4)*255;
                g.DrawRoundedRectangle(Ink(i%2==0?"#DBEBF0":"#E5E0F3"),null,new Rect(x,y,208,243),16,16);
                double sample=seconds<0?poster[i]:seconds%(Duration[i]+.42);
                ImageSource image=sample<Duration[i]?Draw(cells,i,sample):cells[0,0];
                g.DrawImage(image,new Rect(x+8,y,192,208));
                var label=new FormattedText(Titles[i],CultureInfo.GetCultureInfo("zh-CN"),System.Windows.FlowDirection.LeftToRight,new Typeface("Microsoft YaHei UI"),15,Ink("#403451"),1.0);
                g.DrawText(label,new Point(x+104-label.Width/2,y+211));
            }
        }
        var bitmap=new RenderTargetBitmap(900,790,96,96,PixelFormats.Pbgra32);bitmap.Render(page);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using(var file=File.Create(output))encoder.Save(file);
    }
}
}
