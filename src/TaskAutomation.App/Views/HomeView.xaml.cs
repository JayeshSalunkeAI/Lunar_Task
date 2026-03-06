using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using TaskAutomation.App.ViewModels;
using TaskAutomation.Core.Models;
using TaskAutomation.Core.Services;

namespace TaskAutomation.App.Views;

public partial class HomeView : UserControl
{
    private SequenceRecorder? _recorder;
    private int _actionCount;
    private DispatcherTimer? _blinkTimer;

    public HomeView()
    {
        InitializeComponent();
    }

    private MainViewModel? GetMainVm()
    {
        return App.Current?.Services?.GetService<MainViewModel>();
    }

    private void NewWorkflow_Click(object sender, RoutedEventArgs e)
    {
        GetMainVm()?.NavigateToEditor();
    }

    // ─── Record Sequence ───────────────────────────────────────────

    private void RecordSequence_Click(object sender, RoutedEventArgs e)
    {
        _recorder = App.Current?.Services?.GetService<SequenceRecorder>();
        if (_recorder == null) return;

        _actionCount = 0;
        _recorder.ActionDetected += OnActionDetected;
        _recorder.StartRecording();

        // Update UI to show recording state
        RecordButton.IsEnabled = false;
        RecordButton.Content = "⏺ Recording...";
        RecordingBanner.Visibility = Visibility.Visible;

        // Start blink animation for the recording dot
        _blinkTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        _blinkTimer.Tick += (_, _) =>
        {
            RecordingDot.Visibility = RecordingDot.Visibility == Visibility.Visible
                ? Visibility.Hidden
                : Visibility.Visible;
        };
        _blinkTimer.Start();
    }

    private void OnActionDetected(RecordedAction action)
    {
        Dispatcher.Invoke(() =>
        {
            _actionCount++;
            RecordingStatus.Text = $"{_actionCount} action{(_actionCount != 1 ? "s" : "")} captured — latest: {action.DisplayName}";
        });
    }

    private void StopRecording_Click(object sender, RoutedEventArgs e)
    {
        if (_recorder == null || !_recorder.IsRecording) return;

        var actions = _recorder.StopRecording();
        _recorder.ActionDetected -= OnActionDetected;
        _blinkTimer?.Stop();

        // Reset UI
        RecordButton.IsEnabled = true;
        RecordButton.Content = "⏺ Record Sequence";
        RecordingBanner.Visibility = Visibility.Collapsed;
        RecordingDot.Visibility = Visibility.Visible;

        if (actions.Count == 0)
        {
            MessageBox.Show(
                "No new applications or windows were detected during recording.\n\n" +
                "Try opening apps, browser tabs, or folders while recording.",
                "No Actions Captured", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        // Convert to steps and open in editor
        var steps = SequenceRecorder.ConvertToSteps(actions);
        var mainVm = GetMainVm();
        if (mainVm == null) return;

        mainVm.NavigateToEditor();
        if (mainVm.CurrentView is WorkflowEditorViewModel editorVm)
        {
            editorVm.Name = $"Recorded Sequence ({DateTime.Now:MMM d, h:mm tt})";
            editorVm.Description = $"Automatically recorded sequence with {steps.Count} steps.";
            editorVm.AddRecordedSteps(steps);
        }
    }

    // ─── Save Open Apps (Snapshot) ─────────────────────────────────

    private void SaveOpenApps_Click(object sender, RoutedEventArgs e)
    {
        var steps = SystemSnapshotService.CaptureCurrentState();

        if (steps.Count == 0)
        {
            MessageBox.Show(
                "No open applications were detected.\n\n" +
                "Make sure you have some apps or browser windows open.",
                "Nothing Found", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show(
            $"Captured {steps.Count} open application{(steps.Count != 1 ? "s" : "")}.\n\n" +
            "This will create a new workflow with all your currently open apps as steps.\n" +
            "You can then edit, reorder, and save it.\n\n" +
            "Continue?",
            "Save Open Apps", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;

        var mainVm = GetMainVm();
        if (mainVm == null) return;

        mainVm.NavigateToEditor();
        if (mainVm.CurrentView is WorkflowEditorViewModel editorVm)
        {
            editorVm.Name = $"My Setup ({DateTime.Now:MMM d, h:mm tt})";
            editorVm.Description = $"Captured from {steps.Count} open apps.";
            editorVm.AddRecordedSteps(steps);
        }
    }

    private async void ImportWorkflow_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "JSON files (*.json)|*.json",
            Title = "Import Workflow"
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                var json = await File.ReadAllTextAsync(dialog.FileName);
                var store = App.Current?.Services?.GetService<WorkflowStore>();
                if (store != null)
                {
                    var workflow = await store.ImportWorkflowAsync(json);
                    GetMainVm()?.NavigateToEditor(workflow);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Import failed: {ex.Message}", "Import Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void Templates_Click(object sender, RoutedEventArgs e)
    {
        // Show template selection
        var templates = WorkflowTemplates.GetAll();
        var templateWindow = new TemplateGalleryDialog(templates);
        templateWindow.Owner = Window.GetWindow(this);

        if (templateWindow.ShowDialog() == true && templateWindow.SelectedTemplate != null)
        {
            CreateFromTemplate(templateWindow.SelectedTemplate);
        }
    }

    private void TemplateButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string templateId)
        {
            var templates = WorkflowTemplates.GetAll();
            var template = templates.FirstOrDefault(t => t.TemplateId == templateId);
            if (template != null)
            {
                CreateFromTemplate(template);
            }
        }
    }

    private async void CreateFromTemplate(Workflow template)
    {
        // Save the template as a new workflow
        template.Id = Guid.NewGuid().ToString("N");
        template.CreatedAt = DateTime.UtcNow;
        template.ModifiedAt = DateTime.UtcNow;
        foreach (var step in template.Steps)
            step.Id = Guid.NewGuid().ToString("N");

        var store = App.Current?.Services?.GetService<WorkflowStore>();
        if (store != null)
        {
            await store.SaveWorkflowAsync(template);
            GetMainVm()?.NavigateToEditor(template);
        }
    }

    private void WorkflowCard_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement el && el.DataContext is WorkflowItemViewModel item)
        {
            GetMainVm()?.NavigateToEditor(item.Workflow);
        }
    }

    private async void RunWorkflow_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string workflowId)
        {
            var store = App.Current?.Services?.GetService<WorkflowStore>();
            var workflow = await store!.GetWorkflowAsync(workflowId);
            if (workflow == null) return;

            var runDialog = new RunDialog();
            var runVm = App.Current?.Services?.GetService(typeof(RunDialogViewModel)) as RunDialogViewModel;
            if (runVm != null)
            {
                runVm.PrepareForWorkflow(workflow);
                runDialog.DataContext = runVm;
                runDialog.Owner = Window.GetWindow(this);
                runDialog.ShowDialog();

                // Refresh after run
                if (DataContext is HomeViewModel homeVm)
                    await homeVm.LoadAsync();
            }
        }
    }
}
