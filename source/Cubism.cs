using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;

namespace Lilac {
// Renderer for Lilac's affine, double-sided ArtMeshes, in authored draw order.
// The native core evaluates the actual .moc3 parameter tables and keyforms.
sealed class Cubism : IDisposable {
    const string Lib="PurismCore.dll";
    [DllImport(Lib)] static extern int csmHasMocConsistency(IntPtr data,int length);
    [DllImport(Lib)] static extern IntPtr csmReviveMocInPlace(IntPtr data,int length);
    [DllImport(Lib)] static extern int csmGetSizeofModel(IntPtr moc);
    [DllImport(Lib)] static extern IntPtr csmInitializeModelInPlace(IntPtr moc, IntPtr data,int length);
    [DllImport(Lib)] static extern int csmGetParameterCount(IntPtr model);
    [DllImport(Lib)] static extern IntPtr csmGetParameterIds(IntPtr model);
    [DllImport(Lib)] static extern IntPtr csmGetParameterValues(IntPtr model);
    [DllImport(Lib)] static extern int csmGetDrawableCount(IntPtr model);
    [DllImport(Lib)] static extern IntPtr csmGetDrawableVertexCounts(IntPtr model);
    [DllImport(Lib)] static extern IntPtr csmGetDrawableVertexPositions(IntPtr model);
    [DllImport(Lib)] static extern IntPtr csmGetDrawableVertexUvs(IntPtr model);
    [DllImport(Lib)] static extern IntPtr csmGetDrawableOpacities(IntPtr model);
    [DllImport(Lib)] static extern void csmUpdateModel(IntPtr model);
    [DllImport(Lib)] static extern IntPtr csmGetDrawableIds(IntPtr model);
    readonly string Folder;
    public readonly SecondaryMotion Flex;
    static bool Exists(string name){
        var dir=Path.Combine(Local.Root,name);
        return File.Exists(Path.Combine(dir,"Lilac.moc3")) && File.Exists(Path.Combine(dir,"Lilac.png")) && File.Exists(Path.Combine(Local.Root,Lib));
    }
    public static bool HasHd {get{return Exists("HD");}}
    public static bool Available {get{return Exists("Live2D");}}
    IntPtr memMoc,memModel,model;
    readonly Dictionary<string,int> ids=new Dictionary<string,int>();
    readonly float[] values,opacity,quad=new float[8];
    readonly IntPtr[] positions;
    readonly MatrixTransform[] transforms;
    readonly string[] names;
    readonly DrawingGroup[] layers;
    readonly DrawingImage image;
    static IntPtr Alloc(int size,out IntPtr raw){
        raw=Marshal.AllocHGlobal(checked(size+64));
        return new IntPtr((raw.ToInt64()+63L)&~63L);
    }
    public Cubism(bool hd=false){
        Folder=Path.Combine(Local.Root,hd?"HD":"Live2D");
        if(!hd)Flex=new SecondaryMotion();
        byte[] data=File.ReadAllBytes(Path.Combine(Folder,"Lilac.moc3"));
        var buf=Alloc(data.Length,out memMoc);Marshal.Copy(data,0,buf,data.Length);
        if(csmHasMocConsistency(buf,data.Length)==0)throw new InvalidDataException("MOC3 validation");
        var moc=csmReviveMocInPlace(buf,data.Length);
        if(moc==IntPtr.Zero)throw new InvalidDataException("MOC3 memory");
        int bytes=csmGetSizeofModel(moc);
        model=csmInitializeModelInPlace(moc,Alloc(bytes,out memModel),bytes);
        if(model==IntPtr.Zero)throw new InvalidDataException("MOC3 init");
        values=new float[csmGetParameterCount(model)];
        var paramNames=csmGetParameterIds(model);
        for(int i=0;i<values.Length;i++)ids.Add(Marshal.PtrToStringAnsi(Marshal.ReadIntPtr(paramNames,i*IntPtr.Size)),i);
        Marshal.Copy(csmGetParameterValues(model),values,0,values.Length);
        csmUpdateModel(model);
        int count=csmGetDrawableCount(model);
        var meshIds=csmGetDrawableIds(model);
        var atlas=new BitmapImage();
        using(var f=File.OpenRead(Path.Combine(Folder,"Lilac.png"))){
            atlas.BeginInit();atlas.CacheOption=BitmapCacheOption.OnLoad;atlas.StreamSource=f;atlas.EndInit();atlas.Freeze();
        }
        var group=new DrawingGroup();
        RenderOptions.SetBitmapScalingMode(group,BitmapScalingMode.HighQuality);
        group.ClipGeometry=new RectangleGeometry(new Rect(0,0,192,208));
        group.Children.Add(new GeometryDrawing(Brushes.Transparent,null,group.ClipGeometry));
        positions=new IntPtr[count];opacity=new float[count];layers=new DrawingGroup[count];names=new string[count];transforms=new MatrixTransform[count];
        for(int i=0;i<count;i++){
            if(Marshal.ReadInt32(csmGetDrawableVertexCounts(model),i*4)!=4)throw new InvalidDataException("Not Lilac's mesh");
            var uv=Marshal.ReadIntPtr(csmGetDrawableVertexUvs(model),i*IntPtr.Size);
            Marshal.Copy(uv,quad,0,8);
            int x=(int)Math.Round(quad[0]*atlas.PixelWidth),y=(int)Math.Round((1-quad[1])*atlas.PixelHeight);
            int w=(int)Math.Round((quad[2]-quad[0])*atlas.PixelWidth),h=(int)Math.Round((quad[1]-quad[7])*atlas.PixelHeight);
            var part=new CroppedBitmap(atlas,new Int32Rect(x,y,w,h));part.Freeze();
            positions[i]=Marshal.ReadIntPtr(csmGetDrawableVertexPositions(model),i*IntPtr.Size);
            transforms[i]=new MatrixTransform();
            layers[i]=new DrawingGroup{Transform=transforms[i]};
            string id=Marshal.PtrToStringAnsi(Marshal.ReadIntPtr(meshIds,i*IntPtr.Size));
            names[i]=id.StartsWith("ArtMesh")?id.Substring(7):id;
            var texture=Flex!=null && id.StartsWith("ArtMesh")?Flex.Attach(id.Substring(7),part):part;
            layers[i].Children.Add(new ImageDrawing(texture,new Rect(0,0,1,1)));
            group.Children.Add(layers[i]);
        }
        image=new DrawingImage(group);
        Update();
    }
    public void Set(string key,double value){values[ids[key]]=(float)value;}
    public ImageSource Update(){
        Marshal.Copy(values,0,csmGetParameterValues(model),values.Length);
        csmUpdateModel(model);
        Marshal.Copy(csmGetDrawableOpacities(model),opacity,0,opacity.Length);
        for(int i=0;i<positions.Length;i++){
            layers[i].Opacity=Math.Min(1,Math.Max(0,opacity[i]));
            if(opacity[i]<=.0001)continue;
            Marshal.Copy(positions[i],quad,0,8);
            var m=new Matrix((quad[2]-quad[0])*100,(quad[1]-quad[3])*100,
                (quad[6]-quad[0])*100,(quad[1]-quad[7])*100,96+quad[0]*100,104-quad[1]*100);
            if(!m.HasInverse || Double.IsNaN(m.OffsetX))throw new InvalidDataException("Degenerate ArtMesh "+i);
            if(Flex!=null)Flex.Pose(names[i],layers[i],ref m);
            transforms[i].Matrix=m;
        }
        return image;
    }
    ~Cubism(){Release();}
    void Release(){
        if(memModel!=IntPtr.Zero){Marshal.FreeHGlobal(memModel);memModel=IntPtr.Zero;}
        if(memMoc!=IntPtr.Zero){Marshal.FreeHGlobal(memMoc);memMoc=IntPtr.Zero;}
    }
    public void Dispose(){Release();GC.SuppressFinalize(this);}
}
}
