using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace ScreenTranslator.App.Services;

public sealed class HotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private readonly HwndSource _source;
    private readonly Dictionary<int, Action> _callbacks = [];
    private bool _disposed;

    public HotkeyService()
    {
        var parameters = new HwndSourceParameters("ScreenTranslatorHotkeys")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0
        };

        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);
    }

    public void Register(HotkeyAction action, string chord, Action callback)
    {
        if (!HotkeyChord.TryParse(chord, out var parsed))
        {
            return;
        }

        var id = (int)action;
        UnregisterHotKey(_source.Handle, id);

        if (RegisterHotKey(_source.Handle, id, parsed.Modifiers, parsed.VirtualKey))
        {
            _callbacks[id] = callback;
        }
    }

    public void Clear()
    {
        foreach (var id in _callbacks.Keys.ToArray())
        {
            UnregisterHotKey(_source.Handle, id);
        }

        _callbacks.Clear();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Clear();
        _source.RemoveHook(WndProc);
        _source.Dispose();
        _disposed = true;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && _callbacks.TryGetValue(wParam.ToInt32(), out var callback))
        {
            callback();
            handled = true;
        }

        return IntPtr.Zero;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private sealed record HotkeyChord(uint Modifiers, uint VirtualKey)
    {
        private const uint ModAlt = 0x0001;
        private const uint ModControl = 0x0002;
        private const uint ModShift = 0x0004;
        private const uint ModWin = 0x0008;

        public static bool TryParse(string chord, out HotkeyChord parsed)
        {
            parsed = new HotkeyChord(0, 0);
            var parts = chord.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0)
            {
                return false;
            }

            uint modifiers = 0;
            string? keyText = null;

            foreach (var part in parts)
            {
                switch (part.ToUpperInvariant())
                {
                    case "CTRL":
                    case "CONTROL":
                        modifiers |= ModControl;
                        break;
                    case "ALT":
                        modifiers |= ModAlt;
                        break;
                    case "SHIFT":
                        modifiers |= ModShift;
                        break;
                    case "WIN":
                    case "WINDOWS":
                        modifiers |= ModWin;
                        break;
                    default:
                        keyText = part;
                        break;
                }
            }

            if (keyText is null || !Enum.TryParse<Key>(keyText, true, out var key))
            {
                return false;
            }

            parsed = new HotkeyChord(modifiers, (uint)KeyInterop.VirtualKeyFromKey(key));
            return parsed.VirtualKey != 0;
        }
    }
}
