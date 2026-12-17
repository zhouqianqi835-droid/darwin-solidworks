using System;
using System.Linq;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using Environment=System.Environment;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using C = SolidWorks.Interop.swcommands.swCommands_e;

// Reference names come from the locally linked SOLIDWORKS 2025 type library.
// The index only stores numeric IDs, likely document types and group hints.
sealed class CommandInfo {
    public int Id,Mask;
    public string Name,Symbol,Group;
    public bool Fits(int type){return (Mask&(1<<(type-1)))!=0;}
    public override string ToString(){return Name+"   ·   "+Id;}
}
static class Library {
    public const int PageSize=20;
    public static readonly Dictionary<int,CommandInfo> All=Init();
    public static string[] Pages(int count){
        return Enumerable.Range(0,(count+PageSize-1)/PageSize).Select(i=>i==0?"Darwin Focus":"Darwin Focus "+(i+1)).ToArray();
    }
    static Dictionary<int,CommandInfo> Init(){
        var result=new Dictionary<int,CommandInfo>();
        foreach(var symbol in Enum.GetNames(typeof(C))){
            int id=(int)(C)Enum.Parse(typeof(C),symbol);
            string raw=symbol.Substring(symbol.IndexOf('_')+1).Replace('_',' ');
            string name=Regex.Replace(raw,@"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])"," ");
            result[id]=new CommandInfo{Id=id,Name=name,Symbol=symbol,Group=""};
        }
        ToolbarIndex.Visit((mask,group,ids)=>{
            foreach(int id in ids)if(result.ContainsKey(id)){
                result[id].Mask=mask;result[id].Group=group;
            }
        });
        for(int m=0;m<Catalog.Sets.Length;m++)foreach(var tool in Catalog.Sets[m]){
            var info=result[tool.Id];
            info.Name=tool.Name;
            info.Mask|=m==0?1:m==1?7:m==2?2:4;
        }
        return result;
    }
    public static bool Eligible(int kind,int id){
        CommandInfo entry;return All.TryGetValue(id,out entry)&&entry.Fits(kind);
    }
}

// Native evidence is independent of the old positional usage.json.
// Write aggregate counts only. Never persist event times or document names.
static class Counts {
    static string Folder {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Darwin Focus");}}
    static string PathFor(int kind){return Path.Combine(Folder,"opens-2025-"+kind+".txt");}
    public static Dictionary<int,int> Read(int kind){return ReadFrom(kind,PathFor(kind));}
    internal static Dictionary<int,int> ReadFrom(int kind,string path){
        var result=new Dictionary<int,int>();
        if(File.Exists(path))foreach(string row in File.ReadAllLines(path)){
            var cells=row.Split(' ');int id,count;
            if(cells.Length==2&&int.TryParse(cells[0],out id)&&int.TryParse(cells[1],out count)&&
                count>0&&Library.Eligible(kind,id))result[id]=count;
        }
        return result;
    }
    public static void Merge(int kind,Dictionary<int,int> delta){
        MergeInto(kind,delta,PathFor(kind));
    }
    internal static void MergeInto(int kind,Dictionary<int,int> delta,string path){
        if(delta.Count==0)return;
        using(var mutex=new System.Threading.Mutex(false,"Local\\DarwinOpens2025")){
            if(!mutex.WaitOne(0))return;
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string tmp=path+".new";
                var all=ReadFrom(kind,path);
                foreach(var pair in delta){
                    int old;all.TryGetValue(pair.Key,out old);
                    all[pair.Key]=(int)Math.Min(Int32.MaxValue,(long)old+pair.Value);
                }
                File.WriteAllLines(tmp,all.OrderBy(p=>p.Key).Select(p=>p.Key+" "+p.Value));
                if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
                delta.Clear();
            }finally{mutex.ReleaseMutex();}
        }
    }
}

// Created only on opt-in in the editor, or when the optional add-in loads.
// Event callbacks must never cancel a command or re-enter it to inspect a model.
sealed class NativeCounter {
    readonly ISldWorks app;
    public NativeCounter(ISldWorks app){this.app=app;}
    static readonly Guid events=new Guid("83a33d22-37c5-11ce-bfd4-00400513bb57");
    delegate int CommandHandler(int id,int user);
    delegate int Notification();
    CommandHandler opened;
    Notification idle,changed;
    int kindNow;
    readonly Dictionary<int,int>[] pending={null,new Dictionary<int,int>(),new Dictionary<int,int>(),new Dictionary<int,int>()};
    public bool IsLearning(){return opened!=null;}
    int Observe(int id,int user){
        try{
            if(opened!=null&&user==0&&kindNow>0&&Library.Eligible(kindNow,id)){
                var bucket=pending[kindNow];int old;
                bucket.TryGetValue(id,out old);bucket[id]=old+1;
            }
        }catch{}
        return 0;
    }
    int OnIdle(){
        try{
            if(kindNow==0){
                var d=(IModelDoc2)app.IActiveDoc2;
                int k=d==null?0:d.GetType();
                if(k>=1&&k<=3)kindNow=k;
            }
            for(int k=1;k<=3;k++)if(pending[k].Count>0)Counts.Merge(k,pending[k]);
        }catch{}
        return 0;
    }
    internal void Stop(){
        var handler=opened;opened=null;
        if(handler!=null)try{ComEventsHelper.Remove(app,events,31,handler);}catch{}
        if(idle!=null)try{ComEventsHelper.Remove(app,events,20,idle);}catch{}
        if(changed!=null)try{ComEventsHelper.Remove(app,events,4,changed);}catch{}
        idle=null;changed=null;
        for(int k=1;k<=3;k++)try{Counts.Merge(k,pending[k]);}catch{}
        kindNow=0;
    }
    public bool SetLearning(bool enable){
        if(!enable){Stop();return true;}
        if(opened!=null)return true;
        try{
            idle=OnIdle;changed=delegate{kindNow=0;return 0;};opened=Observe;
            ComEventsHelper.Combine(app,events,20,idle);
            ComEventsHelper.Combine(app,events,4,changed);
            ComEventsHelper.Combine(app,events,31,opened);
            OnIdle();return IsLearning();
        }catch{Stop();return false;}
    }
}
