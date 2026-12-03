// 설정 창 — 친구 우클릭 "설정…", 고르기 창 "설정 더 보기…"에서 연다.
// 켜고 끄는 것·알림·D-day 를 한 곳에 모아 메뉴와 고르기 창이 길어지지 않게 한다. 바꾸면 바로 적용·저장.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace PeekabooFriends
{
    static class SettingsWindow
    {
        static Window current;
        public static string ShotPath; // 확인용: 창을 그림으로 저장하고 닫음

        static SolidColorBrush Hex(string h) { return (SolidColorBrush)new BrushConverter().ConvertFromString(h); }

        public static void Open(Settings cfg, Window owner)
        {
            if (current != null) { current.Activate(); return; }
            Window w;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("SettingsWindow.xaml")) w = (Window)XamlReader.Load(s);
            w.Resources["Cute"] = Look.Cute;
            w.FontFamily = Look.Soft;
            var ic = Tools.WindowIcon(); if (ic != null) w.Icon = ic;
            w.MaxHeight = Math.Max(400, SystemParameters.WorkArea.Height - 40);
            if (owner != null) { w.Owner = owner; w.WindowStartupLocation = WindowStartupLocation.CenterOwner; w.ShowInTaskbar = false; }
            Func<string, object> N = w.FindName;

            Action apply = () =>
            {
                Party.Refresh();
                if (Party.Cfg == cfg) Party.Save(); else cfg.Save();
            };

            // 크기
            foreach (var o in new[] { Tuple.Create("SizeXS", 0.55), Tuple.Create("SizeS", 0.75), Tuple.Create("SizeM", 1.0), Tuple.Create("SizeL", 1.3), Tuple.Create("SizeXL", 1.6) })
            {
                var rb = (RadioButton)N(o.Item1);
                double v = o.Item2;
                rb.IsChecked = Math.Abs(cfg.Scale - v) < 0.01;
                rb.Checked += delegate { cfg.Scale = v; apply(); };
            }

            // 켜고 끄기
            Action<string, bool, Action<bool>> bind = (name, value, set) =>
            {
                var cb = (CheckBox)N(name);
                cb.IsChecked = value;
                RoutedEventHandler h = delegate { set(cb.IsChecked == true); apply(); };
                cb.Checked += h; cb.Unchecked += h;
            };
            bind("TalkToggle", cfg.Talk, v => cfg.Talk = v);
            bind("SnowToggle", cfg.Snow, v => cfg.Snow = v);
            bind("TogetherToggle", cfg.Together, v => cfg.Together = v);
            bind("PlayToggle", cfg.Play, v => cfg.Play = v);
            bind("SeekToggle", cfg.HideSeek, v => cfg.HideSeek = v);
            bind("TopToggle", cfg.Topmost, v => cfg.Topmost = v);
            bind("UpdateToggle", cfg.AutoUpdate, v => cfg.AutoUpdate = v);
            var auto = (CheckBox)N("AutoToggle");
            auto.IsChecked = AutoStart.Enabled;
            bool syncing = false;
            RoutedEventHandler autoH = delegate
            {
                if (syncing) return;
                try { AutoStart.Set(auto.IsChecked == true); }
                catch { syncing = true; auto.IsChecked = AutoStart.Enabled; syncing = false; }
            };
            auto.Checked += autoH; auto.Unchecked += autoH;

            // 쉬는 시간 알림
            foreach (int m in Settings.Breaks)
            {
                var rb = (RadioButton)N("Break" + m);
                int mm = m;
                rb.IsChecked = cfg.Break == m;
                rb.Checked += delegate { cfg.Break = mm; Party.ResetBreak(); apply(); };
            }

            // 나만의 D-day
            var list = (StackPanel)N("DDayList");
            var addRow = (Grid)N("DDayAddRow");
            var nameBox = (TextBox)N("DDayName");
            var hint = (TextBlock)N("DDayHint");
            var date = (DatePicker)N("DDayDate");
            var yearly = (CheckBox)N("DDayYearly");
            var msg = (TextBlock)N("DDayMsg");
            nameBox.TextChanged += delegate { hint.Visibility = nameBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
            Action refresh = null;
            refresh = () =>
            {
                list.Children.Clear();
                var today = DateTime.Today;
                foreach (var dd in cfg.DDays.ToList())
                {
                    var row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                    row.ColumnDefinitions.Add(new ColumnDefinition());
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    var box = new Border { CornerRadius = new CornerRadius(10), Background = Hex("#F8F6F4"), Padding = new Thickness(12, 7, 10, 7) };
                    Grid.SetColumnSpan(box, 2);
                    row.Children.Add(box);
                    int left = dd.DaysLeft(today);
                    var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 7, 0, 7), VerticalAlignment = VerticalAlignment.Center };
                    sp.Children.Add(new TextBlock { Text = dd.Name, FontFamily = Look.Cute, FontSize = 14.5, VerticalAlignment = VerticalAlignment.Center });
                    sp.Children.Add(new TextBlock
                    {
                        Text = "  " + dd.Date.ToString(dd.Yearly ? "M월 d일" : "yyyy년 M월 d일", CultureInfo.GetCultureInfo("ko-KR")) + (dd.Yearly ? " · 매년" : "") + "  ·  " + (left == 0 ? "오늘!" : left > 0 ? "D-" + left : "지났어요"),
                        FontSize = 12.5, Foreground = Hex("#6A6372"), VerticalAlignment = VerticalAlignment.Center
                    });
                    row.Children.Add(sp);
                    var del = new Button { Content = "지우기", Cursor = System.Windows.Input.Cursors.Hand, Foreground = Hex("#C24A5C"), FontSize = 12.5, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center, Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
                    Grid.SetColumn(del, 1);
                    var target = dd;
                    del.Click += delegate { cfg.DDays.Remove(target); apply(); msg.Text = ""; refresh(); };
                    row.Children.Add(del);
                    list.Children.Add(row);
                }
                addRow.IsEnabled = cfg.DDays.Count < DDay.Max;
                addRow.Opacity = addRow.IsEnabled ? 1 : 0.5;
            };
            ((Button)N("DDayAdd")).Click += delegate
            {
                msg.Foreground = Hex("#C24A5C");
                string name = DDay.CleanName(nameBox.Text);
                if (name.Length == 0) { msg.Text = "이름을 적어 주세요. (예: 생일, 여행)"; return; }
                if (!date.SelectedDate.HasValue) { msg.Text = "날짜를 골라 주세요."; return; }
                if (cfg.DDays.Count >= DDay.Max) { msg.Text = "D-day 는 " + DDay.Max + "개까지예요."; return; }
                var dd = new DDay { Name = name, Date = date.SelectedDate.Value.Date, Yearly = yearly.IsChecked == true };
                int left = dd.DaysLeft(DateTime.Today);
                if (left < 0) { msg.Text = "지난 날짜예요. '매년'을 켜거나 다른 날을 골라 주세요."; return; }
                cfg.DDays.Add(dd);
                apply();
                nameBox.Text = ""; date.SelectedDate = null; yearly.IsChecked = false;
                msg.Foreground = Hex("#4F8A5E");
                msg.Text = left == 0 ? "추가했어요! 오늘이네요!" : left <= 30 ? "추가했어요! 지금부터 D-" + left + " 을 알려 줄게요." : "추가했어요! " + (left - 30) + "일 뒤부터 알려 줄게요.";
                refresh();
            };
            refresh();

            ((Button)N("CloseBtn")).Click += delegate { w.Close(); };
            current = w;
            w.Closed += delegate { current = null; };

            if (ShotPath != null)
            {
                var shot = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
                shot.Tick += delegate
                {
                    shot.Stop();
                    var el = (FrameworkElement)((ScrollViewer)w.Content).Content;
                    var rtb = new RenderTargetBitmap((int)el.ActualWidth, (int)el.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                    var dv = new DrawingVisual();
                    using (var dc = dv.RenderOpen()) { dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, el.ActualWidth, el.ActualHeight)); dc.DrawRectangle(new VisualBrush(el), null, new Rect(0, 0, el.ActualWidth, el.ActualHeight)); }
                    rtb.Render(dv);
                    var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
                    using (var fs = File.Create(ShotPath)) enc.Save(fs);
                    w.Close();
                };
                w.ContentRendered += delegate { shot.Start(); };
                w.MaxHeight = double.PositiveInfinity;
                // 추가 줄도 채운 모습으로 (날짜 칸·매년 칩이 어떻게 보이는지)
                ((TextBox)N("DDayName")).Text = "여행";
                ((DatePicker)N("DDayDate")).SelectedDate = new DateTime(2027, 1, 20);
                ((CheckBox)N("DDayYearly")).IsChecked = true;
            }
            w.ShowDialog();
        }
    }
}
