using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;

namespace Lilac {
static class Local {
    public static string Root = AppDomain.CurrentDomain.BaseDirectory;
    public static string Home = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    public static string Data = Path.Combine(Home, "LilacDragon");
    public static string[] Clips = {"idle","tea","clap","bow","wing-hop","happy-dance","heart-wink","fire-puff","roar"};
    public static string[] Labels = {"待机","品茶","合掌","鞠躬","振翅小跳","开心踏步","比心眨眼","喷火","小咆哮"};
    public static string Find(string name) {
        var paths=new List<string>();
        var parent=Path.Combine(Home,"OpenAI","Codex","bin");
        if(name=="codex" && Directory.Exists(parent))
            paths.AddRange(Directory.GetFiles(parent,"codex.exe",SearchOption.AllDirectories).OrderByDescending(x=>File.GetLastWriteTimeUtc(x)));
        if(name=="ffmpeg"){
            var wing=Path.Combine(Home,"Microsoft","WinGet","Packages");
            if(Directory.Exists(wing))foreach(var d in Directory.GetDirectories(wing,"Gyan.FFmpeg*"))
                paths.AddRange(Directory.GetFiles(d,"ffmpeg.exe",SearchOption.AllDirectories));
        }
        foreach(string dir in (Environment.GetEnvironmentVariable("PATH")??"").Split(';'))
            if(dir.Trim().Length>2 && Path.IsPathRooted(dir.Trim('"'))) paths.Add(Path.Combine(dir.Trim('"'),name+".exe"));
        return paths.FirstOrDefault(File.Exists);
    }
    public static string FF=Find("ffmpeg"), Codex=Find("codex");
    public static string Route(string s) {
        s=s.Trim();
        if(Regex.IsMatch(s,@"^(/chat\b|聊天[：:])",RegexOptions.IgnoreCase))return "chat";
        if(Regex.IsMatch(s,@"^(/work\b|/codex\b|工作[：:])|文件夹|目录|项目|代码|仓库|脚本|命令行|编译|部署|单元测试|跑测试|运行测试|运行程序|重构|调试|报错|修复|修一下|安装依赖|打包|表格|文档|文件|写个程序|做个程序|写一个程序|开发一个|实现一个|创建.*(网页|应用)|\b(codex|debug|repo|npm|pytest|git|build|compile|refactor|code|files?|folder|script|commit|powershell|python|javascript|typescript)\b|\.(py|tsx?|js|cs|xlsx|pptx?|docx|json|html|css|md|pdf)\b",RegexOptions.IgnoreCase))return "work";
        return "chat";
    }
    public static ProcessStartInfo Start(string exe,string args) {
        return new ProcessStartInfo(exe,args) {UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardErrorEncoding=Encoding.UTF8};
    }
    public static void Kill(Process p) { try {if(p!=null && !p.HasExited)p.Kill();}catch{} }
    public static string Json(string s){return new JavaScriptSerializer().Serialize(s);}
}

// A playback cache. The WebM files stay unmodified, including their timing and alpha.
class Frame {
    public int X,Y,W,H;
    public byte[] Bytes;
    public Frame(byte[] b){
        int x0=640,y0=360,x1=-1,y1=-1;
        for(int y=0;y<360;y++) for(int x=0;x<640;x++) {
            if(b[(y*640+x)*4+3]<5)continue;
            x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y);
        }
        if(x1<0)throw new Exception("视频没有可见像素");
        X=x0;Y=y0;W=x1-x0+1;H=y1-y0+1;
        Bytes=new byte[W*H*4];
        for(int y=0;y<H;y++)Buffer.BlockCopy(b,((y+Y)*640+X)*4,Bytes,y*W*4,W*4);
    }
    public static List<Frame> Load(string id,CancellationToken cancel){
        if(Local.FF==null)throw new Exception("需要 FFmpeg 和 libvpx 才能播放透明动画。");
        var result=new List<Frame>();
        var start=Local.Start(Local.FF,"-nostdin -v error -threads 2 -c:v libvpx-vp9 -i \""+Path.Combine(Local.Root,"media",id+".webm")+"\" -an -vf scale=640:360:flags=bilinear -pix_fmt bgra -f rawvideo pipe:1");
        using(var p=Process.Start(start))
        using(cancel.Register(()=>Local.Kill(p))) {
            var err=p.StandardError.ReadToEndAsync();
            try {
                byte[] buffer=new byte[640*360*4];
                for(;;){
                    int n=0,k;
                    while(n<buffer.Length && (k=p.StandardOutput.BaseStream.Read(buffer,n,buffer.Length-n))>0)n+=k;
                    cancel.ThrowIfCancellationRequested();
                    if(n==0)break;
                    if(n!=buffer.Length || result.Count>420)throw new Exception("视频帧长度异常");
                    result.Add(new Frame(buffer));
                }
                p.WaitForExit();
                if(p.ExitCode!=0 || result.Count==0)throw new Exception("视频解码失败 "+err.Result);
            } finally {Local.Kill(p);}
        }
        return result;
    }
}
class Player : IDisposable {
    public WriteableBitmap Img=new WriteableBitmap(640,360,96,96,PixelFormats.Bgra32,null);
    List<Frame> idle,current;
    byte[] canvas=new byte[640*360*4];
    int index=-1,version;
    Stopwatch clock=new Stopwatch();
    CancellationTokenSource stop=new CancellationTokenSource();
    public Action<string> Error;
    public string Now="idle";
    public bool Ready {get{return idle!=null;}}
    public async void Play(string id){
        if(id!="idle" && !Ready)return;
        int mine=++version;
        stop.Cancel();stop.Dispose();stop=new CancellationTokenSource();
        var token=stop.Token;
        try {
            List<Frame> list=idle;
            if(id!="idle"||idle==null)list=await Task.Run(()=>Frame.Load(id,token));
            if(mine!=version)return;
            if(id=="idle")idle=list;
            current=list;Now=id;index=-1;clock.Restart();Tick();
        } catch(Exception e){if(mine==version && !token.IsCancellationRequested && Error!=null)Error(e.Message);}
    }
    public void Tick(){
        if(current==null)return;
        int i=(int)(clock.Elapsed.TotalSeconds*24);
        if(i>=current.Count){
            if(current!=idle){current=idle;Now="idle";}
            clock.Restart();i=0;
        }
        if(i==index)return;
        index=i;Frame f=current[i];
        Array.Clear(canvas,0,canvas.Length);
        for(int y=0;y<f.H;y++)Buffer.BlockCopy(f.Bytes,y*f.W*4,canvas,((y+f.Y)*640+f.X)*4,f.W*4);
        Img.WritePixels(new Int32Rect(0,0,640,360),canvas,2560,0);
    }
    public void Dispose(){version++;stop.Cancel();}
}

