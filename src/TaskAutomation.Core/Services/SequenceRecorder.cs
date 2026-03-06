using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using TaskAutomation.Core.Models;
using TaskAutomation.Core.Steps;

namespace TaskAutomation.Core.Services;

/// <summary>
/// Records user activity (new processes, windows, browser tabs) into workflow steps.
/// Start recording → user opens apps/tabs → stop recording → get steps.
/// </summary>
public sealed class SequenceRecorder : IDisposable
{
    private readonly HashSet<int> _baselineProcessIds = [];
    private readonly HashSet<string> _baselineWindowTitles = [];
    private readonly List<RecordedAction> _recordedActions = [];
    private readonly System.Timers.Timer _pollTimer;
    private bool _isRecording;
    private DateTime _recordingStart;

    /// <summary>
    /// Fires when a new action is detected during recording.
    /// </summary>
    public event Action<RecordedAction>? ActionDetected;

    /// <summary>
    /// Whether the recorder is currently active.
    /// </summary>
    public bool IsRecording => _isRecording;

    /// <summary>
    /// How often (ms) to poll for new processes/windows.
    /// </summary>
    public int PollIntervalMs { get; set; } = 1000;

    public SequenceRecorder()
    {
        _pollTimer = new System.Timers.Timer();
        _pollTimer.Elapsed += (_, _) => PollForChanges();
    }

    /// <summary>
    /// Begins recording. Takes a snapshot of currently running processes/windows
    /// so only *new* activity is captured.
    /// </summary>
    public void StartRecording()
    {
        if (_isRecording) return;

        _recordedActions.Clear();
        _baselineProcessIds.Clear();
        _baselineWindowTitles.Clear();

        // Capture baseline: all currently running processes
        foreach (var proc in Process.GetProcesses())
        {
            _baselineProcessIds.Add(proc.Id);
            try
            {
                if (!string.IsNullOrWhiteSpace(proc.MainWindowTitle))
                    _baselineWindowTitles.Add(proc.MainWindowTitle);
            }
            catch { /* access denied */ }
        }

        _recordingStart = DateTime.UtcNow;
        _isRecording = true;

        _pollTimer.Interval = PollIntervalMs;
        _pollTimer.Start();
    }

    /// <summary>
    /// Stops recording and returns the captured steps.
    /// </summary>
    public List<RecordedAction> StopRecording()
    {
        _pollTimer.Stop();
        _isRecording = false;
        return new List<RecordedAction>(_recordedActions);
    }

    /// <summary>
    /// Converts recorded actions into workflow steps.
    /// </summary>
    public static List<WorkflowStep> ConvertToSteps(IReadOnlyList<RecordedAction> actions)
    {
        var steps = new List<WorkflowStep>();
        int order = 0;

        foreach (var action in actions)
        {
            WorkflowStep? step = action.Type switch
            {
                RecordedActionType.ApplicationLaunched => new OpenApplicationStep
                {
                    Name = $"Open {action.DisplayName}",
                    ApplicationPath = action.ExecutablePath ?? action.DisplayName,
                    Order = order++
                },
                RecordedActionType.BrowserTabOpened => new OpenUrlsStep
                {
                    Name = $"Open {action.DisplayName}",
                    Urls = [action.Url ?? action.DisplayName],
                    Order = order++
                },
                RecordedActionType.ExplorerWindowOpened => new OpenExplorerStep
                {
                    Name = $"Open {action.DisplayName}",
                    FolderPath = action.FolderPath ?? "",
                    Order = order++
                },
                RecordedActionType.FileOpened => new OpenFileStep
                {
                    Name = $"Open {action.DisplayName}",
                    FilePath = action.FilePath ?? "",
                    Order = order++
                },
                _ => null
            };

            if (step != null)
                steps.Add(step);

            // Add a small delay between steps if actions were spaced apart
            if (steps.Count > 0 && action != actions[^1])
            {
                var nextIdx = actions.ToList().IndexOf(action) + 1;
                if (nextIdx < actions.Count)
                {
                    var gap = actions[nextIdx].Timestamp - action.Timestamp;
                    if (gap.TotalMilliseconds > 2000)
                    {
                        steps.Add(new WaitStep
                        {
                            Name = "Wait",
                            DurationMs = Math.Min((int)gap.TotalMilliseconds, 10000),
                            Order = order++
                        });
                    }
                }
            }
        }

        return steps;
    }

    private void PollForChanges()
    {
        if (!_isRecording) return;

        try
        {
            var currentProcesses = Process.GetProcesses();

            foreach (var proc in currentProcesses)
            {
                try
                {
                    if (_baselineProcessIds.Contains(proc.Id)) continue;
                    if (_baselineProcessIds.Add(proc.Id) == false) continue;

                    // Skip system/background processes
                    if (string.IsNullOrWhiteSpace(proc.MainWindowTitle) &&
                        !IsInterestingProcess(proc))
                        continue;

                    string? exePath = null;
                    try { exePath = proc.MainModule?.FileName; }
                    catch { /* access denied for system processes */ }

                    var action = ClassifyProcess(proc, exePath);
                    if (action != null)
                    {
                        _recordedActions.Add(action);
                        ActionDetected?.Invoke(action);
                    }
                }
                catch { /* skip inaccessible processes */ }
            }

            // Check for new windows on existing processes (e.g., new browser tabs show as title changes)
            DetectNewWindows();
        }
        catch { /* poll errors shouldn't crash recording */ }
    }

