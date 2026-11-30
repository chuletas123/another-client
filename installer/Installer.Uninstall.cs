using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using Microsoft.Win32;

namespace AnotherClient.Installer
{
    internal static class UninstallRegistration
    {
        internal const string RegistryPath=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\AnotherClient";
        internal static Dictionary<string,object> Values(string root,string version,long bytes)
        {
            string executable=SafeFiles.Child(root,"Uninstall.exe");
            return new Dictionary<string,object>{
                {"DisplayName","Another Client"},{"Publisher","Another Client"},{"DisplayVersion",version},
                {"InstallLocation",Path.GetFullPath(root)},{"DisplayIcon",SafeFiles.Child(root,"ac.ico")},
                {"UninstallString","\""+executable+"\""},{"NoModify",1},{"NoRepair",1},
                {"EstimatedSize",(int)Math.Min(Int32.MaxValue,Math.Max(1,bytes/1024))},
                {"Comments","Uninstalls Another Client while preserving its device registration restriction."}
            };
        }
        internal static void Ensure(string root,string version,long bytes)
        {
            string file=SafeFiles.Child(root,"Uninstall.exe");byte[] executable;
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("AnotherClient.Uninstaller"))using(var memory=new MemoryStream()){
                if(stream==null)throw new IOException("The uninstaller component is missing.");stream.CopyTo(memory);executable=memory.ToArray();
            }
            if(!File.Exists(file)||ReleaseTrust.HashFile(file,CancellationToken.None)!=ReleaseTrust.Hash(executable))SafeFiles.WriteAtomic(file,executable);
            string link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Another Client","Uninstall Another Client.lnk");
            ShellInstallation.Shortcut(link,file,SafeFiles.Child(root,"ac.ico"),root,"Uninstall Another Client.");
            using(var key=Registry.CurrentUser.CreateSubKey(RegistryPath)){
                foreach(var value in Values(root,version,bytes))key.SetValue(value.Key,value.Value,value.Value is int?RegistryValueKind.DWord:RegistryValueKind.String);
                key.DeleteValue("QuietUninstallString",false);key.Flush();
            }
        }
        internal static bool Matches(string root,RegistryKey key)
        {
            return key!=null&&String.Equals(Convert.ToString(key.GetValue("InstallLocation")),Path.GetFullPath(root),StringComparison.OrdinalIgnoreCase)&&
                String.Equals(Convert.ToString(key.GetValue("UninstallString")),"\""+SafeFiles.Child(root,"Uninstall.exe")+"\"",StringComparison.OrdinalIgnoreCase);
        }
        internal static void Remove(string root)
        {
            string programs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Another Client");
            ShellInstallation.RemoveShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Ac player.lnk"),SafeFiles.Child(root,"AnotherClientLauncher.exe"));
            ShellInstallation.RemoveShortcut(Path.Combine(programs,"Ac player.lnk"),SafeFiles.Child(root,"AnotherClientLauncher.exe"));
            ShellInstallation.RemoveShortcut(Path.Combine(programs,"Uninstall Another Client.lnk"),SafeFiles.Child(root,"Uninstall.exe"));
            SafeFiles.NoReparse(programs);if(Directory.Exists(programs)&&Directory.GetFileSystemEntries(programs).Length==0)Directory.Delete(programs,false);
            bool owned;using(var key=Registry.CurrentUser.OpenSubKey(RegistryPath,false))owned=Matches(root,key);
            if(owned)Registry.CurrentUser.DeleteSubKeyTree(RegistryPath,false);
            // Never touch Software\AnotherClient\RegistrationPolicy, its DPAPI
            // file mirror, MachineGuid, account service records or shared runtimes.
        }
    }
}
