using System;
using System.Drawing;
using System.Windows.Forms;

namespace IdeaBoard.Services
{
    /// A small system-tray icon so the board can be shown/hidden or fully closed even while
    /// its window has no taskbar entry (it behaves like a desktop widget, not a normal app).
    public sealed class TrayIcon : IDisposable
    {
        private readonly NotifyIcon _icon;

        public event Action ToggleRequested;
        public event Action ExitRequested;

        public TrayIcon()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("إظهار / إخفاء اللوحة", null, (_, _) => ToggleRequested?.Invoke());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("إنهاء", null, (_, _) => ExitRequested?.Invoke());

            _icon = new NotifyIcon
            {
                Icon = CreatePinIcon(),
                Visible = true,
                Text = "IdeaBoard",
                ContextMenuStrip = menu
            };
            _icon.DoubleClick += (_, _) => ToggleRequested?.Invoke();
        }

        private static Icon CreatePinIcon()
        {
            using (var bmp = new Bitmap(32, 32))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    using (var brush = new SolidBrush(Color.FromArgb(255, 199, 56, 46)))
                    {
                        g.FillEllipse(brush, 6, 6, 20, 20);
                    }
                    using (var pen = new Pen(Color.FromArgb(255, 120, 20, 14), 2))
                    {
                        g.DrawEllipse(pen, 6, 6, 20, 20);
                    }
                }
                var handle = bmp.GetHicon();
                return Icon.FromHandle(handle);
            }
        }

        public void Dispose()
        {
            _icon.Visible = false;
            _icon.Dispose();
        }
    }
}
