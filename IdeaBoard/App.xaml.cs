using System;
using System.Windows;
using IdeaBoard.Services;

namespace IdeaBoard
{
    public partial class App : Application
    {
        private MainWindow _mainWindow;
        private TrayIcon _trayIcon;
        private HotkeyManager _hotkeyManager;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _mainWindow = new MainWindow();
            _mainWindow.Show();

            _hotkeyManager = new HotkeyManager(_mainWindow);
            _hotkeyManager.Pressed += () => _mainWindow.ToggleVisibility();

            _trayIcon = new TrayIcon();
            _trayIcon.ToggleRequested += () => _mainWindow.ToggleVisibility();
            _trayIcon.ExitRequested += () =>
            {
                _mainWindow.SaveNow();
                Shutdown();
            };
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _hotkeyManager?.Dispose();
            _trayIcon?.Dispose();
            base.OnExit(e);
        }
    }
}
