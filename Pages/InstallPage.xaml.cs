using System;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace ISFPInstaller;

public partial class InstallPage : Page
{
    private bool _started;
    private CancellationTokenSource? _cts;
    static readonly byte[] ZipStartMarker = System.Text.Encoding.UTF8.GetBytes("ISFP_ZIP_START");
    static readonly byte[] ZipEndMarker = System.Text.Encoding.UTF8.GetBytes("ISFP_ZIP_END");

    public InstallPage()
    {
        InitializeComponent();
        Loaded += (_, _) => { if (!_started) { _started = true; Install(); } };
    }

    async void Install()
    {
        _cts = new CancellationTokenSource();
        MainWindow.Instance?.SetInstallCancellable(true, _cts);

        try
        {
            var targetDir = MainWindow.TargetDir;
            var exePath = Environment.ProcessPath!;

            Dispatcher.Invoke(() => StatusText.Text = "正在解压程序文件...");

            var zipData = await Task.Run(() => ExtractEmbeddedZip(exePath));
            if (zipData == null)
                throw new Exception("未找到嵌入的程序数据，安装文件可能已损坏。");

            // Count entries on background thread
            var total = await Task.Run(() =>
            {
                using var archive = new ZipArchive(new MemoryStream(zipData), ZipArchiveMode.Read);
                var n = 0;
                foreach (var e in archive.Entries)
                    if (e.Length > 0) n++;
                return n;
            });

            // Extract on background thread
            await Task.Run(() =>
            {
                using var archive = new ZipArchive(new MemoryStream(zipData), ZipArchiveMode.Read);
                var count = 0;

                foreach (var entry in archive.Entries)
                {
                    _cts.Token.ThrowIfCancellationRequested();

                    if (entry.Length > 0)
                    {
                        var dest = Path.Combine(targetDir, entry.FullName);
                        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                        entry.ExtractToFile(dest, true);
                    }

                    count++;
                    var pct = (int)(count * 100.0 / total);
                    Dispatcher.Invoke(() =>
                    {
                        ProgressBar.Value = pct;
                        DetailText.Text = $"({count}/{total}) {entry.FullName}";
                    });
                }
            }, _cts.Token);

            // 更新 config.ini 中的版本信息（从 version.json 读取）
            await Task.Run(() => UpdateConfigVersion(targetDir), _cts.Token);

            Dispatcher.Invoke(() => StatusText.Text = "正在创建快捷方式...");
            await Task.Run(() => CreateShortcuts(targetDir), _cts.Token);

            Dispatcher.Invoke(() => StatusText.Text = "正在注册到系统...");
            await Task.Run(() => RegisterUninstall(targetDir), _cts.Token);

            Dispatcher.Invoke(() =>
            {
                ProgressBar.Value = 100;
                StatusText.Text = "安装完成！";
                DetailText.Text = "所有文件已成功复制。";
                MainWindow.Instance?.SetInstallCancellable(false, null);
            });
            await Task.Delay(1500);
            Dispatcher.Invoke(() => MainWindow.Instance?.NavigateToNext());
        }
        catch (OperationCanceledException)
        {
            // 用户取消，清理已安装的文件
            await Task.Run(() => Cleanup(MainWindow.TargetDir));
            Dispatcher.Invoke(() =>
            {
                var win = Window.GetWindow(this);
                if (win != null)
                {
                    var frame = win.FindName("MainFrame") as ContentControl;
                    if (frame != null)
                        frame.Content = new ErrorPage("安装已取消", "相应数据已清理,原因:用户取消了安装!");
                    MainWindow.Instance?.ShowErrorUI();
                }
            });
        }
        catch (Exception ex)
        {
            await Task.Run(() => Cleanup(MainWindow.TargetDir));
            Dispatcher.Invoke(() =>
            {
                var win = Window.GetWindow(this);
                if (win != null)
                {
                    var frame = win.FindName("MainFrame") as ContentControl;
                    if (frame != null)
                        frame.Content = new ErrorPage("安装过程中发生错误", "相应数据已清理,原因:" + ex.Message);
                    MainWindow.Instance?.ShowErrorUI();
                }
            });
        }
    }

    static void Cleanup(string targetDir)
    {
        // 删除安装目录
        if (Directory.Exists(targetDir))
            try { Directory.Delete(targetDir, true); } catch { }

        // 删除桌面快捷方式
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        var lnk = Path.Combine(desktop, "ISFP-Connect.lnk");
        if (System.IO.File.Exists(lnk))
            try { System.IO.File.Delete(lnk); } catch { }

        // 删除开始菜单快捷方式
        var startMenu = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Microsoft", "Windows", "Start Menu", "Programs", "ISFP-Connect");
        if (Directory.Exists(startMenu))
            try { Directory.Delete(startMenu, true); } catch { }

        // 删除注册表卸载信息
        try
        {
            var key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ISFP-Connect";
            using var rk = Registry.LocalMachine.OpenSubKey(key, true);
            if (rk != null) Registry.LocalMachine.DeleteSubKeyTree(key);
        }
        catch { }

        // 删除安装程序副本
        var installerExe = Path.Combine(targetDir, "ISFP-Connect-Installer.exe");
        if (System.IO.File.Exists(installerExe))
            try { System.IO.File.Delete(installerExe); } catch { }
    }

