using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace Lilac {
partial class Panel {
    internal async Task<string> CheckClients(){
        string shell=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
        string prefix="-NoProfile -NonInteractive -EncodedCommand ";
        var echo=new AgentClient("Echo",shell,prefix+Convert.ToBase64String(Encoding.Unicode.GetBytes(
            "[Console]::OpenStandardInput().CopyTo([Console]::OpenStandardOutput())")));
        var sleeper=new AgentClient("Wait",shell,prefix+Convert.ToBase64String(Encoding.Unicode.GetBytes("Start-Sleep -Seconds 30")));
        var actual=(List<AgentClient>)agents.ItemsSource;
        var names=string.Join(", ",actual);
        agents.ItemsSource=new[]{echo,sleeper};
        agents.SelectedIndex=0;
        Select("work");
        const string request="中文 ' \" & | %temp% $(1+1)\n第二行";
        Run(Local.Data,false,request);
        if(agents.IsEnabled||!Busy)throw new Exception("selector not locked");
        for(int i=0;i<160&&Busy;i++)await Task.Delay(50);
        if(Busy||!log.Text.Contains("本次请求：\n"+request)||history.Count!=1)throw new Exception("stdin/reply: "+log.Text);
        agents.SelectedIndex=1;
        if(history.Count!=0||log.Text!="")throw new Exception("shared history");
        Run(Local.Data,false,"stop");
        await Task.Delay(350);Send();
        for(int i=0;i<80&&Busy;i++)await Task.Delay(50);
        if(Busy||!agents.IsEnabled||!log.Text.Contains("已停止"))throw new Exception("cancellation");
        agents.ItemsSource=actual;if(actual.Count>0)agents.SelectedIndex=0;
        Reset();Select("auto");
        return names;
    }
}
partial class Pet {
    async Task CheckAgents(string path){
        var names=await panel.CheckClients();
        tip.Hide();bubble.Hide();sprite.Set(0);StopMotion();
        using(var bridge=new AgentEvents("LilacDragon.Test.1",OnAgentEvent)){
            await Task.Run(()=>{
                string shell=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
                var ps=Local.Start(shell,"-NoProfile -NonInteractive -File \""+Path.Combine(Local.Root,"LilacEvent.ps1")+"\" start -Id qa -Text \"收到啦\" -TestPipe");
                using(var p=Process.Start(ps)){
                    if(!p.WaitForExit(8000)){Local.Kill(p);throw new Exception("pipe timeout");}
                    Require(p.ExitCode==0,"pipe: "+p.StandardError.ReadToEnd());
                }
            });
            await Task.Delay(160);
            Require(sprite.AutoTyping&&external.ContainsKey("qa")&&lead.Text=="收到啦","pipe delivery");
            Require(OnAgentEvent("start\tb\t")&&OnAgentEvent("cancel\tqa\t")&&ExternalBusy(TimeNow),"concurrent");
            Require(OnAgentEvent("think\tb\t")&&sprite.Row==6,"think");
            Require(OnAgentEvent("done\tb\t")&&sprite.Row==8&&!ExternalBusy(TimeNow),"celebrate");
            Require(!OnAgentEvent("done\tb\t")&&!OnAgentEvent("run\tc\tcalc")&&!OnAgentEvent("say\tc\t"+new string('x',81)),"invalid events");
            Require(OnAgentEvent("wave\tc\t")&&sprite.Row==3,"wave");
            Require(OnAgentEvent("start\tc\t")&&!ExternalBusy(TimeNow+1201),"stale task");
            Require(OnAgentEvent("start\td\t")&&OnAgentEvent("error\td\t")&&sprite.Row==6,"failed");
            Require(OnAgentEvent("heart\tc\t")&&sprite.Row==18,"heart");
        }
        sprite.Set(0);tip.Hide();bubble.Hide();
        File.WriteAllText(path+".agents","Detected: "+names+"\nPASS offline prompt, reply, cancellation, selector lock, history isolation, PS pipe, typing, concurrency, gestures, rejection, expiration");
    }
}
}
