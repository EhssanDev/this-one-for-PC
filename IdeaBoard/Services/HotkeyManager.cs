using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace IdeaBoard.Services
{
    /// Registers a system-wide hotkey (Ctrl+Alt+B) that toggles the board's visibility even
    /// when another application is focused — this is what makes it feel like a desktop widget.
    public sealed class HotkeyManager : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_ALT = 0x0001;
        private const int HotkeyId = 0x4252; // "BR" for "board"

        private readonly HwndSource _source;
        private readonly IntPtr _handle;

        public event Action Pressed;

        public HotkeyManager(Window window)
        {
            _handle = new WindowInteropHelper(window).EnsureHandle();
            _source = HwndSource.FromHwnd(_handle);
            _source.AddHook(WndProc);
            RegisterHotKey(_handle, HotkeyId, MOD_CONTROL | MOD_ALT, (uint)KeyInterop.VirtualKeyFromKey(Key.B));
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY && wParam.ToInt32() == HotkeyId)
            {
                Pressed?.Invoke();
                handled = true;
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            UnregisterHotKey(_handle, HotkeyId);
            _source.RemoveHook(WndProc);
        }
    }
}
