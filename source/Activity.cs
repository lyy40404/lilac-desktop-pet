using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Diagnostics;
using System.Threading.Tasks;
using Forms=System.Windows.Forms;

namespace Lilac {
partial class Pet {
    Activity activity=Activity.Calm;
    Roaming brain;
    readonly System.Collections.Generic.List<int> pool=new System.Collections.Generic.List<int>();
    int previousTrick=-1;
    void PickTrick(){
        if(pool.Count==0)for(int i=0;i<Tricks.Titles.Length;i++)pool.Add(i);
        int slot=random.Next(pool.Count);
        if(pool.Count>1 && pool[slot]==previousTrick)slot=(slot+1)%pool.Count;
        previousTrick=pool[slot];pool.RemoveAt(slot);sprite.Perform(previousTrick);
    }
    void TrickMenu(ContextMenu menu){
        var actions=Item(menu,"小动作",null);
        Item(actions,"随机来一个",()=>{Postpone();PickTrick();});
        for(int j=0;j<Tricks.Titles.Length;j++){
            if(j%4==0)actions.Items.Add(new Separator());
            int id=j;Item(actions,Tricks.Titles[id],()=>{Postpone();sprite.Perform(id);});
        }
    }
    Excursion trip;
    double settleAt=-1;
    bool greetOnArrival;
    readonly Stopwatch elapsed=Stopwatch.StartNew();
    double due,depart,visitAfter=15,greetAfter=12,remarkAfter=30,pointerAt=-30;
    bool codexWorking;
    bool menuOpen,burst,forceTrip=true,remarks=true,working;
    Point lastPointer=new Point(-9000,-9000);
    double TimeNow {get{return elapsed.Elapsed.TotalSeconds;}}
    Point Center {get{return new Point(actor.Left+actor.Width*.5,actor.Top+imageHeight*.5);}}
    Rect TravelBounds {
        get {
            double margin=clearance+4;
            return new Rect(area.Left+margin,area.Top+imageHeight*.5,Math.Max(0,area.Width-2*margin),Math.Max(0,area.Height-actor.Height));
        }
    }
    void ChangeActivity(Activity mode){
        activity=mode;Postpone();forceTrip=mode!=Activity.Stay;
        if(mode==Activity.Lively)due=TimeNow+2;
        Save();
        Say(mode==Activity.Stay?"我就在这儿陪你。":mode==Activity.Calm?"我慢慢逛一圈。":"出发，去巡逻！");
        hideAt=DateTime.Now.AddSeconds(1.75);
    }
    void ActivityMenu(ContextMenu menu){
        var item=Item(menu,"活动程度",null);
        Item(item,"活泼乱跑",()=>ChangeActivity(Activity.Lively)).IsChecked=activity==Activity.Lively;
        Item(item,"悠闲散步",()=>ChangeActivity(Activity.Calm)).IsChecked=activity==Activity.Calm;
        Item(item,"原地陪伴",()=>ChangeActivity(Activity.Stay)).IsChecked=activity==Activity.Stay;
        SpeechMenu(menu);
        menuOpen=true;
        menu.Closed+=(s,e)=>{menuOpen=false;due=Math.Max(TimeNow+1.2,due);};
    }
    void StopMotion(){
        if(moving && pixel && (sprite.Row==1||sprite.Row==2))sprite.Set(0);
        moving=false;trip=null;settleAt=-1;
    }
    void Postpone(){
        StopMotion();burst=false;
        due=TimeNow+(activity==Activity.Calm?brain.Rest(activity,false):activity==Activity.Lively?random.Next(7,13):random.Next(18,32));
    }
    void PointAt(Point target){
        if(pixel)sprite.Look(target.X-Center.X,target.Y-Center.Y+imageHeight*(sprite.IsLive?17.0/208:.13));
    }
    void Wave(bool visit){
        greetAfter=TimeNow+(activity==Activity.Calm?random.Next(75,135):random.Next(18,34));
        if(pixel){
            if(random.Next(3)==0)sprite.Perform(7);
            else sprite.Set(random.Next(2)==0?3:4);
        }
        else player.Play("heart-wink");
        Talk(TimeNow,false,visit?"visit":"cursor");
    }
    void React(Point pointer,bool changed,double now){
        if(moving||!pixel||sprite.Row!=0)return;
        double distance=(pointer-Center).Length;
        if(!changed)return;
        if(picture.IsMouseOver || (distance<imageHeight*1.2 && !tools.IsMouseOver))PointAt(pointer);
        if(distance<imageHeight*.37 && now>greetAfter && picture.IsMouseOver && !tip.IsVisible){
            Wave(false);due=Math.Max(due,now+3);
        }
    }
    void StartTrip(Excursion target,double now){
        if(target==null){due=now+1.5;return;}
        trip=target;moving=true;forceTrip=false;
        depart=now+(pixel?Sprite.Lead:1.05);
        if(trip.Visit)visitAfter=now+(activity==Activity.Calm?random.Next(180,301):random.Next(35,67));
        if(pixel)sprite.Set(trip.End.X>trip.Start.X?1:2,true);
        else player.Play("wing-hop");
    }
    void Arrive(Point pointer,double now){
        bool nearby=trip.Visit&&(pointer-Center).Length<clearance+180;
        StopMotion();
        burst=!burst && !nearby && pixel && activity==Activity.Lively && random.Next(100)<30;
        due=now+brain.Rest(activity,burst);
        if(pixel){settleAt=now+Sprite.Settle;greetOnArrival=nearby;}
        else if(nearby)Wave(true);
    }
    void AfterStop(Point pointer){
        if(greetOnArrival)Wave(true);
        else if(pixel){
            int pick=random.Next(6);
            if(pick<=1)PickTrick();
            else if(pick==2)sprite.Look(Center.X<area.Left+area.Width/2?120:-120,-45);
            else if(pick==3)PointAt(pointer);
        }
    }
    void Wander(double now,Point pointer,bool changed){
        if(panel.Win.IsVisible||down||menuOpen||panel.Busy||panel.Responding||tip.IsVisible){
            StopMotion();due=Math.Max(due,now+(activity==Activity.Calm?35:1.6));return;
        }
        if(bubble.IsVisible)return;
        if(moving){
            if(!pixel&&player.Now!="wing-hop"){
                if(now>depart+3)Postpone();
                return;
            }
            if(now<depart)return;
            if((changed && picture.IsMouseOver)||tools.IsMouseOver){
                StopMotion();due=now+(activity==Activity.Calm?brain.Rest(activity,false):4);
                if(pixel)PointAt(pointer);
                return;
            }
            double t=now-depart;
            var p=trip.Position(t);
            actor.Left=p.X-actor.Width/2;actor.Top=p.Y-imageHeight/2;
            if(t>=trip.Seconds)Arrive(pointer,now);
            return;
        }
        if(settleAt>=0){
            if(now<settleAt)return;
            settleAt=-1;
            if(pixel && sprite.Row==0 && !tools.IsMouseOver)AfterStop(pointer);
            return;
        }
        React(pointer,changed,now);
        if(tools.IsMouseOver || (picture.IsMouseOver && now-pointerAt<1.3)){
            due=Math.Max(due,now+1.5);return;
        }
        if(now<due || (pixel?sprite.Row!=0:!player.Ready||player.Now!="idle"))return;
        if(activity!=Activity.Stay && (forceTrip||burst||random.Next(100)<(activity==Activity.Lively?83:70))){
            bool allowVisit=area.Contains(pointer)&&now>visitAfter&&now-pointerAt<14;
            var target=brain.Choose(TravelBounds,Center,pointer,clearance,activity,allowVisit,pixel);
            if(target==null && allowVisit)target=brain.Choose(TravelBounds,Center,pointer,clearance,activity,false,pixel);
            StartTrip(target,now);
        }else{
            if(pixel)PickTrick();
            else player.Play(Local.Clips[random.Next(1,7)]);
            due=now+brain.Rest(activity,false);
        }
    }
    async Task TestActivity(){
        var sample=new Roaming(new Random(83));
        var played=new System.Collections.Generic.HashSet<int>();
        for(int i=0;i<Tricks.Titles.Length;i++){
            PickTrick();
            if(!sprite.Performing || sprite.GetFrame()==null || !played.Add(sprite.Row))throw new Exception("Trick selection");
        }
        sprite.Set(0);
        var pace=new Roaming(new Random(19));
        for(int i=0;i<10000;i++){
            double delay=pace.Rest(Activity.Calm,i%2==0);
            if(delay<35||delay>65)throw new Exception("Calm delay out of bounds");
        }
        int visits=0,vertical=0,reversals=0,trips=0;
        foreach(Rect world in new[]{new Rect(92,122,1510,755),new Rect(-1210,-330,1040,400),new Rect(72,110,472,605)}){
            Point pos=new Point(world.Left+50,world.Bottom);
            Point mouse=new Point(world.Left+world.Width/2,world.Top+world.Height/2);
            if(sample.Choose(world,pos,mouse,93,Activity.Stay,true,true)!=null)throw new Exception("Stationary mode moved");
            int lastSide=0;
            for(int i=0;i<850;i++){
                var r=sample.Choose(world,pos,mouse,93,i%4==0?Activity.Calm:Activity.Lively,true,i%7!=0);
                if(r==null)continue;
                if(r.Visit)visits++;
                if(Math.Abs(r.End.Y-pos.Y)>90)vertical++;
                if((r.End-r.Position(r.Seconds)).Length>.0001)throw new Exception("Destination missed");
                for(int j=0;j<=50;j++){
                    if(!world.Contains(r.Position(j*r.Seconds/50)))throw new Exception("Out of bounds");
                }
                int side=Math.Sign(r.End.X-pos.X);
                if(side*lastSide<0)reversals++;
                if(Math.Abs(r.End.X-mouse.X)<=131 && Math.Abs(r.End.Y-mouse.Y)<=245)throw new Exception("Cursor covered");
                lastSide=side;pos=r.End;trips++;
            }
        }
        if(trips<1850||visits<120||vertical<300||reversals<500)throw new Exception("Too few routes: "+trips+" visits "+visits+" vertical "+vertical+" reversals "+reversals);
        System.IO.File.WriteAllText(System.IO.Path.Combine(Local.Data,"movement-check.txt"),"routes "+trips+" visits "+visits+" vertical "+vertical+" reversals "+reversals);
        panel.Win.Hide();StopMotion();sprite.Set(0);tip.Hide();
        activity=Activity.Lively;due=0;forceTrip=true;
        Point initial=Center;
        Wander(TimeNow,new Point(-3000,-3000),false);
        if(!moving || (sprite.Row!=1 && sprite.Row!=2))throw new Exception("Run did not start");
        await Task.Delay(490);
        if((initial-Center).Length<8)throw new Exception("No visible progress");
        ShowPanel("auto");
        Point paused=Center;
        await Task.Delay(230);
        if(moving || (Center-paused).Length>1)throw new Exception("Failed to stop for panel");
        panel.Win.Hide();
        foreach(Activity state in new[]{Activity.Calm,Activity.Stay,Activity.Lively}){
            ChangeActivity(state);
            if(System.IO.File.ReadAllLines(prefs)[5]!=state.ToString())throw new Exception("Not saved");
        }
        activity=Activity.Stay;tip.Hide();sprite.Set(0);due=0;
        Wander(TimeNow,new Point(-3000,-3000),false);
        if(moving)throw new Exception("Stay failed");
    }
    void Tick(){
        if(hidden||Quitting)return;
        if(tip.IsVisible && DateTime.Now>hideAt)tip.Hide();
        var raw=Forms.Cursor.Position;
        var pointer=PresentationSource.FromVisual(actor).CompositionTarget.TransformFromDevice.Transform(new Point(raw.X,raw.Y));
        bool changed=(pointer-lastPointer).LengthSquared>4;
        double now=TimeNow;
        if(changed){lastPointer=pointer;pointerAt=now;}
        bool codex=tasks!=null&&tasks.Busy;
        bool typing=panel.Busy||panel.Responding||codex||ExternalBusy(now);
        bool celebrate=codexWorking&&!codex&&!typing&&tasks!=null&&tasks.Completed;
        codexWorking=codex;
        if(pixel&&drag)sprite.DragRun(dragRight);
        else if(now>=returnUntil){
            SyncWork(typing,now);
            if(celebrate&&!down&&!menuOpen)Play("heart-wink");
            if(!typing)Wander(now,pointer,changed);
        }
        UpdateSpeech(now);
        if(pixel){
            sprite.Talking=bubble.IsVisible;
            var frame=sprite.GetFrame();if(!ReferenceEquals(frame,picture.Source))picture.Source=frame;
        }else player.Tick();
    }
}
}
