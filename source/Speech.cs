using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Threading;
using Shape=System.Windows.Shapes.Path;

namespace Lilac {
partial class Pet {
    readonly Random voiceRandom=new Random();
    DragonLines lines;
    Window bubble;
    Grid card;
    Border cloud;
    TextBlock lead,punch;
    Shape tail;
    double vanish;
    static SolidColorBrush Ink(byte r,byte g,byte b){return new SolidColorBrush(Color.FromRgb(r,g,b));}
    static Shape Glint(string path,Brush fill){
        return new Shape{Data=Geometry.Parse(path),Fill=fill,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top};
    }
    void InitSpeech(){
        lines=new DragonLines(voiceRandom);
        remarkAfter=TimeNow+voiceRandom.Next(18,33);
        card=new Grid{Background=Brushes.Transparent,UseLayoutRounding=true};
        var paper=Ink(253,251,255);
        var edge=Ink(186,171,220);
        cloud=new Border{Background=paper,CornerRadius=new CornerRadius(17),BorderBrush=edge,
            BorderThickness=new Thickness(1.25),Padding=new Thickness(13,9,16,10),Margin=new Thickness(8,16,8,16),
            Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=10,ShadowDepth=2,Opacity=.19,Color=Color.FromRgb(49,32,78)}};
        var row=new StackPanel{Orientation=Orientation.Horizontal};
        var stars=new Grid{Width=20,Height=22,Margin=new Thickness(0,0,8,0),VerticalAlignment=VerticalAlignment.Center};
        stars.Children.Add(Glint("M 7,4 Q 8,11 14,12 Q 8,13 7,20 Q 6,13 0,12 Q 6,11 7,4 Z",Ink(139,102,199)));
        stars.Children.Add(Glint("M 16,0 Q 16,4 20,4 Q 16,5 16,9 Q 15,5 12,4 Q 15,4 16,0 Z",Ink(203,166,232)));
        row.Children.Add(stars);
        var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        lead=new TextBlock{FontSize=14,Foreground=Ink(65,54,87),LineHeight=21,TextWrapping=TextWrapping.Wrap,MaxWidth=208};
        punch=new TextBlock{FontSize=14,Foreground=Ink(108,75,160),FontWeight=FontWeights.SemiBold,LineHeight=21,TextWrapping=TextWrapping.Wrap,MaxWidth=208};
        stack.Children.Add(lead);stack.Children.Add(punch);row.Children.Add(stack);cloud.Child=row;
        tail=Glint("M 0,0 Q 5,5 10,9 Q 13,10 14,7 L 18,0",paper);
        tail.Stroke=edge;tail.StrokeThickness=1.25;tail.VerticalAlignment=VerticalAlignment.Bottom;
        tail.RenderTransformOrigin=new Point(.5,.5);
        card.Children.Add(cloud);card.Children.Add(tail);
        bubble=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,
            Topmost=true,ShowInTaskbar=false,ShowActivated=false,Focusable=false,Background=Brushes.Transparent,
            SizeToContent=SizeToContent.WidthAndHeight,FontFamily=new FontFamily("Microsoft YaHei UI"),Content=card};
        bubble.SourceInitialized+=(s,e)=>{
            var source=(HwndSource)PresentationSource.FromVisual(bubble);
            source.AddHook((IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool done)=>{
                if(msg==0x21){done=true;return new IntPtr(3);} // MA_NOACTIVATE
                return IntPtr.Zero;
            });
        };
        cloud.Cursor=Cursors.Hand;
        card.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;Talk(TimeNow,true,null);};
        card.MouseRightButtonDown+=(s,e)=>{e.Handled=true;bubble.Hide();};
        actor.IsVisibleChanged+=(s,e)=>{if(!actor.IsVisible)bubble.Hide();};
        tip.IsVisibleChanged+=(s,e)=>{if(tip.IsVisible)bubble.Hide();};
    }
    void SpeechMenu(ContextMenu menu){
        var speech=Item(menu,"龙娘气泡",null);
        var manual=Item(speech,"说一句",()=>Talk(TimeNow,true,null));
        manual.IsEnabled=!panel.Busy && !panel.Responding && !tip.IsVisible;
        Item(speech,"偶尔冒个泡",()=>{
            remarks=!remarks;
            if(!remarks){bubble.Hide();lines.Observe(null,TimeNow);}
            else remarkAfter=TimeNow+voiceRandom.Next(12,22);
            Save();
        }).IsChecked=remarks;
    }
    public void NoticeText(string text){
        if(remarks)lines.Observe(text,TimeNow);
    }
    void ShowLine(string text,double now,bool duringWork=false){
        workBubble=duringWork;
        var parts=text.Split('|');
        lead.Text=parts[0];punch.Text=parts.Length>1?parts[1]:"";
        punch.Visibility=parts.Length>1?Visibility.Visible:Visibility.Collapsed;
        tail.Margin=new Thickness(0);
        card.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
        double w=card.DesiredSize.Width,h=card.DesiredSize.Height;
        double middle=actor.Left+actor.Width*.5;
        double x=Limit(middle-w*.5,area.Left,area.Right-w);
        double y=actor.Top+imageHeight*(pixel?.085:.16)-h;
        bool below=y<area.Top;
        if(below)y=actor.Top+actor.Height;
        tail.VerticalAlignment=below?VerticalAlignment.Top:VerticalAlignment.Bottom;
        tail.RenderTransform=new ScaleTransform(1,below?-1:1);
        double offset=Limit(middle-x-11,31,w-51);
        tail.Margin=new Thickness(offset,below?7:0,0,below?0:7);
        bubble.Left=x;bubble.Top=Limit(y,area.Top,area.Bottom-h);
        card.Opacity=1;
        vanish=now+Math.Max(4.9,3.35+text.Length*.094);
        var fade=new DoubleAnimationUsingKeyFrames();
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(0,TimeSpan.Zero));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(1,TimeSpan.FromSeconds(.18)));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(1,TimeSpan.FromSeconds(vanish-now-.32)));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(0,TimeSpan.FromSeconds(vanish-now)));
        if(!bubble.IsVisible)bubble.Show();
        bubble.UpdateLayout();
        card.BeginAnimation(UIElement.OpacityProperty,fade);
    }
    string Scene(){
        if(!pixel)return null;
        switch(sprite.Row){
            case 12:return "rest";
            case 13:return "keys";
            case 14:case 22:return "jump";
        }
        if(sprite.WindActive)return "wind";
        return picture.IsMouseOver?"cursor":null;
    }
    bool Talk(double now,bool manual,string scene){
        if(Quitting||hidden||down||moving||tip.IsVisible||panel.Busy||panel.Responding)return false;
        if(!manual && (!remarks||now<remarkAfter||menuOpen||panel.Win.IsVisible||
            bubble.IsVisible||settleAt>=0||tools.IsMouseOver||lines.Muted(now)))return false;
        var line=lines.Next(now,DateTime.Now.Hour,scene??Scene());
        if(line==null){
            if(!manual)return false;
            line="我在呢。|安静陪你一会儿。";
        }
        ShowLine(line,now);
        remarkAfter=now+(activity==Activity.Lively?voiceRandom.Next(100,181):voiceRandom.Next(180,301));
        return true;
    }
    void UpdateSpeech(double now){
        if(bubble.IsVisible){
            if(now>=vanish||(!workBubble&&(panel.Busy||panel.Responding))||down||moving)bubble.Hide();
            return;
        }
        if(working){
            if(remarks&&now>=nextAside&&now>=remarkAfter&&!tip.IsVisible&&!menuOpen&&!down&&
                !panel.Win.IsVisible&&!lines.Muted(now)&&pixel&&sprite.AutoTyping){
                int pick=voiceRandom.Next(asides.Length);
                if(pick==lastAside)pick=(pick+1)%asides.Length;
                remarkAfter=nextAside=now+voiceRandom.Next(105,201);
                lastAside=pick;ShowLine(asides[pick],now,true);
            }
            return;
        }
        if(!remarks||now<remarkAfter)return;
        if(panel.Win.IsVisible||panel.Responding||panel.Busy||tip.IsVisible||menuOpen||down){
            remarkAfter=now+9;return;
        }
        if(pixel && sprite.Running)return;
        Talk(now,false,null);
    }
}
}
