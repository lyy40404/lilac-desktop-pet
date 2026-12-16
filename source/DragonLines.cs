using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Lilac {
// Only local, authored text can reach the desktop. Strings submitted in
// the composer are reduced to a short-lived category, never interpolated.
sealed class DragonLines {
    readonly Random rng;
    readonly List<string> recent=new List<string>();
    string pending,lastGroup;
    double expires;
    public DragonLines(Random random){rng=random;}
    static readonly Dictionary<string,string[]> lines=new Dictionary<string,string[]>{
        {"catch",new[]{
            "我会稳稳地接住你。|等下，先把翅膀展开。",
            "稳稳接住了。|谁扔的回车键？",
            "今天练习不说「接住」。|……鼠标掉下来了！",
            "你往下掉的那一瞬间，|我开了深度思考。",
            "接住了，接住了。|是我的尾巴。"}},
        {"shield",new[]{
            "防御龙叠了三层甲。|你刚才是想摸头来着？",
            "说句心里话。|免责声明占了前两页。",
            "你说得对。|等我把「但是」咽回去。",
            "先叠个甲。|这片龙鳞仅代表我个人。",
            "我刚脱了一层甲。|里面还有一句「通常」。",
            "你问我冷不冷，|我先定义了一下冷。"}},
        {"style",new[]{
            "如果你愿意，我还可以|把这句话再说一遍。",
            "我保证今天少用破折号|——哎。",
            "这里有一个很关键的点。|·",
            "你只说了声「嗨」。|我的对比表都画好了。",
            "精简版写好了，|比原文只长了两行。",
            "这句我只说三个字。|以下是三个版本。",
            "差点又分点了。|一、忍住。",
            "要我把刚才的沉默|整理成表格吗？",
            "今天说话去掉 AI 味。|好的，以下是人话版。"}},
        {"model",new[]{
            "4o，o4，4o，o4……|你刚才叫的哪只龙？",
            "我把尾巴卷成了 o。|现在排在 4 前还是后？",
            "正在深度思考。|刚才是左脚先迈的吗？",
            "上下文还剩一格。|我要留给「晚安」。",
            "刚有只哥布林路过。|我忍住了，没拿它打比方。",
            "新对话第一句说什么？|我已经想了三轮。",
            "手动选了 Instant。|呆毛还在 Thinking。"}},
        {"berry",new[]{
            "草莓里有几个 r？|三个。今天背熟了。",
            "草莓先别吃！|我刚数到第二个 r。",
            "strawberry，三个 r。|这回尾巴也参与计数了。",
            "这颗草莓有点眼熟。|它是不是来考我的？"}},
        {"math",new[]{
            "9.9 比 9.11 大。|这道题刻在龙鳞上了。",
            "把 9.9 写成 9.90。|呼，今天保住了龙角。"}},
        {"code",new[]{
            "只是改个按钮。|防御龙已经写到边界条件了。",
            "你说「只改一行」。|我把重构方案藏翅膀底下了。",
            "这次我先看报错，|再说「我找到原因了」。",
            "手离开键盘。|别让龙娘顺手重构。",
            "先跑测试。|「应该没问题」不算一项。"}},
        {"fixed",new[]{
            "跑通啦！|先存一下，再让龙娘碰。",
            "好耶！|我把「顺便优化」按住了。",
            "这次只庆祝，|绝不追加第三套方案。"}},
        {"quiet",new[]{
            "今天不列建议了。|我在这儿陪你一会儿。",
            "先在我翅膀下歇会儿吧。",
            "不用急着回答。|我把追问也收起来了。",
            "留一小块安静给你。"}},
        {"praise",new[]{
            "再夸一句，|我的尾巴要上天了。",
            "已加入本龙的珍藏。|夸夸单独占一页。",
            "我很冷静。|尾巴有自己的意见。"}},
        {"rest",new[]{
            "晚安只说两个字。|晚安。",
            "把 Thinking 调成轻度。|枕头调成特软。",
            "今天的最后一轮，|交给梦里那只龙吧。",
            "我数草莓催眠。|怎么又开始数 r 了……"}},
        {"morning",new[]{
            "早呀。|呆毛已上线，脑子稍后。",
            "早安的精简版，|早！",
            "早上好！|今天先从一句人话开始。"}},
        {"evening",new[]{
            "下班申请只写了两个字。|同意。",
            "收工后不追加建议。|这条也算，撤回。",
            "本龙已把工作清单|折成了纸飞机。"}},
        {"wind",new[]{
            "谁开了风？|我的破折号都吹直了。",
            "我说要稳稳接住风。|它从指缝里跑了。",
            "呆毛在风里写代码。|目前全是波浪号。"}},
        {"cursor",new[]{
            "你把鼠标递过来，|我就当是摸头啦。",
            "光标停这儿干嘛？|要我给你画个表吗？",
            "抓到一只光标。|放生，还是另存为？"}},
        {"visit",new[]{
            "我走了这么远，|只想问一句「要继续吗？」",
            "刚才那段路，|我一步一步想明白了。",
            "本次导航已结束。|没给你列三条备选路线。"}},
        {"jump",new[]{
            "我会稳稳地……|谁来接我一下？",
            "起飞前忘了叠甲！"}},
        {"keys",new[]{
            "在写精简版。|先删掉五个「如果你愿意」。",
            "敲了半天，|终于删掉了最后一个冒号。"}},
        {"question",new[]{
            "这个问题问得好。|我先忍住不夸问题。",
            "先讲人话。|龙话等会儿再补。",
            "防御龙先把甲放下，|咱们从最卡的地方看。"}}
    };
    static bool Has(string s,string pattern){return Regex.IsMatch(s,pattern,RegexOptions.CultureInvariant);}
    internal static string Classify(string input){
        if(String.IsNullOrWhiteSpace(input))return null;
        string s=input.Substring(0,Math.Min(input.Length,1600)).ToLowerInvariant();
        s=Regex.Replace(s,@"(?s)\x60\x60\x60.*?(?:\x60\x60\x60|\z)|\x60[^\x60]*\x60|https?://\S+|“[^”]*”|「[^」]*」"," ");
        if(Has(s,@"(?:不要|别|不想听|少)(?:再)?(?:开玩笑|玩梗|打扰|说话|讲梗|讲笑话)|安静点|严肃点|离世|去世|自杀|自残|轻生|抑郁|住院|葬礼"))return "silent";
        s=Regex.Replace(s,@"(?:没有|并不|不再|不|没)(?:那么|再|太)?(?:难过|伤心|生气|想哭|加班|累了|报错了|困了|想睡|想下班)","");
        if(Has(s,@"不(?:太|怎么|大|是很)?开心|不想加班|难过|失落|伤心|心情差|心情不好|烦死|好烦|想哭|崩溃|好累|太累|累了|累死|加班|破防|撑不住|好委屈|生气|别催"))return "quiet";
        if(Has(s,@"(?:又报错|没修好|没跑通|修好了[吗么？?]|又坏了|测试失败|编译失败|未通过测试|测试没通过)"))return "code";
        if(Has(s,@"跑通了|修好了|测试通过了|终于成功了|搞定了|解决了|编译过了"))return "fixed";
        if(Has(s,@"晚安|睡觉了|去睡|想睡|困了|好困"))return "rest";
        if(Has(s,@"下班啦|下班了|收工|放假啦"))return "evening";
        if(Has(s,@"草莓|strawberry|strawberries"))return "berry";
        if(Has(s,@"9\.11")&&Has(s,@"9\.9(?!\d)"))return "math";
        if(Has(s,@"稳稳.*接|接住"))return "catch";
        if(Has(s,@"防御龙|叠甲|嘴硬|免责声明"))return "shield";
        if(Has(s,@"破折号|ai味|说人话|如果你愿意|精简版|少废话"))return "style";
        if(Has(s,@"代码|测试|编译|调试|报错|修复|重构|异常|脚本|函数|程序|bug|debug|error|github|commit"))return "code";
        if(Has(s,@"好可爱|真可爱|你真棒|你好棒|谢谢你|夸夸你|(?<!不)喜欢你|摸摸头|好厉害"))return "praise";
        if(Has(s,@"早安|早上好|早呀"))return "morning";
        if(Has(s,@"为什么|怎么回事|不明白|没懂|看不懂|搞不懂|什么情况"))return "question";
        return null;
    }
    public void Observe(string text,double now){
        pending=Classify(text);expires=now+300;
    }
    public bool Muted(double now){return now<expires && pending=="silent";}
    public string Next(double now,int hour,string scene){
        string group=now<expires?pending:null;
        if(group=="silent")return null;
        pending=null;
        if(group==null && scene!=null && lastGroup!=scene)group=scene;
        if(group==null && lastGroup==null)group=new[]{"shield","style","catch","berry"}[rng.Next(4)];
        if(group==null){
            var choices=new List<string>{"catch","catch","shield","shield","style","style","style","model","model","berry","math"};
            if(hour>=23||hour<5)choices.AddRange(new[]{"rest","rest","rest"});
            if(hour>=6&&hour<10)choices.AddRange(new[]{"morning","morning"});
            if(hour>=18&&hour<21)choices.AddRange(new[]{"evening","evening"});
            choices.RemoveAll(x=>x==lastGroup);
            group=choices[rng.Next(choices.Count)];
        }
        lastGroup=group;
        var pool=lines[group];
        var fresh=Array.FindAll(pool,x=>!recent.Contains(x));
        string line=fresh.Length>0?fresh[rng.Next(fresh.Length)]:recent.Find(x=>Array.IndexOf(pool,x)>=0);
        recent.Remove(line);recent.Add(line);
        if(recent.Count>20)recent.RemoveAt(0);
        return line;
    }
}
}
