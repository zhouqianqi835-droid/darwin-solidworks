using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.Linq;
using System.Windows;

static class ButtonSetup {
    const string Name="DarwinRibbon.dll";
    static string Folder {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Darwin Focus");}}
    static string Target {get{return Path.Combine(Folder,Name);}}
    static bool HostOpen(){return Process.GetProcessesByName("SLDWORKS").Length>0;}
    static byte[] Embedded(){
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(Name))
        using(var m=new MemoryStream()){
            if(s==null)throw new Exception("The add-in is missing from this build.");
            s.CopyTo(m);return m.ToArray();
        }
    }
    public static bool PayloadCheck(){
        var a=Assembly.ReflectionOnlyLoad(Embedded());
        return a.GetName().Name=="DarwinRibbon" && a.GetType("RibbonAddin")!=null;
    }
    static void Explain(Window owner,string text){
        MessageBox.Show(owner,text,"Darwin Focus • Native buttons",MessageBoxButton.OK,MessageBoxImage.Information);
    }
    public static void Offer(Window owner){
        try{
            if(HostOpen()){
                Explain(owner,"The slider selects individual SOLIDWORKS commands across one or more Darwin Focus tabs. This add-in is experimental.\n\nIf already registered, enable Tools → Add-Ins → Darwin Focus, then click Refresh.\n\nFor first-time setup, restore the original tabs, save your work, close SOLIDWORKS, then click Button setup again. Nothing will be closed for you.");
                return;
            }
            if(Directory.GetFiles(AppDomain.CurrentDomain.BaseDirectory,"restore-tabs-*.json").Length>0){
                Explain(owner,"A saved layout exists. Reopen the corresponding SOLIDWORKS document type and restore the original tabs first.");
                return;
            }
            bool installed=File.Exists(Target);
            string text=installed?"Yes registers Darwin Focus again. No unregisters this version. Cancel leaves it unchanged.":
                "Register the experimental Darwin Focus add-in for SOLIDWORKS 2025?\n\nThis copies the included DLL into Program Files and registers the COM class and add-in for this computer. It requires Windows administrator permission. Automatic startup stays off.";
            var result=MessageBox.Show(owner,text,"Darwin Focus • Button setup",installed?MessageBoxButton.YesNoCancel:MessageBoxButton.YesNo,
                MessageBoxImage.Question,installed?MessageBoxResult.Cancel:MessageBoxResult.No);
            if(result!=MessageBoxResult.Yes&&!(installed&&result==MessageBoxResult.No))return;
            bool remove=result==MessageBoxResult.No;
            if(remove&&MessageBox.Show(owner,"Unregister the installed Darwin Focus add-in for this computer?","Confirm removal",
                MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            var info=new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,remove?"--unregister-buttons":"--register-buttons"){
                UseShellExecute=true,Verb="runas",WorkingDirectory=Environment.SystemDirectory
            };
            using(var process=Process.Start(info)){
                process.WaitForExit();
                if(process.ExitCode==0)Explain(owner,remove?"Unregistered. The inactive DLL stays in Program Files.":
                    "Open SOLIDWORKS. In Tools → Add-Ins, enable Darwin Focus. Open a document and click Refresh here.");
            }
        }catch(Exception e){Explain(owner,e.Message);}
    }
    // Only invoked by an explicit installation action, never by Apply or tests.
    public static int Register(bool remove){
        try{
            if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
                throw new Exception("Administrator rights are required for button setup.");
            if(HostOpen())throw new Exception("Close SOLIDWORKS before changing the add-in.");
            var bytes=Embedded();
            if(!PayloadCheck())throw new Exception("Unexpected add-in payload.");
            Directory.CreateDirectory(Folder);
            if((File.GetAttributes(Folder)&FileAttributes.ReparsePoint)!=0)throw new Exception("Linked installation folders are unsupported.");
            if(!File.Exists(Target)&&!remove){
                using(var f=new FileStream(Target,FileMode.CreateNew,FileAccess.Write,FileShare.None))f.Write(bytes,0,bytes.Length);
            }
            if((File.GetAttributes(Target)&FileAttributes.ReparsePoint)!=0||!File.ReadAllBytes(Target).SequenceEqual(bytes))
                throw new Exception("A different add-in build is installed. Keep it or unregister it with its own installer before upgrading.");
            string exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"Microsoft.NET","Framework64","v4.0.30319","RegAsm.exe");
            var info=new ProcessStartInfo(exe,"/nologo "+(remove?"/unregister ":"/codebase ")+"\""+Target+"\""){
                UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Folder
            };
            using(var p=Process.Start(info)){
                p.WaitForExit();if(p.ExitCode!=0)throw new Exception("Registration failed. Check the SOLIDWORKS installation.");
            }
            return 0;
        }catch(Exception e){MessageBox.Show(e.Message,"Darwin Focus");return 1;}
    }
}
