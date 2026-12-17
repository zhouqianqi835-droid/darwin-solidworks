using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;

sealed class RankingSource {
    internal readonly int Key;
    internal readonly string Title,Unit,Note;
    internal readonly Dictionary<int,int> Scores;
    internal readonly bool Imported;
    internal static readonly string[] Titles={"My usage","Markov CAD-1K","CAD-CUA","GUI Grounding","Elder Research"};
    internal static readonly string[] Labels={"Local","Task mentions","5 recordings","Click proxy","Method only"};
    internal static readonly string[] Links={"",
        "https://huggingface.co/datasets/markov-ai/cad-1000-hours",
        "https://huggingface.co/datasets/spacetime-ml/cad-cua",
        "https://huggingface.co/datasets/spacetime-ml/cad-cua-grounding",
        "https://www.elderresearch.com/wp-content/uploads/2020/11/Elder-Research-Case-Study-Using-Log-Analytics-to-Improve-User-Experience_SolidWorks_2020.pdf"};
    internal static readonly RankingSource Local=new RankingSource(0,"opens","Your local command opens. Pins are kept in every ranking.",null);
    internal static readonly bool HasMarkov=typeof(RankingSource).Assembly.GetManifestResourceNames().Contains("Markov.csv");
    internal static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Darwin Focus");
    internal RankingSource(int key,string unit,string note,Dictionary<int,int> scores,bool imported=false){
        Key=key;Title=Titles[key];Unit=unit;Note=note;Scores=scores;Imported=imported;
    }
    internal string Value(long n,bool group){
        if(n==0)return "—";
        string unit=Unit;
        if(group&&Key!=0&&!Imported)unit="pts";
        if(n==1&&unit.EndsWith("s"))unit=unit.Substring(0,unit.Length-1);
        return n+" "+unit;
    }
    internal static RankingSource Take(int key,int kind,string folder){
        if(key==0)return Local;
        if(folder!=null){
            var file=FileName(folder,kind,key);
            if(File.Exists(file))return Import(key,kind,File.ReadAllLines(file));
        }
        // SpacetimeML CAD-CUA, CC BY 4.0. Manual annotations documented in Sources.md.
        if(key==2)return new RankingSource(2,"clips","SpacetimeML · Tool panels seen in 5 part recordings, counted once per tool per clip. CC BY 4.0.",
            new Dictionary<int,int>{{46,5},{8,3},{43,2},{39,2},{24,2},{10,2},{173,2},{2794,1}});
        if(key==3)return new RankingSource(3,"clicks","Benchmark access restricted. Proxy from 7 likely clicks in 3 public SpacetimeML CAD-CUA part clips. CC BY 4.0.",
            new Dictionary<int,int>{{38,2},{46,2},{43,2},{8,1}});
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Markov.csv")){
            if(stream==null)throw new InvalidOperationException("Markov data missing from this build. Import counts or rebuild with the optional dataset.");
            using(var reader=new StreamReader(stream))return Markov(key,reader.ReadToEnd());
        }
    }
    internal static RankingSource Markov(int key,string text){
        var tasks=new Dictionary<int,int>();var actions=new Dictionary<int,int>();
        foreach(string line in text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
            if(line.StartsWith("#")||line=="id,tasks,cues")continue;
            var cells=line.Split(',');int id,n,c;
            if(cells.Length!=3||!int.TryParse(cells[0],out id)||!Library.All.ContainsKey(id)||!int.TryParse(cells[1],out n)
                ||!int.TryParse(cells[2],out c)||n<0||n>114||n>c||c>31091||(n==0&&c!=0)||tasks.ContainsKey(id))
                throw new InvalidDataException("Invalid Markov aggregate.");
            tasks.Add(id,n);actions.Add(id,c);
        }
        if(tasks.Count==0||tasks.Values.Max()==0)throw new InvalidDataException("Empty Markov aggregate.");
        if(key==1)return new RankingSource(1,"tasks","Markov AI · Tool names with action cues across 114 tasks. Estimates from narration. CC BY-NC 4.0.",tasks);
        // Equal weight for relative reach and repeated mentions. This is our adaptation.
        var reach=tasks.Values.Max();var intensity=actions.Values.Max();
        var scores=tasks.ToDictionary(x=>x.Key,x=>(int)Math.Round(500.0*x.Value/reach+500.0*actions[x.Key]/intensity));
        return new RankingSource(4,"pts","Method only · No Elder logs. Darwin scores reach and repetition using Markov AI narrations. CC BY-NC 4.0.",scores);
    }
    internal static string FileName(string dir,int kind,int key){
        return Path.Combine(dir,"ranking-"+kind+"-"+key+".csv");
    }
    internal static RankingSource Import(int key,int kind,string[] lines){
        if(key<1||key>=Titles.Length||lines.Length<2||lines.Length>Library.All.Count+1||lines[0].Trim()!="id,count")
            throw new InvalidDataException("Use a CSV with the header id,count and one row per SOLIDWORKS command.");
        var values=new Dictionary<int,int>();
        for(int i=1;i<lines.Length;i++){
            var cells=lines[i].Split(',');int id,n;
            if(cells.Length!=2||!int.TryParse(cells[0],out id)||!int.TryParse(cells[1],out n)||n<0||n>100000000
                ||values.ContainsKey(id)||!Library.Eligible(kind,id))
                throw new InvalidDataException("Check row "+(i+1)+". Use a unique command ID for this document type and a nonnegative count.");
            values.Add(id,n);
        }
        if(!values.Values.Any(x=>x>0))throw new InvalidDataException("Include at least one positive count.");
        return new RankingSource(key,"counts","Your imported counts for this document type. Darwin has not checked their provenance.",values,true);
    }
    static string Preference(string folder,int kind){return Path.Combine(folder,"ranking-"+kind+".txt");}
    internal static int ReadKey(string folder,int kind){
        int n;var path=Preference(folder,kind);
        return File.Exists(path)&&int.TryParse(File.ReadAllText(path),out n)&&n>0&&n<Titles.Length?n:0;
    }
    internal static void SaveKey(string folder,int kind,int key){
        Write(Preference(folder,kind),key.ToString());
    }
    internal static void Write(string file,string data){
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        string temp=file+Guid.NewGuid().ToString("N")+".new";
        File.WriteAllText(temp,data);
        if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
    }
}
