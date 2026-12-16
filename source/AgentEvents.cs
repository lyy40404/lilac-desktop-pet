using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Lilac {
// A single local user, one small UTF-8 line per connection. No commands or paths.
sealed class AgentEvents : IDisposable {
    NamedPipeServerStream pipe;
    bool closed;
    readonly string name;
    readonly Func<string,bool> receive;
    public AgentEvents(string id,Func<string,bool> callback){
        name=id;receive=callback;
        Listen();
    }
    static async Task<string> ReadLine(Stream stream){
        byte[] data=new byte[512];
        int pos=0;
        while(pos<data.Length){
            int n=await stream.ReadAsync(data,pos,data.Length-pos);
            if(n<=0)return null;
            pos+=n;
            if(data[pos-1]==10)return new UTF8Encoding(false,true).GetString(data,0,pos-1).TrimEnd('\r');
        }
        return null;
    }
    async void Listen(){
        var acl=new PipeSecurity();
        acl.SetAccessRuleProtection(true,false);
        acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),PipeAccessRights.FullControl,AccessControlType.Deny));
        using(var identity=WindowsIdentity.GetCurrent())
            acl.AddAccessRule(new PipeAccessRule(identity.User,PipeAccessRights.FullControl,AccessControlType.Allow));
        while(!closed){
            bool retry=false;
            try{
                using(pipe=new NamedPipeServerStream(name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,512,512,acl)){
                    await pipe.WaitForConnectionAsync();
                    var read=ReadLine(pipe);
                    if(await Task.WhenAny(read,Task.Delay(2000))!=read){
                        pipe.Dispose();
                        try{await read;}catch(Exception){}
                        continue;
                    }
                    string line=await read;
                    bool ok=!closed && line!=null && receive(line);
                    await pipe.WriteAsync(new byte[]{(byte)(ok?1:0)},0,1);
                }
            }catch(UnauthorizedAccessException){return;}
             catch(IOException){retry=true;}
             catch(DecoderFallbackException){}
             catch(ObjectDisposedException){return;}
             catch(InvalidOperationException){if(closed)return;retry=true;}
            if(retry&&!closed)await Task.Delay(250);
        }
    }
    public void Dispose(){closed=true;if(pipe!=null)pipe.Dispose();}
}

partial class Pet {
    AgentEvents events;
    readonly Dictionary<string,double> external=new Dictionary<string,double>();
    double nextExpiry=double.PositiveInfinity;
    bool ExternalBusy(double now){
        if(now>=nextExpiry){
            nextExpiry=double.PositiveInfinity;
            foreach(string key in new List<string>(external.Keys)){
                double expiry=external[key];
                if(now>=expiry)external.Remove(key);
                else nextExpiry=Math.Min(nextExpiry,expiry);
            }
        }
        return external.Count>0;
    }
    bool OnAgentEvent(string line){
        if(Quitting||!linkAgents||line.Length>200)return false;
        var fields=line.Split('\t');
        if(fields.Length!=3||!Regex.IsMatch(fields[1],@"\A[A-Za-z0-9_.:-]{1,64}\z")||
            fields[2].Length>80||Regex.IsMatch(fields[2],@"\p{Cc}"))return false;
        string kind=fields[0],key=fields[1],message=fields[2].Trim();
        double now=TimeNow;
        ExternalBusy(now);
        string pose=null;
        switch(kind){
            case "start":case "think":
                if(!external.ContainsKey(key)&&external.Count>=64)return false;
                external[key]=now+1200;nextExpiry=Math.Min(nextExpiry,external[key]);
                if(kind=="think")pose="bow";
                break;
            case "done":case "error":case "cancel":
                if(!external.Remove(key))return false;
                if(external.Count==0&&!panel.Busy&&!panel.Responding&&(tasks==null||!tasks.Busy)){
                    SyncWork(false,now);
                    pose=kind=="done"?"heart-wink":kind=="error"?"bow":null;
                }
                break;
            case "wave":pose="clap";break;
            case "heart":pose="heart";break;
            case "say":if(message=="")return false;break;
            default:return false;
        }
        if(!hidden&&!down&&!drag&&!menuOpen&&now>=returnUntil){
            if(pose=="heart"&&pixel){Postpone();sprite.Perform(7);}
            else if(pose!=null)Play(pose=="heart"?"heart-wink":pose);
            if(remarks&&message!=""&&!tip.IsVisible&&!lines.Muted(now)){
                ShowLine(message,now);
                remarkAfter=now+90;
            }
        }
        return true;
    }
}
}
