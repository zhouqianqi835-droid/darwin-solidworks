using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

// Each level is computed against the initial document-type layout, even
// when switching between presets in separate runs of Darwin.
sealed class Levels {
    public static readonly string[] Labels={"Minimal","Balanced","Detailed"};
    public static readonly int[] TabLimits={1,2,4};
    public static readonly int[] ToolLimits={4,8,12};
    static readonly string[][] Core={
        new[]{"Basic Modeling Tools","Features","Sketch","Evaluate"},
        new[]{"Basic Assembly Tools","Assembly","Sketch","Evaluate"},
        new[]{"Basic Drawing Tools","View Layout","Annotation","Sketch"}
    };
    public readonly string[] Names,Now,Original;
    public readonly string Active,Initial;
    public readonly Layout Saved;
    public readonly int Kind,Mode,Pick;
    readonly Book book;
    public Profile Profile {get{return book.Profiles[Mode];}}
    public static Layout Read(string path){
        return !File.Exists(path)?null:new JavaScriptSerializer().Deserialize<Layout>(File.ReadAllText(path));
    }
    public Levels(Tabs t,Book history,Layout saved){
        book=history;Saved=saved;Kind=t.Kind;Mode=Kind==1?0:Kind;
        if(Kind<1||Kind>3||saved!=null&&saved.Type!=Kind)throw new Exception("Wrong document type for this backup.");
        Names=t.Names();Active=t.Active;
        if(Names.Length==0||Names.Distinct().Count()!=Names.Length)throw new Exception("Could not identify unique SOLIDWORKS tabs.");
        var native=t as NativeTabs;
        Now=native==null?Names.Where(t.Shown).ToArray():native.VisibleFrom(Names);
        if(!Now.Contains(Active))throw new Exception("Finish the current command before changing tabs.");
        Original=saved==null?Now:saved.Visible;
        Initial=saved==null?Active:saved.Selected;
        if(Original==null||!Original.Contains(Initial))throw new Exception("The layout backup is incomplete.");
        var p=Profile;
        long total=p.Stats.Sum(e=>(long)e.Uses);
        Pick=1;
        if(total>=10){
            for(int i=0;i<3;i++){
                Pick=i;
                if(p.Rank(ToolLimits[i]).Sum(j=>(long)p.Stats[j].Uses)>=0.8*total)break;
            }
        }
    }
    public int[] Commands(int level){
        return Profile.Rank(ToolLimits[level]).Select(i=>Catalog.Sets[Mode][i].Id).ToArray();
    }
    public string[] Items(int level,bool match){
        if(match)return Profile.Rank(ToolLimits[level]).Select(i=>Catalog.Sets[Mode][i].Name).ToArray();
        var defaults=Core[Kind-1];
        string main=defaults.Take(2).FirstOrDefault(Names.Contains);
        if(main==null)throw new InvalidOperationException("The basic tabs for this English SOLIDWORKS document are unavailable.");
        // Keep originally visible groups. Promote frequently used commands,
        // but never introduce a previously hidden specialist tab by guessing.
        var tabs=new List<string>{main};
        var extras=new Dictionary<string,double>();
        foreach(var m in (Kind==3?new[]{Mode}:new[]{Mode,1})){
            var p=book.Profiles[m];
            for(int i=0;i<p.Stats.Length;i++){
                var item=p.Stats[i];
                string group=Layout.Group(m,Catalog.Sets[m][i].Name);
                if(group==null||!Names.Contains(group))continue;
                if(item.Pin&&!tabs.Contains(group))tabs.Add(group);
                if(!Original.Contains(group))continue;
                if(!extras.ContainsKey(group))extras[group]=0;
                extras[group]+=item.Uses+10*item.External;
            }
        }
        var priority=defaults.Skip(2).Concat(defaults.Skip(1).Take(1)).Concat(Original)
            .Where(n=>Original.Contains(n)&&Names.Contains(n)&&!tabs.Contains(n)).Distinct();
        foreach(var n in priority.OrderByDescending(n=>extras.ContainsKey(n)?extras[n]:0)){
            if(tabs.Count>=TabLimits[level])break;
            tabs.Add(n);
        }
        return tabs.ToArray();
    }
    public Layout Plan(int level,bool match){
        if(level<0||level>=Labels.Length)throw new ArgumentOutOfRangeException("level");
        if(Original.Any(s=>!Names.Contains(s)))throw new Exception("Re-enable the original add-ins before changing levels.");
        if(match&&Names.Contains(Layout.RibbonName)&&(Saved==null||Saved.ButtonIds==null))
            throw new Exception("A tab named Darwin Focus already exists. Its contents will be preserved.");
        var dest=match?new[]{Layout.RibbonName}:Items(level,false);
        return new Layout{Preset=level+1,Type=Kind,Selected=Initial,Visible=Original,Compact=dest,
            Added=dest.Except(Original).ToArray(),Removed=Original.Except(dest).ToArray(),
            ButtonIds=match?Commands(level):null};
    }
    public bool IsCurrent(Layout proposal){
        if(Active!=proposal.Compact[0]||!new HashSet<string>(Now).SetEquals(proposal.Compact))return false;
        return proposal.ButtonIds==null||Saved!=null&&Saved.ButtonIds!=null&&Saved.ButtonIds.SequenceEqual(proposal.ButtonIds);
    }
    public string Signature(Layout plan){
        return new JavaScriptSerializer().Serialize(new{Kind,Now,Active,Original,Initial,Saved,plan});
    }
    public static void Commit(Tabs actual,Book history,string path,int choice,bool match,Ribbon bridge,string expected){
        bool first;
        using(var guard=new System.Threading.Mutex(true,"Local\\DarwinCommandTabs2025",out first)){
            if(!first)throw new Exception("Another layout change is in progress.");
            try{
                var baseline=new Levels(actual,history,Read(path));
                var plan=choice<0?null:baseline.Plan(choice,match);
                if(expected!=baseline.Signature(plan))throw new Exception("The current layout changed. Check the preview and try again.");
                if(plan!=null&&match&&bridge==null)throw new Exception("The Darwin Focus add-in is no longer active.");
                if(baseline.Saved!=null){
                    // Restore first so a failed replacement can never strand
                    // the user on a partially installed level.
                    Focus.Toggle(actual,history,path,bridge);
                }
                if(plan!=null)Focus.Install(actual,plan,path,match?bridge:null);
            }finally{guard.ReleaseMutex();}
        }
    }
}
