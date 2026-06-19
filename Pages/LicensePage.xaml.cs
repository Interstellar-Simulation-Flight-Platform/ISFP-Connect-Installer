using System.Windows;
using System.Windows.Controls;

namespace ISFPInstaller;

public partial class LicensePage : Page
{
    public LicensePage()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            AcceptCheck.IsChecked = MainWindow.LicenseAccepted;
        };
        AcceptCheck.Checked += Accept_Changed;
        AcceptCheck.Unchecked += Accept_Changed;
    }

    void Accept_Changed(object sender, RoutedEventArgs e)
    {
        MainWindow.LicenseAccepted = AcceptCheck.IsChecked == true;
        MainWindow.Instance?.SetNextEnabled(MainWindow.LicenseAccepted);
    }
}
