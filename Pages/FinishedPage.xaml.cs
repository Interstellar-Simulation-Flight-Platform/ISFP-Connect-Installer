using System.Windows;
using System.Windows.Controls;

namespace ISFPInstaller;

public partial class FinishedPage : Page
{
    public FinishedPage()
    {
        InitializeComponent();
    }

    void Page_Loaded(object sender, RoutedEventArgs e)
    {
        if (MainWindow.CurrentMode == MainWindow.InstallerMode.Uninstall)
        {
            TitleText.Text = "卸载完成";
            DescText.Text = "ISFP-Connect 已从您的计算机中移除。";
            LaunchChk.Visibility = Visibility.Collapsed;
        }
    }

    public bool ShouldLaunch => LaunchChk.IsChecked == true;
}