// Windows closes the task's child processes as well when the job is stopped.
sealed class TaskGroup : IDisposable {
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr CreateJobObject(IntPtr attributes,string name);
    [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr h,IntPtr p);
    [DllImport("kernel32.dll")] static extern bool TerminateJobObject(IntPtr h,uint status);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    IntPtr job=CreateJobObject(IntPtr.Zero,null);
    public void Attach(Process p){if(job==IntPtr.Zero || !AssignProcessToJobObject(job,p.Handle)){Local.Kill(p);throw new Exception("无法创建可停止的任务，请重新启动桌宠。");}}
    public void Stop(){if(job!=IntPtr.Zero)TerminateJobObject(job,1);}
    public void Dispose(){Stop();if(job!=IntPtr.Zero)CloseHandle(job);job=IntPtr.Zero;}
}
static class Agent {
    public static string Run(string dir,bool write,string prompt,Action<string> status,CancellationToken token){
        if(Local.Codex==null)throw new Exception("找不到 Codex CLI，请检查 Codex 的安装。");
        string args="exec --ignore-user-config --skip-git-repo-check --ephemeral --color never --sandbox "+(write?"workspace-write":"read-only")+" --json -";
        var si=Local.Start(Local.Codex,args);
        si.WorkingDirectory=dir;si.RedirectStandardInput=true;si.StandardOutputEncoding=Encoding.UTF8;
        foreach(string key in new[]{"OPENAI_API_KEY","CODEX_API_KEY","OPENAI_BASE_URL"})si.EnvironmentVariables.Remove(key);
        var reply=new List<string>();var problem="";var json=new JavaScriptSerializer(){MaxJsonLength=16000000};
        using(var group=new TaskGroup())
        using(var p=Process.Start(si)){
            group.Attach(p);
            using(token.Register(group.Stop)){
                var err=p.StandardError.ReadToEndAsync();
                byte[] data=Encoding.UTF8.GetBytes(prompt+"\n");
                p.StandardInput.BaseStream.Write(data,0,data.Length);p.StandardInput.Close();
                string line;
                while((line=p.StandardOutput.ReadLine())!=null){
                    token.ThrowIfCancellationRequested();
                    try{
                        var ev=json.Deserialize<Dictionary<string,object>>(line);
                        string type=Convert.ToString(ev["type"]);
                        if(type=="turn.started")status("正在思考…");
                        if(type=="error" && ev.ContainsKey("message"))problem=Convert.ToString(ev["message"]);
                        if(type=="turn.failed"&&ev.ContainsKey("error"))problem=Convert.ToString(((Dictionary<string,object>)ev["error"])["message"]);
                        if(!ev.ContainsKey("item"))continue;
                        var it=(Dictionary<string,object>)ev["item"];string t=it["type"].ToString();
                        if(t=="command_execution")status("正在运行命令…");
                        if(t=="file_change")status("正在处理文件…");
                        if(t=="agent_message" && type=="item.completed"){
                            reply.Add(it["text"].ToString());status("正在整理结果…");
                        }
                    }catch(ArgumentException){}catch(InvalidOperationException){}catch(KeyNotFoundException){}
                }
                p.WaitForExit();token.ThrowIfCancellationRequested();
                if(p.ExitCode!=0 || reply.Count==0){
                    string msg=problem.Length>0?problem:err.Result.Trim();
                    if(msg.Length>540)msg=msg.Substring(msg.Length-540);
                    throw new Exception(msg.Length>0?msg:"Codex 没有返回文本，请检查登录和网络。");
                }
                return string.Join("\n\n",reply);
            }
        }
    }
}
}
