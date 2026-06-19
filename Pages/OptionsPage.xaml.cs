using System.Windows;
using System.Windows.Controls;

namespace ISFPInstaller;

public partial class OptionsPage : Page
{
    public OptionsPage()
    {
        InitializeComponent();
        DesktopChk.Checked += Option_Changed;
        DesktopChk.Unchecked += Option_Changed;
        StartMenuChk.Checked += Option_Changed;
        StartMenuChk.Unchecked += Option_Changed;
        TaskbarChk.Checked += Option_Changed;
        TaskbarChk.Unchecked += Option_Changed;
    }

    void Option_Changed(object sender, RoutedEventArgs e)
    {
        MainWindow.CreateDesktopShortcut = DesktopChk.IsChecked == true;
        MainWindow.CreateStartMenuShortcut = StartMenuChk.IsChecked == true;
        MainWindow.CreateTaskbarShortcut = TaskbarChk.IsChecked == true;
    }
}
