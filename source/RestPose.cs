using System;
namespace Lilac {
sealed partial class IdleMotion {
    // In atlas coordinates. The ears, face, boots and hem at ground level
    // stay fixed. Only the front-facing idle pose uses these pivots.
    readonly uint[] relaxed=new uint[Width*Height];
    readonly double[] reach=new double[Width],arm=new double[Width];
    readonly Random blinkRng=new Random();
    double lastTick=-1,restAmount,blinkAt=2.25,blinkDuration=.211;
    bool secondBlink;
    double Blink(double t,bool front){
        if(!front){
            blinkAt=Math.Max(blinkAt,t+.65);
            secondBlink=false;
            return 0;
        }
        double age=t-blinkAt;
        if(age<0)return 0;
        if(age>=blinkDuration){
            secondBlink=!secondBlink && age<.35 && blinkRng.Next(8)==0;
            blinkAt=t+(secondBlink?.125+.08*blinkRng.NextDouble():3.15+4.05*blinkRng.NextDouble());
            blinkDuration=secondBlink?.172:.19+.054*blinkRng.NextDouble();
            return 0;
        }
        // Quick close, short contact, slower reopening.
        double u=age/blinkDuration;
        return Ease(u/.35)*Ease((1-u)/.52);
    }
    static uint Weight(double x){return (uint)(256*Math.Max(0,Math.Min(1,x))+.5);}
    // The fringe overlaps the two eyes differently. Follow its outline
    // column by column rather than filling an opaque rectangular patch.
    static readonly int[][] brow={
        new[]{85,84,83,82,82,82,81,81,81,81,81,81,81,82,82,83,84,86},
        new[]{83,82,82,81,81,80,80,80,80,80,80,80,80,80,81,81,82,83}
    };
    void Eyelid(int eye,double amount){
        int start=eye==0?71:102;
        for(int i=start*S;i<(start+18)*S;i++){
            double x=(i+.5)/S-start,u=(x-9)/9;
            double top=brow[eye][(int)x],bottom=95-eye-2.3*u*u;
            double open=83.25-eye+2.2*u*u,closed=91.7-eye-1.7*u*u;
            double line=open+(closed-open)*amount;
            double width=(1.23-.42*amount)*(1-.46*u*u);
            for(int j=(int)top*S;j<96*S;j++){
                double y=(j+.5)/S;
                double cover=Ease((line+1.5-y)/1.2);
                double fade=Ease((amount-.68)/.26);
                double mask=Ease((y-top+.25)/.95)*Ease((bottom+.6-y)/1.25);
                mask*=Ease((1.01-Math.Abs(u))*11)*Ease(amount/.19);
                if(mask<=0)continue;
                int k=j*Width+i;
                uint skin=Mix(0xFFF3DDD8,0xFFFFF1EB,Weight((y-top)/6));
                uint lid=Mix(relaxed[k],skin,Weight(Math.Max(cover,fade)));
                double stroke=Ease((width+.49-Math.Abs(y-line))/.92);
                lid=Mix(lid,0xFF38283D,Weight(stroke));
                relaxed[k]=Mix(relaxed[k],lid,Weight(mask));
            }
        }
    }
    uint FromLive(double x,double y){
        int i=(int)x,j=(int)y,k=j*Width+i;
        uint f=(uint)((x-i)*256+.5);
        return Mix(Mix(live[k],live[k+1],f),Mix(live[k+Width],live[k+Width+1],f),
            (uint)((y-j)*256+.5));
    }
    uint[] Relax(double t,bool idle){
        double dt=lastTick<0?1:Math.Max(0,t-lastTick);
        lastTick=t;
        restAmount=idle?Math.Min(1,restAmount+dt/.31):Math.Max(0,restAmount-dt/.105);
        double blink=Blink(t,idle && restAmount>=.999);
        if(restAmount==0)return live;
        double gain=Ease(restAmount)*S;
        Array.Copy(live,relaxed,live.Length);

        // The forelock springs from a fixed root. Oscillations are independent
        // of the breeze and of the much slower shifting of the shoulders.
        double sway=2.8*Math.Sin(TAU*t/3.04+.48*Math.Sin(t*.97))+.83*Math.Sin(t*4.18);
        double bob=.76*Math.Sin(t*2.46+.5)+.38*Math.Cos(t*4.21);
        for(int j=13*S;j<38*S;j++){
            double tip=Ease((37-j/(double)S)/16);
            for(int i=77*S;i<120*S;i++){
                double w=curl[i]*tip*gain;
                relaxed[j*Width+i]=FromLive(i-w*sway,j+w*bob);
            }
        }

        // Flex each wing about the shoulder. The tips follow with a small
        // delay and open a little farther during an occasional stretch.
        double stretch=Ease((Math.Sin(t*.54-.35)-.57)/.43);
        double cycle=TAU*t/3.83+.52*Math.Sin(t*.71);
        double lift=2.35*Math.Sin(cycle)+.54*Math.Sin(t*2.92)+2.15*stretch;
        double spread=1.2*Math.Sin(cycle-.4)+1.45*stretch;
        double wrist=1.12*Breath(t-.34)+.43*Math.Sin(t*1.75);
        double bias=.38*Math.Sin(cycle+.3);
        for(int j=99*S;j<151*S;j++){
            double y=j/(double)S;
            double wing=Band(y,99,120,130,150)*gain;
            double hand=Band(y,113,132,142,151)*gain;
            for(int i=25*S;i<167*S;i++){
                if(i>=83*S && i<109*S)continue;
                double w=wing*reach[i],a=hand*arm[i],sign=i<96*S?-1:1;
                double horizontal=sign*(spread*w+.26*wrist*a);
                double vertical=w*(lift+sign*bias)+a*wrist;
                relaxed[j*Width+i]=FromLive(i-horizontal,j+vertical);
            }
        }

        // Swing the tail out from behind the skirt. Bend increases towards
        // the tip, which follows the base a little later and curls down.
        for(int j=150*S;j<181*S;j++){
            double y=j/(double)S;
            double tip=Ease((179-y)/26);
            double phase=TAU*(t-.23*tip)/3.32+.44*Math.Sin(t*1.17);
            double swing=.5+.5*Math.Sin(phase);
            double flick=Ease((Math.Sin(t*.86+.31)-.68)/.32);
            double dx=gain*tip*(.35+7.5*swing+2.7*flick);
            double drop=gain*tip*(3.6*swing+1.8*flick);
            for(int i=24*S;i<59*S;i++){
                double outer=Ease((58-i/(double)S)/17);
                double sy=j-drop*outer;
                // The one-pixel gap above the tail separates it from the hair.
                relaxed[j*Width+i]=FromLive(i+dx*outer,Math.Max(150*S,sy));
            }
        }
        if(blink>0){Eyelid(0,blink);Eyelid(1,blink);}
        return relaxed;
    }
}
}
