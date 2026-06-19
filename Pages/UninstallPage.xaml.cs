using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace ISFPInstaller;

public partial class UninstallPage : Page
{
    private bool _started;

    public UninstallPage()
    {
        InitializeComponent();
        Loaded += (_, _) => { if (!_started) { _started = true; _ = DoUninstall(); } };
    }

    async Task DoUninstall()
    {
        var targetDir = MainWindow.TargetDir;
        var selfPath = Environment.ProcessPath;
        var keepData = MainWindow.KeepUserData;

        try
        {
            // 1. 删除快捷方式
            Dispatcher.Invoke(() => { StatusText.Text = "正在删除快捷方式..."; ProgressBar.Value = 10; });
            await Task.Run(() =>
            {
                var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                var lnk = Path.Combine(desktop, "ISFP-Connect.lnk");
                if (File.Exists(lnk)) try { File.Delete(lnk); } catch { }

                var sm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Microsoft", "Windows", "Start Menu", "Programs", "ISFP-Connect");
                if (Directory.Exists(sm)) try { Directory.Delete(sm, true); } catch { }
            });

            // 2. 删除注册表
            Dispatcher.Invoke(() => { StatusText.Text = "正在清理注册表..."; ProgressBar.Value = 30; });
            await Task.Run(() =>
            {
                try { Registry.LocalMachine.DeleteSubKeyTree(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ISFP-Connect"); } catch { }
            });

            // 3. 删除 ISFP-Connect 文件（带实时进度）
            await Task.Run(() =>
            {
                if (!Directory.Exists(targetDir)) return;

                // 收集需要删除的条目
                var entries = new System.Collections.Generic.List<string>();
                foreach (var entry in Directory.EnumerateFileSystemEntries(targetDir))
                {
                    // 跳过运行中的 installer.exe
                    if (selfPath != null &&
                        entry.Equals(selfPath, StringComparison.OrdinalIgnoreCase))
                        continue;
                    // 跳过 data 文件夹（保留用户数据）
                    if (keepData)
                    {
                        var name = Path.GetFileName(entry);
                        if (name.Equals("data", StringComparison.OrdinalIgnoreCase))
                            continue;
                    }
                    entries.Add(entry);
                }

                var total = entries.Count;
                if (total == 0) return;

                Dispatcher.Invoke(() =>
                {
                    StatusText.Text = keepData ? "正在保留用户数据,删除其他文件..." : "正在删除程序文件...";
                    ProgressBar.Value = 40;
                });

                for (int i = 0; i < total; i++)
                {
                    var entry = entries[i];
                    var name = Path.GetFileName(entry);

                    try
                    {
                        if (File.Exists(entry))
                            File.Delete(entry);
                        else if (Directory.Exists(entry))
                            Directory.Delete(entry, true);
                    }
                    catch { }

                    var pct = 40 + (int)((i + 1) * 40.0 / total);
                    Dispatcher.Invoke(() =>
                    {
                        ProgressBar.Value = pct;
                        DetailText.Text = $"({i + 1}/{total}) {name}";
                    });
                }
            });

            // 4. 准备后台清理批处理（删除 installer.exe 及父目录，用户点击完成后再启动）
            Dispatcher.Invoke(() =>
            {
                StatusText.Text = "正在准备最终清理...";
                ProgressBar.Value = 85;
            });
            await Task.Run(() =>
            {
                MainWindow.PrepareUninstallCleanup(targetDir, selfPath, keepData);
            });

            // 5. 完成
            Dispatcher.Invoke(() =>
            {
                ProgressBar.Value = 100;
                StatusText.Text = "卸载完成！";
                DetailText.Text = keepData
                    ? "ISFP-Connect 已卸载，用户数据已保留,期待下次与君重逢!"
                    : "ISFP-Connect 已从您的计算机中移除,期待下次与君重逢!";
            });
            await Task.Delay(1500);
            Dispatcher.Invoke(() => MainWindow.Instance?.NavigateToNext());
        }
        catch (Exception ex)
        {
            Dispatcher.Invoke(() =>
            {
                var win = Window.GetWindow(this);
                if (win != null)
                {
                    var frame = win.FindName("MainFrame") as ContentControl;
                    if (frame != null)
                        frame.Content = new ErrorPage("卸载过程中发生错误", ex.Message);
                    MainWindow.Instance?.ShowErrorUI();
                }
            });
        }
    }
}
