using System.ComponentModel;
using System.Windows;
using TaskAutomation.App.Triggers;
using TaskAutomation.App.ViewModels;
using TaskAutomation.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace TaskAutomation.App;

/// <summary>
/// Main application window with tray icon and hotkey support.
/// </summary>
public partial class MainWindow : Window
{
    private GlobalHotKeyManager? _hotKeyManager;
    private System.Windows.Forms.NotifyIcon? _notifyIcon;
    private bool _minimizeToTray;
    private bool _isExplicitExit;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        StateChanged += OnStateChanged;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await LoadCachedSettingsAsync();
        InitializeTrayIcon();
        _hotKeyManager = new GlobalHotKeyManager(this);
        await RegisterWorkflowHotKeysAsync();
    }

    /// <summary>
    /// Loads settings once into a cached field so OnStateChanged/OnClosing never call async on the UI thread.
    /// Call this again after settings are saved.
    /// </summary>
    public async Task LoadCachedSettingsAsync()
    {
        var store = App.Current?.Services?.GetService<WorkflowStore>();
        if (store != null)
        {
            var settings = await store.GetSettingsAsync();
            _minimizeToTray = settings.MinimizeToTray;
        }
    }

    private void InitializeTrayIcon()
    {
        _notifyIcon = new System.Windows.Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Visible = true,
            Text = "Lunar Task"
        };

        _notifyIcon.DoubleClick += (s, e) => ShowAndActivate();
        
        RefreshTrayMenu();
    }

    public async void RefreshTrayMenu()
    {
        if (_notifyIcon == null) return;

        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add("Show", null, (s, e) => ShowAndActivate());
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());

        // Add workflows that have ShowInTray enabled
        var store = App.Current?.Services?.GetService<WorkflowStore>();
        if (store != null)
        {
            var workflows = await store.GetAllWorkflowsAsync();
            foreach (var wf in workflows.Where(w => w.Trigger.ShowInTray))
            {
                var workflow = wf;
                menu.Items.Add($"▶ {wf.Name}", null, async (s, e) =>
                {
                    await RunWorkflowFromTrayAsync(workflow.Id);
                });
            }

            if (workflows.Any(w => w.Trigger.ShowInTray))
                menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        }

        menu.Items.Add("Exit", null, (s, e) =>
        {
            _isExplicitExit = true;
            _notifyIcon!.Visible = false;
            Application.Current.Shutdown();
        });

        _notifyIcon.ContextMenuStrip = menu;
    }

    private async Task RegisterWorkflowHotKeysAsync()
    {
        if (_hotKeyManager == null) return;

        _hotKeyManager.UnregisterAll();

        var store = App.Current?.Services?.GetService<WorkflowStore>();
        if (store == null) return;

        var workflows = await store.GetAllWorkflowsAsync();
        foreach (var wf in workflows.Where(w => !string.IsNullOrWhiteSpace(w.Trigger.HotKey)))
        {
            var workflow = wf;
            _hotKeyManager.Register(wf.Trigger.HotKey, async () =>
            {
                await RunWorkflowFromTrayAsync(workflow.Id);
            });
        }
    }

    private async Task RunWorkflowFromTrayAsync(string workflowId)
    {
        // Show the run dialog
        ShowAndActivate();

        var mainVm = DataContext as MainViewModel;
        if (mainVm == null) return;

        var store = App.Current?.Services?.GetService<WorkflowStore>();
        var workflow = await store!.GetWorkflowAsync(workflowId);
        if (workflow == null) return;

        // Navigate to home and trigger run
        mainVm.NavigateToHomeCommand.Execute(null);
        
        // Open run dialog
        var runDialog = new Views.RunDialog();
        var runVm = App.Current?.Services?.GetService(typeof(RunDialogViewModel)) as RunDialogViewModel;
        if (runVm != null)
        {
            runVm.PrepareForWorkflow(workflow);
            runDialog.DataContext = runVm;
            runDialog.Owner = this;
            runDialog.ShowDialog();
            RefreshTrayMenu();
        }
    }

    private void ShowAndActivate()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized && _minimizeToTray)
        {
            Hide();
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_isExplicitExit && _minimizeToTray)
        {
            e.Cancel = true;
            WindowState = WindowState.Minimized;
            Hide();
        }
        else
        {
            _notifyIcon?.Dispose();
            _hotKeyManager?.Dispose();
            base.OnClosing(e);
            Application.Current.Shutdown();
        }
    }
}