using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public partial class Darwin : Window {
    static readonly string Home=AppDomain.CurrentDomain.BaseDirectory;
    readonly SolidWorksLink link=new SolidWorksLink();
    readonly StackPanel panel=Stack();
    readonly TextBlock status=Txt("",13,"#FFBE90");
    Book history=new Book();
    Levels current;
    int selected=-1;
    bool match,canMatch,offline,restore,applying;
    string expected;
    Button apply;
    Button[] choices=new Button[3];
    string Recovery(int kind){return Path.Combine(Home,"restore-tabs-"+kind+".json");}
    [STAThread] public static int Main(string[] args){
        if(args.Length==1&&args[0]=="--register-buttons")return ButtonSetup.Register(false);
        if(args.Length==1&&args[0]=="--unregister-buttons")return ButtonSetup.Register(true);
        if(args.Length==2&&args[0]=="--test")return SetupChecks.Run(args[1]);
        if(args.Length==2&&args[0]=="--preview")return Probe(args[1]);
        if(args.Length>0)return 2;
        try{return new Application().Run(new Darwin(false));}
        catch(Exception ex){MessageBox.Show(ex.Message,"Darwin Layout");return 1;}
    }
    static int Probe(string path){
        var d=new Darwin(true);
        try{
            d.ReadSession();
            var report=d.current.Now.Length+" active tabs. "+(d.match?"Ribbon":"Tab")+" levels. ";
            for(int i=0;i<3;i++)report+=Levels.Labels[i]+" = "+String.Join(", ",d.current.Items(i,d.match))+". ";
            File.WriteAllText(path,report+"Suggested "+Levels.Labels[d.current.Pick]);
            return 0;
        }catch(Exception ex){File.WriteAllText(path,ex.Message);return 1;}
        finally{d.link.Disconnect();}
    }
    public Darwin(bool test){
        Title="Darwin Layout   /   SOLIDWORKS 2025";
        Width=504;MinWidth=460;MaxWidth=660;
        Height=Math.Min(675,SystemParameters.WorkArea.Height-20);MinHeight=460;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Background=B(bg);Foreground=B(ink);FontFamily=new FontFamily("Segoe UI");UseLayoutRounding=true;
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        panel.Margin=M(22,20,22,18);
        Content=new ScrollViewer{Content=panel,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        Closed+=(s,e)=>link.Disconnect();
        if(!test)Loaded+=(s,e)=>Refresh();
    }
    void ReadSession(){
        link.Disconnect();
        link.Connect(false);
        string path=Path.Combine(Home,"usage.json");
        try{history=File.Exists(path)?Book.Read(path):new Book();}
        catch{history=new Book();}
        var tabs=link.Tabs();tabs.RequireIdle();
        current=new Levels(tabs,history,Levels.Read(Recovery(tabs.Kind)));
        canMatch=match=link.RibbonLink()!=null;
    }
    void Refresh(string error=""){
        expected=null;offline=false;restore=false;selected=-1;
        try{ReadSession();}
        catch(Exception ex){
            current=null;
            error=ex is System.Runtime.InteropServices.COMException?
                "Open SOLIDWORKS 2025 and a document, then click Refresh.":ex.Message;
        }
        Draw(error);
    }
    void Add(params UIElement[] items){foreach(var item in items)panel.Children.Add(item);}
    static string Count(int n,string noun){return n+" "+noun+(n==1?"":"s");}
    static Border StateTag(string name,string color){
        return Box(Cap(name,color),color==green?soft:card,8,5);
    }
    void Header(){
        Add(Row(Across(Icon("logo",green,30),Stack(Txt("Darwin Layout",21,ink,true),Cap("SOLIDWORKS   /   2025"))),
            Across(StateTag(current==null?"OFFLINE":offline?"SIMULATION":Catalog.Modes[current.Mode].ToUpper(),current==null?muted:green),
            Btn("Refresh",()=>Refresh(),card,muted,30))),Spacer(22));
    }
    void Draw(string error=""){
        panel.Children.Clear();Header();
        if(current==null){
            Add(Txt("Waiting for SOLIDWORKS",20,ink,true),Spacer(12),
                Box(Txt(error,14,ink),card,16),Spacer(12),
                Txt("Finish any active command or sketch. Leave the document open and click Refresh.",14,muted),Spacer(20),
                Btn("Preview with a sample part",()=>{offline=true;canMatch=match=false;history=SetupChecks.History();
                    current=new Levels(SetupChecks.Part(),history,null);Draw();},line,ink,40),Spacer(8),
                Btn("Button setup",SetupInfo,card,blue));
            return;
        }
        if(selected<0)selected=current.Saved!=null&&current.Saved.Preset>=1&&current.Saved.Preset<=3?
            current.Saved.Preset-1:current.Pick;
        Add(Row(Txt("Simplification level",21,ink,true),
            Btn("Darwin pick",()=>{selected=current.Pick;restore=false;Draw();},soft,green,31)),Spacer(7));
        for(int i=0;i<3;i++){
            int index=i;bool chosen=!restore&&selected==index;
            int n=Items(i).Length;
            var title=Txt(Levels.Labels[i],14,chosen?bg:ink,true);
            var note=Txt(Count(n,match?"button":"tab"),12,chosen?bg:muted);
            title.TextAlignment=note.TextAlignment=TextAlignment.Center;
            choices[i]=Btn(Stack(title,Spacer(4),note),()=>{restore=false;selected=index;Draw();},chosen?green:card,ink,65);
        }
        Add(Cols(3,choices),Spacer(8));
        var profile=current.Profile;
        long total=profile.Stats.Sum(e=>(long)e.Uses);
        long covered=profile.Rank(Levels.ToolLimits[current.Pick]).Sum(j=>(long)profile.Stats[j].Uses);
        string why=total<10?"Balanced is the default until 10 command opens are recorded.":
            "Darwin suggests "+Levels.Labels[current.Pick]+". Its top "+profile.Rank(Levels.ToolLimits[current.Pick]).Length+
            " tools account for "+covered+" of "+total+" saved opens.";
        Add(Txt(why,13,muted),Spacer(18));
        var label=Cap(restore?"RESTORE ORIGINAL":match?"NATIVE BUTTONS":"NATIVE TABS",blue);
        Add(Row(label,canMatch&&!restore?Btn(match?"Use tabs":"Use buttons",()=>{match=!match;Draw();},card,blue,27):
            Btn(canMatch?"Add-in loaded":"Button setup",SetupInfo,bg,blue,27)),Spacer(6));
        Layout plan=null;bool valid=true;
        try{if(!restore)plan=current.Plan(selected,match);}
        catch(Exception ex){valid=false;error=ex.Message;}
        string[] names=restore?current.Original:Items(selected);
        var details=Stack();
        string summary=Count(current.Now.Length,"tab")+"  →  "+(match&&!restore?"Darwin Focus  /  "+Count(names.Length,"button"):Count(names.Length,"tab"));
        details.Children.Add(Txt(summary,17,ink,true));details.Children.Add(Spacer(10));
        if(match&&!restore){
            var rows=Cols(2);
            foreach(string name in names){
                var t=Catalog.Sets[current.Mode].First(k=>k.Name==name);
                var item=Across(Icon(t.Icon,green,15),Txt(name,12));
                item.Margin=M(0,4,0,4);rows.Children.Add(item);
            }
            details.Children.Add(rows);
        }else{
            var strip=new WrapPanel();
            foreach(string name in names){
                var chip=Box(Txt(name.Trim(),13,ink,true),line,8,5);
                chip.Margin=M(0,0,5,5);strip.Children.Add(chip);
            }
            details.Children.Add(strip);
        }
        Add(Box(details,card,15),Spacer(10));
        Add(Txt(restore?"Restore the original tab list and selection for this document type.":
            match?"The add-in checks the buttons before the original tabs are hidden.":
            "Each tab keeps its standard SOLIDWORKS buttons. To reduce individual buttons, enable the optional add-in.",13,muted),Spacer(15));
        bool same=valid&&!restore&&current.IsCurrent(plan);
        expected=valid?current.Signature(plan):null;
        apply=Btn(offline?"Preview only":same?"Already applied":restore?"Restore original and exit":"Apply to SOLIDWORKS and exit",Apply,green,bg,45);
        apply.FontSize=14;apply.IsEnabled=!offline&&valid&&!same;if(!apply.IsEnabled)apply.Opacity=.5;
        Add(apply,Spacer(6));
        if(current.Saved!=null)Add(Btn(restore?"Back to levels":"Restore original layout…",()=>{restore=!restore;Draw();},card,blue,32));
        else Add(Txt("Reopen Darwin Layout to change levels or restore your tabs.",12,muted));
        status.Text=error;Add(Spacer(7),status);
    }
    string[] Items(int level){
        try{return current.Items(level,match);}catch(InvalidOperationException){return new string[0];}
    }
    void SetupInfo(){ButtonSetup.Offer(this);}
    void Apply(){
        if(offline||applying||expected==null)return;
        applying=true;apply.IsEnabled=false;
        try{
            var actual=link.Tabs();actual.RequireIdle();
            if(actual.Kind!=current.Kind)throw new Exception("The active document type changed. Review the new preview.");
            var bridge=link.RibbonLink();
            Levels.Commit(actual,history,Recovery(actual.Kind),restore?-1:selected,match,bridge,expected);
            link.Disconnect();Close();
        }catch(Exception ex){Refresh(ex.Message);}
        finally{applying=false;}
    }
}
