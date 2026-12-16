using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Lilac {
sealed class AgentClient {
    public readonly string Name,Exe,Args;
    public bool Codex {get{return Name=="Codex";}}
    internal AgentClient(string name,string exe,string args){Name=name;Exe=exe;Args=args;}
    public override string ToString(){return Name;}
    public static List<AgentClient> Available(){
        var list=new List<AgentClient>();
        if(Local.Codex!=null)list.Add(new AgentClient("Codex",Local.Codex,""));
        // DSH expects one positional argument. Populate argv inside Node, never in
        // the Windows command line. Keep the task out of cmd.exe and process listings.
        foreach(var entry in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')){
            string dir=entry.Trim().Trim('"');
            if(dir.Length<3||!Path.IsPathRooted(dir))continue;
            string bin=Path.Combine(dir,@"node_modules\@deepseek-ai\dsh\lib\bin.js");
            if(!File.Exists(bin))continue;
            string node=Path.Combine(dir,"node.exe");
            if(!File.Exists(node))node=Local.Find("node");
            if(node==null)continue;
            list.Add(new AgentClient("DSH",node,"-e \"process.argv.push('--profile','headless',require('node:fs').readFileSync(0,'utf8'));require('node:module').runMain()\" \""+bin+"\""));
            break;
        }
        string claude=Local.Find("claude")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@".local\bin\claude.exe");
        if(File.Exists(claude))list.Add(new AgentClient("Claude Code",claude,"-p --output-format text --no-session-persistence --permission-mode default"));
        return list;
    }
    static async Task<string> Drain(StreamReader stream,int limit){
        var output=new StringBuilder();
        var buffer=new char[4096];
        int n;
        while((n=await stream.ReadAsync(buffer,0,buffer.Length).ConfigureAwait(false))>0){
            if(output.Length<limit)output.Append(buffer,0,Math.Min(limit-output.Length,n));
        }
        return output.ToString().Trim();
    }
    public string Run(string dir,bool write,string prompt,Action<string> status,CancellationToken token){
        token.ThrowIfCancellationRequested();
        if(Codex)return Agent.Run(dir,write,prompt,status,token);
        var si=Local.Start(Exe,Args);
        si.WorkingDirectory=dir;si.RedirectStandardInput=true;si.StandardOutputEncoding=Encoding.UTF8;
        using(var group=new TaskGroup())
        using(var p=Process.Start(si)){
            group.Attach(p);
            using(token.Register(group.Stop)){
                status(Name+" 正在处理…");
                // Headless runners may stream private reasoning to stderr. Discard it.
                var err=Drain(p.StandardError,0);
                const int limit=128*1024;
                var result=Drain(p.StandardOutput,limit+1);
                byte[] data=Encoding.UTF8.GetBytes(prompt);
                try{
                    using(var input=p.StandardInput.BaseStream)input.Write(data,0,data.Length);
                }catch(IOException){token.ThrowIfCancellationRequested();throw;}
                p.WaitForExit();token.ThrowIfCancellationRequested();
                err.GetAwaiter().GetResult();
                string reply=result.GetAwaiter().GetResult();
                if(p.ExitCode!=0||reply.Length==0)throw new Exception(Name+" 没有返回有效回复（退出码 "+p.ExitCode+"）。请检查该工具的登录、权限和网络。");
                return reply.Length>limit?reply.Substring(0,limit)+"\n[回复过长，已截断]":reply;
            }
        }
    }
}
}
