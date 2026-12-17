using System;
using System.Linq;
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
}

[ComVisible(true),Guid("044C1797-23C4-4257-8F69-1CDFAEA43304"),ProgId("Darwin.SwRibbon"),
 ClassInterface(ClassInterfaceType.None),ComDefaultInterface(typeof(IDarwinTab))]
public sealed class RibbonAddin : ISwAddin,IDarwinTab {
    ISldWorks app;
    ICommandManager manager;
    readonly CommandTab[] owned=new CommandTab[4];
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
            return manager!=null;
        }catch{return false;}
    }
    public bool DisconnectFromSW(){
        // SOLIDWORKS owns the command tabs. Do not remove the only visible
        // tab during shutdown. Restore via the app before unloading.
        manager=null;app=null;return true;
    }
    public string Version(){return "1";}
    public bool RemoveTab(int kind){
        if(kind<1||kind>3||owned[kind]==null)return false;
        if(owned[kind].Active||owned[kind].Visible)return false;
        if(!manager.RemoveCommandTab(owned[kind]))return false;
        owned[kind]=null;return true;
    }
    public string BuildTab(int kind,string ids){
        CommandTab tab=null;
        try{
            if(manager==null||kind<1||kind>3||ids==null||ids.Length>256)return "Invalid tab request.";
            var model=(IModelDoc2)app.IActiveDoc2;
            if(model==null||model.GetType()!=kind || (kind!=3&&model.GetActiveSketch2()!=null))
                return "Document changed.";
            int command;string title;bool busy;
            app.GetRunningCommandInfo(out command,out title,out busy);
            if(busy||command>0)return "Finish the active command first.";
            int[] ordered=ids.Split(',').Select(Int32.Parse).ToArray();
            var valid=Catalog.Sets[kind==1?0:kind].Select(t=>t.Id).ToArray();
            if(ordered.Length<1||ordered.Length>valid.Length||ordered.Except(valid).Any()
                ||ordered.Distinct().Count()!=ordered.Length)return "Unknown or duplicate button.";
            if(manager.GetCommandTab(kind,Title)!=null)return "A Darwin Focus tab already exists.";
            tab=manager.AddCommandTab(kind,Title);
            if(tab==null)return "SOLIDWORKS declined the new tab.";
            var box=tab.AddCommandTabBox();
            int style=(int)SolidWorks.Interop.swconst.swCommandTabButtonTextDisplay_e.swCommandTabButton_TextBelow;
            if(box==null || !box.AddCommands(ordered,Enumerable.Repeat(style,ordered.Length).ToArray()))
                throw new Exception("SOLIDWORKS declined the native button list.");
            object read,styles;
            int n=box.GetCommands(out read,out styles);
            var result=((Array)read).Cast<object>().Select(Convert.ToInt32).ToArray();
            if(n!=ordered.Length||!ordered.SequenceEqual(result))
                throw new Exception("Button order differs from the requested layout.");
            owned[kind]=tab;
            return String.Join(",",result);
        }catch(Exception e){
            if(tab!=null)try{manager.RemoveCommandTab(tab);}catch{}
            return "Could not verify the new tab. "+e.Message;
        }
    }
}
