using System;
using System.Diagnostics;
using System.Windows.Media;
using System.Threading.Tasks;
using System.IO;
using System.Globalization;

namespace Lilac {
partial class Pet {
    bool followingDisplay,measuring;
    double lastPulse=-1,nextFrame;
    int drawn,composed;
    TimeSpan lastRender=TimeSpan.MinValue;
    const double interval=1.0/Sprite.MotionHz;

    void StartClock(){
        // Keep the timer only as a watchdog and input fallback.
        timer.Interval=TimeSpan.FromMilliseconds(32);
        timer.Tick+=(s,e)=>{
            if(followingDisplay && TimeNow-lastPulse<.085 && !hidden)return;
            Pulse();
        };
        timer.Start();
    }
    void SyncDisplay(bool active){
        if(active==followingDisplay)return;
        followingDisplay=active;
        if(active){
            nextFrame=0;lastRender=TimeSpan.MinValue;
            CompositionTarget.Rendering+=OnRender;
        }else{
            CompositionTarget.Rendering-=OnRender;
        }
    }
    void OnRender(object sender,EventArgs args){
        var stamp=((RenderingEventArgs)args).RenderingTime;
        if(stamp==lastRender)return;
        lastRender=stamp;
        if(measuring)composed++;
        double now=TimeNow;
        if(now+.002<nextFrame)return;
        nextFrame=(nextFrame==0||now-nextFrame>interval*1.5)?now+interval:nextFrame+interval;
        Pulse();
    }
    void Pulse(){
        if(Quitting||hidden){SyncDisplay(false);return;}
        lastPulse=TimeNow;
        var before=picture.Source;
        int idleBefore=pixel?sprite.IdleUpdates:0;
        Tick();
        if(measuring && (!ReferenceEquals(before,picture.Source)||(pixel&&sprite.IdleUpdates!=idleBefore)))drawn++;
        SyncDisplay(moving || pixel);
    }
    int[] IdleSnapshot(){
        // Capture the actual image control at the normal desktop scale.
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(224,243,96,96,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()){
            dc.DrawRectangle(new VisualBrush(picture),null,new System.Windows.Rect(0,0,224,243));
        }
        bitmap.Render(visual);
        var pixels=new int[224*243];bitmap.CopyPixels(pixels,224*4,0);
        return pixels;
    }
    async Task TestCadence(string path){
        activity=Activity.Calm;Postpone();tip.Hide();
        var measuredSprite=sprite;var elapsedAction=Stopwatch.StartNew();
        sprite.Perform(8);
        await Task.Delay(350);
        drawn=0;composed=0;
        var sw=Stopwatch.StartNew();measuring=true;
        await Task.Delay(2400);
        measuring=false;sw.Stop();
        double seconds=sw.Elapsed.TotalSeconds;
        File.WriteAllText(path+".rate",string.Format(CultureInfo.InvariantCulture,
            "{0:F3}s: {1} display callbacks, {2} animation frames, {3:F2} frames/s",seconds,composed,drawn,drawn/seconds));
        if(drawn<1 || !sprite.Performing)throw new Exception("Animation stopped unexpectedly: row="+sprite.Row+", elapsed="+elapsedAction.Elapsed.TotalSeconds+", same="+ReferenceEquals(sprite,measuredSprite)+", panel busy="+panel.Busy+", talking="+panel.Responding);
        // Isolate idle from transient gestures and the first automatic gust.
        sprite.Dispose();sprite=new Sprite(){AutoWind=false};
        sprite.Set(0);
        await Task.Delay(280);
        if(!followingDisplay)throw new Exception("Compositor stopped while idle");
        drawn=0;composed=0;sw.Restart();measuring=true;
        int[] first=IdleSnapshot();
        await Task.Delay(920);
        int[] second=IdleSnapshot();
        int visible=0;
        for(int i=224*120;i<224*211;i++)if(first[i]!=second[i])visible++;
        if(visible<120 || sprite.WindActive)throw new Exception("No visible still-air motion");
        await Task.Delay(3080);
        measuring=false;sw.Stop();
        seconds=sw.Elapsed.TotalSeconds;
        File.AppendAllText(path+".rate",string.Format(CultureInfo.InvariantCulture,
            "\nIdle {0:F3}s: {1} display callbacks, {2} idle frames, {3:F2} frames/s, {4} changed body pixels in still air",seconds,composed,drawn,drawn/seconds,visible));
        if(drawn<1||sprite.Row!=0)throw new Exception("Idle test interrupted");
        hidden=true;actor.Hide();await Task.Delay(180);
        if(followingDisplay)throw new Exception("Hidden app still rendering");
    }
}
}
