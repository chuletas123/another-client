using System;using System.Diagnostics;using AnotherClient.Discord;
class MusicWindowTests {
 static void Check(bool ok){if(!ok)throw new Exception("Window audio regression");}
 static void Main(){var root=new IntPtr(123);var state=new MusicWindowPolicy{Window=root};
  Check(!state.Apply(0x8001,new IntPtr(456),0,0));Check(!state.Hidden);
  Check(!state.Apply(0x8001,root,-4,0));Check(!state.Apply(0x8001,root,0,1));
  var watch=Stopwatch.StartNew();Check(state.Apply(0x8003,root,0,0));Check(watch.ElapsedMilliseconds<50&&state.Hidden);
  Check(!state.Apply(0x8003,root,0,0));Check(!state.Apply(0x8002,root,0,0)&&!state.Hidden);
  Check(state.Apply(0x16,root,0,0)&&state.Minimized);Check(!state.Apply(0x16,root,0,0));
  Check(!state.Apply(0x17,root,0,0)&&!state.Minimized);Check(state.Apply(0x8001,root,0,0)&&state.Hidden);
  Check(!state.Apply(0x8001,IntPtr.Zero,0,0));
  Console.WriteLine("PASS: owned root HWND only; hide/destroy/minimize silence immediately, duplicate and child events ignored, restore resets state.");
 }
}
