using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using System.Reflection;
using Lilac;
class TransitionPreview {
    [STAThread]static void Main(string[] args){
        double t=0;
        var sprite=new Sprite(){AutoWind=false,PreviewNow=()=>t};
        if(!sprite.IsLive)throw new Exception("Model");
        var si=Local.Start(Local.FF,"-v error -y -f rawvideo -pix_fmt bgra -s 832x480 -r 60 -i pipe:0 -c:v libx264 -pix_fmt yuv420p -crf 13 -movflags +faststart \""+args[0]+"\"");
        si.RedirectStandardInput=true;
        var route=new Excursion(new Point(94,120),new Point(322,120),new Rect(0,0,416,240),190,0,false,true);
        var board=new RenderTargetBitmap(192*6,208*4,96,96,PixelFormats.Pbgra32);
        var samples=new int[]{0,38,107,182,228,244,283,336,379,414,435,448,464,480,495,507,520,547,603,655,708,772,841,984};
        var bg=new SolidColorBrush(Color.FromRgb(24,24,26));
        using(var proc=Process.Start(si)){
            var err=proc.StandardError.ReadToEndAsync();
            var pixels=new byte[832*480*4];
            for(int i=0;i<1200;i++){
                t=i/60.0;
                if(i==23)sprite.Look(-115,18);
                if(i==84)sprite.Set(4);
                if(i==227)sprite.Set(1,true);
                if(i==311)sprite.Set(0);
                if(i==332)sprite.Set(7,true);
                if(i==415)sprite.Set(0);
                if(i==434)sprite.Perform(3);
                if(i==594)sprite.Perform(7);
                if(i==806)sprite.Set(2,true);
                if(i==890)sprite.Set(0);
                if(i==916)sprite.Blow();
                if(i==1030)sprite.Set(3);
                var frame=sprite.GetFrame();
                double x=route.Position(i<806?t-227.0/60-Sprite.Lead:806.0/60+route.Seconds+Sprite.Lead-t).X;
                var vis=new DrawingVisual();
                using(var g=vis.RenderOpen()){
                    g.DrawRectangle(bg,null,new Rect(0,0,832,480));
                    g.DrawImage(frame,new Rect((x-96)*2,32,384,416));
                }
                var target=new RenderTargetBitmap(832,480,96,96,PixelFormats.Pbgra32);
                target.Render(vis);target.CopyPixels(pixels,832*4,0);
                int idx=Array.IndexOf(samples,i);
                if(idx>=0){
                    using(var g=vis.RenderOpen()){
                        var rect=new Rect(idx%6*192,idx/6*208,192,208);
                        g.DrawRectangle(bg,null,rect);
                        g.DrawImage(frame,rect);
                    }
                    board.Render(vis);
                }
                proc.StandardInput.BaseStream.Write(pixels,0,pixels.Length);
            }
            proc.StandardInput.Close();proc.WaitForExit();
            Console.WriteLine(err.Result);
            if(proc.ExitCode!=0)Environment.Exit(1);
            var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(board));using(var stream=File.Create(Path.ChangeExtension(args[0],".png")))enc.Save(stream);
        }
    }
}
