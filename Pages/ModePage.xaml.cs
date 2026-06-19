using System;
using System.Windows.Controls;
using Microsoft.Win32;

namespace ISFPInstaller;

public partial class ModePage : Page
{
    public ModePage()
    {
        InitializeComponent();
        Loaded += (_, _) => CheckRegistry();
    }

    void CheckRegistry()
    {
        bool installed = false;
        try
        {
            using var rk = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ISFP-Connect");
            installed = rk != null;
        }
        catch { }

        InstallMode.IsChecked = !installed;
        InstallMode.IsEnabled = !installed;
        ModifyMode.IsChecked = installed;
        ModifyMode.IsEnabled = installed;
        UninstallMode.IsEnabled = installed;
        if (installed) UninstallMode.IsChecked = false;
    }

    public bool IsInstallMode => InstallMode.IsChecked == true;
    public bool IsModifyMode => ModifyMode.IsChecked == true;
    public bool IsUninstallMode => UninstallMode.IsChecked == true;
}
