using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using Toolbar = SolidWorks.Interop.swconst.swToolbar_e;

public class SolidWorksLink {
    ISldWorks app;
    static readonly Guid events=new Guid("83a33d22-37c5-11ce-bfd4-00400513bb57");
    const int PreOpen=31; // DSldWorksEvents.CommandOpenPreNotify
    delegate int OpenHandler(int command,int user);
    OpenHandler handler;
    int launching=-1;
    public bool Connected {get {return app!=null;}}
    public bool Watching {get {return handler!=null;}}
    internal NativeCounter Counter(){return new NativeCounter(app);}
    internal NativeTabs Tabs(){return new NativeTabs(app);}
    internal string Busy(){return NativeTabs.Busy(app);}
    internal Ribbon RibbonLink(){
        try{
            dynamic bridge=app.GetAddInObject("{044C1797-23C4-4257-8F69-1CDFAEA43304}");
            if(bridge!=null && bridge.Version()=="2")return new NativeRibbon(bridge);
        }catch{}
        return null;
    }
    public string Revision;
    public Action<int> Opened;
    public void Connect(bool observe=true){
        app=(ISldWorks)Marshal.GetActiveObject("SldWorks.Application");
        try{
            Revision=app.RevisionNumber();
            if(Revision.Split('.')[0]!="33")throw new InvalidOperationException("This build targets SOLIDWORKS 2025.");
        }catch{app=null;throw;}
        if(!observe)return;
        try{
            handler=OnOpen;
            ComEventsHelper.Combine(app,events,PreOpen,handler);
        }catch{handler=null;}
    }
    int OnOpen(int command,int user){
        // Never call the CAD server recursively or cancel a command from this event.
        try{if(command!=launching && user==0 && Opened!=null)Opened(command);}catch{}
        return 0;
    }
    public void Disconnect(){
        if(handler!=null)try{ComEventsHelper.Remove(app,events,PreOpen,handler);}catch{}
        handler=null;app=null;
    }
    public int Context(){
        IModelDoc2 d=(IModelDoc2)app.IActiveDoc2;
        if(d==null)return -1;
        int type=d.GetType();
        if((type==1||type==2)&&d.GetActiveSketch2()!=null)return 1;
        return type==1?0:type==2?2:type==3?3:-1;
    }
    public bool Start(int mode,Tool tool){
        if(Context()!=mode || !Catalog.Sets[mode].Contains(tool) || !app.IsCommandEnabled(tool.Id))return false;
        launching=tool.Id;
        try{return app.RunCommand(tool.Id,"");}finally{launching=-1;}
    }
    public int[] Available(int mode,int[] candidates){
        return candidates.Where(i=>app.IsCommandEnabled(Catalog.Sets[mode][i].Id)).ToArray();
    }
    // Classic bars have a separate recovery file from the CommandManager.
    static readonly Dictionary<int,string> allowed=new Dictionary<int,string>{
        {(int)Toolbar.swFeatureToolbar,"Features"},{(int)Toolbar.swSketchToolbar,"Sketch"},
        {(int)Toolbar.swAssemblyToolbar,"Assembly"},{(int)Toolbar.swDrawingToolbar,"Drawing"},
        {(int)Toolbar.swAnnotationToolbar,"Annotation"},{(int)Toolbar.swSketchToolsToolbar,"Sketch tools"}
    };
    public int[] Visible(){return allowed.Keys.Where(i=>app.GetToolbarVisibility(i)).ToArray();}
    public static string Names(int[] ids){return String.Join(", ",ids.Select(i=>allowed[i]));}
    public void Focus(string file,int[] ids){
        if(ids.Length==0 || File.Exists(file)||ids.Any(i=>!allowed.ContainsKey(i)))return;
        using(var writer=new StreamWriter(new FileStream(file,FileMode.CreateNew,FileAccess.Write)))
            foreach(int id in ids)writer.WriteLine(id);
        try{
            foreach(int id in ids)app.SetToolbarVisibility(id,false);
            if(ids.Any(i=>app.GetToolbarVisibility(i)))throw new InvalidOperationException();
        }catch{Restore(file);throw;}
    }
    public void Restore(string file){
        if(!File.Exists(file))return;
        int[] ids=File.ReadAllLines(file).Select(Int32.Parse).ToArray();
        if(ids.Any(i=>!allowed.ContainsKey(i)))throw new InvalidDataException();
        foreach(int id in ids)app.SetToolbarVisibility(id,true);
        if(ids.Any(i=>!app.GetToolbarVisibility(i)))throw new InvalidOperationException();
        File.Delete(file);
    }
}
sealed class NativeRibbon : Ribbon {
    readonly dynamic server;
    public NativeRibbon(object obj){server=obj;}
    public bool IsLearning(){return server.IsLearning();}
    public bool SetLearning(bool enable){return server.SetLearning(enable);}
    public void Create(int kind,int[] ids){
        string request=String.Join(",",ids);
        string actual=server.BuildTab(kind,request);
        if(actual!=request)throw new InvalidOperationException(actual??"No verified response from Darwin Focus.");
    }
    public void Remove(int kind){server.RemoveTab(kind);}
}
