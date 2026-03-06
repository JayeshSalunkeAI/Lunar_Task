using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using TaskAutomation.Core.Models;
using TaskAutomation.Core.Steps;

namespace TaskAutomation.Core.Services;

/// <summary>
/// Takes a snapshot of all currently open applications and windows,
/// then converts them into workflow steps. This is the "Save Open Apps" feature.
/// </summary>
public static class SystemSnapshotService
{
    /// <summary>
    /// Captures all visible user windows and returns them as workflow steps.
    /// </summary>
    public static List<WorkflowStep> CaptureCurrentState()
    {
        var windows = GetVisibleWindows();
        var steps = new List<WorkflowStep>();
        var seenApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int order = 0;

        foreach (var win in windows)
        {
            // Skip our own app
            if (win.Title.Contains("Lunar Task", StringComparison.OrdinalIgnoreCase))
                continue;

            // Browser tabs → OpenUrlsStep (grouped per browser)
            if (IsBrowserWindow(win.Title, out var tabTitle, out var browserName))
            {
                var browserKey = $"browser:{browserName}";
                if (!seenApps.Contains(browserKey))
                {
                    seenApps.Add(browserKey);
                    // Collect all tabs for this browser
                    var tabs = windows
                        .Where(w => IsBrowserWindow(w.Title, out _, out var bn) && bn == browserName)
                        .Select(w =>
                        {
                            IsBrowserWindow(w.Title, out var tt, out _);
                            return tt;
                        })
                        .Where(t => !string.IsNullOrWhiteSpace(t))
                        .Distinct()
                        .ToList();

                    // We can't capture URLs from window titles alone, but we note the tab names.
                    // The user can edit these to real URLs later.
                    steps.Add(new OpenUrlsStep
                    {
                        Name = $"Open {browserName} tabs ({tabs.Count})",
                        Description = $"Tabs captured: {string.Join(", ", tabs.Take(5))}{(tabs.Count > 5 ? "..." : "")}",
                        Urls = tabs.Select(t => $"# Tab: {t} — replace with URL").ToList(),
                        DelayBetweenUrlsMs = 300,
                        Order = order++
                    });
                }
                continue;
            }

            // Explorer windows → OpenExplorerStep
            if (IsExplorerWindow(win, out var folderPath))
            {
                steps.Add(new OpenExplorerStep
                {
                    Name = $"Open Explorer: {win.Title}",
                    FolderPath = folderPath,
                    Order = order++
                });
                continue;
            }

            // Regular applications → OpenApplicationStep
            if (!string.IsNullOrWhiteSpace(win.ExecutablePath) && seenApps.Add(win.ExecutablePath))
            {
                var appName = Path.GetFileNameWithoutExtension(win.ExecutablePath);
                steps.Add(new OpenApplicationStep
                {
                    Name = $"Open {appName}",
                    Description = $"Window: {win.Title}",
                    ApplicationPath = win.ExecutablePath,
                    Order = order++
                });
            }
        }

        return steps;
    }

    /// <summary>
    /// Gets info about all currently visible top-level windows.
    /// </summary>
    private static List<WindowInfo> GetVisibleWindows()
    {
        var windows = new List<WindowInfo>();

        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd)) return true;

            var titleSb = new StringBuilder(512);
            GetWindowText(hwnd, titleSb, titleSb.Capacity);
            var title = titleSb.ToString();
            if (string.IsNullOrWhiteSpace(title)) return true;

            // Skip very small/invisible windows
            GetWindowRect(hwnd, out var rect);
            if (rect.Right - rect.Left < 50 || rect.Bottom - rect.Top < 50)
                return true;

            GetWindowThreadProcessId(hwnd, out uint pid);
            string? exePath = null;
            string processName = string.Empty;

            try
            {
                var proc = Process.GetProcessById((int)pid);
                processName = proc.ProcessName;
                try { exePath = proc.MainModule?.FileName; }
                catch { /* access denied */ }
            }
            catch { /* process may have exited */ }

            // Skip system/taskbar
            if (IsSystemProcess(processName.ToLowerInvariant()))
                return true;

            var classSb = new StringBuilder(256);
            GetClassName(hwnd, classSb, classSb.Capacity);

            windows.Add(new WindowInfo
            {
                Handle = hwnd,
                Title = title,
                ClassName = classSb.ToString(),
                ProcessId = (int)pid,
                ProcessName = processName,
                ExecutablePath = exePath
            });

            return true;
        }, IntPtr.Zero);

        return windows;
    }

    private static bool IsBrowserWindow(string title, out string tabTitle, out string browserName)
    {
        (string suffix, string name)[] browsers =
        [
            (" - Google Chrome", "Google Chrome"),
            (" – Google Chrome", "Google Chrome"),
            (" - Microsoft Edge", "Microsoft Edge"),
            (" – Microsoft Edge", "Microsoft Edge"),
            (" - Mozilla Firefox", "Mozilla Firefox"),
            (" – Mozilla Firefox", "Mozilla Firefox"),
            (" - Opera", "Opera"),
            (" – Opera", "Opera"),
            (" - Brave", "Brave"),
            (" – Brave", "Brave"),
            (" - Vivaldi", "Vivaldi"),
            (" – Vivaldi", "Vivaldi"),
        ];

        foreach (var (suffix, name) in browsers)
        {
            if (title.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                tabTitle = title[..^suffix.Length].Trim();
                browserName = name;
                return true;
            }
        }

        tabTitle = string.Empty;
        browserName = string.Empty;
        return false;
    }

    private static bool IsExplorerWindow(WindowInfo win, out string folderPath)
    {
        if (win.ClassName == "CabinetWClass")
        {
            folderPath = win.Title;
            return true;
        }
        folderPath = string.Empty;
        return false;
    }

    private static bool IsSystemProcess(string name) => name is
        "svchost" or "csrss" or "smss" or "lsass" or "services" or
        "wininit" or "winlogon" or "dwm" or "conhost" or "explorer" or
        "fontdrvhost" or "sihost" or "taskhostw" or "runtimebroker" or
        "searchhost" or "shellexperiencehost" or "startmenuexperiencehost" or
        "textinputhost" or "ctfmon" or "securityhealthsystray" or
        "systemsettings" or "applicationframehost" or "dllhost" or
        "backgroundtaskhost" or "searchindexer" or "smartscreen" or
        "searchapp" or "widgetservice" or "widgets" or "" or
        "lockapp" or "comppkgsrv" or "audiodg" or "spoolsv";

    private sealed class WindowInfo
    {
        public IntPtr Handle { get; set; }
        public string Title { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public int ProcessId { get; set; }
        public string ProcessName { get; set; } = string.Empty;
        public string? ExecutablePath { get; set; }
    }

    // P/Invoke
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

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left, Top, Right, Bottom;
    }
}
