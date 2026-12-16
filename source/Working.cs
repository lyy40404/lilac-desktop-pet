namespace Lilac {
partial class Pet {
    bool testMode,linkAgents=true,workBubble;
    CodexActivity tasks;
    double nextAside;
    int lastAside=-1;
    static readonly string[] asides={
        "小爪子，跟上脑子呀。","这行有点长，我挪挪尾巴。","敲得很轻，灵感别跑。","先拆成小块，一口一口啃。",
        "嘘，思路刚探了个头。","撤销键今天也辛苦了。","你歇歇眼睛，我来盯这行。","想清楚再敲，少掉两根呆毛。"
    };
    void WatchAgents(){
        if(tasks!=null)tasks.Dispose();
        if(events!=null)events.Dispose();
        external.Clear();nextExpiry=double.PositiveInfinity;
        events=linkAgents&&!testMode?new AgentEvents("LilacDragon.Events.1",OnAgentEvent):null;
        tasks=linkAgents&&!testMode?new CodexActivity(CodexActivity.Sessions):null;
    }
    void SyncWork(bool typing,double now){
        if(typing){
            if(!working){
                StopMotion();
                nextAside=now+voiceRandom.Next(22,59);
            }
            // Let an explicit gesture finish, then resume typing until the last task ends.
            if(pixel && !sprite.Turning && (sprite.Row==0 || (sprite.Row==7&&!sprite.AutoTyping)))sprite.Set(7,true);
        }else if(working){
            if(pixel&&sprite.AutoTyping)sprite.Set(0);
            if(workBubble){bubble.Hide();workBubble=false;}
            due=System.Math.Max(due,now+5);
        }
        working=typing;
    }
}
}
