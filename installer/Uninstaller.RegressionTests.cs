using System;using System.Diagnostics;using System.IO;using System.Reflection;using System.Threading;using AnotherClient.Installer;
class UninstallerFixTests {
 static int checks;static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
 [STAThread]static int Main(string[]args){
  if(args[0]=="--probe"){File.WriteAllText(args[1],"ready");Thread.Sleep(30000);return 0;}
  try{
   int old=(int)typeof(UninstallerTests).GetMethod("Main",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{args.Length>1?new[]{args[0],args[1]}:new[]{args[0]}});if(old!=0)return old;
   string root=Path.Combine(args[0],"regressions");Directory.CreateDirectory(root);
   string name="Local\\AnotherClient.UninstallFixture."+Guid.NewGuid().ToString("N");
   using(var retained=new Mutex(false,name))using(var existing=new Mutex(false,name)){
    bool created;using(var oldLogic=new Mutex(false,name,out created))Check(!created,"Reproduces old createdNew rejection for a free retained mutex.");
    Check(UninstallProgram.TryAcquire(existing),"Existing free mutex must permit uninstall.");existing.ReleaseMutex();
   }
   using(var busy=new Mutex(false,name))using(var ready=new ManualResetEvent(false))using(var stop=new ManualResetEvent(false)){
    var owner=new Thread(()=>{busy.WaitOne();ready.Set();stop.WaitOne();busy.ReleaseMutex();});owner.Start();Check(ready.WaitOne(5000),"Owned mutex fixture ready.");
    try{using(var contender=new Mutex(false,name))Check(!UninstallProgram.TryAcquire(contender),"Actual busy updater must remain protected.");}finally{stop.Set();owner.Join();}
   }
   using(var abandoned=new Mutex(false,name)){
    var owner=new Thread(()=>abandoned.WaitOne());owner.Start();owner.Join();Check(UninstallProgram.TryAcquire(abandoned),"Abandoned update mutex must recover.");abandoned.ReleaseMutex();
   }
   string imageRoot=Path.Combine(root,"process","Another Client");Directory.CreateDirectory(imageRoot);
   string executable=Path.Combine(imageRoot,"Probe.exe"),signal=Path.Combine(imageRoot,"ready");File.Copy(Assembly.GetExecutingAssembly().Location,executable);
   using(var process=Process.Start(new ProcessStartInfo(executable,"--probe \""+signal+"\""){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden})){
    try{var wait=Stopwatch.StartNew();while(!File.Exists(signal)&&wait.ElapsedMilliseconds<10000)Thread.Sleep(10);Check(File.Exists(signal),"Owned image fixture ready.");
     Check(UninstallPlan.ImageInside(imageRoot+Path.DirectorySeparatorChar,process.Id),"Limited image query finds an owned executable.");
     Check(!UninstallPlan.ImageInside(Path.Combine(root,"foreign")+Path.DirectorySeparatorChar,process.Id),"Image query rejects outside components.");
     Check(!UninstallPlan.ImageInside(imageRoot+Path.DirectorySeparatorChar,Int32.MaxValue),"Exited or unavailable PID is handled.");
    }finally{if(!process.HasExited)process.Kill();process.WaitForExit(5000);}
   }
   string large=Path.Combine(root,"large","Another Client");Directory.CreateDirectory(large);
   for(int i=0;i<1024;i++)File.WriteAllText(Path.Combine(large,"file"+i),"fixture");
   int discovered=0,lastCount=0;var plan=UninstallPlan.Build(large,count=>{discovered++;lastCount=count;});
   Check(discovered>=16&&lastCount==1024,"Discovery reports progress before deletion.");
   int permissions=0,finalPermissions=0,expectedTotal=0;plan.Remove(()=>true,p=>{},()=>{},(done,total)=>{permissions++;finalPermissions=done;expectedTotal=total;});
   Check(permissions>=16&&finalPermissions==expectedTotal&&finalPermissions==1024,"Permission preflight reports bounded progress.");Check(!Directory.Exists(large),"Large fixture fully removed.");
   var state=new UninstallProgressState();for(int i=0;i<100000;i++)state.Report("Removing",i%101);string text;int percent;state.Read(out text,out percent);
   Check(text=="Removing"&&percent==99999%101,"Progress keeps a single latest snapshot without posting one UI callback per file.");
   Console.WriteLine("PASS: "+checks+" additional uninstall regressions: free/busy/abandoned mutex, limited image queries, discovery/preflight progress, large removal and bounded UI state. No actual product uninstall or account reads.");return 0;
  }catch(Exception error){Console.Error.WriteLine(error);return 1;}
 }
}
