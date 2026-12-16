using System;
using System.Windows;

namespace Lilac {
enum Activity { Stay, Calm, Lively }

sealed class Excursion {
    public readonly Point Start, End;
    public readonly double Seconds, Bend;
    public readonly bool Visit;
    readonly Rect bounds;

    public Excursion(Point from,Point to,Rect range,double speed,double bend,bool visit,bool pixel){
        Start=from;End=to;bounds=range;Bend=bend;Visit=visit;
        Seconds=pixel?Math.Max(.62,(End-Start).Length/speed):4.35;
    }
    // Accelerate briefly at each end while keeping running speed steady in between.
    public Point Position(double seconds){
        double t=Math.Max(0,Math.Min(1,seconds/Seconds));
        const double a=.16;
        double ramp=t<a?t*t/(2*a):t>1-a?1-a-(1-t)*(1-t)/(2*a):t-a/2;
        double f=ramp/(1-a);
        Point p=Start+(End-Start)*f;
        p.Y+=Bend*Math.Sin(Math.PI*f);
        return Roaming.Inside(p,bounds);
    }
}
sealed class Roaming {
    readonly Random rng;
    int previous=-1;
    public Roaming(Random random){rng=random;}
    public static Point Inside(Point p,Rect range){
        return new Point(Math.Max(range.Left,Math.Min(range.Right,p.X)),Math.Max(range.Top,Math.Min(range.Bottom,p.Y)));
    }
    double Between(double min,double max){return min+(max-min)*rng.NextDouble();}
    public double Rest(Activity level,bool burst){
        if(level==Activity.Stay)return Between(22,52);
        if(level==Activity.Calm)return Between(35,65);
        return burst?Between(1.5,3.2):Between(5,11);
    }
    public Excursion Choose(Rect bounds,Point actor,Point mouse,double clearance,Activity level,bool canVisit,bool pixel){
        if(level==Activity.Stay)return null;
        bool lively=level==Activity.Lively;
        double gap=clearance+Between(53,99);
        bool visit=canVisit && rng.Next(100)<(lively?24:12);
        int kind=rng.Next(5);
        if(kind==previous)kind=(kind+1)%5;
        previous=kind;
        Point target=actor;
        double best=-1;
        Point chosen=actor;
        for(int i=0;i<12;i++){
            double side=rng.Next(2)==0?-1:1;
            if(visit){
                // Never aim straight at the mouse or put the toolbar on it.
                target=new Point(mouse.X+side*gap,mouse.Y+Between(-28,72));
            }else{
                double shift=Between(.15,lively?.57:.32)*bounds.Width;
                double x=actor.X+side*shift;
                double y=actor.Y+Between(-.18,.18)*bounds.Height;
                switch(kind){
                    case 0: // Follow a desktop edge.
                        y=bounds.Bottom-Between(0,.08)*bounds.Height;break;
                    case 1: // Visit the opposite side.
                        x=bounds.Left+bounds.Width*(actor.X<bounds.Left+bounds.Width*.5?Between(.69,.99):Between(.01,.31));
                        y=bounds.Top+Between(.5,1)*bounds.Height;break;
                    case 2: // Explore higher up near an edge.
                        x=side<0?bounds.Left+Between(0,.12)*bounds.Width:bounds.Right-Between(0,.12)*bounds.Width;
                        y=bounds.Top+Between(.04,.64)*bounds.Height;break;
                    case 3: // Short dash with a change of height.
                        x=actor.X+side*Between(155,375);
                        y=actor.Y+Between(-.34,.34)*bounds.Height;break;
                    default: // Longer run, mostly along the bottom.
                        y=bounds.Top+Between(.72,1)*bounds.Height;break;
                }
                if(!lively||!pixel){
                    x=actor.X+Math.Max(-440,Math.Min(440,x-actor.X));
                    y=actor.Y+Math.Max(-160,Math.Min(160,y-actor.Y));
                }
                target=new Point(x,y);
            }
            target=Inside(target,bounds);
            double distance=(target-actor).Length;
            double dx=Math.Abs(target.X-actor.X);
            bool safe=Math.Abs(mouse.X-target.X)>clearance+38 || Math.Abs(mouse.Y-target.Y)>245;
            if(!safe)continue;
            if(visit && (target-mouse).Length>gap+85)continue;
            if(distance>best){best=distance;chosen=target;}
            if(distance>=145 && dx>Math.Min(100,distance*.38)){chosen=target;break;}
        }
        if(best<70)return null;
        double speed=lively?Between(235,345):Between(148,215);
        double bend=Between(-1,1)*Math.Min(56,(chosen-actor).Length*.12);
        return new Excursion(actor,chosen,bounds,speed,bend,visit,pixel);
    }
}
}
