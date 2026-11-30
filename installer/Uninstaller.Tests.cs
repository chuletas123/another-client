using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using Microsoft.Win32;

namespace AnotherClient.Installer
{
    internal static class UninstallerTests
    {
        private static int checks;
        private static void Check(bool value,string text){checks++;if(!value)throw new Exception(text);}
        private static void Reject(Action action,string text){bool rejected=false;try{action();}catch(IOException){rejected=true;}catch(InvalidDataException){rejected=true;}catch(UnauthorizedAccessException){rejected=true;}Check(rejected,text);}
        private static string Write(string root,string relative,string value){string path=SafeFiles.Child(root,relative);Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,value);return path;}
        private static string Hash(string file){return ReleaseTrust.HashFile(file,CancellationToken.None);}
        [STAThread]private static int Main(string[] args)
        {
            AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling",false);AppContext.SetSwitch("Switch.System.IO.BlockLongPaths",false);
            try{Run(Path.GetFullPath(args[0]),args.Length>1?args[1]:null);Console.WriteLine("PASS: "+checks+" uninstall checks; isolated files, registry and shortcuts only. No actual product uninstall, confirmation window, account data or desktop control.");return 0;}
            catch(Exception error){Console.Error.WriteLine(error);return 1;}
        }
        private static void Run(string test,string policyAssembly)
        {
            SafeFiles.EnsureDirectory(test);string root=Path.Combine(test,"Another Client");
            string policy=Write(root,"Ac Player/registration-policy/fixture/state.bin","opaque-device-record");
            File.SetAttributes(policy,FileAttributes.Hidden);File.SetAttributes(Path.GetDirectoryName(policy),FileAttributes.Hidden);
            string[] files={Write(root,"Versions/v1/Another Client.exe","fake engine"),Write(root,"Installer/Downloads/build.zip","cache"),Write(root,"Ac Player/profiles/session.dpapi","synthetic session"),Write(root,"Respaldos privados Ac Player/accounts.sqlite","synthetic backup"),Write(root,"Uninstall.exe","fake uninstaller"),Write(root,"ac.ico","fake icon")};
            File.SetAttributes(files[0],FileAttributes.ReadOnly);
            string foreign=Write(test,"other-product/keep.txt","unrelated");string before=Hash(policy);var attributes=File.GetAttributes(policy);var modified=File.GetLastWriteTimeUtc(policy);
            var plan=UninstallPlan.Build(root);Check(plan.Files.Count==6,"Installed components not enumerated");Check(!plan.Files.Contains(policy),"Policy file included in deletion plan");
            Check(!plan.Directories.Any(p=>p.StartsWith(Path.Combine(root,"Ac Player","registration-policy"),StringComparison.OrdinalIgnoreCase)),"Policy directory included");
            int unregister=0,progress=0;Check(!plan.Remove(()=>false,p=>progress++,()=>unregister++),"No must cancel");
            Check(progress==0&&unregister==0&&files.All(File.Exists),"No changed components");Check(Hash(policy)==before,"No changed policy");
            using(var locked=new FileStream(files[2],FileMode.Open,FileAccess.Read,FileShare.None))Reject(()=>plan.Remove(()=>true,p=>progress++,()=>unregister++),"Locked component was not rejected");
            Check(files.All(File.Exists)&&progress==0,"Preflight removed a component before detecting lock");
            int last=-1;Check(plan.Remove(()=>true,p=>{Check(p>=last&&p<=100,"Progress regressed");last=p;},()=>unregister++),"Yes did not uninstall");
            Check(last==100&&unregister==1,"Completion not reached");Check(files.All(p=>!File.Exists(p)),"An installed component remained");
            Check(File.Exists(policy)&&Hash(policy)==before,"Device policy removed or changed");Check(File.GetAttributes(policy)==attributes&&File.GetLastWriteTimeUtc(policy)==modified,"Policy attributes or modification time changed");
            Check(File.ReadAllText(foreign)=="unrelated","Unrelated product changed");
            Check(Directory.GetFileSystemEntries(root).Length==1&&Directory.Exists(Path.Combine(root,"Ac Player")),"Unexpected product roots remain");
            Check(UninstallPlan.Build(root).Remove(()=>true,p=>{},()=>{}),"Repeated uninstall not idempotent");Check(File.Exists(policy),"Repeated uninstall removed policy");
            Reject(()=>UninstallPlan.Build(test),"Arbitrary root accepted");Reject(()=>SafeFiles.Child(root,"../foreign"),"Traversal accepted");
            string empty=Path.Combine(test,"empty","Another Client");Write(empty,"Ac Player/session.dpapi","fixture");
            UninstallPlan.Build(empty).Remove(()=>true,p=>{},()=>{});Check(!Directory.Exists(empty),"Fresh device acquired a fake registration record");
            string longRoot=Path.Combine(test,"long","Another Client"),longPath=String.Join("/",Enumerable.Repeat(new string('x',54),5).ToArray())+"/asset.txt";
            string longFile=Write(longRoot,longPath,"asset");Check(longFile.Length>260,"Long path fixture too short");UninstallPlan.Build(longRoot).Remove(()=>true,p=>{},()=>{});Check(!Directory.Exists(longRoot),"Long-path component not removed");
            TestRegistryAndShortcuts(test,root);
            if(policyAssembly!=null){TestPolicyReinstall(test,policyAssembly);TestDeviceIdentity(policyAssembly);}
            TestLinks(test);TestConfirmation();
            Check(UninstallPlan.Confirmation.Contains("Do you want to remove all Another Client components?")&&UninstallPlan.Confirmation.Contains("registration record"),"Confirmation text not English or policy disclosure missing");
        }
        private static void TestConfirmation()
        {
            using(var form=UninstallProgram.CreateConfirmation()){
                var buttons=form.Controls.OfType<System.Windows.Forms.Button>().ToArray();
                Check(buttons.Length==2&&buttons.Any(b=>b.Text=="Yes")&&buttons.Any(b=>b.Text=="No"),"English buttons missing");
                Check(((System.Windows.Forms.Button)form.AcceptButton).Text=="No"&&((System.Windows.Forms.Button)form.CancelButton).Text=="No","Default, Escape or Enter accepts removal");
                Check(buttons.Single(b=>b.Text=="Yes").DialogResult==System.Windows.Forms.DialogResult.Yes&&buttons.Single(b=>b.Text=="No").DialogResult==System.Windows.Forms.DialogResult.No,"Button actions do not match labels");
                Check(!form.Visible&&form.DialogResult!=System.Windows.Forms.DialogResult.Yes,"Constructing a dialog bypasses confirmation");
            }
        }
        private static void TestDeviceIdentity(string policyAssembly)
        {
            var registration=Assembly.LoadFile(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(policyAssembly)),"AnotherClient.Registration.dll"));
            var method=registration.GetType("AnotherClient.Registration.RegistrationTransport",true).GetMethod("DeviceKey",BindingFlags.Static|BindingFlags.NonPublic);
            object[] identity={"https://fixture.invalid","aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee","S-1-5-21-123-456-789-1001"};
            string before=(string)method.Invoke(null,identity),after=(string)method.Invoke(null,identity);
            Check(before==after&&before.StartsWith("acrp1_")&&before.Length==49,"Server registration identity unstable");
            Check((string)method.Invoke(null,new object[]{identity[0],identity[1],"S-1-5-21-123-456-789-1002"})!=before,"Fresh Windows user identity not isolated");
        }
        private static void TestLinks(string test)
        {
            string root=Path.Combine(test,"junction","Another Client"),outside=Path.Combine(test,"outside-link");Directory.CreateDirectory(root);Directory.CreateDirectory(outside);File.WriteAllText(Path.Combine(outside,"keep.txt"),"unrelated");
            string link=Path.Combine(root,"linked");
            var start=new System.Diagnostics.ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"cmd.exe"),"/d /c mklink /J \""+link+"\" \""+outside+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
            using(var process=System.Diagnostics.Process.Start(start)){process.StandardOutput.ReadToEnd();string error=process.StandardError.ReadToEnd();process.WaitForExit();if(process.ExitCode!=0)throw new Exception("Could not create isolated junction: "+error);}
            Reject(()=>UninstallPlan.Build(root),"Linked directory entered uninstall plan");Check(File.ReadAllText(Path.Combine(outside,"keep.txt"))=="unrelated","Linked outside data changed");
            // Remove only the verified junction itself, never its target tree.
            Check((File.GetAttributes(link)&FileAttributes.ReparsePoint)!=0,"Junction changed unexpectedly");Directory.Delete(link,false);
        }
        private static void TestRegistryAndShortcuts(string test,string root)
        {
            var values=UninstallRegistration.Values(root,"alpha fixture",987654);
            Check((string)values["UninstallString"]=="\""+Path.Combine(root,"Uninstall.exe")+"\"","Uninstall command not quoted");
            Check(!values.ContainsKey("QuietUninstallString")&&(int)values["NoModify"]==1,"Silent or modify entry bypasses confirmation");
            Check((string)values["DisplayName"]=="Another Client"&&(string)values["DisplayVersion"]=="alpha fixture","App list metadata incorrect");
            string registry=@"Software\AnotherClientTests\Uninstall\"+Guid.NewGuid().ToString("N");
            try{using(var key=Registry.CurrentUser.CreateSubKey(registry)){
                foreach(var item in values)key.SetValue(item.Key,item.Value);
                Check(UninstallRegistration.Matches(root,key),"Owned uninstall entry not recognized");
                Check(!UninstallRegistration.Matches(Path.Combine(test,"different","Another Client"),key),"Foreign uninstall entry matched");
                key.SetValue("UninstallString","foreign.exe");Check(!UninstallRegistration.Matches(root,key),"Changed uninstall entry matched");
            }}finally{Registry.CurrentUser.DeleteSubKeyTree(registry,false);}
            string link=Path.Combine(test,"owned.lnk"),target=Path.Combine(root,"Uninstall.exe"),icon=Path.Combine(test,"test.ico");File.WriteAllText(icon,"fixture");
            ShellInstallation.Shortcut(link,target,icon,test,"Uninstall Another Client.");ShellInstallation.RemoveShortcut(link,Path.Combine(test,"foreign.exe"));Check(File.Exists(link),"Foreign shortcut removed");
            ShellInstallation.RemoveShortcut(link,target);Check(!File.Exists(link),"Owned shortcut remained");ShellInstallation.RemoveShortcut(link,target);Check(true,"Missing shortcut failure");
        }
        private static void TestPolicyReinstall(string test,string assemblyPath)
        {
            var assembly=Assembly.LoadFile(Path.GetFullPath(assemblyPath));var storeType=assembly.GetType("AnotherClient.Accounts.PolicyStore",true);var mirrorType=assembly.GetType("AnotherClient.Accounts.RegistryMirror",true);
            string root=Path.Combine(test,"policy-reinstall","Another Client"),policy=Path.Combine(root,"Ac Player","registration-policy","fixture");string registry=@"Software\AnotherClientTests\UninstallPolicy\"+Guid.NewGuid().ToString("N");
            Func<object> store=()=>Activator.CreateInstance(storeType,BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{policy,"https://policy-fixture.invalid",Activator.CreateInstance(mirrorType,BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{registry},null)},null);
            try{
                object original=store();storeType.GetMethod("ObserveAccount",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(original,null);
                string file=Path.Combine(policy,"state.bin"),before=Hash(file);Write(root,"Versions/v1/client.exe","fixture");
                UninstallPlan.Build(root).Remove(()=>true,p=>{},()=>{});Check(Hash(file)==before,"Real policy implementation state changed during uninstall");
                object next=store(),status=storeType.GetMethod("StatusUnderLease",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(next,null);
                Check(!(bool)status.GetType().GetField("canRegister").GetValue(status),"Reinstall enabled another registration");
                Check((bool)status.GetType().GetField("existingAccountLoginAllowed").GetValue(status),"Reinstall blocked existing account login");
                using(var key=Registry.CurrentUser.OpenSubKey(registry))Check(key!=null&&key.GetValue("State")!=null,"Policy registry mirror removed");
            }finally{Registry.CurrentUser.DeleteSubKeyTree(registry,false);}
        }
    }
}
