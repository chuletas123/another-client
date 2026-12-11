using System;using System.Collections.Generic;using System.IO;using System.Runtime.InteropServices;
namespace AnotherClient.Discord {
 internal static class MusicWindowGuard {
  [DllImport("user32.dll")]static extern bool IsIconic(IntPtr window);
  internal static bool Suppressed(int pid) {
   try{using(var process=System.Diagnostics.Process.GetProcessById(pid)){process.Refresh();return process.HasExited||(process.MainWindowHandle!=IntPtr.Zero&&IsIconic(process.MainWindowHandle));}}catch{return true;}
  }
 }
 internal interface IMusicVoice:IDisposable {void Gain(double volume);void Play();void Pause();}
 internal sealed class MusicVoice:IMusicVoice {
  [StructLayout(LayoutKind.Sequential,Pack=2)]struct Format {internal ushort tag,channels;internal uint rate,average;internal ushort align,bits,extra;}
  [StructLayout(LayoutKind.Sequential)]struct Header {internal IntPtr data;internal uint length,recorded;internal UIntPtr user;internal uint flags,loops;internal IntPtr next;internal UIntPtr reserved;}
  [DllImport("winmm.dll")]static extern uint waveOutOpen(out IntPtr handle,uint device,ref Format format,IntPtr callback,IntPtr instance,uint flags);
  [DllImport("winmm.dll")]static extern uint waveOutPrepareHeader(IntPtr h,IntPtr header,uint size);
  [DllImport("winmm.dll")]static extern uint waveOutWrite(IntPtr h,IntPtr header,uint size);
  [DllImport("winmm.dll")]static extern uint waveOutPause(IntPtr h);
  [DllImport("winmm.dll")]static extern uint waveOutRestart(IntPtr h);
  [DllImport("winmm.dll")]static extern uint waveOutReset(IntPtr h);
  [DllImport("winmm.dll")]static extern uint waveOutUnprepareHeader(IntPtr h,IntPtr header,uint size);
  [DllImport("winmm.dll")]static extern uint waveOutClose(IntPtr h);
  [DllImport("winmm.dll")]static extern uint waveOutSetVolume(IntPtr h,uint volume);
  IntPtr handle,header;GCHandle pinned;bool queued,prepared;readonly uint headerSize=(uint)Marshal.SizeOf(typeof(Header));
  static void Check(uint value){if(value!=0)throw new InvalidOperationException("Menu audio device error "+value);}
  internal MusicVoice(byte[] wave) {
   int offset,length;Validate(wave,out offset,out length);
   try {
    var format=new Format{tag=1,channels=1,rate=22050,average=44100,align=2,bits=16};
    Check(waveOutOpen(out handle,UInt32.MaxValue,ref format,IntPtr.Zero,IntPtr.Zero,0));
    pinned=GCHandle.Alloc(wave,GCHandleType.Pinned);header=Marshal.AllocHGlobal((int)headerSize);
    var value=new Header{data=IntPtr.Add(pinned.AddrOfPinnedObject(),offset),length=(uint)length,flags=4|8,loops=UInt32.MaxValue};
    Marshal.StructureToPtr(value,header,false);Check(waveOutPrepareHeader(handle,header,headerSize));prepared=true;
   }catch{Dispose();throw;}
  }
  internal static void Validate(byte[] wave,out int offset,out int length) {
   offset=length=0;
   if(wave==null||wave.Length<44||wave.Length>12*1024*1024||Text(wave,0)!="RIFF"||Text(wave,8)!="WAVE")throw new InvalidDataException("Invalid menu PCM");
   bool format=false;
   for(int at=12;at+8<=wave.Length;) {
    uint raw=BitConverter.ToUInt32(wave,at+4);if(raw>Int32.MaxValue||at+8L+raw>wave.Length)throw new InvalidDataException("Invalid PCM chunk");int count=(int)raw;
    if(Text(wave,at)=="fmt ")format=count>=16&&BitConverter.ToUInt16(wave,at+8)==1&&BitConverter.ToUInt16(wave,at+10)==1&&BitConverter.ToInt32(wave,at+12)==22050&&BitConverter.ToInt32(wave,at+16)==44100&&BitConverter.ToUInt16(wave,at+20)==2&&BitConverter.ToUInt16(wave,at+22)==16;
    if(Text(wave,at)=="data"){offset=at+8;length=count;}
    at+=8+count+(count&1);
   }
   if(!format||length<44100||length%2!=0)throw new InvalidDataException("Unsupported menu PCM");
  }
  static string Text(byte[] b,int at){return System.Text.Encoding.ASCII.GetString(b,at,4);}
  public void Gain(double value){uint gain=(uint)Math.Round(Math.Max(0,Math.Min(1,value))*65535);Check(waveOutSetVolume(handle,gain|(gain<<16)));}
  public void Play(){if(!queued){Check(waveOutWrite(handle,header,headerSize));queued=true;}else Check(waveOutRestart(handle));}
  public void Pause(){if(handle!=IntPtr.Zero)Check(waveOutPause(handle));}
  public void Dispose(){
   if(handle!=IntPtr.Zero){waveOutReset(handle);if(prepared&&header!=IntPtr.Zero)waveOutUnprepareHeader(handle,header,headerSize);waveOutClose(handle);handle=IntPtr.Zero;}
   if(header!=IntPtr.Zero){Marshal.FreeHGlobal(header);header=IntPtr.Zero;}
   if(pinned.IsAllocated)pinned.Free();queued=prepared=false;
  }
 }
 internal sealed class MenuMusicPlayer:IDisposable {
  readonly object gate=new object();readonly Func<IMusicVoice> create;IMusicVoice voice;bool playing;long lastAt,lastSequence;
  internal static readonly MenuMusicPlayer Shared=new MenuMusicPlayer(()=>new MusicVoice(EmbeddedAudio.ReadResource("AnotherClient.MenuMusic.Encrypted")));
  internal MenuMusicPlayer(Func<IMusicVoice> factory){create=factory;}
  internal Dictionary<string,object> Handle(Dictionary<string,object> data,bool inGame) {
   object mode,atValue,seqValue,volumeValue;
   if(data==null||!data.TryGetValue("mode",out mode)||!(mode is string)||!data.TryGetValue("eventAt",out atValue)||!data.TryGetValue("sequence",out seqValue)||!data.TryGetValue("volume",out volumeValue))return null;
   string command=(string)mode;if(command!="play"&&command!="pause"&&command!="stop")return null;
   double at,sequence,volume;
   try{at=Convert.ToDouble(atValue);sequence=Convert.ToDouble(seqValue);volume=Convert.ToDouble(volumeValue);}catch{return null;}
   if(Double.IsNaN(at)||Double.IsInfinity(at)||at<=0||at!=Math.Floor(at)||Double.IsNaN(sequence)||Double.IsInfinity(sequence)||sequence<=0||sequence!=Math.Floor(sequence)||Double.IsNaN(volume)||Double.IsInfinity(volume)||volume<0||volume>1)return null;
   lock(gate) {
    if(at<lastAt||(at==lastAt&&sequence<=lastSequence))return Reply(false,true);
    lastAt=(long)at;lastSequence=(long)sequence;
    if(command=="stop"){CloseVoice();return Reply(false,false);}
    if(command=="pause"||volume==0||inGame){if(voice!=null)voice.Pause();playing=false;return Reply(false,false);}
    if(voice==null)voice=create();voice.Gain(volume);if(!playing){voice.Play();playing=true;}return Reply(true,false);
   }
  }
  Dictionary<string,object> Reply(bool active,bool ignored){return new Dictionary<string,object>{{"ok",true},{"playing",active},{"ignored",ignored},{"engine","WindowsWaveOut"}};}
  internal void Suspend(){lock(gate){if(voice!=null)voice.Pause();playing=false;}}
  void CloseVoice(){if(voice!=null){voice.Dispose();voice=null;}playing=false;}
  public void Dispose(){lock(gate){CloseVoice();}}
 }
}
