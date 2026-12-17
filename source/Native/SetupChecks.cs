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
        var tabs=new[]{"Basic Modeling Tools","Features","Sketch","Evaluate","SOLIDWORKS CAM",
            "SOLIDWORKS CAM TBM","Simulation","Analysis Preparation","Sketch Ink","Surfaces","Sheet Metal",
            "Structure System","Weldments","Mold Tools","Mesh Modeling","Data Migration","Direct Editing",
            "Markup","MBD Dimensions","Render Tools","Lifecycle and Collaboration","SOLIDWORKS Add-Ins","MBD","Command Predictor (Beta)"};
        return new Simulated{Kind=1,List=tabs,Active="Features",Visible=new HashSet<string>(tabs.Take(8))};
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
        Assert(source.Pick(true)==3&&new Levels(t,new Book(),null).Pick(true)==1,"recommendation");
        Assert(source.Keep(1,true).Single().Name=="Sketch"&&source.Buttons[0].Uses==5,"top command");
        Assert(source.Keep(1,false).Single().Name=="Sketch","top tab");
        Assert(Library.All.Count==3513&&Library.All.Values.Any(x=>x.Mask==0),"reference count "+Library.All.Count);
        var extra=source.Buttons.Last();
        var native=new Dictionary<int,int>{{extra.Id,100}};
        Assert(new Levels(t,b,null,native).Keep(1,true).Single().Id==extra.Id,"new command lost");
        var store=file+".counts";
        Counts.MergeInto(1,native,store);
        Assert(native.Count==0,"pending opens not cleared");
        native[extra.Id]=2;
        Counts.MergeInto(1,native,store);
        Assert(Counts.ReadFrom(1,store)[extra.Id]==102,"persisted counts lost");
        File.Delete(store);
        var tied=History();
        tied.Profiles[0].Stats[5].SharedSeen=tied.Profiles[0].Stats[5].SharedPicked=50;
        var ranking=new Levels(t,tied,null);
        Assert(ranking.Buttons[0].Name=="Sketch"&&ranking.Buttons[1].Name=="Measure","shared tie");
        foreach(int k in new[]{1,2,3}){
            var view=Part();view.Kind=k;var levels=new Levels(view,b,null);
            Assert(levels.Buttons.Length>200,"missing commands");
            for(int n=1;n<=levels.Buttons.Length;n++){
                var plan=levels.Plan(n,true);
                Assert(plan.ButtonIds.SequenceEqual(levels.Buttons.Take(n).Select(x=>x.Id)),"skip at "+n);
                Assert(plan.Compact.Length==(n+19)/20,"page count");
            }
        }
        for(int n=1;n<=source.Groups.Length;n++){
            Do(t,b,n,file);Assert(t.Visible.Count==n,"tab level");
            Assert(Levels.Read(file).Visible.SequenceEqual(before),"lost baseline");
        }
        foreach(int n in new[]{1,13,20,21,source.Buttons.Length,2}){
            Do(t,b,n,file,r);Assert(r.Result.Length==n,"button count");
            Assert(Levels.Read(file).Visible.SequenceEqual(before),"lost original");
        }
        Do(t,b,-1,file,r);
        Assert(t.Visible.SetEquals(before)&&t.Active=="Features"&&!File.Exists(file),"restore after repeated changes");
        Do(t,b,1,file);t.Fail="Simulation";
        try{Do(t,b,2,file);throw new Exception("write failure ignored");}catch(IOException){}
        Assert(File.Exists(file),"incomplete restore lost backup");
        Do(t,b,-1,file);Assert(t.Visible.SetEquals(before),"recovery");
        t.Fail="Evaluate";
        try{Do(t,b,1,file);throw new Exception("hide failure ignored");}catch(IOException){}
        Assert(!File.Exists(file)&&t.Visible.SetEquals(before),"apply rollback");
        var old=source.Signature(source.Plan(2,false));t.Active="Sketch";
        try{Levels.Commit(t,b,file,2,false,null,old);throw new Exception("stale accepted");}
        catch(Exception e){Assert(e.Message.Contains("changed"),"stale preview");}
        Assert(!File.Exists(file),"stale write");
        t.Active="Features";
        b.Profiles[0].Stats[5].Pin=true;
        Assert(new Levels(t,b,null).Keep(1,false).Any(x=>x.Name=="Evaluate"),"pin ignored");
        foreach(int k in new[]{2,3}){
            var names=k==2?new[]{"Basic Assembly Tools","Assembly","Sketch","Evaluate","CAM"}:
                new[]{"Basic Drawing Tools","View Layout","Annotation","Sketch","CAM"};
            var u=new Simulated{Kind=k,List=names,Visible=new HashSet<string>(names),Active=names[1]};
            foreach(int n in new[]{1,2,3})Do(u,b,n,file);
            Do(u,b,-1,file);Assert(u.Visible.SetEquals(names)&&u.Active==names[1],"wrong context");
        }
    }
    internal static bool HasMarkov(){
        return typeof(Darwin).Assembly.GetManifestResourceNames().Contains("Markov.csv");
    }
    static void CheckSources(string dir,string file){
        var t=Part();var before=t.Visible.ToArray();var b=History();var original=new Levels(t,b,null);
        var r=new TestRibbon{View=t};
        for(int k=1;k<=4;k++){
            RankingSource.SaveKey(dir,1,k);
            Assert(RankingSource.ReadKey(dir,1)==k&&RankingSource.ReadKey(dir,2)==0,"per-kind preference");
            var source=!HasMarkov()&&(k==1||k==4)?RankingSource.Markov(k,"id,tasks,cues\n59,10,30\n57,8,12"):RankingSource.Take(k,1,dir);
            var ranked=original.WithSource(b,source);
            int top=ranked.Buttons.First().Id;
            Assert(top==new[]{0,59,46,43,59}[k],"unexpected first tool for "+source.Title+" "+top);
            Assert(ranked.Buttons.First().Personal==0&&ranked.Groups[0].Name=="Sketch","source leaked into local history");
            Assert(ranked.Pick(true)>0&&ranked.Pick(true)<=ranked.Buttons.Length,"coverage");
            foreach(bool buttons in new[]{false,true}){
                var plan=ranked.Plan(1,buttons);
                Levels.Commit(t,b,file,1,buttons,buttons?r:null,ranked.Signature(plan),null,source);
                Assert(t.Visible.SetEquals(plan.Compact)&&(!buttons||r.Result.Single()==top),"source apply");
                var loaded=new Levels(t,b,Levels.Read(file),null,source);
                Levels.Commit(t,b,file,-1,buttons,buttons?r:null,loaded.Signature(null),null,source);
                Assert(t.Visible.SetEquals(before)&&t.Active=="Features"&&!File.Exists(file),"source restore");
            }
            foreach(int kind in new[]{2,3}){
                var v=Part();v.Kind=kind;
                var other=new Levels(v,b,null,null,source);
                Assert(other.Buttons.All(x=>Library.Eligible(kind,x.Id)),"unsupported cross-context ID");
            }
            var path=RankingSource.FileName(dir,1,k);
            RankingSource.Write(path,"id,count\n8,12\n38,5");
            var custom=RankingSource.Take(k,1,dir);
            Assert(custom.Imported&&original.WithSource(b,custom).Buttons[0].Id==8,"import");
            File.Delete(path);
        }
        foreach(string bad in new[]{"id,count\n8,-1","id,count\n8,1\n8,2","id,count\n9999999,1","id,count\n8,0","id,count\n8,1,2","bogus"}){
            try{RankingSource.Import(3,1,bad.Split('\n'));throw new Exception("Invalid import accepted");}
            catch(InvalidDataException){}
        }
        Assert(original.Buttons[0].Name=="Sketch"&&original.Buttons[0].Uses==5,"local counts changed");
        File.Delete(Path.Combine(dir,"ranking-1.txt"));
        Directory.Delete(dir);
    }
    public static int Run(string dir){
        var report=Path.Combine(dir,"setup-tests.txt");
        try{
            string path=Path.Combine(dir,Guid.NewGuid()+".json");
            Assert(ButtonSetup.PayloadCheck(),"button assembly missing");
            Sequences(path);
            CheckSources(path+".sources",path);
            var result=Checks.Run();
            Darwin.Exercise(dir);
            File.WriteAllText(report,result+Environment.NewLine+"PASS: four ranking sources, import, preferences, tab and button restore. Embedded Markov: "+HasMarkov()+Environment.NewLine+"PASS: all counts, frequency, pins, multiple pages, rollback, stale previews, restore, WPF search and slider. IDs "+Library.All.Count+
                ", eligible union "+Library.All.Values.Count(x=>x.Mask!=0)+", part / assembly / drawing "+String.Join(" / ",Enumerable.Range(1,3).Select(k=>Library.All.Values.Count(x=>x.Fits(k)))));
            return 0;
        }catch(Exception e){File.WriteAllText(report,e.ToString());return 1;}
    }
}
public partial class Darwin {
    internal static void Exercise(string dir){
        var d=new Darwin(true);
        d.preferenceDir=Path.Combine(dir,Guid.NewGuid().ToString());
        d.Draw("Darwin could not connect to SOLIDWORKS 2025.");
        d.EditorImage(dir,"layout-welcome");
        d.current=new Levels(SetupChecks.Part(),new Book(),null);
        d.Draw();
        d.quick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(d.selected!=4||d.current.Now.Length!=8||!d.apply.IsEnabled)throw new Exception("First-run preview");
        d.EditorImage(dir,"layout-first");
        d.selected=-1;
        d.history=SetupChecks.History();
        var t=SetupChecks.Part();
        d.current=new Levels(t,d.history,null);d.offline=true;
        d.Draw();d.EditorImage(dir,"layout-sample");
        d.offline=false;d.Draw();d.EditorImage(dir,"layout-minimal");
        var label=d.apply.Content.ToString();
        if(!d.apply.IsEnabled||!label.EndsWith("exit"))throw new Exception("Apply unavailable");
        d.range.Value=1;d.range.Value=2.4;
        if(d.selected!=2||d.range.IsSnapToTickEnabled)throw new Exception("Continuous slider failed");
        d.canMatch=d.match=true;d.selected=-1;d.Draw();d.EditorImage(dir,"layout-buttons");
        for(int k=1;k<=4;k++){
            if(!SetupChecks.HasMarkov()&&(k==1||k==4))continue;
            d.sourceButtons[k].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(d.current.Source.Key!=k||d.selected!=3||!d.apply.IsEnabled)throw new Exception("Selector "+k);
            d.EditorImage(dir,"layout-source-"+k);
        }
        d.SourceInfo(3);d.EditorImage(dir,"layout-sources");
        d.Choose(0);
        if(d.current.Source.Key!=0||d.current.Buttons[0].Uses!=5)throw new Exception("Local ranking");
        d.range.Value=d.range.Maximum;
        if(d.selected!=d.current.Buttons.Length||!d.percentage.Text.Contains("100"))throw new Exception("Max");
        d.EditorImage(dir,"layout-detailed");
        d.range.Value=d.range.Maximum*0.5;
        if(d.selected!=d.current.Buttons.Length/2)throw new Exception("Half selection");
        d.EditorImage(dir,"layout-half");
        var track=d.range.Template.FindName("PART_Track",d.range) as System.Windows.Controls.Primitives.Track;
        if(track==null||track.Value!=d.range.Value||track.ActualWidth<100)throw new Exception("Slider track");
        d.range.Value=1;
        if(d.kept.Single().Name!="Sketch")throw new Exception("Min");
        d.reference.IsChecked=true;d.ShowList();
        if(d.results.Items.Count!=3513)throw new Exception("Reference missing IDs");
        d.query.Text="swCommands_Measure";
        if(d.results.Items.Count==0||d.results.Items.Count>50)throw new Exception("Search failed");
        var l=d.current.Plan(1,false);l.Apply(t);
        d.current=new Levels(t,d.history,l);d.canMatch=d.match=false;d.selected=-1;d.Draw();
        if(d.apply.IsEnabled)throw new Exception("Already-applied level is enabled");
        d.EditorImage(dir,"layout-applied");
        d.restore=true;d.Draw();d.EditorImage(dir,"layout-restore");
    }
    void EditorImage(string dir,string name){
        var root=(FrameworkElement)Content;
        int w=586,h=820;root.Width=w;root.Height=h;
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
