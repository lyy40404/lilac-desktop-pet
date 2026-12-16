using System;
using System.Collections.Generic;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Windows;

namespace Lilac {
// Apply local deformations before the Cubism joint transforms. The face and
// eyes always stay on their original affine geometry.
sealed class SecondaryMotion {
    sealed class Patch {
        public string kind;
        public PatchGrid grid;
        public readonly SpringChain chain=new SpringChain();
        public readonly double[] x=new double[25],y=new double[25];
        public double sign,unit;
        double near,mid,far;
        public bool hair,tail,wing,skirt;
        public void Move(double dt,double drive) {
            chain.Step(drive,dt);
            // Keep joint and tip motion continuous. Reuse only the interior
            // texture while every vertex is within ~0.07 logical pixel.
            if(Math.Abs(near-chain[0])<.017 && Math.Abs(mid-chain[1])<.017 && Math.Abs(far-chain[2])<.017)return;
            near=chain[0];mid=chain[1];far=chain[2];
            for(int j=0;j<5;j++)for(int i=0;i<5;i++){
                double u=i*.25,v=j*.25;
                double extent=tail?1-u:(wing?(sign<0?1-u:u):v);
                int id=j*5+i;
                double a=extent*2;
                double flex=a<=1?chain[0]+a*(chain[1]-chain[0]):chain[1]+(a-1)*(chain[2]-chain[1]);
                // Keep the atlas borders pinned and the tip just inside its
                // transparent margin. The centre of each row carries the arc.
                double edge=(i==0||i==4||j==0||j==4)?0:1;
                double amount=unit*flex*edge*extent;
                if(tail){
                    x[id]=amount*(v-.65)*3.2;
                    y[id]=amount*3.5;
                }else if(wing){
                    x[id]=amount*sign*.58;y[id]=-amount*2.85;
                }else{
                    x[id]=amount*(hair?4.6:2.8);
                    y[id]=amount*sign*(u-.5)*(skirt?3.5:1.6);
                }
            }
            grid.Warp(x,y);
        }
    }
    internal double HemOffset {get{return drop;}}
    internal double TipShift {get{return 5.85*hairL;}}
    readonly Hem hem=new Hem();
    double drop,heart,grip,pressL,pressR,hairL,hairR,hemL,hemR;
    static readonly RectangleGeometry Sleeve=new RectangleGeometry(new Rect(0,.295,1,.705));
    // These are normalized drawable coordinates. Shear leaves the entire
    // attachment edge fixed, including the corners of the local patch.
    public void Pose(string name,DrawingGroup layer,ref Matrix m){
        bool left=name.EndsWith("L",StringComparison.Ordinal);
        if(name=="HairL"||name=="HairR"){
            double flow=left?hairL:hairR;
            m.M21+=5.85*flow;
            m.M22-=1.31*flow*flow;
        }else if(name=="SkirtL"||name=="SkirtR"){
            double flow=left?hemL:hemR;
            m.M21+=3.1*flow+(left?-1:1)*.48*Math.Max(0,-drop);
            m.M22+=drop-.6*flow*flow;
        }else if(name=="Dress"||name=="Under"){
            m.M22+=drop*.48;
            m.M21+=.61*(hemL+hemR);
        }else if(name=="ClaspL"||name=="ClaspR"){
            layer.ClipGeometry=heart>.35?Sleeve:null;
            m.OffsetX+=(left?-1:1)*2.25*heart;
        }else if(name=="TypeL"||name=="TypeR"){
            double key=left?pressL:pressR;
            m.RotateAt((left?1:-1)*(key-.4)*6,left?84:108,left?122:128);
            m.M22+=.87*key;
        }else if(name=="ArmHandL"||name=="ArmHandR"){
            // Curl toward the palm on compression, extend the fingertips in flight.
            m.M21+=(left?1:-1)*1.75*grip;
            m.M22-=1.6*grip;
        }
    }
    readonly List<Patch> patches=new List<Patch>();
    public BitmapSource Attach(string name,BitmapSource part){
        bool hair=name=="HairL"||name=="HairR",skirt=name=="SkirtL"||name=="SkirtR";
        bool wing=name=="WingL"||name=="WingR",tail=name=="Tail";
        if(!hair&&!skirt&&!wing&&!tail)return part;
        // The native sprite was sampled at 4x. A 2x patch keeps subpixel motion
        // and bounds software rasterisation at all desktop scale factors.
        var half=new TransformedBitmap(part,new ScaleTransform(.5,.5));half.Freeze();
        var p=new Patch{kind=name,grid=new PatchGrid(half),unit=2,sign=name.EndsWith("L")?-1:1,hair=hair,wing=wing,skirt=skirt,tail=tail};
        patches.Add(p);
        return p.grid.Image;
    }
    public void Tick(double t,double dt,double wind,double step,double lean,double glance,double lift,double tailDrive,double wingDrive,
        double rise,double heart,double grip,double pressL,double pressR){
        drop=hem.Step(rise,dt);
        this.heart=heart;
        this.grip=grip;
        this.pressL=pressL;this.pressR=pressR;
        foreach(var p in patches){
            double dir=p.sign;
            double motion=p.tail?tailDrive+.36*wind-.16*step:
                p.wing?.42*Math.Sin(t*1.91+.21*dir)+.55*wingDrive+.34*lift+.26*step*dir:
                p.hair?.25*Math.Sin(t*2.31+dir*.57)+.75*wind-.30*lean-.26*glance+.22*step:
                .14*Math.Sin(t*1.63+.65*dir)+.52*wind-.31*lean-.62*step+.18*lift*dir;
            p.Move(dt,motion);
            if(p.hair){
                if(dir<0)hairL=p.chain[2];else hairR=p.chain[2];
            }
            if(p.skirt){
                if(dir<0)hemL=p.chain[2];else hemR=p.chain[2];
            }
        }
    }
}
}
