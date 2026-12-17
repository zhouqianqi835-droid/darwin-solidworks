using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;

interface Tabs {
    int Kind {get;}
    string[] Names();
    bool Shown(string name);
    void Show(string name,bool state);
    string Active {get;set;}
}
sealed class NativeTabs : Tabs {
    readonly ISldWorks app;
    readonly IModelDoc2 model;
    readonly IModelDocExtension ext;
    public int Kind {get;private set;}
    public NativeTabs():this((ISldWorks)Marshal.GetActiveObject("SldWorks.Application")){}
    public NativeTabs(ISldWorks current){
        app=current;
        if(app.RevisionNumber().Split('.')[0]!="33")throw new Exception("Open SOLIDWORKS 2025.");
        model=(IModelDoc2)app.IActiveDoc2;
        if(model==null)throw new Exception("First open a part, assembly or drawing.");
        Kind=model.GetType();ext=model.Extension;
        if(Kind<1||Kind>3)throw new Exception("Unsupported document type.");
        if(Kind!=3&&model.GetActiveSketch2()!=null)
            throw new Exception("Finish editing the sketch before switching layouts.");
    }
    void Guard(){
        if(!Object.ReferenceEquals(model,app.IActiveDoc2))throw new Exception("The active document changed. Return to the original document and try again.");
    }
    public static string Busy(ISldWorks server){
        int id; string title; bool active;
        server.GetRunningCommandInfo(out id,out title,out active);
        if(!active && id<=0)return "";
        if(String.IsNullOrWhiteSpace(title)||title.Trim()=="Message"){
            var tool=Catalog.Sets.SelectMany(set=>set).FirstOrDefault(t=>t.Id==id);
            title=tool==null?"the current command":tool.Name;
        }
        return "Finish or cancel "+title+" in SOLIDWORKS first.";
    }
    public void RequireIdle(){
        Guard();string busy=Busy(app);if(busy.Length!=0)throw new InvalidOperationException(busy);
    }
    public string[] Names(){
        Guard();return ((Array)ext.GetCommandTabs()).Cast<string>().ToArray();
    }
    public string[] VisibleFrom(string[] names){
        Guard();
        var shown=names.Where((s,i)=>ext.get_CommandTabVisible(i)).ToArray();
        if(!names.SequenceEqual(Names()))throw new Exception("The tab list changed. Try again when the document is ready.");
        return shown;
    }
    int Index(string name){
        var names=Names();int i=Array.IndexOf(names,name);
        if(i<0||Array.LastIndexOf(names,name)!=i)throw new Exception("CommandManager tab missing or ambiguous: "+name);
        return i;
    }
    public bool Shown(string name){return ext.get_CommandTabVisible(Index(name));}
    public void Show(string name,bool state){
        RequireIdle();
        int i=Index(name);
        if(ext.get_CommandTabVisible(i)!=state)ext.set_CommandTabVisible(i,state);
        if(Shown(name)!=state)throw new Exception("SOLIDWORKS did not accept a visibility change for "+name);
    }
    public string Active {
        get{Guard();return ext.ActiveCommandTab;}
        set{RequireIdle();Index(value);if(Active!=value)ext.ActiveCommandTab=value;
            if(Active!=value)throw new Exception("Could not activate "+value);}
    }
}
sealed class Layout {
    public int Preset;
    public const string RibbonName="Darwin Focus";
    public int[] ButtonIds;
    public int Type;
    public string Selected;
    public string[] Visible;
    public string[] Compact;
    public string[] Added;
    public string[] Removed;
    public static Layout Plan(Tabs tabs,Book book,bool ribbon=false){
        string[] names=tabs.Names();
        if(names.Length==0||names.Distinct().Count()!=names.Length)throw new Exception("No unique tab layout found.");
        var selected=tabs.Active;
        var native=tabs as NativeTabs;
        var visible=native==null?names.Where(tabs.Shown).ToArray():native.VisibleFrom(names);
        if(!visible.Contains(selected))throw new Exception("Finish the active command and retry from a visible tab.");
        int kind=tabs.Kind;
        if(ribbon){
            if(names.Contains(RibbonName))throw new Exception("A Darwin Focus tab already exists. Restore the previous layout first.");
            int m=kind==1?0:kind;
            return new Layout{Type=kind,Selected=selected,Visible=visible,Compact=new[]{RibbonName},
                ButtonIds=book.Profiles[m].Layout.Select(index=>Catalog.Sets[m][index].Id).ToArray(),
                Added=new[]{RibbonName},Removed=visible};
        }
        string[][] choices={new[]{"Basic Modeling Tools","Features"},new[]{"Basic Assembly Tools","Assembly"},new[]{"Basic Drawing Tools","View Layout"}};
        string main=choices[kind-1].FirstOrDefault(x=>names.Contains(x));
        if(main==null)throw new Exception("No supported English modeling tab was found. No changes made.");
        var keep=new List<string>{main};
        // Always keep the main tab first. Add pinned groups and at most one
        // extra high-use group. Do not infer disuse from hidden native tabs.
        var groups=new Dictionary<string,double>();
        int[] modes=kind==1?new[]{0,1}:kind==2?new[]{2,1}:new[]{3};
        foreach(int m in modes){
            var p=book.Profiles[m];
            for(int i=0;i<p.Stats.Length;i++){
                var e=p.Stats[i];var tool=Catalog.Sets[m][i].Name;
                string group=Group(m,tool);
                if(group==null||!names.Contains(group)||group==main)continue;
                if(e.Pin&&!keep.Contains(group))keep.Add(group);
                if((e.Uses>=3||e.SharedSeen>=20)&&p.Layout.Contains(i)){
                    double score=e.Score(i);
                    if(score>=0.32)groups[group]=Math.Max(groups.ContainsKey(group)?groups[group]:0,score);
                }
            }
        }
        var extra=groups.Where(x=>!keep.Contains(x.Key)).OrderByDescending(x=>x.Value).ThenBy(x=>x.Key).FirstOrDefault();
        if(extra.Key!=null)keep.Add(extra.Key);
        return new Layout{Type=kind,Selected=selected,Visible=visible,Compact=keep.ToArray(),
            Added=keep.Except(visible).ToArray(),Removed=visible.Except(keep).ToArray()};
    }
    internal static string Group(int mode,string name){
        if(name=="Measure"||name=="Interference Detection"||name=="Mass Properties"||name=="Hole Alignment")return "Evaluate";
        if(name=="Isometric"||name=="Zoom to Fit"||name=="Normal To")return null;
        if(name=="Sketch"||mode==1)return "Sketch";
        if(mode==0)return "Features";
        if(mode==2)return "Assembly";
        if(name.Contains("View"))return "View Layout";
        return "Annotation";
    }
    public void Apply(Tabs t){
        foreach(string s in Compact)t.Show(s,true);
        t.Active=Compact[0];
        foreach(string s in Removed)t.Show(s,false);
        t.Active=Compact[0];
        if(t.Active!=Compact[0]||!new HashSet<string>(t.Names().Where(t.Shown)).SetEquals(Compact))
            throw new Exception("SOLIDWORKS did not retain the compact layout.");
    }
    public void Restore(Tabs t){
        if(Type!=t.Kind||!Visible.Contains(Selected)||Compact.Length==0||
           !Added.SequenceEqual(Compact.Except(Visible))||!Removed.SequenceEqual(Visible.Except(Compact)))
            throw new Exception("The restore file did not match this layout.");
        var names=t.Names();
        foreach(string s in Visible.Where(names.Contains))t.Show(s,true);
        if(!names.Contains(Selected))throw new Exception("Original active tab unavailable. Re-enable the corresponding add-in.");
        t.Active=Selected;
        foreach(string s in Added.Where(names.Contains))t.Show(s,false);
        t.Active=Selected;
        if(t.Active!=Selected||Visible.Any(s=>!names.Contains(s)||!t.Shown(s))||Added.Any(s=>names.Contains(s)&&t.Shown(s)))
            throw new Exception("Some tabs could not be restored. Keep the backup and retry with the original add-ins loaded.");
    }
}
interface Ribbon {
    void Create(int kind,int[] ids);
    void Remove(int kind);
}
static class Focus {
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
    static readonly string Folder=AppDomain.CurrentDomain.BaseDirectory;
    public static void Toggle(Tabs tabs,Book b,string path,Ribbon ribbon=null){
        if(File.Exists(path)){
            var saved=Json.Deserialize<Layout>(File.ReadAllText(path));
            saved.Restore(tabs);
            if(saved.ButtonIds!=null&&ribbon!=null)ribbon.Remove(saved.Type);
            File.Delete(path);return;
        }
        var plan=Layout.Plan(tabs,b,ribbon!=null);
        Install(tabs,plan,path,ribbon);
    }
    public static void Install(Tabs tabs,Layout plan,string path,Ribbon ribbon){
        if(plan.Type!=tabs.Kind||(ribbon!=null)!=(plan.ButtonIds!=null))throw new Exception("The layout request changed. Try again.");
        if(tabs.Active!=plan.Selected||!new HashSet<string>(tabs.Names().Where(tabs.Shown)).SetEquals(plan.Visible))
            throw new Exception("The current tabs changed. Review your preview again.");
        if(plan.Added.Length+plan.Removed.Length==0&&plan.Selected==plan.Compact[0])return;
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".new";
        File.WriteAllText(tmp,Json.Serialize(plan));
        File.Move(tmp,path);
        bool created=false;
        try{
            if(ribbon!=null){ribbon.Create(plan.Type,plan.ButtonIds);created=true;}
            plan.Apply(tabs);
        }
        catch{
            try{plan.Restore(tabs);if(created)ribbon.Remove(plan.Type);File.Delete(path);}
            catch{throw new Exception("Restore incomplete. Return to the original document and run Darwin Focus again. Keep "+path);}
            throw;
        }
    }
#if !PALETTE
    [STAThread] public static int Main(string[] args){
        bool check=args.Length==2&&args[0]=="--check";
        bool test=args.Length==2&&args[0]=="--test";
        if(args.Length>0&&!check&&!test)return 2;
        bool first;
        using(var mutex=new System.Threading.Mutex(true,"Local\\DarwinCommandTabs2025",out first)){
            if(!first)return 3;
            try{
                if(test){File.WriteAllText(args[1],Checks.Run());return 0;}
                var tabs=new NativeTabs();
                string path=Path.Combine(Folder,"restore-tabs-"+tabs.Kind+".json");
                var b=new Book();
                string history=Path.Combine(Folder,"usage.json");
                if(File.Exists(history)&&(!File.Exists(path)||check))b=Book.Read(history);
                if(check){
                    var plan=Layout.Plan(tabs,b);
                    File.WriteAllText(args[1],"Read only. Visible: "+plan.Visible.Length+"; planned: "+
                        String.Join(", ",plan.Compact)+"; simulated round trip: "+Checks.Replay(tabs,b));
                }else {tabs.RequireIdle();Toggle(tabs,b,path);}
                return 0;
            }catch(Exception ex){
                if(test||check)File.WriteAllText(args[1],ex.ToString());
                else System.Windows.Forms.MessageBox.Show(ex is COMException?
                    "Check that SOLIDWORKS 2025 is open and ready. "+ex.Message:ex.Message,"Darwin Focus");
                return 1;
            }
        }
    }
#endif
}
