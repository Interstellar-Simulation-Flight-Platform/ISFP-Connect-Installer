using System;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace ISFPInstaller;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // 检测系统主题并加载对应资源
        LoadTheme(IsSystemDarkMode());

#if ISFP_UNINSTALLER
        // 卸载器固定为卸载模式，从注册表读取安装目录
        ISFPInstaller.MainWindow.CurrentMode = ISFPInstaller.MainWindow.InstallerMode.Uninstall;
        ISFPInstaller.MainWindow.LoadTargetDirFromRegistry();
#else
        // 检查是否以卸载模式运行
        if (e.Args.Any(a => a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase)))
        {
            ISFPInstaller.MainWindow.CurrentMode = ISFPInstaller.MainWindow.InstallerMode.Uninstall;
            ISFPInstaller.MainWindow.LoadTargetDirFromRegistry();
        }
#endif

        ShutdownMode = ShutdownMode.OnMainWindowClose;
        DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            var ex = args.ExceptionObject as Exception;
            MessageBox.Show($"未处理的异常:\n{ex?.Message}\n\n{ex?.StackTrace}",
                "ISFP-Connect 安装程序", MessageBoxButton.OK, MessageBoxImage.Error);
        };
        base.OnStartup(e);
    }

    static bool IsSystemDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int val)
                return val == 0;
        }
        catch { }
        return true; // 默认深色
    }

    void LoadTheme(bool dark)
    {
        var uri = dark
            ? "Styles/DarkTheme.xaml"
            : "Styles/LightTheme.xaml";
        Resources.MergedDictionaries.Add(
            new ResourceDictionary { Source = new Uri(uri, UriKind.Relative) });
    }

    void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var ex = e.Exception.InnerException ?? e.Exception;
        MessageBox.Show($"发生错误:\n{ex.GetType().Name}: {ex.Message}\n\n{ex.StackTrace}",
            "ISFP-Connect 安装程序", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
