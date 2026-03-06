using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using TaskAutomation.App.ViewModels;
using TaskAutomation.Core.Engine;
using TaskAutomation.Core.Services;

namespace TaskAutomation.App;

/// <summary>
/// Application entry point with DI container setup.
/// </summary>
public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    public new static App? Current => (App?)Application.Current;
    public IServiceProvider? Services => _serviceProvider;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Global exception handlers for diagnostics
        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            var ex = args.ExceptionObject as Exception;
            Console.Error.WriteLine($"[UNHANDLED] {ex}");
            MessageBox.Show($"Fatal error:\n{ex}", "Lunar Task - Crash", MessageBoxButton.OK, MessageBoxImage.Error);
        };
        DispatcherUnhandledException += (s, args) =>
        {
            Console.Error.WriteLine($"[DISPATCHER UNHANDLED] {args.Exception}");
            MessageBox.Show($"UI error:\n{args.Exception}", "Lunar Task - Crash", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
        TaskScheduler.UnobservedTaskException += (s, args) =>
        {
            Console.Error.WriteLine($"[TASK UNOBSERVED] {args.Exception}");
            args.SetObserved();
        };

        try
        {
        // Configure services
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        // Handle --run <workflowId> CLI arg
        var args = Environment.GetCommandLineArgs();
        if (args.Length >= 3 && args[1] == "--run")
        {
            await RunWorkflowFromCliAsync(args[2]);
            Shutdown();
            return;
        }

        // Show main window
        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();

        // Check if should start minimized
        var store = _serviceProvider.GetRequiredService<WorkflowStore>();
        var settings = await store.GetSettingsAsync();
        if (settings.StartMinimized)
        {
            mainWindow.WindowState = WindowState.Minimized;
            if (settings.MinimizeToTray)
                mainWindow.Hide();
        }

        // Initialize main VM
        var mainVm = _serviceProvider.GetRequiredService<MainViewModel>();
        mainWindow.DataContext = mainVm;
        await mainVm.InitializeAsync();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[STARTUP CRASH] {ex}");
            MessageBox.Show($"Startup error:\n{ex}", "Lunar Task - Crash", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Core services
        services.AddSingleton<WorkflowStore>();
        services.AddSingleton<DependencyChecker>();
        services.AddSingleton<SequenceRecorder>();
        services.AddSingleton<WorkflowEngine>(sp =>
        {
            var executors = new IStepExecutor[]
            {
                new CreateFolderExecutor(),
                new OpenExplorerExecutor(),
                new OpenVSCodeExecutor(),
                new OpenUrlsExecutor(),
                new RunCommandExecutor(),
                new GitInitExecutor(),
                new GitHubRepoExecutor(),
                new OpenApplicationExecutor(),
                new WaitExecutor(),
                new OpenFileExecutor(),
                new KeyboardShortcutExecutor()
            };
            return new WorkflowEngine(executors);
        });

        // ViewModels
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<HomeViewModel>();
        services.AddSingleton<WorkflowListViewModel>();
        services.AddTransient<WorkflowEditorViewModel>();
        services.AddTransient<RunDialogViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<LogsViewModel>();

        // Windows
        services.AddSingleton<MainWindow>();
    }

    private async Task RunWorkflowFromCliAsync(string workflowId)
    {
        var store = _serviceProvider!.GetRequiredService<WorkflowStore>();
        var engine = _serviceProvider!.GetRequiredService<WorkflowEngine>();

        var workflow = await store.GetWorkflowAsync(workflowId);
        if (workflow == null)
        {
            MessageBox.Show($"Workflow '{workflowId}' not found.", "Lunar Task", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        // Build variables from defaults (no prompt in CLI mode)
        var variables = workflow.Variables.ToDictionary(v => v.Name, v => v.EffectiveDefault);

        try
        {
            var run = await engine.RunAsync(workflow, variables);
            await store.SaveRunAsync(run);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Workflow failed: {ex.Message}", "Lunar Task", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}

