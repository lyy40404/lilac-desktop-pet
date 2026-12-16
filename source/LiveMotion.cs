using System;
using System.Windows;
using System.Windows.Media;
namespace Lilac {
// Independently damp each joint. New targets keep the previous velocity.
sealed class LiveMotion : IDisposable {
    readonly Cubism model;
    readonly bool hd;
    readonly Random rng=new Random();
    readonly DrawingImage picture;
    readonly MatrixTransform body=new MatrixTransform();
    readonly double[] pos=new double[32],speed=new double[32];
    double last=-1,dt,blinkAt=2.24,span=.21;
    bool doubled;
    const double Tau=2*Math.PI;
    public int Frames {get;private set;}
    public bool Talking;
    internal double Raise {get{return pos[23];}}
    internal double FlightHeight {get;private set;}
    internal SecondaryMotion Fabric {get{return model.Flex;}}
    readonly DrawingGroup fingers=new DrawingGroup();
    static DrawingGroup FingerPose(){
        var hand=new DrawingGroup();
        var skin=new SolidColorBrush(Color.FromRgb(255,235,224));
        var ink=new Pen(new SolidColorBrush(Color.FromRgb(142,118,140)),.69);
        var fold=new Pen(new SolidColorBrush(Color.FromRgb(222,177,166)),.63);
        using(var dc=hand.Open()){
            // Index curves over the opening, thumb closes the lower point.
            dc.DrawGeometry(skin,ink,Geometry.Parse("M85.5,117 Q84,113 85,109 C87,104 92,102 96,106 Q97,108 95,108 C91,105 88,108 89,111 L96,116.1 Q96.8,118 95,118.5 L90,116 89,119Z"));
            dc.DrawGeometry(null,fold,Geometry.Parse("M85.4,111 L88,112 M85.6,113 L88,114 M86.5,115 L88,115.7"));
        }
        hand.Freeze();return hand;
    }
    public LiveMotion(bool hd=false){
        this.hd=hd;
        model=new Cubism(hd);
        var stage=new DrawingGroup();
        stage.ClipGeometry=new RectangleGeometry(new Rect(0,0,192,208));
        stage.Children.Add(new GeometryDrawing(Brushes.Transparent,null,stage.ClipGeometry));
        var layer=new DrawingGroup{Transform=body};
        layer.Children.Add(new ImageDrawing(model.Update(),new Rect(0,0,192,208)));
        if(!hd){
            var half=FingerPose();
            fingers.Children.Add(half);
            var mirror=new DrawingGroup{Transform=new ScaleTransform(-1,1,96,0)};
            mirror.Children.Add(half);fingers.Children.Add(mirror);
            fingers.Opacity=0;layer.Children.Add(fingers);
        }
        stage.Children.Add(layer);picture=new DrawingImage(stage);
    }
    internal void ResumeStanding(){
        // The live joints were not sampled while the side cels were shown.
        // Discard old velocities so an interrupted seated pose cannot flash.
        last=-1;Array.Clear(speed,0,speed.Length);
    }
    public void Dispose(){model.Dispose();}
    static double Ease(double x){x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);}
    static double Hold(double t,double from,double rise,double until,double fall){
        return Ease((t-from)/rise)*Ease((until-t)/fall);
    }
    static double Flight(double t,double takeoff,double duration){
        double f=(t-takeoff)/duration;
        return f<=0||f>=1?0:4*f*(1-f);
    }
    double Follow(int i,double target,double rate){
        if(last<0){pos[i]=target;return target;}
        double d=pos[i]-target,c=speed[i]+rate*d,e=Math.Exp(-rate*dt);
        pos[i]=target+(d+c*dt)*e;speed[i]=(speed[i]-rate*c*dt)*e;
        return pos[i];
    }
    double Blink(double t){
        double u=(t-blinkAt)/span;
        if(u<0)return 1;
        if(u>=1){
            doubled=!doubled && u<2 && rng.Next(8)==0;
            blinkAt=t+(doubled?.16:3.15+4.05*rng.NextDouble());
            span=doubled?.17:.196+.048*rng.NextDouble();return 1;
        }
        return 1-Ease(u/.36)*Ease((1-u)/.52);
    }
    public ImageSource Draw(double t,double a,int row,int look,double wind,int direction,double gazeX=0,double gazeY=0){
        dt=last<0?0:Math.Min(.085,Math.Max(0,t-last));
        double x=0,y=0,tilt=0,mouth=0,shut=0,wink=0;
        double salute=0,fan=0,smile=0;
        double air=0,bend=0,shift=0,heart=0,grip=0,pressL=0,pressR=0;
        double left=0,right=0,wing=0,laptop=0,step=0,bounce=0,lean=0;
        double foreLeft=0,foreRight=0,wristLeft=0,wristRight=0;
        double breath=IdleMotion.Breath(t),beat=Math.Sin(a*Tau*2.65),pulse=.5-.5*Math.Cos(Tau*a);
        if(row==0 && look>=0){
            x=gazeX;y=gazeY;tilt=-x*11-y*4;
        }
        if(!hd && row==0){
            // Slow changes of balance around the ankles, independent of breathing.
            lean=.43*Math.Sin(.76*t)+.18*Math.Sin(1.51*t+.23);
            foreLeft=.028*Math.Sin(1.3*t-.3);
            foreRight=.031*Math.Sin(1.3*t+.5);
        }
        if(row==1||row==2){
            double sign=row==1?1:-1;
            double f=Tau*Math.Max(0,a-Sprite.Lead)/.53,run=Ease((a-.095)/.17);
            step=run*Math.Sin(f)*sign;
            lean=sign*run*3.4;
            bounce=run*3.5*(.5-.5*Math.Cos(f*2));
            x=sign;y=.13;tilt=sign*4;
            left=.09-.27*step;right=.09+.27*step;
            foreLeft=.22*step;foreRight=-.22*step;
            wristLeft=-.15*step;wristRight=.15*step;
            wing=.31+.22*Math.Sin(f*2-.8);
            if(!hd){lean+=.85*step;bounce*=.82;tilt+=2.3*Math.Sin(f-.4)*run;}
        }
        int trick=row-11;
        if(!hd && (row==3||row==4)){
            // Animate from the same front-facing base. Anticipation, overshoot,
            // the held cel and the release have separate timing curves.
            double u=a;
            double notice=Hold(u,0,.13,.64,.25);
            double prep=Hold(u,.17,.18,.54,.19);
            double raise=Hold(u,.32,.40,2.08,.43);
            double beatTime=u-.69;
            double flutter=Hold(u,.65,.13,1.71,.16);
            double settle=Hold(u,1.82,.17,2.14,.15);
            x=-.38*notice;y=.19*notice;
            bounce=-1.85*prep+1.55*Hold(u,.37,.22,.89,.30)-.56*settle;
            lean=-.9*prep+1.25*raise-.48*settle;
            tilt=-4.5*notice+8.2*raise+1.6*flutter*Math.Sin(beatTime*11);
            salute=raise;
            fan=flutter*(.76*Math.Sin(beatTime*5*Math.PI)+.12*Math.Sin(beatTime*10*Math.PI-.6));
            smile=Hold(u,.51,.18,1.87,.23);
            shut=Hold(u,.58,.12,1.75,.17);
            if(row==4){wink=shut;shut=0;}
            left=-.12*prep;right=-.08*prep;
            wing=.32*raise+.18*fan;
        }else if(row==3||row==4){
            double envelope=Hold(a,.12,.4,2.12,.45);
            left=(.52+.065*Math.Sin(a*10))*envelope;
            foreLeft=(.65+.32*Math.Sin(a*15+.6))*envelope;
            wristLeft=.18*Math.Sin(a*15+1.9);
            tilt=9*envelope;mouth=(.35+.27*pulse)*envelope;
            if(row==4)wink=Ease((a-.12)/.1)*Ease((.56-a)/.13);
        }
        if(row==5){y=-Ease(a/.38);shut=Ease(a/.46);tilt=8;left=right=-.52;lean=1.4;}
        if(row==6){tilt=19*Math.Sin(4.3*a);x=-tilt/40;y=.45;}
        if(trick==0){x=Math.Cos(1.36*a);y=.46-.45*Math.Sin(a*3.1);tilt=-9*x;if(a>3.9)left=.57;}
        if(trick==1){shut=Ease((a-.6)/1.35)*Ease((5.32-a)/.63);y=-shut;tilt=shut*(12+3*pulse);left=right=-shut*.4;}
        if(row==7 || (trick==2 && a<3.3)){
            laptop=1;y=-.92;tilt=1.4*beat;left=-.72-.17*beat;right=-.72+.17*beat;
            if(hd){
                left=-.80-.06*beat;right=.14+.023*beat;
                foreLeft=-.73+.12*beat;foreRight=-.98+.02*beat;
                wristLeft=-.56+.28*beat;wristRight=-.53-.26*beat;
            }else{
                x=-.39+.08*Math.Sin(2.3*a);
                y=-.65+.09*Math.Sin(3.1*a);
                tilt=-3+.6*beat;
                // Alternate key presses in short clusters, with a small reading pause.
                double typing=1-Hold(a%4.7,3.61,.18,4.69,.25);
                double phase=Tau*(2.25*a+.084*Math.Sin(a*5.4));
                pressL=typing*Math.Pow(.5+.5*Math.Sin(phase),2);
                pressR=typing*Math.Pow(.5-.5*Math.Sin(phase+.37),2);
                left=-.87+.28*pressL;right=-.87+.28*pressR;
                bounce=-1.05+.16*beat*typing;
                tilt=-2.8+.5*typing*beat+1.4*(1-typing);
            }
        }
        if(row==8 || (trick==2 && a>=3.3)||trick==11){
            left=right=.55+.09*beat;mouth=.68;wing=.33+.21*beat;tilt=5*beat;
            foreLeft=foreRight=.22+.12*beat;wristLeft=wristRight=.12*beat;
            if(row==8)bounce=4*pulse;
            if(!hd){
                double lift=Hold(a,0,.23,.91,.23);
                if(row==8){
                    bounce=-1.6*Hold(a,0,.11,.24,.12)+4.5*Hold(a,.13,.16,.49,.20)-.87*Hold(a,.41,.1,.67,.13);
                    salute=-Hold(a,.015,.18,.78,.24);
                    left=right=.11*lift;
                    wristLeft=wristRight=.27*Math.Sin(13*a-.48)*lift;
                    shut=Hold(a,.13,.08,.46,.10);
                    tilt=-10*lift;
                }
                smile=row==8?lift:.81;mouth=0;
            }
        }
        if(trick==3){
            // Feet compress before take-off and absorb each impact. The second
            // jump follows through the landing instead of restarting the pose.
            double first=Flight(a,.38,.54),second=Flight(a,1.105,.43);
            double prep=Hold(a,.05,.20,.38,.13),land=Hold(a,.92,.074,1.105,.111);
            double stop=Hold(a,1.535,.09,1.92,.295);
            bend=.83*prep+land+.72*stop;
            air=12.8*first+8.7*second;
            shift=2.5*first-1.7*second;
            step=.74*first-.66*second;
            double reach=Hold(a,.245,.305,.997,.27),again=Hold(a,.97,.227,1.64,.255);
            double sweep=reach+.86*again;
            double curl=Hold(a,.39,.235,1.08,.21)+Hold(a,1.12,.16,1.72,.24);
            left=.48*reach+.29*again-.19*bend;
            right=.29*reach+.51*again-.13*bend;
            foreLeft=.84*curl-.24*bend;foreRight=.96*curl-.19*bend;
            wristLeft=.68*curl-.35*sweep-.32*land;wristRight=.71*curl-.31*sweep-.38*stop;
            grip=.79*bend-.63*curl;
            tilt=-7*reach+8*again+3.6*stop;
            lean=-.84*reach+.7*again;
            wing=.52*curl-.28*bend;
            smile=Hold(a,.26,.23,2.06,.42);
            shut=Hold(a,.355,.11,.885,.15)+Hold(a,1.12,.10,1.78,.17);
            if(hd)mouth=.64*smile;
        }
        if(trick==4){tilt=16*Math.Sin(a*3.68);mouth=.4+.33*beat;shut=.83*pulse;left=.29+.14*beat;right=.29-.14*beat;}
        if(trick==5){x=a<1.29?1:a<2.84?-1:.24;tilt=13*x;y=.3;}
        if(trick==6){x=Math.Max(-1,Math.Min(1,(a-1.65)/1.43));y=.94*Math.Sin(a*1.01);if(a>3.02)right=.52;}
        if(trick==7){tilt=-12;left=right=a<1.05?(hd?-.88:0):.35;if(!hd){salute=-Hold(a,0,.26,1.19,.29);smile=Hold(a,.92,.19,2.19,.4);}mouth=.37;wink=Ease((a-1.05)/.12)*Ease((1.69-a)/.18);}
        if(trick==7&&!hd){
            double close=Hold(a,.15,.56,2.85,.53);
            salute=-close;
            heart=Hold(a,.70,.20,2.37,.23);
            tilt=-8*close+3*Math.Sin(3*a)*heart;
            wink=Hold(a,1.05,.10,1.62,.18);
            smile=Hold(a,.55,.29,2.64,.42);
            mouth=0;left=right=0;
            bounce=1.08*Hold(a,.64,.31,2.45,.47);
        }
        if(trick==8){x=.33*Math.Sin(2*a);y=.78;left=.39;right=.3+.13*Math.Sin(4*a);tilt=6*x;}
        if(trick==9){x=Math.Sin(1.82*a);y=.6-.62*Math.Cos(2.74*a);tilt=9*x;}
        if(trick==10){tilt=a<1.65?16:-6;x=a<1.65?-.6:.72;y=.64;left=a>1.66?.74:-.48;mouth=a>1.66?.72:0;}
        double gust=wind<0||wind>=IdleMotion.WindLength?0:Ease(wind/1.38)*Ease((6.42-wind)/1.62)*(.74+.21*Math.Sin(3.12*wind));
        double talk=Talking?.19+.53*Math.Pow(Math.Sin(10.9*t+.66*Math.Sin(7*t)),2):0;
        double eye=Blink(t)*(1-Follow(0,shut,hd?22:34)),gx=Follow(1,x,19),gy=Follow(2,y,19);
        model.Set("ParamAngleX",gx*26+1.32*Math.Sin(t*.87));
        model.Set("ParamAngleY",gy*23+1.2*Math.Sin(t*1.25-.42));
        model.Set("ParamAngleZ",Follow(3,tilt,18)+1.82*Math.Sin(t*.91+.4*Math.Sin(.52*t)));
        model.Set("ParamEyeLOpen",eye);
        model.Set("ParamEyeROpen",eye*(1-Follow(6,wink,38)));
        model.Set("ParamMouthOpenY",Follow(8,Math.Max(talk,mouth)*(1-smile),37));
        if(!hd){
            model.Set("ParamSalute",Follow(23,salute,48));
            model.Set("ParamFan",Follow(24,fan,62));
            model.Set("ParamSmile",Follow(25,smile,42));
        }
        model.Set("ParamGazeX",Follow(21,x,33));
        model.Set("ParamGazeY",Follow(22,y,33));
        model.Set("ParamBreath",breath);
        model.Set("ParamHairSwing",Follow(9,.2*Math.Sin(t*2.3)+.077*Math.Sin(t*3.94)+.7*direction*gust-.10*lean-.2*gx,14));
        model.Set("ParamWing",Follow(10,wing,32)+.23*Math.Sin(t*1.64)+.12*breath+.13*gust);
        double tail=.59*Math.Sin(t*1.78+.33*Math.Sin(.97*t))+.19*Math.Sin(3.4*t)-.24*gust;
        model.Set("ParamTail",tail*(hd?1:.72));
        FlightHeight=air;
        double rise=Follow(16,bounce,45)+air;
        if(!hd){
            fingers.Opacity=Ease((heart-.22)/.23);
            model.Flex.Tick(t,dt,direction*gust,step,lean/3.4,gx,salute,tail,wing,
                .57*rise-1.8*bend,heart,grip,pressL,pressR);
        }
        if(trick!=3&&row!=3&&row!=4&&row!=7&&!(trick==2&&a<3.3)){
            // Delayed elbow and wrist response to a change in shoulder angle.
            foreLeft+=.31*(Follow(26,left,13)-left);
            foreRight+=.31*(Follow(27,right,13)-right);
            wristLeft+=.48*(Follow(28,foreLeft+left,11)-foreLeft-left);
            wristRight+=.48*(Follow(29,foreRight+right,11)-foreRight-right);
        }
        model.Set("ParamArmL",Follow(11,left,32)+.013*Math.Sin(t*1.68));
        model.Set("ParamArmR",Follow(12,right,32)+.011*Math.Sin(t*1.68-.22));
        model.Set("ParamForeL",Follow(17,foreLeft,30));
        model.Set("ParamForeR",Follow(18,foreRight,30));
        model.Set("ParamWristL",Follow(19,wristLeft,40));
        model.Set("ParamWristR",Follow(20,wristRight,40));
        model.Set("ParamStep",Follow(13,step,48));
        model.Set("ParamLaptop",Follow(14,laptop,hd?22:39));
        var matrix=Matrix.Identity;
        matrix.RotateAt(Follow(15,lean,21),96,187);
        matrix.ScaleAt(1+.006*bend,1-.024*bend,96,194);
        matrix.Translate(shift,-rise);body.Matrix=matrix;
        model.Update();last=t;Frames++;
        ImageSource result=trick>=0?Tricks.Draw(null,trick,a,null,picture):picture;
        return wind>=0 && wind<IdleMotion.WindLength?Breeze.Paint(result,wind,direction):result;
    }
}
}
