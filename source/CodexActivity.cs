using System;
using System.IO;
using System.Threading;
using System.Text;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Lilac {
// Local, read-only session lifecycle. Never deserialize messages or tool payloads.
sealed class CodexActivity : IDisposable {
    readonly string root;
    readonly ConcurrentDictionary<string,byte> changed=new ConcurrentDictionary<string,byte>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string,DateTime> active=new Dictionary<string,DateTime>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string,long> offsets=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
    readonly byte[] buffer=new byte[65536];
    readonly Timer timer;
    readonly FileSystemWatcher watch;
    volatile bool rescan=true,busy,completed;
    public bool Completed {get{return completed;}}
    bool finished,aborted;
    int reading;
    public bool Busy {get{return busy;}}
    public static string Sessions {
        get{
            var home=Environment.GetEnvironmentVariable("CODEX_HOME");
            if(string.IsNullOrWhiteSpace(home))home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
            return Path.Combine(home,"sessions");
        }
    }
    public CodexActivity(string path,bool automatic=true){
        root=path;
        if(!automatic)return;
        try {
            watch=new FileSystemWatcher(path,"rollout-*.jsonl"){
                IncludeSubdirectories=true,NotifyFilter=NotifyFilters.LastWrite|NotifyFilters.Size|NotifyFilters.FileName|NotifyFilters.DirectoryName};
            watch.Created+=Queue; watch.Changed+=Queue;watch.Deleted+=Queue;
            watch.Renamed+=(s,e)=>{changed[e.OldFullPath]=1;changed[e.FullPath]=1;};
            watch.Error+=(s,e)=>rescan=true;
            watch.EnableRaisingEvents=true;
        }catch(IOException){}catch(ArgumentException){}catch(UnauthorizedAccessException){}
        timer=new Timer(Tick,null,0,650);
    }
    void Queue(object sender,FileSystemEventArgs e){changed[e.FullPath]=1;}
    static readonly Regex lifecycle=new Regex(
        "^\\{\"timestamp\":\"[^\"]{1,48}\",(?:\"ordinal\":[0-9]+,)?\"type\":\"event_msg\",\"payload\":\\{\"type\":\"(task_started|task_complete|turn_aborted)\"",
        RegexOptions.CultureInvariant);
    // Read only fixed-length line prefixes as text. Skip large base64 records
    // in bounded blocks. Commit the offset only at a complete newline.
    void Read(string path,DateTime stamp){
        using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
            long start;
            if(!offsets.TryGetValue(path,out start)||start>f.Length){start=0;active.Remove(path);}
            long end=f.Length,commit=start,lineEnd=-1;
            bool done=false;
            while(end>start&&!done){
                long begin=Math.Max(start,end-buffer.Length);
                int n=(int)(end-begin);
                f.Position=begin;
                for(int read=0;read<n;){
                    int count=f.Read(buffer,read,n-read);
                    if(count==0)throw new EndOfStreamException();
                    read+=count;
                }
                for(int i=n-1;i>=-1;i--){
                    if(i==-1?begin!=start:buffer[i]!=10)continue;
                    long pos=begin+i+1;
                    if(lineEnd<0){commit=pos;lineEnd=pos-1;continue;}
                    int length=(int)Math.Min(200,lineEnd-pos);
                    if(length>0){
                        string header;
                        if(i+1+length<=n)header=Encoding.ASCII.GetString(buffer,i+1,length);
                        else {
                            var prefix=new byte[length];f.Position=pos;
                            if(f.Read(prefix,0,length)!=length)throw new EndOfStreamException();
                            header=Encoding.ASCII.GetString(prefix);
                        }
                        var match=lifecycle.Match(header);
                        if(match.Success){
                            if(match.Groups[1].Value=="task_started")active[path]=stamp;
                            else if(active.Remove(path)){
                                if(match.Groups[1].Value=="task_complete")finished=true;
                                else aborted=true;
                            }
                            done=true;break;
                        }
                    }
                    lineEnd=pos-1;
                }
                end=begin;
            }
            offsets[path]=commit;
            if(active.ContainsKey(path))active[path]=stamp;
        }
    }
    DateTime nextScan;
    void Tick(object unused){
        if(Interlocked.Exchange(ref reading,1)!=0)return;
        try{Sync(DateTime.UtcNow);}
        catch(IOException){rescan=true;}catch(UnauthorizedAccessException){rescan=true;}
        finally{Interlocked.Exchange(ref reading,0);}
    }
    internal void Sync(DateTime now){
        finished=aborted=false;
        var cutoff=now.AddMinutes(-20);
        if(rescan||now>=nextScan){
            rescan=false;
            nextScan=now.AddSeconds(watch!=null&&watch.EnableRaisingEvents?45:3);
            if(Directory.Exists(root))
                foreach(var f in new DirectoryInfo(root).EnumerateFiles("rollout-*.jsonl",SearchOption.AllDirectories))
                    if(f.LastWriteTimeUtc>=cutoff)changed[f.FullName]=1;
            foreach(var path in offsets.Keys)changed[path]=1;
        }
        foreach(var path in changed.Keys){
            byte ignored;if(!changed.TryRemove(path,out ignored))continue;
            try{
                var stamp=File.GetLastWriteTimeUtc(path);
                if(stamp<cutoff){active.Remove(path);offsets.Remove(path);continue;}
                Read(path,stamp);
            }catch(IOException){changed[path]=1;}catch(UnauthorizedAccessException){active.Remove(path);}
        }
        bool found=false;
        foreach(var stamp in active.Values)if(stamp>=cutoff){found=true;break;}
        if(busy!=found)completed=!found&&finished&&!aborted;
        busy=found;
    }
    public void Dispose(){if(watch!=null)watch.Dispose();if(timer!=null)timer.Dispose();}
}
}
