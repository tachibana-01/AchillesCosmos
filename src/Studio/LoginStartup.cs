using System;
using System.IO;
using System.Security;
using System.Windows;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

namespace AchillesCosmos;

// Read the current user's entry directly. Opening the app never creates an
// entry, repairs a disabled one or writes a second preference to the skin file.
internal sealed class LoginStartup(string executable,
    string keyPath=@"Software\Microsoft\Windows\CurrentVersion\Run")
{
    internal const string Argument="--startup";
    private const string Name="AchillesCosmos";
    private readonly string command=$"\"{executable}\" {Argument}";
    internal enum State { Off, On, OtherCopy, Conflict }

    private State Read(RegistryKey? key)
    {
        object? value=key?.GetValue(Name,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
        if(value==null)return State.Off;
        if(value is not string text)return State.Conflict;
        if(string.Equals(text,command,StringComparison.OrdinalIgnoreCase))return State.On;
        // A portable copy may have moved. Recognize only our own quoted format.
        if(text.StartsWith('"') && text.EndsWith("\\AchillesCosmos.exe\" "+Argument,StringComparison.OrdinalIgnoreCase)
            && text.IndexOf('"',1)==text.Length-Argument.Length-2)return State.OtherCopy;
        return State.Conflict;
    }

    internal State Read()
    {
        using var key=Registry.CurrentUser.OpenSubKey(keyPath);
        return Read(key);
    }

    internal void Set(bool enabled)
    {
        if(enabled && (command.Length>260 || !Path.IsPathFullyQualified(executable) ||
            !Path.GetFileName(executable).Equals("AchillesCosmos.exe",StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("请将程序放在较短的固定路径，并通过 AchillesCosmos.exe 启动。");
        using var key=enabled?Registry.CurrentUser.CreateSubKey(keyPath):Registry.CurrentUser.OpenSubKey(keyPath,true);
        var state=Read(key);
        if(enabled)
        {
            if(state==State.Conflict)throw new InvalidOperationException("已有同名启动项，未覆盖原设置。");
            if(state!=State.On)key!.SetValue(Name,command,RegistryValueKind.String);
        }
        else if(state==State.On)key!.DeleteValue(Name,false);
    }
}

public partial class MainWindow
{
    private readonly LoginStartup loginStartup;
    internal readonly Forms.ToolStripMenuItem trayStartup=new("开机自启动");

    private LoginStartup.State? SyncStartup()
    {
        LoginStartup.State? state;
        try { state=loginStartup.Read(); }
        catch(Exception ex) when(ex is IOException or SecurityException or UnauthorizedAccessException)
        {
            state=null;
        }
        StartupToggle.IsChecked=trayStartup.Checked=state==LoginStartup.State.On;
        StartupToggle.IsEnabled=trayStartup.Enabled=state is not (null or LoginStartup.State.Conflict);
        StartupToggle.ToolTip=trayStartup.ToolTipText=state switch
        {
            null=>"无法读取当前用户的启动项，请检查系统权限。",
            LoginStartup.State.Conflict=>"已有其他同名启动项，未更改 Windows 设置。",
            LoginStartup.State.OtherCopy=>"另一处安装已设置自启动。开启后改用当前程序。",
            _=>"登录 Windows 后自动运行并收至托盘，保留上次的皮肤和暂停状态。"
        };
        return state;
    }

    private void StartupClicked(object sender,RoutedEventArgs e)=>SetStartup(StartupToggle.IsChecked==true);

    private void SetStartup(bool enabled)
    {
        string? error=null;
        try { loginStartup.Set(enabled); }
        catch(InvalidOperationException ex){error=ex.Message;}
        catch(Exception ex) when(ex is IOException or SecurityException or UnauthorizedAccessException)
        {
            error="无法更改开机自启动，请检查 Windows 的启动项权限。";
        }
        var expected=enabled?LoginStartup.State.On:LoginStartup.State.Off;
        if(SyncStartup()!=expected)error??="启动项已变化，请检查 Windows 设置。";
        Notify(error??(enabled?"已开启开机自启动。下次登录 Windows 后将自动收至托盘。":
            "已关闭开机自启动，本次运行不受影响。"));
        if(error!=null && !IsVisible)
            tray.ShowBalloonTip(5000,"AchillesCosmos",error,Forms.ToolTipIcon.Warning);
    }
}
