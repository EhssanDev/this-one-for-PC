using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using IdeaBoard.Models;
using IdeaBoard.Services;

namespace IdeaBoard
{
    public partial class MainWindow : Window
    {
        private readonly BoardState _state;
        private readonly Dictionary<string, Border> _nodeElements = new Dictionary<string, Border>();
        private readonly Dictionary<string, Line> _connectionLines = new Dictionary<string, Line>();
        private readonly DispatcherTimer _saveTimer;

        private string _selectedId;

        private string _draggingId;
        private Point _dragStartMouse;
        private Point _dragStartNodePos;

        private string _connectFromId;
        private Line _tempConnectLine;

        private int _pasteCascade;

        public MainWindow()
        {
            InitializeComponent();

            _state = BoardStore.Load();

            _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
            _saveTimer.Tick += (s, e) =>
            {
                _saveTimer.Stop();
                BoardStore.Save(_state);
            };

            Loaded += (s, e) =>
            {
                Background = BuildWoodBrush();
                Board.Background = BuildCorkBrush();
                foreach (var node in _state.Nodes) CreateNodeElement(node);
                foreach (var conn in _state.Connections) DrawConnection(conn);
            };
        }

        // ---------------- procedural textures (no external asset files needed) ----------------

        private static ImageBrush BuildCorkBrush()
        {
            const int size = 256;
            var baseColor = Color.FromRgb(0xC7, 0x96, 0x5B);
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(baseColor), null, new Rect(0, 0, size, size));
                var rnd = new Random(12345);
                var offsets = new[] { -size, 0, size };
                for (var i = 0; i < 750; i++)
                {
                    double x = rnd.NextDouble() * size;
                    double y = rnd.NextDouble() * size;
                    double r = 1 + rnd.NextDouble() * 2.4;
                    bool darker = rnd.NextDouble() > 0.3;
                    var c = darker
                        ? Color.FromArgb((byte)rnd.Next(55, 130),
                            (byte)Math.Max(0, baseColor.R - 70), (byte)Math.Max(0, baseColor.G - 50), (byte)Math.Max(0, baseColor.B - 32))
                        : Color.FromArgb((byte)rnd.Next(35, 95),
                            (byte)Math.Min(255, baseColor.R + 35), (byte)Math.Min(255, baseColor.G + 28), (byte)Math.Min(255, baseColor.B + 16));
                    var speckBrush = new SolidColorBrush(c);
                    foreach (var dx in offsets)
                        foreach (var dy in offsets)
                            dc.DrawEllipse(speckBrush, null, new Point(x + dx, y + dy), r, r);
                }
            }
            var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(visual);
            bmp.Freeze();
            var brush = new ImageBrush(bmp)
            {
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, size, size),
                ViewportUnits = BrushMappingMode.Absolute,
                Stretch = Stretch.None
            };
            brush.Freeze();
            return brush;
        }

        private static ImageBrush BuildWoodBrush()
        {
            const int size = 256;
            var baseColor = Color.FromRgb(0x7A, 0x46, 0x22);
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                var baseGradient = new LinearGradientBrush(
                    Color.FromRgb(0x8A, 0x52, 0x28), Color.FromRgb(0x5E, 0x33, 0x16), 90);
                dc.DrawRectangle(baseGradient, null, new Rect(0, 0, size, size));

                var rnd = new Random(777);
                var yOffsets = new[] { -size, 0, size };
                for (var i = 0; i < 60; i++)
                {
                    double y = rnd.NextDouble() * size;
                    double thickness = 0.6 + rnd.NextDouble() * 2.4;
                    bool dark = rnd.NextDouble() > 0.45;
                    var c = dark
                        ? Color.FromArgb((byte)rnd.Next(70, 150),
                            (byte)Math.Max(0, baseColor.R - 45), (byte)Math.Max(0, baseColor.G - 26), (byte)Math.Max(0, baseColor.B - 12))
                        : Color.FromArgb((byte)rnd.Next(45, 110),
                            (byte)Math.Min(255, baseColor.R + 40), (byte)Math.Min(255, baseColor.G + 24), (byte)Math.Min(255, baseColor.B + 12));
                    var pen = new Pen(new SolidColorBrush(c), thickness);
                    var segCount = 5;
                    var pts = new Point[segCount + 1];
                    for (var k = 0; k <= segCount; k++)
                    {
                        double x = k * (size / (double)segCount);
                        double yy = y + Math.Sin(k * 1.3 + i) * 5;
                        pts[k] = new Point(x, yy);
                    }
                    for (var k = 0; k < segCount; k++)
                        foreach (var dy in yOffsets)
                            dc.DrawLine(pen, new Point(pts[k].X, pts[k].Y + dy), new Point(pts[k + 1].X, pts[k + 1].Y + dy));
                }

                for (var i = 0; i < 2; i++)
                {
                    double cx = rnd.NextDouble() * size;
                    double cy = rnd.NextDouble() * size;
                    var knotBrush = new RadialGradientBrush(
                        Color.FromArgb(140, 0x3A, 0x1F, 0x0D), Color.FromArgb(0, 0x3A, 0x1F, 0x0D));
                    foreach (var dx in yOffsets)
                        foreach (var dy in yOffsets)
                            dc.DrawEllipse(knotBrush, null, new Point(cx + dx, cy + dy), 10, 6);
                }
            }
            var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(visual);
            bmp.Freeze();
            var brush = new ImageBrush(bmp)
            {
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, size, size),
                ViewportUnits = BrushMappingMode.Absolute,
                Stretch = Stretch.None
            };
            brush.Freeze();
            return brush;
        }

        public void ToggleVisibility()
        {
            if (IsVisible)
            {
                Hide();
            }
            else
            {
                Show();
                Activate();
            }
        }

        public void SaveNow()
        {
            _saveTimer.Stop();
            BoardStore.Save(_state);
        }

        private void ScheduleSave()
        {
            _saveTimer.Stop();
            _saveTimer.Start();
        }

        // ---------------- window chrome ----------------

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void HideButton_Click(object sender, RoutedEventArgs e)
        {
            Hide();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete && _selectedId != null && !(Keyboard.FocusedElement is TextBox))
            {
                DeleteNode(_selectedId);
                e.Handled = true;
            }
            else if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control)
            {
                PasteFromClipboard();
                e.Handled = true;
            }
        }

        // ---------------- creating nodes ----------------

        private void AddTextNode(Point pos)
        {
            var node = new NodeModel
            {
                Type = NodeType.Text,
                X = pos.X,
                Y = pos.Y,
                Width = 200,
                Height = 140,
                Text = "ملاحظة جديدة"
            };
            _state.Nodes.Add(node);
            var el = CreateNodeElement(node);
            SelectNode(node.Id);
            Dispatcher.BeginInvoke(new Action(() =>
            {
                var tb = FindTextBox(el);
                if (tb != null)
                {
                    tb.Focus();
                    tb.SelectAll();
                }
            }), DispatcherPriority.Background);
            ScheduleSave();
        }

        private void AddImageNodeFromFile(string path, Point pos)
        {
            try
            {
                var fileName = BoardStore.ImportImageFile(path);
                AddImageNodeCore(fileName, pos);
            }
            catch
            {
                MessageBox.Show("تعذر إضافة هذه الصورة.", "IdeaBoard", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void AddImageFromDialog(Point pos)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "صور|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp",
                Title = "اختر صورة"
            };
            if (dialog.ShowDialog(this) == true)
            {
                AddImageNodeFromFile(dialog.FileName, pos);
            }
        }

        private void AddImageNodeFromBitmap(BitmapSource bitmap, Point pos)
        {
            try
            {
                var fileName = BoardStore.ImportImageBitmap(bitmap);
                AddImageNodeCore(fileName, pos);
            }
            catch
            {
                MessageBox.Show("تعذر إضافة الصورة من الحافظة.", "IdeaBoard", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void AddImageNodeCore(string fileName, Point pos)
        {
            var size = ComputeDisplaySize(BoardStore.ImagePath(fileName));
            var node = new NodeModel
            {
                Type = NodeType.Image,
                X = pos.X,
                Y = pos.Y,
                Width = size.Width,
                Height = size.Height + 14,
                ImageFile = fileName
            };
            _state.Nodes.Add(node);
            CreateNodeElement(node);
            SelectNode(node.Id);
            ScheduleSave();
        }

        private static Size ComputeDisplaySize(string path)
        {
            const double maxSide = 260;
            const double minSide = 90;
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(path, UriKind.Absolute);
                bmp.EndInit();
                double w = bmp.PixelWidth, h = bmp.PixelHeight;
                if (w <= 0 || h <= 0) return new Size(180, 180);
                var scale = Math.Min(maxSide / Math.Max(w, h), 4.0);
                w *= scale;
                h *= scale;
                w = Math.Max(minSide, Math.Min(maxSide, w));
                h = Math.Max(minSide, Math.Min(maxSide, h));
                return new Size(w, h);
            }
            catch
            {
                return new Size(180, 180);
            }
        }

        private void PasteFromClipboard()
        {
            var basePos = new Point(220 + _pasteCascade * 18, 160 + _pasteCascade * 18);
            _pasteCascade = (_pasteCascade + 1) % 10;

            if (Clipboard.ContainsImage())
            {
                var img = Clipboard.GetImage();
                if (img != null) AddImageNodeFromBitmap(img, basePos);
            }
            else if (Clipboard.ContainsText())
            {
                var node = new NodeModel
                {
                    Type = NodeType.Text,
                    X = basePos.X,
                    Y = basePos.Y,
                    Width = 200,
                    Height = 140,
                    Text = Clipboard.GetText()
                };
                _state.Nodes.Add(node);
                CreateNodeElement(node);
                SelectNode(node.Id);
                ScheduleSave();
            }
        }

        // ---------------- node visuals ----------------

        private Border CreateNodeElement(NodeModel node)
        {
            var outer = new Border
            {
                Width = node.Width,
                Height = node.Height,
                CornerRadius = new CornerRadius(4),
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(2),
                Background = node.Type == NodeType.Text
                    ? BrushFromHex(node.Color)
                    : new SolidColorBrush(Color.FromRgb(0x2B, 0x2B, 0x2B)),
                Tag = node.Id
            };
            outer.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 8,
                ShadowDepth = 3,
                Opacity = 0.45,
                Color = Colors.Black
            };

            var dock = new DockPanel { LastChildFill = true };

            var header = new Border
            {
                Height = 14,
                Background = node.Type == NodeType.Text
                    ? new SolidColorBrush(Color.FromRgb(0xCB, 0xA3, 0x4A))
                    : new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)),
                Cursor = Cursors.SizeAll
            };
            header.MouseLeftButtonDown += (s, e) => NodeHeader_MouseLeftButtonDown(node.Id, e);
            DockPanel.SetDock(header, Dock.Top);
            dock.Children.Add(header);

            if (node.Type == NodeType.Text)
            {
                var tb = new TextBox
                {
                    Text = node.Text,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    TextWrapping = TextWrapping.Wrap,
                    AcceptsReturn = true,
                    FontSize = 14,
                    Padding = new Thickness(6),
                    VerticalContentAlignment = VerticalAlignment.Top,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                };
                tb.TextChanged += (s, e) =>
                {
                    node.Text = tb.Text;
                    ScheduleSave();
                };
                dock.Children.Add(tb);
            }
            else
            {
                var img = new Image
                {
                    Stretch = Stretch.Uniform,
                    Source = LoadImageSafely(BoardStore.ImagePath(node.ImageFile))
                };
                dock.Children.Add(img);
            }

            outer.Child = dock;

            Canvas.SetLeft(outer, node.X);
            Canvas.SetTop(outer, node.Y);

            outer.MouseLeftButtonDown += (s, e) => SelectNode(node.Id);
            outer.MouseLeftButtonUp += (s, e) => EndDrag();
            outer.PreviewMouseRightButtonDown += (s, e) =>
            {
                StartConnect(node.Id);
                e.Handled = true;
            };

            _nodeElements[node.Id] = outer;
            Board.Children.Add(outer);
            return outer;
        }

        private static TextBox FindTextBox(DependencyObject root)
        {
            if (root is TextBox tb) return tb;
            var count = VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < count; i++)
            {
                var found = FindTextBox(VisualTreeHelper.GetChild(root, i));
                if (found != null) return found;
            }
            return null;
        }

        private static BitmapImage LoadImageSafely(string path)
        {
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(path, UriKind.Absolute);
                bmp.EndInit();
                return bmp;
            }
            catch
            {
                return null;
            }
        }

        private static Brush BrushFromHex(string hex)
        {
            try
            {
                return (Brush)new BrushConverter().ConvertFromString(hex);
            }
            catch
            {
                return new SolidColorBrush(Color.FromRgb(0xF6, 0xE7, 0xB8));
            }
        }

        private void SelectNode(string id)
        {
            if (_selectedId != null && _nodeElements.TryGetValue(_selectedId, out var prev))
                prev.BorderBrush = Brushes.Transparent;
            _selectedId = id;
            if (_nodeElements.TryGetValue(id, out var el))
                el.BorderBrush = Brushes.Gold;
        }

        private void DeleteNode(string id)
        {
            if (_nodeElements.TryGetValue(id, out var el))
            {
                Board.Children.Remove(el);
                _nodeElements.Remove(id);
            }
            _state.Nodes.RemoveAll(n => n.Id == id);

            var toRemove = _state.Connections.FindAll(c => c.FromId == id || c.ToId == id);
            foreach (var c in toRemove)
            {
                var key = ConnKey(c.FromId, c.ToId);
                if (_connectionLines.TryGetValue(key, out var line))
                {
                    ConnectionsLayer.Children.Remove(line);
                    _connectionLines.Remove(key);
                }
            }
            _state.Connections.RemoveAll(c => c.FromId == id || c.ToId == id);

            if (_selectedId == id) _selectedId = null;
            ScheduleSave();
        }

        // ---------------- dragging ----------------

        private void NodeHeader_MouseLeftButtonDown(string id, MouseButtonEventArgs e)
        {
            SelectNode(id);
            _draggingId = id;
            _dragStartMouse = e.GetPosition(Board);
            var el = _nodeElements[id];
            _dragStartNodePos = new Point(Canvas.GetLeft(el), Canvas.GetTop(el));
            el.CaptureMouse();
            e.Handled = true;
        }

        private void EndDrag()
        {
            if (_draggingId == null) return;
            if (_nodeElements.TryGetValue(_draggingId, out var el)) el.ReleaseMouseCapture();
            _draggingId = null;
            ScheduleSave();
        }

        // ---------------- connecting ----------------

        private void StartConnect(string fromId)
        {
            _connectFromId = fromId;
            var center = NodeCenter(_nodeElements[fromId]);
            _tempConnectLine = new Line
            {
                X1 = center.X,
                Y1 = center.Y,
                X2 = center.X,
                Y2 = center.Y,
                Stroke = Brushes.Firebrick,
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 4, 2 }
            };
            ConnectionsLayer.Children.Add(_tempConnectLine);
        }

        private void AddConnection(string fromId, string toId)
        {
            var exists = _state.Connections.Exists(c =>
                (c.FromId == fromId && c.ToId == toId) || (c.FromId == toId && c.ToId == fromId));
            if (exists) return;

            var conn = new ConnectionModel { FromId = fromId, ToId = toId };
            _state.Connections.Add(conn);
            DrawConnection(conn);
            ScheduleSave();
        }

        private void DrawConnection(ConnectionModel conn)
        {
            if (!_nodeElements.TryGetValue(conn.FromId, out var fromEl)) return;
            if (!_nodeElements.TryGetValue(conn.ToId, out var toEl)) return;

            var a = NodeCenter(fromEl);
            var b = NodeCenter(toEl);
            var line = new Line
            {
                X1 = a.X,
                Y1 = a.Y,
                X2 = b.X,
                Y2 = b.Y,
                Stroke = Brushes.Firebrick,
                StrokeThickness = 2.5
            };
            ConnectionsLayer.Children.Add(line);
            _connectionLines[ConnKey(conn.FromId, conn.ToId)] = line;
        }

        private void RedrawConnectionsForNode(string id)
        {
            foreach (var conn in _state.Connections)
            {
                if (conn.FromId != id && conn.ToId != id) continue;
                if (!_connectionLines.TryGetValue(ConnKey(conn.FromId, conn.ToId), out var line)) continue;
                if (!_nodeElements.TryGetValue(conn.FromId, out var fromEl)) continue;
                if (!_nodeElements.TryGetValue(conn.ToId, out var toEl)) continue;

                var a = NodeCenter(fromEl);
                var b = NodeCenter(toEl);
                line.X1 = a.X;
                line.Y1 = a.Y;
                line.X2 = b.X;
                line.Y2 = b.Y;
            }
        }

        private static string ConnKey(string a, string b) => a + "→" + b;

        private Point NodeCenter(Border el)
        {
            var left = Canvas.GetLeft(el);
            var top = Canvas.GetTop(el);
            return new Point(left + el.Width / 2, top + el.Height / 2);
        }

        private string HitTestNode(Point p)
        {
            foreach (var kv in _nodeElements)
            {
                var el = kv.Value;
                var left = Canvas.GetLeft(el);
                var top = Canvas.GetTop(el);
                if (p.X >= left && p.X <= left + el.Width && p.Y >= top && p.Y <= top + el.Height)
                    return kv.Key;
            }
            return null;
        }

        // ---------------- board input ----------------

        private void Board_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (ReferenceEquals(e.OriginalSource, Board) || ReferenceEquals(e.OriginalSource, ConnectionsLayer))
            {
                if (_selectedId != null && _nodeElements.TryGetValue(_selectedId, out var el))
                    el.BorderBrush = Brushes.Transparent;
                _selectedId = null;
            }
        }

        private void Board_MouseMove(object sender, MouseEventArgs e)
        {
            if (_draggingId != null)
            {
                var el = _nodeElements[_draggingId];
                var cur = e.GetPosition(Board);
                var dx = cur.X - _dragStartMouse.X;
                var dy = cur.Y - _dragStartMouse.Y;
                var maxX = Math.Max(0, Board.ActualWidth - el.Width);
                var maxY = Math.Max(0, Board.ActualHeight - el.Height);
                var newX = Math.Max(0, Math.Min(maxX, _dragStartNodePos.X + dx));
                var newY = Math.Max(0, Math.Min(maxY, _dragStartNodePos.Y + dy));
                Canvas.SetLeft(el, newX);
                Canvas.SetTop(el, newY);
                var node = _state.Nodes.Find(n => n.Id == _draggingId);
                if (node != null)
                {
                    node.X = newX;
                    node.Y = newY;
                }
                RedrawConnectionsForNode(_draggingId);
            }
            else if (_connectFromId != null && _tempConnectLine != null)
            {
                var cur = e.GetPosition(Board);
                _tempConnectLine.X2 = cur.X;
                _tempConnectLine.Y2 = cur.Y;
            }
        }

        private void Board_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            var p = e.GetPosition(Board);
            var hit = HitTestNode(p);
            if (hit != null) StartConnect(hit);
        }

        private void Board_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            var p = e.GetPosition(Board);

            if (_connectFromId != null)
            {
                var targetId = HitTestNode(p);
                if (targetId != null && targetId != _connectFromId)
                    AddConnection(_connectFromId, targetId);
                if (_tempConnectLine != null) ConnectionsLayer.Children.Remove(_tempConnectLine);
                _tempConnectLine = null;
                _connectFromId = null;
                return;
            }

            var menu = new ContextMenu();
            var addNote = new MenuItem { Header = "إضافة ملاحظة" };
            addNote.Click += (s, ev) => AddTextNode(p);
            var addImage = new MenuItem { Header = "إضافة صورة..." };
            addImage.Click += (s, ev) => AddImageFromDialog(p);
            menu.Items.Add(addNote);
            menu.Items.Add(addImage);
            menu.PlacementTarget = Board;
            menu.IsOpen = true;
        }

        private void Board_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            var factor = e.Delta > 0 ? 1.1 : 1.0 / 1.1;
            var newScale = BoardScale.ScaleX * factor;
            newScale = Math.Max(0.3, Math.Min(2.5, newScale));
            BoardScale.ScaleX = newScale;
            BoardScale.ScaleY = newScale;
            e.Handled = true;
        }

        private void Board_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            var pos = e.GetPosition(Board);
            var i = 0;
            foreach (var file in files)
            {
                var ext = System.IO.Path.GetExtension(file).ToLowerInvariant();
                if (ext != ".png" && ext != ".jpg" && ext != ".jpeg" && ext != ".bmp" && ext != ".gif" && ext != ".webp")
                    continue;
                AddImageNodeFromFile(file, new Point(pos.X + i * 20, pos.Y + i * 20));
                i++;
            }
        }
    }
}
