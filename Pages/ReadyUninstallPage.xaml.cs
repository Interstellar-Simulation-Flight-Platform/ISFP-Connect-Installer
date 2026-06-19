using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace ISFPInstaller;

public partial class ReadyUninstallPage : Page
{
    public ReadyUninstallPage()
    {
        InitializeComponent();
    }

    void Page_Loaded(object sender, RoutedEventArgs e)
    {
        KeepDataCheckBox.IsChecked = MainWindow.KeepUserData;
        TargetLabel.Text = "安装位置: " + MainWindow.TargetDir;
        try
        {
            if (Directory.Exists(MainWindow.TargetDir))
            {
                var size = GetDirectorySize(MainWindow.TargetDir);
                SizeLabel.Text = $"占用空间: {size / 1048576.0:F1} MB";
            }
        }
        catch { SizeLabel.Text = "占用空间: 未知"; }
    }

    void KeepData_Changed(object sender, RoutedEventArgs e)
    {
        MainWindow.KeepUserData = KeepDataCheckBox.IsChecked == true;
    }

    static long GetDirectorySize(string dir)
    {
        long size = 0;
        foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
            try { size += new FileInfo(f).Length; } catch { }
        return size;
    }
}
