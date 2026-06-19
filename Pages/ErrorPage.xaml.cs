using System.Windows.Controls;

namespace ISFPInstaller;

public partial class ErrorPage : Page
{
    public ErrorPage(string message, string detail)
    {
        InitializeComponent();
        ErrorMsgText.Text = message;
        ErrorDetailText.Text = detail;
    }
}
