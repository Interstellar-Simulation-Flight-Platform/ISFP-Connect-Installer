using System.Windows;
using System.Windows.Controls;

namespace ISFPInstaller;

public partial class TargetPage : Page
{
    public TargetPage()
    {
        InitializeComponent();
        PathBox.Text = MainWindow.TargetDir;
        var size = MainWindow.RequiredSize;
        if (size > 0)
            SpaceLabel.Text = $"所需空间: {size / 1048576.0:F0} MB";
        else
            SpaceLabel.Text = "所需空间: 计算中...";
    }

    static string EnsureInstallDir(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return path;
        var name = System.IO.Path.GetFileName(path);
        if (!name.Contains("ISFP-Connect", System.StringComparison.OrdinalIgnoreCase))
            path = System.IO.Path.Combine(path, "ISFP-Connect");
        return path;
    }

    void Path_Changed(object sender, TextChangedEventArgs e)
    {
        MainWindow.TargetDir = PathBox.Text;
        MainWindow.Instance?.SetNextEnabled(!string.IsNullOrWhiteSpace(PathBox.Text));
    }

    void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new System.Windows.Forms.FolderBrowserDialog();
        dlg.Description = "选择安装目录";
        dlg.SelectedPath = MainWindow.TargetDir;
        if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            var path = EnsureInstallDir(dlg.SelectedPath);
            MainWindow.TargetDir = path;
            PathBox.Text = path;
        }
    }
}