    private void DetectNewWindows()
    {
        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd)) return true;

            var sb = new StringBuilder(512);
            GetWindowText(hwnd, sb, sb.Capacity);
            var title = sb.ToString();

            if (string.IsNullOrWhiteSpace(title)) return true;
            if (_baselineWindowTitles.Contains(title)) return true;

            _baselineWindowTitles.Add(title);

            // Detect new browser tabs by title pattern
            if (IsBrowserWindow(title, out var tabTitle))
            {
                GetWindowThreadProcessId(hwnd, out uint pid);
                var action = new RecordedAction
                {
                    Type = RecordedActionType.BrowserTabOpened,
                    DisplayName = tabTitle,
                    Url = tabTitle, // We can't easily get the URL — title is best effort
                    WindowTitle = title,
                    ProcessId = (int)pid,
                    Timestamp = DateTime.UtcNow
                };
                _recordedActions.Add(action);
                ActionDetected?.Invoke(action);
            }
            // Detect new Explorer windows
            else if (IsExplorerWindow(hwnd, title, out var folderPath))
            {
                var action = new RecordedAction
                {
                    Type = RecordedActionType.ExplorerWindowOpened,
                    DisplayName = title,
                    FolderPath = folderPath,
                    WindowTitle = title,
                    Timestamp = DateTime.UtcNow
                };
                _recordedActions.Add(action);
                ActionDetected?.Invoke(action);
            }

            return true;
        }, IntPtr.Zero);
    }

    private static RecordedAction? ClassifyProcess(Process proc, string? exePath)
    {
        if (exePath == null && string.IsNullOrWhiteSpace(proc.MainWindowTitle))
            return null;

        var name = proc.ProcessName.ToLowerInvariant();

        // Skip known background/system processes
        if (IsSystemProcess(name))
            return null;

        // Skip browser processes (we track those via window titles instead)
        if (IsBrowserProcess(name))
            return null;

        return new RecordedAction
        {
            Type = RecordedActionType.ApplicationLaunched,
            DisplayName = proc.MainWindowTitle ?? proc.ProcessName,
            ExecutablePath = exePath ?? proc.ProcessName,
            WindowTitle = proc.MainWindowTitle,
            ProcessId = proc.Id,
            Timestamp = DateTime.UtcNow
        };
    }

    private static bool IsInterestingProcess(Process proc)
    {
        try
        {
            var name = proc.ProcessName.ToLowerInvariant();
            return !IsSystemProcess(name);
        }
        catch { return false; }
    }

    private static bool IsSystemProcess(string name) => name is
        "svchost" or "csrss" or "smss" or "lsass" or "services" or
        "wininit" or "winlogon" or "dwm" or "conhost" or "fontdrvhost" or
        "sihost" or "taskhostw" or "runtimebroker" or "searchhost" or
        "shellexperiencehost" or "startmenuexperiencehost" or
        "textinputhost" or "ctfmon" or "securityhealthsystray" or
        "systemsettings" or "applicationframehost" or "dllhost" or
        "backgroundtaskhost" or "searchindexer" or "smartscreen" or
        "searchapp" or "widgetservice" or "widgets" or "phoneexperiencehost" or
        "lockapp" or "comppkgsrv" or "audiodg" or "spoolsv" or "msiexec" or
        "wudfhost" or "dashost" or "searchprotocolhost" or "searchfilterhost" or
        "microsoftedgeupdate" or "googleupdate" or "msedgewebview2" or
        "crashpad_handler" or "windowsterminal" or "openssh-agent";

    private static bool IsBrowserProcess(string name) => name is
        "chrome" or "msedge" or "firefox" or "opera" or "brave" or
        "vivaldi" or "iexplore" or "safari";

    private static bool IsBrowserWindow(string title, out string tabTitle)
    {
        // Browser windows typically have " - Google Chrome", " - Microsoft Edge", etc.
        string[] browserSuffixes =
        [
            " - Google Chrome", " – Google Chrome",
            " - Microsoft Edge", " – Microsoft Edge",
            " - Mozilla Firefox", " – Mozilla Firefox",
            " - Opera", " – Opera",
            " - Brave", " – Brave",
            " - Vivaldi", " – Vivaldi"
        ];

        foreach (var suffix in browserSuffixes)
        {
            if (title.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                tabTitle = title[..^suffix.Length].Trim();
                return true;
            }
        }

        tabTitle = string.Empty;
        return false;
    }

    private static bool IsExplorerWindow(IntPtr hwnd, string title, out string folderPath)
    {
        // Try to detect Explorer windows by class name
        var className = new StringBuilder(256);
        GetClassName(hwnd, className, className.Capacity);

        if (className.ToString() == "CabinetWClass")
        {
            // It's an Explorer window — title is usually the folder name
            folderPath = title;
            return true;
        }

        folderPath = string.Empty;
        return false;
    }

    public void Dispose()
    {
        _pollTimer.Stop();
        _pollTimer.Dispose();
    }

    // P/Invoke declarations
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
}

/// <summary>
/// Represents a single recorded user action.
/// </summary>
public sealed class RecordedAction
{
    public RecordedActionType Type { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? ExecutablePath { get; set; }
    public string? Url { get; set; }
    public string? FolderPath { get; set; }
    public string? FilePath { get; set; }
    public string? WindowTitle { get; set; }
    public int ProcessId { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Types of actions that can be detected during recording.
/// </summary>
public enum RecordedActionType
{
    ApplicationLaunched,
    BrowserTabOpened,
    ExplorerWindowOpened,
    FileOpened
}
