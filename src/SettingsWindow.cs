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
            var addRow = (FrameworkElement)N("DDayAddRow");
            var nameBox = (TextBox)N("DDayName");
            var hint = (TextBlock)N("DDayHint");
            var date = (DatePicker)N("DDayDate");
            var msg = (TextBlock)N("DDayMsg");
            var repOnce = (RadioButton)N("RepOnce"); var repYear = (RadioButton)N("RepYear"); var repMonth = (RadioButton)N("RepMonth"); var repWeek = (RadioButton)N("RepWeek");
            var monthPanel = (FrameworkElement)N("MonthPanel"); var weekPanel = (FrameworkElement)N("WeekPanel"); var shiftPanel = (FrameworkElement)N("ShiftPanel");
            var dayBox = (TextBox)N("DDayDay"); var lastDay = (CheckBox)N("DDayLast"); var dayBorder = (FrameworkElement)N("DayBorder");
            var shiftBefore = (RadioButton)N("ShiftBefore"); var shiftAfter = (RadioButton)N("ShiftAfter");
            var weekBtns = Enumerable.Range(0, 7).Select(i => (RadioButton)N("Wk" + i)).ToArray(); // 0 = 일요일 (DayOfWeek 와 같은 순서)
            var ko = CultureInfo.GetCultureInfo("ko-KR");
            nameBox.TextChanged += delegate { hint.Visibility = nameBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
            Func<Repeat> rep = () => repYear.IsChecked == true ? Repeat.Yearly : repMonth.IsChecked == true ? Repeat.Monthly : repWeek.IsChecked == true ? Repeat.Weekly : Repeat.Once;
            Action showRep = () =>
            {
                var r = rep();
                date.Visibility = r == Repeat.Once || r == Repeat.Yearly ? Visibility.Visible : Visibility.Collapsed;
                monthPanel.Visibility = shiftPanel.Visibility = r == Repeat.Monthly ? Visibility.Visible : Visibility.Collapsed;
                weekPanel.Visibility = r == Repeat.Weekly ? Visibility.Visible : Visibility.Collapsed;
                msg.Text = "";
            };
            foreach (var rb in new[] { repOnce, repYear, repMonth, repWeek }) rb.Checked += delegate { showRep(); };
            lastDay.Checked += delegate { dayBox.IsEnabled = false; dayBorder.Opacity = dayBox.Opacity = 0.4; };
            lastDay.Unchecked += delegate { dayBox.IsEnabled = true; dayBorder.Opacity = dayBox.Opacity = 1; };
            dayBox.PreviewTextInput += (s, e) => { e.Handled = !e.Text.All(char.IsDigit); };
            Action resetAdd = () =>
            {
                nameBox.Text = ""; date.SelectedDate = null; repOnce.IsChecked = true;
                dayBox.Text = "25"; lastDay.IsChecked = false; shiftBefore.IsChecked = true;
                foreach (var b in weekBtns) b.IsChecked = false;
            };
            Func<DateTime, string> dayText = d => d.ToString("M월 d일", ko) + "(" + DDay.WeekName(d.DayOfWeek) + ")";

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
                    var box = new Border { CornerRadius = new CornerRadius(10), Background = Hex("#F8F6F4") };
                    Grid.SetColumnSpan(box, 2);
                    row.Children.Add(box);
                    int left = dd.DaysLeft(today);
                    var next = dd.Next(today);
                    var sp = new StackPanel { Margin = new Thickness(12, 7, 0, 7), VerticalAlignment = VerticalAlignment.Center };
                    var top = new StackPanel { Orientation = Orientation.Horizontal };
                    top.Children.Add(new TextBlock { Text = dd.Name, FontFamily = Look.Cute, FontSize = 14.5, VerticalAlignment = VerticalAlignment.Center });
                    top.Children.Add(new TextBlock
                    {
                        Text = "  " + (left == 0 ? "오늘!" : left > 0 ? "D-" + left : "지났어요"),
                        FontSize = 12.5, Foreground = Hex(left >= 0 && left <= dd.Notice ? "#C24A5C" : "#6A6372"), VerticalAlignment = VerticalAlignment.Center
                    });
                    sp.Children.Add(top);
                    // 반복하는 날은 실제로 다음에 오는 날도 (주말·공휴일로 옮겨진 날 확인용)
                    string sub = dd.Describe();
                    if ((dd.Every == Repeat.Monthly || dd.Every == Repeat.Weekly) && next.HasValue) sub += "  ·  다음 " + dayText(next.Value);
                    sp.Children.Add(new TextBlock { Text = sub, FontSize = 12, Foreground = Hex("#6A6372"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 0) });
                    row.Children.Add(sp);
                    var del = new Button { Content = "지우기", Cursor = System.Windows.Input.Cursors.Hand, Foreground = Hex("#C24A5C"), FontSize = 12.5, Margin = new Thickness(8, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center, Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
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
                if (name.Length == 0) { msg.Text = "이름을 적어 주세요. (예: 생일, 월급날)"; return; }
                if (cfg.DDays.Count >= DDay.Max) { msg.Text = "D-day 는 " + DDay.Max + "개까지예요."; return; }
                var r = rep();
                var dd = new DDay { Name = name, Every = r, Date = DateTime.Today };
                if (r == Repeat.Once || r == Repeat.Yearly)
                {
                    if (!date.SelectedDate.HasValue) { msg.Text = "날짜를 골라 주세요."; return; }
                    dd.Date = date.SelectedDate.Value.Date;
                }
                else if (r == Repeat.Monthly)
                {
                    int n;
                    if (lastDay.IsChecked == true) dd.Day = 0;
                    else if (int.TryParse(dayBox.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out n) && n >= 1 && n <= 31) dd.Day = n;
                    else { msg.Text = "1~31 사이의 날을 적거나 '말일'을 골라 주세요."; return; }
                    dd.Move = shiftBefore.IsChecked == true ? Shift.Before : shiftAfter.IsChecked == true ? Shift.After : Shift.None;
                }
                else
                {
                    int i = Array.FindIndex(weekBtns, b => b.IsChecked == true);
                    if (i < 0) { msg.Text = "요일을 골라 주세요."; return; }
                    dd.Weekday = (DayOfWeek)i;
                }
                int left = dd.DaysLeft(DateTime.Today);
                if (left < 0) { msg.Text = "지난 날짜예요. '매년'을 고르거나 다른 날을 골라 주세요."; return; }
                cfg.DDays.Add(dd);
                apply();
                resetAdd();
                msg.Foreground = Hex("#4F8A5E");
                var next = dd.Next(DateTime.Today).Value;
                string when = left == 0 ? "오늘이네요!" : dd.Every == Repeat.Once ? "" : "다음은 " + dayText(next) + "이에요. ";
                string from = left == 0 ? "" : left <= dd.Notice ? "지금부터 D-" + left + " 을 알려 줄게요." : dd.Every == Repeat.Weekly ? "전날부터 알려 줄게요." : dd.Notice + "일 전부터 알려 줄게요.";
                msg.Text = "추가했어요! " + when + from;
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
                // 추가 줄도 채운 모습으로 (매월: 말일 칩·주말·공휴일 옮기기가 어떻게 보이는지)
                ((TextBox)N("DDayName")).Text = "용돈날";
                ((RadioButton)N("RepMonth")).IsChecked = true;
                ((CheckBox)N("DDayLast")).IsChecked = true;
            }
            w.ShowDialog();
        }
    }
}
