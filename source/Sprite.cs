using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lilac {
sealed class Sprite : IDisposable {
    // Use the user's installed v2 pet directly. Never write to the Codex directory.
    static string SheetPath() {
        string home=Environment.GetEnvironmentVariable("CODEX_HOME");
        if(string.IsNullOrWhiteSpace(home))home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
        return Path.Combine(home,"pets","gpt-pet","spritesheet.webp");
    }
    internal static readonly string Sheet=SheetPath();
    public static string[] Names={"待机","向右跑","向左跑","挥手","打招呼","低头","歪头","敲键盘","庆祝"};
    static int[] lengths={6,8,8,4,5,8,6,6,6,8,8};
    static int[] step={175,88,88,145,140,165,160,125,150};
    BitmapSource[,] cells=new BitmapSource[11,8];
    int row=0,index=-1,look=-1;
    readonly Glance glance=new Glance();
    double cooldown=18;
    internal bool Glancing {get;private set;}
    internal bool AutoTyping {get{return Row==7 && loop;}}
    internal const double GreetingSeconds=2.2;
    void Strip(string file,int first){
        using(var stream=typeof(Sprite).Assembly.GetManifestResourceStream(file)){
            var strip=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            for(int y=0;y<2;y++)for(int i=0;i<8;i++){
                var cel=new CroppedBitmap(strip,new Int32Rect(192*i,208*y,192,208));cel.Freeze();
                cells[first+y,i]=cel;
            }
        }
    }
    readonly LevelTurn turn;
    double fromYaw,toYaw,turnAt,turnDuration;
    int planted;
    public const double ReturnTime=.30;
    internal const double PivotTime=.20;
    internal double Yaw(double t){
        if(turnDuration<=0)return toYaw;
        double u=Math.Min(1,Math.Max(0,(t-turnAt)/turnDuration));
        return fromYaw+(toYaw-fromYaw)*u*u*(3-2*u);
    }
    void TurnTo(double t,double goal,double seconds){
        fromYaw=Yaw(t);toYaw=goal;turnAt=t;
        double distance=Math.Abs(goal-fromYaw);
        turnDuration=distance<.00001?0:seconds*Math.Min(1,Math.Sqrt(distance));
    }
    internal bool Turning {get{return Now<turnAt+turnDuration;}}
    ImageSource TurnFrame(double t){
        double yaw=Yaw(t);
        int leg=planted;
        if(Running && Math.Sign(yaw)==Math.Sign(toYaw)){
            // Finish a pivot on the foot the stride clock will reach at exit.
            double ms=(turnAt+turnDuration-actionStart-Lead)*1000-(IsLive?0:40);
            leg=Math.Max(0,(int)((ms+.001)/step[row]))%lengths[row];
            // If the user drops the pet before this pivot finishes, carry
            // the newly visible foot into the braking pose as well.
            if(Math.Abs(yaw)>=.83)planted=leg;
        }
        return turn.Draw(yaw,leg,Math.Sign((toYaw-fromYaw)*yaw));
    }
    bool loop;
    
    readonly PoseBridge bridge;
    internal Func<double> PreviewNow {get;set;}
    double Now {get{return PreviewNow==null?life.Elapsed.TotalSeconds:PreviewNow();}}
    double actionStart;

    public const double Lead=.20;
    public const double Settle=.34;
    readonly Stopwatch life=Stopwatch.StartNew();
    readonly Random weather=new Random();
    double breezeAt=-100,nextBreeze=3.6;
    int direction=-1;
    public bool AutoWind=true;
    public bool WindActive {get{return Now-breezeAt<IdleMotion.WindLength;}}
    public void Blow(){
        double t=Now;
        if(t-breezeAt<IdleMotion.WindLength)return;
        direction=-direction;breezeAt=t;
        nextBreeze=t+IdleMotion.WindLength+weather.Next(37,65);
    }
    ImageSource Breathe(BitmapSource pose){
        double t=Now;
        if(AutoWind && t>=nextBreeze && Row==0)Blow();
        var sample=bridge.Sample(pose,t);
        bool resting=Row==0 && sample==cells[0,0] && bridge.FieldCount>0;
        return idleMotion.Frame(sample,t,t-breezeAt,direction,resting);
    }
    readonly IdleMotion idleMotion;
    readonly LiveMotion live;
    internal LiveMotion Motion {get{return live;}}
    readonly bool hd;
    public bool IsLive {get{return live!=null;}}
    public bool IsHd {get{return live!=null && hd;}}
    public bool Talking {set{if(live!=null)live.Talking=value;}}
    public void Dispose(){if(live!=null)live.Dispose();}
    public int IdleUpdates {get{return IsLive?live.Frames:idleMotion.Updates;}}
    int trick=-1;
    public int Row {get{return trick<0?row:11+trick;}}
    public bool Performing {get{return trick>=0;}}
    public bool Running {get{return row==1||row==2;}}
    public const int MotionHz=60;
    public void Perform(int id){Set(0);trick=id;}
    public void CheckTricks(string output){
        if(!IsLive){Tricks.Verify(cells,output);return;}
        using(var demo=new LiveMotion())for(int id=0;id<Tricks.Titles.Length;id++)
            for(double t=0;t<Tricks.Duration[id];t+=.055)demo.Draw(id*7+t,t,11+id,-1,-1,1);
    }
    public Sprite(bool useModel=true,bool hd=false) {
        if(useModel && Cubism.Available){Strip("SideRun.png",1);Strip("Turn.png",9);live=new LiveMotion(hd);this.hd=hd;
            turn=new LevelTurn(cells,live.Draw(0,0,0,-1,-1,1));return;}
        idleMotion=new IdleMotion();
        if(Local.FF==null)throw new Exception("缺少 FFmpeg");
        const int stride=1536*4;
        byte[] data=new byte[stride*2288];
        using(var p=Process.Start(Local.Start(Local.FF,"-nostdin -v error -i \""+Sheet+"\" -frames:v 1 -pix_fmt bgra -f rawvideo pipe:1"))){
            var err=p.StandardError.ReadToEndAsync();
            int n=0,k;
            while(n<data.Length && (k=p.StandardOutput.BaseStream.Read(data,n,data.Length-n))>0)n+=k;
            if(n!=data.Length || p.StandardOutput.BaseStream.ReadByte()!=-1){Local.Kill(p);throw new Exception("图集尺寸不符");}
            p.WaitForExit();
            if(p.ExitCode!=0)throw new Exception(err.Result);
        }
        BitmapSource sheet=BitmapSource.Create(1536,2288,96,96,PixelFormats.Bgra32,null,data,stride);
        sheet.Freeze();
        for(int y=0;y<11;y++)for(int x=0;x<lengths[y];x++){
            var region=new CroppedBitmap(sheet,new Int32Rect(x*192,y*208,192,208));region.Freeze();
            cells[y,x]=region;
        }
        bridge=new PoseBridge(cells);turn=new LevelTurn(cells,null);
    }
    public void Set(int action,bool repeat=false){
        double now=Now;
        if(action==1||action==2)TurnTo(now,action==1?1:-1,Lead);
        else if(Running&&action==0){
            TurnTo(now,0,ReturnTime);
            if(live!=null)live.ResumeStanding();
            else bridge.Reset();
        }else TurnTo(now,0,0);
        trick=-1;
        row=action;loop=repeat;look=-1;glance.Cancel();Glancing=false;index=-1;actionStart=now;
    }
    internal void DragRun(bool right){
        int side=right?1:2;
        if(Running&&loop){
            if(row!=side){TurnTo(Now,right?1:-1,PivotTime);row=side;}
            return;
        }
        Set(side,true);
        // Pointer motion has already started. Skip the autonomous turn-in.
        TurnTo(actionStart,right?1:-1,0);
        actionStart-=Lead+(IsLive?0:.04);
    }
    public void Look(double dx,double dy){
        double length=Math.Sqrt(dx*dx+dy*dy);
        if(Row!=0 || length<13.5)return;
        double scale=Math.Max(85,length);
        if(!glance.TryStart(Now,dx/scale,-dy/scale,cooldown))return;
        cooldown=weather.Next(16,35);
        look=((int)Math.Round(Math.Atan2(dx,-dy)*8/Math.PI)+16)%16;

    }
    public ImageSource GetFrame(){
        double t=Now,ms=(t-actionStart)*1000;
        double gazeX,gazeY;
        Glancing=glance.Sample(t,out gazeX,out gazeY);
        if(IsLive){
            bool finished=trick>=0?ms>=Tricks.Duration[trick]*1000:
                row!=0 && !loop && ms>=((row==3||row==4)?GreetingSeconds*1000:step[row]*lengths[row]*(row==3||row==7?2:1))+(Running?Lead*1000:0);
            if(finished){Set(0);t=Now;ms=0;}
            if(AutoWind && t>=nextBreeze && Row==0)Blow();
            if(t<turnAt+turnDuration)return TurnFrame(t);
            if(Running){
                planted=Math.Max(0,(int)((ms-Lead*1000)/step[row]))%lengths[row];
                return cells[row,planted];
            }
            bool gazing=Glancing;
            return live.Draw(t,ms/1000,Row,gazing?look:-1,t-breezeAt,direction,gazing?gazeX:0,gazing?gazeY:0);
        }
        if(trick>=0){
            if(ms>=Tricks.Duration[trick]*1000){Set(0);ms=0;}
            else{
                // The display loop already caps refresh. A second time bucket
                // here drops frames on displays whose rates differ from 60 Hz.
                return Tricks.Draw(cells,trick,ms/1000.0,Breathe);
            }
        }
        if(t<turnAt+turnDuration)return TurnFrame(t);
        if(row==0){
            if(look>=0 && Glancing && gazeX*gazeX+gazeY*gazeY>.014)return Breathe(cells[9+look/8,look%8]);
            return Breathe(cells[0,0]);
        }
        if(Running){
            // Allow the first stride to shift the weight onto the leading foot.
            ms=Math.Max(0,ms-Lead*1000-40);
        }
        int i=(int)(ms/step[row]);
        if(!loop && i>=lengths[row]*(row==3||row==7?2:1)){
            Set(0);return GetFrame();
        }
        index=i%lengths[row];
        if(Running)planted=index;

        return Breathe(cells[row,index]);
    }
}
}
