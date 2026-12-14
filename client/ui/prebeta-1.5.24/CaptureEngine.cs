using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using ScreenRecorderLib;

namespace AnotherClient.Capture {
 internal static class Native {
  [StructLayout(LayoutKind.Sequential)] internal struct Rect {public int Left,Top,Right,Bottom;}
  [StructLayout(LayoutKind.Sequential)] internal struct Point {public int X,Y;}
  [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
  [DllImport("user32.dll")] internal static extern bool GetClientRect(IntPtr h,out Rect r);
  [DllImport("user32.dll")] internal static extern bool ClientToScreen(IntPtr h,ref Point p);
  [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr h);
  [DllImport("user32.dll")] internal static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
  [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(IntPtr h,int attribute,out Rect r,int size);
 }

 internal sealed class CaptureContext : ApplicationContext {
  internal static readonly TimeSpan MaximumRecordingDuration=TimeSpan.FromMinutes(20);
  readonly int pid;readonly DateTime started;readonly string expectedPath,root;
  readonly bool test;readonly Action<bool,string> testComplete;readonly IntPtr testWindow;
  readonly Form dispatcher=new Form();
  readonly Action<Dictionary<string,object>> publish;
  readonly System.Windows.Forms.Timer poll=new System.Windows.Forms.Timer();

  readonly Stopwatch lifetime=Stopwatch.StartNew();DateTime diskCheck=DateTime.MinValue;
  readonly Dictionary<string,string> snapshots=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  Recorder video,still;IntPtr window;string pendingVideo,finalVideo;
  bool finishing,closing,disposed,stopQueued,publishingVideo;int publications;DateTime closeDeadline,shotStarted,videoStarted;
  string lastFile,lastError;long lastBytes;int savedImages,savedVideos;DateTime lastSnapshot=DateTime.MinValue;
  internal Action<string> PublicationProbe;
  internal CaptureContext(int processId,DateTime start,string path,string runtimeRoot,bool diagnostic,Action<bool,string> completion,Action<Dictionary<string,object>> report,IntPtr diagnosticWindow=default(IntPtr)){
   publish=report;pid=processId;started=start;expectedPath=Path.GetFullPath(path);root=runtimeRoot;test=diagnostic;testComplete=completion;testWindow=diagnostic?diagnosticWindow:IntPtr.Zero;
   var unused=dispatcher.Handle;
   if(!IdentityMatches())throw new InvalidOperationException("Target process identity changed");

   poll.Interval=500;poll.Tick+=(s,e)=>Tick();poll.Start();RefreshWindow();WriteState("ready");
  }
  bool IdentityMatches(){try{using(var p=Process.GetProcessById(pid)){return !p.HasExited&&p.StartTime.ToUniversalTime().Ticks==started.Ticks&&String.Equals(Path.GetFullPath(p.MainModule.FileName),expectedPath,StringComparison.OrdinalIgnoreCase);}}catch{return false;}}
  void RefreshWindow(){if(testWindow!=IntPtr.Zero){window=testWindow;return;}try{using(var p=Process.GetProcessById(pid)){window=p.MainWindowHandle;}}catch{window=IntPtr.Zero;}}
  bool ValidWindow(){uint owner;return window!=IntPtr.Zero&&Native.IsWindow(window)&&Native.GetWindowThreadProcessId(window,out owner)!=0&&owner==(uint)pid&&!Native.IsIconic(window);}
  bool FocusMatches(){uint owner;return !closing&&Native.GetWindowThreadProcessId(Native.GetForegroundWindow(),out owner)!=0&&owner==(uint)pid;}
  void Ui(Action action){try{if(!disposed)dispatcher.BeginInvoke((MethodInvoker)(()=>{if(!disposed)action();}));}catch(InvalidOperationException){}}
  internal void Command(string action) { Ui(()=>{
   poll.Start();
   if(action=="close"){BeginClose();return;}
   if(!IdentityMatches()||!FocusMatches()||closing){Error("Unavailable","window-unavailable");return;}
   if(action=="screenshot")CaptureImage();
   else if(action=="start-video"&&video==null)ToggleVideo();
   else if(action=="stop-video")StopVideo();
  });}
  internal void BeginClose(){if(closing)return;closing=true;closeDeadline=DateTime.UtcNow.AddSeconds(20);StopVideo();WriteState("closing");}

  string Destination(bool image){
   string folder=test?Path.Combine(root,image?"Pictures":"Videos"):Path.Combine(Environment.GetFolderPath(image?Environment.SpecialFolder.MyPictures:Environment.SpecialFolder.MyVideos),"another client");
   if(String.IsNullOrWhiteSpace(folder))throw new IOException("Media folder unavailable");
   Directory.CreateDirectory(folder);if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)throw new IOException("Media folder must not be a symbolic link");
   return Path.Combine(folder,"Another client "+DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss-fff",CultureInfo.InvariantCulture)+"-"+Guid.NewGuid().ToString("N").Substring(0,6)+(image?".jpg":".mp4"));
  }
  RecorderOptions Options(bool image){
   if(!ValidWindow())throw new InvalidOperationException("Client window unavailable or minimized");
   Native.Rect client,frame;var origin=new Native.Point();
   if(!Native.GetClientRect(window,out client)||!Native.ClientToScreen(window,ref origin))throw new IOException("Client dimensions unavailable");
   if(Native.DwmGetWindowAttribute(window,9,out frame,Marshal.SizeOf(typeof(Native.Rect)))!=0)throw new IOException("Window capture bounds unavailable");
   int w=client.Right-client.Left,h=client.Bottom-client.Top;
   if(w<32||h<32)throw new IOException("Client window too small");
   double ratio=image?1:Math.Min(1.0,Math.Min(1920.0/w,1080.0/h));
   int ow=image?w:Math.Max(2,(int)(w*ratio)/2*2),oh=image?h:Math.Max(2,(int)(h*ratio)/2*2);
   var source=new WindowRecordingSource(window){IsCursorCaptureEnabled=false,IsBorderRequired=false,SourceRect=new ScreenRect(Math.Max(0,origin.X-frame.Left),Math.Max(0,origin.Y-frame.Top),w,h)};
   var audio=new AudioOptions{IsAudioEnabled=!image,Channels=AudioChannels.Stereo,Bitrate=AudioBitrate.bitrate_128kbps,AudioSources=new List<AudioSourceBase>()};
   if(!image)audio.AudioSources.Add(new ProcessAudioSource(pid){IsAudioCaptureEnabled=true,Volume=1});
   return new RecorderOptions{
    SourceOptions=new SourceOptions{RecordingSources=new List<RecordingSourceBase>{source}},
    OutputOptions=new OutputOptions{RecorderMode=image?RecorderMode.Screenshot:RecorderMode.Video,OutputFrameSize=new ScreenSize(ow,oh),Stretch=StretchMode.Uniform,IsVideoFramePreviewEnabled=false},
    AudioOptions=audio,
    SnapshotOptions=new SnapshotOptions{SnapshotFormat=ScreenRecorderLib.ImageFormat.JPEG,SnapshotsWithVideo=false},
    VideoEncoderOptions=new VideoEncoderOptions{Encoder=new H264VideoEncoder{BitrateMode=H264BitrateControlMode.UnconstrainedVBR,EncoderProfile=H264Profile.Main},Framerate=30,Bitrate=4000000,Quality=75,IsHardwareEncodingEnabled=true,IsFixedFramerate=false,IsMp4FastStartEnabled=false,IsLowLatencyEnabled=false,IsThrottlingDisabled=false},
    LogOptions=new LogOptions{IsLogEnabled=test,LogFilePath=test?Path.Combine(root,"recorder-debug.log"):null,LogSeverityLevel=LogLevel.Debug}
   };
  }
  internal void CaptureImage(){
   if(closing||finishing||still!=null||DateTime.UtcNow-lastSnapshot<TimeSpan.FromMilliseconds(600))return;
   lastSnapshot=DateTime.UtcNow;
   try{
    RefreshWindow();var final=Destination(true);var pending=Path.Combine(Path.GetDirectoryName(final),".pending-"+Guid.NewGuid().ToString("N")+".jpg");
    snapshots.Add(pending,final);shotStarted=DateTime.UtcNow;
    // A separate short-lived window session avoids calling TakeSnapshot while
    // the native video encoder is still initializing (that API can fault).
    still=Recorder.CreateRecorder(Options(true));
    still.OnRecordingComplete+=(s,e)=>Ui(()=>{DisposeStill();FinishImage(e.FilePath);});
    still.OnRecordingFailed+=(s,e)=>Ui(()=>{RemoveSnapshot(e.FilePath);Error("Screenshot could not be saved",e.Error);DisposeStill();});
    still.Record(pending);WriteState("screenshot");
   }catch(Exception e){DisposeStill();Error("Screenshot could not be saved",e.GetType().Name+": "+e.Message);}
  }
  void RemoveSnapshot(string file){if(file!=null)snapshots.Remove(file);}
  void FinishImage(string file){
   string final;if(file==null||!snapshots.TryGetValue(file,out final))return;snapshots.Remove(file);
   publications++;if(test&&PublicationProbe!=null)PublicationProbe(file);Publish(file,final,true,0);
  }
  internal void ToggleVideo(){
   if(closing||finishing||publishingVideo||still!=null)return;
   if(video!=null){StopVideo();return;}
   try{
    RefreshWindow();finalVideo=Destination(false);pendingVideo=Path.Combine(Path.GetDirectoryName(finalVideo),".pending-"+Guid.NewGuid().ToString("N")+".mp4");
    video=Recorder.CreateRecorder(Options(false));
    video.OnStatusChanged+=(s,e)=>Ui(()=>{if(e.Status==RecorderStatus.Recording){WriteState("recording");}});
    video.OnSnapshotSaved+=(s,e)=>Ui(()=>FinishImage(e.SnapshotPath));
    video.OnRecordingComplete+=(s,e)=>Ui(()=>CompleteVideo(e.FilePath));
    video.OnRecordingFailed+=(s,e)=>Ui(()=>{Error("Video could not be saved",e.Error);DisposeVideo();});
    videoStarted=DateTime.UtcNow;video.Record(pendingVideo);WriteState("starting-video");
   }catch(Exception e){DisposeVideo();Error("Video could not be saved",e.GetType().Name+": "+e.Message);}
  }
  internal void StopVideo(){if(video==null||finishing)return;if(!VideoReady){stopQueued=true;WriteState("waiting-for-first-video-frame");return;}stopQueued=false;finishing=true;WriteState("saving-video");try{video.Stop();}catch(Exception e){Error("Video could not be saved",e.GetType().Name);DisposeVideo();}}
  internal bool VideoReady {get{return video!=null&&video.Status==RecorderStatus.Recording&&video.CurrentFrameNumber>0;}}
  void CompleteVideo(string file){
   
   string final=finalVideo;DisposeVideo();publishingVideo=true;publications++;WriteState("saving-video");if(test&&PublicationProbe!=null)PublicationProbe(file);Publish(file,final,false,0);
  }
  // Native completion can precede handle release or a short antivirus scan.
  // Release our recorder first, then retry publication without blocking input.
  void Publish(string pending,string final,bool image,int attempt){
   try{
    if(image){using(var stream=new FileStream(pending,FileMode.Open,FileAccess.Read,FileShare.Read))using(var check=Image.FromStream(stream,true,true)){if(check.Width<16||check.Height<16)throw new IOException("Empty image");}}
    else ValidateMp4(pending);
    File.Move(pending,final);publications--;if(!image)publishingVideo=false;Saved(final,image);
   }catch(IOException e){
    if(attempt==0)Log("waiting-for-file-release "+Path.GetFileName(pending));
    if(attempt<40){var timer=new System.Windows.Forms.Timer{Interval=100};timer.Tick+=(s,a)=>{timer.Stop();timer.Dispose();Publish(pending,final,image,attempt+1);};timer.Start();return;}
    publications--;if(!image)publishingVideo=false;Error(image?"Screenshot could not be saved":"Video could not be saved",e.GetType().Name+": "+e.Message);
   }catch(Exception e){publications--;if(!image)publishingVideo=false;Error(image?"Screenshot could not be saved":"Video could not be saved",e.GetType().Name+": "+e.Message);}
  }
  internal static void ValidateMp4(string path){
   bool ftyp=false,moov=false,mdat=false;
   using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
    for(int i=0;f.Position<f.Length&&i<100000;i++){
     byte[] h=new byte[8];if(f.Read(h,0,8)!=8)throw new IOException("Incomplete MP4");
     ulong size=((ulong)h[0]<<24)|((ulong)h[1]<<16)|((ulong)h[2]<<8)|h[3];int header=8;string type=System.Text.Encoding.ASCII.GetString(h,4,4);
     if(size==1){var ext=new byte[8];if(f.Read(ext,0,8)!=8)throw new IOException("Incomplete MP4");size=0;foreach(byte b in ext)size=(size<<8)|b;header=16;}
     else if(size==0)size=(ulong)(f.Length-f.Position+8);
     if(size<(ulong)header||size>(ulong)(f.Length-f.Position+header))throw new IOException("Invalid MP4 bounds");
     if(type=="ftyp")ftyp=true;if(type=="moov")moov=true;if(type=="mdat"&&size>(ulong)header)mdat=true;f.Position+=(long)size-header;
    }
    if(!ftyp||!moov||!mdat)throw new IOException("Video not finalized");
   }
  }
  void Saved(string file,bool image){lastFile=file;lastBytes=new FileInfo(file).Length;lastError=null;if(image)savedImages++;else savedVideos++;Log("saved "+(image?"image ":"video ")+Path.GetFileName(file)+" bytes="+lastBytes);WriteState("ready");if(testComplete!=null)testComplete(true,file);}
  void Error(string message,string detail){lastError=detail;Log("error "+message+": "+detail);WriteState("error");if(testComplete!=null)testComplete(false,detail);}
  void Log(string text){try{Directory.CreateDirectory(root);string file=Path.Combine(root,"capture.log");if(File.Exists(file)&&new FileInfo(file).Length>1048576){string old=file+".previous";if(File.Exists(old))File.Delete(old);File.Move(file,old);}File.AppendAllText(file,DateTime.UtcNow.ToString("o")+" "+text+Environment.NewLine);}catch{}}
  void WriteState(string state){
   if(publish==null)return;
   publish(new Dictionary<string,object>{
    {"ok",true},{"status",state},{"recording",video!=null&&!finishing},{"finishing",finishing||publishingVideo},
    {"seconds",video!=null?(int)(DateTime.UtcNow-videoStarted).TotalSeconds:0},
    {"savedImages",savedImages},{"savedVideos",savedVideos},{"lastFile",lastFile==null?"":Path.GetFileName(lastFile)},
    {"lastBytes",lastBytes},{"error",lastError==null?"":"capture-failed"},
    {"limitMinutes",20},{"audio","game-only"},{"scope","client-window"}
   });
  }
  void DisposeStill(){if(still!=null){still.Dispose();still=null;}}
  void DisposeVideo(){if(video!=null){video.Dispose();video=null;}finishing=false;stopQueued=false;pendingVideo=null;finalVideo=null;WriteState(closing?"stopping":"ready");}
  void Tick(){
   if(stopQueued&&VideoReady)StopVideo();
   if(!closing&&!IdentityMatches())BeginClose();
   if(!closing){RefreshWindow();
    if(snapshots.Count>0&&DateTime.UtcNow-shotStarted>TimeSpan.FromSeconds(15)){snapshots.Clear();DisposeStill();Error("Screenshot could not be saved","Capture timeout");}
    if(video!=null&&!finishing&&DateTime.UtcNow-videoStarted>=MaximumRecordingDuration){Log("recording-limit-reached minutes=20");StopVideo();}
    if(video!=null&&!finishing&&DateTime.UtcNow>diskCheck){diskCheck=DateTime.UtcNow.AddSeconds(5);try{if(new DriveInfo(Path.GetPathRoot(pendingVideo)).AvailableFreeSpace<268435456)StopVideo();}catch{}}
   }
   if(video!=null&&!closing)WriteState(finishing?"saving-video":VideoReady?"recording":"starting-video");
   if(!closing&&video==null&&still==null&&publications==0)poll.Stop();
   if(closing&&((video==null&&still==null&&publications==0)||DateTime.UtcNow>closeDeadline)){WriteState("stopped-player-closed");ExitThread();}
  }
  protected override void ExitThreadCore(){
   disposed=true;poll.Stop();poll.Dispose();DisposeStill();if(video!=null){video.Stop();video.Dispose();video=null;}dispatcher.Dispose();base.ExitThreadCore();
  }
 }

}
