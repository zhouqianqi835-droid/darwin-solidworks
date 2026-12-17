using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;

public partial class Darwin {
    TextBlock cadState,cadPlan;
    Button applyButton;
    string previewKey;
    bool changing,preferTabs;
    Button switchMode;
    static string StateFile(int kind){return Path.Combine(Folder,"restore-tabs-"+kind+".json");}
    static string Preview(Layout x){
        return x.ButtonIds!=null ? x.Visible.Length+" tabs → Darwin Focus   ·   "+x.ButtonIds.Length+" matching buttons":
            x.Visible.Length+" tabs → "+String.Join("  +  ",x.Compact);
    }
    void StatusPanel(){
        // Redrawing replaces the containing panel. WPF text elements must
        // belong to just one logical parent, including during reconnects.
        cadState=Txt("",12,muted);
        cadPlan=Txt("",13,ink,true);
        applyButton=Btn("Checking…",ApplyNative,green,bg,36);
        applyButton.IsEnabled=false;
        switchMode=Btn("Tabs only",()=>{preferTabs=!preferTabs;RefreshNative();},line,ink,24);
        switchMode.Visibility=Visibility.Collapsed;
        heading.Children.Add(Box(Stack(Row(Cap("SOLIDWORKS   /   COMMANDMANAGER",blue),switchMode),Spacer(5),
            cadPlan,Spacer(4),cadState,Spacer(6),applyButton),card,10));
        heading.Children.Add(Spacer(5));
    }
    void Enabled(int[] available){
        foreach(var kv in displayed){
            bool ok=available.Contains(kv.Key);
            kv.Value.IsEnabled=ok;
            kv.Value.Opacity=ok?1.0:0.33;
            if(!ok)kv.Value.ToolTip="Unavailable in the current SOLIDWORKS state.";
            else kv.Value.ToolTip=Tools[kv.Key].Hint;
            ToolTipService.SetShowOnDisabled(kv.Value,true);
        }
    }
    void Block(string reason,string details="No CommandManager change will be made."){
        if(applyButton==null)return;
        switchMode.Visibility=Visibility.Collapsed;
        previewKey=null;applyButton.IsEnabled=false;applyButton.Content="Layout paused";
        applyButton.Opacity=0.55;
        cadPlan.Text=reason;cadState.Text=details;
    }
    string PlanKey(Layout plan){
        return plan.Type+"|"+plan.Selected+"|"+String.Join("|",plan.Visible)+"|"+
            String.Join("|",plan.Compact)+"|"+String.Join(",",plan.ButtonIds??new int[0]);
    }
    void RefreshNative(){
        if(!link.Connected||changing||!ready||applyButton==null||WindowState==WindowState.Minimized)return;
        try{
            var busy=link.Busy();
            var current=link.Available(mode,displayed.Keys.Union(P.Layout).ToArray());
            Enabled(current);
            if(busy.Length>0){
                Block(busy,current.Intersect(P.Layout).Count()+" of "+P.Layout.Length+" selected tools available. Layout changes paused.");
                return;
            }
            if(mode==1){Block("Finish the sketch before applying a layout.");return;}
            var actual=link.Tabs();
            if(actual.Kind!=(mode==0?1:mode)){Block("Document changed. Checking again…");return;}
            var path=StateFile(actual.Kind);
            var restore=File.Exists(path);
            if(restore){
                switchMode.Visibility=Visibility.Collapsed;
                previewKey="restore"+actual.Kind;
                cadPlan.Text="Saved layout available   ·   "+actual.Active+" selected";
                cadState.Text="Restore the previous tabs before applying another layout.";
                applyButton.Content="Restore SOLIDWORKS tabs";
            }else{
                bool hasBridge=link.RibbonLink()!=null;
                switchMode.Visibility=hasBridge?Visibility.Visible:Visibility.Collapsed;
                switchMode.Content=preferTabs?"Match buttons":"Tabs only";
                var plan=Layout.Plan(actual,live,hasBridge&&!preferTabs);
                previewKey=PlanKey(plan);
                cadPlan.Text=Preview(plan);
                bool match=plan.ButtonIds!=null;
                if(!match && plan.Added.Length==0 && plan.Removed.Length==0 && plan.Selected==plan.Compact[0]){
                    Block("Already using "+String.Join(" + ",plan.Compact),hasBridge?"Select Match buttons for a custom tab.":"Exact buttons require the Darwin Focus add-in.");
                    if(hasBridge)switchMode.Visibility=Visibility.Visible;
                    return;
                }
                cadState.Text=match?"The add-in will verify the button order before hiding tabs.":
                    (hasBridge?"Tabs only. Choose Match buttons to use the add-in.":"Tabs only. Exact buttons require the Darwin Focus add-in.");
                applyButton.Content=match?"Apply buttons to SOLIDWORKS and minimize":"Apply tabs to SOLIDWORKS and minimize";
            }
            applyButton.IsEnabled=true;applyButton.Opacity=1;
        }catch(Exception e){
            Enabled(new int[0]);
            Block(e is System.Runtime.InteropServices.COMException?"Waiting for SOLIDWORKS…":e.Message);
        }
    }
    void ApplyNative(){
        if(!ready||!link.Connected||changing||previewKey==null)return;
        changing=true;
        bool acquired;
        using(var mutex=new System.Threading.Mutex(true,"Local\\DarwinCommandTabs2025",out acquired)){
            try{
            if(!acquired)throw new Exception("Another layout operation is in progress.");
                var actual=link.Tabs();actual.RequireIdle();
                var bridge=link.RibbonLink();string path=StateFile(actual.Kind);
                bool restore=File.Exists(path);
                if(!restore&&preferTabs)bridge=null;
                var key=restore?"restore"+actual.Kind:PlanKey(Layout.Plan(actual,live,bridge!=null));
                if(previewKey!=key)throw new Exception("Layout changed. Review the updated preview first.");
                global::Focus.Toggle(actual,live,path,bridge);
                Say(restore?"Original tabs restored.":"Applied and checked in SOLIDWORKS.");
                if(!restore){Topmost=false;WindowState=WindowState.Minimized;}
            }catch(Exception ex){Say(ex.Message);}
            finally{if(acquired)mutex.ReleaseMutex();changing=false;RefreshNative();}
        }
    }
}
