using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using Microsoft.Win32;

public partial class Darwin {
    void EvidencePage(){
        int count=P.Stats.Count(e=>e.SharedSeen>0);
        Add(Txt("What shaped this layout?",19,ink,true),Spacer(6),
            Txt("Shown counts fully visible, available buttons when you choose a tool. Other opens add positive evidence only. Hidden tools keep their scores.",13,muted),
            Spacer(10),Box(Stack(Cap("EXTERNAL DATA    /    "+count+" SHARED TOOLS",blue),Spacer(5),
            Txt("Import an aggregate CSV to influence the next optimization. Export includes your local exposure and choice counts only.",12,muted),
            Spacer(6),Across(Btn("Import CSV",Import,line),Btn("Export CSV",Export,line),
            Btn("Clear shared",()=>{Data.ClearShared();Save();Draw(false);Say("Shared counts cleared. Optimize to re-rank.");},line)))),
            Spacer(12),Row(Cap("RANKED TOOLS   /   "+Catalog.Modes[mode].ToUpper()),Btn("Optimize",()=>{Resize(0);Go(0);},green,bg)),
            Spacer(5));
        foreach(int i in P.Rank(Tools.Length)){
            var e=P.Stats[i];
            string numbers=(e.Seen==0?"No exposure":e.Picked+" chosen / "+e.Seen+" shown")+"    ·    "+e.Outside+" other opens";
            var item=Stack(Row(Txt((e.Pin?"★  ":"")+Tools[i].Name,14,ink,true),
                Cap("SCORE  "+e.Score(i).ToString("0.000"),P.Layout.Contains(i)?green:muted)),Spacer(4),
                Txt(numbers,12,muted));
            if(e.SharedSeen>0)item.Children.Add(Txt("Shared  "+e.SharedPicked+" / "+e.SharedSeen+"    ·    +"+e.External.ToString("0.000"),12,blue));
            Add(Box(item,card,10),Spacer(4));
        }
        Add(Spacer(6),Btn("Reset "+Catalog.Modes[mode]+" history and pins",()=>{
            if(MessageBox.Show(this,"Reset the current context, including imported counts and pins?","Darwin",MessageBoxButton.YesNo)==MessageBoxResult.Yes){
                Data.Profiles[mode]=new Profile(Tools.Length);Save();Go(0);}
        },line));
    }
    void Import(){
        var dialog=new OpenFileDialog{Filter="Usage counts (*.csv)|*.csv"};
        if(dialog.ShowDialog(this)!=true)return;
        try{
            if(new FileInfo(dialog.FileName).Length>131072)throw new InvalidDataException();
            int n=Data.Import(File.ReadAllLines(dialog.FileName));
            Say("Replaced shared counts with "+n+" rows. Optimize when ready.");Save();Draw(false);
        }catch{Say("Invalid CSV. Use the supplied column names and known tool names.");}
    }
    void Export(){
        string csv=Data.Export();
        if(csv==Book.Header){Say("Choose a visible button before exporting counts.");return;}
        var dialog=new SaveFileDialog{Filter="Usage counts (*.csv)|*.csv",FileName=link.Connected?"Darwin-local.csv":"Darwin-sandbox.csv"};
        if(dialog.ShowDialog(this)!=true)return;
        try{File.WriteAllText(dialog.FileName,csv);Say("Saved counts locally. Nothing was uploaded.");}
        catch{Say("Could not write that file.");}
    }
    void Lab(){
        var holes=Enumerable.Range(0,lastTrial).Select(i=>10+i*15).ToArray();
        if(irregular)holes[holes.Length-1]+=5;
        bool same=RowTrial.Equivalent(holes,15);
        var plate=new Canvas{Width=350,Height=72,Background=B("#24333D")};
        for(int i=0;i<holes.Length;i++){
            bool miss=irregular&&i==holes.Length-1;
            var hole=new Ellipse{Width=21,Height=21,Stroke=B(miss?"#FFA887":blue),StrokeThickness=2,Fill=B(bg)};
            Canvas.SetLeft(hole,holes[i]*2.7);Canvas.SetTop(hole,16);plate.Children.Add(hole);
            var num=Cap(holes[i].ToString());Canvas.SetLeft(num,holes[i]*2.7+2);Canvas.SetTop(num,44);plate.Children.Add(num);
        }
        Add(Txt("Pattern experiment",20,ink,true),Spacer(6),
            Txt("Can a single seed and a 15 mm linear pattern reproduce these hole centers? Change the last position to test it.",13,muted),Spacer(12),
            Box(Stack(Row(Cap("HOLE CENTERS    /    mm",blue),Across(Btn("−",()=>{lastTrial=Math.Max(3,lastTrial-1);Draw(false);},line),
            Btn("+",()=>{lastTrial=Math.Min(8,lastTrial+1);Draw(false);},line))),Spacer(7),
            new Viewbox{Child=plate},Spacer(10),Cols(2,Btn("Even spacing",()=>{irregular=false;Draw(false);},!irregular?soft:line,!irregular?green:muted),
            Btn("Shift last by 5 mm",()=>{irregular=true;Draw(false);},irregular?soft:line,irregular?green:muted)),
            Spacer(9),Txt(same?"Match   /   "+lastTrial+" cuts → 1 cut + 1 pattern":"Rejected   /   Last hole would miss by 5 mm",15,same?green:"#FFB49B",true),
            Spacer(5),Txt("This checks a row of coordinates only. No CAD model is opened or modified.",12,muted))),Spacer(12),
            Box(Stack(Cap("LEARNING TEST",green),Spacer(5),
            Txt("Start a fresh sandbox with 6 simulated cut opens. Try Optimize, then inspect which tools stayed at zero exposure.",13,ink),
            Spacer(8),Btn(link.Connected?"Disconnect to try the sandbox":"Load repeated cuts",()=>{
                if(link.Connected){Say("Disconnect first to keep experiments out of live history.");return;}
                demo=new Book();mode=0;
                for(int j=0;j<6;j++)P.Log(0,2,P.Layout,-1);
                Go(0);Say("6 simulated cuts   /   Look for Linear Pattern under Discover.");
            },line))),Spacer(10),Btn("SOLIDWORKS Help   /   "+Catalog.GuideNames[mode]+"  ↗",Guide,card,blue));
    }
}
