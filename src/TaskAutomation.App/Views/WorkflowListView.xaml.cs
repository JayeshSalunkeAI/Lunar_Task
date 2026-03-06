using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using TaskAutomation.App.ViewModels;
using TaskAutomation.Core.Services;

namespace TaskAutomation.App.Views;

public partial class WorkflowListView : UserControl
{
    public WorkflowListView()
    {
        InitializeComponent();
    }

    private WorkflowListViewModel? VM => DataContext as WorkflowListViewModel;
    private MainViewModel? MainVM => App.Current?.Services?.GetService<MainViewModel>();

    private void NewWorkflow_Click(object sender, RoutedEventArgs e) => MainVM?.NavigateToEditor();

    private void WorkflowItem_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement el && el.DataContext is WorkflowItemViewModel item)
            MainVM?.NavigateToEditor(item.Workflow);
    }

    private async void RunWorkflow_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string id)
        {
            var store = App.Current?.Services?.GetService<WorkflowStore>();
            var workflow = await store!.GetWorkflowAsync(id);
            if (workflow == null) return;

            var dlg = new RunDialog();
            var runVm = App.Current?.Services?.GetService(typeof(RunDialogViewModel)) as RunDialogViewModel;
            if (runVm != null)
            {
                runVm.PrepareForWorkflow(workflow);
                dlg.DataContext = runVm;
                dlg.Owner = Window.GetWindow(this);
                dlg.ShowDialog();
                if (VM != null) await VM.LoadAsync();
            }
        }
    }

    private async void TogglePin_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string id && VM != null)
        {
            await VM.TogglePinCommand.ExecuteAsync(id);
        }
    }

    private async void Duplicate_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string id && VM != null)
        {
            await VM.DuplicateWorkflowCommand.ExecuteAsync(id);
        }
    }

    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string id)
        {
            var store = App.Current?.Services?.GetService<WorkflowStore>();
            if (store == null) return;
            var json = await store.ExportWorkflowAsync(id);
            if (json != null)
            {
                var dialog = new SaveFileDialog
                {
                    Filter = "JSON files (*.json)|*.json",
                    Title = "Export Workflow",
                    FileName = "workflow.json"
                };

                if (dialog.ShowDialog() == true)
                    await File.WriteAllTextAsync(dialog.FileName, json);
            }
        }
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string id && VM != null)
        {
            var result = MessageBox.Show("Are you sure you want to delete this workflow?", "Confirm Delete",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
                await VM.DeleteWorkflowCommand.ExecuteAsync(id);
        }
    }
}
