using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace TaskAutomation.App.Triggers;

/// <summary>
/// Manages global hotkeys using Win32 RegisterHotKey/UnregisterHotKey.
/// </summary>
public sealed class GlobalHotKeyManager : IDisposable
{
    private readonly Dictionary<int, Action> _registeredKeys = new();
    private readonly IntPtr _hwnd;
    private int _nextId = 1;
    private HwndSource? _source;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    // Modifier flags
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_WIN = 0x0008;
    private const uint MOD_NOREPEAT = 0x4000;
    private const int WM_HOTKEY = 0x0312;

    public GlobalHotKeyManager(Window window)
    {
        var helper = new WindowInteropHelper(window);
        _hwnd = helper.EnsureHandle();
        _source = HwndSource.FromHwnd(_hwnd);
        _source?.AddHook(WndProc);
    }

    /// <summary>
    /// Registers a global hotkey from a string like "Ctrl+Alt+1".
    /// Returns the registration ID, or -1 on failure.
    /// </summary>
    public int Register(string hotKeyString, Action callback)
    {
        if (!TryParseHotKey(hotKeyString, out var modifiers, out var vk))
            return -1;

        var id = _nextId++;
        if (!RegisterHotKey(_hwnd, id, modifiers | MOD_NOREPEAT, vk))
            return -1;

        _registeredKeys[id] = callback;
        return id;
    }

    /// <summary>
    /// Unregisters a hotkey by its registration ID.
    /// </summary>
    public void Unregister(int id)
    {
        if (_registeredKeys.Remove(id))
            UnregisterHotKey(_hwnd, id);
    }

    /// <summary>
    /// Unregisters all hotkeys.
    /// </summary>
    public void UnregisterAll()
    {
        foreach (var id in _registeredKeys.Keys.ToList())
        {
            UnregisterHotKey(_hwnd, id);
        }
        _registeredKeys.Clear();
    }

    public void Dispose()
    {
        UnregisterAll();
        _source?.RemoveHook(WndProc);
        _source = null;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            var id = wParam.ToInt32();
            if (_registeredKeys.TryGetValue(id, out var callback))
            {
                callback();
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    /// <summary>
    /// Parses a hotkey string like "Ctrl+Alt+1" or "Ctrl+Shift+F5".
    /// </summary>
    public static bool TryParseHotKey(string hotKeyString, out uint modifiers, out uint virtualKey)
    {
        modifiers = 0;
        virtualKey = 0;

        if (string.IsNullOrWhiteSpace(hotKeyString))
            return false;

        var parts = hotKeyString.Split('+').Select(p => p.Trim().ToLowerInvariant()).ToArray();
        if (parts.Length < 2)
            return false;

        foreach (var part in parts[..^1])
        {
            switch (part)
            {
                case "ctrl" or "control": modifiers |= MOD_CONTROL; break;
                case "alt": modifiers |= MOD_ALT; break;
                case "shift": modifiers |= MOD_SHIFT; break;
                case "win" or "windows": modifiers |= MOD_WIN; break;
                default: return false;
            }
        }

        var keyStr = parts[^1];
        virtualKey = keyStr switch
        {
            // Number keys
            "0" => 0x30, "1" => 0x31, "2" => 0x32, "3" => 0x33, "4" => 0x34,
            "5" => 0x35, "6" => 0x36, "7" => 0x37, "8" => 0x38, "9" => 0x39,
            // Letter keys (A-Z)
            _ when keyStr.Length == 1 && char.IsAsciiLetter(keyStr[0]) =>
                (uint)(char.ToUpper(keyStr[0])),
            // Function keys
            "f1" => 0x70, "f2" => 0x71, "f3" => 0x72, "f4" => 0x73,
            "f5" => 0x74, "f6" => 0x75, "f7" => 0x76, "f8" => 0x77,
            "f9" => 0x78, "f10" => 0x79, "f11" => 0x7A, "f12" => 0x7B,
            // Special keys
            "space" => 0x20, "enter" => 0x0D, "tab" => 0x09,
            "escape" or "esc" => 0x1B, "delete" or "del" => 0x2E,
            _ => 0
        };

        return virtualKey != 0 && modifiers != 0;
    }
}
