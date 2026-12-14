using System;using System.IO;using System.Threading;using System.Diagnostics;using System.Collections.Generic;using System.Windows.Forms;using System.Security.Cryptography;
[assembly:System.Runtime.CompilerServices.InternalsVisibleTo("CaptureTests")]
namespace AnotherClient.Capture {
 public static class CaptureLifecycle {
  static readonly Dictionary<int,Session> sessions=new Dictionary<int,Session>();
  public static void Attach(Process player,string iconPath){
   try{
    if(player==null||player.HasExited)return;
    string icon=Path.GetFullPath(iconPath),assets=Path.GetDirectoryName(icon);
    if(Path.GetFileName(icon)!="another-client.ico"||Path.GetFileName(assets)!="assets")return;
    var session=new Session(player.Id,player.StartTime.ToUniversalTime(),player.MainModule.FileName,Path.GetDirectoryName(assets));
    lock(sessions){if(sessions.ContainsKey(player.Id)){session.Dispose();return;}sessions.Add(player.Id,session);}
    session.Watch(()=>{lock(sessions){Session found;if(sessions.TryGetValue(session.Pid,out found)&&Object.ReferenceEquals(found,session))sessions.Remove(session.Pid);}session.Close();});
   }catch{/* Optional capture must not prevent the game from starting. */}
  }
  internal static bool Valid(Dictionary<string,object> payload,out string action,out string id){
   action=null;id=null;object value;
   if(payload==null||payload.Count>2||!payload.TryGetValue("action",out value)||(action=value as string)==null)return false;
   if(action!="status"&&action!="screenshot"&&action!="start-video"&&action!="stop-video"&&action!="open-images"&&action!="open-videos")return false;
   if(action=="status")return payload.Count==1;
   if(payload.Count!=2||!payload.TryGetValue("id",out value)||(id=value as string)==null||id.Length<8||id.Length>64)return false;
   foreach(char c in id)if(!Char.IsLetterOrDigit(c)&&c!='-')return false;
   return true;
  }
  public static Dictionary<string,object> Handle(int ownedPid,Dictionary<string,object> payload){
   string action,id;if(!Valid(payload,out action,out id))return null;
   Session session;lock(sessions)if(!sessions.TryGetValue(ownedPid,out session))return Unavailable();
   return session.Handle(action,id);
  }
  internal static Dictionary<string,object> Unavailable(){return new Dictionary<string,object>{{"ok",false},{"status","unavailable"},{"error","window-unavailable"},{"recording",false},{"finishing",false}};}
  internal sealed class Session:IDisposable {
   internal readonly int Pid;readonly DateTime started;readonly string image,root;
   readonly object gate=new object();readonly Queue<string> ids=new Queue<string>();readonly HashSet<string> seen=new HashSet<string>();readonly Queue<string> commands=new Queue<string>();
   Dictionary<string,object> state=new Dictionary<string,object>{{"ok",true},{"status","ready"},{"recording",false},{"finishing",false},{"seconds",0},{"savedImages",0},{"savedVideos",0},{"lastFile",""},{"error",""}};
   Process owner;Thread thread;CaptureContext context;bool closed;FileStream pin;
   internal Session(int pid,DateTime start,string path,string folder){Pid=pid;started=start;image=Path.GetFullPath(path);root=Path.GetFullPath(folder);}
   internal void Watch(Action exit){owner=Process.GetProcessById(Pid);owner.Exited+=(s,e)=>exit();owner.EnableRaisingEvents=true;if(!Matches())exit();}
   bool Matches(){try{using(var p=Process.GetProcessById(Pid))return !p.HasExited&&p.StartTime.ToUniversalTime().Ticks==started.Ticks&&String.Equals(Path.GetFullPath(p.MainModule.FileName),image,StringComparison.OrdinalIgnoreCase);}catch{return false;}}
   bool Focused(){uint pid;return Native.GetWindowThreadProcessId(Native.GetForegroundWindow(),out pid)!=0&&pid==(uint)Pid;}
   internal Dictionary<string,object> Handle(string action,string id){
    lock(gate){
     if(closed||!Matches())return Unavailable();
     if(action=="status")return new Dictionary<string,object>(state);
     if(seen.Contains(id))return new Dictionary<string,object>(state);
     if(!Focused())return Unavailable();
     if(commands.Count>=4)return new Dictionary<string,object>(state);
     seen.Add(id);ids.Enqueue(id);if(ids.Count>64)seen.Remove(ids.Dequeue());
     if(action=="open-images"||action=="open-videos"){
      string folder=Path.Combine(Environment.GetFolderPath(action=="open-images"?Environment.SpecialFolder.MyPictures:Environment.SpecialFolder.MyVideos),"another client");
      RejectLinks(folder);Directory.CreateDirectory(folder);RejectLinks(folder);
      Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"\""+folder+"\""){UseShellExecute=false});
     }else if(context!=null){
      state=new Dictionary<string,object>(state);
      state["error"]="";
      state["status"]=action=="screenshot"?"screenshot":action=="start-video"?"starting-video":"saving-video";
      context.Command(action);
     }
     else{
      commands.Enqueue(action);
      if(thread==null){state["status"]="starting";thread=new Thread(Run);thread.Name="Another Client Captures";thread.SetApartmentState(ApartmentState.STA);thread.IsBackground=false;thread.Start();}
     }
     return new Dictionary<string,object>(state);
    }
   }
   void Run(){
    try{
     string library=Path.Combine(root,"ScreenRecorderLib.dll");RejectLinks(library);
     pin=new FileStream(library,FileMode.Open,FileAccess.Read,FileShare.Read);
     using(var hash=SHA256.Create())if(BitConverter.ToString(hash.ComputeHash(pin)).Replace("-","").ToLowerInvariant()!="6dfa784166a1dad4e83e74d278e7cfeb92e3cc514170a5508e7209a0769bcfd2")throw new IOException("Capture component integrity failed");
     try{Native.SetThreadDpiAwarenessContext(new IntPtr(-4));}catch(EntryPointNotFoundException){}
     string runtime=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Another client","Ac Player","capture",Pid+"-"+started.Ticks);
     RejectLinks(runtime);Directory.CreateDirectory(runtime);RejectLinks(runtime);
     using(var active=new CaptureContext(Pid,started,image,runtime,false,null,Update)){
      lock(gate){context=active;while(commands.Count>0)active.Command(commands.Dequeue());if(closed)active.Command("close");}
      Application.Run(active);
     }
    }catch{Update(Unavailable());}
    finally{lock(gate){context=null;commands.Clear();thread=null;}if(pin!=null){pin.Dispose();pin=null;}if(closed)Dispose();}
   }
   void Update(Dictionary<string,object> next){lock(gate)state=next;}
   internal void Close(){lock(gate){if(closed)return;closed=true;commands.Clear();if(context!=null)context.Command("close");else if(thread==null)Dispose();}}
   public void Dispose(){if(owner!=null){owner.Dispose();owner=null;}}
  }
  internal static void RejectLinks(string path){for(string current=Path.GetFullPath(path);!String.IsNullOrEmpty(current);current=Path.GetDirectoryName(current))if((File.Exists(current)||Directory.Exists(current))&&(File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked capture paths are not supported");}
 }
}
