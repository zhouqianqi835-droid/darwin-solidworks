using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

[assembly:System.Reflection.AssemblyTitle("Darwin Layout")]
[assembly:System.Reflection.AssemblyProduct("Darwin Layout")]
[assembly:System.Reflection.AssemblyCompany("Darwin contributors")]
[assembly:System.Reflection.AssemblyVersion("0.6.1.0")]
[assembly:System.Reflection.AssemblyFileVersion("0.6.1.0")]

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
    Button apply,quick;
    Slider range;
    TextBlock percentage,summary,coverage,details;
    TextBox query;
    ListBox results;
    CheckBox reference;
    NativeRibbon addin;
    NativeCounter localCounter;
    bool learning;
    readonly bool testing;
    string preferenceDir=RankingSource.Folder;
    Button[] sourceButtons=new Button[5];
    string notice="";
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
            var c=d.current;
            File.WriteAllText(path,String.Join(Environment.NewLine,new[]{
                c.Now.Length+" visible of "+c.Groups.Length+" tabs, add-in "+d.canMatch,
                Library.All.Count+" ID records, "+c.Buttons.Length+" button candidates",
                "Tabs: "+String.Join(", ",c.Groups.Select(x=>x.Name+" ("+x.Uses+")")),
                "Top commands: "+String.Join(", ",c.Buttons.Take(8).Select(x=>x.Name+" ("+x.Uses+")")),
                "Suggested count: "+c.Pick(true),
                "Ranking: "+c.Source.Title+" ("+c.Source.Unit+")"
            }));
            return 0;
        }catch(Exception ex){File.WriteAllText(path,ex.Message);return 1;}
        finally{d.link.Disconnect();}
    }
    public Darwin(bool test){
        testing=test;
        Title="Darwin Layout   /   SOLIDWORKS 2025   /   0.6.1";
        Width=602;MinWidth=556;MaxWidth=660;
        Height=Math.Min(864,SystemParameters.WorkArea.Height-20);MinHeight=460;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Background=B(bg);Foreground=B(ink);FontFamily=new FontFamily("Segoe UI");UseLayoutRounding=true;
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        panel.Margin=M(22,20,22,18);
        Content=new ScrollViewer{Content=panel,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        Closed+=(s,e)=>{StopLocal();link.Disconnect();};
        if(!test)Loaded+=(s,e)=>Refresh();
    }
    void StopLocal(){
        if(localCounter!=null)localCounter.Stop();
        localCounter=null;
    }
    void ReadSession(){
        StopLocal();
        link.Disconnect();
        link.Connect(false);
        string path=Path.Combine(Home,"usage.json");
        try{history=File.Exists(path)?Book.Read(path):new Book();}
        catch{history=new Book();notice="Could not read usage.json. Showing fallback order.";}
        var tabs=link.Tabs();tabs.RequireIdle();
        current=new Levels(tabs,history,Levels.Read(Recovery(tabs.Kind)),Counts.Read(tabs.Kind));
        try{
            int key=RankingSource.ReadKey(preferenceDir,current.Kind);
            if(key!=0)current=current.WithSource(history,RankingSource.Take(key,current.Kind,preferenceDir));
        }catch(Exception ex){notice="Using local ranking. "+ex.Message;}
        addin=link.RibbonLink() as NativeRibbon;
        canMatch=addin!=null;learning=canMatch&&addin.IsLearning();
        match=current.Saved==null?canMatch:current.Saved.ButtonIds!=null;
    }
    void Refresh(string error=""){
        notice="";addin=null;expected=null;offline=false;restore=false;selected=-1;
        try{ReadSession();}
        catch(Exception ex){
            current=null;
            error=ex is System.Runtime.InteropServices.COMException?
                "Darwin could not connect to SOLIDWORKS 2025.":ex.Message;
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
            Btn("Refresh",()=>Refresh(),card,muted,30))),Spacer(14));
    }
    void Draw(string error=""){
        panel.Children.Clear();Header();
        if(current==null){
            Add(Txt("Simplify your SOLIDWORKS toolbar",20,ink,true),Spacer(10),
                Txt("Choose which tabs to keep. Darwin shows a preview before changing anything.",14,muted),Spacer(18),
                Box(Stack(Cap("01   /   CONNECT",green),Spacer(6),Txt(error,14,ink,true),Spacer(5),
                    Txt("For a first try, open a blank part in SOLIDWORKS 2025. Finish any command or sketch, then click Refresh.",13,muted),
                    Spacer(14),Cap("02   /   PREVIEW",green),Spacer(6),
                    Txt("Choose Whole tabs. Move the slider left and review the names marked Keep. Click Apply when ready.",13),
                    Spacer(14),Cap("03   /   UNDO",green),Spacer(6),
                    Txt("Reopen Darwin with the same document type and choose Restore original layout.",13)),card,16),Spacer(14),
                Btn("Refresh",()=>Refresh(),green,bg,40),Spacer(8),
                Btn("Preview with a sample part",()=>{offline=true;canMatch=match=false;history=SetupChecks.History();
                    current=new Levels(SetupChecks.Part(),history,null);Draw();},line,ink,40),Spacer(12),
                Txt("You can change whole tabs without an add-in. Individual button changes require the optional experimental add-in.",12,muted),
                Btn("Button setup",SetupInfo,card,blue));
            return;
        }

        status.Text=error.Length==0?notice:error;
        if(restore){
            Add(Txt("Restore original tabs",21,ink,true),Spacer(10),
                Box(Txt(String.Join("   /   ",current.Original),14)),Spacer(14),
                Txt("Return to "+current.Initial+" and remove the simplified layout.",13,muted),Spacer(15));
            expected=current.Signature(null);
            apply=Btn("Restore original and exit",Apply,green,bg,44);
            Add(apply,Btn("Back",()=>{restore=false;Draw();}),status);return;
        }
        DrawSources();
        Add(Cols(2,ModeButton(false,"Whole tabs",current.Groups.Length),ModeButton(true,"Individual buttons",current.Buttons.Length)),Spacer(13));
        var pool=current.Pool(match);
        if(selected<0)selected=current.PreviousCount(match);
        percentage=Txt("",25,green,true);summary=Txt("",15,ink,true);coverage=Txt("",12,muted);
        range=new Slider{Minimum=current.Minimum(match),Maximum=pool.Length,Value=selected,
            IsMoveToPointEnabled=true,IsSnapToTickEnabled=false,SmallChange=1,LargeChange=Math.Max(1,pool.Length/20),
            VerticalAlignment=VerticalAlignment.Center,Margin=M(6,0,6,0),ToolTip="Drag to set the share to keep. Arrow keys change one item."};
        System.Windows.Automation.AutomationProperties.SetName(range,"Amount to keep");
        range.Height=29;
        range.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(
            @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Slider'>
                <Grid Background='Transparent'>
                  <Border Background='#39494F' Height='5' CornerRadius='2' Margin='7,0'/>
                  <Track Name='PART_Track' Focusable='False'>
                    <Track.DecreaseRepeatButton>
                      <RepeatButton Command='Slider.DecreaseLarge' Focusable='False'>
                        <RepeatButton.Template><ControlTemplate TargetType='RepeatButton'>
                          <Grid Background='Transparent'><Border Height='5' CornerRadius='2' Background='#BEF574' Margin='6,0,-8,0'/></Grid>
                        </ControlTemplate></RepeatButton.Template>
                      </RepeatButton>
                    </Track.DecreaseRepeatButton>
                    <Track.Thumb>
                      <Thumb Width='18' Height='22' Cursor='Hand' Focusable='False'>
                        <Thumb.Template><ControlTemplate TargetType='Thumb'>
                          <Ellipse Fill='#BEF574' Stroke='#233226' StrokeThickness='2' Height='18'/>
                        </ControlTemplate></Thumb.Template>
                      </Thumb>
                    </Track.Thumb>
                    <Track.IncreaseRepeatButton>
                      <RepeatButton Command='Slider.IncreaseLarge' Focusable='False'>
                        <RepeatButton.Template><ControlTemplate TargetType='RepeatButton'>
                          <Border Background='Transparent'/>
                        </ControlTemplate></RepeatButton.Template>
                      </RepeatButton>
                    </Track.IncreaseRepeatButton>
                  </Track>
                </Grid>
              </ControlTemplate>");
        var controls=Row(range,Btn("+",()=>range.Value=selected+1,line));
        var minus=Btn("−",()=>range.Value=selected-1,line);
        DockPanel.SetDock(minus,Dock.Left);controls.Children.Insert(0,minus);
        bool starter=!match&&current.Saved==null&&current.Source.Key==0&&current.Now.Length>1&&pool.All(x=>x.Uses==0);
        quick=Btn(starter?"Try half the visible tabs":"Frequent",()=>{
            range.Value=starter?Math.Ceiling(current.Now.Length/2.0):current.Pick(match);
        },soft,green,30);
        quick.ToolTip=starter?"Preview half the current tab count. The percentage uses all available tabs.":"Cover 80% of this ranking’s total score, including pins.";
        var percentBlock=Across(percentage,Txt("   kept",13,muted));
        Add(Box(Stack(Row(percentBlock,quick),Spacer(7),controls,Spacer(5),
            Row(Cap("MOST USED"),Cap("EVERYTHING")),Spacer(10),summary,Spacer(3),coverage),card,14),Spacer(13));
        query=new TextBox{FontSize=13,Padding=M(8,6,8,6),Background=B(card),Foreground=B(ink),
            BorderBrush=B(line),CaretBrush=B(green),ToolTip="Filter the preview by name, ID or SOLIDWORKS symbol"};
        reference=new CheckBox{Content="All "+Library.All.Count.ToString("N0")+" IDs",Foreground=B(blue),
            Margin=M(12,0,4,0),VerticalAlignment=VerticalAlignment.Center,Visibility=match?Visibility.Visible:Visibility.Collapsed};
        var searchTitle=Cap("FIND  ",muted);searchTitle.Margin=M(0,0,6,0);
        var search=Row(query,reference);DockPanel.SetDock(searchTitle,Dock.Left);search.Children.Insert(0,searchTitle);
        results=new ListBox{Height=171,Background=B(card),Foreground=B(ink),BorderThickness=new Thickness(0),
            HorizontalContentAlignment=HorizontalAlignment.Stretch,FontSize=13};
        ScrollViewer.SetHorizontalScrollBarVisibility(results,ScrollBarVisibility.Disabled);
        VirtualizingStackPanel.SetIsVirtualizing(results,true);
        results.ItemTemplate=(DataTemplate)System.Windows.Markup.XamlReader.Parse(
            @"<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                <Grid Height='26' Margin='6,0'>
                  <Grid.ColumnDefinitions>
                    <ColumnDefinition Width='46'/><ColumnDefinition Width='*'/>
                    <ColumnDefinition Width='80'/><ColumnDefinition Width='84'/>
                  </Grid.ColumnDefinitions>
                  <TextBlock VerticalAlignment='Center' Text='{Binding Number}' Foreground='#A6B6BD'/>
                  <TextBlock Grid.Column='1' VerticalAlignment='Center' Text='{Binding Name}' TextTrimming='CharacterEllipsis' ToolTip='{Binding Hint}'/>
                  <TextBlock Grid.Column='2' VerticalAlignment='Center' TextAlignment='Right' Text='{Binding Uses}' Foreground='#A6B6BD'/>
                  <TextBlock Grid.Column='3' VerticalAlignment='Center' TextAlignment='Right' Text='{Binding State}' Foreground='{Binding Color}' FontWeight='SemiBold'/>
                </Grid>
              </DataTemplate>");
        Add(search,Spacer(7),Box(results,card,4),Spacer(10));
        query.TextChanged+=(s,e)=>ShowList();
        reference.Click+=(s,e)=>ShowList();
        details=Txt("",12,muted);
        Add(details,Spacer(8));
        if(!offline){
            var opt=new CheckBox{Content=canMatch?"Save counts locally until SOLIDWORKS closes":"Learn from SOLIDWORKS while Darwin is open • counts saved locally",IsChecked=learning,Foreground=B(blue)};
            opt.Click+=(s,e)=>{
                try{
                    bool enable=opt.IsChecked==true;
                    if(canMatch){
                        if(!addin.SetLearning(enable))throw new Exception("Counting unavailable.");
                        learning=addin.IsLearning();
                        status.Text=learning?"Counting on. Refresh to load saved counts.":"Counting stopped. Existing counts are kept.";
                    }else if(enable){
                        localCounter=link.Counter();
                        learning=localCounter.SetLearning(true);
                        status.Text=learning?"Minimize Darwin and work normally. Refresh stops learning and loads your counts.":"Counting unavailable.";
                    }else{Refresh();return;}
                }catch(Exception ex){status.Text=ex.Message;}
                opt.IsChecked=learning;
            };
            Add(opt,Spacer(7));
        }
        apply=Btn("",()=>{if(match&&!canMatch)SetupInfo();else Apply();},green,bg,42);apply.FontSize=14;
        Add(apply);
        if(current.Saved!=null)Add(Btn("Restore original layout…",()=>{restore=true;Draw();},card,blue,30));
        else Add(Txt("Reopen Darwin Layout to adjust or restore the original tabs.",12,muted));
        Add(Spacer(4),status);
        range.ValueChanged+=(s,e)=>UpdatePreview();
        UpdatePreview();
    }
    void DrawSources(){
        int active=current.Source.Key;
        sourceButtons[0]=Btn("My usage",()=>Choose(0),active==0?soft:card,active==0?green:ink,26);
        Add(Row(Cap("RANK BY   /   "+current.Source.Title.ToUpperInvariant(),blue),
            Across(sourceButtons[0],Btn("Sources…",()=>SourceInfo(active==0?1:active),card,blue,26))),Spacer(3));
        for(int i=1;i<=4;i++){
            int k=i;bool on=k==active;
            bool imported=!offline&&File.Exists(RankingSource.FileName(preferenceDir,current.Kind,k));
            var title=Txt(RankingSource.Titles[k],12,on?green:ink,true);
            bool missing=(k==1||k==4)&&!RankingSource.HasMarkov;
            var desc=Txt(imported?"Imported":missing?"Import needed":RankingSource.Labels[k],11,on?green:muted);
            title.TextAlignment=desc.TextAlignment=TextAlignment.Center;
            sourceButtons[k]=Btn(Stack(title,desc),()=>Choose(k),on?soft:card,ink,45);
            sourceButtons[k].Padding=M(2,0,2,0);
        }
        Add(Cols(4,sourceButtons.Skip(1).ToArray()),Spacer(4),Txt(current.Source.Note,12,muted),Spacer(9));
    }
    void Choose(int key){
        try{
            var source=RankingSource.Take(key,current.Kind,offline?null:preferenceDir);
            var next=current.WithSource(history,source);
            if(!offline&&!testing)RankingSource.SaveKey(preferenceDir,current.Kind,key);
            current=next;
            selected=Math.Max(current.Minimum(match),selected);
            ((ScrollViewer)Content).ScrollToTop();
            Draw();
        }catch(Exception ex){SourceInfo(key,ex.Message);}
    }
    void SourceInfo(int key,string error=""){
        panel.Children.Clear();Header();((ScrollViewer)Content).ScrollToTop();
        Add(Row(Txt("Ranking sources",21,ink,true),Btn("Back to preview",()=>Draw(),soft,green)),Spacer(12));
        string[] explanations={"",
            "Markov AI • CAD-1K Open v2. Darwin searched 114 SOLIDWORKS tasks for 41 tool names after action verbs. Each tool earns one point per matching task. Narrations can miss or misidentify clicks. Noncommercial use only (CC BY-NC 4.0).",
            "SpacetimeML • CAD-CUA. Darwin counted each identifiable tool panel once per recording in a five-clip sample of part modeling. Only eight tools were mapped. Shared tools may transfer to other document types. CC BY 4.0.",
            "The GUI Grounding benchmark requires access. This proxy uses seven likely toolbar clicks identified manually in three public SpacetimeML CAD-CUA recordings (CC BY 4.0). It overlaps the CAD-CUA sample. No restricted benchmark data was used.",
            "Elder Research published a method without individual command counts. Darwin gives equal weight to relative task reach and total action mentions using the Markov AI sample (CC BY-NC 4.0). This score is an adaptation, not vendor telemetry."};
        for(int i=1;i<=4;i++){
            int k=i;
            Add(Btn(RankingSource.Titles[i]+(key==i?"   ✓":""),()=>SourceInfo(k),key==i?soft:card,key==i?green:ink,30));
        }
        Add(Spacer(10),Box(Stack(Txt(explanations[key],13),Spacer(8),
            Txt(RankingSource.Links[key],12,blue))),Spacer(10),
            Txt("The selected source ranks tools first. Your own opens break ties. Tabs sum the scores of matching commands. Pins stay visible. Changing the source leaves SOLIDWORKS untouched until Apply.",13,muted),Spacer(12));
        if(!offline){
            Add(Txt("Use your own counts",16,ink,true),Spacer(5),
                Txt("For this document type and source, import a CSV headed id,count with one SOLIDWORKS 2025 command ID and nonnegative count per row. A new import replaces the previous one. Local usage stays separate.",13,muted),
                Spacer(8),Btn("Import counts…",()=>ImportCounts(key),card,blue));
            string path=RankingSource.FileName(preferenceDir,current.Kind,key);
            if(File.Exists(path))Add(Btn("Restore included ranking…",()=>{
                if(MessageBox.Show(this,"Remove this source’s imported counts for this document type?","Restore ranking",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                try{File.Delete(path);Choose(key);}catch(Exception ex){SourceInfo(key,ex.Message);}
            }));
        }
        bool missing=(key==1||key==4)&&!RankingSource.HasMarkov&&(offline||!File.Exists(RankingSource.FileName(preferenceDir,current.Kind,key)));
        Add(Spacer(10),Txt(error,12,"#FFBE90"));
        if(!missing)Add(Btn("Use this ranking",()=>Choose(key),green,bg,38));
        else Add(Txt("This build has no Markov data. See Sources.md for optional setup.",12,muted));
    }
    void ImportCounts(int key){
        var picker=new Microsoft.Win32.OpenFileDialog{Title="Import "+RankingSource.Titles[key]+" counts",Filter="CSV files (*.csv)|*.csv"};
        if(picker.ShowDialog(this)!=true)return;
        try{
            if(new FileInfo(picker.FileName).Length>250000)throw new InvalidDataException("The CSV must be smaller than 250 KB.");
            var data=RankingSource.Import(key,current.Kind,File.ReadAllLines(picker.FileName));
            var path=RankingSource.FileName(preferenceDir,current.Kind,key);
            RankingSource.Write(path,"id,count"+Environment.NewLine+String.Join(Environment.NewLine,data.Scores.Select(p=>p.Key+","+p.Value)));
            Choose(key);
        }catch(Exception ex){SourceInfo(key,ex.Message);}
    }
    Button ModeButton(bool buttons,string title,int n){
        return Btn(title+"   ·   "+n,()=>{if(buttons==match)return;match=buttons;selected=-1;Draw();},
            match==buttons?soft:card,match==buttons?green:muted,37);
    }
    sealed class PreviewRow {
        public string Number{get;set;} public string Name{get;set;} public string State{get;set;}
        public string Color{get;set;} public string Uses{get;set;} public string Hint{get;set;}
    }
    HashSet<RankedItem> kept;
    void ShowList(){
        string filter=query.Text.Trim();
        bool all=reference.IsChecked==true;
        var rows=new List<PreviewRow>();
        int i=0;
        foreach(var x in current.Pool(match)){
            i++;
            string hint=match?x.Name+"  /  "+Library.All[x.Id].Symbol+"  #"+x.Id:x.Name;
            if(hint.IndexOf(filter,StringComparison.OrdinalIgnoreCase)<0)continue;
            bool on=kept.Contains(x);
            if(current.Source.Key!=0)hint+="  ·  "+x.Personal+" local opens";
            rows.Add(new PreviewRow{Number=all?x.Id.ToString():i.ToString("D2"),Name=x.Name,Hint=hint,
                State=x.Pin?"Pinned":on?"Keep":match?"Omit":"Hide",Color=on?green:muted,
                Uses=current.Source.Value(x.Uses,!match)});
        }
        if(all)foreach(var x in Library.All.Values.Where(v=>!v.Fits(current.Kind)).OrderBy(v=>v.Id)){
            string hint=x.Name+"  /  "+x.Symbol+"  #"+x.Id;
            if(hint.IndexOf(filter,StringComparison.OrdinalIgnoreCase)<0)continue;
            rows.Add(new PreviewRow{Number=x.Id.ToString(),Name=x.Name,Hint=hint,State="Index only",Color=muted});
        }
        if(rows.Count==0)rows.Add(new PreviewRow{Name="No matches",Color=muted});
        results.ItemsSource=rows;
    }
    void UpdatePreview(){
        var pool=current.Pool(match);
        percentage.Text=(range.Value/pool.Length).ToString("0.##%");
        int count=(int)Math.Round(range.Value,MidpointRounding.AwayFromZero);
        if(selected==count&&kept!=null&&results.ItemsSource!=null)return;
        selected=count;kept=new HashSet<RankedItem>(current.Keep(count,match));
        long total=pool.Sum(x=>x.Uses),used=kept.Sum(x=>x.Uses);
        summary.Text=count+" of "+pool.Length+(match?" buttons   /   "+Count(Library.Pages(count).Length,"Darwin Focus tab"):" tabs   /   "+current.Now.Length+" currently visible");
        int pins=kept.Count(x=>x.Pin);
        bool noSignal=total==0&&current.Source.Key!=0;
        coverage.Text=(total==0?(noSignal?"No matches here. Choose a different source or mode.":"No recorded opens yet. Using the default order."):
            used+" of "+total+(current.Source.Key==0?" local opens":match?(current.Source.Imported?" imported counts":current.Source.Key==1?" tool–task matches":current.Source.Key==2?" tool–clip matches":" "+current.Source.Unit):" summed points")+" covered ("+((double)used/total).ToString("0%")+")")+
            (pins>0?"   ·   "+Count(pins,"pin"):"");
        ShowList();
        details.Text=match?(canMatch?"Experimental. SOLIDWORKS must accept every button before Darwin hides your original tabs.":
            "Preview only until the Darwin Focus add-in is enabled. Some buttons depend on the document or installed add-ins."):
            "Whole tabs keep all their standard buttons. Increasing this setting can reveal previously hidden tabs.";
        expected=null;bool same=false;
        try{
            var plan=current.Plan(count,match);
            same=current.IsCurrent(plan);expected=current.Signature(plan);
        }catch(Exception ex){status.Text=ex.Message;}
        apply.Content=offline?"Preview only":match&&!canMatch?"Button setup…":same?"Already applied":"Apply to SOLIDWORKS and exit";
        apply.IsEnabled=!offline&&expected!=null&&!same&&!noSignal;apply.Opacity=apply.IsEnabled?1:.5;
    }
    void SetupInfo(){ButtonSetup.Offer(this);}
    void Apply(){
        if(offline||applying||expected==null)return;
        if(!restore&&localCounter!=null&&localCounter.IsLearning()){
            Refresh("Counting stopped. Review the updated preview before applying.");return;
        }
        applying=true;apply.IsEnabled=false;
        try{
            var actual=link.Tabs();actual.RequireIdle();
            if(actual.Kind!=current.Kind)throw new Exception("The active document type changed. Review the new preview.");
            var bridge=link.RibbonLink();
            Levels.Commit(actual,history,Recovery(actual.Kind),restore?-1:selected,match,bridge,expected,current.Opens,current.Source);
            StopLocal();link.Disconnect();Close();
        }catch(Exception ex){Refresh(ex.Message);}
        finally{applying=false;}
    }
}
