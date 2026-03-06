using System.Windows;

namespace TaskAutomation.App.Views;

public partial class RunDialog : Window
{
    public RunDialog()
    {
        InitializeComponent();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
