using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.IO;
using System.Linq;
using System.Text;
using Forms=System.Windows.Forms;
using Draw=System.Drawing;
namespace Lilac {
partial class Pet {
    [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int bytes);
    public static void Round(Window w){try{int v=2;DwmSetWindowAttribute(new WindowInteropHelper(w).Handle,33,ref v,4);}catch{}}
    Window actor,tip;
    Sprite sprite;
    Image picture;
    Grid body;
    Border tools;
    bool pixel,autoWind=true;
    double baseSize=560;
    double imageHeight {get{return picture.Height;}}
    double feet {get{return imageHeight*(pixel?.937:.82);}}
    double clearance {get{return actor.Width*(pixel?.39:.165);}}
    [DllImport("user32.dll")]static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
    async void Speak(){
        ShowPanel(panel.Mode=="work"?"work":"auto");
        var box=(TextBox)panel.Win.FindName("Input");
        box.Focus();Keyboard.Focus(box);
        await Task.Delay(195);
        if(!panel.Win.IsActive||!box.IsKeyboardFocused||GetForegroundWindow()!=new WindowInteropHelper(panel.Win).Handle)return;
        if(new[]{0x10,0x11,0x12,0x5B,0x5C}.Any(k=>GetAsyncKeyState(k)<0)){Say("松开按键，再按 Win + H");return;}
        // Explicit voice-button gesture opens Windows voice typing in the focused draft.
        keybd_event(0x5B,0,0,UIntPtr.Zero);
        try{keybd_event(0x48,0,0,UIntPtr.Zero);keybd_event(0x48,0,2,UIntPtr.Zero);}
        finally{keybd_event(0x5B,0,2,UIntPtr.Zero);}
    }
    void Layout(){
        double scale=baseSize/560.0;
        picture.Width=actor.Width=pixel?224*scale:baseSize;
        picture.Height=pixel?actor.Width*208/192:actor.Width*9/16;
        double barTop=feet+20;
        actor.Height=barTop+54;
        tools.Margin=new Thickness(0,barTop,0,0);
        RenderOptions.SetBitmapScalingMode(picture,pixel && !sprite.IsLive?BitmapScalingMode.NearestNeighbor:BitmapScalingMode.Linear);
    }
    TextBlock note;
    public Panel panel;
    Forms.NotifyIcon tray;
    Player player=new Player();
    DispatcherTimer timer=new DispatcherTimer();
    Random random=new Random();
    bool moving,down,drag,hidden;
    Point cursor;
    double anchorX,anchorY;
    DateTime hideAt;
    Rect area;
    string prefs=Path.Combine(Local.Data,"position.txt");
    public bool Quitting;
    public Window Window {get{return actor;}}
    static double Limit(double v,double min,double max){return Math.Max(min,Math.Min(max,v));}
    public Pet(bool test,bool useCalm=false,bool useLive=false){
        brain=new Roaming(random);
        testMode=test;
        area=SystemParameters.WorkArea;
        actor=new Window{Width=560,Height=315,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=null,ResizeMode=ResizeMode.NoResize,ShowActivated=false,Topmost=true,ShowInTaskbar=false,Title="龙娘"};
        picture=new Image{Stretch=Stretch.Fill,Cursor=Cursors.Hand,VerticalAlignment=VerticalAlignment.Top,SnapsToDevicePixels=true};
        body=new Grid();actor.Content=body;body.Children.Add(picture);
        using(var x=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("Tools.xaml"))
            tools=(Border)System.Windows.Markup.XamlReader.Load(x);
        body.Children.Add(tools);
        ((Button)tools.FindName("Write")).Click+=(s,e)=>ShowPanel(panel.Mode=="work"?"work":"auto");
        ((Button)tools.FindName("Voice")).Click+=(s,e)=>Speak();
        if(!Cubism.Available)throw new FileNotFoundException("请把 Live2D 文件夹和 PurismCore.dll 放在 Lilac.exe 旁边。");
        pixel=true;
        string[] v=null;
        if(!test && File.Exists(prefs))try{
            v=File.ReadAllLines(prefs);baseSize=Limit(int.Parse(v[1]),384,800);
            if(v.Length>5 && Enum.IsDefined(typeof(Activity),v[5]))activity=(Activity)Enum.Parse(typeof(Activity),v[5]);
            if(v.Length>6)remarks=v[6]!="False";
            if(v.Length>7)autoWind=v[7]!="False";
            if(v.Length>8)linkCodex=v[8]!="False";
        }catch{v=null;}
        if(useCalm)activity=Activity.Calm;
        sprite=new Sprite(true){AutoWind=autoWind};
        picture.Source=sprite.GetFrame();
        Layout();
        actor.Left=area.Right-actor.Width*.5-118;actor.Top=area.Bottom-actor.Height-8;
        if(v!=null)try{
            actor.Left=int.Parse(v[2])-actor.Width*.5;actor.Top=int.Parse(v[3])-imageHeight*.5;
            area=MonitorArea(actor.Left+actor.Width*.5,actor.Top+imageHeight*.5);
        }catch{}
        Clamp();
        note=new TextBlock{Foreground=Brushes.White,FontSize=13,FontFamily=new FontFamily("Microsoft YaHei UI"),TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap};
        tip=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Topmost=true,ShowActivated=false,Background=Brushes.Transparent,SizeToContent=SizeToContent.WidthAndHeight,MaxWidth=238,
            Content=new Border{CornerRadius=new CornerRadius(16),Padding=new Thickness(14,7,14,7),Background=new SolidColorBrush(Color.FromRgb(24,24,24)),Child=note}};
        tip.MouseLeftButtonDown+=(s,e)=>{tip.Hide();ShowPanel(null);};
        panel=new Panel(this);
        InitSpeech();
        picture.MouseLeftButtonDown+=(s,e)=>{
            StopMotion();if(pixel&&sprite.Performing)sprite.Set(0);
            down=true;drag=false;cursor=actor.PointToScreen(e.GetPosition(actor));anchorX=actor.Left;anchorY=actor.Top;
            actor.CaptureMouse();tip.Hide();bubble.Hide();
        };
        actor.MouseMove+=(s,e)=>{
            if(!down||e.LeftButton!=MouseButtonState.Pressed)return;
            var d=actor.PointToScreen(e.GetPosition(actor))-cursor;
            var delta=PresentationSource.FromVisual(actor).CompositionTarget.TransformFromDevice.Transform(d);
            if(!drag&&delta.Length<4)return;
            drag=true;actor.Left=anchorX+delta.X;actor.Top=anchorY+delta.Y;
        };
        actor.MouseLeftButtonUp+=(s,e)=>{
            if(!down)return;down=false;actor.ReleaseMouseCapture();
            if(drag){area=MonitorArea(actor.Left+actor.Width*.5,actor.Top+imageHeight*.5);Clamp();Save();if(panel.Win.IsVisible)Dock();}
            else {Play("clap");if(panel.Win.IsVisible)panel.Win.Hide();else ShowPanel(null);}
            Postpone();
        };
        actor.LostMouseCapture+=(s,e)=>{down=false;};
        actor.MouseRightButtonDown+=(s,e)=>Postpone();
        actor.MouseRightButtonUp+=(s,e)=>Menu();
        actor.Closing+=(s,e)=>{if(!Quitting){e.Cancel=true;Quit();}};
        player.Error=m=>{if(!Quitting){MessageBox.Show(m,"龙娘 · 播放失败");if(!player.Ready)Quit();}};
        actor.Show();
        if(!test){
            tray=new Forms.NotifyIcon{Text="龙娘  ·  单击打开，右键菜单",Icon=Draw.Icon.ExtractAssociatedIcon(AssemblyPath()),Visible=true};
            tray.MouseClick+=(s,e)=>{if(e.Button==Forms.MouseButtons.Left)ShowPanel(null);};
            var menu=new Forms.ContextMenuStrip();
            menu.Items.Add("显示龙娘",null,(s,e)=>Restore());
            menu.Items.Add("ChatGPT 聊天",null,(s,e)=>ShowPanel("chat"));
            menu.Items.Add("Codex 工作",null,(s,e)=>ShowPanel("work"));
            menu.Items.Add("回到主屏",null,(s,e)=>Home());
            menu.Items.Add("退出",null,(s,e)=>Quit());
            tray.ContextMenuStrip=menu;
        }
        WatchCodex();StartClock();
        Postpone();
        if(activity==Activity.Lively)due=TimeNow+2.8;
        if(activity==Activity.Calm){greetAfter=60;visitAfter=120;}
        if(useCalm||useLive)Save();
    }
    static string AssemblyPath(){return System.Reflection.Assembly.GetExecutingAssembly().Location;}
    Rect MonitorArea(double x,double y){
        var dpi=System.Windows.Media.VisualTreeHelper.GetDpi(actor);
        var wa=Forms.Screen.FromPoint(new Draw.Point((int)(x*dpi.DpiScaleX),(int)(y*dpi.DpiScaleY))).WorkingArea;
        return new Rect(wa.Left/dpi.DpiScaleX,wa.Top/dpi.DpiScaleY,wa.Width/dpi.DpiScaleX,wa.Height/dpi.DpiScaleY);
    }
    void Save(){
        try{File.WriteAllLines(prefs,new[]{(activity!=Activity.Stay).ToString(),((int)baseSize).ToString(),((int)(actor.Left+actor.Width*.5)).ToString(),((int)(actor.Top+imageHeight*.5)).ToString(),pixel?(sprite.IsLive?(sprite.IsHd?"hd":"live2d"):"pixel"):"video",activity.ToString(),remarks.ToString(),autoWind.ToString(),linkCodex.ToString()});}catch{}
    }
    public void Play(string action){
        if(Quitting)return;
        Postpone();
        if(!pixel){player.Play(action);return;}
        int id=action=="tea"?7:action=="roar"?5:action=="heart-wink"?8:action=="clap"?3:action=="bow"?6:action=="idle"?0:4;
        sprite.Set(id);
    }
    public void Say(string text){
        if(Quitting||hidden)return;
        note.Text=text;hideAt=DateTime.Now.AddSeconds(5);
        tip.Show();tip.UpdateLayout();
        tip.Left=Limit(actor.Left+actor.Width*.5-tip.ActualWidth*.5,area.Left+4,area.Right-tip.ActualWidth-4);
        tip.Top=Limit(actor.Top+imageHeight*(pixel?.09:.19)-tip.ActualHeight,area.Top,area.Bottom-tip.ActualHeight);
    }
    void Clamp(){
        actor.Left=Limit(actor.Left,area.Left+clearance-actor.Width*.5,area.Right-clearance-actor.Width*.5);
        actor.Top=Limit(actor.Top,area.Top,area.Bottom-actor.Height);
    }
    void Home(){
        bubble.Hide();StopMotion();area=SystemParameters.WorkArea;
        actor.Left=area.Right-actor.Width*.5-118;actor.Top=area.Bottom-actor.Height-8;
        Clamp();Restore();Save();if(panel.Win.IsVisible)Dock();
    }
    void Restore(){hidden=false;actor.Show();Postpone();}
    public void Dock(){
        var w=panel.Win;
        w.Width=Math.Min(422,area.Width-10);w.Height=Math.Min(panel.Mode=="chat"?660:546,area.Height-16);
        double center=actor.Left+actor.Width*.5;
        double x=center>area.Left+area.Width*.5?center-clearance-w.Width:center+clearance;
        w.Left=Limit(x,area.Left+5,area.Right-w.Width-5);w.Top=Limit(actor.Top+feet-w.Height,area.Top+6,area.Bottom-w.Height-6);
    }
    public void ShowPanel(string mode){
        Restore();tip.Hide();bubble.Hide();
        if(mode!=null)panel.Select(mode);
        Dock();panel.Win.Show();panel.Win.Activate();
        if(panel.Mode!="chat")((TextBox)panel.Win.FindName("Input")).Focus();
    }
    void Resize(double size){
        bubble.Hide();StopMotion();double center=actor.Left+actor.Width/2,baseLine=actor.Top+feet;
        baseSize=size;Layout();
        actor.Left=center-actor.Width/2;actor.Top=baseLine-feet;
        Clamp();if(panel.Win.IsVisible)Dock();Save();
    }
    MenuItem Item(ItemsControl parent,string title,Action action){
        var i=new MenuItem{Header=title,Padding=new Thickness(9,5,12,5)};
        if(action!=null)i.Click+=(s,e)=>action();parent.Items.Add(i);return i;
    }
    ContextMenu Menu(bool open=true){
        bubble.Hide();StopMotion();Postpone();
        var m=new ContextMenu{Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint,FontSize=14,FontFamily=new FontFamily("Microsoft YaHei UI")};
        Item(m,"自动识别",()=>ShowPanel("auto"));Item(m,"ChatGPT 聊天",()=>ShowPanel("chat"));Item(m,"Codex 工作",()=>ShowPanel("work"));
        m.Items.Add(new Separator());
        if(pixel){
            TrickMenu(m);
            Item(m,"跟随 Codex 敲键盘",()=>{linkCodex=!linkCodex;WatchCodex();Save();}).IsChecked=linkCodex;
            var breeze=Item(m,"微风",null);
            Item(breeze,"吹一阵风",()=>sprite.Blow());
            Item(breeze,"自动微风",()=>{autoWind=!autoWind;sprite.AutoWind=autoWind;Save();}).IsChecked=autoWind;
        }
        var clips=Item(m,"播放动作",null);
        if(pixel)for(int i=0;i<Sprite.Names.Length;i++){int j=i;Item(clips,Sprite.Names[j],()=>{StopMotion();Postpone();sprite.Set(j);});}
        else
        for(int i=0;i<Local.Clips.Length;i++){int j=i;Item(clips,Local.Labels[j],()=>Play(Local.Clips[j]));}
        var sizes=Item(m,"角色大小",null);
        Item(sizes,"小",()=>Resize(400));Item(sizes,"中",()=>Resize(560));Item(sizes,"大",()=>Resize(760));
        if(open)ActivityMenu(m);
        Item(m,"暂时隐藏",()=>{hidden=true;actor.Hide();panel.Win.Hide();tip.Hide();});
        m.Items.Add(new Separator());Item(m,"退出龙娘",Quit);if(open)m.IsOpen=true;
        return m;
    }
    public void Quit(){
        if(Quitting)return;
        if(panel.Busy && MessageBox.Show("正在执行任务。停止任务并退出？","龙娘",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        Quitting=true;if(tasks!=null)tasks.Dispose();timer.Stop();SyncDisplay(false);Save();if(sprite!=null)sprite.Dispose();player.Dispose();panel.Close();
        if(tray!=null){tray.Visible=false;tray.Dispose();}
        Application.Current.Shutdown();
    }
    public async void Test(string path){
        try{
            if(!pixel)throw new Exception("Local sprite not found");
            ShowPanel("auto");
            await Task.Delay(300);
            var target=new RenderTargetBitmap(1140,900,144,144,PixelFormats.Pbgra32);
            var dv=new DrawingVisual();using(var c=dv.RenderOpen()){
                c.DrawRectangle(new SolidColorBrush(Color.FromRgb(192,212,214)),null,new Rect(0,0,760,600));
                c.DrawRectangle(new VisualBrush(panel.Win.Content as Visual),null,new Rect(24,24,panel.Win.Width,panel.Win.Height));
                c.DrawRectangle(new VisualBrush(body),null,new Rect(480,135,actor.Width,actor.Height));
            }
            target.Render(dv);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(target));using(var f=File.Create(path))png.Save(f);
            var solo=new RenderTargetBitmap(336,452,144,144,PixelFormats.Pbgra32);
            dv=new DrawingVisual();using(var c=dv.RenderOpen()){
                c.DrawRectangle(new SolidColorBrush(Color.FromRgb(24,24,24)),null,new Rect(0,0,224,302));
                c.DrawRectangle(new VisualBrush(body),null,new Rect(0,0,actor.Width,actor.Height));
            }
            solo.Render(dv);png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(solo));using(var f=File.Create(path+".solo.png"))png.Save(f);
            for(int i=0;i<9;i++){sprite.Set(i);if(sprite.GetFrame()==null)throw new Exception("missing pose");}
            panel.Select("work");panel.Select("auto");
            Resize(400);Play("tea");if(sprite.Row!=7)throw new Exception("working");
            Resize(760);Play("heart-wink");if(sprite.Row!=8)throw new Exception("happy");
            for(int i=0;i<16;i++){sprite.Set(0);sprite.Look(Math.Sin(i*Math.PI/8)*100,-Math.Cos(i*Math.PI/8)*100);if(sprite.GetFrame()==null)throw new Exception("look");}
            Resize(560);
            if(!pixel||!sprite.IsLive)throw new Exception("Live2D runtime missing");
            panel.Win.Hide();
            ((Button)tools.FindName("Write")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(!panel.Win.IsVisible)throw new Exception("write button");
            await CheckFlow(path);
            sprite.CheckTricks(path+".tricks.png");
            await TestActivity();
            await TestSpeech(path);
            await TestCadence(path);
            File.WriteAllText(path+".ok","Live2D, 9 actions, 16 directions, write button, styles, sizes, roaming, stops and bounds OK");
        }catch(Exception e){File.WriteAllText(path+".error",e.ToString());}
        finally{Quit();}
    }
}
class Program {
    public static void Check(string file){
        var b=new StringBuilder();
        try{
            b.AppendLine(Local.FF);b.AppendLine(Local.Codex);
            if(Local.Route("帮我梳理项目结构")!="work"||Local.Route("聊聊今天")!="chat"||Local.Route("/chat 代码")!="chat")throw new Exception("route");
            using(var sprite=new Sprite()){
                if(!sprite.IsLive)throw new Exception("Missing original model");
                for(int id=0;id<9;id++){
                    sprite.Set(id);
                    if(sprite.GetFrame()==null)throw new Exception("Missing frame "+id);
                }
            }
            b.AppendLine("PASS");
        }catch(Exception ex){b.AppendLine(ex.ToString());}
        File.WriteAllText(file,b.ToString());
    }
    [STAThread]public static int Main(string[] args){
        bool test=args.Length==2 && args[0]=="--ui-test";
        if(args.Length==2 && args[0]=="--check"){Check(args[1]);return 0;}
        if(test)Local.Data=Path.Combine(Path.GetDirectoryName(args[1]),"test-profile");
        Directory.CreateDirectory(Local.Data);
        try{
            bool first;
            using(var mutex=new Mutex(true,test?"Local\\LilacDragonTest":"Local\\LilacDragonPet",out first))
            using(var wake=new EventWaitHandle(false,EventResetMode.AutoReset,test?"Local\\LilacTestShow":"Local\\LilacDragonShow")){
                if(!first){wake.Set();return 0;}
                var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(app.Dispatcher));
                app.DispatcherUnhandledException+=(s,e)=>{
                    File.WriteAllText(Path.Combine(Local.Data,"error.txt"),e.Exception.ToString());
                    if(!test)MessageBox.Show(e.Exception.Message,"龙娘");
                    e.Handled=true;app.Shutdown(1);
                };
                var pet=new Pet(test,!test && args.Contains("--calm"),!test && args.Contains("--live2d"));
                var reg=ThreadPool.RegisterWaitForSingleObject(wake,(s,t)=>app.Dispatcher.BeginInvoke(new Action(()=>pet.ShowPanel(null))),null,-1,false);
                if(test)pet.Test(args[1]);
                int rc=app.Run();reg.Unregister(null);GC.KeepAlive(pet);return rc;
            }
        }catch(Exception e){
            File.WriteAllText(Path.Combine(Local.Data,"error.txt"),e.ToString());
            if(!test)MessageBox.Show(e.Message,"龙娘启动失败");return 1;
        }
    }
}
}
