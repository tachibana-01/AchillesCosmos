using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace AchillesCosmos;

public partial class App : Application
{
    private EventWaitHandle? wake;
    private RegisteredWaitHandle? registration;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // An in-process host may already have supplied its own studio window.
        if(MainWindow!=null)return;
        wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\AchillesCosmos.Studio.v1",out var first);
        if(!first) { wake.Set();Shutdown();return; }
        try
        {
            var win=new MainWindow();
            MainWindow=win;
            win.Show();
            registration=ThreadPool.RegisterWaitForSingleObject(wake,(_,_)=>Dispatcher.InvokeAsync(win.Restore),null,-1,false);
        }
        catch (Exception ex)
        {
            MessageBox.Show("启动失败，请检查程序文件是否完整。\n"+ex.Message,"AchillesCosmos");
            Shutdown(1);
        }
    }
    protected override void OnExit(ExitEventArgs e)
    {
        registration?.Unregister(null);
        wake?.Dispose();
        base.OnExit(e);
    }
}
