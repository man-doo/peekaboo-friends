// 친구 고르기 창: 도감 · 나만의 친구 만들기 · 친구 코드 붙여넣기
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace PeekabooFriends
{
    static class Picker
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);

        static readonly Dictionary<int, ImageSource> thumbs = new Dictionary<int, ImageSource>();
        public static string ShotPath; // 확인용: 창을 그림으로 저장하고 닫음
        public static string ShotMode; // 확인용: "edit" 면 만들기 화면을 찍음

        public static ImageSource Thumb(Friend f)
        {
            ImageSource img;
            if (thumbs.TryGetValue(f.Index, out img)) return img;
            var vb = new Viewbox { Width = 92, Height = 92, Child = Art.Load(f, f.DefaultGesture).Root };
            vb.Measure(new Size(92, 92));
            vb.Arrange(new Rect(0, 0, 92, 92));
            vb.UpdateLayout();
            var rtb = new RenderTargetBitmap(184, 184, 192, 192, PixelFormats.Pbgra32);
            rtb.Render(vb);
            rtb.Freeze();
            thumbs[f.Index] = rtb;
            return rtb;
        }

        // ── 도움말 (? 버튼) ──
        static readonly string[][] HelpText =
        {
            new[] { "친구와 놀기", "친구를 누르면 여러 가지로 반응해요.\n끌어서 원하는 곳에 둘 수 있고, 작업표시줄 근처에 놓으면 다시 작업표시줄 뒤에서 빼꼼해요.\n친구를 우클릭하면 제스처·친구 바꾸기·크기 메뉴가 나오고, '설정…'에서 나머지를 바꿀 수 있어요.\n모니터가 여러 대면 친구가 놓인 모니터의 작업표시줄에 붙어요." },
            new[] { "알림 · 나만의 D-day", "설정 창에서 '쉬는 시간 알림'을 켜면 컴퓨터를 오래 쓸 때 친구가 쉬자고 말해요.\n'나만의 D-day'에 생일·여행 같은 날을 넣으면 30일 전부터 D-day 를 알려 주고, 그날 축하해 줘요.\n월급날처럼 매월(주말·공휴일이면 앞이나 뒤 평일로) 또는 매주 돌아오는 날도 넣을 수 있어요." },
            new[] { "여러 친구", "고르기 창의 '여러 명 함께 고르기'로 한 번에 5명까지 데려올 수 있어요.\n가까이 붙어 있는 친구끼리는 가끔 인사하고 이야기해요." },
            new[] { "나만의 친구", "왼쪽 아래 '＋ 나만의 친구 만들기'에서 종류·색·모자·소품을 골라 저장해요.\n'내가 만든 친구'에서 고르면 이름 아래에 고치기 · 친구 코드 복사 · 지우기가 있어요.\n지우기는 두 번 눌러야 지워지고, 화면에 나와 있는 친구는 먼저 우클릭 → '이 친구만 보내기'로 보낸 뒤 지울 수 있어요." },
            new[] { "친구 코드", "'친구 코드 복사'로 PKB1-로 시작하는 코드를 메신저로 보내 주세요.\n받은 사람은 '친구 코드 붙여넣기'에 넣으면 같은 친구를 데려올 수 있어요." },
            new[] { "숨기기 · 발표할 때", "시계 옆 ^ 안의 아이콘을 누르면 '친구들 숨기기', '모두 작업표시줄로 불러오기', '설정…'이 있어요.\n슬라이드 쇼나 전체 화면 영상 중에는 친구들이 알아서 숨었다가 끝나면 다시 나와요.\n숨겨 둔 채로 앱을 한 번 더 실행해도 다시 나와요." },
            new[] { "업데이트", "새 버전이 나오면 하루에 한 번 확인해서 먼저 물어봐요. 업데이트해도 친구와 설정은 그대로예요.\n아래 \"업데이트 확인\"으로 바로 확인할 수도 있어요." },
            new[] { "끄기 · 지우기", "친구 우클릭(또는 ^ 아이콘) → '닫기'로 꺼요.\n완전히 지우려면 설정에서 'Windows 시작할 때 자동 실행'을 끈 뒤, exe 파일과 %LOCALAPPDATA%\\PeekabooFriends 폴더를 지우면 돼요." },
        };

        static void ShowHelp(Window owner)
        {
            var ink = Hex("#2E2A33"); var muted = Hex("#6A6372");
            var sp = new StackPanel { Margin = new Thickness(26, 22, 26, 18) };
            sp.Children.Add(new TextBlock { Text = "빼꼼 친구들 사용법", FontFamily = Look.Cute, FontSize = 22, Foreground = ink, Margin = new Thickness(0, 0, 0, 14) });
            foreach (var h in HelpText)
            {
                sp.Children.Add(new TextBlock { Text = h[0], FontFamily = Look.Cute, FontSize = 15.5, Foreground = Hex("#E2586B"), Margin = new Thickness(0, 6, 0, 4) });
                sp.Children.Add(new TextBlock { Text = h[1], FontFamily = Look.Soft, FontSize = 13, Foreground = ink, TextWrapping = TextWrapping.Wrap, LineHeight = 20, Margin = new Thickness(0, 0, 0, 8) });
            }
            sp.Children.Add(new Border { Height = 1, Background = Hex("#ECE6EA"), Margin = new Thickness(0, 10, 0, 10) });
            var foot = new TextBlock { FontFamily = Look.Soft, FontSize = 11.5, Foreground = muted, TextWrapping = TextWrapping.Wrap };
            foot.Inlines.Add(new System.Windows.Documents.Run("글꼴: 주아 · 고운돋움 (SIL Open Font License 1.1)  "));
            var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("라이선스 보기")) { Foreground = Hex("#4F6FB8") };
            foot.Inlines.Add(link);
            foot.Inlines.Add(new System.Windows.Documents.Run("\nmade by " + Program.MadeBy + " · v" + Program.Version + "  "));
            var upd = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("업데이트 확인")) { Foreground = Hex("#4F6FB8") };
            upd.Click += delegate { Updater.CheckNow(); };
            foot.Inlines.Add(upd);
            sp.Children.Add(foot);
            var win = new Window
            {
                Title = "빼꼼 친구들 사용법", Width = 520, Height = 640, Owner = owner, WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ShowInTaskbar = false, ResizeMode = ResizeMode.CanResize, Background = Brushes.White,
                Content = new ScrollViewer { Content = sp, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }
            };
            // 작은 화면에서도 다 들어가게
            Rect wa = SystemParameters.WorkArea;
            if (win.Height > wa.Height - 20) win.Height = wa.Height - 20;
            link.Click += delegate { ShowFontLicense(win); };
            if (ShotPath != null && ShotMode == "help") // 확인용: 도움말 창을 그림으로 저장
            {
                var shot = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                shot.Tick += delegate
                {
                    shot.Stop();
                    var el = (FrameworkElement)win.Content;
                    var rtb = new RenderTargetBitmap((int)el.ActualWidth, (int)el.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                    rtb.Render(el);
                    var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
                    using (var fs = File.Create(ShotPath.Replace(".png", "-help.png"))) enc.Save(fs);
                    win.Close();
                };
                win.ContentRendered += delegate { shot.Start(); };
            }
            win.ShowDialog();
        }
        // 앱에 넣은 글꼴 두 개의 SIL OFL 라이선스 전문 보기
        // 확인용: 라이선스 창이 열리고 두 글꼴 전문이 다 들어 있는지
        public static void LicenseTest(string outFile)
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
            t.Tick += delegate
            {
                t.Stop();
                foreach (Window x in Application.Current.Windows)
                {
                    var box = x.Content as TextBox;
                    if (box != null) File.WriteAllText(outFile, "창: " + x.Title + "\n글자 수: " + box.Text.Length + "\nJua: " + box.Text.Contains("Jua Project") + "\nGowun: " + box.Text.Contains("Gowun Dodum Project") + "\nOFL: " + box.Text.Contains("SIL OPEN FONT LICENSE"));
                    x.Close();
                }
            };
            t.Start();
            ShowFontLicense(null);
        }

        static void ShowFontLicense(Window owner)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("이 앱의 글꼴: 주아(Jua), 고운돋움(Gowun Dodum)");
            sb.AppendLine("두 글꼴 모두 SIL Open Font License 1.1 로 배포되며, 앱에는 자주 쓰는 글자만 잘라 넣었어요.");
            sb.AppendLine();
            foreach (var f in new[] { "fonts/jua-ofl.txt", "fonts/gowundodum-ofl.txt" })
            {
                try
                {
                    var res = Application.GetResourceStream(new Uri(f, UriKind.Relative));
                    using (var r = new StreamReader(res.Stream, System.Text.Encoding.UTF8)) sb.AppendLine(r.ReadToEnd());
                }
                catch { sb.AppendLine("(" + f + " 를 읽지 못했어요)"); }
                sb.AppendLine("────────────────────────────");
            }
            var box = new TextBox { Text = sb.ToString(), IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, BorderThickness = new Thickness(0), Padding = new Thickness(14), FontSize = 12.5, FontFamily = new FontFamily("Malgun Gothic") };
            var win = new Window { Title = "글꼴 정보", Width = 560, Height = 520, Owner = owner, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = box, ShowInTaskbar = false, ResizeMode = ResizeMode.CanResize };
            win.ShowDialog();
        }

        static Brush Hex(string c)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c));
            b.Freeze();
            return b;
        }

        // 한 명만 고르기 (친구 바꾸기)
        public static string Show(Settings cfg, string initial)
        {
            var r = ShowMany(cfg, initial, 1);
            return r == null ? null : r[0];
        }

        // 고르기 창은 한 번에 하나만 (알림 영역 메뉴 등에서 두 번째 창이 겹쳐 열리지 않게)
        public static bool Busy { get; private set; }

        // maxPick 명까지 한 번에 골라 데려오기. 취소하면 null
        public static List<string> ShowMany(Settings cfg, string initial, int maxPick)
        {
            if (Busy) return null;
            Busy = true;
            try { return ShowManyCore(cfg, initial, maxPick); }
            finally { Busy = false; }
        }

        static List<string> ShowManyCore(Settings cfg, string initial, int maxPick)
        {
            Window w;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Picker.xaml")) w = (Window)XamlReader.Load(s);
            var appIcon = Tools.WindowIcon();
            if (appIcon != null) w.Icon = appIcon;   // 작업표시줄 아이콘
            w.FontFamily = Look.Soft;           // 본문: 고운돋움
            w.Resources["Cute"] = Look.Cute;  // 제목·이름·버튼: 주아
            Func<string, object> N = w.FindName;
            // 작은 화면(노트북 1366×768, 150% 배율 등)에서도 창이 다 보이도록 줄인다
            {
                Rect wa = SystemParameters.WorkArea;
                double k = Math.Min(1, Math.Min((wa.Height - 8) / w.Height, (wa.Width - 8) / w.Width));
                if (k < 1) { ((FrameworkElement)w.Content).LayoutTransform = new ScaleTransform(k, k); w.Width *= k; w.Height *= k; }
            }
            ((Button)N("HelpBtn")).Click += delegate { ShowHelp(w); };
            ((TextBlock)N("MadeBy")).Text = "made by " + Program.MadeBy + " · v" + Program.Version;
            var catList = (StackPanel)N("CatList");
            var cardPanel = (WrapPanel)N("CardPanel");
            var cardScroll = (ScrollViewer)N("CardScroll");
            var editPanel = (ScrollViewer)N("EditPanel");
            var editSections = (StackPanel)N("EditSections");
            var nameBox = (TextBox)N("NameBox");
            var importPanel = (StackPanel)N("ImportPanel");
            var codeBox = (TextBox)N("CodeBox");
            var importMsg = (TextBlock)N("ImportMsg");
            var gestPanel = (WrapPanel)N("GestPanel");
            var figHost = (Viewbox)N("FigHost");
            var search = (TextBox)N("SearchBox");
            var hint = (TextBlock)N("SearchHint");
            var gridTitle = (TextBlock)N("GridTitle");
            var gridCount = (TextBlock)N("GridCount");
            var empty = (TextBlock)N("EmptyText");
            var pvName = (TextBlock)N("PvName");
            var pvDesc = (TextBlock)N("PvDesc");
            var pvTags = (TextBlock)N("PvTags");
            var pvNote = (TextBlock)N("PvNote");
            var customBar = (StackPanel)N("CustomBar");
            var deleteBtn = (Button)N("DeleteBtn");
            var okBtn = (Button)N("OkBtn");
            var randomBtn = (Button)N("RandomBtn");
            var subtitle = (TextBlock)N("Subtitle");
            var sizeXS = (RadioButton)N("SizeXS"); var sizeS = (RadioButton)N("SizeS"); var sizeM = (RadioButton)N("SizeM"); var sizeL = (RadioButton)N("SizeL"); var sizeXL = (RadioButton)N("SizeXL");
            var moreBtn = (Button)N("MoreSettings");
            var talk = (CheckBox)N("TalkToggle"); var snow = (CheckBox)N("SnowToggle"); var together = (CheckBox)N("TogetherToggle");
            ((Image)N("AppIcon")).Source = Tools.IconFrame(52);

            // 별 점점이 바탕
            var stars = (Canvas)N("Stars");
            var rnd = new Random(7);
            for (int i = 0; i < 46; i++)
            {
                var d = new Ellipse { Width = 2, Height = 2, Fill = new SolidColorBrush(Color.FromArgb((byte)rnd.Next(70, 160), 255, 255, 255)) };
                Canvas.SetLeft(d, rnd.Next(4, 282)); Canvas.SetTop(d, rnd.Next(4, 160));
                stars.Children.Add(d);
            }

            var cardStyle = (Style)w.FindResource("Card");
            var catStyle = (Style)w.FindResource("Cat");
            var chipStyle = (Style)w.FindResource("Chip");
            var toggleStyle = (Style)w.FindResource("ChipToggle");
            var swatchStyle = (Style)w.FindResource("Swatch");

            Friend sel = Catalog.Find(initial) ?? Catalog.Friends[0];
            string cat = sel.Custom ? Catalog.Mine : "all", gesture = null, mode = "grid";
            var previewArts = new List<Art>();
            double baseW = 128; // 미리보기 친구 한 명의 폭 (크기 설정에 따라)
            var cards = new Dictionary<int, System.Windows.Controls.Primitives.ToggleButton>();
            var multiToggle = (CheckBox)N("MultiToggle");
            bool multi = false, syncing = false;
            var chosen = new List<Friend>(); // 여러 명 고르기에서 체크한 친구 (순서대로)
            Action updateOk = null;
            var catButtons = new Dictionary<string, RadioButton>();
            Dictionary<string, string> draft = null;  // 만들고 있는 친구 정의
            Friend draftFriend = null, replacing = null, deleteArmed = null;
            Action buildEditor = null;

            Func<Friend> shown = () => mode == "edit" ? draftFriend : sel;

            Action<string> note = msg =>
            {
                pvNote.Text = msg ?? "";
                pvNote.Visibility = string.IsNullOrEmpty(msg) ? Visibility.Collapsed : Visibility.Visible;
            };
            updateOk = () =>
            {
                if (mode == "edit") { okBtn.Content = "이 친구 저장하기"; okBtn.IsEnabled = true; return; }
                if (mode == "import") { okBtn.Content = "이 코드로 불러오기"; okBtn.IsEnabled = true; return; }
                if (multi)
                {
                    okBtn.Content = chosen.Count == 0 ? "데려올 친구를 체크해 주세요" : chosen.Count + "명 함께 데려오기";
                    okBtn.IsEnabled = chosen.Count > 0;
                }
                else { okBtn.Content = "이 친구 데려오기"; okBtn.IsEnabled = true; }
            };
            // 여러 명 고르기 중이면 미리보기에 체크한 친구들이 나란히 선다
            Func<bool> inGroup = () => multi && mode == "grid" && chosen.Count > 0;
            Action drawPreview = () =>
            {
                foreach (var a in previewArts) a.Stop();
                previewArts.Clear();
                if (inGroup())
                {
                    var row = new StackPanel { Orientation = Orientation.Horizontal };
                    foreach (var f in chosen)
                    {
                        var a = Art.Load(f, gesture ?? f.DefaultGesture);
                        previewArts.Add(a);
                        row.Children.Add(a.Root);
                    }
                    figHost.Child = row;
                    figHost.Width = chosen.Count == 1 ? baseW : Math.Min(282, chosen.Count * baseW * 0.72);
                }
                else
                {
                    var f = shown();
                    var a = Art.Load(f, gesture ?? f.DefaultGesture);
                    previewArts.Add(a);
                    figHost.Child = a.Root;
                    figHost.Width = baseW;
                }
                foreach (var a in previewArts) a.Start();
            };
            Action drawGestures = () =>
            {
                gestPanel.Children.Clear();
                var f = shown();
                bool grp = inGroup();
                string cur = gesture ?? (grp ? "idle" : f.DefaultGesture);
                foreach (var g in Catalog.Gestures)
                {
                    if (grp ? !chosen.Any(x => x.Has(g.Id)) : !f.Has(g.Id)) continue;
                    var gi = g;
                    var b = new RadioButton { Style = chipStyle, GroupName = "gest", Content = g.Name, ToolTip = g.When, IsChecked = g.Id == cur };
                    b.Checked += delegate { gesture = gi.Id; drawPreview(); };
                    gestPanel.Children.Add(b);
                }
            };
            Action showInfo = () =>
            {
                var f = shown();
                if (inGroup())
                {
                    pvName.Text = chosen.Count + "명 함께 데려가요";
                    pvDesc.Text = string.Join(", ", chosen.Select(x => x.Name));
                    pvTags.Text = "아래 제스처를 누르면 다 같이 해요";
                    customBar.Visibility = Visibility.Collapsed;
                }
                else
                {
                    pvName.Text = f.Name; pvDesc.Text = f.Desc; pvTags.Text = f.Tags;
                    customBar.Visibility = mode != "edit" && sel.Custom ? Visibility.Visible : Visibility.Collapsed;
                }
                deleteArmed = null;
                deleteBtn.Content = "지우기";
            };
            Action<Friend> pick = f =>
            {
                sel = f; gesture = null;
                note(null);
                if (!multi) { syncing = true; foreach (var kv in cards) kv.Value.IsChecked = kv.Key == f.Index; syncing = false; }
                showInfo(); drawGestures(); drawPreview();
            };
            Action filter = () =>
            {
                string q = search.Text.Trim().ToLowerInvariant();
                hint.Visibility = search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                int n = 0;
                foreach (var f in Catalog.Friends)
                {
                    System.Windows.Controls.Primitives.ToggleButton card;
                    if (!cards.TryGetValue(f.Index, out card)) continue;
                    bool ok = (cat == "all" || f.Cat == cat) && (q == "" || (f.Name + " " + f.Tags).ToLowerInvariant().Contains(q));
                    card.Visibility = ok ? Visibility.Visible : Visibility.Collapsed;
                    if (ok) n++;
                }
                if (mode == "grid")
                {
                    gridTitle.Text = q != "" ? "찾은 친구" : Catalog.CatName(cat);
                    gridCount.Text = n + "명";
                }
                empty.Text = q == "" && cat == Catalog.Mine
                    ? "아직 만든 친구가 없어요. 왼쪽 아래 '＋ 나만의 친구 만들기'로 만들거나, 받은 친구 코드를 붙여 넣어 보세요."
                    : "'" + search.Text.Trim() + "'에 맞는 친구가 없어요. 다른 말로 찾아보세요.";
                empty.Visibility = n == 0 ? Visibility.Visible : Visibility.Collapsed;
            };

            // 분류
            Action buildCats = () =>
            {
                catList.Children.Clear();
                catButtons.Clear();
                foreach (var c in Catalog.Cats)
                {
                    var id = c.Key;
                    int count = id == "all" ? Catalog.Friends.Count : Catalog.Friends.Count(f => f.Cat == id);
                    var row = new DockPanel { LastChildFill = false };
                    var cnt = new TextBlock { Text = count.ToString(), FontSize = 12, Opacity = .65, VerticalAlignment = VerticalAlignment.Center };
                    DockPanel.SetDock(cnt, Dock.Right);
                    row.Children.Add(new TextBlock { Text = c.Value, VerticalAlignment = VerticalAlignment.Center });
                    row.Children.Add(cnt);
                    var b = new RadioButton { Style = catStyle, GroupName = "cat", Content = row, IsChecked = id == cat, HorizontalContentAlignment = HorizontalAlignment.Stretch };
                    AutomationProperties.SetName(b, c.Value);
                    b.Checked += delegate { cat = id; filter(); };
                    catList.Children.Add(b);
                    catButtons[id] = b;
                }
                subtitle.Text = "친구 " + Catalog.Friends.Count + "명 · 제스처 " + Catalog.Gestures.Count + "가지";
            };

            // 카드 (그림은 창이 뜬 뒤에 조금씩 채움)
            var pending = new Queue<KeyValuePair<Image, Friend>>();
            DispatcherTimer filler = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(1) };
            filler.Tick += delegate
            {
                for (int i = 0; i < 6 && pending.Count > 0; i++) { var kv = pending.Dequeue(); kv.Key.Source = Thumb(kv.Value); }
                if (pending.Count == 0) filler.Stop();
            };
            Action buildCards = () =>
            {
                cardPanel.Children.Clear();
                cards.Clear();
                pending.Clear();
                foreach (var f in Catalog.Friends)
                {
                    var fi = f;
                    var img = new Image { Width = 84, Height = 84 };
                    var rb = new System.Windows.Controls.Primitives.ToggleButton { Style = cardStyle, Content = img, Tag = f.Name, IsChecked = multi ? chosen.Contains(f) : f == sel };
                    AutomationProperties.SetName(rb, f.Name);
                    // 마우스·키보드·화면 읽기 프로그램 어느 쪽으로 눌러도 같게 동작하도록 Checked/Unchecked 로 처리
                    rb.Checked += delegate
                    {
                        if (syncing) return;
                        if (!multi) { pick(fi); return; }
                        if (chosen.Count >= maxPick)
                        {
                            syncing = true; rb.IsChecked = false; syncing = false;
                            pick(fi); note("한 번에 " + maxPick + "명까지 데려올 수 있어요.");
                            return;
                        }
                        if (!chosen.Contains(fi)) chosen.Add(fi);
                        pick(fi);
                        updateOk();
                    };
                    rb.Unchecked += delegate
                    {
                        if (syncing) return;
                        if (!multi) { syncing = true; rb.IsChecked = true; syncing = false; return; } // 한 명 고르기에서는 늘 하나가 골라져 있음
                        chosen.Remove(fi);
                        pick(fi);
                        updateOk();
                    };
                    cards[f.Index] = rb;
                    cardPanel.Children.Add(rb);
                    if (thumbs.ContainsKey(f.Index)) img.Source = thumbs[f.Index]; else pending.Enqueue(new KeyValuePair<Image, Friend>(img, f));
                }
                if (w.IsLoaded && pending.Count > 0) filler.Start();
            };

            Action<string> setMode = m =>
            {
                mode = m;
                cardScroll.Visibility = m == "grid" ? Visibility.Visible : Visibility.Collapsed;
                editPanel.Visibility = m == "edit" ? Visibility.Visible : Visibility.Collapsed;
                importPanel.Visibility = m == "import" ? Visibility.Visible : Visibility.Collapsed;
                gridCount.Visibility = m == "grid" ? Visibility.Visible : Visibility.Collapsed;
                if (m == "edit") gridTitle.Text = replacing != null ? "친구 고치기" : "나만의 친구 만들기";
                if (m == "import") gridTitle.Text = "친구 코드 붙여넣기";
                multiToggle.Visibility = m == "grid" && maxPick > 1 ? Visibility.Visible : Visibility.Collapsed;
                search.IsEnabled = m == "grid";
                updateOk();
                randomBtn.Content = m == "grid" ? "아무나 골라 줘" : "취소";
                gesture = null;
                showInfo(); drawGestures(); drawPreview();
                if (m == "grid") filter();
            };

            // ── 나만의 친구 만들기 ──
            Action updateDraft = () =>
            {
                draft["n"] = Parts.CleanName(nameBox.Text).Length > 0 ? Parts.CleanName(nameBox.Text) : "나만의 " + Parts.Kind(draft);
                draftFriend = new Friend
                {
                    Index = -1, Name = draft["n"], Cat = Catalog.Mine, Custom = true, Def = new Dictionary<string, string>(draft),
                    HasItem = draft.ContainsKey("item"), Desc = Parts.Describe(draft), Tags = Parts.Tags(draft)
                };
                if (gesture != null && !draftFriend.Has(gesture)) gesture = null;
                showInfo(); drawGestures(); drawPreview();
            };
            Action<string> section = title =>
                editSections.Children.Add(new TextBlock { Text = title, FontSize = 14, FontFamily = Look.Cute, Foreground = Hex("#6A6372"), Margin = new Thickness(2, 6, 0, 8) });
            // 칩 줄: 고르면 key 에 값을 넣는다 (빈 값이면 지움). rebuild 면 아래 칸들을 다시 그림
            Action<string, IEnumerable<KeyValuePair<string, string>>, bool, Action<string>> chips = (key, options, rebuild, custom) =>
            {
                var wrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
                string group = Guid.NewGuid().ToString("N");
                string cur = Parts.Get(draft, key);
                foreach (var o in options)
                {
                    var val = o.Key;
                    var b = new RadioButton { Style = chipStyle, GroupName = group, Content = o.Value, IsChecked = val == cur };
                    b.Checked += delegate
                    {
                        if (custom != null) custom(val);
                        else if (val == "") draft.Remove(key); else draft[key] = val;
                        if (rebuild) buildEditor();
                        updateDraft();
                    };
                    wrap.Children.Add(b);
                }
                editSections.Children.Add(wrap);
            };
            Action<string, string[]> swatches = (key, palette) =>
            {
                var wrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
                string group = Guid.NewGuid().ToString("N");
                string cur = Parts.Get(draft, key).ToUpperInvariant();
                var list = palette.ToList();
                if (cur != "" && !list.Any(c => c.ToUpperInvariant() == cur)) list.Insert(0, cur); // 지금 색도 보이게
                foreach (var c in list)
                {
                    var col = c;
                    var b = new RadioButton { Style = swatchStyle, GroupName = group, Background = Hex(c), ToolTip = c, IsChecked = c.ToUpperInvariant() == cur };
                    AutomationProperties.SetName(b, c);
                    b.Checked += delegate { draft[key] = col; updateDraft(); };
                    wrap.Children.Add(b);
                }
                editSections.Children.Add(wrap);
            };
            Func<Dictionary<string, string>, IEnumerable<KeyValuePair<string, string>>> withNone = names =>
                new[] { new KeyValuePair<string, string>("", "없음") }.Concat(names);

            buildEditor = () =>
            {
                editSections.Children.Clear();
                bool human = Parts.Get(draft, "k") == "h";
                string k = Parts.Get(draft, "k"), s = Parts.Get(draft, "s");

                section("종류");
                var kinds = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("human", "사람") };
                if (k == "o") kinds.Insert(0, new KeyValuePair<string, string>("obj", Parts.Kind(draft)));
                kinds.AddRange(Mochi.Species.Select(id => new KeyValuePair<string, string>(id, Parts.SpeciesLabel(id))));
                // 종류 칩은 draft 의 s/k 에서 현재 값을 계산해야 해서 임시 키로 처리
                draft["__kind"] = human ? "human" : k == "o" ? "obj" : s;
                chips("__kind", kinds, true, v =>
                {
                    if (v == "obj") return;
                    bool autoName = Parts.CleanName(nameBox.Text) == "나만의 " + Parts.Kind(draft); // 이름을 아직 안 바꿨으면 종류에 맞춰 같이 바꿈
                    Parts.SetSpecies(draft, v);
                    if (autoName) nameBox.Text = "나만의 " + Parts.Kind(draft);
                });
                draft.Remove("__kind");

                section(human ? "피부 색" : "몸 색");
                swatches("col", human ? Parts.SkinColors : Parts.BodyColors);
                if (human)
                {
                    section("머리 모양");
                    chips("hair", Parts.HairNames, false, null);
                    section("머리 색");
                    swatches("hairC", Parts.HairColors);
                    section("옷 색");
                    swatches("clothes", Parts.AccentColors);
                    section("옷 무늬");
                    chips("suit", Parts.SuitNames, false, null);
                }
                section("모자");
                chips("hat", withNone(Parts.HatNames), true, null);
                if (Parts.HatColor.Contains(Parts.Get(draft, "hat"))) { section("모자 색"); swatches("hc", Parts.AccentColors); }
                section("목");
                chips("neck", withNone(Parts.NeckNames), true, null);
                if (Parts.Get(draft, "neck") != "") { section("목 장식 색"); swatches("nc", Parts.AccentColors); }
                section("소품");
                chips("item", withNone(Parts.ItemNames), true, null);
                if (Parts.ItemColor.Contains(Parts.Get(draft, "item"))) { section("소품 색"); swatches("ic", Parts.AccentColors); }
                section("눈");
                chips("eyes", Parts.EyeNames, false, null);
                section("꾸미기");
                var extras = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
                foreach (var e in new[] { Tuple.Create("glasses", "안경"), Tuple.Create("antler", "사슴뿔"), Tuple.Create("elfEars", "요정 귀"), Tuple.Create("snow", "눈 쌓이기") })
                {
                    var key = e.Item1;
                    var cb = new CheckBox { Style = toggleStyle, Content = e.Item2, IsChecked = draft.ContainsKey(key) };
                    cb.Checked += delegate { draft[key] = "1"; updateDraft(); };
                    cb.Unchecked += delegate { draft.Remove(key); updateDraft(); };
                    extras.Children.Add(cb);
                }
                editSections.Children.Add(extras);
            };
            Action<Friend, Friend> startEdit = (template, replace) =>
            {
                replacing = replace;
                draft = new Dictionary<string, string>(template.Def);
                draft.Remove("c");
                if (replace == null) draft["n"] = "나만의 " + Parts.Kind(draft);
                nameBox.Text = draft["n"];
                buildEditor();
                updateDraft();
                setMode("edit");
                editPanel.ScrollToTop();
                nameBox.Focus();
                nameBox.SelectAll();
            };
            nameBox.TextChanged += delegate
            {
                if (mode != "edit" || draft == null) return;
                draft["n"] = Parts.CleanName(nameBox.Text).Length > 0 ? Parts.CleanName(nameBox.Text) : "나만의 " + Parts.Kind(draft);
                draftFriend.Name = draft["n"];
                draftFriend.Def["n"] = draft["n"];
                pvName.Text = draft["n"];
            };
            Action saveCustoms = () => { Catalog.SaveCustoms(cfg); cfg.Save(); };
            Action<Friend> showFriend = f =>
            {
                cat = f.Custom ? Catalog.Mine : "all";
                search.Text = "";
                buildCats(); buildCards();
                setMode("grid");
                pick(f);
                cards[f.Index].BringIntoView();
            };
            Action saveDraft = () =>
            {
                string oldName = replacing != null ? replacing.Name : null;
                int inChosen = replacing != null ? chosen.IndexOf(replacing) : -1;
                if (replacing != null) thumbs.Remove(replacing.Index); // 옛 모습 썸네일은 버림
                var f = Catalog.AddCustom(draft, replacing);
                if (inChosen >= 0) chosen[inChosen] = f; // 여러 명 고르기 목록도 새 모습으로
                if (oldName != null && oldName != f.Name)
                    foreach (var slot in cfg.Slots) if (slot.Character == oldName) slot.Character = f.Name;
                saveCustoms();
                replacing = null;
                showFriend(f);
                note(oldName != null ? "고친 모습을 저장했어요." : "'" + f.Name + "'" + Lines.Josa(f.Name, "을", "를").Substring(f.Name.Length) + " 저장했어요. 이제 데려올 수 있어요.");
            };

            ((Button)N("NewBtn")).Click += delegate { startEdit(sel, null); };
            ((Button)N("EditBtn")).Click += delegate { if (sel.Custom) startEdit(sel, sel); };
            ((Button)N("CopyBtn")).Click += delegate
            {
                try { Clipboard.SetText(FriendCode.Encode(sel.Def)); note("친구 코드를 복사했어요. 메신저에 붙여 넣어 보내 주세요."); }
                catch { note("복사하지 못했어요. 다시 한 번 눌러 주세요."); }
            };
            deleteBtn.Click += delegate
            {
                if (!sel.Custom) return;
                if (cfg.Slots.Any(x => x.Character == sel.Name))
                {
                    note("지금 화면에 나와 있는 친구는 지울 수 없어요. 우클릭 메뉴의 '이 친구만 보내기'로 먼저 보내 주세요.");
                    return;
                }
                if (deleteArmed != sel) { deleteArmed = sel; deleteBtn.Content = "정말 지울까요? 한 번 더 누르세요"; return; }
                string name = sel.Name;
                chosen.Remove(sel);
                thumbs.Remove(sel.Index);
                Catalog.Remove(sel);
                saveCustoms();
                var next = Catalog.Customs.FirstOrDefault() ?? Catalog.Friends[0];
                showFriend(next);
                note("'" + name + "' 친구를 지웠어요.");
            };
            ((Button)N("ImportBtn")).Click += delegate
            {
                setMode("import");
                importMsg.Text = "";
                try { string clip = Clipboard.ContainsText() ? Clipboard.GetText() : ""; if (clip.IndexOf("PKB1-", StringComparison.OrdinalIgnoreCase) >= 0) codeBox.Text = clip.Trim(); } catch { }
                codeBox.Focus();
            };
            ((Button)N("ImportGo")).Click += delegate
            {
                var d = FriendCode.Decode(codeBox.Text);
                if (d == null)
                {
                    importMsg.Foreground = Hex("#C24A5C");
                    importMsg.Text = "코드를 읽지 못했어요. PKB1- 부터 끝까지 빠짐없이 복사했는지 확인해 주세요.";
                    return;
                }
                var f = Catalog.AddCustom(d, null);
                saveCustoms();
                codeBox.Text = "";
                showFriend(f);
                note("'" + f.Name + "' 친구가 왔어요!");
            };

            // ── 크기·설정 ──
            // 크기 단계: 설정 창·친구 메뉴와 같은 5가지 (아주 작게 0.55 ~ 아주 크게 1.6)
            double[] widths = { 76, 96, 128, 160, 184 };
            Func<double, int> level = sc => sc < 0.65 ? 0 : sc < 0.9 ? 1 : sc <= 1.15 ? 2 : sc < 1.45 ? 3 : 4;
            var sizeRadios = new[] { sizeXS, sizeS, sizeM, sizeL, sizeXL };
            Action<double> setSize = sc => { baseW = widths[level(sc)]; drawPreview(); };
            double scale = cfg.Scale;
            sizeRadios[level(scale)].IsChecked = true;
            setSize(scale);
            sizeXS.Checked += delegate { scale = 0.55; setSize(scale); };
            sizeS.Checked += delegate { scale = 0.75; setSize(scale); };
            sizeM.Checked += delegate { scale = 1.0; setSize(scale); };
            sizeL.Checked += delegate { scale = 1.3; setSize(scale); };
            sizeXL.Checked += delegate { scale = 1.6; setSize(scale); };
            talk.IsChecked = cfg.Talk;
            snow.IsChecked = cfg.Snow;
            together.IsChecked = cfg.Together;
            // 나머지 설정(혼자 놀기·숨바꼭질·알림·D-day·자동 실행…)은 설정 창에서. 여기서 바꾼 것도 먼저 넘겨주고, 닫으면 다시 받아 온다
            moreBtn.Click += delegate
            {
                cfg.Scale = scale; cfg.Talk = talk.IsChecked == true; cfg.Snow = snow.IsChecked == true; cfg.Together = together.IsChecked == true;
                SettingsWindow.Open(cfg, w);
                double newScale = cfg.Scale;
                var rb = sizeRadios[level(newScale)];
                if (rb.IsChecked != true) rb.IsChecked = true;
                scale = newScale;
                setSize(scale);
                talk.IsChecked = cfg.Talk; snow.IsChecked = cfg.Snow; together.IsChecked = cfg.Together;
            };

            search.TextChanged += delegate { if (mode != "grid") setMode("grid"); filter(); };
            okBtn.Click += delegate
            {
                if (mode == "edit") { saveDraft(); return; }
                if (mode == "import") { ((Button)N("ImportGo")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); return; }
                if (multi && chosen.Count == 0) return;
                w.DialogResult = true;
            };
            // 여러 명 함께 고르기: 켜면 지금 고른 친구부터 체크된 채로 시작
            multiToggle.Content = "여러 명 함께 고르기 (최대 " + maxPick + "명)";
            multiToggle.Checked += delegate
            {
                multi = true;
                chosen.Clear(); chosen.Add(sel);
                syncing = true; foreach (var kv in cards) kv.Value.IsChecked = kv.Key == sel.Index; syncing = false;
                gesture = null; showInfo(); drawGestures(); drawPreview();
                note("데려올 친구를 차례로 눌러 체크해 주세요. 다시 누르면 빠져요.");
                updateOk();
            };
            multiToggle.Unchecked += delegate
            {
                multi = false;
                chosen.Clear();
                syncing = true; foreach (var kv in cards) kv.Value.IsChecked = kv.Key == sel.Index; syncing = false;
                gesture = null; showInfo(); drawGestures(); drawPreview();
                note(null);
                updateOk();
            };
            randomBtn.Click += delegate
            {
                if (mode != "grid") { replacing = null; setMode("grid"); return; }
                if (multi) // 여러 명 고르기 중이면 빈자리만큼 아무나 채움
                {
                    var rest = Catalog.Friends.Where(f => !chosen.Contains(f)).OrderBy(f => Guid.NewGuid()).Take(maxPick - chosen.Count).ToList();
                    if (rest.Count == 0) { note("이미 " + maxPick + "명을 다 골랐어요."); return; }
                    search.Text = ""; cat = "all"; catButtons["all"].IsChecked = true; filter();
                    syncing = true;
                    foreach (var f in rest) { chosen.Add(f); cards[f.Index].IsChecked = true; }
                    syncing = false;
                    pick(rest[rest.Count - 1]);
                    cards[rest[rest.Count - 1].Index].BringIntoView();
                    updateOk();
                    return;
                }
                var pool = Catalog.Friends.Where(f => f != sel).ToList();
                var f2 = pool[new Random().Next(pool.Count)];
                search.Text = ""; cat = "all"; catButtons["all"].IsChecked = true; filter();
                pick(f2);
                cards[f2.Index].BringIntoView();
            };
            // 만들기·붙여넣기 중에 Esc 는 창을 닫지 않고 도감으로 돌아감
            w.PreviewKeyDown += (s2, e2) =>
            {
                if (e2.Key == Key.Escape && mode != "grid") { e2.Handled = true; replacing = null; setMode("grid"); }
                else if (e2.Key == Key.Enter && mode == "import" && codeBox.IsKeyboardFocused) { e2.Handled = true; ((Button)N("ImportGo")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); }
                else if (e2.Key == Key.Enter && search.IsKeyboardFocused) e2.Handled = true; // 찾기 칸에서 Enter 로 데려오지 않음
            };
            // 테두리 없는 창이라도 작업표시줄 버튼으로 최소화·복원되게 최소화 상자 속성을 켠다
            w.SourceInitialized += delegate
            {
                var h = new WindowInteropHelper(w).Handle;
                SetWindowLong(h, -16, GetWindowLong(h, -16) | 0x00020000); // WS_MINIMIZEBOX
            };
            ((Button)N("MinBtn")).Click += delegate { w.WindowState = WindowState.Minimized; };
            w.ContentRendered += delegate { w.Activate(); };
            ((Grid)N("TitleBar")).MouseLeftButtonDown +=(s2, e2) => { if (e2.OriginalSource is Grid || e2.OriginalSource is TextBlock) { try { w.DragMove(); } catch { } } };

            buildCats();
            buildCards();
            filter();
            pick(sel);
            multiToggle.Visibility = maxPick > 1 ? Visibility.Visible : Visibility.Collapsed;
            updateOk();
            w.ContentRendered += delegate { filler.Start(); System.Windows.Controls.Primitives.ToggleButton rb; if (cards.TryGetValue(sel.Index, out rb)) rb.BringIntoView(); };
            if (ShotPath != null)
            {
                var shot = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
                shot.Tick += delegate
                {
                    shot.Stop();
                    var el = (FrameworkElement)w.Content;
                    var rtb = new RenderTargetBitmap((int)el.ActualWidth, (int)el.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                    rtb.Render(el);
                    var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
                    using (var fs = File.Create(ShotPath)) enc.Save(fs);
                    w.DialogResult = false;
                };
                w.ContentRendered += delegate
                {
                    if (ShotMode == "edit") startEdit(sel, null);
                    if (ShotMode == "import") ((Button)N("ImportBtn")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if (ShotMode == "settings") ((ScrollViewer)N("RightScroll")).ScrollToBottom();
                    if (ShotMode == "help") { ShowHelp(w); shot.Interval = TimeSpan.FromMilliseconds(300); }
                    if (ShotMode == "size") { var rs = (ScrollViewer)N("RightScroll"); rs.ScrollToBottom(); rs.UpdateLayout(); rs.ScrollToVerticalOffset(rs.ScrollableHeight - 250); }
                    shot.Start();
                };
            }
            bool? result = w.ShowDialog();
            filler.Stop();
            foreach (var a in previewArts) a.Stop();
            if (result != true) return null;
            var picked = multi && chosen.Count > 0 ? chosen.Select(f => f.Name).ToList() : new List<string> { sel.Name };
            cfg.Scale = scale;
            cfg.Talk = talk.IsChecked == true;
            cfg.Snow = snow.IsChecked == true;
            cfg.Together = together.IsChecked == true;
            return picked;
        }
    }
}
