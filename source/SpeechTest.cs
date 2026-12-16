using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
namespace Lilac {
partial class Pet {
    async Task TestSpeech(string path){
        string[,] cases={
            {"你好可爱","praise"},{"我今天不开心","quiet"},{"我有点累了，可是终于跑通了","quiet"},
            {"我不加班，收工了","evening"},{"讲个草莓的梗","berry"},{"这个 bug 修好了","fixed"},
            {"你先看代码，好像又报错了","code"},{"修好了？","code"},{"「加班」这个词是什么意思",null},
            {"不要玩梗","silent"},{"我不喜欢你",null},{"不想加班","quiet"},{"9.9 和 9.11 谁大","math"},{"刚才为什么没接住","catch"},
            {"防御龙你又叠甲了","shield"},{"去掉破折号","style"},{"晚安啦","rest"},{"",""}
        };
        for(int i=0;i<cases.GetLength(0);i++)
            if((DragonLines.Classify(cases[i,0])??"")!=(cases[i,1]??""))throw new Exception("Context "+i);
        var test=new DragonLines(new Random(48));
        string prev="";
        for(int i=0;i<1500;i++){
            string text=test.Next(i*200,i%24,null);
            if(text==prev || String.IsNullOrWhiteSpace(text) || text.Split('|').Length>2)throw new Exception("Line pool");
            prev=text;
        }
        test.Observe("严肃点",0);
        if(test.Next(299,12,null)!=null||test.Next(301,12,null)==null)throw new Exception("Mute interval");
        panel.Win.Hide();StopMotion();tip.Hide();sprite.Set(0);
        activity=Activity.Stay;due=TimeNow+90;
        remarks=false;remarkAfter=0;UpdateSpeech(TimeNow);
        if(bubble.IsVisible)throw new Exception("Disabled");
        remarks=true;
        NoticeText("能不能把 GPT 的破折号去掉");
        menuOpen=true;
        if(Talk(TimeNow,false,null))throw new Exception("Menu");
        menuOpen=false;
        UpdateSpeech(TimeNow);
        if(!bubble.IsVisible || remarkAfter-TimeNow<179 || remarkAfter-TimeNow>301)throw new Exception("Auto");
        ShowLine("你说得对。|等我把「但是」咽回去。",TimeNow);
        await Task.Delay(350);
        if(!bubble.IsVisible || bubble.ActualWidth>295 || bubble.ActualHeight>106)throw new Exception("Layout "+bubble.ActualWidth+" x "+bubble.ActualHeight);
        var target=new RenderTargetBitmap(528,624,144,144,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();
        using(var c=visual.RenderOpen()){
            c.DrawRectangle(new SolidColorBrush(Color.FromRgb(189,211,212)),null,new Rect(0,0,352,416));
            c.DrawRectangle(new VisualBrush(card),null,new Rect((352-bubble.ActualWidth)/2,18,bubble.ActualWidth,bubble.ActualHeight));
            c.DrawRectangle(new VisualBrush(body),null,new Rect((352-actor.Width)/2,18+bubble.ActualHeight-imageHeight*.085,actor.Width,actor.Height));
        }
        target.Render(visual);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(target));
        using(var stream=File.Create(path+".bubble.png"))png.Save(stream);
        double x=actor.Left,y=actor.Top;
        foreach(double point in new[]{area.Left,area.Right}){
            actor.Top=area.Top;actor.Left=point-actor.Width/2;Clamp();
            ShowLine("我会稳稳地接住你。|等下，先把翅膀展开。",TimeNow);
            if(bubble.Left<area.Left-1 || bubble.Left+bubble.ActualWidth>area.Right+1 ||
                bubble.Top<actor.Top+imageHeight || bubble.Top+bubble.ActualHeight>area.Bottom+1)
                throw new Exception("Bubble edge");
        }
        actor.Left=x;actor.Top=y;
        UpdateSpeech(vanish+.1);
        if(bubble.IsVisible||Talk(TimeNow,false,null))throw new Exception("Cooldown");
        if(!Talk(TimeNow,true,"jump"))throw new Exception("Manual");
        Say("状态提示");
        if(bubble.IsVisible||Talk(TimeNow,true,null))throw new Exception("Status");
        tip.Hide();remarkAfter=TimeNow+400;
        File.WriteAllText(path+".talk","18 contexts, 1500 picks, expiry, opt-out, menu, auto, size, edges, timeout, cooldown, manual and priority OK");
    }
}
}
