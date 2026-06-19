using System.Windows;
using System.Windows.Controls;

namespace ISFPInstaller;

public partial class ReadyPage : Page
{
    public ReadyPage()
    {
        InitializeComponent();
    }

    void Page_Loaded(object sender, RoutedEventArgs e)
    {
        TargetLabel.Text = MainWindow.TargetDir;
        var size = MainWindow.RequiredSize;
        SizeLabel.Text = size > 0 ? $"{size / 1048576.0:F0} MB" : "未知";
        var list = new System.Collections.Generic.List<string>();
        if (MainWindow.CreateDesktopShortcut) list.Add("桌面");
        if (MainWindow.CreateStartMenuShortcut) list.Add("开始菜单");
        if (MainWindow.CreateTaskbarShortcut) list.Add("任务栏");
        ShortcutLabel.Text = list.Count > 0 ? string.Join(" + ", list) : "无";
    }
}