    public static byte[]? ExtractEmbeddedZip(string exePath)
    {
        var data = File.ReadAllBytes(exePath);
        var startMark = ZipStartMarker;
        var endMark = ZipEndMarker;

        int endPos = -1;
        for (int i = data.Length - endMark.Length; i >= 0; i--)
        {
            bool found = true;
            for (int j = 0; j < endMark.Length; j++)
                if (data[i + j] != endMark[j]) { found = false; break; }
            if (found) { endPos = i; break; }
        }
        if (endPos < 0) return null;

        int startPos = -1;
        for (int i = endPos - 1; i >= 0; i--)
        {
            bool found = true;
            for (int j = 0; j < startMark.Length; j++)
                if (data[i + j] != startMark[j]) { found = false; break; }
            if (found) { startPos = i + startMark.Length; break; }
        }
        if (startPos < 0) return null;

        var zipBytes = new byte[endPos - startPos];
        Array.Copy(data, startPos, zipBytes, 0, zipBytes.Length);
        return zipBytes;
    }

    void CreateShortcuts(string targetDir)
    {
        var exePath = Path.Combine(targetDir, "ISFP-Connect.exe");

        if (MainWindow.CreateDesktopShortcut)
        {
            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            CreateShortcut(desktop, "ISFP-Connect.lnk", exePath, targetDir);
        }

        if (MainWindow.CreateStartMenuShortcut)
        {
            var startMenu = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Microsoft", "Windows", "Start Menu", "Programs", "ISFP-Connect");
            Directory.CreateDirectory(startMenu);
            CreateShortcut(startMenu, "ISFP-Connect.lnk", exePath, targetDir);
        }
    }

    static void CreateShortcut(string folder, string name, string target, string workDir)
    {
        var t = Type.GetTypeFromCLSID(new Guid("72C24DD5-D70A-438B-8A42-98424B88AFB8"));
        if (t == null) return;
        dynamic shell = Activator.CreateInstance(t)!;
        try
        {
            var shortcut = shell.CreateShortcut(Path.Combine(folder, name));
            shortcut.TargetPath = target;
            shortcut.WorkingDirectory = workDir;
            shortcut.Save();
        }
        finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell); }
    }

    static void RegisterUninstall(string targetDir)
    {
        var key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ISFP-Connect";

        // 复制安装程序自身为卸载程序
        try
        {
            var self = Environment.ProcessPath;
            if (self != null)
            {
                var installerExe = Path.Combine(targetDir, "ISFP-Connect-Installer.exe");
                System.IO.File.Copy(self, installerExe, true);
            }
        }
        catch { }

        var installerExePath = Path.Combine(targetDir, "ISFP-Connect-Installer.exe");
        using var rk = Registry.LocalMachine.CreateSubKey(key);
        if (rk == null) return;
        rk.SetValue("DisplayName", "ISFP-Connect");
        rk.SetValue("DisplayVersion", "1.4.10");
        rk.SetValue("Publisher", "Interstellar Simulation Flight Platform");
        rk.SetValue("DisplayIcon", Path.Combine(targetDir, "ISFP-Connect.exe"));
        rk.SetValue("InstallLocation", targetDir);
        rk.SetValue("UninstallString", $"\"{installerExePath}\" /uninstall");
        rk.SetValue("NoModify", 1);
    }

    /// <summary>
    /// 从 version.json 读取版本信息，写入 data/config.ini 的 [General] 节
    /// </summary>
    static void UpdateConfigVersion(string targetDir)
    {
        try
        {
            var versionJsonPath = Path.Combine(targetDir, "version.json");
            var configIniPath = Path.Combine(targetDir, "data", "config.ini");

            if (!File.Exists(versionJsonPath))
                return;

            var jsonText = File.ReadAllText(versionJsonPath);
            using var doc = JsonDocument.Parse(jsonText);
            var root = doc.RootElement;

            string? version = null;
            int? versionCode = null;

            if (root.TryGetProperty("version", out var v))
                version = v.GetString();
            if (root.TryGetProperty("version_code", out var vc) && vc.TryGetInt32(out var vcInt))
                versionCode = vcInt;

            if (version == null && versionCode == null)
                return;

            // 读取 config.ini
            if (!File.Exists(configIniPath))
                return;

            var lines = File.ReadAllLines(configIniPath);
            bool inGeneral = false;

            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();

                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    inGeneral = line.Equals("[General]", StringComparison.OrdinalIgnoreCase);
                    continue;
                }

                if (!inGeneral)
                    continue;

                if (version != null && line.StartsWith("version=", StringComparison.OrdinalIgnoreCase))
                {
                    lines[i] = "version=" + version;
                }
                else if (versionCode.HasValue && line.StartsWith("version_code=", StringComparison.OrdinalIgnoreCase))
                {
                    lines[i] = "version_code=" + versionCode.Value;
                }
            }

            File.WriteAllLines(configIniPath, lines);
        }
        catch { /* 非致命: 不阻断安装 */ }
    }
}
