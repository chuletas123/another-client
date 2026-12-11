using System;using System.Diagnostics;using System.Runtime.InteropServices;using System.Threading;
namespace AnotherClient.Discord {
 internal sealed class MusicWindowPolicy {
  internal IntPtr Window;internal bool Hidden,Minimized;
  internal bool Apply(uint kind,IntPtr window,int objectId,int childId) {
   if(window==IntPtr.Zero||window!=Window||objectId!=0||childId!=0)return false;
   if(kind==0x8001||kind==0x8003){bool changed=!Hidden;Hidden=true;return changed;}
   if(kind==0x16){bool changed=!Minimized;Minimized=true;return changed;}
   if(kind==0x8002)Hidden=false;
   if(kind==0x17)Minimized=false;
   return false;
  }
 }
 // Passive, process-scoped WinEvents. No desktop input, window manipulation or
 // periodic watcher. A hidden/destroyed main HWND silences audio immediately.
 internal sealed class MusicWindowMonitor:IDisposable {
  delegate void Callback(IntPtr hook,uint kind,IntPtr window,int objectId,int childId,uint eventThread,uint eventTime);
  [StructLayout(LayoutKind.Sequential)]struct Message {internal IntPtr window;internal uint kind;internal UIntPtr wparam;internal IntPtr lparam;internal uint time;internal int x,y;internal uint extra;}
  [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint min,uint max,IntPtr module,Callback callback,uint process,uint thread,uint flags);
  [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
  [DllImport("user32.dll")]static extern int GetMessage(out Message message,IntPtr window,uint min,uint max);
  [DllImport("user32.dll")]static extern bool PeekMessage(out Message message,IntPtr window,uint min,uint max,uint flags);
  [DllImport("user32.dll")]static extern bool PostThreadMessage(uint thread,uint message,UIntPtr wparam,IntPtr lparam);
  [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
  [DllImport("user32.dll")]static extern bool IsWindow(IntPtr window);
  [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);
  [DllImport("user32.dll")]static extern bool IsIconic(IntPtr window);
  readonly int pid;readonly Action<bool> stop;readonly Action<string> report;readonly object gate=new object();
  readonly MusicWindowPolicy policy=new MusicWindowPolicy();readonly Callback callback;
  volatile bool disposed;uint threadId;
  internal MusicWindowMonitor(int process,Action<bool> silence,Action<string> trace) {
   pid=process;stop=silence;report=trace;callback=Event;
   var thread=new Thread(Run,128*1024){IsBackground=true,Name="AC menu audio window events"};thread.Start();
  }
  void Discover() {
   try{using(var process=Process.GetProcessById(pid)){process.Refresh();var handle=process.MainWindowHandle;if(handle!=IntPtr.Zero)policy.Window=handle;}}catch{}
  }
  internal bool Unavailable {
   get{lock(gate){var handle=policy.Window;return policy.Hidden||policy.Minimized||(handle!=IntPtr.Zero&&(!IsWindow(handle)||!IsWindowVisible(handle)||IsIconic(handle)));}}
  }
  void Event(IntPtr hook,uint kind,IntPtr window,int objectId,int childId,uint eventThread,uint eventTime) {
   if(disposed)return;bool silence=false;
   lock(gate){if(policy.Window==IntPtr.Zero||!IsWindow(policy.Window))Discover();silence=policy.Apply(kind,window,objectId,childId);}
   if(!silence)return;
   try{stop(kind!=0x16);uint age=unchecked((uint)Environment.TickCount-eventTime);report("[ACMenuMusic] window event stopped audio; event="+kind+"; latencyMs="+Math.Min(age,60000));}catch{}
  }
  void Run() {
   IntPtr objects=IntPtr.Zero,system=IntPtr.Zero;
   try {
    threadId=GetCurrentThreadId();Message message;PeekMessage(out message,IntPtr.Zero,0,0,0);
    objects=SetWinEventHook(0x8000,0x8003,IntPtr.Zero,callback,(uint)pid,0,0);
    system=SetWinEventHook(0x16,0x17,IntPtr.Zero,callback,(uint)pid,0,0);
    if(objects==IntPtr.Zero||system==IntPtr.Zero)throw new InvalidOperationException();
    lock(gate)Discover();report("[ACMenuMusic] owned window close/minimize events attached");
    while(!disposed&&GetMessage(out message,IntPtr.Zero,0,0)>0){}
   }catch{report("[ACMenuMusic] native window events unavailable; lifecycle backstop retained");}
   finally{if(objects!=IntPtr.Zero)UnhookWinEvent(objects);if(system!=IntPtr.Zero)UnhookWinEvent(system);}
  }
  public void Dispose(){disposed=true;uint id=threadId;if(id!=0)PostThreadMessage(id,0x12,UIntPtr.Zero,IntPtr.Zero);}
 }
}
