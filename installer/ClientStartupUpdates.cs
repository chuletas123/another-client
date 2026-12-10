using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AnotherClient.Installer;

namespace AnotherClient.Updates
{
    public static class ClientStartupUpdates
    {
        private const string Passport="ANOTHER_CLIENT_VERIFIED_UPDATE";
        internal static Task RefreshInstalledLauncher(string root,byte[] bootstrapper,string previousHash,byte[] uninstaller=null,string previousUninstallerHash="3feb44e9013032961ea45a6c826c419d864d728405ccbb60c588a35b836cc1f4",byte[] icon=null)
        {
            // Upgrade only the known installer-owned launcher, after a verified handoff.
            // The old setup may still be exiting: bounded retries never delay the client UI.
            return Task.Run(async delegate{
                string target=SafeFiles.Child(root,"AnotherClientLauncher.exe"),next=ReleaseTrust.Hash(bootstrapper);
                for(int attempt=0;attempt<8;attempt++){
                    try{
                        SafeFiles.NoReparse(target);if(!File.Exists(target))return;
                        string current=ReleaseTrust.HashFile(target,CancellationToken.None);
                        if(current!=next){
                            if(current!=previousHash&&current!="017d622ac5fb5465585e6ffc234f32c7820085c46e57a7f8c6e2a76f125934e9"&&current!="6a61b42b5bf41a50510cc3783d6aa2121adf17583de2206fa078906c2a1ca7db"&&current!="1ac2f2ab63fb10e528cbf40fc51c2b079833211a5469a46782b5fa4992498855")return;
                            SafeFiles.WriteAtomic(target,bootstrapper);
                        }
                        if(icon!=null){
                            string iconPath=SafeFiles.Child(root,"ac.ico");SafeFiles.NoReparse(iconPath);
                            if(!File.Exists(iconPath)||ReleaseTrust.HashFile(iconPath,CancellationToken.None)!=ReleaseTrust.Hash(icon))SafeFiles.WriteAtomic(iconPath,icon);
                        }
                        if(uninstaller!=null){
                            string removal=SafeFiles.Child(root,"Uninstall.exe");SafeFiles.NoReparse(removal);
                            string expected=ReleaseTrust.Hash(uninstaller),old=File.Exists(removal)?ReleaseTrust.HashFile(removal,CancellationToken.None):null;
                            if(old!=expected&&(old==null||old==previousUninstallerHash||old=="3feb44e9013032961ea45a6c826c419d864d728405ccbb60c588a35b836cc1f4"||old=="e4097308eb6ae508e1653d1669d0795f2de159fdb923fe31486d265cf794ec0f"))SafeFiles.WriteAtomic(removal,uninstaller);
                        }
                        return;
                    }catch(UnauthorizedAccessException){return;}
                    catch(IOException){}
                    await Task.Delay(250).ConfigureAwait(false);
                }
            });
        }
        internal static long CurrentSequence(Assembly client)
        {
            using(var input=client.GetManifestResourceStream("AnotherClient.ReleaseCatalog"))using(var reader=new StreamReader(input)){
                var catalog=ReleaseTrust.Json.Deserialize<System.Collections.Generic.Dictionary<string,object>>(reader.ReadToEnd());
                var manifest=ReleaseTrust.Json.Deserialize<System.Collections.Generic.Dictionary<string,object>>(Convert.ToString(catalog["manifestTemplate"]));
                long sequence=Convert.ToInt64(manifest["updateChannelSequence"],CultureInfo.InvariantCulture);
                if(sequence<1)throw new IOException("The client update identity is invalid.");return sequence;
            }
        }
        private static byte[] Resource(string name)
        {
            using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))using(var output=new MemoryStream()){
                if(input==null)throw new IOException("The update component is incomplete.");input.CopyTo(output);return output.ToArray();
            }
        }
        internal static bool AcceptHandoff(string encoded,string root,string executable,string key,long sequence)
        {
            if(String.IsNullOrEmpty(encoded)||encoded.Length>8192)return false;
            var trusted=ReleaseTrust.Verify(Convert.FromBase64String(encoded),key);
            if(trusted.Spec.sequence!=sequence)return false;
            string expected=new Installation(root,trusted).Executable;
            return String.Equals(Path.GetFullPath(executable),expected,StringComparison.OrdinalIgnoreCase)&&ReleaseTrust.HashFile(executable,CancellationToken.None)==trusted.Spec.exeSha256;
        }
        internal static Installation AcceptReply(byte[] reply,string root,string key,long sequence,bool allowRepair=false)
        {
            var release=ReleaseTrust.Verify(reply,key);
            if(release.Spec.sequence<sequence||(!allowRepair&&release.Spec.sequence==sequence))throw new IOException("An update did not provide a newer version.");
            var installation=new Installation(root,release);
            InstallerEngine.VerifyFolder(Path.GetDirectoryName(installation.Executable),release.Spec,CancellationToken.None,false);return installation;
        }
        public static bool BeforeStartup(string[] args)
        {
            string passport=Environment.GetEnvironmentVariable(Passport);
            Environment.SetEnvironmentVariable(Passport,null,EnvironmentVariableTarget.Process);
            // Preserve explicit offline/verification/development modes without adding network work.
            if(args!=null&&args.Length!=0)return false;
            string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Another Client");
            string reply=null;
            try{
                string key=System.Text.Encoding.UTF8.GetString(Resource("AnotherClient.UpdatePublicKey"));
                var client=Assembly.GetEntryAssembly();string executable=client.Location;long sequence=CurrentSequence(client);
                try{if(AcceptHandoff(passport,root,executable,key,sequence)){
                    RefreshInstalledLauncher(root,Resource("AnotherClient.UpdateBootstrapper"),"1ac2f2ab63fb10e528cbf40fc51c2b079833211a5469a46782b5fa4992498855",Resource("AnotherClient.Uninstaller"),"e4097308eb6ae508e1653d1669d0795f2de159fdb923fe31486d265cf794ec0f",Resource("AnotherClient.Icon"));
                    return false;
                }}catch(Exception e){if(e is OutOfMemoryException)throw;}
                byte[] bootstrapper=Resource("AnotherClient.UpdateBootstrapper");string hash=ReleaseTrust.Hash(bootstrapper);
                string folder=SafeFiles.Child(root,"Installer/Bootstrapper/"+hash.Substring(0,16));SafeFiles.EnsureDirectory(folder);
                string updater=SafeFiles.Child(folder,"AnotherClientUpdater.exe");SafeFiles.NoReparse(updater);
                if(!File.Exists(updater)||ReleaseTrust.HashFile(updater,CancellationToken.None)!=hash)SafeFiles.WriteAtomic(updater,bootstrapper);
                string requests=SafeFiles.Child(root,"Installer/Requests");SafeFiles.EnsureDirectory(requests);
                reply=SafeFiles.Child(requests,Guid.NewGuid().ToString("N")+".json");
                int code;
                var start=new ProcessStartInfo(updater,"--client-check "+sequence.ToString(CultureInfo.InvariantCulture)+" \""+reply+"\""){UseShellExecute=false,WorkingDirectory=folder,CreateNoWindow=true};
                using(var retained=new FileStream(updater,FileMode.Open,FileAccess.Read,FileShare.Read))using(var process=Process.Start(start)){
                    if(process==null)return false;process.WaitForExit();code=process.ExitCode;
                }
                if(code==ClientCheck.ContinueCurrent)return false;
                if(code==0)return true; // User cancelled or another update already owns the installer.
                if(code!=ClientCheck.Updated||!File.Exists(reply)||new FileInfo(reply).Length>65536)return false;
                byte[] envelope=File.ReadAllBytes(reply);var installation=AcceptReply(envelope,root,key,sequence,true);
                var launch=new ProcessStartInfo(installation.Executable){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(installation.Executable)};
                string encoded=Convert.ToBase64String(envelope);if(encoded.Length<=8192)launch.EnvironmentVariables[Passport]=encoded;
                using(var process=Process.Start(launch)){return process!=null;}
            }catch(Exception e){if(e is OutOfMemoryException)throw;return false;}
            finally{if(reply!=null&&File.Exists(reply)){try{SafeFiles.NoReparse(reply);File.Delete(reply);}catch(Exception e){if(e is OutOfMemoryException)throw;}}}
        }
    }
}
