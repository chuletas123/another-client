using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace AnotherClient.Installer
{
    internal sealed class UninstallPlan
    {
        internal const string Confirmation="Do you want to remove all Another Client components?\n\nYour device registration record will be kept to prevent additional account creation.";
        internal const string Complete="Another Client has been uninstalled.\n\nThe device registration record has been preserved.";
        internal readonly string Root,Policy;
        internal readonly List<string> Files=new List<string>(),Directories=new List<string>();
        private UninstallPlan(string root){Root=root;Policy=SafeFiles.Child(root,"Ac Player/registration-policy");}
        internal static UninstallPlan Build(string root)
        {
            root=Path.GetFullPath(root).TrimEnd('\\','/');
            if(!String.Equals(Path.GetFileName(root),"Another Client",StringComparison.OrdinalIgnoreCase))throw new IOException("The Another Client installation path is invalid.");
            SafeFiles.NoReparse(root);var plan=new UninstallPlan(root);
            if(Directory.Exists(root))plan.Visit(root);
            return plan;
        }
        private void Visit(string directory)
        {
            SafeFiles.NoReparse(directory);
            if(String.Equals(directory,Policy,StringComparison.OrdinalIgnoreCase))return; // Opaque: never read, change, copy or delete policy state.
            foreach(string child in Directory.GetFileSystemEntries(directory)){
                SafeFiles.NoReparse(child);
                if(Directory.Exists(child))Visit(child);else Files.Add(child);
            }
            if(!String.Equals(directory,Root,StringComparison.OrdinalIgnoreCase)&&!Policy.StartsWith(directory+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))Directories.Add(directory);
        }
        internal void Preflight()
        {
            // Validate every path and deletion permission before removing anything.
            foreach(string file in Files){EnsureOwned(file);Probe(file,false);}
            foreach(string directory in Directories){EnsureOwned(directory);Probe(directory,true);}
        }
        private void EnsureOwned(string path)
        {
            string full=Path.GetFullPath(path);
            if(!full.StartsWith(Root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||
               String.Equals(full,Policy,StringComparison.OrdinalIgnoreCase)||full.StartsWith(Policy+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException("An uninstall path left the component directory.");
            SafeFiles.NoReparse(full);
        }
        private static void Probe(string path,bool directory)
        {
            string native=path.StartsWith(@"\\",StringComparison.Ordinal)?@"\\?\UNC\"+path.Substring(2):@"\\?\"+path;
            using(var handle=CreateFileW(native,0x10000,7,IntPtr.Zero,3,directory?0x02000000u:0u,IntPtr.Zero)){
                if(handle.IsInvalid)throw new IOException("A component cannot be removed. Close Another Client and try again.\nFile: "+Path.GetFileName(path)+"\nReason: "+new Win32Exception(Marshal.GetLastWin32Error()).Message);
            }
        }
        internal bool Remove(Func<bool> confirm,Action<int> progress,Action unregister)
        {
            if(!confirm())return false;
            Preflight();int done=0,total=Math.Max(1,Files.Count+Directories.Count);
            foreach(string file in Files){EnsureOwned(file);File.SetAttributes(file,FileAttributes.Normal);File.Delete(file);progress(++done*95/total);}
            foreach(string directory in Directories){EnsureOwned(directory);Directory.Delete(directory,false);progress(++done*95/total);}
            // No recursive root deletion: only empty product ancestors may go away.
            string player=SafeFiles.Child(Root,"Ac Player");
            if(Directory.Exists(player)&&!Directory.EnumerateFileSystemEntries(player).Any())Directory.Delete(player,false);
            if(Directory.Exists(Root)&&!Directory.EnumerateFileSystemEntries(Root).Any())Directory.Delete(Root,false);
            unregister();progress(100);return true;
        }
        internal static bool RunningInside(string root)
        {
            string prefix=Path.GetFullPath(root).TrimEnd('\\','/')+Path.DirectorySeparatorChar;
            foreach(var process in Process.GetProcesses())using(process){
                try{string path=process.MainModule.FileName;if(Path.GetFullPath(path).StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return true;}
                catch(Win32Exception){}catch(InvalidOperationException){}catch(NotSupportedException){}
            }
            return false;
        }
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern SafeFileHandle CreateFileW(string name,uint access,uint share,IntPtr security,uint creation,uint attributes,IntPtr template);
    }
}
