using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;

class Simulated : Tabs {
    public string[] List;
    public HashSet<string> Visible;
    public string Fail;
    public int Kind {get;set;}
    public string[] Names(){return List;}
    public string Active {get;set;}
    public bool Shown(string n){return Visible.Contains(n);}
    public void Show(string n,bool on){
        if(Fail==n){Fail=null;throw new IOException("Simulated write failure");}
        if(!List.Contains(n)||!on&&Active==n)throw new Exception("Bad toggle "+n);
        if(on)Visible.Add(n);else Visible.Remove(n);
    }
}
class TestRibbon : Ribbon {
    public Simulated View;
    public int[] Result;
    public bool Reject;
    public void Create(int kind,int[] ids){
        if(Reject)throw new InvalidOperationException("Button readback failed");
        Result=ids.ToArray();
        var names=Library.Pages(ids.Length);
        View.List=View.List.Concat(names).ToArray();
        View.Visible.UnionWith(names);
        View.Visible.Add(Layout.RibbonName);View.Active=Layout.RibbonName;
    }
    public void Remove(int kind){
        if(View.Visible.Contains(Layout.RibbonName)||View.Active==Layout.RibbonName)throw new Exception("Tab still active");
        View.List=View.List.Except(Library.Pages(Result.Length)).ToArray();
    }
}
static class Checks {
    static void Assert(bool value){if(!value)throw new Exception("Layout test failed");}
    public static string Replay(Tabs original,Book b){
        var names=original.Names();var visible=names.Where(original.Shown).ToArray();
        var t=new Simulated{Kind=original.Kind,List=names,Visible=new HashSet<string>(visible),Active=original.Active};
        var p=Layout.Plan(t,b);
        p.Apply(t);
        Assert(t.Visible.SetEquals(p.Compact)&&t.Active==p.Compact[0]);
        t.List=names.Reverse().ToArray();
        p.Restore(t);
        Assert(t.Visible.SetEquals(visible)&&t.Active==original.Active);
        return "PASS";
    }
    public static string Run(){
        var b=new Book();
        var t=new Simulated{Kind=1,List=new[]{"Basic Modeling Tools","Features","Sketch","Evaluate","Simulation","CAM","MBD"},
            Active="Features",Visible=new HashSet<string>{"Features","Sketch","Evaluate","Simulation","CAM"}};
        var old=t.Visible.ToArray();
        Replay(t,b);
        var file=Path.Combine(Path.GetTempPath(),"darwin-test-"+Guid.NewGuid()+".json");
        Focus.Toggle(t,b,file);Assert(t.Visible.SetEquals(new[]{"Basic Modeling Tools"})&&File.Exists(file));
        t.List=t.List.Reverse().ToArray();
        Focus.Toggle(t,b,file);Assert(t.Visible.SetEquals(old)&&t.Active=="Features"&&!File.Exists(file));
        t.Fail="Sketch";
        try{Focus.Toggle(t,b,file);throw new Exception("Expected failure");}catch(IOException){}
        Assert(t.Visible.SetEquals(old)&&t.Active=="Features"&&!File.Exists(file));
        b.Profiles[1].Stats[0].Pin=true;
        Assert(Layout.Plan(t,b).Compact.Contains("Sketch"));
        b.Profiles[0].Stats[5].Outside=10;
        Assert(Layout.Plan(t,b).Compact.Contains("Evaluate"));
        Replay(t,b);
        var bridge=new TestRibbon{View=t};
        b.Profiles[0].Apply(12);
        Focus.Toggle(t,b,file,bridge);
        Assert(t.Active==Layout.RibbonName && t.Visible.Count==1 && bridge.Result.Length==12);
        Assert(bridge.Result.SequenceEqual(b.Profiles[0].Layout.Select(i=>Catalog.Sets[0][i].Id)));
        Focus.Toggle(t,b,file,bridge);Assert(t.Visible.SetEquals(old)&&t.Active=="Features"&&!File.Exists(file));
        bridge.Reject=true;
        try{Focus.Toggle(t,b,file,bridge);throw new Exception("Expected failed ribbon");}catch(InvalidOperationException){}
        Assert(t.Visible.SetEquals(old)&&t.Active=="Features"&&!File.Exists(file));
        bridge.Reject=false;t.Fail="Sketch";
        try{Focus.Toggle(t,b,file,bridge);throw new Exception("Expected partial hide failure");}catch(IOException){}
        Assert(t.Visible.SetEquals(old)&&!t.List.Contains(Layout.RibbonName)&&!File.Exists(file));
        foreach(int kind in new[]{2,3}){
            var names=kind==2?new[]{"Basic Assembly Tools","Assembly","Sketch","Evaluate"}:new[]{"Basic Drawing Tools","Annotation","View Layout"};
            Replay(new Simulated{Kind=kind,List=names,Active=names[1],Visible=new HashSet<string>(names)},b);
        }
        return "PASS: part, assembly, drawing, pins, frequent use, persisted restore, hidden baseline, reordered tabs, 12 matched commands, rejected buttons, injected failure rollback";
    }
}
