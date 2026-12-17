using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

sealed class RankedItem {
    public string Name,Group;
    public int Id,Order;
    public long Uses,Peak,Personal;
    public bool Pin;
    public double Tie;
    public override string ToString(){return Name;}
}
sealed class Levels {
    public readonly string[] Names,Now,Original;
    public readonly string Active,Initial;
    public readonly Layout Saved;
    public readonly int Kind,Mode;
    public readonly RankedItem[] Buttons,Groups;
    public readonly Dictionary<int,int> Opens;
    public readonly RankingSource Source;
    public Levels WithSource(Book history,RankingSource source){
        var snapshot=new Simulated{Kind=Kind,List=Names,Visible=new HashSet<string>(Now),Active=Active};
        return new Levels(snapshot,history,Saved,Opens,source);
    }
    public static Layout Read(string path){
        return !File.Exists(path)?null:new JavaScriptSerializer().Deserialize<Layout>(File.ReadAllText(path));
    }
    public Levels(Tabs t,Book history,Layout saved,Dictionary<int,int> opens=null,RankingSource source=null){
        Source=source??RankingSource.Local;
        Opens=opens??new Dictionary<int,int>();
        Saved=saved;Kind=t.Kind;Mode=Kind==1?0:Kind;
        if(Kind<1||Kind>3||saved!=null&&saved.Type!=Kind)throw new Exception("Wrong document type for this backup.");
        Names=t.Names();Active=t.Active;
        if(Names.Length==0||Names.Distinct().Count()!=Names.Length)throw new Exception("Could not identify unique SOLIDWORKS tabs.");
        var native=t as NativeTabs;
        Now=native==null?Names.Where(t.Shown).ToArray():native.VisibleFrom(Names);
        if(!Now.Contains(Active))throw new Exception("Finish the current command and try again.");
        Original=saved==null?Now:saved.Visible;
        Initial=saved==null?Active:saved.Selected;
        if(Original==null||!Original.Contains(Initial))throw new Exception("The layout backup is incomplete.");
        var entries=new Dictionary<int,RankedItem>();
        foreach(var x in Library.All.Values.Where(x=>x.Fits(Kind))){
            int n;Opens.TryGetValue(x.Id,out n);
            entries[x.Id]=new RankedItem{Name=x.Name,Id=x.Id,Group=x.Group,Uses=n,Order=1000+x.Id};
        }
        // The legacy file has positional indices. Merge by ID, preserving that
        // schema. A sketch command may also appear in the main document list.
        foreach(var m in (Kind==3?new[]{Mode}:new[]{Mode,1})){
            var p=history.Profiles[m];
            for(int i=0;i<p.Stats.Length;i++){
                var tool=Catalog.Sets[m][i];var stat=p.Stats[i];var item=entries[tool.Id];
                item.Uses+=stat.Uses;item.Pin|=stat.Pin;item.Tie+=stat.External;
                if(item.Order>=1000){
                    item.Order=(m==Mode?0:100)+i;
                    item.Group=Layout.Group(m,tool.Name)??"";
                }
            }
        }
        foreach(var item in entries.Values){
            item.Personal=item.Uses;
            if(Source.Key!=0){
                int n;Source.Scores.TryGetValue(item.Id,out n);
                item.Uses=n;
            }
        }
        Buttons=Rank(entries.Values);
        var tabItems=new List<RankedItem>();
        var created=saved!=null&&saved.ButtonIds!=null?saved.Added:new string[0];
        int index=0;
        foreach(string name in Names.Except(created)){
            var assigned=Buttons.Where(c=>c.Group.Length>0&&String.Equals(c.Group,name.Trim(),StringComparison.OrdinalIgnoreCase)).ToArray();
            tabItems.Add(new RankedItem{Name=name,Order=(Original.Contains(name)?0:10000)+index++,
                Uses=assigned.Sum(e=>e.Uses),Peak=assigned.Select(e=>e.Uses).DefaultIfEmpty().Max(),
                Personal=assigned.Sum(e=>e.Personal),Pin=assigned.Any(e=>e.Pin),Tie=assigned.Sum(e=>e.Tie)});
        }
        Groups=Rank(tabItems);
    }
    static RankedItem[] Rank(IEnumerable<RankedItem> values){
        return values.OrderByDescending(x=>x.Uses).ThenByDescending(x=>x.Peak)
            .ThenByDescending(x=>x.Personal).ThenByDescending(x=>x.Pin).ThenByDescending(x=>x.Tie).ThenBy(x=>x.Order).ToArray();
    }
    public RankedItem[] Pool(bool buttons){return buttons?Buttons:Groups;}
    public int Minimum(bool buttons){return Pool(buttons).Count(x=>x.Pin||x==Pool(buttons)[0]);}
    public RankedItem[] Keep(int count,bool buttons){
        var pool=Pool(buttons);
        if(count<1||count>pool.Length)throw new ArgumentOutOfRangeException("count");
        int remaining=Math.Max(count,Minimum(buttons))-pool.Count(x=>x.Pin);
        var chosen=new List<RankedItem>();
        foreach(var x in pool){
            if(!x.Pin){
                if(remaining==0)continue;
                remaining--;
            }
            chosen.Add(x);
        }
        return chosen.ToArray();
    }
    public int Pick(bool buttons){
        var pool=Pool(buttons);long total=pool.Sum(x=>x.Uses);
        if(total==0)return Math.Max(Minimum(buttons),Math.Min(pool.Length,buttons?1:Original.Length));
        long seen=pool.Where(x=>x.Pin).Sum(x=>x.Uses);
        int n=pool.Count(x=>x.Pin);
        foreach(var item in pool){
            if(seen*5>=total*4)break;
            if(!item.Pin){seen+=item.Uses;n++;}
        }
        return Math.Max(n,Minimum(buttons));
    }
    public int PreviousCount(bool buttons){
        int count=Saved==null?0:buttons?(Saved.ButtonIds??new int[0]).Length:Saved.ButtonIds==null?Saved.Compact.Length:0;
        return Math.Min(Pool(buttons).Length,Math.Max(Minimum(buttons),count>0?count:Pick(buttons)));
    }
    public Layout Plan(int count,bool buttons){
        if(Original.Any(s=>!Names.Contains(s)))throw new Exception("Re-enable the original add-ins before changing layouts.");
        var items=Keep(count,buttons);
        var dest=buttons?Library.Pages(items.Length):items.Select(x=>x.Name).ToArray();
        if(buttons&&Groups.Any(g=>dest.Contains(g.Name)))throw new Exception("An existing Darwin Focus tab would conflict. Restore the earlier layout first.");
        return new Layout{Type=Kind,Selected=Initial,Visible=Original,Compact=dest,
            Added=dest.Except(Original).ToArray(),Removed=Original.Except(dest).ToArray(),
            ButtonIds=buttons?items.Select(x=>x.Id).ToArray():null};
    }
    public bool IsCurrent(Layout proposal){
        if(Active!=proposal.Compact[0]||!new HashSet<string>(Now).SetEquals(proposal.Compact))return false;
        return proposal.ButtonIds==null||Saved!=null&&Saved.ButtonIds!=null&&Saved.ButtonIds.SequenceEqual(proposal.ButtonIds);
    }
    public string Signature(Layout plan){
        return new JavaScriptSerializer().Serialize(new{Kind,Now,Active,Original,Initial,Saved,source=Source.Key,plan});
    }
    public static void Commit(Tabs actual,Book history,string path,int count,bool buttons,Ribbon bridge,string expected,Dictionary<int,int> opens=null,RankingSource source=null){
        bool first;
        using(var guard=new System.Threading.Mutex(true,"Local\\DarwinCommandTabs2025",out first)){
            if(!first)throw new Exception("Another layout change is in progress.");
            try{
                var baseline=new Levels(actual,history,Read(path),opens,source);
                var plan=count<0?null:baseline.Plan(count,buttons);
                if(expected!=baseline.Signature(plan))throw new Exception("The current layout changed. Check the preview and try again.");
                if(plan!=null&&buttons&&bridge==null)throw new Exception("The Darwin Focus add-in is no longer active.");
                if(baseline.Saved!=null)Focus.Toggle(actual,history,path,bridge);
                if(plan!=null)Focus.Install(actual,plan,path,buttons?bridge:null);
            }finally{guard.ReleaseMutex();}
        }
    }
}
