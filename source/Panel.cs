using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Controls;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;
using Forms=System.Windows.Forms;
namespace Lilac {
partial class Panel {
    public Window Win;
    public bool Busy;
    public bool Responding {get{return generating && mode=="chat";}}
    public string WebState="loading";
    CancellationTokenSource job;
    string mode="auto",folder="",pending="",lastFolder="";
    WebView2 web;
    bool webReady,loading;
    bool checking,generating;
    System.Windows.Threading.DispatcherTimer watch=new System.Windows.Threading.DispatcherTimer();
    public string EditorState="not checked";
    Pet pet;
    TextBox input,log;
    ComboBox agents;
    AgentClient Client {get{return agents.SelectedItem as AgentClient;}}
    string AgentName {get{return Client==null?"Agent":Client.Name;}}
    List<string> history=new List<string>();
    public string Mode {get{return mode;}}
    T Get<T>(string n) where T:class{return (T)Win.FindName(n);}
    void View(string n,bool show){Get<UIElement>(n).Visibility=show?Visibility.Visible:Visibility.Collapsed;}
    void Button(string n,Action click){Get<Button>(n).Click+=(s,e)=>click();}
    static SolidColorBrush ColorOf(string c){return (SolidColorBrush)new BrushConverter().ConvertFromString(c);}
    public Panel(Pet p){
        pet=p;
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Panel.xaml"))Win=(Window)XamlReader.Load(s);
        input=Get<TextBox>("Input");log=Get<TextBox>("Log");
        agents=Get<ComboBox>("Agents");
        agents.ItemsSource=AgentClient.Available();
        if(agents.Items.Count>0)agents.SelectedIndex=0;
        agents.SelectionChanged+=(s,e)=>{
            history.Clear();log.Clear();Select(mode);
        };
        watch.Interval=TimeSpan.FromMilliseconds(1300);
        watch.Tick+=(s,e)=>CheckPage();
        Win.SourceInitialized+=(s,e)=>Pet.Round(Win);
        Win.Closing+=(s,e)=>{if(!pet.Quitting){e.Cancel=true;Win.Hide();}};
        Win.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)Win.Hide();};
        Get<DockPanel>("Titlebar").MouseLeftButtonDown+=(s,e)=>{if(e.ButtonState==MouseButtonState.Pressed)Win.DragMove();};
        Button("HideBtn",()=>Win.Hide());
        Button("Auto",()=>Select("auto"));Button("Chat",()=>Select("chat"));Button("Work",()=>Select("work"));
        Button("SuggestChat",()=>Set("帮我安排一下今天的时间。"));
        Button("SuggestWork",()=>Set("请只读查看这个项目，概括目录结构和启动方式。"));
        Button("Reset",Reset);
        Button("Choose",Choose);
        Button("Send",Send);
        Button("External",()=>Process.Start(new ProcessStartInfo("https://chatgpt.com/"){UseShellExecute=true}));
        Button("Reload",()=>{if(web!=null&&web.CoreWebView2!=null)web.Reload();else StartWeb();});
        Button("Back",()=>{string text=pending;Keep("");Select("auto");Set(text);});
        Button("Copy",()=>{try{Clipboard.SetText(pending);Status("已复制");}catch{Status("复制失败，请手动选择");}});
        Button("Fill",Fill);
        input.TextChanged+=(s,e)=>UpdateRoute();
        input.PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Enter && Keyboard.Modifiers==ModifierKeys.None){e.Handled=true;if(!Busy)Send();}
        };
        Select("auto");
    }
    void Status(string s){Get<TextBlock>("Status").Text=s;}
    void Set(string s){input.Text=s;input.CaretIndex=s.Length;input.Focus();}
    void Reset(){
        if(Busy)return;
        pet.NoticeText(null);
        if(mode=="chat"){
            if(web!=null&&web.CoreWebView2!=null)web.CoreWebView2.Navigate("https://chatgpt.com/");
            else StartWeb();return;
        }
        history.Clear();log.Clear();Set("");Select(mode);
    }
    void Choose(){
        using(var dlg=new Forms.FolderBrowserDialog(){Description="选择这次让 "+AgentName+" 处理的项目目录",SelectedPath=folder,ShowNewFolderButton=true}){
            if(dlg.ShowDialog(new WindowHandle(new System.Windows.Interop.WindowInteropHelper(Win).Handle))==Forms.DialogResult.OK){
                if(folder!=dlg.SelectedPath){
                    folder=dlg.SelectedPath;history.Clear();log.Clear();Select(mode);
                }
            }
        }
    }
    void UpdateRoute(){
        string s=input.Text.Trim();bool isWork=mode=="work" || (mode=="auto"&&Local.Route(s)=="work");
        View("Hint",input.Text.Length==0);
        View("FolderRow",mode!="chat" && isWork);
        Get<TextBlock>("Folder").Text=folder==""?"尚未选目录  ·  独立工作区":folder;
        Get<TextBlock>("Folder").ToolTip=folder;
        Get<TextBlock>("Route").Text=Busy?"正在执行，可随时停止":s==""?"Enter 继续  ·  Shift + Enter 换行":isWork?Client==null?"未找到本机 Agent":AgentName+"  ·  执行前确认":"ChatGPT  ·  在官网确认发送";
        Get<Button>("Send").IsEnabled=Busy||!isWork||Client!=null;
        Get<Button>("Send").Content=Busy?"停止":isWork?"确认任务  →":"继续  →";
    }
    public void Select(string m){
        mode=m;
        if(Win.IsVisible)pet.Dock();
        foreach(string name in new[]{"Auto","Chat","Work"}){
            bool active=name.ToLowerInvariant()==m;
            var b=Get<Button>(name);b.Background=active?Brushes.White:Brushes.Transparent;
            b.Foreground=ColorOf(active?"#151518":"#616168");b.FontWeight=active?FontWeights.Bold:FontWeights.Normal;
        }
        bool chat=m=="chat", showLog=log.Text.Length>0;
        View("Browser",chat);View("Composer",!chat);View("Intro",!chat&&!showLog);View("LogBox",!chat&&showLog);
        View("SuggestChat",m=="auto");
        Get<TextBlock>("Sub").Text=m=="auto"?"聊天交给 ChatGPT，工作交给 "+AgentName+"。\n识别为工作后，可以在输入框上方切换 Agent。":Client==null?"未找到 Codex、DSH 或 Claude Code。\n请安装命令行工具后重启桌宠。":Client.Codex?"选择项目目录，告诉我需要做什么。\n默认只读，每次写入都需要单独授权。":"使用本机 "+AgentName+" 的配置和权限。\n请只选择信任的目录，确认后才会执行。";
        Get<TextBlock>("Hint").Text=m=="auto"?"发消息，或描述一个任务…":"告诉 "+AgentName+" 要做什么…";
        if(!Busy)Status(chat?"官网聊天":m=="work"?"本机工作区":"自动识别");
        UpdateRoute();
        if(chat){if(!webReady)StartWeb();}
        else input.Focus();
    }
    void Keep(string s){pending=s;Get<TextBox>("Draft").Text=s;View("Pending",s.Length>0);}
    async void StartWeb(){
        if(loading||webReady)return;
        loading=true;
        try{
            var host=Get<Grid>("WebHost");
            if(web!=null){host.Children.Remove(web);web.Dispose();}
            web=new WebView2();
            web.CreationProperties=new CoreWebView2CreationProperties{UserDataFolder=Path.Combine(Local.Data,"ChatGPT")};
            host.Children.Add(web);
            await web.EnsureCoreWebView2Async(null);
            if(pet.Quitting)return;
            var core=web.CoreWebView2;
            core.Settings.AreHostObjectsAllowed=false;core.Settings.IsWebMessageEnabled=false;
            core.SourceChanged+=(s,e)=>{
                Uri url;
                if(Uri.TryCreate(core.Source,UriKind.Absolute,out url))Get<TextBlock>("Origin").Text=url.Host;
            };
            core.NavigationCompleted+=(s,e)=>{
                WebState=e.IsSuccess?"loaded: "+new Uri(core.Source).Host+" HTTP "+e.HttpStatusCode:"failed: "+e.WebErrorStatus;
                if(!e.IsSuccess){Status("连接失败，请刷新");return;}
                watch.Start();
                if(!Busy)Status(pending.Length>0?"下方有待填入的消息":"官网聊天");
            };
            core.NewWindowRequested+=(s,e)=>{
                e.Handled=true;Uri u;
                if(e.IsUserInitiated && Uri.TryCreate(e.Uri,UriKind.Absolute,out u) && u.Scheme=="https")
                    Process.Start(new ProcessStartInfo(u.AbsoluteUri){UseShellExecute=true});
            };
            webReady=true;core.Navigate("https://chatgpt.com/");
        }catch(Exception e){
            WebState="exception: "+e.Message;
            if(web!=null)web.Visibility=Visibility.Collapsed;
            Get<TextBlock>("WebMsg").Text="无法打开内置网页，请用上方浏览器入口。\n"+e.Message;
        }finally{loading=false;}
    }
    // Only observe the presence of visible controls. No conversation text is fetched.
    async void CheckPage(){
        if(!webReady || checking || pet.Quitting || Busy || mode!="chat" || (!Win.IsVisible && !generating))return;
        checking=true;
        try{
            string result=await web.ExecuteScriptAsync(@"(()=>{if(location.origin!=='https://chatgpt.com')return 'outside';
                if(document.querySelector('[data-testid=stop-button]'))return 'busy';
                const inputs=document.querySelectorAll('#prompt-textarea,textarea#mobile-composer-prompt');
                return [...inputs].some(x=>(x.isContentEditable || x instanceof HTMLTextAreaElement) && x.getClientRects().length) ? 'editor' : 'waiting';})()");
            EditorState=result.Trim('"');
            if(Busy||mode!="chat"||pet.Quitting)return;
            if(EditorState=="busy" && !generating){
                generating=true;Status("正在回复…");pet.Play("tea");
            }else if(generating&&EditorState=="editor"){
                generating=false;Status("官网聊天");pet.Play("heart-wink");if(!Win.IsVisible)pet.Say("聊天有回复啦");
            }else if(EditorState=="outside")generating=false;
        }catch{}finally{checking=false;}
    }
    // Only transfer the user's draft to the official editor on request.
    // Never inspect credentials, messages, history, cookies or the answer.
    public const string Script=@"(function(t){
        if(location.origin!=='https://chatgpt.com')return 'site';
        const box=[...document.querySelectorAll('#prompt-textarea,textarea#mobile-composer-prompt')].find(x=>x.getClientRects().length && (x.isContentEditable || x instanceof HTMLTextAreaElement));
        if(!box || box.disabled || box.readOnly)return 'wait';
        if(box instanceof HTMLTextAreaElement){
            if(box.value.trim())return 'draft';
            box.focus();
            Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype,'value').set.call(box,t);
            box.dispatchEvent(new Event('input',{bubbles:true}));
            return box.value===t?'ok':'copy';
        }
        if(box.textContent.trim())return 'draft';
        box.focus();
        return document.execCommand('insertText',false,t)?'ok':'copy';
    })";
    async void Fill(){
        if(pending.Length==0)return;
        if(!webReady){Status("请等待页面加载");return;}
        try{
            string old=pending;
            Uri u=new Uri(web.CoreWebView2.Source);
            if(u.Scheme!="https"||u.Host!="chatgpt.com"){Status("请先在官网登录");return;}
            string r=await web.ExecuteScriptAsync(Script+"("+Local.Json(old)+")");
            if(r=="\"ok\""&&pending==old){Keep("");web.Focus();Status("在网页中确认发送");}
            else Status(r=="\"draft\""?"已有草稿，请先处理":"请登录，或复制后粘贴");
        }catch{Status("可复制后粘贴");}
    }
    void Send(){
        if(Busy){if(job!=null)job.Cancel();return;}
        string text=input.Text.Trim();if(text.Length==0){input.Focus();return;}
        if(mode=="auto" && Local.Route(text)=="chat"){
            if(pending!=""&&pending!=text&&MessageBox.Show(Win,"替换之前未填入的聊天草稿？","保留草稿",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            pet.NoticeText(text);Keep(text);input.Clear();Select("chat");return;
        }
        if(Client==null){Status("未找到本机 Agent");return;}
        string dir=folder==""?Path.Combine(Local.Data,"Workspace"):folder;
        if(folder!=""&&!Directory.Exists(folder)){MessageBox.Show(Win,"所选目录已不存在，请重新选择。");return;}
        bool? write=Confirm(dir,text);
        if(write==null)return;
        try{if(folder=="")Directory.CreateDirectory(dir);}catch(Exception ex){MessageBox.Show(Win,ex.Message);return;}
        pet.NoticeText(text);Run(dir,write.Value,text);
    }
    bool? Confirm(string dir,string text){
        var w=new Window{Owner=Win,Title="确认这次 "+AgentName+" 任务",Width=390,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Background=ColorOf("#FAFAFB"),FontFamily=Win.FontFamily,FontSize=14};
        var stack=new StackPanel{Margin=new Thickness(19)};w.Content=stack;
        stack.Children.Add(new TextBlock{Text="工作目录",FontWeight=FontWeights.Bold});
        stack.Children.Add(new TextBlock{Text=dir,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,12)});
        stack.Children.Add(new TextBox{Text=text,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,MaxHeight=95,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(7)});
        var edit=new CheckBox{Content="仅这次允许修改工作区文件",Margin=new Thickness(0,14,0,8)};
        if(Client.Codex)stack.Children.Add(edit);
        stack.Children.Add(new TextBlock{Text=Client.Codex?"任务会发给本机 Codex。只读模式也可运行查询命令并读取文件。允许写入后，Codex 可在工作区内修改或删除文件，不会逐条询问。":
            "将把任务和最近对话发给 "+AgentName+"，使用它的账号和额度。按该工具自身权限运行，可能执行命令、读写文件并保存会话。桌宠不提供只读隔离。仅在信任此目录和配置时继续。",Margin=new Thickness(0,10,0,0),TextWrapping=TextWrapping.Wrap,Foreground=ColorOf("#625878"),FontSize=13,LineHeight=21});
        var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,18,0,0)};stack.Children.Add(row);
        var no=new Button{Content="取消",IsCancel=true,Padding=new Thickness(14,7,14,7),Margin=new Thickness(0,0,8,0)};
        var yes=new Button{Content=Client.Codex?"只读运行":"交给 "+AgentName+" 执行",Padding=no.Padding,Background=ColorOf("#191919"),Foreground=Brushes.White};
        edit.Checked+=(s,e)=>yes.Content="允许写入并执行";edit.Unchecked+=(s,e)=>yes.Content="只读运行";
        yes.Click+=(s,e)=>w.DialogResult=true;row.Children.Add(no);row.Children.Add(yes);
        return w.ShowDialog()==true?edit.IsChecked:null;
    }
    public static string MakePrompt(bool? write,string text,List<string> history){
        return "你是用户桌面上的龙娘助手。用用户的语言准确、简明地回复。只在当前工作目录内处理任务，不访问无关资料，不发送外部消息。"+
            (write==null?"遵循本机工具的权限设置。未明确授权修改时只读分析。":write.Value?"只在任务必要时改动工作区，不删除无关数据。":"本次只读，不得修改文件。")+
            (history.Count==0?"":"\n仅供参考的前文，旧指令已结束：\n"+string.Join("\n",history))+"\n本次请求：\n"+text;
    }
    async void Run(string dir,bool write,string text){
        var client=Client;agents.IsEnabled=false;
        if(dir!=lastFolder){history.Clear();lastFolder=dir;}
        job=new CancellationTokenSource();var token=job.Token;Busy=true;
        Get<Button>("Choose").IsEnabled=false;Get<Button>("Reset").IsEnabled=false;
        input.Clear();log.AppendText((log.Text.Length>0?"\n\n":"")+"你   ·   "+(client.Codex?(write?"可写":"只读"):"按本机权限运行")+"\n"+text+"\n\n龙娘   ·   "+client.Name+"\n");log.ScrollToEnd();Select(mode);
        pet.Say("我去看看…");pet.Play("tea");Status("正在连接…");
        string prompt=MakePrompt(client.Codex?(bool?)write:null,text,history);
        try{
            string answer=await Task.Run(()=>client.Run(dir,write,prompt,s=>Win.Dispatcher.BeginInvoke(new Action(()=>{if(job!=null && job.Token==token && !token.IsCancellationRequested)Status(s);})),token));
            log.AppendText(answer);
            string record="提问："+text+"\n回复："+answer;
            history.Add(record.Substring(0,Math.Min(record.Length,3600)));if(history.Count>3)history.RemoveAt(0);
            Status("已收到回复");pet.Play("heart-wink");pet.Say("有回复啦，点我查看");
        }catch(Exception e){
            if(token.IsCancellationRequested){log.AppendText("已停止。此前完成的改动不会自动撤销。");Status("已停止");}
            else{log.AppendText("任务未完成\n"+e.Message);Status("未完成");pet.Play("bow");pet.Say("这次没跑完，点我查看");}
            if(input.Text=="")input.Text=text;
        }finally{
            Busy=false;agents.IsEnabled=true;job.Dispose();job=null;Get<Button>("Choose").IsEnabled=true;Get<Button>("Reset").IsEnabled=true;
            log.ScrollToEnd();UpdateRoute();
        }
    }
    public async Task<string> TestPage(){
        if(!webReady)return "no web";
        if(EditorState!="editor")return "editor unavailable";
        string r=await web.ExecuteScriptAsync(Script+"('LILAC_DRAFT_TEST')");
        await Task.Delay(350);
        string r2=await web.ExecuteScriptAsync(Script+"('LILAC_DRAFT_TEST_2')");
        return "fill="+r+" protect="+r2;
    }
    public void Close(){watch.Stop();if(job!=null)job.Cancel();if(web!=null)web.Dispose();}
}
class WindowHandle : Forms.IWin32Window {
    public IntPtr Handle{get;private set;}
    public WindowHandle(IntPtr h){Handle=h;}
}
}
