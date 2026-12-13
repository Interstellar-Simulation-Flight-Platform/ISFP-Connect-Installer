using System.Windows;
using System.Windows.Controls;

namespace ISFPInstaller;

public partial class ComponentsSettingPage : Page
{
    public ComponentsSettingPage()
    {
        InitializeComponent();
        XPlanePathBox.Text = MainWindow.XPlanePath;
        CslPathBox.Text = MainWindow.CslPath;
        UpdatePlaceholderVisibility();
        UpdateNextEnabled();
    }

    void UpdatePlaceholderVisibility()
    {
        XPlanePlaceholder.Visibility = string.IsNullOrEmpty(XPlanePathBox.Text)
            ? Visibility.Visible : Visibility.Hidden;
        CslPlaceholder.Visibility = string.IsNullOrEmpty(CslPathBox.Text)
            ? Visibility.Visible : Visibility.Hidden;
    }

    void XPlanePath_Changed(object sender, TextChangedEventArgs e)
    {
        MainWindow.XPlanePath = XPlanePathBox.Text;
        UpdatePlaceholderVisibility();
        UpdateNextEnabled();
    }

    void CslPath_Changed(object sender, TextChangedEventArgs e)
    {
        var text = CslPathBox.Text;
        if (!string.IsNullOrWhiteSpace(text) && System.IO.Path.IsPathRooted(text)
            && !string.IsNullOrWhiteSpace(MainWindow.XPlanePath))
        {
            try
            {
                var xpDir = MainWindow.XPlanePath;
                var fullPath = System.IO.Path.GetFullPath(text);
                if (fullPath.StartsWith(xpDir, System.StringComparison.OrdinalIgnoreCase))
                {
                    text = fullPath.Substring(xpDir.Length).TrimStart('\\', '/');
                    text = text.Replace('/', '\\');
                }
            }
            catch { }
        }
        MainWindow.CslPath = text;
        CslPathBox.Text = text;
        UpdatePlaceholderVisibility();
        UpdateNextEnabled();
    }

    void BrowseCsl_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog();
        dlg.Title = "选择 CSL 模型文件夹";
        // 默认定位到 X-Plane 目录
        dlg.InitialDirectory = !string.IsNullOrWhiteSpace(MainWindow.XPlanePath)
            ? System.IO.Path.Combine(MainWindow.XPlanePath, "Resources", "plugins", "CSL")
            : "";
        if (dlg.ShowDialog() == true)
        {
            var path = dlg.FolderName;
            // 如果选择了 X-Plane 目录下的路径，转换为相对路径
            if (!string.IsNullOrWhiteSpace(MainWindow.XPlanePath)
                && path.StartsWith(MainWindow.XPlanePath, System.StringComparison.OrdinalIgnoreCase))
            {
                path = path.Substring(MainWindow.XPlanePath.Length).TrimStart('\\', '/');
                path = path.Replace('/', '\\');
            }
            MainWindow.CslPath = path;
            CslPathBox.Text = path;
        }
    }

    void BrowseXPlane_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog();
        dlg.Title = "选择 X-Plane 安装目录";
        dlg.InitialDirectory = !string.IsNullOrWhiteSpace(MainWindow.XPlanePath)
            ? MainWindow.XPlanePath
            : "D:\\SteamLibrary\\steamapps\\common";
        if (dlg.ShowDialog() == true)
        {
            MainWindow.XPlanePath = dlg.FolderName;
            XPlanePathBox.Text = dlg.FolderName;
        }
    }

    void UpdateNextEnabled()
    {
        MainWindow.Instance?.SetNextEnabled(true);
    }
}
