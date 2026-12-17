using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;

public partial class Darwin {
    static int Probe(string path){
        var link=new SolidWorksLink();
        try{
            link.Connect();
            int m=link.Context();
            string report="Revision "+link.Revision+" / context "+m+" / event subscription "+link.Watching;
            if(m>=0){
                var b=File.Exists(data)?Book.Read(data):new Book();
                var busy=link.Busy();
                report+=" / available buttons "+link.Available(m,b.Profiles[m].Layout).Length+"/"+b.Profiles[m].Layout.Length;
                if(busy.Length>0)report+=" / paused for active command";
                else if(m==1)report+=" / paused for sketch";
                else{
                    var actual=link.Tabs();
                    report+=" / "+Preview(Layout.Plan(actual,b,link.RibbonLink()!=null));
                    report+=" / simulated restore "+Checks.Replay(actual,b);
                }
            }
            File.WriteAllText(path,report);
            return 0;
        }catch(Exception ex){File.WriteAllText(path,ex.ToString());return 1;}
        finally{link.Disconnect();}
    }
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static int Verify(string dir){
        string log=Path.Combine(dir,"tests.txt");
        try{
            var b=new Book();
            for(int m=0;m<4;m++){
                var p=b.Profiles[m];int n=p.Stats.Length;
                Check(Catalog.Sets[m].Select(tool=>tool.Id).Distinct().Count()==n,"Duplicate id");
                int t=Catalog.Index(m,Catalog.Triggers[m]);
                for(int i=0;i<50;i++)p.Log(m,t,p.Layout,-1);
                Check(p.Suggest(m)==Catalog.Index(m,Catalog.Alternatives[m]),"Guide");
                Check(p.Stats[n-1].Seen==0&&p.Stats[n-1].Score(n-1)==new Evidence().Score(n-1),"Hidden drift");
                var seen=new HashSet<int>();
                for(int j=0;j<n-6;j++){int id=p.Suggest(m);seen.Add(id);p.Rotate(id);}
                Check(seen.Count==n-6,"Rotation");
                p.Log(m,n-1,new int[0],-1);
                Check(p.Stats[n-1].Seen==0&&p.Stats[n-1].Outside==1,"Outside");
                p.Apply(4);Check(p.Layout[0]==t,"Rank");
                p.Revert();Check(p.Size==6&&p.Layout[0]==0,"Undo");
                p.Stats[n-1].Pin=true;p.Apply(4);Check(p.Layout.Contains(n-1),"Pin");
            }
            var transport=new Book();
            Check(transport.Import(b.Export().Split(new[]{Environment.NewLine},StringSplitOptions.None))==24,"Count transfer");
            Check(transport.Profiles[0].Stats[2].SharedPicked==50,"Import");
            try{transport.Import(new[]{Book.Header,"Part,Sketch,3,4"});throw new Exception("Bad rows accepted");}
            catch(InvalidDataException){}
            Check(transport.Profiles[0].Stats[2].SharedPicked==50,"Failed import partial change");
            string file=Path.Combine(dir,"roundtrip.json");b.Save(file);b.Save(file);
            Check(Book.Read(file).Export()==b.Export(),"Persistence");
            Check(RowTrial.Equivalent(new[]{10,25,40},15)&&!RowTrial.Equivalent(new[]{10,25,45},15),"Geometry");
            var d=new Darwin(true);
            var ribbonTests=Checks.Run();
            d.Snapshot(Path.Combine(dir,"warmup.png"));
            for(int m=0;m<4;m++)for(int j=0;j<4;j++){
                d.mode=m;d.Go(j);d.Snapshot(Path.Combine(dir,"view"+m+j+".png"));
                if(j==0){
                    
                    d.displayed[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Check(d.P.Stats[0].Picked==1 && d.P.Stats[1].Seen==1 && d.P.Stats.Last().Seen==0,"Visible button click "+m);
                }
            }
            d.mode=0;d.P.Apply(12);d.Go(0);
            d.heading.Children.Clear();
            d.StatusPanel();
            d.heading.Children.Clear();
            d.StatusPanel();
            Check(d.cadState.Parent!=null&&d.cadPlan.Parent!=null,"Reconnect status panel");
            d.Enabled(new[]{5});
            d.Block("Finish or cancel Extruded Boss/Base in SOLIDWORKS first.","1 of 12 selected tools available. Layout changes paused.");
            Check(!d.applyButton.IsEnabled && d.displayed.Count(k=>k.Value.IsEnabled)==1 && d.displayed[5].IsEnabled,"Availability mismatch");
            d.Snapshot(Path.Combine(dir,"paused.png"));
            File.WriteAllText(log,ribbonTests+Environment.NewLine+"PASS   "+Catalog.Sets.Sum(s=>s.Length)+" context mappings, 4 contexts, hidden drift, positive native evidence, guide, fair rotation, rank, undo, pin, sharing, bad import, persistence, pattern comparison, 17 WPF renders, simulated clicks, active command pause and 1/12 enabled");
            return 0;
        }catch(Exception ex){File.WriteAllText(log,ex.ToString());return 1;}
    }
    void Snapshot(string file){
        var root=(FrameworkElement)Content;
        int w=452,h=718;
        root.Margin=new Thickness(0);root.Width=w-32;root.Height=h-24;
        root.Measure(new Size(w,h));root.Arrange(new Rect(0,0,w,h));root.UpdateLayout();
        var image=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        var v=new DrawingVisual();
        using(var c=v.RenderOpen()){c.DrawRectangle(B(bg),null,new Rect(0,0,w,h));c.DrawRectangle(new VisualBrush(root){Stretch=Stretch.None,ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,w-32,h-24)},null,new Rect(16,12,w-32,h-24));}
        image.Render(v);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
        using(var stream=File.Create(file))png.Save(stream);
    }
}

