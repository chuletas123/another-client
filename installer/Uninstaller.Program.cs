using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AnotherClient.Installer
{
    internal static class UninstallProgram
    {
        [STAThread]private static int Main(string[] args)
        {
            AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling",false);AppContext.SetSwitch("Switch.System.IO.BlockLongPaths",false);
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Another Client");
            string current=Assembly.GetExecutingAssembly().Location,temporary=null;bool workerValidated=false;
            try{
                if(args.Length==0){
                    if(!String.Equals(Path.GetFullPath(current),SafeFiles.Child(root,"Uninstall.exe"),StringComparison.OrdinalIgnoreCase))throw new IOException("Run Uninstall.exe from your Another Client installation or Windows Installed apps.");
                    temporary=Path.Combine(Path.GetTempPath(),"AnotherClient-Uninstall-"+Guid.NewGuid().ToString("N"));SafeFiles.EnsureDirectory(temporary);
                    string worker=Path.Combine(temporary,"Uninstall.exe");File.Copy(current,worker);
                    using(var self=Process.GetCurrentProcess()){
                        var start=new ProcessStartInfo(worker,"--worker "+self.Id+" "+self.StartTime.ToUniversalTime().Ticks){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=temporary};
                        using(var child=Process.Start(start)){if(child==null)throw new IOException("Windows could not start the uninstaller.");}
                    }
                    return 0;
                }
                int parentId;long parentStarted;
                if(args.Length!=3||args[0]!="--worker"||!Int32.TryParse(args[1],out parentId)||!Int64.TryParse(args[2],out parentStarted))throw new IOException("Unsupported uninstall arguments. Confirmation cannot be skipped.");
                temporary=Path.GetDirectoryName(Path.GetFullPath(current));string expectedParent=Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\','/');
                if(!String.Equals(Path.GetDirectoryName(temporary),expectedParent,StringComparison.OrdinalIgnoreCase)||!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(temporary),"^AnotherClient-Uninstall-[a-f0-9]{32}$")||!String.Equals(Path.GetFileName(current),"Uninstall.exe",StringComparison.OrdinalIgnoreCase))throw new IOException("The temporary uninstaller location is invalid.");
                SafeFiles.NoReparse(temporary);workerValidated=true;
                try{using(var parent=Process.GetProcessById(parentId))if(parent.StartTime.ToUniversalTime().Ticks==parentStarted&&!parent.WaitForExit(10000))throw new IOException("The first uninstaller process did not exit.");}catch(ArgumentException){}
                return Run(root);
            }catch(Exception error){MessageBox.Show("Another Client could not be uninstalled.\n\n"+error.Message,"Another Client",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;}
            finally{
                if(workerValidated)ScheduleCleanup(temporary);
            }
        }
        private static int Run(string root)
        {
            // WinForms MessageBox button captions are localized by Windows.
            // This fixed English dialog always labels its buttons Yes and No.
            if(!Confirm())return 0;
            using(var mutex=new Mutex(false,"Local\\AnotherClient.Installer."+WindowsIdentity.GetCurrent().User.Value)){
                bool acquired=TryAcquire(mutex);
                if(!acquired)throw new IOException("Another Client is installing or updating. Please try again after it finishes.");
                try{
                    using(var form=new Form{Text="Another Client",ClientSize=new Size(430,110),StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ControlBox=false}){
                        var label=new Label{Text="Checking for running components...",AutoSize=true,Left=24,Top=24};
                        var bar=new ProgressBar{Left=24,Top=58,Width=382,Height=20,Minimum=0,Maximum=100,Style=ProgressBarStyle.Marquee};form.Controls.Add(label);form.Controls.Add(bar);Exception failure=null;
                        var state=new UninstallProgressState();state.Report(label.Text,-1);
                        using(var timer=new System.Windows.Forms.Timer{Interval=100}){
                        timer.Tick+=delegate{string message;int percent;state.Read(out message,out percent);label.Text=message;bar.Style=percent<0?ProgressBarStyle.Marquee:ProgressBarStyle.Continuous;if(percent>=0)bar.Value=percent;};
                        form.Shown+=async delegate{
                            timer.Start();
                            try{await Task.Run(()=>{
                                if(UninstallPlan.RunningInside(root))throw new IOException("Please close Another Client before uninstalling it, then try again.");
                                var plan=UninstallPlan.Build(root,count=>state.Report("Finding installed components... "+count,-1));
                                plan.Remove(()=>true,p=>state.Report("Removing Another Client components...",p),()=>{},
                                    (done,total)=>state.Report("Checking component permissions... "+done+" / "+total,-1));
                            });state.Report("Removing Windows shortcuts...",99);UninstallRegistration.Remove(root);}
                            catch(Exception error){failure=error;}finally{form.Close();}
                        };form.ShowDialog();if(failure!=null)throw failure;
                        }
                    }
                    MessageBox.Show(UninstallPlan.Complete,"Another Client",MessageBoxButtons.OK,MessageBoxIcon.Information);return 0;
                }finally{mutex.ReleaseMutex();}
            }
        }
        internal static bool TryAcquire(Mutex mutex)
        {
            try{return mutex.WaitOne(0);}catch(AbandonedMutexException){return true;}
        }
        internal static bool Confirm()
        {
            using(var form=CreateConfirmation())return form.ShowDialog()==DialogResult.Yes;
        }
        internal static Form CreateConfirmation()
        {
            var form=new Form{Text="Uninstall Another Client",ClientSize=new Size(460,178),StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};
                var text=new Label{Text=UninstallPlan.Confirmation,Left=24,Top=22,Width=412,Height=94};
                var yes=new Button{Text="Yes",DialogResult=DialogResult.Yes,Left=258,Top=126,Width=84,Height=28};
                var no=new Button{Text="No",DialogResult=DialogResult.No,Left=352,Top=126,Width=84,Height=28};
                form.Controls.Add(text);form.Controls.Add(yes);form.Controls.Add(no);form.AcceptButton=no;form.CancelButton=no;form.Shown+=delegate{no.Focus();};
                return form;
        }
        private static void ScheduleCleanup(string temporary)
        {
            try{
                string script=Path.Combine(temporary,"Cleanup.ps1");
                using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("AnotherClient.UninstallCleanup"))using(var output=File.Create(script))stream.CopyTo(output);
                using(var self=Process.GetCurrentProcess()){
                    string powershell=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),@"WindowsPowerShell\v1.0\powershell.exe");
                    var start=new ProcessStartInfo(powershell,"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \""+script+"\" -ParentId "+self.Id+" -ParentStarted "+self.StartTime.ToUniversalTime().Ticks+" -CleanupRoot \""+temporary+"\""){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,WorkingDirectory=Path.GetTempPath()};
                    using(var process=Process.Start(start)){}
                }
            }catch{ /* A leftover temporary helper must not undo uninstall or remove any unrelated file. */ }
        }
    }
    internal sealed class UninstallProgressState
    {
        private readonly object gate=new object();private string message;private int percent;
        internal void Report(string value,int completion){lock(gate){message=value;percent=Math.Max(-1,Math.Min(100,completion));}}
        internal void Read(out string value,out int completion){lock(gate){value=message;completion=percent;}}
    }
}
