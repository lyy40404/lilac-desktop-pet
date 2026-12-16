using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows.Media.Imaging;

namespace Lilac {
partial class Pet {
    static string Marker(string kind){
        return "{\"timestamp\":\"2026-12-16T00:02:11Z\",\"ordinal\":76,\"type\":\"event_msg\",\"payload\":{\"type\":\""+kind+"\"}}\n";
    }
    static void Require(bool ok,string title){if(!ok)throw new Exception("Flow check: "+title);}
    // Sample the dark violet part of the near eye on the rendered cel,
    // independently of the guidance values used for the head mesh.
    static double IrisHeight(BitmapSource frame,double yaw,int[] pixels){
        var input=frame.Format==System.Windows.Media.PixelFormats.Pbgra32?frame:
            new FormatConvertedBitmap(frame,System.Windows.Media.PixelFormats.Pbgra32,null,0);
        input.CopyPixels(pixels,192*4,0);
        int centre=(int)Math.Round(82+51*Math.Abs(yaw));
        int count=0,total=0;
        for(int y=65;y<98;y++)for(int x=centre-9;x<=centre+9;x++){
            int p=pixels[192*y+(yaw>=0?x:191-x)];
            int r=(p>>16)&255,g=(p>>8)&255,b=p&255;
            if((p>>24&255)>180&&g<169&&b-r>15&&r<183){count++;total+=y;}
        }
        Require(count>6,"visible iris at yaw "+yaw);
        return (double)total/count;
    }
    static void CheckTurn(StringBuilder log){
        double t=0,min=200,max=0,step=0;
        int count=0;
        int[] pixels=new int[192*208];
        using(var s=new Sprite{AutoWind=false,PreviewNow=()=>t}){
            for(int side=1;side<=2;side++)for(int leg=0;leg<8;leg++){
                s.DragRun(side==1);
                t+=.088*leg+.012;
                var pose=s.GetFrame() as CroppedBitmap;
                Require(pose!=null&&pose.SourceRect.X==leg*192,"brake foot");
                double before=IrisHeight(pose,s.Yaw(t),pixels);
                double start=t;
                s.Set(0);
                for(int j=0;j<36;j++){
                    t=start+j/120.0;
                    double y=IrisHeight((BitmapSource)s.GetFrame(),s.Yaw(t),pixels);
                    min=Math.Min(min,y);max=Math.Max(max,y);
                    step=Math.Max(step,Math.Abs(before-y));before=y;count++;
                }
                t=start+Sprite.ReturnTime+.001;
                Require(!s.Turning&&s.Row==0&&s.GetFrame()!=null,"end of turn");
            }
            foreach(bool right in new[]{true,false}){
                s.DragRun(right);t+=.37;s.GetFrame();
                s.DragRun(!right);t+=.038;s.GetFrame();
                double yaw=s.Yaw(t);s.Set(0);
                Require(Math.Abs(s.Yaw(t)-yaw)<.0001,"release while turning");
                t+=Sprite.ReturnTime+.003;s.GetFrame();
            }
        }
        log.AppendFormat("Turn: {0} samples, near-eye y={1:F2}..{2:F2}, largest consecutive movement={3:F2} px\n",count,min,max,step);
        Require(min>82&&max<91&&step<3,"iris level: "+log.ToString());
    }
    void CheckDragging(string path){
        panel.Win.Hide();activity=Activity.Stay;Postpone();
        double x=actor.Left,y=actor.Top,t=0;
        sprite.PreviewNow=()=>t;
        sprite.Set(0);
        BeginGrab(new System.Windows.Point());
        MoveGrab(new System.Windows.Vector(2,2));
        Require(!drag&&!sprite.Running&&actor.Left==x,"click slop");
        EndGrab(true);
        Require(panel.Win.IsVisible,"click still opens panel");
        panel.Win.Hide();
        sprite.Set(7,true);
        BeginGrab(new System.Windows.Point());
        MoveGrab(new System.Windows.Vector(4,0));
        var start=sprite.GetFrame() as CroppedBitmap;
        Require(start!=null&&start.SourceRect.X==0&&start.SourceRect.Y==0,"immediate drag stride");
        for(int i=0;i<16;i++){
            t=.01+.088*i;
            MoveGrab(new System.Windows.Vector(5+i,-6));
            var cel=sprite.GetFrame() as CroppedBitmap;
            Require(drag&&!moving&&sprite.Row==1&&cel!=null&&cel.SourceRect.X==192*(i%8),"continuous stride "+i);
        }
        Require(actor.Left==anchorX+20 && actor.Top==anchorY-6,"pointer offset");
        MoveGrab(new System.Windows.Vector(16,34));
        Require(sprite.Row==1,"small wobble");
        MoveGrab(new System.Windows.Vector(13,34));
        Require(sprite.Turning&&sprite.Row==2,"drag pivot starts");
        t+=Sprite.PivotTime*.5;sprite.GetFrame();
        Require(Math.Abs(sprite.Yaw(t))<.01,"front at pivot");
        t+=Sprite.PivotTime*.5+.002;
        var left=sprite.GetFrame() as CroppedBitmap;
        Require(sprite.Row==2&&left!=null&&left.SourceRect.X==192*1&&left.SourceRect.Y==208,"turn without restart");
        MoveGrab(new System.Windows.Vector(13,-12));
        Require(sprite.Row==2,"vertical hold");
        panel.Busy=true;
        Tick();Require(sprite.Row==2,"work cannot steal drag");
        EndGrab(true);
        Tick();
        Require(!drag&&!down&&sprite.Row==0&&!panel.Win.IsVisible&&sprite.Turning&&picture.Source is BitmapSource,"settle after drag");
        t+=Sprite.ReturnTime+.04;returnUntil=0;Tick();
        Require(sprite.AutoTyping,"resume work");
        panel.Busy=false;Tick();
        Require(sprite.Row==0,"finish work");
        BeginGrab(new System.Windows.Point());
        MoveGrab(new System.Windows.Vector(0,9));
        Require(sprite.Row==2,"remember vertical direction");
        EndGrab(false);EndGrab(true);
        Require(!down&&!drag&&!sprite.Running&&!panel.Win.IsVisible,"lost capture cancels click");
        sprite.PreviewNow=null;sprite.Set(0);
        actor.Left=x;actor.Top=y;returnUntil=0;Postpone();
        File.WriteAllText(path+".drag","PASS click, 16 stride samples, pointer offset, jitter, reverse phase, vertical drag, drop, work resume, lost capture cleanup");
    }
    async Task CheckFlow(string path){
        StopMotion();panel.Win.Hide();tip.Hide();bubble.Hide();activity=Activity.Stay;due=TimeNow+150;
        var log=new StringBuilder();
        CheckTurn(log);
        var folder=Directory.CreateDirectory(Path.Combine(Local.Data,Guid.NewGuid().ToString())).FullName;
        string p=Path.Combine(folder,"rollout-a.jsonl"),q=Path.Combine(folder,"rollout-b.jsonl");
        var now=DateTime.UtcNow;
        var seed=Marker("task_started");
        File.WriteAllText(p,seed+new string('x',131076)+"\n");
        using(var state=new CodexActivity(folder,false)){
            state.Sync(now);Require(state.Busy,"started behind large record");
            File.AppendAllText(p,Marker("task_complete").TrimEnd());
            state.Sync(now.AddSeconds(46));Require(state.Busy,"partial end");
            File.AppendAllText(p,"\n");
            state.Sync(now.AddSeconds(92));Require(!state.Busy,"complete");
            File.AppendAllText(p,seed);
            File.WriteAllText(q,seed+Marker("turn_aborted"));
            state.Sync(now.AddSeconds(138));Require(state.Busy,"other turn aborted");
            state.Sync(now.AddMinutes(22));Require(!state.Busy,"stale");
        }
        File.WriteAllText(p,Marker("task_complete"));
        using(var state=new CodexActivity(folder)){
            tasks=state;
            await Task.Delay(800);
            Require(!state.Busy,"inactive startup");
            File.AppendAllText(p,seed);
            await Task.Delay(1300);Require(state.Busy,"watch start");
            Require(working,"watch controls playback");
            Require(sprite.AutoTyping,"typing");
            nextAside=remarkAfter=0;remarks=true;UpdateSpeech(TimeNow);
            Require(workBubble&&bubble.IsVisible,"work bubble");
            
            File.AppendAllText(p,Marker("turn_aborted"));
            await Task.Delay(1300);Require(!state.Busy,"watch cancel");
            Require(sprite.Row==0&&!bubble.IsVisible,"stop keyboard and bubble "+sprite.Row+" "+bubble.IsVisible);
            File.AppendAllText(q,seed);
            await Task.Delay(1300);Require(state.Busy&&sprite.AutoTyping,"watch restart");
            File.AppendAllText(q,Marker("task_complete"));
            await Task.Delay(1300);Require(!state.Busy&&!sprite.AutoTyping&&state.Completed&&sprite.Row==8,"watch complete");tasks=null;
        }
        log.AppendLine("PASS session start, complete, partial, abort, concurrent, stale, file watcher, keyboard & speech");
        double t=0;
        using(var test=new Sprite{PreviewNow=()=>t,AutoWind=false}){
            foreach(int side in new[]{1,2}){
                t=0;test.Set(side);
                for(int j=0;j<8;j++){
                    t=Sprite.Lead+.088*j+.01;
                    var frame=test.GetFrame() as CroppedBitmap;
                    Require(frame!=null && frame.SourceRect.X==192*j && frame.SourceRect.Y==208*(side-1),"side run");
                }
                t=.91;test.GetFrame();Require(test.Row==0,"return");
            }
            t=1.5;test.Look(110,30);
            t=1.64;test.GetFrame();Require(test.Glancing,"glance");
            for(int i=0;i<75;i++){t+=.01;test.Look(-100,90);}
            test.GetFrame();Require(!test.Glancing,"mouse cannot extend glance");
            log.AppendLine("PASS 16 original stride frames and both returns, gaze release");
            foreach(int hz in new[]{30,60,120}){
                foreach(int r in new[]{3,4}){
                    t=0;test.Set(r);
                    for(int j=0;j<hz*2.2;j++){
                        t=j/(double)hz;test.GetFrame();Require(test.Row==r,"wave early end");
                        if(t>.9&&t<1.63)Require(test.Motion.Raise>.97,"greeting shortened");
                        if(t>2.16)Require(test.Motion.Raise<.05,"failed release");
                    }
                    t=2.201;test.GetFrame();Require(test.Row==0,"wave late end");
                }
                log.AppendLine("PASS 2.20 s wave + wink at "+hz+" Hz");
            }
        }
        using(var m=new LiveMotion()){
            double prev=0,peak=0,lag=0,lift=0,wind=0;
            int flights=0;
            for(int j=0;j<150;j++){
                double a=j/60.0;
                m.Draw(a,a,14,-1,-1,1);
                if(m.FlightHeight>0&&prev==0)flights++;
                prev=m.FlightHeight;peak=Math.Max(prev,peak);
                lag=Math.Max(lag,m.Fabric.HemOffset);lift=Math.Min(lift,m.Fabric.HemOffset);
            }
            Require(flights==2&&peak>12&&lag>1&&lift< -1&&Math.Abs(m.Fabric.HemOffset)<.05,"jump and recovery");
            for(int j=0;j<400;j++){
                double a=j/60.0;m.Draw(a+2.5,a,0,-1,a,1);
                wind=Math.Max(wind,m.Fabric.TipShift);
            }
            Require(wind>3,"wind tip");
            log.AppendFormat("Two flights, peak {0:F2}, hem {1:F2}..{2:F2}, additional tip travel {3:F2} px\n",peak,lift,lag,wind);
        }
        foreach(int action in new[]{3,4}){
            var clock=Stopwatch.StartNew();
            sprite.Set(action);
            await Task.Delay(950);
            Require(sprite.Row==action,"short greeting");
            while(sprite.Row==action&&clock.Elapsed.TotalSeconds<2.8)await Task.Delay(10);
            Require(sprite.Row==0&&clock.Elapsed.TotalSeconds>=2.19&&clock.Elapsed.TotalSeconds<2.55,"WPF duration");
            log.AppendLine("WPF action "+action+" = "+clock.Elapsed.TotalSeconds+" s");
        }
        File.WriteAllText(path+".flow",log.ToString());
    }
}
}
