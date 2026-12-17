using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Collections.Generic;

static class SetupChecks {
    internal static Simulated Part(){
        var tabs=new[]{"Basic Modeling Tools","Features","Sketch","Sketch Ink","Surfaces","Evaluate","SOLIDWORKS CAM",
            "SOLIDWORKS CAM TBM","Simulation","Analysis Preparation"};
        return new Simulated{Kind=1,List=tabs,Active="Features",Visible=new HashSet<string>(tabs.Where(s=>s!="Sketch Ink"&&s!="Surfaces"))};
    }
    internal static Book History(){
        var b=new Book();
        var p=b.Profiles[0];p.Stats[0].Outside=5;p.Stats[1].Outside=2;p.Stats[5].Outside=3;p.Stats[6].Outside=3;
        return b;
    }
    static void Assert(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static void Do(Simulated t,Book b,int i,string path,TestRibbon r=null){
        var l=new Levels(t,b,Levels.Read(path));
        var plan=i<0?null:l.Plan(i,r!=null);
        Levels.Commit(t,b,path,i,r!=null,r,l.Signature(plan));
        if(i>=0)Assert(t.Visible.SetEquals(plan.Compact)&&t.Active==plan.Compact[0],"target differs");
    }
    static void Sequences(string file){
        var b=History();var t=Part();var before=t.Visible.ToArray();
        var r=new TestRibbon{View=t};
        var source=new Levels(t,b,null);
        Assert(source.Pick==0&&new Levels(t,new Book(),null).Pick==1,"recommendation");
        Assert(source.Items(0,false).Single()=="Basic Modeling Tools","minimal tab");
        foreach(int n in new[]{0,2,1}){
            Do(t,b,n,file);Assert(t.Visible.Count==Levels.TabLimits[n],"tab level");
            Assert(Levels.Read(file).Visible.SequenceEqual(before),"lost baseline");
        }
        foreach(int n in new[]{1,0,2}){
            Do(t,b,n,file,r);Assert(r.Result.Length==Levels.ToolLimits[n],"button count");
            Assert(Levels.Read(file).Visible.SequenceEqual(before),"lost original");
        }
        Do(t,b,-1,file,r);
        Assert(t.Visible.SetEquals(before)&&t.Active=="Features"&&!File.Exists(file),"restore after repeated changes");
        Do(t,b,0,file);t.Fail="Simulation";
        try{Do(t,b,2,file);throw new Exception("write failure ignored");}catch(IOException){}
        Assert(File.Exists(file),"incomplete restore lost backup");
        Do(t,b,-1,file);Assert(t.Visible.SetEquals(before),"recovery");
        t.Fail="Sketch";
        try{Do(t,b,0,file);throw new Exception("hide failure ignored");}catch(IOException){}
        Assert(!File.Exists(file)&&t.Visible.SetEquals(before),"apply rollback");
        var old=source.Signature(source.Plan(2,false));t.Active="Sketch";
        try{Levels.Commit(t,b,file,2,false,null,old);throw new Exception("stale accepted");}
        catch(Exception e){Assert(e.Message.Contains("changed"),"stale preview");}
        Assert(!File.Exists(file),"stale write");
        t.Active="Features";
        b.Profiles[0].Stats[5].Pin=true;
        Assert(new Levels(t,b,null).Items(0,false).Contains("Evaluate"),"pin ignored");
        foreach(int k in new[]{2,3}){
            var names=k==2?new[]{"Basic Assembly Tools","Assembly","Sketch","Evaluate","CAM"}:
                new[]{"Basic Drawing Tools","View Layout","Annotation","Sketch","CAM"};
            var u=new Simulated{Kind=k,List=names,Visible=new HashSet<string>(names),Active=names[1]};
            foreach(int n in new[]{0,1,2})Do(u,b,n,file);
            Do(u,b,-1,file);Assert(u.Visible.SetEquals(names)&&u.Active==names[1],"wrong context");
        }
    }
    public static int Run(string dir){
        var report=Path.Combine(dir,"setup-tests.txt");
        try{
            string path=Path.Combine(dir,Guid.NewGuid()+".json");
            Assert(ButtonSetup.PayloadCheck(),"button assembly missing");
            Sequences(path);
            var result=Checks.Run();
            Darwin.Exercise(dir);
            File.WriteAllText(report,result+Environment.NewLine+"PASS: three levels per document type, eight-tab baseline, reopening, changing levels, 4/8/12 buttons, failed restore retry, pinned tool, stale preview, WPF previews");
            return 0;
        }catch(Exception e){File.WriteAllText(report,e.ToString());return 1;}
    }
}
public partial class Darwin {
    internal static void Exercise(string dir){
        var d=new Darwin(true);
        d.history=SetupChecks.History();
        var t=SetupChecks.Part();
        d.current=new Levels(t,d.history,null);d.offline=true;
        d.Draw();d.EditorImage(dir,"layout-sample");
        d.offline=false;d.Draw();d.EditorImage(dir,"layout-minimal");
        var label=d.apply.Content.ToString();
        if(!d.apply.IsEnabled||!label.EndsWith("exit"))throw new Exception("Apply unavailable");
        d.choices[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(d.selected!=1)throw new Exception("Selector failed");
        d.EditorImage(dir,"layout-balanced");
        d.canMatch=d.match=true;d.selected=0;d.Draw();d.EditorImage(dir,"layout-buttons");
        d.selected=2;d.Draw();d.EditorImage(dir,"layout-detailed");
        var l=d.current.Plan(0,false);l.Apply(t);
        d.current=new Levels(t,d.history,l);d.canMatch=d.match=false;d.selected=-1;d.Draw();
        if(d.apply.IsEnabled)throw new Exception("Already-applied level is enabled");
        d.EditorImage(dir,"layout-applied");
        d.restore=true;d.Draw();d.EditorImage(dir,"layout-restore");
    }
    void EditorImage(string dir,string name){
        var root=(FrameworkElement)Content;
        int w=488,h=633;root.Width=w;root.Height=h;
        root.Measure(new Size(w,h));root.Arrange(new Rect(0,0,w,h));root.UpdateLayout();
        var image=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        var v=new DrawingVisual();
        using(var c=v.RenderOpen()){
            c.DrawRectangle(B(bg),null,new Rect(0,0,w,h));
            c.DrawRectangle(new VisualBrush(root){Stretch=Stretch.None,ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,w,h)},null,new Rect(0,0,w,h));
        }
        image.Render(v);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
        using(var stream=File.Create(Path.Combine(dir,name+".png")))png.Save(stream);
    }
}
