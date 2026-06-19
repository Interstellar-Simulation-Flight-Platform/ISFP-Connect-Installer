using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ISFPInstaller;

public partial class MainWindow : Window
{
    private int _currentIndex;
    private readonly Type[] _pages;

    public static string TargetDir { get; set; } = "C:\\Program Files\\ISFP-Connect";
    public static MainWindow? Instance { get; private set; }
    public static long RequiredSize { get; private set; }
    public static bool CreateDesktopShortcut { get; set; } = true;
    public static bool CreateStartMenuShortcut { get; set; } = true;
    public static bool CreateTaskbarShortcut { get; set; } = false;
    public static bool LicenseAccepted { get; set; }
    public static bool KeepUserData { get; set; } = true;
    static bool _versionsMatch;

    public enum InstallerMode { Install, Modify, Uninstall }
    public static InstallerMode CurrentMode = InstallerMode.Install;

    public MainWindow()
    {
        InitializeComponent();
        Instance = this;

        // 计算嵌入数据大小 + installer 自身（复制到安装目录）
        try
        {
            var zipData = InstallPage.ExtractEmbeddedZip(Environment.ProcessPath!);
            if (zipData != null)
            {
                using var ms = new System.IO.MemoryStream(zipData);
                using var archive = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Read);
                long total = 0;
                foreach (var e in archive.Entries)
                    total += e.Length;
                // 加上 installer 自身的大小
                total += new System.IO.FileInfo(Environment.ProcessPath!).Length;
                RequiredSize = total;
            }
        }
        catch { RequiredSize = 0; }
        _pages = new Type[] { typeof(WelcomePage), typeof(ModePage), typeof(ChangelogPage),
                              typeof(LicensePage), typeof(OptionsPage), typeof(TargetPage),
                              typeof(ReadyPage), typeof(InstallPage), typeof(ReadyUninstallPage),
                              typeof(UninstallPage), typeof(FinishedPage) };
        NavigateTo(0);
    }

    void GetNextPageIndex(int current, out int next)
    {
        next = current + 1; // default: next in array

        if (current == 1) // ModePage
        {
            if (CurrentMode == InstallerMode.Install)
                next = Array.IndexOf(_pages, typeof(LicensePage));
            else if (CurrentMode == InstallerMode.Modify)
                next = _versionsMatch
                    ? Array.IndexOf(_pages, typeof(OptionsPage))
                    : Array.IndexOf(_pages, typeof(ChangelogPage));
            else // Uninstall
                next = Array.IndexOf(_pages, typeof(ReadyUninstallPage));
        }
        else if (current == Array.IndexOf(_pages, typeof(ChangelogPage)))
        {
            next = Array.IndexOf(_pages, typeof(OptionsPage));
        }
        else if (current == Array.IndexOf(_pages, typeof(OptionsPage)) && CurrentMode == InstallerMode.Modify)
        {
            // 修改模式：选项页 → 准备安装（跳过许可和路径）
            next = Array.IndexOf(_pages, typeof(ReadyPage));
        }
    }

    void NavigateTo(int index)
    {
        try
        {
            _currentIndex = index;
            var page = (Page)Activator.CreateInstance(_pages[index])!;
            MainFrame.Content = page;
        }
        catch (Exception ex)
        {
            var inner = ex.InnerException ?? ex;
            MessageBox.Show($"页面加载失败: {inner.Message}\n\n{inner.GetType().Name}\n{inner.StackTrace}",
                "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        BackBtn.IsEnabled = index > 0 && index < _pages.Length - 2;

        // 安装页/卸载页隐藏按钮
        if (index == Array.IndexOf(_pages, typeof(InstallPage)) ||
            index == Array.IndexOf(_pages, typeof(UninstallPage)))
        {
            NextBtn.Visibility = Visibility.Collapsed;
            BackBtn.Visibility = Visibility.Collapsed;
            CancelBtn.IsEnabled = false;
        }
        else
        {
            NextBtn.Visibility = Visibility.Visible;
            BackBtn.Visibility = Visibility.Visible;
            CancelBtn.IsEnabled = true;
        }

        NextBtn.Content = index == Array.IndexOf(_pages, typeof(ReadyPage)) ? "安装" :
                          index == Array.IndexOf(_pages, typeof(ReadyUninstallPage)) ? "卸载" :
                          index == Array.IndexOf(_pages, typeof(FinishedPage)) ? "完成" : "下一步 →";

        // 完成页隐藏取消和上一步；安装/卸载页保持上一步隐藏
        if (index == Array.IndexOf(_pages, typeof(FinishedPage)))
        {
            CancelBtn.Visibility = Visibility.Collapsed;
            BackBtn.Visibility = Visibility.Collapsed;
        }
        else if (index == Array.IndexOf(_pages, typeof(InstallPage)) ||
                 index == Array.IndexOf(_pages, typeof(UninstallPage)))
        {
            CancelBtn.Visibility = Visibility.Visible;
            CancelBtn.IsEnabled = false;
            // BackBtn 已在上方隐藏，不覆盖
        }
        else
        {
            CancelBtn.Visibility = Visibility.Visible;
            BackBtn.Visibility = Visibility.Visible;
        }

        NextBtn.IsEnabled = index switch
        {
            _ when index == Array.IndexOf(_pages, typeof(LicensePage)) => LicenseAccepted,
            _ when index == Array.IndexOf(_pages, typeof(TargetPage)) => !string.IsNullOrWhiteSpace(TargetDir),
            _ => true
        };
    }

    public void GoNext()
    {
        if (_currentIndex >= Array.IndexOf(_pages, typeof(FinishedPage))) return;
        int next;
        GetNextPageIndex(_currentIndex, out next);
        if (next == Array.IndexOf(_pages, typeof(InstallPage)) ||
            next == Array.IndexOf(_pages, typeof(UninstallPage)))
        {
            NextBtn.Visibility = Visibility.Collapsed;
            BackBtn.IsEnabled = false;
            CancelBtn.IsEnabled = false;
        }
        NavigateTo(next);
    }

    public void GoBack()
    {
        if (_currentIndex <= 0) return;

        // Determine previous page based on mode
        int prev = _currentIndex - 1;
        if (_currentIndex == Array.IndexOf(_pages, typeof(ChangelogPage)))
            prev = Array.IndexOf(_pages, typeof(ModePage));
        else if (_currentIndex == Array.IndexOf(_pages, typeof(OptionsPage)) && CurrentMode == InstallerMode.Modify)
            prev = _versionsMatch
                ? Array.IndexOf(_pages, typeof(ModePage))
                : Array.IndexOf(_pages, typeof(ChangelogPage));
        else if (_currentIndex == Array.IndexOf(_pages, typeof(LicensePage)))
            prev = Array.IndexOf(_pages, typeof(ModePage));
        else if (_currentIndex == Array.IndexOf(_pages, typeof(ReadyUninstallPage)))
            prev = Array.IndexOf(_pages, typeof(ModePage));
        else if (_currentIndex == Array.IndexOf(_pages, typeof(ReadyPage)) && CurrentMode == InstallerMode.Modify)
            prev = Array.IndexOf(_pages, typeof(OptionsPage));

        NavigateTo(prev);
    }

    public void SetNextEnabled(bool enabled) => NextBtn.IsEnabled = enabled;
    public void InstallComplete() => CancelBtn.IsEnabled = true;

    public void NavigateToNext()
    {
        var finishIdx = Array.IndexOf(_pages, typeof(FinishedPage));
        NavigateTo(finishIdx);
    }

    public static System.Threading.CancellationTokenSource? InstallCts;

    // 卸载清理批处理信息
    static string? _uninstallBatPath;

    public static void PrepareUninstallCleanup(string targetDir, string? selfPath, bool keepData)
    {
        var batPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "uninst_isp_cleanup.bat");
        var selfDir = selfPath != null ? System.IO.Path.GetDirectoryName(selfPath) : null;
        var cmds = new System.Text.StringBuilder();
        cmds.AppendLine("@echo off");
        cmds.AppendLine("cd /d \"C:\\\"");
        cmds.AppendLine("timeout /t 2 /nobreak >nul");

        // 删除 installer.exe
        if (selfPath != null && System.IO.File.Exists(selfPath))
            cmds.AppendLine($"del /f /q \"{selfPath}\" 2>nul");

        // 如果没有保留 data，且 targetDir 已无子文件，删除它
        if (!keepData && System.IO.Directory.Exists(targetDir))
            cmds.AppendLine($"rd /s /q \"{targetDir}\" 2>nul");

        // 删除 installer.exe 的父目录（如果不同于 targetDir 且不是根目录）
        if (selfDir != null && System.IO.Directory.Exists(selfDir) &&
            !selfDir.Equals(targetDir, System.StringComparison.OrdinalIgnoreCase))
        {
            var root = System.IO.Path.GetPathRoot(selfDir) ?? "";
            if (!selfDir.Equals(root, System.StringComparison.OrdinalIgnoreCase))
                cmds.AppendLine($"rd /s /q \"{selfDir}\" 2>nul");
        }

        cmds.AppendLine($"del /f /q \"{batPath}\" 2>nul");
        System.IO.File.WriteAllText(batPath, cmds.ToString());
        _uninstallBatPath = batPath;
    }

    public void SetInstallCancellable(bool canCancel, System.Threading.CancellationTokenSource? cts)
    {
        InstallCts = cts;
        CancelBtn.IsEnabled = canCancel;
        if (canCancel)
            CancelBtn.Content = "取消安装";
        else
            CancelBtn.Content = "取消";
    }

    public void FinishInstall()
    {
        if (CurrentMode == InstallerMode.Uninstall && _uninstallBatPath != null)
        {
            // 启动后台清理批处理（等本进程退出后执行）
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c \"{_uninstallBatPath}\"",
                    WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden,
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WorkingDirectory = System.IO.Path.GetTempPath()
                });
            }
            catch { }
        }
        else if (CurrentMode == InstallerMode.Install && MainFrame.Content is FinishedPage fp && fp.ShouldLaunch)
        {
            try
            {
                var exe = System.IO.Path.Combine(TargetDir, "ISFP-Connect.exe");
                if (System.IO.File.Exists(exe))
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = exe,
                        WorkingDirectory = TargetDir,
                        UseShellExecute = true,
                        Verb = "runas"
                    });
            }
            catch { }
        }
        Close();
    }

    public static void LoadTargetDirFromRegistry()
    {
        try
        {
            using var rk = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ISFP-Connect");
            if (rk != null)
            {
                var dir = rk.GetValue("InstallLocation") as string;
                if (dir != null) TargetDir = dir;
            }
        }
        catch { }
    }

    static bool CheckVersionsMatch()
    {
        try
        {
            // 读取安装器中嵌入的 version.json
            var zipData = InstallPage.ExtractEmbeddedZip(Environment.ProcessPath!);
            if (zipData == null) return true; // 没有嵌入数据，视为一致
            int installerVersionCode = 0;
            using (var ms = new System.IO.MemoryStream(zipData))
            using (var archive = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Read))
            {
                var entry = archive.GetEntry("version.json");
                if (entry != null)
                {
                    using var reader = new System.IO.StreamReader(entry.Open());
                    var json = reader.ReadToEnd();
                    using var doc = System.Text.Json.JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("version_code", out var vc))
                        installerVersionCode = vc.GetInt32();
                }
            }

            // 读取已安装版本的 version.json
            var installedPath = System.IO.Path.Combine(TargetDir, "version.json");
            if (!System.IO.File.Exists(installedPath)) return false;
            var installedJson = System.IO.File.ReadAllText(installedPath);
            using var doc2 = System.Text.Json.JsonDocument.Parse(installedJson);
            int installedVersionCode = doc2.RootElement.TryGetProperty("version_code", out var iv)
                ? iv.GetInt32() : 0;

            return installerVersionCode == installedVersionCode;
        }
        catch { return true; }
    }

    void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    void MinBtn_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();
    void BackBtn_Click(object sender, RoutedEventArgs e) => GoBack();

    void NextBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_currentIndex == Array.IndexOf(_pages, typeof(FinishedPage)))
        {
            FinishInstall();
            return;
        }

        // 模式选择页：卸载模式启动安装目录下的安装程序执行卸载
        if (_currentIndex == Array.IndexOf(_pages, typeof(ModePage)) && MainFrame.Content is ModePage mp)
        {
            if (mp.IsInstallMode) CurrentMode = InstallerMode.Install;
            else if (mp.IsModifyMode)
            {
                CurrentMode = InstallerMode.Modify;
                LoadTargetDirFromRegistry();
                _versionsMatch = CheckVersionsMatch();
            }
            else if (mp.IsUninstallMode)
            {
                LoadTargetDirFromRegistry();
                CurrentMode = InstallerMode.Uninstall;
            }
        }

        GoNext();
    }

    void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        if (InstallCts != null)
        {
            try { InstallCts.Cancel(); } catch { }
            CancelBtn.IsEnabled = false;
        }
        else
        {
            Close();
        }
    }

    public void ShowErrorUI()
    {
        BackBtn.Visibility = Visibility.Collapsed;
        CancelBtn.Visibility = Visibility.Collapsed;
        NextBtn.Visibility = Visibility.Visible;
        NextBtn.Content = "完成";
        NextBtn.Click -= NextBtn_Click;
        NextBtn.Click += (_, _) => Close();
    }
}
