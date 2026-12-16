using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lilac {
// The small offline flow fields describe displacements at the midpoint
// of a pair of poses. Reuse the same field in reverse for the return.
sealed class PoseBridge {
    const int W=192,H=208,N=W*H;
    readonly Dictionary<BitmapSource,int> ids=new Dictionary<BitmapSource,int>();
    readonly Dictionary<int,byte[]> fields=new Dictionary<int,byte[]>();
    readonly uint[][] cache=new uint[88][];
    readonly uint[] previous=new uint[N],shown=new uint[N];
    readonly float[] dx=new float[N],dy=new float[N];
    readonly WriteableBitmap surface=new WriteableBitmap(W,H,96,96,PixelFormats.Pbgra32,null);
    int target=-1;
    bool blending,tracked,striding;
    double start,duration;
    public int FieldCount {get{return fields.Count;}}
    public PoseBridge(BitmapSource[,] cells){
        for(int r=0;r<11;r++)for(int c=0;c<8;c++)
            if(cells[r,c]!=null)ids.Add(cells[r,c],8*r+c);
        using(var data=Assembly.GetExecutingAssembly().GetManifestResourceStream("motion.dat")){
            if(data==null)return;
            using(var reader=new BinaryReader(data)){
                using(var hash=SHA256.Create())
                using(var file=File.OpenRead(Sprite.Sheet))
                    if(!reader.ReadBytes(32).SequenceEqual(hash.ComputeHash(file)))return;
                int count=reader.ReadInt32();
                for(int i=0;i<count;i++){
                    int key=reader.ReadByte()*256+reader.ReadByte();
                    fields.Add(key,reader.ReadBytes(48*52*2));
                }
            }
        }
    }
    internal void Reset(){target=-1;blending=false;}
    bool Expand(int a,int b){
        byte[] v;
        if(!fields.TryGetValue(Math.Min(a,b)*256+Math.Max(a,b),out v))return false;
        float scale=a<b?.25f:-.25f;
        for(int y=0,k=0;y<H;y++){
            float gy=Math.Max(0,Math.Min(50.9999f,(y-1.5f)*.25f));
            int j=(int)gy;
            float t=gy-j;
            for(int x=0;x<W;x++,k++){
                float gx=Math.Max(0,Math.Min(46.9999f,(x-1.5f)*.25f));
                int i=(int)gx,p=(j*48+i)*2;
                float s=gx-i;
                float tl=scale*(1-s)*(1-t),tr=scale*s*(1-t),bl=scale*(1-s)*t,br=scale*s*t;
                dx[k]=tl*(sbyte)v[p]+tr*(sbyte)v[p+2]+bl*(sbyte)v[p+96]+br*(sbyte)v[p+98];
                dy[k]=tl*(sbyte)v[p+1]+tr*(sbyte)v[p+3]+bl*(sbyte)v[p+97]+br*(sbyte)v[p+99];
            }
        }
        return true;
    }
    static uint SamplePixel(uint[] pixels,int x,int y){
        int i=x>>8,j=y>>8;
        if((uint)i>=W-1 || (uint)j>=H-1)return 0;
        int p=j*W+i;
        uint w=(uint)(x&255);
        return IdleMotion.Mix(IdleMotion.Mix(pixels[p],pixels[p+1],w),
            IdleMotion.Mix(pixels[p+W],pixels[p+W+1],w),(uint)(y&255));
    }
    public BitmapSource Sample(BitmapSource pose,double now){
        int id=ids[pose];
        if(id!=target){
            if(cache[id]==null){
                cache[id]=new uint[N];
                new FormatConvertedBitmap(pose,PixelFormats.Pbgra32,null,0).CopyPixels(cache[id],W*4,0);
            }
            int old=target;target=id;
            if(old<0)return pose;
            // If interrupted, start from the pixels that actually reached the screen.
            Array.Copy(blending?shown:cache[old],previous,N);
            tracked=Expand(old,id);
            int a=old/8,b=id/8;
            striding=a==b && (a==1||a==2);
            if(!tracked)duration=.075;
            else if(striding)duration=.086;
            else if(a==1 || a==2 || b==1 || b==2)duration=.117;
            else if(a>=9 || b>=9)duration=.092;
            else if(a==b)duration=a==7?.096:.12;
            else duration=.135;
            start=now-.006;
            blending=true;
        }
        if(!blending)return pose;
        double u=(now-start)/duration;
        if(u>=1){blending=false;return pose;}
        // Ease pose changes, retaining nearly constant travel during a stride.
        double f=u*u*(3-2*u);
        if(striding)f=.65*u+.35*f;
        int s=(int)(f*256+.5),r=256-s;
        // Narrow the overlap at occlusions. In particular a profile has
        // just one visible eye, so an extended dissolve creates a second eye.
        double overlap=Math.Max(0,Math.Min(1,.5+(f-.5)*3.1));
        uint weight=(uint)(256*overlap*overlap*(3-2*overlap)+.5);
        uint[] next=cache[id];
        for(int y=0,k=0;y<H;y++)for(int x=0;x<W;x++,k++){
            if(!tracked || s==0){shown[k]=IdleMotion.Mix(previous[k],next[k],weight);continue;}
            float vx=dx[k],vy=dy[k];
            if(weight==0)shown[k]=SamplePixel(previous,x*256-(int)(s*vx),y*256-(int)(s*vy));
            else if(weight==256)shown[k]=SamplePixel(next,x*256+(int)(r*vx),y*256+(int)(r*vy));
            else{
                uint p=SamplePixel(previous,x*256-(int)(s*vx),y*256-(int)(s*vy));
                uint q=SamplePixel(next,x*256+(int)(r*vx),y*256+(int)(r*vy));
                shown[k]=IdleMotion.Mix(p,q,weight);
            }
        }
        surface.WritePixels(new Int32Rect(0,0,W,H),shown,W*4,0);
        return surface;
    }
}
}
