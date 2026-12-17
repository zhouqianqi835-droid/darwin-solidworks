using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public class Evidence {
    public int Seen, Picked, Outside, Offers, SharedSeen, SharedPicked;
    public bool Pin;
    public int Uses {get {return Picked+Outside;}}
    public double External {
        get {return SharedSeen==0 ? 0 : 0.18*SharedPicked/(SharedSeen+12.0);}
    }
    public double Score(int i) {
        // A bounded starting preference, a beta posterior, independent positive
        // evidence and a capped, sample-size-adjusted contribution from peers.
        double prior=0.22-0.008*i;
        return (Picked+4*prior)/(Seen+4)+0.26*Uses/(Uses+6.0)+External;
    }
}
public class Profile {
    public Evidence[] Stats;
    public int Size=6, LastOffer=-1, Streak;
    public int[] Layout;
    public int[] Previous;
    public int PriorSize;
    public Profile(){}
    public Profile(int n){
        Stats=Enumerable.Range(0,n).Select(i=>new Evidence()).ToArray();
        Layout=Enumerable.Range(0,Size).ToArray();
    }
    public int[] Rank(int n){
        return Enumerable.Range(0,Stats.Length).OrderByDescending(i=>Stats[i].Pin)
            .ThenByDescending(i=>Stats[i].Score(i)).ThenBy(i=>i)
            .Take(Math.Max(n,Stats.Count(t=>t.Pin))).ToArray();
    }
    public void Apply(int n){
        var next=Rank(n);
        if(Layout.SequenceEqual(next) && Size==n) return;
        Previous=Layout;PriorSize=Size;Size=n;Layout=next;
    }
    public void Revert(){
        if(Previous==null)return;
        Layout=Previous.Concat(Enumerable.Range(0,Stats.Length).Where(i=>Stats[i].Pin)).Distinct().ToArray();
        Size=PriorSize;Previous=null;
    }
    public int Suggest(int mode){
        int preferred=Catalog.Index(mode,Catalog.Alternatives[mode]);
        var available=Enumerable.Range(0,Stats.Length).Where(i=>!Layout.Contains(i)).ToArray();
        if(available.Length==0) return -1;
        // An unoffered command always gets a turn before another cycle begins.
        return available.OrderBy(i=>Stats[i].Offers).ThenBy(i=>i==LastOffer?1:0)
            .ThenByDescending(i=>(i==preferred?(Streak>=3?1.0:0.08):0)+Stats[i].External)
            .ThenBy(i=>i).First();
    }
    public void Rotate(int i){ if(i>=0){Stats[i].Offers++; LastOffer=i;} }
    public void Log(int mode,int id,int[] visible,int offer){
        if(id<0 || id>=Stats.Length)return;
        foreach(int i in visible.Distinct())Stats[i].Seen++;
        if(visible.Contains(id))Stats[id].Picked++;else Stats[id].Outside++;
        Streak=(id==Catalog.Index(mode,Catalog.Triggers[mode]))?Streak+1:0;
        if(id==offer)Rotate(id);
    }
}
public class Book {
    public Profile[] Profiles=Catalog.Sets.Select(s=>new Profile(s.Length)).ToArray();
    public void Validate(){
        if(Profiles.Length!=4)throw new InvalidDataException();
        for(int m=0;m<4;m++){
            var p=Profiles[m];int n=Catalog.Sets[m].Length;
            if(p.Stats.Length!=n||p.Size<4||p.Size>12||p.Stats.Any(e=>e==null)
              ||p.Layout.Length<4||p.Layout.Any(i=>i<0||i>=n)||p.Layout.Distinct().Count()!=p.Layout.Length
              ||(p.Previous!=null&&p.Previous.Any(i=>i<0||i>=n)))throw new InvalidDataException();
        }
    }
    public void Save(string file){
        string tmp=file+".new";
        File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(this));
        if(File.Exists(file)) File.Replace(tmp,file,null);else File.Move(tmp,file);
    }
    public static Book Read(string path){
        var b=new JavaScriptSerializer().Deserialize<Book>(File.ReadAllText(path));b.Validate();return b;
    }
    public const string Header="context,command,shown,chosen";
    public string Export(){
        var lines=new List<string>{Header};
        for(int m=0;m<4;m++)for(int i=0;i<Profiles[m].Stats.Length;i++){
            var e=Profiles[m].Stats[i];
            if(e.Seen>0)lines.Add(Catalog.Modes[m]+","+Catalog.Sets[m][i].Name+","+e.Seen+","+e.Picked);
        }
        return String.Join(Environment.NewLine,lines);
    }
    public int Import(string[] lines){
        if(lines.Length<2||lines[0]!=Header||lines.Length>1000)throw new InvalidDataException();
        var rows=new Dictionary<Evidence,int[]>();
        foreach(string line in lines.Skip(1)){
            var r=line.Split(',');int m=Array.IndexOf(Catalog.Modes,r[0]),a,b;
            if(m<0||r.Length!=4||!Int32.TryParse(r[2],out a)||!Int32.TryParse(r[3],out b)
                ||a<1||a>10000000||b<0||b>a)throw new InvalidDataException();
            int i=Catalog.Index(m,r[1]); if(i<0)throw new InvalidDataException();
            rows.Add(Profiles[m].Stats[i],new[]{a,b});
        }
        ClearShared();
        foreach(var pair in rows){pair.Key.SharedSeen=pair.Value[0];pair.Key.SharedPicked=pair.Value[1];}
        return rows.Count;
    }
    public void ClearShared(){
        foreach(var p in Profiles)foreach(var s in p.Stats)s.SharedSeen=s.SharedPicked=0;
    }
}

// Compare two abstract plans for the same row of identical holes.
// Coordinates in millimeters. This checks geometry of the row only.
public static class RowTrial {
    public static bool Equivalent(int[] manual,int pitch){
        return manual.Length>=2 && pitch>0 && manual.SequenceEqual(
            Enumerable.Range(0,manual.Length).Select(i=>manual[0]+i*pitch));
    }
}
