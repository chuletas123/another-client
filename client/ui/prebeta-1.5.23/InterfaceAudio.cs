using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace AnotherClient.Discord
{
    // Original PCM clips are embedded. One native asynchronous voice and no
    // idle worker, extracted audio, account state or remote media request.
    internal sealed class InterfaceAudio : IDisposable
    {
        [DllImport("winmm.dll", EntryPoint="PlaySoundW", SetLastError=true)]
        private static extern bool PlaySound(IntPtr data, IntPtr module, uint flags);
        private readonly Dictionary<string, byte[]> originals = new Dictionary<string, byte[]>();
        private readonly Func<IntPtr,uint,bool> play;
        private readonly Dictionary<string,GCHandle> prepared = new Dictionary<string,GCHandle>();
        private double preparedVolume = -1;
        private long lastAt, lastSequence;
        private readonly object gate = new object();
        internal static readonly InterfaceAudio Shared = new InterfaceAudio(null);
        internal InterfaceAudio(Func<IntPtr,uint,bool> driver)
        {
            play = driver ?? ((data,flags) => PlaySound(data,IntPtr.Zero,flags));
            foreach(string name in new[]{"page","pagegame","retroceder","action"})
            {
                using(var input=new MemoryStream(EmbeddedAudio.ReadResource("AnotherClient.InterfaceAudio."+name)))
                using(var output=new MemoryStream())
                {
                    if(input==null)throw new InvalidDataException("Missing interface audio");
                    input.CopyTo(output);var data=output.ToArray();Validate(data);originals.Add(name,data);
                }
            }
            AppDomain.CurrentDomain.ProcessExit += (sender,args) => Dispose();
        }
        internal static void Validate(byte[] data)
        {
            if(data.Length<44 || data.Length>262144 || Text(data,0)!="RIFF" || Text(data,8)!="WAVE"
                || Text(data,12)!="fmt " || BitConverter.ToInt32(data,16)!=16
                || BitConverter.ToInt16(data,20)!=1 || BitConverter.ToInt16(data,22)!=1
                || BitConverter.ToInt32(data,24)!=48000 || BitConverter.ToInt32(data,28)!=96000
                || BitConverter.ToInt16(data,32)!=2 || BitConverter.ToInt16(data,34)!=16
                || Text(data,36)!="data" || BitConverter.ToInt32(data,40)!=data.Length-44)
                throw new InvalidDataException("Invalid interface PCM clip");
        }
        private static string Text(byte[] b,int offset) { return System.Text.Encoding.ASCII.GetString(b,offset,4); }
        internal static byte[] Scale(byte[] data,double volume)
        {
            byte[] scaled=(byte[])data.Clone();
            for(int i=44;i+1<scaled.Length;i+=2)
            {
                short sample=(short)Math.Round(BitConverter.ToInt16(data,i)*volume);
                scaled[i]=(byte)sample;scaled[i+1]=(byte)(sample>>8);
            }
            return scaled;
        }
        internal Dictionary<string,object> Handle(Dictionary<string,object> payload)
        {
            object commandValue,atValue,sequenceValue;
            string command=payload!=null&&payload.TryGetValue("kind",out commandValue)?commandValue as string:null;
            if(command=="prepare") {
                double warm=1;object requested;
                if(payload.TryGetValue("volume",out requested)) {
                    warm=Convert.ToDouble(requested);
                    if(Double.IsNaN(warm)||Double.IsInfinity(warm)||warm<0||warm>1)return null;
                }
                lock(gate)Prepare(warm);
                return new Dictionary<string,object>{{"ok",true},{"ready",prepared.Count},{"engine","Windows"}};
            }
            if(command==null || (command!="stop"&&!originals.ContainsKey(command))
                || !payload.TryGetValue("eventAt",out atValue)||!payload.TryGetValue("sequence",out sequenceValue))return null;
            long at=Number(atValue),sequence=Number(sequenceValue);
            if(at<=0||sequence<=0)return null;
            double volume=1;object volumeValue;
            if(payload.TryGetValue("volume",out volumeValue))
            {
                if(!(volumeValue is double)&&!(volumeValue is int)&&!(volumeValue is decimal))return null;
                volume=Convert.ToDouble(volumeValue);
                if(Double.IsNaN(volume)||Double.IsInfinity(volume)||volume<0||volume>1)return null;
            }
            lock(gate)
            {
                if(at<lastAt||(at==lastAt&&sequence<=lastSequence))
                    return new Dictionary<string,object>{{"ok",true},{"ignored",true}};
                lastAt=at;lastSequence=sequence;
                if(command=="stop" || volume==0)
                {
                    Stop();return new Dictionary<string,object>{{"ok",true},{"stopped",true}};
                }
                Prepare(volume);
                // PlaySound asynchronously replaces the previous clip itself.
                // Do not synchronously stop/free/reallocate a voice per click.
                bool played=play(prepared[command].AddrOfPinnedObject(),0x0001|0x0002|0x0004);
                long age=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()-at;
                return new Dictionary<string,object>{{"ok",played},{"played",played},{"kind",command},{"engine","Windows"},
                    {"dispatchAgeMs",Math.Max(0,Math.Min(age,60000))}};
            }
        }
        private static long Number(object value)
        {
            if(!(value is long)&&!(value is int)&&!(value is double)&&!(value is decimal))return 0;
            double n=Convert.ToDouble(value);
            return n>=1&&n<=9007199254740991d&&n==Math.Floor(n)?(long)n:0;
        }
        private void Prepare(double volume)
        {
            if(preparedVolume==volume&&prepared.Count==4)return;
            if(prepared.Count>0)Clear();
            try {
                foreach(var item in originals) {
                    double gain=volume*(item.Key=="pagegame"?.45:.55);
                    prepared.Add(item.Key,GCHandle.Alloc(Scale(item.Value,gain),GCHandleType.Pinned));
                }
                preparedVolume=volume;
            } catch {Clear();throw;}
        }
        private void Stop(){play(IntPtr.Zero,0);}
        private void Clear() {
            Stop();foreach(var handle in prepared.Values)if(handle.IsAllocated)handle.Free();
            prepared.Clear();preparedVolume=-1;
        }
        public void Dispose(){lock(gate){Clear();}}
    }
}
