using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

public partial class Darwin : Window {
    readonly SolidWorksLink link=new SolidWorksLink();
    Book demo=new Book(),live=new Book();
    Book Data {get{return link.Connected?live:demo;}}
    Profile P {get{return Data.Profiles[mode];}}
    Tool[] Tools {get{return Catalog.Sets[mode];}}
    static string Folder=AppDomain.CurrentDomain.BaseDirectory;
    static string backup=Path.Combine(Folder,"restore-toolbars.txt");
    static string data=Path.Combine(Folder,"usage.json");
    bool ready=true,readOnly,testing;
    int mode,tab,offer=-1;
    string[] tabs={"Focus","All tools","Evidence","Lab"};
    StackPanel content=new StackPanel(),heading=new StackPanel(),bottom=new StackPanel();
    ScrollViewer scroll;
    TextBlock message;
    DispatcherTimer timer=new DispatcherTimer();
    Dictionary<int,Button> displayed=new Dictionary<int,Button>();
    TextBox search;
    int lastTrial=6;
    bool irregular;

    [STAThread] public static int Main(string[] args){
        if(args.Length>0 && args[0]=="--test")return Verify(args[1]);
        if(args.Length>0 && args[0]=="--probe")return Probe(args[1]);
        bool first;
        using(var mutex=new System.Threading.Mutex(true,"Local\\DarwinSw2025Palette",out first)){
            if(!first){MessageBox.Show("Close the previous Darwin window, then reopen Darwin Sync. Leave SOLIDWORKS open.");return 0;}
            try{return new Application().Run(new Darwin(false));}
            catch(Exception ex){MessageBox.Show(ex.Message,"Darwin");return 1;}
        }
    }
    public Darwin(bool test){
        testing=test;Title="Darwin Sync   /   SOLIDWORKS 2025";
        Width=468;MinWidth=435;Height=Math.Min(760,SystemParameters.WorkArea.Height-16);
        MinHeight=490;MaxWidth=720;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Background=B(bg);Foreground=B(ink);FontFamily=new FontFamily("Segoe UI");
        UseLayoutRounding=true;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        var root=new DockPanel{Margin=M(16,12,16,12)};
        DockPanel.SetDock(heading,Dock.Top);root.Children.Add(heading);
        DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);
        scroll=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Padding=M(0,0,2,0)};
        root.Children.Add(scroll);Content=root;
        message=Txt("",12,blue);message.MinHeight=26;message.Margin=M(3,5,3,4);
        if(!test && File.Exists(data))try{live=Book.Read(data);}catch{readOnly=true;}
        link.Opened=id=>{
            int m=mode;
            if(!ready)return;
            Dispatcher.BeginInvoke(new Action(()=>{
                if(!link.Connected)return;
                int i=Array.FindIndex(Catalog.Sets[m],t=>t.Id==id);
                if(i<0)return;
                live.Profiles[m].Log(m,i,new int[0],-1);
                Save();
                Say("Observed   /   "+Catalog.Sets[m][i].Name+"   ·   native command opened");
                if(mode==m&&tab!=1)Draw(false);
            }));
        };
        timer.Interval=TimeSpan.FromMilliseconds(1250);
        timer.Tick+=(s,e)=>{if(!changing&&WindowState!=WindowState.Minimized)Sync();};
        StateChanged+=(s,e)=>{if(WindowState!=WindowState.Minimized&&link.Connected)Sync();};
        Closing+=(s,e)=>{timer.Stop();if(link.Connected)Disconnect();};
        PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Escape){Go(0);e.Handled=true;}
            if(e.Key==Key.K && Keyboard.Modifiers==ModifierKeys.Control && ready){Go(1);search.Focus();e.Handled=true;}
        };
        Say("Sandbox   /   Try commands here without changing any CAD files.");
        Draw();
    }
    void Say(string s){message.Text=s;}
    void Save(){
        if(testing||!link.Connected)return;
        if(readOnly){Say("History file unreadable. This session is in memory only.");return;}
        try{live.Save(data);}catch{Say("Could not save usage.json. Changes are in memory only.");}
    }
    void Connect(){
        if(link.Connected){Disconnect();return;}
        try{
            link.Connect();ready=false;
            Say(link.Watching?"Connected   /   Listening for supported command opens.":"Connected   /   Palette learning only. Native events unavailable.");
            timer.Start();Sync();Draw();
            if(File.Exists(backup))Say("A toolbar backup exists. Use Restore bars to return to the saved layout.");
        }catch(Exception ex){
            link.Disconnect();timer.Stop();ready=true;
            Say(ex is InvalidOperationException?ex.Message:"Open SOLIDWORKS 2025, wait for startup, then click Connect again.");
            Draw();
        }
    }
    void Disconnect(){
        timer.Stop();Save();
        bool ok=true;
        if(File.Exists(backup))try{link.Restore(backup);}catch{ok=false;}
        link.Disconnect();ready=true;mode=0;tab=0;
        Say(ok?"Disconnected   /   Sandbox history is separate.":"Toolbar backup kept. Reconnect to restore the saved bars.");
        Draw();
    }
    void Sync(){
        if(!link.Connected)return;
        try{
            int m=link.Context();
            if(m<0){if(ready||message.Text.IndexOf("Open a part")<0){
                ready=false;Say("Open a part, assembly or drawing in SOLIDWORKS.");Draw();}return;}
            if(!ready||mode!=m){mode=m;ready=true;tab=0;Say("Connected   /   "+Catalog.Modes[m]+"   ·   Click a tool to start it in SOLIDWORKS.");Draw();}
            else RefreshNative();
        }catch(System.Runtime.InteropServices.COMException ex){
            Enabled(new int[0]);Block("SOLIDWORKS is busy.");
            if(ex.ErrorCode==unchecked((int)0x80010108)||ex.ErrorCode==unchecked((int)0x800706ba)){
                Disconnect();Say("SOLIDWORKS closed. Reconnect when ready.");
            }else Say("SOLIDWORKS is busy. Waiting for an available document.");
        }catch{Enabled(new int[0]);Block("Cannot read document context. Try reconnecting.");}
    }
    void Bars(){
        try{
            if(File.Exists(backup)){link.Restore(backup);Say("Restored saved toolbar visibility.");}
            else{
                var ids=link.Visible();
                if(ids.Length==0){Say("No supported classic bars are visible. The CommandManager stays available.");return;}
                if(MessageBox.Show(this,"Temporarily hide these classic toolbars?\n\n"+SolidWorksLink.Names(ids)+
                    "\n\nDarwin saves their visibility and restores it on disconnect. The CommandManager stays available.",
                    "Focus in SOLIDWORKS",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
                link.Focus(backup,ids);Say("Classic bars hidden. Use Restore bars to bring them back.");
            }
        }catch{Say("Could not change all bars. Check SOLIDWORKS and retry restoration.");}
        Draw(false);
    }
    void Go(int i){tab=i;Draw();}
    void Draw(bool top=true){
        double y=scroll.VerticalOffset;
        displayed.Clear();heading.Children.Clear();content.Children.Clear();bottom.Children.Clear();
        bool on=link.Connected;
        heading.Children.Add(Row(Across(Icon("logo",green,31),Stack(Txt("Darwin Sync",21,ink,true),
            Cap("SOLIDWORKS   /   2025"))),Across(Box(Cap(on?(ready?Catalog.Modes[mode].ToUpper():"CONNECTED"):"○ SANDBOX",on?green:blue),card,7,6),
            Btn(on?"Disconnect":"Connect",Connect,on?line:green,on?ink:bg,31))));
        heading.Children.Add(Spacer(14));
        if(on){
            if(ready)StatusPanel();
            if(File.Exists(backup))heading.Children.Add(Btn("Restore classic toolbars",Bars,line));
        }
        else heading.Children.Add(Cols(4,Catalog.Modes.Select((s,i)=>Btn(s,()=>{mode=i;Go(0);Say("Sandbox   /   "+s+" tools");},
            mode==i?line:bg,mode==i?ink:muted,29)).ToArray()));
        heading.Children.Add(Spacer(8));
        heading.Children.Add(Cols(4,tabs.Select((s,i)=>Btn(s,()=>Go(i),tab==i?soft:card,tab==i?green:muted,34)).ToArray()));
        heading.Children.Add(Spacer(14));
        if(!ready && tab!=3)Add(Box(Stack(Txt("Waiting for a document",18,ink,true),Spacer(7),
            Txt("Darwin will follow the active part, sketch, assembly or drawing.",13,muted))));
        else if(tab==0)FocusPage();else if(tab==1)ListPage();else if(tab==2)EvidencePage();else Lab();
        bottom.Children.Add(message);
        bottom.Children.Add(Row(Cap(on?(link.Watching?"TRACKING OPENS":"PALETTE ONLY"):"LOCAL   /   TEST SESSION"),
            Across(Btn("Ctrl K   Search",()=>{Go(1);if(ready)search.Focus();},bg,muted,27),
            Btn(Topmost?"On top  ✓":"On top",()=>{Topmost=!Topmost;Draw(false);},line,Topmost?green:ink,27))));
        scroll.ScrollToVerticalOffset(top?0:y);
        if(on)RefreshNative();
    }
    void Add(params UIElement[] items){foreach(var x in items)content.Children.Add(x);}
    bool FullyVisible(Button b){
        if((!testing&&!b.IsVisible)||b.ActualHeight<1||WindowState==WindowState.Minimized)return false;
        Point pos=b.TranslatePoint(new Point(0,0),scroll);
        return pos.Y>=0 && pos.Y+b.ActualHeight<=scroll.ActualHeight+0.5;
    }
    void Run(int i){
        var t=Tools[i];var visible=displayed.Where(k=>FullyVisible(k.Value)).Select(k=>k.Key).ToArray();
        if(link.Connected){
            try{
                visible=link.Available(mode,visible);
                if(!link.Start(mode,t)){Say(t.Name+" unavailable. Check your selection and current command.");return;}
            }
            catch{Say("SOLIDWORKS could not start "+t.Name+". Check the active document.");return;}
        }
        P.Log(mode,i,visible,tab==0?offer:-1);
        Say((link.Connected?"Started":"Simulated")+"   /   "+t.Name+"   ·   "+P.Stats[i].Uses+" opens in "+Catalog.Modes[mode]);
        Save();
        if(tab!=1)Draw(false);else RefreshNative();
    }
    UIElement Tile(int i,bool wide=false){
        Tool t=Tools[i];var e=P.Stats[i];
        var label=Txt(t.Name,wide?14:12,ink,true);
        var main=Btn("",()=>Run(i),card,ink,wide?42:54);
        var p=new DockPanel();var icon=Icon(t.Icon,wide?blue:green);DockPanel.SetDock(icon,Dock.Left);
        p.Children.Add(icon);p.Children.Add(label);main.Content=p;
        main.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        main.ToolTip=t.Hint;displayed[i]=main;
        var pin=Btn(e.Pin?"★":"☆",()=>{
            e.Pin=!e.Pin;P.Apply(P.Size);Say(t.Name+(e.Pin?" pinned in Focus.":" unpinned."));Save();Draw(false);
        },card,e.Pin?green:muted,wide?42:54);
        pin.FontSize=16;pin.Padding=M(4,0,4,0);pin.Width=28;pin.Margin=M(0,2,2,2);
        pin.ToolTip=e.Pin?"Unpin "+t.Name:"Pin "+t.Name;
        main.Margin=M(2,2,0,2);
        return Row(main,pin);
    }
    void Resize(int by){
        if(tab==0&&by==0&&offer>=0&&displayed.ContainsKey(offer)&&FullyVisible(displayed[offer]))P.Rotate(offer);
        P.Apply(Math.Max(1,Math.Min(Tools.Length,P.Size+by)));
        Say("Focus   /   "+P.Layout.Length+" commands, including pins.");Save();Draw(false);
    }
    void FocusPage(){
        offer=P.Suggest(mode);
        Add(Row(Stack(Txt(link.Connected?"Button selection":"Your palette",18,ink,true),Cap(P.Layout.Length+" OF "+Tools.Length+"    /    "+P.Stats.Sum(e=>e.Uses)+" OPENS")),
            Across(Btn("−",()=>Resize(-1),line),Btn("+",()=>Resize(1),line),
            Btn("Re-rank",()=>Resize(0),line,ink))),Spacer(9),
            Cols(2,P.Layout.Select(i=>Tile(i)).ToArray()),Spacer(12));
        if(offer>=0){
            int i=offer;
            bool special=Tools[i].Name==Catalog.Alternatives[mode];
            var why=special&&P.Streak>=3?Catalog.Reasons[mode]:Tools[i].Hint;
            var launch=Btn("Try tool",()=>Run(i),green,bg);
            displayed[i]=launch;
            var cardContent=Stack(Row(Cap("DISCOVER   /   "+(special?"GUIDE":P.Stats[i].SharedSeen>0?"SHARED":"ROTATION"),green),
                Btn("Next   →",()=>{P.Rotate(i);Save();Draw(false);},soft,green,26)),
                Across(Icon(Tools[i].Icon,green,23),Txt(Tools[i].Name,17,ink,true)),Spacer(6),
                Txt(why,13,"#CDDDCE"),Spacer(9),Row(Across(launch,
                Btn("Pin",()=>{P.Stats[i].Pin=true;P.Apply(P.Size);Save();Draw(false);},line)),
                special?Btn("Official guide ↗",Guide,soft,green):Btn("Why this?",()=>Go(2),soft,green)));
            Add(Box(cardContent,soft,13));
        }
        Add(Spacer(9),Row(Txt("★  Pin tools to keep them in Focus.",12,muted),
            Btn("Undo layout",()=>{if(P.Previous==null){Say("No earlier layout in this context.");return;}
            P.Revert();Save();Draw(false);},bg,blue)));
    }
    void ListPage(){
        search=new TextBox{FontSize=14,Padding=new Thickness(10),Background=B(card),Foreground=B(ink),
            CaretBrush=B(green),BorderBrush=B(line),ToolTip="Search tool names and descriptions"};
        var results=Stack();
        Action filter=()=>{
            results.Children.Clear();displayed.Clear();
            string q=search.Text.Trim();
            for(int j=0;j<Tools.Length;j++){
                var t=Tools[j];if((t.Name+" "+t.Hint).IndexOf(q,StringComparison.OrdinalIgnoreCase)<0)continue;
                results.Children.Add(Tile(j,true));
            }
            if(displayed.Count==0)results.Children.Add(Txt("No matching commands in this context.",13,muted));
            if(link.Connected)Enabled(new int[0]);
        };
        search.TextChanged+=(s,e)=>filter();
        Add(Cap("SEARCH   /   "+Catalog.Modes[mode].ToUpper()+"     ·     ESC TO RETURN"),Spacer(6),search,Spacer(8),results);
        filter();
    }
    void Guide(){
        try{Process.Start("https://help.solidworks.com/2025/English/SolidWorks/sldworks/"+Catalog.Help[mode]+".htm");}
        catch{Say("Could not open the help site.");}
    }
}
