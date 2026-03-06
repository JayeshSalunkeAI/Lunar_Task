using System.Collections.Generic;
using System.Windows;
using TaskAutomation.Core.Models;

namespace TaskAutomation.App.Views;

public partial class TemplateGalleryDialog : Window
{
    public Workflow? SelectedTemplate => TemplateList.SelectedItem as Workflow;

    public TemplateGalleryDialog(IEnumerable<Workflow> templates)
    {
        InitializeComponent();
        TemplateList.ItemsSource = templates;
        TemplateList.SelectionChanged += (_, _) => CreateButton.IsEnabled = TemplateList.SelectedItem != null;
    }

    private void Create_Click(object sender, RoutedEventArgs e)
    {
        if (TemplateList.SelectedItem != null)
            DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
