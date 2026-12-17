using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swpublished;
using Microsoft.Win32;

[assembly:ComVisible(false)]
[ComVisible(true),Guid("A266D89B-5921-47D8-97C4-F29BF76A14EE"),InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
public interface IDarwinTab {
    [DispId(1)] string BuildTab(int kind,string ids);
    [DispId(2)] bool RemoveTab(int kind);
    [DispId(3)] string Version();
    [DispId(4)] bool SetLearning(bool enable);
    [DispId(5)] bool IsLearning();
}

[ComVisible(true),Guid("044C1797-23C4-4257-8F69-1CDFAEA43304"),ProgId("Darwin.SwRibbon"),
 ClassInterface(ClassInterfaceType.None),ComDefaultInterface(typeof(IDarwinTab))]
public sealed class RibbonAddin : ISwAddin,IDarwinTab {
    ISldWorks app;
    ICommandManager manager;
    readonly List<CommandTab>[] owned={null,new List<CommandTab>(),new List<CommandTab>(),new List<CommandTab>()};
    NativeCounter counter;
    public bool IsLearning(){return counter!=null&&counter.IsLearning();}
    public bool SetLearning(bool enable){return counter!=null&&counter.SetLearning(enable);}
    const string Title="Darwin Focus";
    const string Key=@"SOFTWARE\SOLIDWORKS\Addins\{044C1797-23C4-4257-8F69-1CDFAEA43304}";
    [ComRegisterFunction] public static void Register(Type type){
        using(var key=Registry.LocalMachine.CreateSubKey(Key)){
            key.SetValue("",0,RegistryValueKind.DWord);
            key.SetValue("Title",Title);
            key.SetValue("Description","Create a native CommandManager tab when Darwin applies a layout.");
        }
    }
    [ComUnregisterFunction] public static void Unregister(Type type){
        Registry.LocalMachine.DeleteSubKey(Key,false);
    }
    public bool ConnectToSW(object server,int cookie){
        try{
            app=(ISldWorks)server;
            if(app.RevisionNumber().Split('.')[0]!="33")return false;
            if(!app.SetAddinCallbackInfo2(0,this,cookie))return false;
            manager=app.GetCommandManager(cookie);
            counter=new NativeCounter(app);
            return manager!=null;
        }catch{return false;}
    }
    public bool DisconnectFromSW(){
        // SOLIDWORKS owns the command tabs. Do not remove the only visible
        // tab during shutdown. Restore via the app before unloading.
        if(counter!=null)counter.Stop();
        counter=null;manager=null;app=null;return true;
    }
    public string Version(){return "2";}
    public bool RemoveTab(int kind){
        if(kind<1||kind>3||owned[kind].Count==0)return false;
        var pages=owned[kind];
        if(pages.Any(t=>t.Active||t.Visible))return false;
        while(pages.Count>0){
            if(!manager.RemoveCommandTab(pages.Last()))return false;
            pages.RemoveAt(pages.Count-1);
        }
        return true;
    }
    public string BuildTab(int kind,string ids){
        var created=new List<CommandTab>();
        try{
            if(manager==null||kind<1||kind>3||ids==null||ids.Length>Library.All.Count*12)return "Invalid tab request.";
            var model=(IModelDoc2)app.IActiveDoc2;
            if(model==null||model.GetType()!=kind || (kind!=3&&model.GetActiveSketch2()!=null))
                return "Document changed.";
            int command;string title;bool busy;
            app.GetRunningCommandInfo(out command,out title,out busy);
            if(busy||command>0)return "Finish the active command first.";
            int[] ordered=ids.Split(',').Select(Int32.Parse).ToArray();
            if(ordered.Length<1||ordered.Any(id=>!Library.Eligible(kind,id))
                ||ordered.Distinct().Count()!=ordered.Length)return "Unknown or duplicate button.";
            var names=Library.Pages(ordered.Length);
            if(owned[kind].Count!=0||names.Any(name=>manager.GetCommandTab(kind,name)!=null))return "A Darwin Focus tab already exists.";
            int style=(int)SolidWorks.Interop.swconst.swCommandTabButtonTextDisplay_e.swCommandTabButton_TextBelow;
            for(int i=0;i<names.Length;i++){
                var tab=manager.AddCommandTab(kind,names[i]);
                if(tab==null)throw new Exception("SOLIDWORKS declined "+names[i]+".");
                created.Add(tab);
                var chunk=ordered.Skip(i*Library.PageSize).Take(Library.PageSize).ToArray();
                var box=tab.AddCommandTabBox();
                if(box==null||!box.AddCommands(chunk,Enumerable.Repeat(style,chunk.Length).ToArray()))
                    throw new Exception("SOLIDWORKS declined the buttons on "+names[i]+".");
                object read,styles;
                int n=box.GetCommands(out read,out styles);
                var result=((Array)read).Cast<object>().Select(Convert.ToInt32).ToArray();
                if(n!=chunk.Length||!chunk.SequenceEqual(result))
                    throw new Exception("Unexpected buttons on "+names[i]+".");
            }
            owned[kind].AddRange(created);
            return String.Join(",",ordered);
        }catch(Exception e){
            created.Reverse();
            foreach(var tab in created)try{manager.RemoveCommandTab(tab);}catch{}
            return "Could not verify the new tab. "+e.Message;
        }
    }
}
