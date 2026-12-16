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
    async Task CheckFlow(string path){
        StopMotion();panel.Win.Hide();tip.Hide();bubble.Hide();activity=Activity.Stay;due=TimeNow+150;
        var log=new StringBuilder();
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
            await Task.Delay(1300);Require(!state.Busy&&!sprite.AutoTyping,"watch complete");tasks=null;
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
