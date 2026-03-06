using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using TaskAutomation.App.ViewModels;
using TaskAutomation.Core.Services;

namespace TaskAutomation.App.Views;

public partial class WorkflowEditorView : UserControl
{
    private SequenceRecorder? _recorder;

    public WorkflowEditorView()
    {
        InitializeComponent();
    }

    private WorkflowEditorViewModel? VM => DataContext as WorkflowEditorViewModel;

    private void AddStep_Click(object sender, RoutedEventArgs e)
    {
        if (VM == null) return;

        var menu = new ContextMenu();
        foreach (var option in VM.AvailableStepTypes)
        {
            var item = new MenuItem
            {
                Header = $"{option.Icon}  {option.DisplayName}",
                Tag = option
            };
            item.Click += (s, _) =>
            {
                if (s is MenuItem mi && mi.Tag is StepTypeOption opt)
                    VM.AddStepCommand.Execute(opt);
            };
            menu.Items.Add(item);
        }

        menu.PlacementTarget = (Button)sender;
        menu.IsOpen = true;
    }

    // ─── Record into this workflow ─────────────────────────────────

    private void RecordIntoWorkflow_Click(object sender, RoutedEventArgs e)
    {
        if (_recorder != null && _recorder.IsRecording)
        {
            // Already recording — stop it
            StopRecordingIntoWorkflow();
            return;
        }

        _recorder = App.Current?.Services?.GetService<SequenceRecorder>();
        if (_recorder == null) return;

        _recorder.StartRecording();

        RecordIntoButton.Content = "⏹ Stop Recording";
        RecordIntoButton.Background = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#DC2626"));
    }

    private void StopRecordingIntoWorkflow()
    {
        if (_recorder == null || !_recorder.IsRecording) return;

        var actions = _recorder.StopRecording();

        RecordIntoButton.Content = "⏺ Record Steps";
        RecordIntoButton.Background = null; // reset to style default

        if (actions.Count == 0)
        {
            MessageBox.Show(
                "No new actions were detected.\nTry opening apps or browser tabs while recording.",
                "No Actions", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var steps = SequenceRecorder.ConvertToSteps(actions);
        VM?.AddRecordedSteps(steps);
    }

    // ─── Snapshot open apps into this workflow ──────────────────────

    private void SnapshotIntoWorkflow_Click(object sender, RoutedEventArgs e)
    {
        var steps = SystemSnapshotService.CaptureCurrentState();

        if (steps.Count == 0)
        {
            MessageBox.Show(
                "No open applications were detected.",
                "Nothing Found", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show(
            $"Found {steps.Count} open app{(steps.Count != 1 ? "s" : "")}.\n" +
            "Add them as steps to this workflow?",
            "Add Open Apps", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
            VM?.AddRecordedSteps(steps);
    }

    private async void TestRun_Click(object sender, RoutedEventArgs e)
    {
        if (VM == null) return;

        // Save first
        await VM.SaveCommand.ExecuteAsync(null);

        var store = App.Current?.Services?.GetService<WorkflowStore>();
        var workflow = await store!.GetWorkflowAsync(VM.WorkflowId);
        if (workflow == null) return;

        var runDialog = new RunDialog();
        var runVm = App.Current?.Services?.GetService(typeof(RunDialogViewModel)) as RunDialogViewModel;
        if (runVm != null)
        {
            runVm.PrepareForWorkflow(workflow);
            runVm.IsDryRun = true; // Default to dry run for test
            runDialog.DataContext = runVm;
            runDialog.Owner = Window.GetWindow(this);
            runDialog.ShowDialog();
        }
    }
}
