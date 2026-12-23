#if WINDOW
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace PaidFor
{
    /// <summary>A receipt on the counter of a shop. It is always paper, so there is no dark version of it.</summary>
    public sealed class MainWindow : Window
    {
        private const double PaperWidth = 420, Tooth = 7;
        private const string Counter = "#17443F", Paper = "#FBFAF5", Ink = "#1B1B19", Faded = "#5D5B54", Red = "#B4231B";
        private static readonly FontFamily Till = new FontFamily("Cascadia Mono, Consolas");

        private readonly Grid _place = new Grid { Margin = new Thickness(0, 44, 0, 0) };
        private readonly StackPanel _buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 18, 0, 20) };
        private FrameworkElement _receipt;
        private IList<Item> _last = new List<Item>();

        public MainWindow()
        {
            Title = "paidfor";
            Width = 540;
            Height = 800;
            MinWidth = 470;
            MinHeight = 420;
            MaxHeight = SystemParameters.WorkArea.Height > 420 ? SystemParameters.WorkArea.Height : double.PositiveInfinity;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            UseLayoutRounding = true;
            Ui.Dark = false;
            Resources = Ui.Style(Paper);
            Resources["Paper"] = Brush(Counter);
            Resources["Light"] = Brush(Paper);
            Resources["Edge"] = Brush("#8FB3AD");
            Resources["Ink"] = Brush(Paper);
            var all = new DockPanel();
            DockPanel.SetDock(_buttons, Dock.Bottom);
            all.Children.Add(_buttons);
            all.Children.Add(new ScrollViewer { Content = _place, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
            Content = Ui.Frame(this, all, "Light");
            KeyDown += (s, e) => { if (e.Key == Key.F5) Look(); };
            Loaded += (s, e) => Look();
        }

        private static SolidColorBrush Brush(string colour) { return new SolidColorBrush(Ui.Color(colour)); }

        private void Look()
        {
            _buttons.Children.Clear();
            _place.Children.Clear();
            _place.Children.Add(new TextBlock { Text = Words.T("Looking at your PC…", "Bilgisayarına bakılıyor…"), Foreground = Brush(Paper), FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 60, 0, 0) });
            Task.Factory.StartNew(() => Probe.All()).ContinueWith(task => Show(task.Exception == null ? task.Result : new List<Item>(), true), TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void Show(IList<Item> items, bool move)
        {
            _last = items;
            _receipt = Receipt(items, true);
            _place.Children.Clear();
            _place.Children.Add(_receipt);
            _buttons.Children.Clear();
            var again = Ui.Button(Words.T("Look again", "Yeniden bak"), null, "OnCounter", Look);
            var save = Ui.Button(Words.T("Save as picture", "Resim olarak kaydet"), null, "Main", Save);
            again.Margin = new Thickness(0, 0, 12, 0);
            save.Foreground = Brush(Counter);
            _buttons.Children.Add(again);
            _buttons.Children.Add(save);
            if (!move || !SystemParameters.ClientAreaAnimation) return;
            // The paper comes out of the till
            var slide = new TranslateTransform(0, -46);
            _receipt.RenderTransform = slide;
            slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        }

        // ---- the paper

        private static TextBlock Text(string text, double size, string colour, bool bold = false, bool till = true)
        {
            var block = new TextBlock { Text = text, FontSize = size, Foreground = Brush(colour), TextWrapping = TextWrapping.Wrap, LineHeight = Math.Round(size * 1.42) };
            if (till) block.FontFamily = Till;
            if (bold) block.FontWeight = FontWeights.Bold;
            return block;
        }

        private static UIElement Rule()
        {
            return new Line { X2 = 1, Stretch = Stretch.Fill, Stroke = Brush("#A8A59B"), StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 3 }, Margin = new Thickness(0, 14, 0, 14), SnapsToDevicePixels = true };
        }

        /// <summary>A label, dots, and the value at the right edge.</summary>
        private static UIElement Row(string label, string value, string colour, bool bold)
        {
            var row = new DockPanel { Margin = new Thickness(0, 2, 0, 0) };
            var right = Text(value, 14, colour, bold);
            DockPanel.SetDock(right, Dock.Right);
            row.Children.Add(right);
            var left = Text(label, 14, Faded);
            DockPanel.SetDock(left, Dock.Left);
            row.Children.Add(left);
            row.Children.Add(new Line { X2 = 1, Stretch = Stretch.Fill, Stroke = Brush("#A8A59B"), StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 1, 4 }, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(7, 0, 7, 5) });
            return row;
        }

        private FrameworkElement Receipt(IList<Item> items, bool buttons)
        {
            var lines = new StackPanel { Margin = new Thickness(30, 28, 30, 30) };
            var head = Text("PAIDFOR", 30, Ink, true);
            head.HorizontalAlignment = HorizontalAlignment.Center;
            head.LineHeight = 34;
            lines.Children.Add(head);
            var sub = Text(DateTime.Now.ToString("d", Words.Turkish ? new CultureInfo("tr-TR") : CultureInfo.CurrentCulture) + "  " + DateTime.Now.ToString("HH:mm"), 13, Faded);
            sub.HorizontalAlignment = HorizontalAlignment.Center;
            lines.Children.Add(sub);
            lines.Children.Add(Rule());
            foreach (var item in items.OrderByDescending(i => i.Slow))
            {
                if (lines.Children.Count > 3) lines.Children.Add(new Border { Height = 18 });
                lines.Children.Add(Entry(item, buttons));
            }
            lines.Children.Add(Rule());
            var total = Text(Words.Total(items), 16, items.Any(i => i.Slow) ? Red : Ink, true);
            total.LineHeight = 24;
            lines.Children.Add(total);
            lines.Children.Add(Barcode());
            var foot = Text("github.com/z00mggwp/paidfor", 12, Faded);
            foot.HorizontalAlignment = HorizontalAlignment.Center;
            lines.Children.Add(foot);

            // Two layers, because the torn edge has to be as long as the paper
            var paper = new Grid { Width = PaperWidth, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top };
            var shape = new Path { Fill = Brush(Paper) };
            paper.Children.Add(shape);
            paper.Children.Add(lines);
            lines.SizeChanged += (s, e) => shape.Data = Torn(PaperWidth, lines.ActualHeight + lines.Margin.Top + lines.Margin.Bottom);
            return paper;
        }

        private static Geometry Torn(double width, double height)
        {
            var points = new List<Point>();
            int teeth = (int)(width / Tooth / 2);
            double step = width / teeth;
            for (int i = 0; i < teeth; i++)
            {
                points.Add(new Point(i * step + step / 2, 0));
                points.Add(new Point((i + 1) * step, Tooth));
            }
            for (int i = teeth; i > 0; i--)
            {
                points.Add(new Point(i * step, height - Tooth));
                points.Add(new Point(i * step - step / 2, height));
            }
            points.Add(new Point(0, height - Tooth));
            return new PathGeometry(new[] { new PathFigure(new Point(0, Tooth), new PathSegment[] { new PolyLineSegment(points, false) }, true) });
        }

        private static UIElement Entry(Item item, bool buttons)
        {
            var all = new StackPanel();
            var head = new DockPanel();
            if (item.Slow)
            {
                var stamp = new Border { BorderBrush = Brush(Red), BorderThickness = new Thickness(2), Padding = new Thickness(7, 1, 7, 1), RenderTransform = new RotateTransform(-4), RenderTransformOrigin = new Point(0.5, 0.5), VerticalAlignment = VerticalAlignment.Top, Child = Text(Words.T(item.Percent + " %", "%" + item.Percent), 15, Red, true) };
                DockPanel.SetDock(stamp, Dock.Right);
                head.Children.Add(stamp);
            }
            var names = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
            names.Children.Add(Text(Words.Name(item.Part), 14, Ink, true));
            names.Children.Add(Text(item.Name, 13, Faded));
            head.Children.Add(names);
            all.Children.Add(head);
            if (item.Slow)
            {
                all.Children.Add(Row(Words.T("you paid for", "ödediğin"), item.Paid, Ink, false));
                all.Children.Add(Row(Words.T("you get", "aldığın"), item.Get, Red, true));
            }
            else all.Children.Add(Row(item.Paid == item.Get ? Words.T("you get all of", "tamamını alıyorsun") : Words.T("fine, up to " + item.Paid, "iyi, en çok " + item.Paid), item.Get, Ink, false));
            if (item.Advice != null)
            {
                var advice = Text(item.Advice, 13.5, item.Slow ? Ink : Faded, false, false);
                advice.Margin = new Thickness(0, 7, 0, 0);
                advice.LineHeight = 20;
                all.Children.Add(advice);
            }
            if (item.Settings != null && buttons)
            {
                var open = Ui.Button(Words.T("Open the settings", "Ayarları aç"), null, "OnPaper", () => Open(item.Settings));
                open.HorizontalAlignment = HorizontalAlignment.Left;
                open.Margin = new Thickness(0, 10, 0, 0);
                all.Children.Add(open);
            }
            return all;
        }

        private static void Open(string page)
        {
            try
            {
                if (page.StartsWith("control:")) Process.Start("control.exe", page.Substring(8));
                else Process.Start(new ProcessStartInfo(page) { UseShellExecute = true });
            }
            catch (System.ComponentModel.Win32Exception e) { MessageBox.Show(e.Message, "paidfor"); }
        }

        /// <summary>Only decoration: the name of the program in Code 39, which a scanner can really read.</summary>
        private static UIElement Barcode()
        {
            var codes = new Dictionary<char, string>
            {
                { '*', "nwnnwnwnn" }, { 'P', "nnwnwnnwn" }, { 'A', "wnnnnwnnw" }, { 'I', "nnwnnwwnn" }, { 'D', "nnnnwwnnw" }, { 'F', "nnwnwwnnn" }, { 'O', "wnnnwnnwn" }, { 'R', "wnnnnnwwn" },
            };
            var bars = new GeometryGroup();
            double x = 0;
            foreach (char c in "*PAIDFOR*")
            {
                for (int i = 0; i < 9; i++)
                {
                    double width = codes[c][i] == 'w' ? 4 : 1.6;
                    if (i % 2 == 0) bars.Children.Add(new RectangleGeometry(new Rect(x, 0, width, 40)));
                    x += width;
                }
                x += 1.6;
            }
            return new Path { Data = bars, Fill = Brush(Ink), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 20, 0, 6) };
        }

        // ---- pictures

        private void Save()
        {
            var dialog = new Microsoft.Win32.SaveFileDialog { FileName = "paidfor.png", Filter = "PNG|*.png" };
            if (dialog.ShowDialog(this) != true) return;
            try { Ui.Save(Alone(_last), dialog.FileName); }
            catch (System.IO.IOException e) { MessageBox.Show(e.Message, "paidfor"); }
            catch (UnauthorizedAccessException e) { MessageBox.Show(e.Message, "paidfor"); }
        }

        /// <summary>Only the receipt, without the window around it.</summary>
        private static Window Alone(IList<Item> items)
        {
            var window = new MainWindow();
            var counter = new Border { Background = Brush(Counter), Padding = new Thickness(28), Child = window.Receipt(items, false) };
            counter.Measure(new Size(PaperWidth + 56, double.PositiveInfinity));
            window.MaxHeight = double.PositiveInfinity;
            window.Width = PaperWidth + 56;
            window.Height = Math.Ceiling(counter.DesiredSize.Height);
            window.Content = counter;
            return window;
        }

        public static void Picture(string to)
        {
            var window = new MainWindow { MaxHeight = double.PositiveInfinity, Height = 1180 };
            window.Show(Words.Example(), false);
            Ui.Save(window, to);
            Ui.Save(Alone(Words.Example()), to.Replace(".png", "-saved.png"));
        }
    }
}
#endif
