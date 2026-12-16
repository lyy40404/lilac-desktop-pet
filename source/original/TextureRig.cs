using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// UV islands of the user's original GPT pet. The texture source is the
// unmodified atlas, front pose (row 0) and the notebook from row 7.
class TextureRig {
    const int K=4,Size=2048;
    static int x=8,y=8,h;
    static DrawingContext g;
    static StreamWriter list;
    static BitmapSource pose,work,half,closed,talk,hello,clap;
    static SolidColorBrush B(string argb){return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+argb));}
    static void PathFill(string path,string color,string line=null,double width=.85){
        g.DrawGeometry(B(color),line==null?null:new Pen(B(line),width){LineJoin=PenLineJoin.Round},Geometry.Parse(path));
    }
    static void Sample(string path,BitmapSource from=null){
        g.PushClip(Geometry.Parse(path));g.DrawImage(from??pose,new Rect(0,0,192,208));g.Pop();
    }
    static void Layer(string name,int l,int t,int r,int b,Action paint){
        int w=(r-l)*K,hh=(b-t)*K;
        if(x+w>Size-7){x=8;y+=h+12;h=0;}
        if(y+hh>Size-7)throw new Exception(name+" overrun");
        list.WriteLine(String.Join(" ",name,l,t,r-l,b-t,x,y));
        g.PushClip(new RectangleGeometry(new Rect(x,y,w,hh)));
        g.PushTransform(new MatrixTransform(K,0,0,K,x-l*K,y-t*K));
        paint();g.Pop();g.Pop();x+=w+12;h=Math.Max(h,hh);
    }
    static void Paint(){
        Layer("Tail",36,149,78,183,()=>{
            PathFill("M55,167 Q62,163 65,156 L75,164 62,177 54,179Z","D2C6E7","84789E");
            Sample("M37,151 H53 L56,161 59.8,164 61.5,166 54,180 37,181Z");
        });
        Layer("Under",64,125,129,189,()=>{
            PathFill("M77,132 L112,132 126,183 Q98,182 67,187Z","C2B5DE","746686");
            Sample("M70,166 L78,155 80,187 71,189Z M91,170 L102,180 102,184 91,185Z");
        });
        Layer("Mantle",57,76,134,153,()=>{
            PathFill("M64,93 L122,89 131,147 Q124,155 116,151 L95,144 Q73,154 62,145Z","C6B8DF");
            PathFill("M65,97 Q78,107 86,107 Q82,133 64,149 Q71,135 65,97Z","D7CDEA","9E91B5",.65);
            PathFill("M125,97 Q113,107 105,107 Q109,133 127,149 Q120,135 125,97Z","D7CDEA","9E91B5",.65);
            PathFill("M78,112 Q81,127 67,143 Q72,133 78,112Z M112,112 Q109,127 123,143 Q118,133 112,112Z","ECE5F7");
        });
        Layer("HairL",39,81,81,154,()=>{
            PathFill("M64,91 L74,98 Q77,141 63,150 Q54,147 52,133Z","D5CAEA");
            Sample("M44,96 L59,88 66,102 78,108 75,120 66,124 60,139 64,151 43,153 39,136 48,116 43,115Z");
        });
        Layer("HairR",110,80,152,155,()=>{
            PathFill("M129,91 L117,98 Q111,140 125,150 Q135,154 141,133Z","D5CAEA");
            Sample("M130,86 L146,89 150,111 146,121 151,137 148,154 130,153 128,146 129,141 130,136 121,122 114,121 117,98Z");
        });
        Layer("WingL",33,105,81,138,()=>{
            Sample("M34,129 Q39,115 65,107 L66,110 Q63,119 76,121 L75,124 68,129 66,134 62,135 Q57,128 50,135 Q48,125 34,129Z");
        });
        Layer("WingR",112,106,156,138,()=>{
            Sample("M115,121 Q129,118 125,109 L127,108 Q150,116 155,129 Q141,124 138,136 Q133,129 125,135 L123,129Z");
        });
        Layer("BootL",75,143,94,197,()=>{
            PathFill("M79,145 L87,145 90,170 81,170Z","FBEDE5","75678B");
            Sample("M79.5,151 L83,148 85,160 91,164 92,195 79,196 80.8,180Z");
        });
        Layer("BootR",99,163,116,197,()=>{
            PathFill("M102,167 L112,167 111,187 103,187Z","FCEDE8","75678B");
            Sample("M103,181 L113.8,185 113,195 100,196 101,187Z");
        });
        Layer("SkirtL",48,133,84,193,()=>{
            PathFill("M78,137 L82,142 74,166 60,168Z","EEE9F6","827995");
            Sample("M76,138 L82,136 80,151 77,162 79,169 73,189 68,191 49,192 52,178 61,164 56,159 69,144Z");
        });
        Layer("SkirtR",106,132,146,193,()=>{
            PathFill("M112,137 L110,142 118,166 133,168Z","EEE9F6","827995");
            Sample("M110,138 L115,140 120,147 137,163 145,181 139,191 123,191 117,173Z");
        });
        Layer("Dress",76,97,124,189,()=>{
            PathFill("M91,97 L101,97 106,112 105,125 110,138 113,151 87,152 80,136 85,121 85,110Z","F6F2FB","8D839E");
            Sample("M92,101 L100,101 104,109 105,119 105,128 109,134 112,145 116,166 122,186.8 110,185 102,182 93,177 89,164 85,161 83,147 79,144 80,138 85,128 84,117 88,110Z");
        });
        Layer("ArmUpL",77,104,93,128,()=>{
            PathFill("M84,109 Q88,104 91,109 Q87,115 83,124 L77.8,120Z","F6F2FA","958AA5",.58);
            Sample("M78,118 L85,108 Q88,105 91,107 L85,116 84,125 78,123Z");
        });
        Layer("ArmUpR",100,104,114,128,()=>{
            PathFill("M106,109 Q102,104 99,109 Q103,115 107,124 L112.2,120Z","F6F2FA","958AA5",.58);
            Sample("M102,106 Q110,106 111,117 L112,124 106,125 104,114Z");
        });
        Layer("Head",43,26,151,123,()=>{
            PathFill("M85,38 Q91,35 97,36 L96,42 86,42Z","F5F3FA");
            Sample("M44,91 L49,71 53,29 73,27 87,34 90,40 95,40 94,34 136,27 147,69 150,89 139,89 144,99 129,100 128,90 126,99 117,110 120,119 Q109,119 111,109 L115,100 Q97,107 76,100 Q83,111 70,120 L67,118 Q75,112 63,100 L59,94 56,100 54,96 55,86Z");
        });
        Layer("Curl",84,16,109,41,()=>{
            Sample("M86,28 Q88,17 107,19 L107,23 Q92,20 92.5,36 L94.5,39.5 89.5,37Z");
        });
        Layer("EyeWhite",72,81,119,96,()=>{
            PathFill("M76,84 Q81,82 87,84 L88,93 Q79,97 76,91Z M104,83 L116,83 114,92 Q110,95 104,93Z","FCF9FB");
        });
        Layer("EyeIris",74,80,117,97,()=>{
            Sample("M77,83 L86,83 Q89,87 88,93 Q86,96 81,94 Q77,92 77,83Z M104,82 L115,82 Q115,94 108,94 Q103,94 104,82Z");
        });
        Layer("Lashes",69,78,122,94,()=>{
            Sample("M70,80 L85,80 88,86 Q81,83 75,86 L75,90 70,87Z M101,84 Q110,82 116,85 L117,89 121,82 118,79 103,80Z");
        });
        foreach(bool shut in new[]{false,true}){
            var f=shut?closed:half;
            string key=shut?"Lid":"Half";
            Layer(key+"L",67,76,92,99,()=>{
                Sample("M69,79 L85,78 91,86 90,96 77,97 70,92Z",f);
            });
            Layer(key+"R",99,76,124,99,()=>{
                Sample("M100,85 L104,78 121,78 122,90 115,96 101,95Z",f);
            });
        }
        Layer("Speak",89,94,102,102,()=>{
            Sample("M91,96 L100,96 100,100.5 91,100.5Z",talk);
        });
        Layer("ArmForeL",63,114,88,143,()=>{
            Sample("M78,118 Q84,114 85.5,123 L80,137 78,141 71,138 65,138 67,128 75,124Z");
        });
        Layer("ArmHandL",60,130,77,148,()=>{
            Sample("M69,134 L72,132 76,135 72,141 67,145 62,145 62,141 66,138Z");
        });
        Layer("ArmForeR",103,114,129,143,()=>{
            Sample("M105,119 Q109,114 112,117 L117,124 125,128 128,137 118,138 111,141 107,131Z");
        });
        Layer("ArmHandR",113,130,129,148,()=>{
            Sample("M114,136 L118,132 121,135 125,141 127,145 121,146 117,142Z");
        });
        // Row 4, column 2 is the original closed-eye greeting. Keep its
        // independent smile, loose sleeve, open palm and hand over the heart.
        Layer("Grin",88,93,102,102,()=>{
            Sample("M89,95 L100,95 101,100 95,101.5 89,100Z",hello);
        });
        Layer("SleeveL",54,107,88,151,()=>{
            Sample("M57,147 Q54,114 71,108 L77,109 82,111 Q87,123 80,131 Q70,142 57,148Z",hello);
        });
        Layer("PalmL",60,91,82,116,()=>{
            Sample("M62,104 L66,102 63,96 68,96 68,93 73,93 77,100 80,98 79,108 76,114 70,114 69,109Z",hello);
        });
        Layer("HeartR",94,111,128,144,()=>{
            Sample("M96,118 Q99,109 106,118 L111,116 Q126,124 121,137 Q119,145 112,139 L108,131 98,124Z",hello);
        });
        // Drawn sleeves fold inward when both hands meet.
        Layer("ClaspL",71,98,101,143,()=>{
            Sample("M73,127 Q75,118 86,113 L91,111 Q94,99 98.7,100 L98.5,116 94,134 90,140 Q77,136 73,127Z",clap);
        });
        Layer("ClaspR",96,98,124,143,()=>{
            Sample("M98,100 Q103,99 106,112 Q120,119 122,126 L119,132 108,140 Q100,135 98,116Z",clap);
        });
        // The sitting dress, folded knees and the laptop belong to one drawn
        // silhouette. Keep the live face, wings, rear hair and finger keys.
        Layer("Laptop",33,97,151,198,()=>{
            Sample("M43,109 L77,114 85,103 107,101 115,108 126,132 123,145 C150,147 154,177 137,181 L148,189 128,196 101,191 96,186 96,197 73,196 73,188 39,196 36,187 54,173 Q30,166 41,151 L53,145 57,158 71,137 51,135Z",work);
        });
        Layer("TypeL",75,118,94,135,()=>{
            Sample("M79,123 Q85,118 90,124 L88,131 81,131Z",work);
        });
        Layer("TypeR",88,121,115,139,()=>{
            Sample("M89,132 Q96,121 108,127 L111,134 100,133 94,135Z",work);
        });
    }
    [STAThread]static void Main(string[] args){
        byte[] raw=new byte[1536*2288*4];
        using(var f=File.OpenRead(args[0])){
            if(f.Read(raw,0,raw.Length)!=raw.Length)throw new InvalidDataException();
        }
        var atlas=BitmapSource.Create(1536,2288,96,96,PixelFormats.Bgra32,null,raw,1536*4);
        pose=new CroppedBitmap(atlas,new Int32Rect(0,0,192,208));
        talk=new CroppedBitmap(atlas,new Int32Rect(192,0,192,208));
        half=new CroppedBitmap(atlas,new Int32Rect(384,0,192,208));
        closed=new CroppedBitmap(atlas,new Int32Rect(576,0,192,208));
        clap=new CroppedBitmap(atlas,new Int32Rect(192,1664,192,208));
        hello=new CroppedBitmap(atlas,new Int32Rect(384,832,192,208));
        work=new CroppedBitmap(atlas,new Int32Rect(192*2,208*7,192,208));
        var visual=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.NearestNeighbor);
        Directory.CreateDirectory(args[1]);
        using(list=File.CreateText(Path.Combine(args[1],"layers.txt")))
        using(g=visual.RenderOpen())Paint();
        var buffer=new RenderTargetBitmap(Size,Size,96,96,PixelFormats.Pbgra32);buffer.Render(visual);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(buffer));
        using(var f=File.Create(Path.Combine(args[1],"Lilac.png")))png.Save(f);
    }
}
