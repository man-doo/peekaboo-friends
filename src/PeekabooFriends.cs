// 빼꼼 친구들 — 작업표시줄 위에 사는 말랑 찹쌀떡 친구들
//
// 실행 파일 하나로 동작한다. 바깥에 남기는 것은 두 가지뿐:
//   1) %LOCALAPPDATA%\PeekabooFriends\settings.ini (설정·내가 만든 친구)
//   2) 메뉴에서 "자동 실행"을 켰을 때만, 시작프로그램 폴더의 바로가기 하나
// 레지스트리는 건드리지 않는다.
//
// 그림: 친구 정의(friends.tsv.gz)를 Mochi 엔진(Mochi.cs)이 SVG 로 그리고,
// SvgBuilder 가 SVG + app.css(키프레임)를 WPF 도형과 애니메이션으로 옮긴다.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Xml;
using Path = System.Windows.Shapes.Path;

[assembly: AssemblyTitle("빼꼼 친구들")]
[assembly: AssemblyProduct("빼꼼 친구들")]
[assembly: AssemblyDescription("Christmas desktop friends")]
[assembly: AssemblyVersion("1.2.1.0")]
[assembly: AssemblyFileVersion("1.2.1.0")]

namespace PeekabooFriends
{
    static class Program
    {
        public const string AppName = "빼꼼 친구들";
        public const string Version = "1.2.1";      // 고르기 창 구석·도움말에 보임
        public const string MadeBy = "liger";
        public static bool AfterUpdate; // 업데이트로 방금 바뀐 새 버전이 켜지는 중

        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                bool afterUpdate = AfterUpdate = args.Contains("--after-update");
                bool dev = Dev.On; // 빌드·확인용 옵션은 이 표시가 있을 때만
                if (!dev) args = new string[0];
                if (args.Length == 3 && args[0] == "--parity") { Tools.Parity(args[1], args[2]); return 0; }
                if (args.Length == 2 && args[0] == "--settings-shot")
                {
                    new Application();
                    SettingsWindow.ShotPath = args[1];
                    var sc = new Settings { Break = 60 };
                    sc.Slots.Clear();
                    sc.DDays.Add(new DDay { Name = "내 생일", Date = DateTime.Today.AddDays(12), Yearly = true });
                    sc.DDays.Add(new DDay { Name = "월급날", Date = DateTime.Today, Every = Repeat.Monthly, Day = 25, Move = Shift.Before });
                    SettingsWindow.Open(sc, null);
                    return 0;
                }
                if (args.Length == 2 && args[0] == "--lines-test") { Tools.LinesTest(args[1]); return 0; }
                if (args.Length == 2 && args[0] == "--screens") { File.WriteAllText(args[1], Screens.Describe(), new UTF8Encoding(false)); return 0; }
                if (args.Length == 2 && args[0] == "--icon") { Tools.MakeIcon(args[1]); return 0; }
                if (args.Length == 2 && args[0] == "--sheet") { Tools.MakeSheet(args[1]); return 0; }
                if (args.Length == 2 && args[0] == "--gestures") { Tools.MakeGestureSheet(args[1]); return 0; }
                if (args.Length == 2 && args[0] == "--picker-shot") { new Application(); Picker.ShotPath = args[1]; Picker.Show(new Settings(), "치즈냥"); return 0; }
                if (args.Length == 3 && args[0] == "--picker-shot") { new Application(); Picker.ShotPath = args[1]; Picker.ShotMode = args[2]; Picker.Show(new Settings(), "치즈냥"); return 0; }
                if (args.Length == 2 && args[0] == "--perf") Perf.Out = args[1];
                if (args.Length == 2 && args[0] == "--overlay-shot") { Tools.MakeOverlaySheet(args[1]); return 0; }
                if (args.Length == 2 && args[0] == "--pair-shot") { Tools.MakePairSheet(args[1]); return 0; }
                if (args.Length == 2 && args[0] == "--code-test") { Tools.CodeTest(args[1]); return 0; }
                if (args.Length == 2 && args[0] == "--fuzz") { Tools.Fuzz(args[1]); return 0; }
                if (args.Length == 2 && args[0] == "--icon-sheet") { Tools.IconSheet(args[1]); return 0; }
                if (args.Length == 2 && args[0] == "--license-test") { var la = new Application(); string outp = args[1]; la.DispatcherUnhandledException += (s, e) => { File.WriteAllText(outp, "예외: " + e.Exception); e.Handled = true; la.Shutdown(); }; Picker.LicenseTest(outp); return 0; }

                bool createdNew;
                using (var mutex = new Mutex(true, @"Local\PeekabooFriendsFigure" + Dev.Instance, out createdNew))
                {
                    if (!createdNew && afterUpdate)
                    {
                        // 업데이트 직후: 옛 버전이 다 꺼질 때까지 잠깐 기다렸다가 이어서 켠다
                        try { createdNew = mutex.WaitOne(15000); } catch (AbandonedMutexException) { createdNew = true; }
                    }
                    if (!createdNew)
                    {
                        try { EventWaitHandle ev; if (EventWaitHandle.TryOpenExisting(@"Local\PeekabooFriendsShow" + Dev.Instance, out ev)) { ev.Set(); ev.Dispose(); } } catch { }
                        Dev.Log("already-running");
                        return 0;
                    }
                    var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                    app.SessionEnding += delegate { Party.Exiting = true; Party.Save(); };
                    bool crashing = false;
                    app.DispatcherUnhandledException += (s, e) =>
                    {
                        e.Handled = true;
                        if (dev) { try { File.AppendAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "peekaboo-error.txt"), DateTime.Now + " " + e.Exception + "\n"); } catch { } }
                        Dev.Log("crash " + e.Exception.ToString().Replace("\r", "").Replace("\n", " | "));
                        if (crashing) return; // 오류 창은 한 번만
                        crashing = true;
                        bool loggingOff = Party.Exiting;
                        Party.Exiting = true;
                        if (!loggingOff && Dev.LogPath == null) MessageBox.Show("문제가 생겨서 " + Program.AppName + "을 닫을게요.\n\n" + e.Exception.Message, AppName);
                        app.Shutdown();
                    };
                    Dev.Log("start v" + Version + (afterUpdate ? " after-update" : ""));

                    var cfg = Settings.Load();
                    Catalog.LoadCustoms(cfg);
                    // 없는 친구를 가리키는 자리는 빼고, 남은 친구가 있으면 그대로 띄운다
                    cfg.Slots.RemoveAll(s => Catalog.Find(s.Character) == null);
                    if (cfg.Slots.Count == 0)
                    {
                        // 처음 실행: 한 명 또는 여러 명(최대 5명)을 골라 작업표시줄에 나란히 세운다
                        var names = Picker.ShowMany(cfg, null, Party.Max);
                        if (names == null) return 0;
                        cfg.Slots.Clear();
                        cfg.Slots.AddRange(Party.NewRow(names, cfg.Scale));
                        cfg.Save();
                    }
                    AutoStart.Refresh();
                    if (!cfg.Met.HasValue) { cfg.Met = DateTime.Today; cfg.Save(); } // 처음 만난 날 (예전 버전에서 온 경우 오늘부터)

                    Party.Cfg = cfg;
                    foreach (var slot in cfg.Slots.ToList()) Party.Add(slot, false);
                    Party.StartTogether();
                    Party.StartBreak();
                    Tray.Start();
                    Party.StartWatch();
                    Updater.Start(cfg);
                    if (afterUpdate) Tray.Notify("v" + Version + " 으로 업데이트했어요!");
                    var showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\PeekabooFriendsShow" + Dev.Instance);
                    var listener = new Thread(() =>
                    {
                        while (true)
                        {
                            showSignal.WaitOne();
                            try { app.Dispatcher.BeginInvoke(new Action(() => { if (Party.Figures.Count > 0 && !Party.Restarting) Party.SetHidden(false); })); }
                            catch { return; }
                        }
                    }) { IsBackground = true };
                    listener.Start();
                    app.Run();
                }
                return 0;
            }
            catch (Exception ex)
            {
                Dev.Log("start-failed " + ex.ToString().Replace("\r", "").Replace("\n", " | "));
                if (Dev.LogPath == null) MessageBox.Show(AppName + "을 띄우지 못했어요.\n\n" + ex.Message, AppName);
                return 1;
            }
        }
    }

    // ── 확인·자동 테스트용 설정 ──────────────────────────────────────────
    // 환경 변수 PEEKABOO_DEV=1 일 때만 읽는다. 보통 사용자에게는 아무 영향이 없다.
    //   PEEKABOO_DATA      설정 폴더를 바꿈 (실제 설정·자동 실행 바로가기를 건드리지 않는 시험용 공간)
    //   PEEKABOO_INSTANCE  같은 PC에서 시험용 앱을 따로 띄우기 (이미 켜진 앱과 겹치지 않게)
    //   PEEKABOO_LOG       시작·오류·업데이트 과정을 파일에 적음 (이때는 오류 창 대신 기록만)
    //   PEEKABOO_UPDATE_*  업데이트 시험 (Updater.cs)
    static class Dev
    {
        public static readonly bool On = Environment.GetEnvironmentVariable("PEEKABOO_DEV") == "1";
        public static string Get(string name)
        {
            if (!On) return null;
            string v = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrEmpty(v) ? null : v;
        }
        public static string DataDir { get { return Get("PEEKABOO_DATA"); } }
        public static bool Sandboxed { get { return DataDir != null; } }
        public static string Instance { get { return Regex.Replace(Get("PEEKABOO_INSTANCE") ?? "", "[^A-Za-z0-9]", ""); } }
        public static string LogPath { get { return Get("PEEKABOO_LOG"); } }
        public static void Log(string msg)
        {
            string p = LogPath;
            if (p == null) return;
            string line = DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + " [" + System.Diagnostics.Process.GetCurrentProcess().Id + "] " + msg + "\n";
            // 시험 스크립트가 기록을 읽는 순간과 겹치면 쓰기가 실패할 수 있어서 몇 번 다시 해 본다
            for (int i = 0; i < 10; i++)
            {
                try { File.AppendAllText(p, line, new UTF8Encoding(false)); return; }
                catch (IOException) { Thread.Sleep(30); }
                catch { return; }
            }
        }
    }

    // ── 모니터 ──────────────────────────────────────────────────────────
    // 친구가 있는 모니터의 작업 영역을 쓴다 (Windows 11 은 모니터마다 아래쪽에 작업표시줄).
    // 좌표는 WPF 단위(DIP). 배율이 다른 모니터도 Windows 가 이 단위로 맞춰 준다.
    static class Screens
    {
        static readonly double Dpi = GetSysDpi();
        static double GetSysDpi()
        {
            try { using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) return Math.Max(1, g.DpiX / 96.0); }
            catch { return 1; }
        }

        // 그 점이 들어 있는 모니터, 어느 모니터에도 없으면 가장 가까운 모니터
        static System.Windows.Forms.Screen At(double x, double y)
        {
            if (double.IsNaN(x) || double.IsNaN(y) || Math.Abs(x) > 1e6 || Math.Abs(y) > 1e6) return System.Windows.Forms.Screen.PrimaryScreen;
            return System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)Math.Round(x * Dpi), (int)Math.Round(y * Dpi)));
        }
        static Rect Dip(System.Drawing.Rectangle r) { return new Rect(r.Left / Dpi, r.Top / Dpi, r.Width / Dpi, r.Height / Dpi); }

        public static Rect WorkAt(double x, double y) { return Dip(At(x, y).WorkingArea); }
        public static Rect BoundsAt(double x, double y) { return Dip(At(x, y).Bounds); }
        public static bool IsPrimaryAt(double x, double y) { return At(x, y).Primary; }
        public static Rect Home { get { return SystemParameters.WorkArea; } } // 주 모니터 (처음 자리·모두 불러오기)

        // 확인용 (--screens): 앱이 보는 모니터 목록. 한 줄에 "주모니터 전체(L T R B) 작업영역(L T R B)" (DIP)
        public static string Describe()
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder("dpi " + Dpi.ToString(ci) + "\n");
            foreach (var s in System.Windows.Forms.Screen.AllScreens)
            {
                Rect b = Dip(s.Bounds), w = Dip(s.WorkingArea);
                sb.AppendLine(string.Format(ci, "screen {0} {1} {2} {3} {4} {5} {6} {7} {8}", s.Primary ? 1 : 0, b.Left, b.Top, b.Right, b.Bottom, w.Left, w.Top, w.Right, w.Bottom));
            }
            return sb.ToString();
        }
    }

    // ── 글꼴: 주아(제목·이름·버튼), 고운돋움(본문). 둘 다 SIL OFL, exe 안에 들어 있음 ──
    static class Look
    {
        static FontFamily cute, soft;
        public static FontFamily Cute { get { return cute ?? (cute = Make("Jua")); } }
        public static FontFamily Soft { get { return soft ?? (soft = Make("Gowun Dodum")); } }
        static FontFamily Make(string name)
        {
            try { return new FontFamily(new Uri("pack://application:,,,/"), "./fonts/#" + name + ", Malgun Gothic"); }
            catch { return new FontFamily("Malgun Gothic"); } // 못 읽으면 맑은 고딕
        }
    }

    // ── 친구 목록 (리소스 friends.tsv.gz 의 정의 + 내가 만든 친구) ─────────
    // 그림은 정의(Def)를 Mochi 엔진에 넣어 필요할 때 그리고, 한 번 그린 것은 기억해 둔다.
    class Friend
    {
        public int Index;
        public string Name, Cat, Desc, Tags;
        public bool HasItem, Custom;
        public Dictionary<string, string> Def = new Dictionary<string, string>();
        readonly Dictionary<string, string> svgs = new Dictionary<string, string>();
        public string DefaultGesture { get { return HasItem ? "hold" : "idle"; } }

        public bool Has(string gid)
        {
            var g = Catalog.Gestures.FirstOrDefault(x => x.Id == gid);
            return g != null && (!g.NeedItem || HasItem);
        }

        public string SvgFor(string gid)
        {
            if (!Has(gid)) gid = DefaultGesture;
            string s;
            if (!svgs.TryGetValue(gid, out s)) { s = Mochi.Render(Def, gid, "u"); svgs[gid] = s; }
            return s;
        }
    }

    class GestureInfo { public string Id, Name, When; public bool NeedItem; }

    static class Catalog
    {
        public const string Mine = "mine";
        public static readonly List<KeyValuePair<string, string>> Cats = new List<KeyValuePair<string, string>>();
        public static readonly List<GestureInfo> Gestures = new List<GestureInfo>();
        public static readonly List<Friend> Friends = new List<Friend>();
        static int nextIndex;

        public static readonly string[] Reactions = { "cheer", "cheek", "heart", "giggle", "clap", "highfive", "thumb", "vsign" };
        public static readonly string[] Ambient = { "look", "hum", "wave", "scratch", "stretch" };

        static Catalog()
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("friends.tsv.gz"))
            using (var gz = new GZipStream(s, CompressionMode.Decompress))
            using (var r = new StreamReader(gz, Encoding.UTF8))
            {
                string line;
                while ((line = r.ReadLine()) != null)
                {
                    var p = line.Split('\t');
                    switch (p[0])
                    {
                        case "C":
                            Cats.Add(new KeyValuePair<string, string>(p[1], p[2]));
                            if (p[1] == "all") Cats.Add(new KeyValuePair<string, string>(Mine, "내가 만든 친구"));
                            break;
                        case "G": Gestures.Add(new GestureInfo { Id = p[1], Name = p[2], When = p[3], NeedItem = p.Length > 4 && p[4] == "1" }); break;
                        case "F": Friends.Add(new Friend { Index = int.Parse(p[1]), Name = p[2], Cat = p[3], Desc = p[4], Tags = p[5], HasItem = p[6] == "1" }); break;
                        case "D": Friends[int.Parse(p[1])].Def = FriendCode.ParseQuery(p[2]); break;
                    }
                }
            }
            nextIndex = Friends.Count;
        }

        public static Friend Find(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return Friends.FirstOrDefault(f => f.Name == name);
        }

        public static string CatName(string id)
        {
            foreach (var c in Cats) if (c.Key == id) return c.Value;
            return id;
        }

        public static IEnumerable<Friend> Customs { get { return Friends.Where(f => f.Custom); } }

        // 내가 만든 친구 하나를 목록에 넣는다 (이름이 겹치면 뒤에 숫자를 붙임)
        public static Friend AddCustom(Dictionary<string, string> def, Friend replacing)
        {
            var d = new Dictionary<string, string>(def);
            string baseName = d.ContainsKey("n") && d["n"].Trim().Length > 0 ? d["n"].Trim() : "나만의 친구";
            string name = baseName;
            for (int i = 2; Friends.Any(f => f != replacing && f.Name == name); i++) name = baseName + " " + i;
            d["n"] = name;
            d["c"] = Mine;
            var nf = new Friend
            {
                Index = nextIndex++, Name = name, Cat = Mine, Custom = true, Def = d,
                HasItem = d.ContainsKey("item"), Desc = Parts.Describe(d), Tags = Parts.Tags(d)
            };
            int at = replacing != null ? Friends.IndexOf(replacing) : -1;
            if (at >= 0) Friends[at] = nf; else Friends.Add(nf);
            return nf;
        }

        public static void Remove(Friend f) { if (f.Custom) Friends.Remove(f); }

        // 설정 파일의 친구 코드들을 목록으로 불러온다
        public static void LoadCustoms(Settings cfg)
        {
            foreach (var code in cfg.Customs.ToList())
            {
                var d = FriendCode.Decode(code);
                if (d == null) { cfg.Customs.Remove(code); continue; }
                AddCustom(d, null);
            }
        }

        public static void SaveCustoms(Settings cfg)
        {
            var list = new List<string>();
            foreach (var f in Customs) { try { list.Add(FriendCode.Encode(f.Def)); } catch { } }
            cfg.Customs.Clear();
            cfg.Customs.AddRange(list);
        }
    }

    // ── SVG + CSS → WPF ─────────────────────────────────────────────────
    class Art
    {
        public Canvas Root;
        readonly List<Action> starters = new List<Action>();
        readonly List<AnimationClock> clocks = new List<AnimationClock>();

        public readonly HashSet<UIElement> Hosts = new HashSet<UIElement>(); // 애니메이션이 붙는 요소

        public static Art Load(Friend f, string gesture) { return Load(f, gesture, 0); }

        // cacheScale > 0 이면 움직이지 않는 부분을 비트맵으로 한 번만 그려 두고 재사용한다.
        // (매 장면마다 벡터 도형 수백 개를 다시 그리지 않아서 훨씬 가벼워짐)
        public static Art Load(Friend f, string gesture, double cacheScale)
        {
            var art = new Art();
            try
            {
                string svg = f.SvgFor(gesture);
                var doc = new XmlDocument();
                doc.LoadXml(svg);
                new SvgBuilder(art, doc.DocumentElement).Build();
            }
            catch
            {
                // 그릴 수 없는 정의가 들어와도 앱이 꺼지지 않게: 연한 동그라미로 대신 보여 준다
                art = new Art();
                var c = new Canvas { Width = 160, Height = 160 };
                c.Children.Add(new Ellipse { Width = 96, Height = 80, Fill = new SolidColorBrush(Color.FromRgb(0xEE, 0xE8, 0xED)) });
                Canvas.SetLeft(c.Children[0], 32); Canvas.SetTop(c.Children[0], 66);
                art.Root = c;
                cacheScale = 0;
            }
            if (cacheScale > 0)
            {
                var bc = new BitmapCache(cacheScale) { SnapsToDevicePixels = false };
                bc.Freeze();
                art.CacheStatic(art.Root, bc);
            }
            return art;
        }

        bool AnimBelow(UIElement e)
        {
            var p = e as Panel;
            if (p == null) return false;
            foreach (UIElement c in p.Children) if (Hosts.Contains(c) || AnimBelow(c)) return true;
            return false;
        }

        // 아래에 움직이는 요소가 없는 가장 큰 덩어리마다 캐시를 건다 (자기 자신의 움직임은 캐시 위에 적용됨)
        void CacheStatic(UIElement e, BitmapCache bc)
        {
            if (e != Root && !AnimBelow(e)) { e.CacheMode = bc; return; }
            foreach (UIElement c in ((Panel)e).Children) CacheStatic(c, bc);
        }

        public void AddStarter(Action a) { starters.Add(a); }
        public void Start() { foreach (var a in starters) a(); }
        public void Stop()
        {
            foreach (var c in clocks) { try { c.Controller.Remove(); } catch { } }
            clocks.Clear();
        }

        public void Run(IAnimatable target, DependencyProperty prop, AnimationTimeline anim, double delay, double period)
        {
            if (delay > 0) anim.BeginTime = TimeSpan.FromSeconds(delay);
            var clock = anim.CreateClock();
            target.ApplyAnimationClock(prop, clock);
            if (delay < 0 && period > 0) clock.Controller.Seek(TimeSpan.FromSeconds((-delay) % period), TimeSeekOrigin.BeginTime);
            clocks.Add(clock);
        }
    }

    class CssRule
    {
        public string Box = "view-box", Anim, Timing = "ease";
        public bool OriginCenter, Infinite, Alternate;
        public double Ox, Oy, Dur, Delay;
    }

    class CssFrame
    {
        public double At;
        public bool HasT, HasO;
        public double R, Sx = 1, Sy = 1, Tx, Ty, Kx, Ky, O = 1;
    }

    static class Css
    {
        public static readonly Dictionary<string, List<CssFrame>> Keyframes = new Dictionary<string, List<CssFrame>>();
        public static readonly Dictionary<string, Dictionary<string, string>> Classes = new Dictionary<string, Dictionary<string, string>>();
        static readonly CultureInfo CI = CultureInfo.InvariantCulture;

        static Css()
        {
            string css;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.css"))
            using (var r = new StreamReader(s, Encoding.UTF8)) css = r.ReadToEnd();
            css = Regex.Replace(css, @"/\*.*?\*/", "", RegexOptions.Singleline);
            var kre = new Regex(@"@keyframes\s+([\w-]+)\s*\{((?:[^{}]*\{[^{}]*\})*)\s*\}");
            foreach (Match m in kre.Matches(css))
            {
                var list = new List<CssFrame>();
                foreach (Match f in Regex.Matches(m.Groups[2].Value, @"([^{}]+)\{([^{}]*)\}"))
                {
                    var d = Decls(f.Groups[2].Value);
                    foreach (var sel in f.Groups[1].Value.Split(','))
                    {
                        string s = sel.Trim();
                        var k = new CssFrame { At = s == "from" ? 0 : s == "to" ? 1 : Num(s) };
                        string v;
                        if (d.TryGetValue("transform", out v)) { k.HasT = true; ParseTransform(k, v); }
                        if (d.TryGetValue("opacity", out v)) { k.HasO = true; k.O = Num(v); }
                        list.Add(k);
                    }
                }
                list.Sort((a, b) => a.At.CompareTo(b.At));
                Keyframes[m.Groups[1].Value] = list;
            }
            foreach (Match m in Regex.Matches(kre.Replace(css, ""), @"\.([\w-]+)\s*\{([^{}]*)\}"))
                Classes[m.Groups[1].Value] = Decls(m.Groups[2].Value);
        }

        public static double Num(string s)
        {
            s = s.Trim();
            bool pct = s.EndsWith("%");
            s = s.Replace("px", "").Replace("deg", "").Replace("%", "").Trim();
            if (s == "") return 0;
            double v = double.Parse(s, NumberStyles.Float, CI);
            return pct ? v / 100 : v;
        }

        public static double Time(string s)
        {
            s = s.Trim();
            if (s.EndsWith("ms")) return double.Parse(s.Substring(0, s.Length - 2), NumberStyles.Float, CI) / 1000;
            if (s.EndsWith("s")) return double.Parse(s.Substring(0, s.Length - 1), NumberStyles.Float, CI);
            return 0;
        }

        public static Dictionary<string, string> Decls(string body)
        {
            var d = new Dictionary<string, string>();
            foreach (var part in body.Split(';'))
            {
                int i = part.IndexOf(':');
                if (i <= 0) continue;
                d[part.Substring(0, i).Trim()] = part.Substring(i + 1).Trim();
            }
            return d;
        }

        static void ParseTransform(CssFrame k, string v)
        {
            foreach (Match m in Regex.Matches(v, @"([a-zA-Z]+)\(([^)]*)\)"))
            {
                var a = m.Groups[2].Value.Split(',').Select(Num).ToArray();
                switch (m.Groups[1].Value)
                {
                    case "rotate": k.R = a[0]; break;
                    case "scale": k.Sx = a[0]; k.Sy = a.Length > 1 ? a[1] : a[0]; break;
                    case "scaleX": k.Sx = a[0]; break;
                    case "scaleY": k.Sy = a[0]; break;
                    case "translate": k.Tx = a[0]; k.Ty = a.Length > 1 ? a[1] : 0; break;
                    case "translateX": k.Tx = a[0]; break;
                    case "translateY": k.Ty = a[0]; break;
                    case "skewX": k.Kx = a[0]; break;
                    case "skewY": k.Ky = a[0]; break;
                }
            }
        }

        public static CssRule Rule(Dictionary<string, string> d)
        {
            var r = new CssRule();
            string v;
            if (d.TryGetValue("transform-box", out v)) r.Box = v;
            if (d.TryGetValue("transform-origin", out v))
            {
                if (v == "center") r.OriginCenter = true;
                else
                {
                    var p = v.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    r.Ox = Num(p[0]); r.Oy = p.Length > 1 ? Num(p[1]) : r.Ox;
                }
            }
            if (d.TryGetValue("animation", out v))
            {
                int times = 0;
                foreach (var tok in v.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (Regex.IsMatch(tok, @"^-?[\d.]+m?s$")) { if (times++ == 0) r.Dur = Time(tok); else r.Delay = Time(tok); }
                    else if (tok == "infinite") r.Infinite = true;
                    else if (tok == "alternate") r.Alternate = true;
                    else if (tok == "linear" || tok.StartsWith("ease") || tok.StartsWith("steps")) r.Timing = tok;
                    else r.Anim = tok;
                }
            }
            if (d.TryGetValue("animation-delay", out v)) r.Delay = Time(v);
            if (d.TryGetValue("animation-duration", out v)) r.Dur = Time(v);
            if (d.TryGetValue("animation-direction", out v)) r.Alternate = v == "alternate";
            return r;
        }
    }

    class SvgBuilder
    {
        readonly Art art;
        readonly XmlElement svg;
        readonly Dictionary<string, XmlElement> ids = new Dictionary<string, XmlElement>();

        public SvgBuilder(Art art, XmlElement svg)
        {
            this.art = art;
            this.svg = svg;
            foreach (XmlElement e in svg.GetElementsByTagName("*"))
                if (e.HasAttribute("id")) ids[e.GetAttribute("id")] = e;
        }

        public void Build()
        {
            var root = new Canvas { Width = 160, Height = 160 };
            foreach (XmlNode n in svg.ChildNodes)
            {
                var e = n as XmlElement;
                if (e == null) continue;
                var ui = BuildNode(e, "#000000", "none", 1, "butt", "miter", null, 1);
                if (ui != null) root.Children.Add(ui);
            }
            art.Root = root;
        }

        static double A(XmlElement e, string name, double def) { return e.HasAttribute(name) ? Css.Num(e.GetAttribute(name)) : def; }

        static Brush Paint(string v, double opacity)
        {
            if (string.IsNullOrEmpty(v) || v == "none") return null;
            Color col;
            try { col = (Color)ColorConverter.ConvertFromString(v.Trim()); }
            catch { return null; } // 알 수 없는 색은 그 부분만 그리지 않음
            var b = new SolidColorBrush(col);
            if (opacity < 1) b.Opacity = opacity;
            b.Freeze();
            return b;
        }

        static Geometry Shape(XmlElement e)
        {
            switch (e.LocalName)
            {
                case "path": return Geometry.Parse("F1 " + e.GetAttribute("d"));
                case "circle": { double r = A(e, "r", 0); return new EllipseGeometry(new Point(A(e, "cx", 0), A(e, "cy", 0)), r, r); }
                case "ellipse": return new EllipseGeometry(new Point(A(e, "cx", 0), A(e, "cy", 0)), A(e, "rx", 0), A(e, "ry", 0));
                case "rect": { double rx = A(e, "rx", 0); return new RectangleGeometry(new Rect(A(e, "x", 0), A(e, "y", 0), A(e, "width", 0), A(e, "height", 0)), rx, A(e, "ry", rx)); }
                case "line": return new LineGeometry(new Point(A(e, "x1", 0), A(e, "y1", 0)), new Point(A(e, "x2", 0), A(e, "y2", 0)));
            }
            return null;
        }

        static Transform ParseTransform(string v)
        {
            var list = new List<Transform>();
            foreach (Match m in Regex.Matches(v, @"(matrix|rotate|translate|scale)\s*\(([^)]*)\)"))
            {
                var a = m.Groups[2].Value.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).Select(Css.Num).ToArray();
                switch (m.Groups[1].Value)
                {
                    case "matrix": list.Add(new MatrixTransform(a[0], a[1], a[2], a[3], a[4], a[5])); break;
                    case "rotate": list.Add(a.Length >= 3 ? new RotateTransform(a[0], a[1], a[2]) : new RotateTransform(a[0])); break;
                    case "translate": list.Add(new TranslateTransform(a[0], a.Length > 1 ? a[1] : 0)); break;
                    case "scale": list.Add(new ScaleTransform(a[0], a.Length > 1 ? a[1] : a[0])); break;
                }
            }
            if (list.Count == 0) return null;
            if (list.Count == 1) return list[0];
            var g = new TransformGroup();
            for (int i = list.Count - 1; i >= 0; i--) g.Children.Add(list[i]); // SVG 는 오른쪽부터 적용
            return g;
        }

        Geometry ClipGeometry(string id)
        {
            XmlElement cp;
            if (!ids.TryGetValue(id, out cp)) return null;
            var g = new GeometryGroup { FillRule = FillRule.Nonzero };
            foreach (XmlNode n in cp.ChildNodes)
            {
                var e = n as XmlElement;
                if (e == null) continue;
                var geo = Shape(e);
                if (geo == null) continue;
                if (e.HasAttribute("transform")) { var t = ParseTransform(e.GetAttribute("transform")); if (t != null) geo.Transform = t; }
                g.Children.Add(geo);
            }
            return g;
        }

        UIElement BuildNode(XmlElement e, string fill, string stroke, double sw, string cap, string join, string dash, double fillOp)
        {
            string tag = e.LocalName;
            if (tag == "defs" || tag == "clipPath" || tag == "title") return null;
            if (e.HasAttribute("fill")) fill = e.GetAttribute("fill");
            if (e.HasAttribute("stroke")) stroke = e.GetAttribute("stroke");
            if (e.HasAttribute("stroke-width")) sw = Css.Num(e.GetAttribute("stroke-width"));
            if (e.HasAttribute("stroke-linecap")) cap = e.GetAttribute("stroke-linecap");
            if (e.HasAttribute("stroke-linejoin")) join = e.GetAttribute("stroke-linejoin");
            if (e.HasAttribute("stroke-dasharray")) dash = e.GetAttribute("stroke-dasharray");
            if (e.HasAttribute("fill-opacity")) fillOp = Css.Num(e.GetAttribute("fill-opacity"));

            UIElement ui;
            if (tag == "g")
            {
                var c = new Canvas();
                foreach (XmlNode n in e.ChildNodes)
                {
                    var ce = n as XmlElement;
                    if (ce == null) continue;
                    var child = BuildNode(ce, fill, stroke, sw, cap, join, dash, fillOp);
                    if (child != null) c.Children.Add(child);
                }
                ui = c;
            }
            else
            {
                var geo = Shape(e);
                if (geo == null) return null;
                var p = new Path { Data = geo, Fill = Paint(fill, fillOp) };
                var sb = Paint(stroke, 1);
                if (sb != null)
                {
                    p.Stroke = sb;
                    p.StrokeThickness = sw;
                    var lc = cap == "round" ? PenLineCap.Round : cap == "square" ? PenLineCap.Square : PenLineCap.Flat;
                    p.StrokeStartLineCap = lc; p.StrokeEndLineCap = lc; p.StrokeDashCap = lc;
                    p.StrokeLineJoin = join == "round" ? PenLineJoin.Round : PenLineJoin.Miter;
                    if (!string.IsNullOrEmpty(dash) && sw > 0)
                    {
                        var dc = new DoubleCollection();
                        foreach (var t in dash.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries)) dc.Add(Css.Num(t) / sw);
                        p.StrokeDashArray = dc;
                    }
                }
                ui = p;
            }

            if (e.HasAttribute("transform")) { var t = ParseTransform(e.GetAttribute("transform")); if (t != null) ui.RenderTransform = t; }
            if (e.HasAttribute("opacity")) ui.Opacity = Css.Num(e.GetAttribute("opacity"));
            if (e.HasAttribute("clip-path"))
            {
                var m = Regex.Match(e.GetAttribute("clip-path"), @"url\(#([^)]+)\)");
                if (m.Success) ui.Clip = ClipGeometry(m.Groups[1].Value);
            }

            // 클래스(여럿이면 차례로 합침) + 인라인 style → 애니메이션
            Dictionary<string, string> merged = null;
            foreach (var cls in e.GetAttribute("class").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                Dictionary<string, string> d;
                if (!Css.Classes.TryGetValue(cls, out d)) continue;
                if (merged == null) merged = new Dictionary<string, string>();
                foreach (var kv in d) merged[kv.Key] = kv.Value;
            }
            if (merged != null)
            {
                if (e.HasAttribute("style")) foreach (var kv in Css.Decls(e.GetAttribute("style"))) merged[kv.Key] = kv.Value;
                var rule = Css.Rule(merged);
                List<CssFrame> frames;
                if (rule.Anim != null && rule.Dur > 0 && Css.Keyframes.TryGetValue(rule.Anim, out frames))
                {
                    var host = new Canvas();
                    host.Children.Add(ui);
                    art.Hosts.Add(host);
                    art.AddStarter(() => Animate(host, rule, frames));
                    ui = host;
                }
            }
            return ui;
        }

        public static Rect Bounds(UIElement e)
        {
            Rect r = Rect.Empty;
            var p = e as Path;
            if (p != null) r = p.Data.Bounds;
            var c = e as Panel;
            if (c != null) foreach (UIElement ch in c.Children) r.Union(Bounds(ch));
            if (!r.IsEmpty && e.RenderTransform != null && !e.RenderTransform.Value.IsIdentity) r = e.RenderTransform.TransformBounds(r);
            return r;
        }

        static IEasingFunction Ease(string t)
        {
            if (t == "linear") return null;
            if (t == "ease-out") return new QuadraticEase { EasingMode = EasingMode.EaseOut };
            if (t == "ease-in") return new QuadraticEase { EasingMode = EasingMode.EaseIn };
            return new SineEase { EasingMode = EasingMode.EaseInOut };
        }

        static DoubleAnimationUsingKeyFrames Channel(List<CssFrame> frames, Func<CssFrame, double> sel, double identity, CssRule r)
        {
            var pts = frames.Select(k => new[] { k.At, sel(k) }).ToList();
            if (pts.Count == 0 || pts.All(q => Math.Abs(q[1] - identity) < 1e-9)) return null;
            if (pts[0][0] > 0) pts.Insert(0, new[] { 0.0, identity });
            if (pts[pts.Count - 1][0] < 1) pts.Add(new[] { 1.0, identity });
            var a = new DoubleAnimationUsingKeyFrames { Duration = new Duration(TimeSpan.FromSeconds(r.Dur)) };
            if (r.Infinite) a.RepeatBehavior = RepeatBehavior.Forever;
            if (r.Alternate) a.AutoReverse = true;
            foreach (var q in pts) a.KeyFrames.Add(new EasingDoubleKeyFrame(q[1], KeyTime.FromPercent(Math.Min(1, Math.Max(0, q[0]))), Ease(r.Timing)));
            return a;
        }

        void Animate(Canvas host, CssRule r, List<CssFrame> frames)
        {
            double ox = r.Ox, oy = r.Oy;
            if (r.Box == "fill-box")
            {
                var b = Bounds(host);
                if (b.IsEmpty) b = new Rect(0, 0, 0, 0);
                if (r.OriginCenter) { ox = b.X + b.Width / 2; oy = b.Y + b.Height / 2; } else { ox += b.X; oy += b.Y; }
            }
            var tf = frames.Where(k => k.HasT).ToList();
            var of = frames.Where(k => k.HasO).ToList();
            double period = r.Alternate ? r.Dur * 2 : r.Dur;
            if (tf.Count > 0)
            {
                var sc = new ScaleTransform(1, 1, ox, oy);
                var sk = new SkewTransform(0, 0, ox, oy);
                var ro = new RotateTransform(0, ox, oy);
                var tr = new TranslateTransform();
                var grp = new TransformGroup();
                grp.Children.Add(sc); grp.Children.Add(sk); grp.Children.Add(ro); grp.Children.Add(tr);
                host.RenderTransform = grp;
                Go(sc, ScaleTransform.ScaleXProperty, Channel(tf, k => k.Sx, 1, r), r, period);
                Go(sc, ScaleTransform.ScaleYProperty, Channel(tf, k => k.Sy, 1, r), r, period);
                Go(sk, SkewTransform.AngleXProperty, Channel(tf, k => k.Kx, 0, r), r, period);
                Go(sk, SkewTransform.AngleYProperty, Channel(tf, k => k.Ky, 0, r), r, period);
                Go(ro, RotateTransform.AngleProperty, Channel(tf, k => k.R, 0, r), r, period);
                Go(tr, TranslateTransform.XProperty, Channel(tf, k => k.Tx, 0, r), r, period);
                Go(tr, TranslateTransform.YProperty, Channel(tf, k => k.Ty, 0, r), r, period);
            }
            if (of.Count > 0) Go(host, UIElement.OpacityProperty, Channel(of, k => k.O, 1, r), r, period);
        }

        void Go(IAnimatable t, DependencyProperty p, DoubleAnimationUsingKeyFrames a, CssRule r, double period)
        {
            if (a != null) art.Run(t, p, a, r.Delay, period);
        }
    }

    // ── 설정: exe 옆 PeekabooFriends.ini ────────────────────────────────
    class Slot
    {
        public string Character;
        public double? Left, Top;
        public bool Snapped = true;

        // 화면 좌표로 말이 되는 값만 받는다 (설정 파일이 망가져 엄청 큰 값이 들어와도 꺼지지 않게)
        public static string CleanValue(string v) { return new string((v ?? "").Where(c => !char.IsControl(c)).Take(40).ToArray()); }

        public static bool TryCoord(string v, out double d)
        {
            return double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) && !double.IsNaN(d) && Math.Abs(d) < 100000;
        }

        public static Slot Parse(string v)
        {
            var p = v.Split('|');
            var s = new Slot { Character = p[0].Trim() };
            double d;
            if (p.Length > 1 && TryCoord(p[1], out d)) s.Left = d;
            if (p.Length > 2 && TryCoord(p[2], out d)) s.Top = d;
            if (p.Length > 3) s.Snapped = p[3].Trim() == "1";
            return s;
        }

        public string Format()
        {
            var ci = CultureInfo.InvariantCulture;
            return Character + "|" + (Left.HasValue ? Left.Value.ToString(ci) : "") + "|" + (Top.HasValue ? Top.Value.ToString(ci) : "") + "|" + (Snapped ? "1" : "0");
        }
    }

    // 나만의 D-day: 이름 · 날짜 · 반복 (한 번 / 매년 / 매월 / 매주)
    //   설정 파일: "DDay=이름|yyyy-MM-dd|반복|날|옮기기"
    //     반복 0=한 번 1=매년 m=매월 w=매주 · 날: 매월이면 1~31 또는 L(말일), 매주면 요일 0(일)~6(토)
    //     옮기기(매월만): b=주말·공휴일이면 앞 평일로, a=뒤 평일로, 0=그대로
    //   매월·매주도 날짜 칸(만든 날)을 채워 두어, 예전 버전이 읽어도 망가지지 않는다
    enum Repeat { Once, Yearly, Monthly, Weekly }
    enum Shift { None, Before, After }

    class DDay
    {
        public const int Max = 5;
        public string Name;
        public DateTime Date;              // 한 번·매년: 그날 / 매월·매주: 만든 날
        public Repeat Every;
        public int Day;                    // 매월: 1~31, 0 = 말일
        public DayOfWeek Weekday;          // 매주
        public Shift Move;                 // 매월: 주말·공휴일이면 옮기기
        public bool Yearly { get { return Every == Repeat.Yearly; } set { Every = value ? Repeat.Yearly : Repeat.Once; } }

        // 며칠 전부터 알려 줄지: 매주는 전날부터, 매월은 7일 전부터, 나머지는 30일 전부터
        public int Notice { get { return Every == Repeat.Weekly ? 1 : Every == Repeat.Monthly ? 7 : 30; } }

        public static string CleanName(string v)
        {
            var t = Slot.CleanValue(v).Replace("|", "").Trim();
            var e = StringInfo.GetTextElementEnumerator(t);
            var sb = new StringBuilder();
            for (int n = 0; e.MoveNext() && n < 12; n++) sb.Append(e.GetTextElement());
            return sb.ToString().Trim();
        }

        public static DDay Parse(string v)
        {
            var p = v.Split('|');
            DateTime d;
            if (p.Length < 2 || !DateTime.TryParseExact(p[1].Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return null;
            string name = CleanName(p[0]);
            if (name.Length == 0) return null;
            var dd = new DDay { Name = name, Date = d.Date };
            string r = p.Length > 2 ? p[2].Trim() : "0", x = p.Length > 3 ? p[3].Trim() : "", s = p.Length > 4 ? p[4].Trim() : "";
            int n;
            if (r == "1") dd.Every = Repeat.Yearly;
            else if (r == "m")
            {
                if (x == "L") dd.Day = 0;
                else if (int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n >= 1 && n <= 31) dd.Day = n;
                else return null;
                dd.Every = Repeat.Monthly;
                dd.Move = s == "a" ? Shift.After : s == "0" ? Shift.None : Shift.Before;
            }
            else if (r == "w")
            {
                if (!int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n > 6) return null;
                dd.Every = Repeat.Weekly;
                dd.Weekday = (DayOfWeek)n;
            }
            return dd;
        }

        public string Format()
        {
            string head = CleanName(Name) + "|" + Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "|";
            switch (Every)
            {
                case Repeat.Yearly: return head + "1";
                case Repeat.Monthly: return head + "m|" + (Day == 0 ? "L" : Day.ToString(CultureInfo.InvariantCulture)) + "|" + (Move == Shift.After ? "a" : Move == Shift.None ? "0" : "b");
                case Repeat.Weekly: return head + "w|" + ((int)Weekday).ToString(CultureInfo.InvariantCulture);
                default: return head + "0";
            }
        }

        // 오늘이나 그 뒤로 가장 가까운 그날 (지난 한 번뿐인 날이면 null)
        public DateTime? Next(DateTime today)
        {
            today = today.Date;
            switch (Every)
            {
                case Repeat.Yearly:
                    {
                        var next = Same(Date, today.Year);
                        return next < today ? Same(Date, today.Year + 1) : next;
                    }
                case Repeat.Weekly:
                    return today.AddDays(((int)Weekday - (int)today.DayOfWeek + 7) % 7);
                case Repeat.Monthly:
                    {
                        // 앞뒤로 옮기면 그날이 다른 달로 넘어갈 수 있어서 지난달부터 두 달 뒤까지 본다
                        DateTime? best = null;
                        var first = new DateTime(today.Year, today.Month, 1);
                        for (int k = -1; k <= 2; k++)
                        {
                            var m = first.AddMonths(k);
                            int dim = DateTime.DaysInMonth(m.Year, m.Month);
                            var day = Holidays.Adjust(new DateTime(m.Year, m.Month, Day == 0 ? dim : Math.Min(Day, dim)), Move);
                            if (day >= today && (best == null || day < best.Value)) best = day;
                        }
                        return best;
                    }
                default:
                    return Date < today ? (DateTime?)null : Date;
            }
        }

        // 오늘부터 며칠 남았는지 (지난 날이면 -1)
        public int DaysLeft(DateTime today)
        {
            var next = Next(today);
            return next.HasValue ? (int)(next.Value - today.Date).TotalDays : -1;
        }
        static DateTime Same(DateTime d, int year) { return new DateTime(year, d.Month, Math.Min(d.Day, DateTime.DaysInMonth(year, d.Month))); } // 2월 29일은 28일로

        static readonly string[] WeekNames = { "일", "월", "화", "수", "목", "금", "토" };
        public static string WeekName(DayOfWeek d) { return WeekNames[(int)d]; }

        // 설정 창에 보일 설명: "매월 25일 · 쉬는 날이면 앞 평일"
        public string Describe()
        {
            var ko = CultureInfo.GetCultureInfo("ko-KR");
            switch (Every)
            {
                case Repeat.Yearly: return "매년 " + Date.ToString("M월 d일", ko);
                case Repeat.Weekly: return "매주 " + WeekName(Weekday) + "요일";
                case Repeat.Monthly:
                    return "매월 " + (Day == 0 ? "말일" : Day + "일") + (Move == Shift.Before ? " · 쉬는 날이면 앞 평일" : Move == Shift.After ? " · 쉬는 날이면 뒤 평일" : "");
                default: return Date.ToString("yyyy년 M월 d일", ko);
            }
        }
    }

    // 우리나라 공휴일 (주말·공휴일 건너뛰기용). 날짜가 정해진 공휴일 + 설날·부처님오신날·추석(음력) + 대체공휴일.
    // 선거일·임시공휴일처럼 그때그때 정하는 날은 미리 알 수 없어서 빠진다.
    static class Holidays
    {
        static readonly Dictionary<int, HashSet<DateTime>> cache = new Dictionary<int, HashSet<DateTime>>();
        static readonly KoreanLunisolarCalendar lunar = new KoreanLunisolarCalendar();

        public static bool IsHoliday(DateTime d)
        {
            HashSet<DateTime> set;
            lock (cache) { if (!cache.TryGetValue(d.Year, out set)) cache[d.Year] = set = Build(d.Year); }
            return set.Contains(d.Date);
        }
        public static bool IsOff(DateTime d) { return d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday || IsHoliday(d); }

        // 쉬는 날(주말·공휴일)이면 앞이나 뒤의 가장 가까운 평일로
        public static DateTime Adjust(DateTime d, Shift s)
        {
            if (s == Shift.None) return d;
            for (int i = 0; i < 20 && IsOff(d); i++) d = d.AddDays(s == Shift.Before ? -1 : 1);
            return d;
        }

        // 음력 날짜 → 양력 (윤달이 있는 해는 그 뒤 달 번호가 하나씩 밀린다)
        static DateTime? Lunar(int year, int month, int day)
        {
            try
            {
                int leap = lunar.GetLeapMonth(year);
                int idx = leap > 0 && month >= leap ? month + 1 : month;
                return lunar.ToDateTime(year, idx, day, 0, 0, 0, 0);
            }
            catch { return null; } // 계산할 수 있는 범위(2050년까지) 밖
        }

        static HashSet<DateTime> Build(int y)
        {
            // kind: 0 = 대체공휴일 없음(신정·현충일), 1 = 설날·추석(일요일·다른 공휴일과 겹치면), 2 = 토·일요일·다른 공휴일과 겹치면
            var days = new List<Tuple<DateTime, int, int>>(); // 날짜, 종류, 연휴 묶음 번호(설날·추석)
            Action<int, int, int> fixedDay = (m, d, kind) => days.Add(Tuple.Create(new DateTime(y, m, d), kind, 0));
            fixedDay(1, 1, 0); fixedDay(3, 1, 2); fixedDay(5, 5, 2); fixedDay(6, 6, 0);
            fixedDay(8, 15, 2); fixedDay(10, 3, 2); fixedDay(10, 9, 2); fixedDay(12, 25, 2);
            var seol = Lunar(y, 1, 1);
            if (seol.HasValue) for (int i = -1; i <= 1; i++) days.Add(Tuple.Create(seol.Value.AddDays(i), 1, 1));
            var buddha = Lunar(y, 4, 8);
            if (buddha.HasValue) days.Add(Tuple.Create(buddha.Value, 2, 0));
            var chuseok = Lunar(y, 8, 15);
            if (chuseok.HasValue) for (int i = -1; i <= 1; i++) days.Add(Tuple.Create(chuseok.Value.AddDays(i), 1, 2));

            var set = new HashSet<DateTime>(days.Select(t => t.Item1));
            // 대체공휴일: 겹친 날마다 하나씩, 그 날(설날·추석은 연휴 끝) 다음의 첫 평일
            foreach (var g in days.GroupBy(t => t.Item1).OrderBy(g => g.Key))
            {
                var d = g.Key;
                bool weekendOk = g.Any(t => t.Item2 == 2) && (d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday);
                bool sunday = g.Any(t => t.Item2 == 1) && d.DayOfWeek == DayOfWeek.Sunday;
                bool overlap = g.Count() >= 2 && g.Any(t => t.Item2 != 0);
                if (!weekendOk && !sunday && !overlap) continue;
                var from = d;
                foreach (var t in g.Where(t => t.Item3 != 0))
                {
                    var end = days.Where(o => o.Item3 == t.Item3).Max(o => o.Item1);
                    if (end > from) from = end;
                }
                var sub = from.AddDays(1);
                while (sub.DayOfWeek == DayOfWeek.Saturday || sub.DayOfWeek == DayOfWeek.Sunday || set.Contains(sub)) sub = sub.AddDays(1);
                if (sub.Year == y) set.Add(sub);
            }
            return set;
        }
    }

    class Settings
    {
        public readonly List<Slot> Slots = new List<Slot> { new Slot() }; // 0번이 처음 친구, 나머지는 같이 노는 친구
        public double Scale = 1;
        public bool HideSeek = false, Play = true, Topmost = true, Talk = true, Snow = true, Together = true, AutoUpdate = true;
        public string SkipVersion = ""; // "이 버전 건너뛰기"로 고른 버전
        public int Break = 0; // 쉬는 시간 알림 간격(분). 0 = 끔
        public static readonly int[] Breaks = { 0, 30, 60, 90 };
        public readonly List<DDay> DDays = new List<DDay>();
        public DateTime? Met; // 처음 만난 날 ("만난 지 100일!")
        public readonly List<string> Customs = new List<string>(); // 내가 만든 친구 (친구 코드)
        public bool ReadFailed; // 설정 파일이 있는데 읽지 못함 → 이번에는 덮어쓰지 않는다 (내가 만든 친구 보호)

        // 설정은 사용자 폴더(%LOCALAPPDATA%\PeekabooFriends)에 둔다 → exe 옆에는 아무 파일도 생기지 않음
        public static string Dir { get { return Dev.DataDir ?? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PeekabooFriends"); } }
        static string FilePath { get { return System.IO.Path.Combine(Dir, "settings.ini"); } }
        static string OldPath { get { return System.IO.Path.ChangeExtension(Assembly.GetExecutingAssembly().Location, ".ini"); } } // 예전 버전 위치

        static bool IsOurs(string path)
        {
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length > 64 * 1024) return false;
                var first = File.ReadLines(path, Encoding.UTF8).FirstOrDefault(l => l.Trim().Length > 0);
                return first != null && first.Trim() == "[PeekabooFriends]";
            }
            catch { return false; }
        }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                string path = FilePath;
                bool migrate = false;
                if (!File.Exists(path))
                {
                    // 예전 설정은 우리 파일이 맞을 때만 옮긴다 (exe 이름을 바꿔 다른 프로그램의 .ini 와 겹쳐도 건드리지 않음)
                    if (Dev.Sandboxed || !IsOurs(OldPath)) return s;
                    path = OldPath; migrate = true;
                }
                string[] all = null;
                for (int attempt = 0; all == null; attempt++) // 켜질 때 잠깐 잠겨 있을 수 있어서 몇 번 다시 시도
                {
                    try { all = File.ReadAllLines(path, Encoding.UTF8); }
                    catch (IOException) { if (attempt >= 5) throw; Thread.Sleep(300); }
                }
                foreach (var line in all)
                {
                    int eq = line.IndexOf('=');
                    if (eq < 0) continue;
                    string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim();
                    double d;
                    bool num = double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) && !double.IsNaN(d) && !double.IsInfinity(d);
                    var first = s.Slots[0];
                    switch (k)
                    {
                        case "Character": first.Character = v; break;
                        case "Left": if (Slot.TryCoord(v, out d)) first.Left = d; break;
                        case "Top": if (Slot.TryCoord(v, out d)) first.Top = d; break;
                        case "Snapped": first.Snapped = v == "1"; break;
                        case "Scale": if (num && d >= 0.5 && d <= 2) s.Scale = d; break;
                        case "HideSeek": s.HideSeek = v == "1"; break;
                        case "Play": s.Play = v == "1"; break;
                        case "Topmost": s.Topmost = v == "1"; break;
                        case "Talk": s.Talk = v == "1"; break;
                        case "Snow": s.Snow = v == "1"; break;
                        case "Together": s.Together = v == "1"; break;
                        case "AutoUpdate": s.AutoUpdate = v == "1"; break;
                        case "SkipVersion": s.SkipVersion = v; break;
                        case "Break": if (num && Breaks.Contains((int)d)) s.Break = (int)d; break;
                        case "DDay": { var dd = DDay.Parse(v); if (dd != null && s.DDays.Count < DDay.Max) s.DDays.Add(dd); break; }
                        case "Met":
                            {
                                DateTime m;
                                if (DateTime.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out m) && m.Year >= 2020 && m <= DateTime.Today) s.Met = m;
                                break;
                            }
                        case "Custom": if (v.Length > 0 && s.Customs.Count < 1000) s.Customs.Add(v); break;
                        default:
                            if (k.StartsWith("Friend") && v.Length > 0 && s.Slots.Count < Party.Max) s.Slots.Add(Slot.Parse(v));
                            break;
                    }
                }
                // 예전 exe 옆 설정을 새 위치로 옮기고, 옮겨졌으면 옛 파일은 지운다
                if (migrate && s.Save()) { try { File.Delete(OldPath); } catch { } }
            }
            catch { s = new Settings { ReadFailed = true }; }
            return s;
        }

        public bool Save()
        {
            if (ReadFailed) return false;
            try
            {
                Directory.CreateDirectory(Dir);
                var ci = CultureInfo.InvariantCulture;
                var lines = new List<string> { "[PeekabooFriends]" };
                if (Slots.Count > 0) // 친구를 아직 안 골랐으면(처음 실행 중) 자리 정보 없이 설정만 저장
                {
                    var first = Slots[0];
                    lines.Add("Character=" + first.Character);
                    if (first.Left.HasValue) lines.Add("Left=" + first.Left.Value.ToString(ci));
                    if (first.Top.HasValue) lines.Add("Top=" + first.Top.Value.ToString(ci));
                    lines.Add("Snapped=" + (first.Snapped ? "1" : "0"));
                }
                for (int i = 1; i < Slots.Count; i++) lines.Add("Friend" + (i + 1) + "=" + Slots[i].Format());
                lines.Add("Scale=" + Scale.ToString(ci));
                lines.Add("HideSeek=" + (HideSeek ? "1" : "0"));
                lines.Add("Play=" + (Play ? "1" : "0"));
                lines.Add("Topmost=" + (Topmost ? "1" : "0"));
                lines.Add("Talk=" + (Talk ? "1" : "0"));
                lines.Add("Snow=" + (Snow ? "1" : "0"));
                lines.Add("Together=" + (Together ? "1" : "0"));
                lines.Add("AutoUpdate=" + (AutoUpdate ? "1" : "0"));
                if (!string.IsNullOrEmpty(SkipVersion)) lines.Add("SkipVersion=" + Slot.CleanValue(SkipVersion));
                lines.Add("Break=" + Break.ToString(ci));
                if (Met.HasValue) lines.Add("Met=" + Met.Value.ToString("yyyy-MM-dd", ci));
                foreach (var d in DDays.Take(DDay.Max)) lines.Add("DDay=" + d.Format());
                foreach (var c in Customs) lines.Add("Custom=" + c);
                string tmp = FilePath + ".tmp";
                File.WriteAllLines(tmp, lines, new UTF8Encoding(false));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath);
                return true;
            }
            catch { return false; } // 저장 못 하면 이번만 건너뜀
        }
    }

    // ── 자동 실행: 시작프로그램 폴더 바로가기 (켤 때만) ───────────────────
    static class AutoStart
    {
        static string LnkPath { get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), Program.AppName + ".lnk"); } }
        // 시험용 공간(PEEKABOO_DATA)에서는 진짜 시작프로그램 바로가기를 건드리지 않는다
        public static bool Enabled { get { return !Dev.Sandboxed && File.Exists(LnkPath); } }
        public static void Set(bool on) { if (Dev.Sandboxed) return; if (on) Write(LnkPath); else if (File.Exists(LnkPath)) File.Delete(LnkPath); }
        public static void Refresh() { try { if (Enabled) Write(LnkPath); } catch { } }

        static void Write(string path)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t);
            try
            {
                object lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { path });
                try
                {
                    Type lt = lnk.GetType();
                    string exe = Assembly.GetExecutingAssembly().Location;
                    lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { exe });
                    lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lnk, new object[] { System.IO.Path.GetDirectoryName(exe) });
                    lt.InvokeMember("Description", BindingFlags.SetProperty, null, lnk, new object[] { Program.AppName });
                    lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
                }
                finally { Marshal.ReleaseComObject(lnk); }
            }
            finally { Marshal.ReleaseComObject(shell); }
        }
    }

    // 친구 고르기 창은 Picker.cs

    // ── 성능 확인용 (--perf <파일>) ─────────────────────────────────────
    static class Perf
    {
        public static string Out;
        static readonly System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
        static readonly List<double> built = new List<double>(), shown = new List<double>();
        public static long Now { get { return sw.ElapsedTicks; } }
        static double Ms(long ticks) { return ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency; }
        public static void Built(long ticks) { if (Out != null) built.Add(Ms(ticks)); }
        public static void Shown(long ticks) { if (Out != null) shown.Add(Ms(ticks)); }
        public static void Write()
        {
            var ci = CultureInfo.InvariantCulture;
            Func<List<double>, string> sum = l => l.Count == 0 ? "-" : string.Format(ci, "n={0} avg={1:F1}ms max={2:F1}ms", l.Count, l.Average(), l.Max());
            File.WriteAllText(Out, "build: " + sum(built) + "\nshow: " + sum(shown) + "\ncpu: " +
                System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds.ToString("F0", ci) + "ms\nrenderTier: " + (RenderCapability.Tier >> 16) + "\n");
        }
    }
    // ── 함께 있는 친구들 (최대 5명) ──────────────────────────────────────
    static class Party
    {
        public const int Max = 5;
        public static Settings Cfg;
        public static readonly List<Figure> Figures = new List<Figure>();
        static DateTime lastTalk = DateTime.MinValue;
        static readonly Random rand = new Random();

        public static void Add(Slot slot, bool introduce)
        {
            if (!Cfg.Slots.Contains(slot)) Cfg.Slots.Add(slot);
            var f = new Figure(Cfg, slot) { Introduce = introduce };
            Figures.Add(f);
            f.Window.Closed += delegate
            {
                Figures.Remove(f);
                if (Figures.Count > 0) return;
                if (restarting) Application.Current.Dispatcher.BeginInvoke(new Action(PickAgain));
                else Application.Current.Shutdown();
            };
            f.Window.Show();
            if (Hidden) SetHidden(false); // 숨겨 둔 채로 새 친구를 데려오면 다 같이 다시 나온다
        }

        public static void Save() { if (Cfg == null) return; foreach (var f in Figures) f.Remember(); Cfg.Save(); }
        public static void Refresh() { foreach (var f in Figures) f.ApplySettings(); }
        public static void Send(Figure f)
        {
            if (Figures.Count(x => !x.IsClosing) <= 1) return; // 마지막 한 명은 보내지 않음 (닫기로 끄기)
            Cfg.Slots.Remove(f.Slot);
            f.CloseWithDuck();
        }
        public static void CloseAll() { foreach (var f in Figures.ToList()) f.CloseWithDuck(); }

        // ── 알림 영역 아이콘에서 쓰는 것들 ──
        public static bool Hidden { get; private set; }

        public static void SetHidden(bool hide)
        {
            Hidden = hide;
            if (!hide) { autoHidden = false; locked = false; }
            Apply();
        }

        // 사용자가 숨겼거나, 전체 화면·발표 중이거나, 화면이 잠겨 있으면 숨긴다
        static bool autoHidden, locked, lastBusy;
        static void Apply() { foreach (var f in Figures) f.SetHidden(Hidden || autoHidden || locked); }
        public static bool ShouldHide { get { return Hidden || autoHidden || locked; } }

        [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
        static DispatcherTimer watchTimer;

        public static void StartWatch()
        {
            // 화면 잠금 동안에는 숨겨서 그리기를 멈춘다 (배터리·CPU 아끼기)
            Microsoft.Win32.SystemEvents.SessionSwitch += (s, e) =>
            {
                bool l = e.Reason == Microsoft.Win32.SessionSwitchReason.SessionLock || e.Reason == Microsoft.Win32.SessionSwitchReason.ConsoleDisconnect || e.Reason == Microsoft.Win32.SessionSwitchReason.RemoteDisconnect;
                bool u = e.Reason == Microsoft.Win32.SessionSwitchReason.SessionUnlock || e.Reason == Microsoft.Win32.SessionSwitchReason.ConsoleConnect || e.Reason == Microsoft.Win32.SessionSwitchReason.RemoteConnect;
                if (!l && !u) return;
                Application.Current.Dispatcher.BeginInvoke(new Action(() => { locked = l; Apply(); Dev.Log("locked " + l); }));
            };
            // 발표(슬라이드 쇼)·전체 화면 영상·게임 중에는 잠깐 숨었다가 끝나면 다시 나온다
            watchTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            watchTimer.Tick += delegate
            {
                int st;
                bool busy = false;
                try { if (SHQueryUserNotificationState(out st) == 0) busy = st == 2 || st == 3 || st == 4; } catch { }
                if (busy != lastBusy) { lastBusy = busy; autoHidden = busy; Apply(); Dev.Log("auto-hide " + busy); } // 바뀔 때만 따라감
            };
            watchTimer.Start();
        }

        // 다른 모니터나 화면 구석에 간 친구까지 모두 주 모니터 작업표시줄 위로 데려온다 (겹치지 않게)
        public static void BringAllHome()
        {
            Hidden = false; autoHidden = false; locked = false;
            Rect wa = Screens.Home;
            var placed = new List<double>();
            foreach (var f in Figures.OrderByDescending(x => x.FigLeft))
            {
                double w = 160 * f.Scale;
                double? left = null;
                bool inside = f.FigLeft >= wa.Left && f.FigLeft <= wa.Right - w && Screens.IsPrimaryAt(f.FigLeft + w / 2, f.FigTop + 80 * f.Scale);
                if (!inside || placed.Any(x => Math.Abs(x - f.FigLeft) < w * 0.8))
                {
                    for (double x = wa.Right - w - 140; x >= wa.Left; x -= w + 6)
                        if (!placed.Any(p => Math.Abs(p - x) < w * 0.8)) { left = x; break; }
                }
                f.ComeHome(left);
                placed.Add(left ?? f.FigLeft);
            }
            Save();
        }

        // ── 모두 집어넣고 다시 고르기: 친구들이 쏙 들어간 뒤 고르기 창이 뜬다 ──
        static bool restarting;
        public static bool Restarting { get { return restarting; } }
        public static bool Exiting; // Windows 종료·로그아웃 또는 오류로 앱 전체가 끝나는 중

        // 창 하나에 닫기 요청(Alt+F4)이 오면 그 친구만 보내고, 0.3초 안에 여러 창에 몰려오면 모두 닫는다
        static readonly List<Figure> closeRequests = new List<Figure>();
        static DispatcherTimer closeTimer;
        public static void RequestClose(Figure f)
        {
            if (!closeRequests.Contains(f)) closeRequests.Add(f);
            if (closeTimer == null)
            {
                closeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
                closeTimer.Tick += delegate
                {
                    closeTimer.Stop();
                    var req = closeRequests.Where(x => !x.IsClosing).ToList();
                    closeRequests.Clear();
                    if (req.Count == 0) return;
                    if (req.Count > 1 || Figures.Count(x => !x.IsClosing) <= 1) CloseAll();
                    else Send(req[0]);
                };
            }
            closeTimer.Stop();
            closeTimer.Start();
        }

        public static void PutAllAway()
        {
            if (restarting || Figures.Count == 0) return;
            Save();
            restarting = true;
            CloseAll();
        }

        static void PickAgain()
        {
            restarting = false;
            var names = Picker.ShowMany(Cfg, null, Max);
            if (Exiting) return;
            if (names != null)
            {
                Cfg.Slots.Clear();
                Cfg.Slots.AddRange(NewRow(names, Cfg.Scale));
            }
            // 취소하면 원래 있던 친구들이 그 자리로 돌아온다
            foreach (var slot in Cfg.Slots.ToList()) Add(slot, false);
            Cfg.Save();
        }

        // 새로 데려온 친구들을 작업표시줄 오른쪽부터 나란히 세운다
        public static List<Slot> NewRow(IList<string> names, double scale)
        {
            Rect wa = SystemParameters.WorkArea;
            double w = 160 * scale;
            var list = new List<Slot>();
            for (int i = 0; i < names.Count; i++)
                list.Add(new Slot { Character = names[i], Left = Math.Max(wa.Left, wa.Right - w - 140 - i * (w + 6)), Snapped = true });
            return list;
        }

        // ── 친구끼리 놀기: 가까이 있는 두 친구가 가끔 서로 인사하고 이야기한다 ──
        static DispatcherTimer togetherTimer;

        public static void StartTogether()
        {
            togetherTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(120 + rand.Next(120)) };
            bool fast = Environment.GetEnvironmentVariable("PEEKABOO_DEV") == "1" && Environment.GetEnvironmentVariable("PEEKABOO_FAST_TOGETHER") == "1"; // 확인용
            togetherTimer.Tick += delegate
            {
                togetherTimer.Interval = TimeSpan.FromSeconds(fast ? 7 : 240 + rand.Next(240));
                if (Cfg.Together) PlayTogether();
            };
            if (fast) togetherTimer.Interval = TimeSpan.FromSeconds(4);
            togetherTimer.Start();
        }

        // ── 쉬는 시간 알림: 컴퓨터를 계속 쓴 시간이 정한 간격을 넘으면 한 친구가 쉬자고 말한다 ──
        // 1분에 한 번만 확인 (자원 거의 안 씀). 5분 넘게 자리를 비우면 쉰 것으로 보고 다시 센다.
        static DispatcherTimer breakTimer;
        static DateTime activeSince = DateTime.Now;
        static bool breakFast;
        public static void StartBreak()
        {
            breakFast = Dev.Get("PEEKABOO_BREAK_FAST") == "1"; // 확인용: 분 대신 초로 세기
            breakTimer = new DispatcherTimer { Interval = breakFast ? TimeSpan.FromSeconds(2) : TimeSpan.FromMinutes(1) };
            breakTimer.Tick += delegate { CheckBreak(DateTime.Now, breakFast ? 0 : Figure.IdleSeconds()); };
            breakTimer.Start();
        }
        public static void ResetBreak() { activeSince = DateTime.Now; }
        static void CheckBreak(DateTime now, double idle)
        {
            if (Cfg == null || Cfg.Break <= 0 || idle > 300) { activeSince = now; return; }
            var used = now - activeSince;
            if (ShouldHide || (breakFast ? used.TotalSeconds : used.TotalMinutes) < Cfg.Break) return; // 발표·전체 화면 중이면 끝난 뒤에
            var free = Figures.Where(f => f.Free).ToList();
            if (free.Count == 0) return;
            activeSince = now;
            free[rand.Next(free.Count)].Remind();
            Dev.Log("break-reminder");
        }

        static bool Near(Figure a, Figure b)
        {
            double s = a.Scale;
            return Math.Abs(a.FigLeft - b.FigLeft) <= 240 * s && Math.Abs(a.FigTop - b.FigTop) <= 70 * s;
        }

        public static void PlayTogether()
        {
            var pairs = new List<Tuple<Figure, Figure>>();
            foreach (var a in Figures)
                foreach (var b in Figures)
                    if (a != b && a.FigLeft <= b.FigLeft && a.Free && b.Free && Near(a, b)) pairs.Add(Tuple.Create(a, b));
            if (pairs.Count == 0 || (DateTime.Now - lastTalk).TotalSeconds < (Environment.GetEnvironmentVariable("PEEKABOO_FAST_TOGETHER") == "1" ? 0 : 60)) return;
            var p = pairs[rand.Next(pairs.Count)];
            Figure left = p.Item1, right = p.Item2; // 왼쪽 친구는 오른쪽을, 오른쪽 친구는 왼쪽을 본다
            bool leftFirst = rand.Next(2) == 0;
            Figure first = leftFirst ? left : right, second = leftFirst ? right : left;
            bool firstFacesLeft = !leftFirst, secondFacesLeft = leftFirst;
            lastTalk = DateTime.Now;
            switch (rand.Next(6))
            {
                // 말풍선은 한 번에 하나: 앞 친구 말풍선이 들어간 뒤에 대답한다
                case 0:
                    first.Act("highfive", 3.4, firstFacesLeft, "하이파이브!", 0, 0, 1.6);
                    second.Act("highfive", 3.4, secondFacesLeft, "짝!", 0.5, 1.9, 1.8);
                    break;
                case 1:
                    first.Act("wave", 4.2, firstFacesLeft, "안녕!", 0, 0, 1.7);
                    second.Act("wave", 3.6, secondFacesLeft, "안녕~", 1.0, 2.0, 1.8);
                    break;
                case 2:
                    first.Act("bow", 2.4, firstFacesLeft, null, 0, 0, 0);
                    second.Act("bow", 2.4, secondFacesLeft, null, 0.6, 0, 0);
                    break;
                case 3:
                    first.Act("cheer", 3.4, firstFacesLeft, "야호!", 0, 0, 1.5);
                    second.Act("cheer", 3.0, secondFacesLeft, "야호!", 0.4, 1.8, 1.6);
                    break;
                default:
                    var chat = Lines.Chat();
                    double d1 = Bubble.Duration(chat.Item1);
                    first.Act("look", d1 + 0.3, firstFacesLeft, chat.Item1, 0, 0, d1);
                    second.Act(chat.Item3, 3.2, secondFacesLeft, chat.Item2, d1 + 0.5, d1 + 0.5, -1);
                    break;
            }
        }

        // 한 친구를 클릭하면 옆 친구가 가끔 따라 반응한다
        public static void NeighborReact(Figure clicked)
        {
            if (!Cfg.Together || rand.Next(100) >= 30) return;
            var n = Figures.Where(f => f != clicked && f.Free && Near(f, clicked))
                           .OrderBy(f => Math.Abs(f.FigLeft - clicked.FigLeft)).FirstOrDefault();
            if (n == null) return;
            string[] gs = { "clap", "cheer", "giggle", "thumb" };
            string[] says = { "나도 나도!", "좋겠다~", "히히", "와아!" };
            bool talk = MayTalk(20);
            n.Act(gs[rand.Next(gs.Length)], 2.6, n.FigLeft > clicked.FigLeft, talk ? says[rand.Next(says.Length)] : null, 0.5, 0.9, 1.8);
        }

        // 여러 친구가 한꺼번에 떠들지 않게 말 사이 간격을 둔다
        public static bool MayTalk(double gapSeconds)
        {
            if ((DateTime.Now - lastTalk).TotalSeconds < gapSeconds) return false;
            lastTalk = DateTime.Now;
            return true;
        }

        public static string RandomOther()
        {
            var used = new HashSet<string>(Cfg.Slots.Select(s => s.Character));
            var pool = Catalog.Friends.Where(x => !used.Contains(x.Name)).ToList();
            if (pool.Count == 0) pool = Catalog.Friends;
            return pool[rand.Next(pool.Count)].Name;
        }
    }

    // ── 말풍선에 들어갈 한마디 (날짜·시간에 따라) ─────────────────────────
    static class Lines
    {
        static readonly Random rand = new Random();
        static readonly string[] Care =
        {
            "물 한 잔 마셔요", "어깨 한 번 쭉 펴 볼까요?", "눈 잠깐 쉬어 줘요", "오늘도 잘하고 있어요",
            "옆에서 응원하고 있어요", "천천히 해도 괜찮아요", "같이 있어서 좋아요", "숨 한 번 크게 쉬어요",
            "잠깐 창밖 한 번 봐요", "자세 바르게!"
        };
        static readonly string[] Click = { "헤헤, 간지러워요", "불렀어요?", "저 여기 있어요!", "같이 놀아요!", "반가워요!", "히히" };

        static string Pick(IList<string> a) { return a[rand.Next(a.Count)]; }

        public static string Josa(string w, string withFinal, string without)
        {
            if (string.IsNullOrEmpty(w)) return w;
            char c = w[w.Length - 1];
            bool final = c >= 0xAC00 && c <= 0xD7A3 && (c - 0xAC00) % 28 != 0;
            return w + (final ? withFinal : without);
        }

        public static List<string> Season(DateTime now)
        {
            var d = now.Date;
            var list = new List<string>();
            int toXmas = (new DateTime(d.Year, 12, 25) - d).Days;
            if (d.Month == 12 && d.Day == 24)
            {
                list.Add("오늘은 크리스마스 이브예요!"); list.Add("오늘 밤에 산타 할아버지가 온대요"); list.Add("양말 걸어 뒀어요?");
            }
            else if (d.Month == 12 && d.Day == 25)
            {
                list.Add("메리 크리스마스!"); list.Add("크리스마스 선물 받았어요?"); list.Add("오늘 하루 행복하게 보내요");
            }
            else if (toXmas > 0 && toXmas <= 45)
            {
                list.Add("크리스마스까지 D-" + toXmas + "!");
                list.Add("크리스마스까지 " + toXmas + "일 남았어요");
                if (toXmas <= 10) list.Add(toXmas + "밤만 자면 크리스마스!");
                list.Add("크리스마스 선물은 정했어요?");
            }
            else if (d.Month == 12)
            {
                int toNewYear = (new DateTime(d.Year + 1, 1, 1) - d).Days;
                list.Add(toNewYear == 1 ? "오늘이 올해 마지막 날이에요!" : "새해까지 " + toNewYear + "일 남았어요");
                list.Add("올해도 정말 수고 많았어요"); list.Add("올해 제일 좋았던 일은 뭐였어요?"); list.Add("내년에도 같이 있어요");
            }
            else if (d.Month == 1 && d.Day <= 15)
            {
                list.Add("새해 복 많이 받으세요!"); list.Add(d.Year + "년도 잘 부탁해요"); list.Add("새해 소원 빌었어요?");
            }
            if (d.Month == 12 || d.Month <= 2) { list.Add("오늘 춥죠? 따뜻하게 입어요"); list.Add("코코아 한 잔 어때요?"); }
            return list;
        }

        static string Time(DateTime now)
        {
            double h = now.Hour + now.Minute / 60.0;
            if (h >= 5 && h < 10) return "좋은 아침이에요!";
            if (h >= 11.5 && h < 13.5) return "점심 맛있게 먹어요";
            if (h >= 15 && h < 16.5) return "간식 먹을 시간?";
            if (h >= 18 && h < 21) return "오늘도 수고 많았어요";
            if (h >= 23 || h < 4) return "늦었어요, 얼른 자요";
            return null;
        }

        // 나만의 D-day 와 만난 날. today=true 면 "오늘이 그날"인 것만 (켤 때 인사용)
        public static List<string> Personal(Settings cfg, DateTime now, bool todayOnly)
        {
            var list = new List<string>();
            if (cfg == null) return list;
            var d = now.Date;
            foreach (var dd in cfg.DDays)
            {
                int left = dd.DaysLeft(d);
                bool repeats = dd.Every == Repeat.Monthly || dd.Every == Repeat.Weekly; // 월급날·분리수거날처럼 자주 오는 날은 '축하' 대신
                if (left == 0) { list.Add("오늘은 " + Josa(dd.Name, "이에요!", "예요!")); list.Add(repeats ? "드디어 " + Josa(dd.Name, "이에요!", "예요!") : dd.Name + " 축하해요!"); }
                else if (!todayOnly && left > 0 && left <= dd.Notice)
                {
                    list.Add(dd.Name + "까지 D-" + left + "!");
                    if (left == 1) list.Add("내일이 " + Josa(dd.Name, "이에요!", "예요!"));
                    else list.Add(dd.Name + "까지 " + left + "일 남았어요");
                }
            }
            if (cfg.Met.HasValue)
            {
                int n = (int)(d - cfg.Met.Value.Date).TotalDays + 1; // 만난 날이 1일째
                int years = d.Year - cfg.Met.Value.Year;
                if (years >= 1 && d.Month == cfg.Met.Value.Month && d.Day == cfg.Met.Value.Day) list.Add("우리 만난 지 " + years + "년이에요!");
                else if (n == 50 || (n >= 100 && n % 100 == 0)) { list.Add("우리 만난 지 " + n + "일이에요!"); list.Add("오늘이 우리 " + n + "일째 되는 날!"); }
            }
            return list;
        }

        static string Weekday(DateTime now)
        {
            double h = now.Hour + now.Minute / 60.0;
            switch (now.DayOfWeek)
            {
                case DayOfWeek.Monday: return h < 12 ? "월요일이에요, 오늘도 힘내요!" : "월요일 반 지나갔어요!";
                case DayOfWeek.Wednesday: return "벌써 수요일, 반 왔어요!";
                case DayOfWeek.Friday: return h >= 15 ? "조금만 더 하면 주말이에요!" : "드디어 금요일!";
                case DayOfWeek.Saturday:
                case DayOfWeek.Sunday: return "주말이에요, 푹 쉬어요~";
            }
            return null;
        }

        public static string Greeting()
        {
            var now = DateTime.Now;
            var p = Personal(Party.Cfg, now, true);
            if (p.Count > 0) return p[0];
            var s = Season(now);
            if (s.Count > 0) return s[0];
            return Time(now) ?? Weekday(now) ?? "안녕하세요!";
        }

        // 쉬는 시간 알림
        static readonly string[] Rest = { "쉬는 시간이에요! 기지개 쭉~", "잠깐 일어나서 스트레칭 해요!", "눈 감고 10초만 쉬어요", "물 한 잔 마시고 와요", "어깨 한 번 돌려 볼까요?" };
        public static string BreakTime() { return Pick(Rest); }

        public static string Intro(string name) { return "안녕하세요, " + Josa(name, "이에요", "예요") + "!"; }

        public static string Next()
        {
            var now = DateTime.Now;
            var p = Personal(Party.Cfg, now, false);
            var s = Season(now);
            string t = Time(now), w = Weekday(now);
            int r = rand.Next(100);
            if (p.Count > 0 && r < 35) return Pick(p);
            if (s.Count > 0 && r < 60) return Pick(s);
            if (t != null && r < 75) return t;
            if (w != null && r < 85) return w;
            return Pick(Care);
        }

        public static string OnClick() { return Pick(Click); }

        // 친구끼리 주고받는 말: (먼저 하는 말, 대답, 대답할 때 제스처)
        public static Tuple<string, string, string> Chat()
        {
            var now = DateTime.Now;
            var d = now.Date;
            var list = new List<Tuple<string, string, string>>
            {
                Tuple.Create("심심해~", "나랑 놀자!", "cheer"),
                Tuple.Create("오늘 뭐 했어?", "너 기다렸지!", "heart"),
                Tuple.Create("배고프다…", "쿠키 나눠 줄게", "giggle"),
                Tuple.Create("우리 사진 찍을까?", "브이!", "vsign"),
                Tuple.Create("오늘도 수고했어", "너도 수고했어!", "thumb"),
                Tuple.Create("졸려…", "조금만 더 힘내!", "clap"),
                Tuple.Create("너랑 있으니까 좋다", "나도!", "heart"),
            };
            int toXmas = (new DateTime(d.Year, 12, 25) - d).Days;
            if (d.Month == 12 || d.Month <= 2)
            {
                list.Add(Tuple.Create("오늘 춥다!", "코코아 마실래?", "giggle"));
                list.Add(Tuple.Create("눈 온다!", "눈사람 만들자!", "cheer"));
            }
            if (toXmas > 0 && toXmas <= 45)
            {
                list.Add(Tuple.Create("크리스마스까지 " + toXmas + "일!", "두근두근!", "cheer"));
                list.Add(Tuple.Create("선물 뭐 받고 싶어?", "너랑 노는 거!", "heart"));
                list.Add(Tuple.Create("산타 할아버지 오실까?", "착하게 지냈으니까!", "thumb"));
            }
            else if (d.Month == 12 && d.Day == 24) list.Add(Tuple.Create("오늘 밤에 산타 오신대!", "양말 걸어 두자!", "cheer"));
            else if (d.Month == 12 && d.Day == 25) list.Add(Tuple.Create("메리 크리스마스!", "메리 크리스마스~", "heart"));
            else if (d.Month == 12) list.Add(Tuple.Create("올해 고마웠어", "내년에도 같이 있자", "heart"));
            else if (d.Month == 1 && d.Day <= 15) list.Add(Tuple.Create("새해 복 많이 받아!", "너도 많이 받아!", "highfive"));
            if (Party.Cfg != null)
                foreach (var dd in Party.Cfg.DDays)
                {
                    int left = dd.DaysLeft(d);
                    if (left == 0) list.Add(Tuple.Create("오늘 " + Josa(dd.Name, "이래!", "래!"), dd.Every == Repeat.Monthly || dd.Every == Repeat.Weekly ? "잊지 말자!" : "축하해!", "cheer"));
                    else if (left > 0 && left <= dd.Notice) list.Add(Tuple.Create(dd.Name + "까지 " + left + "일!", "기대된다!", "clap"));
                }
            if (now.DayOfWeek == DayOfWeek.Friday) list.Add(Tuple.Create("금요일이다!", "주말에 뭐 하지?", "cheer"));
            if (now.DayOfWeek == DayOfWeek.Monday) list.Add(Tuple.Create("월요일이야…", "같이 힘내자!", "thumb"));
            double h = now.Hour + now.Minute / 60.0;
            if (h >= 11.5 && h < 13.5) list.Add(Tuple.Create("점심 뭐 먹지?", "따끈한 국수!", "cheer"));
            if (h >= 18) list.Add(Tuple.Create("이제 퇴근할까?", "오늘도 고생했어!", "thumb"));
            return list[rand.Next(list.Count)];
        }
    }

    // ── 클릭이 통과하는 투명 보조 창 (말풍선) ─────────────────────────
    static class Overlay
    {
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);

        // 끌 때 따라오는 창은 Left/Top 을 따로 바꾸면 두 번 움직여 떨리므로 한 번에 옮긴다
        public static void MoveTo(Window w, double left, double top)
        {
            var src = PresentationSource.FromVisual(w) as HwndSource;
            if (src == null || src.CompositionTarget == null) { w.Left = left; w.Top = top; return; }
            var m = src.CompositionTarget.TransformToDevice;
            SetWindowPos(src.Handle, IntPtr.Zero, (int)Math.Round(left * m.M11), (int)Math.Round(top * m.M22), 0, 0, 0x0001 | 0x0004 | 0x0010);
        }

        // 작은 투명 창은 그래픽카드로 그린 뒤 다시 읽어 오는 것보다 CPU로 바로 그리는 편이 가볍고 매끄럽다
        public static void Software(IntPtr h)
        {
            var src = HwndSource.FromHwnd(h);
            if (src != null && src.CompositionTarget != null) src.CompositionTarget.RenderMode = RenderMode.SoftwareOnly;
        }

        public static Window Make(Window owner)
        {
            var w = new Window
            {
                Title = Program.AppName, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
                ShowInTaskbar = false, ShowActivated = false, ResizeMode = ResizeMode.NoResize, Focusable = false, IsHitTestVisible = false,
                SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.Manual,
                Owner = owner, Topmost = owner.Topmost
            };
            w.SourceInitialized += delegate
            {
                var h = new WindowInteropHelper(w).Handle;
                // 클릭 통과(0x20) · Alt+Tab 숨김(0x80) · 포커스 안 뺏음(0x08000000)
                SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x20 | 0x80 | 0x08000000);
                Software(h);
            };
            return w;
        }
    }

    // 눈: 눈송이 하나하나를 움직이지 않고, 눈송이를 미리 그려 둔 "층" 3장을 위아래로 이어
    // 흘려보낸다. 움직이는 것이 층 3장뿐이라 눈송이가 많아도 가볍다.
    class Snow
    {
        public const double SW = 260, SH = 210; // 친구 그림 단위(160 = 친구 폭)
        public readonly Canvas Root;
        readonly List<Action> starters = new List<Action>();
        readonly List<AnimationClock> clocks = new List<AnimationClock>();
        readonly List<TranslateTransform> moves = new List<TranslateTransform>();
        static readonly Geometry Crystal = Geometry.Parse("M0,-4 L0,4 M-3.46,-2 L3.46,2 M-3.46,2 L3.46,-2");

        class Layer { public int N, Crystals; public double Size, Fall, Sway, SwayT, Opacity; }

        public Snow(Random rand, double cacheScale)
        {
            Root = new Canvas { Width = SW, Height = SH, ClipToBounds = true, IsHitTestVisible = false };
            var mask = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            mask.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 0));
            mask.GradientStops.Add(new GradientStop(Colors.Black, 0.18));
            mask.GradientStops.Add(new GradientStop(Colors.Black, 0.9));
            mask.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 1));
            mask.Freeze();
            Root.OpacityMask = mask; // 위에서 스르르 나타나고 바닥에서 스르르 사라짐

            var edge = new SolidColorBrush(Color.FromArgb(235, 0x86, 0xAE, 0xDB));
            edge.Freeze();
            var cache = new BitmapCache(cacheScale) { SnapsToDevicePixels = false };
            cache.Freeze();
            var layers = new[]
            {
                new Layer { N = 9, Crystals = 0, Size = 0.75, Fall = 16, Sway = 4, SwayT = 4.4, Opacity = 0.75 }, // 먼 눈
                new Layer { N = 7, Crystals = 2, Size = 1.0, Fall = 11, Sway = 6, SwayT = 3.5, Opacity = 0.9 },
                new Layer { N = 5, Crystals = 2, Size = 1.3, Fall = 8, Sway = 8, SwayT = 2.9, Opacity = 1 },     // 가까운 눈
            };
            foreach (var L in layers)
            {
                var layer = new Canvas { Width = SW, Height = SH * 2, Opacity = L.Opacity };
                for (int i = 0; i < L.N; i++)
                {
                    double x = 10 + rand.NextDouble() * (SW - 20), y = rand.NextDouble() * SH;
                    double size = L.Size * (0.8 + rand.NextDouble() * 0.45);
                    bool crystal = i < L.Crystals;
                    for (int copy = 0; copy < 2; copy++) // 같은 무늬를 위아래로 두 벌 → 끊김 없이 반복
                    {
                        var f = Flake(crystal, size, edge);
                        Canvas.SetLeft(f, x); Canvas.SetTop(f, y + copy * SH);
                        layer.Children.Add(f);
                    }
                }
                layer.CacheMode = cache;
                var move = new TranslateTransform();
                layer.RenderTransform = move;
                Root.Children.Add(layer);
                moves.Add(move);
                double fall = L.Fall, sway = L.Sway, swayT = L.SwayT;
                double fallAt = rand.NextDouble() * fall, swayAt = rand.NextDouble() * swayT;
                starters.Add(() =>
                {
                    Run(move, TranslateTransform.YProperty, new DoubleAnimation(-SH, 0, new Duration(TimeSpan.FromSeconds(fall))) { RepeatBehavior = RepeatBehavior.Forever }, fallAt);
                    Run(move, TranslateTransform.XProperty, new DoubleAnimation(-sway, sway, new Duration(TimeSpan.FromSeconds(swayT)))
                    {
                        RepeatBehavior = RepeatBehavior.Forever, AutoReverse = true, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                    }, swayAt);
                });
            }
        }

        static UIElement Flake(bool crystal, double size, Brush edge)
        {
            if (crystal)
            {
                var c = new Canvas { RenderTransform = new ScaleTransform(size, size) };
                c.Children.Add(new Path { Data = Crystal, Stroke = edge, StrokeThickness = 2.6, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
                c.Children.Add(new Path { Data = Crystal, Stroke = Brushes.White, StrokeThickness = 1.3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
                return c;
            }
            double r = 2.2 * size;
            var dot = new Ellipse { Width = r * 2, Height = r * 2, Fill = Brushes.White, Stroke = edge, StrokeThickness = 0.9, Margin = new Thickness(-r, -r, 0, 0) };
            return dot;
        }

        void Run(IAnimatable target, DependencyProperty prop, AnimationTimeline anim, double seek)
        {
            Timeline.SetDesiredFrameRate(anim, 30); // 천천히 내리는 눈은 초당 30장이면 충분
            var clock = anim.CreateClock();
            target.ApplyAnimationClock(prop, clock);
            clock.Controller.Seek(TimeSpan.FromSeconds(seek), TimeSeekOrigin.BeginTime);
            clocks.Add(clock);
        }

        public void Start() { Stop(); foreach (var a in starters) a(); }
        public void Stop()
        {
            foreach (var c in clocks) { try { c.Controller.Remove(); } catch { } }
            clocks.Clear();
        }
        public void Scatter(Random rand) { foreach (var m in moves) m.Y = -rand.NextDouble() * SH; } // 확인용 정지 화면
    }

    class Bubble
    {
        public readonly Window Win;
        readonly TextBlock text;
        readonly FrameworkElement body;
        readonly TranslateTransform lift;
        readonly DispatcherTimer hideTimer = new DispatcherTimer();
        Func<Point> anchor;
        int token;
        public bool Visible { get; private set; }

        public static FrameworkElement MakeBody(out TextBlock text, out TranslateTransform lift)
        {
            var ink = new SolidColorBrush(Color.FromRgb(0x5A, 0x40, 0x36));
            var line = new SolidColorBrush(Color.FromRgb(0xEA, 0xD7, 0xCB));
            text = new TextBlock
            {
                FontSize = 14.5, Foreground = ink, FontFamily = Look.Cute,
                TextWrapping = TextWrapping.Wrap, MaxWidth = 200, TextAlignment = TextAlignment.Center
            };
            var box = new Border
            {
                Background = Brushes.White, BorderBrush = line, BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(14), Padding = new Thickness(12, 7, 12, 8), Child = text
            };
            var tail = new Path
            {
                Data = Geometry.Parse("M0,0 L7,8 L14,0"), Fill = Brushes.White, Stroke = line, StrokeThickness = 1.5,
                StrokeLineJoin = PenLineJoin.Round, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, -2, 0, 0)
            };
            lift = new TranslateTransform();
            var sp = new StackPanel { Margin = new Thickness(8, 6, 8, 8), RenderTransform = lift };
            sp.Children.Add(box);
            sp.Children.Add(tail);
            sp.Effect = new DropShadowEffect { BlurRadius = 8, ShadowDepth = 1.5, Direction = 270, Opacity = 0.18 };
            return sp;
        }

        public Bubble(Window owner)
        {
            body = MakeBody(out text, out lift);
            Win = Overlay.Make(owner);
            Win.Content = body;
            hideTimer.Tick += delegate { hideTimer.Stop(); Hide(); };
        }

        public static double Duration(string s) { return Math.Min(7, 3.4 + s.Length * 0.09); }

        public void Say(string s, Func<Point> anchorFn) { Say(s, anchorFn, -1); }

        public void Say(string s, Func<Point> anchorFn, double seconds)
        {
            token++;
            text.Text = s;
            anchor = anchorFn;
            Visible = true;
            body.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Place();
            if (!Win.IsVisible) Win.Show();
            body.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.18)));
            lift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(6, 0, TimeSpan.FromSeconds(0.35))
            {
                EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.4 }
            });
            hideTimer.Stop();
            hideTimer.Interval = TimeSpan.FromSeconds(seconds > 0 ? seconds : Duration(s));
            hideTimer.Start();
        }

        public void Place()
        {
            if (!Visible || anchor == null) return;
            var p = anchor();
            var ds = body.DesiredSize;
            Rect mb = Screens.BoundsAt(p.X, p.Y + 4); // 친구 머리가 있는 모니터 안에서만 (두 화면에 걸쳐 잘리지 않게)
            double left = Math.Max(mb.Left, Math.Min(p.X - ds.Width / 2, mb.Right - ds.Width));
            double top = Math.Max(mb.Top, p.Y - (ds.Height - 8)); // 꼬리 끝이 친구 머리 위에 오도록
            Overlay.MoveTo(Win, left, top);
        }

        // 다른 친구가 말을 시작할 때: 사라지는 효과 없이 바로 들어감 (잠깐이라도 겹쳐 보이지 않게)
        public void HideNow()
        {
            if (!Visible) return;
            Visible = false;
            hideTimer.Stop();
            token++;
            body.BeginAnimation(UIElement.OpacityProperty, null);
            body.Opacity = 0;
            Win.Hide();
        }

        public void Hide()
        {
            if (!Visible) return;
            Visible = false;
            hideTimer.Stop();
            int t = ++token;
            var a = new DoubleAnimation(0, TimeSpan.FromSeconds(0.25));
            a.Completed += delegate { if (t == token) Win.Hide(); };
            body.BeginAnimation(UIElement.OpacityProperty, a);
        }
    }

    // ── 화면의 친구 ─────────────────────────────────────────────────────
    class Figure
    {
        public readonly Window Window;
        public readonly Slot Slot;
        public bool Introduce; // 나중에 데려온 친구는 자기소개부터
        readonly Settings cfg;
        readonly Canvas scene, frame, stage;
        readonly ScaleTransform scaleT;
        readonly TranslateTransform stageT;
        readonly ScaleTransform mirrorT = new ScaleTransform(1, 1, W / 2, 0); // 옆 친구를 바라볼 때 좌우 뒤집기
        readonly RectangleGeometry clipTaskbar = new RectangleGeometry(new Rect(0, 0, W, LINE + 2));
        static int seed = Environment.TickCount;
        readonly Random rand = new Random(unchecked(seed += 7919));
        readonly List<MenuItem> sizeItems = new List<MenuItem>();
        readonly DispatcherTimer posTimer, seekTimer, playTimer, backTimer, idleTimer, talkTimer;
        Friend friend;
        Art art;
        string current;
        bool pressed, sleeping, moving, closing, ready;
        double headTop = 40;
        Snow snow;
        bool snowOn, snowStarted;
        double ox, oy; // 창 안에서 친구 그림(160×160)이 놓인 자리 (눈이 켜지면 눈 내릴 자리만큼 비켜 앉음)
        Bubble bubble;
        MenuItem addItem, sendItem, closeItem;

        const double W = 160, LINE = 150, HIDDEN = 168;

        [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);

        public static double IdleSeconds()
        {
            var li = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO)) };
            if (!GetLastInputInfo(ref li)) return 0;
            return unchecked((uint)Environment.TickCount - li.dwTime) / 1000.0;
        }

        public Figure(Settings cfg, Slot slot)
        {
            this.cfg = cfg;
            Slot = slot;
            Window = new Window
            {
                Title = Program.AppName, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
                Topmost = cfg.Topmost, ShowInTaskbar = false, ShowActivated = false, ResizeMode = ResizeMode.NoResize,
                SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.Manual
            };
            var root = new Grid();
            scaleT = new ScaleTransform(cfg.Scale, cfg.Scale);
            root.LayoutTransform = scaleT;
            frame = new Canvas { Width = W, Height = W, ClipToBounds = true };
            stage = new Canvas { Width = W, Height = W };
            stageT = new TranslateTransform(0, HIDDEN);
            var st = new TransformGroup();
            st.Children.Add(mirrorT);
            st.Children.Add(stageT);
            stage.RenderTransform = st;
            frame.Children.Add(stage);
            scene = new Canvas();
            scene.Children.Add(frame);
            root.Children.Add(scene);
            Window.Content = root;
            if (cfg.Snow) { snow = new Snow(rand, SysDpi * 1.6); scene.Children.Add(snow.Root); snowOn = true; }
            LayoutScene();

            friend = Catalog.Find(slot.Character) ?? Catalog.Friends[0];
            slot.Character = friend.Name;
            Show(friend.DefaultGesture);
            SetMode(slot.Snapped);
            SetFig(slot.Left ?? double.NaN, slot.Top ?? double.NaN);
            UpdatePosition();

            posTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            posTimer.Tick += delegate { if (!pressed) UpdatePosition(); };
            seekTimer = new DispatcherTimer { Interval = Between(60, 120) };
            seekTimer.Tick += delegate { seekTimer.Interval = Between(60, 120); if (cfg.HideSeek && !pressed && !sleeping && !moving) HideSeek(); };
            playTimer = new DispatcherTimer { Interval = Between(25, 60) };
            playTimer.Tick += delegate
            {
                playTimer.Interval = Between(25, 60);
                if (cfg.Play && !pressed && !sleeping && current == friend.DefaultGesture)
                    Play(Catalog.Ambient[rand.Next(Catalog.Ambient.Length)], 5);
            };
            talkTimer = new DispatcherTimer { Interval = Between(90, 180) };
            talkTimer.Tick += delegate
            {
                talkTimer.Interval = Between(150, 300);
                if (cfg.Talk && !pressed && !sleeping && !moving && current == friend.DefaultGesture && Party.MayTalk(150)) Say(Lines.Next());
            };
            backTimer = new DispatcherTimer();
            backTimer.Tick += delegate { backTimer.Stop(); mirrorT.ScaleX = 1; if (!sleeping) Show(friend.DefaultGesture); };
            idleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            idleTimer.Tick += delegate
            {
                double idle = IdleSeconds();
                if (!sleeping && idle > 180 && cfg.Play) { sleeping = true; backTimer.Stop(); HideBubble(); Show("sleep"); }
                else if (sleeping && idle < 5)
                {
                    sleeping = false;
                    Play("stretch", 2.2);
                    if (cfg.Talk && Party.MayTalk(5)) SayLater("다시 왔네요!", 0.5);
                }
            };

            Window.SourceInitialized += delegate
            {
                var h = new WindowInteropHelper(Window).Handle;
                SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x80); // Alt+Tab 목록에서 숨김
                Overlay.Software(h);
            };
            Window.MouseLeftButtonDown += OnMouseDown;
            Window.MouseEnter += delegate { OnHover(); };

            Window.LocationChanged += delegate { if (pressed && Slot.Snapped) SetMode(false); PlaceOverlays(); };
            Window.ContextMenu = BuildMenu();
            Window.Closing += (s, e) =>
            {
                // Alt+F4 등으로 이 창만 닫히려 하면: 메뉴의 "이 친구만 보내기"/"닫기"와 똑같이 처리 (자리 정보가 어긋나지 않게)
                if (!closing && !Party.Exiting)
                {
                    e.Cancel = true;
                    Party.RequestClose(this);
                    return;
                }
                Party.Save();
            };
            Window.Closed += delegate
            {
                foreach (var t in new[] { posTimer, seekTimer, playTimer, backTimer, idleTimer, talkTimer }) t.Stop();
                if (art != null) art.Stop();
                if (snow != null) snow.Stop();
            };
            Window.ContentRendered += delegate
            {
                if (closing) { ready = true; return; }
                ready = true;
                bubble = new Bubble(Window);
                if (Party.ShouldHide) { Window.Hide(); }
                UpdatePosition();
                ApplySettings();
                bool intro = Introduce;
                PeekIn(() =>
                {
                    Play("bow", 2.4);
                    if (cfg.Talk && Party.MayTalk(intro ? 0 : 20)) SayLater(intro ? Lines.Intro(friend.Name) : Lines.Greeting(), 0.3);
                });
                foreach (var t in new[] { posTimer, seekTimer, playTimer, idleTimer, talkTimer }) t.Start();
                TestDrop();
                if (Perf.Out != null && Party.Figures[0] == this)
                {
                    var ids = Catalog.Gestures.Select(x => x.Id).Where(friend.Has).ToList();
                    int step = 0;
                    var cyc = new DispatcherTimer { Interval = TimeSpan.FromSeconds(0.8) };
                    cyc.Tick += delegate
                    {
                        if (step < ids.Count * 2) { Play(ids[step % ids.Count], 5); step++; return; }
                        cyc.Stop(); Perf.Write(); Application.Current.Shutdown();
                    };
                    cyc.Start();
                }
            };
        }

        TimeSpan Between(int a, int b) { return TimeSpan.FromSeconds(a + rand.Next(b - a)); }

        // ── 친구끼리 놀기 ──
        public bool Free { get { return ready && !closing && !pressed && !sleeping && !moving && Window.IsVisible && current == friend.DefaultGesture; } }

        // 알림 영역 아이콘에서: 숨기기·보이기, 작업표시줄로 불러오기
        public void SetHidden(bool hide)
        {
            if (closing || !ready) return;
            if (hide) { HideBubble(); Window.Hide(); }
            else if (!Window.IsVisible) { Window.Show(); PeekIn(null); }
        }

        public void ComeHome(double? left)
        {
            if (closing || !ready) return;
            if (!Window.IsVisible) Window.Show();
            SetMode(true);
            SetFig(left ?? FigLeft, Screens.Home.Bottom - LINE * S); // 주 모니터 작업표시줄 줄에 세운다
            UpdatePosition();
            PeekIn(null);
        }
        public bool Snapped { get { return Slot.Snapped; } }
        public bool IsClosing { get { return closing; } }
        public double Scale { get { return S; } }

        // delay 초 뒤에 (필요하면 상대 쪽으로 몸을 돌려) 제스처를 하고 한마디 한다
        // delay 초 뒤에 제스처, textDelay 초 뒤에 말풍선(sayFor 초 동안, -1 이면 글 길이에 맞춰)
        public void Act(string gesture, double seconds, bool faceLeft, string text, double delay, double textDelay, double sayFor)
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Math.Max(0.01, delay)) };
            t.Tick += delegate
            {
                t.Stop();
                if (closing || moving || pressed || !ready) return;
                sleeping = false;
                if (gesture != null && friend.Has(gesture))
                {
                    Play(gesture, seconds);
                    mirrorT.ScaleX = faceLeft ? -1 : 1;
                }
            };
            t.Start();
            if (text == null) return;
            var s = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Math.Max(0.01, textDelay)) };
            s.Tick += delegate
            {
                s.Stop();
                if (closing || moving || pressed || !ready || !cfg.Talk) return;
                Say(text, sayFor);
            };
            s.Start();
        }

        public void HideBubbleNow() { if (bubble != null) bubble.HideNow(); }

        // 쉬는 시간 알림 (말 걸기를 꺼 두었어도 직접 켠 알림이라 말풍선을 띄움)
        public void Remind()
        {
            if (!Free) return;
            sleeping = false;
            Play("stretch", 4);
            Party.MayTalk(0);
            Say(Lines.BreakTime(), 6);
        }

        // 마우스를 올리면 가끔 쳐다보며 반응 (마우스 이벤트만 써서 따로 자원을 쓰지 않음)
        DateTime lastHover = DateTime.MinValue;
        void OnHover()
        {
            if (!Free || pressed || (DateTime.Now - lastHover).TotalSeconds < 20) return;
            lastHover = DateTime.Now;
            if (rand.Next(100) >= 70) return;
            string[] gs = { "look", "wave", "giggle", "cheek" };
            Play(gs[rand.Next(gs.Length)], 2.4);
            string[] says = { "앗, 안녕!", "헤헤", "뭐 해요?", "놀아 줄 거예요?" };
            if (cfg.Talk && rand.Next(100) < 30 && Party.MayTalk(30)) Say(says[rand.Next(says.Length)], 2.2);
        }

        // 한 번 만든 제스처 그림은 다시 만들지 않고 꺼내 쓴다 (클릭할 때 끊김 방지)
        readonly Dictionary<string, Art> arts = new Dictionary<string, Art>();

        static readonly double SysDpi = GetSysDpi();
        static double GetSysDpi()
        {
            try { using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) return Math.Max(1, g.DpiX / 96.0); }
            catch { return 1; }
        }

        void Show(string gesture)
        {
            long s0 = Perf.Now;
            string g = friend.Has(gesture) ? gesture : friend.DefaultGesture;
            if (art != null) art.Stop();
            stage.Children.Clear();
            Art a;
            if (!arts.TryGetValue(g, out a))
            {
                long t0 = Perf.Now;
                a = Art.Load(friend, g, SysDpi * S * 1.25); // 숨쉬기로 살짝 커지는 만큼 여유
                arts[g] = a;
                Perf.Built(Perf.Now - t0);
                if (g == friend.DefaultGesture)
                {
                    var b = SvgBuilder.Bounds(a.Root);
                    if (!b.IsEmpty) headTop = Math.Max(6, Math.Min(120, b.Top));
                }
            }
            art = a;
            current = g;
            stage.Children.Add(a.Root);
            a.Start();
            Perf.Shown(Perf.Now - s0);
        }

        void ClearArts()
        {
            if (art != null) art.Stop();
            stage.Children.Clear();
            art = null;
            arts.Clear();
        }

        void Play(string gesture, double seconds)
        {
            Show(gesture);
            backTimer.Stop();
            backTimer.Interval = TimeSpan.FromSeconds(seconds);
            backTimer.Start();
        }

        // ── 말풍선 ──
        void Say(string s) { Say(s, -1); }

        void Say(string s, double seconds)
        {
            if (bubble == null || moving || closing || !Window.IsVisible) return;
            foreach (var other in Party.Figures) if (other != this) other.HideBubbleNow(); // 말풍선이 겹치지 않게 한 번에 하나만
            bubble.Say(s, () => new Point(FigLeft + W / 2 * S, FigTop + (headTop - 3) * S), seconds);
        }

        void SayLater(string s, double seconds)
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
            t.Tick += delegate { t.Stop(); Say(s); };
            t.Start();
        }

        void HideBubble() { if (bubble != null) bubble.Hide(); }

        void PlaceOverlays() { if (ready && bubble != null) bubble.Place(); }

        // 눈은 별도 창이 아니라 친구 창 안에 같이 그린다 (창 하나만 다시 그리면 되어 훨씬 가벼움)
        void LayoutScene()
        {
            ox = snowOn ? (Snow.SW - W) / 2 : 0;
            oy = snowOn ? Snow.SH - LINE : 0;
            scene.Width = snowOn ? Snow.SW : W;
            scene.Height = oy + W;
            Canvas.SetLeft(frame, ox);
            Canvas.SetTop(frame, oy);
        }

        void SetSnow(bool on)
        {
            double fl = FigLeft, ft = FigTop;
            if (on)
            {
                if (snow == null) snow = new Snow(rand, SysDpi * 1.6);
                if (!scene.Children.Contains(snow.Root)) scene.Children.Add(snow.Root);
            }
            else if (snow != null)
            {
                snow.Stop();
                snowStarted = false;
                scene.Children.Remove(snow.Root);
            }
            snowOn = on;
            LayoutScene();
            Window.UpdateLayout();
            SetFig(fl, ft);
        }

        // 위치는 언제나 "친구 그림 상자"(160×160) 기준으로 다룬다
        double S { get { return scaleT.ScaleX; } }
        public double FigLeft { get { return Window.Left + ox * S; } }
        public double FigTop { get { return Window.Top + oy * S; } }
        void SetFig(double left, double top)
        {
            double l = left - ox * S, t = top - oy * S;
            if (!double.IsNaN(left) && !double.IsNaN(top)) { if (Window.Left != l || Window.Top != t) Overlay.MoveTo(Window, l, t); }
            else if (!double.IsNaN(left)) Window.Left = l;
            else if (!double.IsNaN(top)) Window.Top = t;
        }

        // 설정(크기·항상 위·눈·말풍선)을 이 친구에게 반영
        public void ApplySettings()
        {
            if (!ready || closing) return;
            var latest = Catalog.Find(Slot.Character);
            if (latest != null && latest != friend) { friend = latest; ClearArts(); Show(friend.DefaultGesture); } // 고친 친구는 새 모습으로
            Window.Topmost = cfg.Topmost;
            bubble.Win.Topmost = cfg.Topmost;
            if (Math.Abs(scaleT.ScaleX - cfg.Scale) > 1e-6) ApplyScale(cfg.Scale);
            foreach (var x in sizeItems) x.IsChecked = Math.Abs((double)x.Tag - cfg.Scale) < 0.01;
            if (cfg.Snow != snowOn) SetSnow(cfg.Snow);
            if (snowOn && !snowStarted) { snow.Start(); snowStarted = true; }
            if (!cfg.Talk) HideBubble();
        }

        // ── 움직임 ──
        static DoubleAnimationUsingKeyFrames Keys(double total, IEasingFunction lastEase, params double[] tv)
        {
            var a = new DoubleAnimationUsingKeyFrames { Duration = new Duration(TimeSpan.FromSeconds(total)) };
            for (int i = 0; i < tv.Length; i += 2)
            {
                var k = new EasingDoubleKeyFrame(tv[i + 1], KeyTime.FromTimeSpan(TimeSpan.FromSeconds(tv[i])));
                if (i == tv.Length - 2) k.EasingFunction = lastEase;
                a.KeyFrames.Add(k);
            }
            return a;
        }
        static BackEase Back(double amp) { return new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = amp }; }

        void PeekIn(Action done)
        {
            moving = true;
            var a = Keys(1.1, Back(0.3), 0, HIDDEN, 0.25, HIDDEN, 1.1, 0);
            a.Completed += delegate { moving = false; if (closing) return; if (done != null) done(); };
            stageT.BeginAnimation(TranslateTransform.YProperty, a);
        }

        void HideSeek()
        {
            HideBubble();
            moving = true;
            var a = Keys(3.1, Back(0.3), 0, 0, 0.35, HIDDEN, 2.2, HIDDEN, 3.1, 0);
            a.Completed += delegate { moving = false; };
            stageT.BeginAnimation(TranslateTransform.YProperty, a);
        }

        void ChangeFriend(string name)
        {
            var f = Catalog.Find(name);
            if (f == null) return;
            HideBubble();
            moving = true;
            var down = Keys(0.35, null, 0, 0, 0.35, HIDDEN);
            down.Completed += delegate
            {
                if (closing) return;
                friend = f; sleeping = false; backTimer.Stop();
                ClearArts();
                Show(f.DefaultGesture);
                Slot.Character = f.Name;
                Party.Save();
                PeekIn(() =>
                {
                    Play("bow", 2.4);
                    if (cfg.Talk && Party.MayTalk(0)) SayLater(Lines.Intro(f.Name), 0.3);
                });
            };
            stageT.BeginAnimation(TranslateTransform.YProperty, down);
        }

        public void CloseWithDuck()
        {
            if (closing) return;
            HideBubble();
            closing = true;
            foreach (var t in new[] { seekTimer, playTimer, talkTimer }) t.Stop();
            var a = Keys(0.4, null, 0, 0, 0.4, HIDDEN);
            a.Completed += delegate { Window.Close(); };
            stageT.BeginAnimation(TranslateTransform.YProperty, a);
        }

        // ── 위치: 붙임 모드는 바닥선(y=150)이 작업표시줄 윗변 ──
        void SetMode(bool snap)
        {
            Slot.Snapped = snap;
            frame.Clip = snap ? clipTaskbar : null;
        }

        // 2초마다도 불려서, 모니터를 떼어 내거나 해상도·배율이 바뀌면 알아서 보이는 자리로 옮겨 간다
        void UpdatePosition()
        {
            Rect home = Screens.Home;
            double s = S, w = W * s;
            double left = FigLeft, top = FigTop;
            if (double.IsNaN(left)) left = home.Right - w - 140;
            if (Slot.Snapped)
            {
                // 친구가 서 있는 모니터의 작업표시줄 위 (그 모니터가 없어졌으면 가장 가까운 모니터)
                Rect wa = Screens.WorkAt(left + w / 2, double.IsNaN(top) ? home.Bottom - 2 : top + LINE * s - 2);
                left = Math.Max(wa.Left, Math.Min(left, wa.Right - w));
                top = wa.Bottom - LINE * s;
            }
            else
            {
                if (double.IsNaN(top)) top = home.Bottom - 300 * s;
                // 모니터 사이 빈 곳이나 떼어 낸 모니터에 남지 않게, 가장 가까운 모니터 안으로
                Rect mb = Screens.BoundsAt(left + w / 2, top + W * s / 2);
                left = Math.Max(mb.Left, Math.Min(left, mb.Right - w));
                top = Math.Max(mb.Top - 20 * s, Math.Min(top, mb.Bottom - W * s));
            }
            SetFig(left, top);
        }

        // 놓은 자리가 그 모니터의 작업표시줄 근처면 붙는다
        void ResolveDrop()
        {
            double line = FigTop + LINE * S, cx = FigLeft + W / 2 * S;
            Rect wa = Screens.WorkAt(cx, line - 2);
            SetMode(cx >= wa.Left && cx <= wa.Right && line >= wa.Bottom - 70);
            UpdatePosition();
        }

        public void Remember()
        {
            if (!double.IsNaN(Window.Left)) Slot.Left = FigLeft;
            if (!double.IsNaN(Window.Top)) Slot.Top = FigTop;
        }

        // 확인용 (PEEKABOO_TEST_DROP="이름|x|y"): 그 친구를 마우스로 끌어 (x,y)에 놓은 것처럼 (테스트용 PC 에서 마우스 없이)
        void TestDrop()
        {
            var spec = (Dev.Get("PEEKABOO_TEST_DROP") ?? "").Split('|');
            double x, y;
            if (spec.Length != 3 || spec[0] != friend.Name || !double.TryParse(spec[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) || !double.TryParse(spec[2], NumberStyles.Float, CultureInfo.InvariantCulture, out y)) return;
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
            t.Tick += delegate
            {
                t.Stop();
                SetMode(false);
                SetFig(x, y);
                ResolveDrop();
                Party.Save();
                Dev.Log("test-drop " + friend.Name + " snapped=" + Slot.Snapped);
            };
            t.Start();
        }

        void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            pressed = true;
            double x0 = Window.Left, y0 = Window.Top;
            bool wasSnapped = Slot.Snapped;
            try { Window.DragMove(); } catch (InvalidOperationException) { }
            pressed = false;
            Dev.Log("mouse " + friend.Name + " moved " + Math.Round(Math.Abs(Window.Left - x0) + Math.Abs(Window.Top - y0)));
            if (Math.Abs(Window.Left - x0) + Math.Abs(Window.Top - y0) < 4)
            {
                SetMode(wasSnapped);
                UpdatePosition();
                sleeping = false;
                Play(Catalog.Reactions[rand.Next(Catalog.Reactions.Length)], 2.8);
                if (cfg.Talk && rand.Next(100) < 35 && Party.MayTalk(4)) Say(Lines.OnClick());
                Party.NeighborReact(this);
            }
            else { ResolveDrop(); Party.Save(); }
        }

        // 새 친구는 작업표시줄에서 겹치지 않는 옆자리로
        public void AddFriend()
        {
            if (Party.Figures.Count >= Party.Max || Picker.Busy || Party.Restarting || closing) return;
            var names = Picker.ShowMany(cfg, Party.RandomOther(), Party.Max - Party.Figures.Count);
            Party.Refresh();
            if (names == null || closing || !Party.Figures.Contains(this)) return;
            // 지금 친구가 있는 모니터의 작업표시줄에 세운다
            Rect wa = Screens.WorkAt(FigLeft + W / 2 * S, FigTop + LINE * S - 2);
            double w = W * cfg.Scale, step = w + 6;
            foreach (var name in names)
            {
                if (Party.Figures.Count >= Party.Max) break;
                double? spot = null;
                for (int k = 1; k <= Party.Max * 2 + 2 && spot == null; k++)
                {
                    double x = FigLeft + (k % 2 == 1 ? -1 : 1) * ((k + 1) / 2) * step;
                    if (x < wa.Left || x + w > wa.Right) continue;
                    if (Party.Figures.Any(o => o.Slot.Snapped && Math.Abs(o.FigLeft - x) < w * 0.8 && Math.Abs(o.FigTop + LINE * S - wa.Bottom) < 8)) continue; // 같은 작업표시줄의 친구만
                    spot = x;
                }
                Party.Add(new Slot { Character = name, Left = spot ?? FigLeft, Top = FigTop, Snapped = true }, true);
            }
            Party.Save();
        }

        // ── 메뉴 ──
        static MenuItem Item(ItemsControl parent, string header, RoutedEventHandler click, bool checkable = false, bool isChecked = false)
        {
            var mi = new MenuItem { Header = header };
            if (checkable) { mi.IsCheckable = true; mi.IsChecked = isChecked; }
            if (click != null) mi.Click += click;
            parent.Items.Add(mi);
            return mi;
        }

        ContextMenu BuildMenu()
        {
            var menu = new ContextMenu { FontFamily = Look.Soft, FontSize = 13.5 };
            menu.Opened += delegate
            {
                if (closing) { menu.IsOpen = false; return; }
                foreach (var x in sizeItems) x.IsChecked = Math.Abs((double)x.Tag - cfg.Scale) < 0.01;
                int n = Party.Figures.Count;
                addItem.IsEnabled = n < Party.Max;
                addItem.Header = n < Party.Max ? "친구 더 데려오기…" : "친구 더 데려오기 (최대 " + Party.Max + "명)";
                sendItem.Visibility = n > 1 ? Visibility.Visible : Visibility.Collapsed;
                closeItem.Header = n > 1 ? "모두 닫기" : "닫기";
            };
            Item(menu, "깜짝 인사", delegate { sleeping = false; Play(Catalog.Reactions[rand.Next(Catalog.Reactions.Length)], 2.8); });
            Item(menu, "한마디 해 줘", delegate
            {
                sleeping = false;
                if (current == "sleep") Show(friend.DefaultGesture);
                Party.MayTalk(0);
                Say(Lines.Next());
            });
            var gm = Item(menu, "제스처", null);
            foreach (var g in Catalog.Gestures)
            {
                var gi = g;
                Item(gm, g.Name, delegate { sleeping = false; if (friend.Has(gi.Id)) Play(gi.Id, gi.Id == "sleep" ? 6 : 4); });
            }
            menu.Items.Add(new Separator());
            Item(menu, "친구 바꾸기…", delegate
            {
                if (Picker.Busy || Party.Restarting || closing) return;
                string name = Picker.Show(cfg, friend.Name);
                Party.Refresh(); // 고르기 창에서 친구를 고쳤을 수도 있음
                Party.Save();
                if (closing || !Party.Figures.Contains(this)) return;
                if (name != null && name != friend.Name) ChangeFriend(name);
            });
            addItem = Item(menu, "친구 더 데려오기…", delegate { AddFriend(); });
            menu.Items.Add(new Separator());

            var size = Item(menu, "크기", null);
            foreach (var o in new[] { Tuple.Create("아주 작게", 0.55), Tuple.Create("작게", 0.75), Tuple.Create("보통", 1.0), Tuple.Create("크게", 1.3), Tuple.Create("아주 크게", 1.6) })
            {
                double value = o.Item2;
                var mi = Item(size, o.Item1, delegate { cfg.Scale = value; Party.Refresh(); Party.Save(); }, true, Math.Abs(cfg.Scale - value) < 0.01);
                mi.Tag = value;
                sizeItems.Add(mi);
            }
            // 켜고 끄는 설정은 메뉴가 길어지지 않게 설정 창 하나로
            Item(menu, "설정…", delegate { if (!closing) SettingsWindow.Open(cfg, null); });
            Item(menu, "작업표시줄로 돌아가기", delegate { SetMode(true); UpdatePosition(); PeekIn(null); Party.Save(); });
            menu.Items.Add(new Separator());
            sendItem = Item(menu, "이 친구만 보내기", delegate { Party.Send(this); });
            Item(menu, "모두 집어넣고 다시 고르기", delegate { if (!Picker.Busy) Party.PutAllAway(); });
            closeItem = Item(menu, "닫기", delegate { Party.CloseAll(); });
            return menu;
        }

        void ApplyScale(double value)
        {
            double fl = FigLeft, ft = FigTop;
            scaleT.ScaleX = value; scaleT.ScaleY = value;
            string g = current ?? friend.DefaultGesture;
            ClearArts();   // 캐시 비트맵을 새 크기에 맞춰 다시 그림
            Show(g);
            Window.UpdateLayout();
            SetFig(fl, ft);
            UpdatePosition();
            PlaceOverlays();
        }
    }

    // ── 빌드·확인용 ─────────────────────────────────────────────────────
    static class Tools
    {
        static void SavePng(FrameworkElement e, int w, int h, string file)
        {
            e.Measure(new Size(w, h)); e.Arrange(new Rect(0, 0, w, h)); e.UpdateLayout();
            var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(e);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var fs = File.Create(file)) enc.Save(fs);
        }

        // 아이콘 한 장: 친구 모습을 여백 없이 꽉 차게 잘라서 px 크기로 (작은 크기에서도 잘 보이게)
        public static BitmapSource IconFrame(int px)
        {
            var art = Art.Load(Catalog.Friends[0], "idle");
            var b = SvgBuilder.Bounds(art.Root);
            if (b.IsEmpty) b = new Rect(0, 0, 160, 160);
            double side = Math.Max(b.Width, b.Height) * (px <= 32 ? 0.93 : 1.02);
            double cx = b.X + b.Width / 2, cy = b.Y + b.Height / 2 + (px <= 32 ? 3 : 0); // 작은 아이콘은 그림자 쪽을 살짝 잘라 몸을 키움
            art.Root.RenderTransform = new TranslateTransform(side / 2 - cx, side / 2 - cy);
            var frame = new Canvas { Width = side, Height = side, ClipToBounds = true };
            frame.Children.Add(art.Root);
            var vb = new Viewbox { Width = px, Height = px, Child = frame };
            RenderOptions.SetBitmapScalingMode(vb, BitmapScalingMode.HighQuality);
            vb.Measure(new Size(px, px)); vb.Arrange(new Rect(0, 0, px, px)); vb.UpdateLayout();
            var rtb = new RenderTargetBitmap(px, px, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(vb);
            rtb.Freeze();
            return rtb;
        }

        static byte[] Png(BitmapSource s)
        {
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(s));
            using (var ms = new MemoryStream()) { enc.Save(ms); return ms.ToArray(); }
        }

        // exe 아이콘: 크기별로 따로 그려 넣어서 작업표시줄·탐색기 어디서나 또렷하게
        public static void MakeIcon(string icoPath) { File.WriteAllBytes(icoPath, IconBytes()); }

        static byte[] iconBytes;
        public static byte[] IconBytes()
        {
            if (iconBytes != null) return iconBytes;
            int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
            var pngs = sizes.Select(s => Png(IconFrame(s))).ToList();
            using (var fs = new MemoryStream())
            using (var bw = new BinaryWriter(fs))
            {
                bw.Write((ushort)0); bw.Write((ushort)1); bw.Write((ushort)sizes.Length);
                uint offset = (uint)(6 + 16 * sizes.Length);
                for (int i = 0; i < sizes.Length; i++)
                {
                    bw.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); bw.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                    bw.Write((byte)0); bw.Write((byte)0);
                    bw.Write((ushort)1); bw.Write((ushort)32);
                    bw.Write((uint)pngs[i].Length); bw.Write(offset);
                    offset += (uint)pngs[i].Length;
                }
                foreach (var p in pngs) bw.Write(p);
                bw.Flush();
                iconBytes = fs.ToArray();
            }
            return iconBytes;
        }

        // 창(고르기 창 등)에 아이콘을 직접 넣는다 → 작업표시줄이 예전 아이콘을 기억하고 있어도 새 아이콘이 보임
        public static ImageSource WindowIcon()
        {
            try { return BitmapFrame.Create(new MemoryStream(IconBytes())); }
            catch { return null; }
        }

        // 확인용: 아이콘을 밝은·어두운 바탕에 크기별로 늘어놓은 그림
        public static void IconSheet(string png)
        {
            var row = new StackPanel { Orientation = Orientation.Vertical };
            foreach (var bg in new[] { Color.FromRgb(0xF3, 0xE4, 0xE8), Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0x20, 0x20, 0x24) })
            {
                var sp = new StackPanel { Orientation = Orientation.Horizontal, Background = new SolidColorBrush(bg) };
                foreach (int s in new[] { 16, 20, 24, 32, 48 })
                {
                    var img = new Image { Source = IconFrame(s), Width = s, Height = s, Margin = new Thickness(10) };
                    RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.NearestNeighbor);
                    sp.Children.Add(img);
                }
                row.Children.Add(sp);
            }
            var vb = new Viewbox { Width = 900, Child = row };
            SavePng(vb, 900, 3 * 68 * 900 / 340, png);
        }
        static FrameworkElement Cell(Friend f, string g, string label)
        {
            var cell = new Grid { Width = 120, Height = 136, Background = new SolidColorBrush(Color.FromRgb(0xFD, 0xF7, 0xF1)) };
            cell.Children.Add(new Viewbox { Width = 112, Height = 112, VerticalAlignment = VerticalAlignment.Top, Child = Art.Load(f, g).Root });
            cell.Children.Add(new TextBlock { Text = label, FontSize = 11, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(4, 0, 0, 4) });
            return cell;
        }

        public static void MakeSheet(string png)
        {
            var grid = new UniformGrid { Columns = 15 };
            foreach (var f in Catalog.Friends) grid.Children.Add(Cell(f, f.DefaultGesture, f.Name));
            int rows = (Catalog.Friends.Count + 14) / 15;
            SavePng(grid, 120 * 15, 136 * rows, png);
        }

        // 확인용: 작업표시줄 위 친구 + 눈 + 말풍선을 한 장으로
        public static void MakeOverlaySheet(string png)
        {
            var rnd = new Random(3);
            var panel = new Canvas
            {
                Width = 1000, Height = 330, ClipToBounds = true,
                Background = new LinearGradientBrush(Color.FromRgb(0x2E, 0x4A, 0x78), Color.FromRgb(0xF4, 0xF6, 0xFA), 90)
            };
            var bar = new Rectangle { Width = 1000, Height = 48, Fill = new SolidColorBrush(Color.FromArgb(240, 0x20, 0x22, 0x2A)) };
            Canvas.SetTop(bar, 282);
            panel.Children.Add(bar);
            int[] idx = { 0, 30, 80 };
            string[] says = { Lines.Greeting(), "물 한 잔 마셔요", Lines.Intro(Catalog.Friends[80].Name) };
            for (int i = 0; i < 3; i++)
            {
                var f = Catalog.Friends[idx[i]];
                double x = 60 + i * 320, top = 282 - 150;
                var art = Art.Load(f, f.DefaultGesture);
                var fig = new Canvas { Width = 160, Height = 152, ClipToBounds = true };
                fig.Children.Add(art.Root);
                Canvas.SetLeft(fig, x); Canvas.SetTop(fig, top);
                panel.Children.Add(fig);
                var snow = new Snow(rnd, 1);
                snow.Scatter(rnd);
                Canvas.SetLeft(snow.Root, x + 80 - Snow.SW / 2); Canvas.SetTop(snow.Root, 282 - Snow.SH);
                panel.Children.Add(snow.Root);
                TextBlock t; TranslateTransform l;
                var body = Bubble.MakeBody(out t, out l);
                t.Text = says[i];
                body.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var b = SvgBuilder.Bounds(art.Root);
                Canvas.SetLeft(body, x + 80 - body.DesiredSize.Width / 2);
                Canvas.SetTop(body, top + b.Top - 3 - (body.DesiredSize.Height - 8));
                panel.Children.Add(body);
            }
            SavePng(panel, 1000, 330, png);
        }

        // 확인용: 그림 엔진 두 벌(mochi.js 원본, Mochi.cs 포팅)이 글자 하나까지 같은 그림을 그리는지
        //   refFile = node gen-data.js <out> <refFile> 로 만든 기준 그림
        public static void Parity(string refFile, string outFile)
        {
            var defs = new Dictionary<string, Dictionary<string, string>>();
            int total = 0, same = 0, diff = 0;
            var sb = new StringBuilder();
            foreach (var line in File.ReadLines(refFile, new UTF8Encoding(false)))
            {
                if (line.Length == 0) continue;
                var p = line.Split('\t');
                if (p[0] == "D")
                {
                    var d = new Dictionary<string, string>();
                    if (p.Length > 2 && p[2].Length > 0)
                        foreach (var kv in p[2].Split('&'))
                        {
                            int eq = kv.IndexOf('=');
                            d[kv.Substring(0, eq)] = Uri.UnescapeDataString(kv.Substring(eq + 1));
                        }
                    defs[p[1]] = d;
                    continue;
                }
                if (p[0] != "S" || p.Length < 4) continue;
                total++;
                string got;
                try { got = Mochi.Render(defs[p[1]], p[2], "u"); }
                catch (Exception ex) { got = "예외 " + ex.GetType().Name; }
                if (got == p[3]) { same++; continue; }
                diff++;
                if (diff <= 5)
                {
                    int i = 0;
                    while (i < got.Length && i < p[3].Length && got[i] == p[3][i]) i++;
                    sb.AppendLine("다름: 친구 " + p[1] + " " + p[2] + " @" + i + "  js=" + p[3].Substring(i, Math.Min(60, p[3].Length - i)) + "  cs=" + got.Substring(i, Math.Min(60, got.Length - i)));
                }
            }
            sb.AppendLine("그림 " + total + "장 / 같음 " + same + " / 다름 " + diff);
            File.WriteAllText(outFile, sb.ToString(), new UTF8Encoding(false));
        }

        // 확인용: D-day·만난 날·요일 말과 새 설정 값 저장/읽기 (날짜를 정해 놓고 계산)
        public static void LinesTest(string outFile)
        {
            var sb = new StringBuilder();
            int bad = 0;
            Action<string, bool> check = (name, ok) => { if (!ok) bad++; sb.AppendLine((ok ? "맞음 " : "틀림(!) ") + name); };
            var day = new DateTime(2026, 12, 2);
            Func<string, int, bool, DDay> D = (n, offset, y) => new DDay { Name = n, Date = day.AddDays(offset), Yearly = y };
            check("윤년 생일(2/29)은 평년엔 2/28", new DDay { Name = "x", Date = new DateTime(2024, 2, 29), Yearly = true }.DaysLeft(new DateTime(2027, 2, 27)) == 1);
            check("한 번뿐인 날 29일 전", new DDay { Name = "x", Date = new DateTime(2026, 12, 31) }.DaysLeft(day) == 29);
            check("한 번뿐인 날이 지나면 -1", new DDay { Name = "x", Date = new DateTime(2026, 12, 31) }.DaysLeft(new DateTime(2027, 1, 1)) == -1);
            check("매년: 지난 뒤엔 내년 그날", new DDay { Name = "x", Date = new DateTime(2000, 12, 25), Yearly = true }.DaysLeft(new DateTime(2026, 12, 26)) == 364);

            // 공휴일 (2026년 대체공휴일 4번, 설날·추석, 어린이날+부처님오신날이 겹친 2025년, 추석+개천절이 겹친 2017년)
            Func<int, int, int, bool> H = (y, m, d) => Holidays.IsHoliday(new DateTime(y, m, d));
            check("2026 대체공휴일 3/2·5/25·8/17·10/5", H(2026, 3, 2) && H(2026, 5, 25) && H(2026, 8, 17) && H(2026, 10, 5));
            check("2026 설날 2/16~18, 추석 9/24~26 (대체 없음)", H(2026, 2, 16) && H(2026, 2, 17) && H(2026, 2, 18) && H(2026, 9, 24) && H(2026, 9, 26) && !H(2026, 9, 28) && !H(2026, 2, 19));
            check("2027 설날 2/6~8, 일요일 겹쳐 2/9 대체", H(2027, 2, 6) && H(2027, 2, 8) && H(2027, 2, 9) && !H(2027, 2, 10));
            check("2027 추석 9/14~16", H(2027, 9, 14) && H(2027, 9, 15) && H(2027, 9, 16) && !H(2027, 9, 17));
            check("2025 어린이날=부처님오신날 → 5/6 대체 하루만", H(2025, 5, 5) && H(2025, 5, 6) && !H(2025, 5, 7));
            check("2017 추석과 개천절이 겹쳐 10/6 대체", H(2017, 10, 6));
            check("현충일·신정은 대체 없음 (2026 6/6 토 → 6/8 평일)", H(2026, 6, 6) && !H(2026, 6, 8));
            check("평범한 날은 공휴일 아님", !H(2026, 12, 24) && !H(2026, 12, 11) && H(2026, 12, 25));

            // 매월 · 매주
            Func<int, Shift, DDay> M = (dayOfMonth, mv) => new DDay { Name = "월급날", Date = day, Every = Repeat.Monthly, Day = dayOfMonth, Move = mv };
            check("매월 25일·앞 평일: 2026-12-25(성탄절) → 12/24", M(25, Shift.Before).Next(new DateTime(2026, 12, 11)) == new DateTime(2026, 12, 24));
            check("매월 25일·뒤 평일: 12/25 → 12/28(월)", M(25, Shift.After).Next(new DateTime(2026, 12, 11)) == new DateTime(2026, 12, 28));
            check("매월 25일·그대로: 12/25", M(25, Shift.None).Next(new DateTime(2026, 12, 11)) == new DateTime(2026, 12, 25));
            check("매월 말일·앞 평일: 2027-01-31(일) → 1/29(금)", M(0, Shift.Before).Next(new DateTime(2027, 1, 20)) == new DateTime(2027, 1, 29));
            check("매월 31일은 2월엔 28일", M(31, Shift.None).Next(new DateTime(2027, 2, 1)) == new DateTime(2027, 2, 28));
            check("매월 1일·앞 평일: 2027-01-01(신정) → 2026-12-31", M(1, Shift.Before).Next(new DateTime(2026, 12, 26)) == new DateTime(2026, 12, 31));
            check("그달 그날이 지나면 다음 달", M(10, Shift.None).Next(new DateTime(2026, 12, 11)) == new DateTime(2027, 1, 10));
            check("당겨진 날이 오늘이면 오늘", M(25, Shift.Before).DaysLeft(new DateTime(2026, 12, 24)) == 0);
            check("매주 금요일: 목요일엔 1일, 금요일엔 0일", new DDay { Name = "x", Every = Repeat.Weekly, Weekday = DayOfWeek.Friday }.DaysLeft(new DateTime(2026, 12, 10)) == 1
                && new DDay { Name = "x", Every = Repeat.Weekly, Weekday = DayOfWeek.Friday }.DaysLeft(new DateTime(2026, 12, 11)) == 0);
            var fm = DDay.Parse(M(0, Shift.After).Format()); var fw = DDay.Parse(new DDay { Name = "분리수거", Date = day, Every = Repeat.Weekly, Weekday = DayOfWeek.Tuesday }.Format());
            check("매월·매주 저장 모양 왕복", fm != null && fm.Every == Repeat.Monthly && fm.Day == 0 && fm.Move == Shift.After && fw != null && fw.Every == Repeat.Weekly && fw.Weekday == DayOfWeek.Tuesday);
            var old = DDay.Parse("생일|2026-02-03|1");
            check("예전 모양(매년)도 그대로 읽음", old != null && old.Every == Repeat.Yearly && old.Date == new DateTime(2026, 2, 3));
            check("이상한 반복 값은 버림", DDay.Parse("x|2026-01-01|m|32") == null && DDay.Parse("x|2026-01-01|w|9") == null && DDay.Parse("x|2026-01-01|m|L|b").Day == 0);

            var c = new Settings();
            c.DDays.Add(D("생일", 3, true)); c.DDays.Add(D("파티", 0, false));
            var p = Lines.Personal(c, day, false);
            check("D-3 말", p.Contains("생일까지 D-3!"));
            check("오늘 말 (받침 없음)", p.Contains("오늘은 파티예요!"));
            c.DDays.Clear(); c.DDays.Add(D("생일", 0, true));
            check("오늘 말 (받침 있음)", Lines.Personal(c, day, true).Contains("오늘은 생일이에요!"));
            c.DDays.Clear(); c.DDays.Add(D("여행", 40, false));
            check("30일보다 멀면 조용히", Lines.Personal(c, day, false).Count == 0);
            c.DDays.Clear(); c.DDays.Add(M(12, Shift.None)); // 2026-12-02 기준 10일 뒤
            check("매월은 7일보다 멀면 조용히", Lines.Personal(c, day, false).Count == 0);
            c.DDays.Clear(); c.DDays.Add(M(9, Shift.None));
            check("매월 D-7 말", Lines.Personal(c, day, false).Contains("월급날까지 D-7!"));
            c.DDays.Clear(); c.DDays.Add(M(2, Shift.None));
            check("매월 그날은 '축하' 대신", Lines.Personal(c, day, true).Contains("오늘은 월급날이에요!") && Lines.Personal(c, day, true).Contains("드디어 월급날이에요!"));
            c.DDays.Clear();
            c.Met = day.AddDays(-99);
            check("만난 지 100일", Lines.Personal(c, day, true).Contains("우리 만난 지 100일이에요!"));
            c.Met = day.AddYears(-1);
            check("만난 지 1년", Lines.Personal(c, day, true).Contains("우리 만난 지 1년이에요!"));
            c.Met = day.AddDays(-10);
            check("평범한 날엔 조용히", Lines.Personal(c, day, true).Count == 0);

            // 저장했다 다시 읽기 (시험용 폴더에서만)
            if (Dev.Sandboxed)
            {
                var s = new Settings { Break = 60, Met = day };
                s.Slots[0].Character = Catalog.Friends[0].Name;
                s.DDays.Add(D("내 생일", 5, true)); s.DDays.Add(D("여행|가자", 9, false));
                s.Save();
                var r = Settings.Load();
                check("쉬는 시간 간격 저장", r.Break == 60);
                check("만난 날 저장", r.Met == day);
                check("D-day 저장 (| 는 빼고)", r.DDays.Count == 2 && r.DDays[0].Name == "내 생일" && r.DDays[0].Yearly && r.DDays[1].Name == "여행가자" && r.DDays[1].Date == day.AddDays(9));
                File.WriteAllText(System.IO.Path.Combine(Settings.Dir, "settings.ini"), "[PeekabooFriends]\nBreak=45\nMet=2999-01-01\nDDay=|2026-01-01|1\nDDay=a|2026-13-01|1\nDDay=b|2026-02-03|1\nDDay=c|2026-02-03\nDDay=d|2026-02-03\nDDay=e|2026-02-03\nDDay=f|2026-02-03|m|0\nDDay=g|2026-02-03|w|5\nDDay=h|2026-02-03\n", new UTF8Encoding(false));
                r = Settings.Load();
                check("이상한 값은 무시", r.Break == 0 && !r.Met.HasValue && r.DDays.Count == DDay.Max && r.DDays[0].Name == "b" && !r.ReadFailed);
            }
            sb.AppendLine("틀림 " + bad);
            File.WriteAllText(outFile, sb.ToString(), new UTF8Encoding(false));
        }

        // 확인용: 친구 코드로 내보냈다 다시 읽어도 같은 그림이 나오는지, 이상한 코드는 막는지
        public static void CodeTest(string outFile)
        {
            var sb = new StringBuilder();
            int ok = 0, bad = 0, maxLen = 0;
            foreach (var f in Catalog.Friends)
            {
                string code = FriendCode.Encode(f.Def);
                maxLen = Math.Max(maxLen, code.Length);
                var back = FriendCode.Decode(code);
                bool same = back != null && Catalog.Gestures.All(g => !f.Has(g.Id) || Mochi.Render(back, g.Id, "u") == Mochi.Render(f.Def, g.Id, "u"));
                if (same) ok++; else { bad++; sb.AppendLine("다름: " + f.Name + " " + code); }
            }
            sb.AppendLine("왕복 같음 " + ok + " / 다름 " + bad + " / 가장 긴 코드 " + maxLen + "자");
            // 메신저에서 복사했을 때 생기는 모양들
            string c0 = FriendCode.Encode(Catalog.Friends[0].Def);
            int mid = c0.Length / 2;
            var messy = new[]
            {
                Tuple.Create("앞뒤에 말", "친구 코드야! " + c0 + " 이거 붙여 넣어 봐"),
                Tuple.Create("영어 말이 뒤에", c0 + " please paste"),
                Tuple.Create("줄바꿈으로 끊김", c0.Substring(0, mid) + "\r\n" + c0.Substring(mid)),
                Tuple.Create("띄어쓰기로 끊김", c0.Substring(0, 20) + " " + c0.Substring(20, 30) + " " + c0.Substring(50)),
                Tuple.Create("끝에 느낌표", c0 + "!!"),
                Tuple.Create("따옴표로 감쌈", "\"" + c0 + "\""),
                Tuple.Create("소문자 머리", "pkb1-" + c0.Substring(5)),
                Tuple.Create("앞뒤 빈 줄", "\n\n  " + c0 + "  \n"),
            };
            foreach (var m in messy)
            {
                var r = FriendCode.Decode(m.Item2);
                bool same = r != null && Mochi.Render(r, "idle", "u") == Mochi.Render(Catalog.Friends[0].Def, "idle", "u");
                sb.AppendLine("메신저 모양 '" + m.Item1 + "' → " + (same ? "정상" : r == null ? "못 읽음(!)" : "다른 그림(!)"));
            }
            var evil = new Dictionary<string, string> { { "n", "\"><svg onload=x>&amp;" }, { "s", "cat" }, { "col", "#FFFFFF\" onload=\"x" }, { "hat", "../../x" }, { "zz", "1" } };
            var e = FriendCode.Decode(FriendCode.Encode(evil));
            sb.AppendLine("이상한 값 → " + (e == null ? "거부" : string.Join("&", e.Select(kv => kv.Key + "=" + kv.Value))));
            // XML 에 넣을 수 없는 글자(U+FFFF)·짝 잃은 이모지 반쪽이 든 이름 → 받아들이되 안전하게 고쳐져야 함
            foreach (var rawName in new[] { "%EF%BF%BF%EA%B3%A0%EC%96%91%EC%9D%B4", "%ED%95%98%EB%82%98%EB%91%98%EC%85%8B%EB%84%B7%EB%8B%A4%EC%84%AF%EC%97%AC%EC%84%AF%EC%9D%BC%EA%B3%B1%EC%97%AC%EB%8D%9F%EC%95%84%ED%99%89%EC%97%B4%F0%9F%98%80%F0%9F%98%80", "%F0%9F%90%B1" })
            {
                byte[] raw = Encoding.UTF8.GetBytes("n=" + rawName + "&s=cat&col=%23FFFFFF");
                string code;
                using (var ms = new MemoryStream())
                {
                    using (var z = new DeflateStream(ms, CompressionMode.Compress, true)) z.Write(raw, 0, raw.Length);
                    code = "PKB1-" + Convert.ToBase64String(ms.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
                }
                var d = FriendCode.Decode(code);
                string verdict;
                try
                {
                    if (d == null) verdict = "거부";
                    else
                    {
                        var doc = new XmlDocument(); doc.LoadXml(Mochi.Render(d, "idle", "u"));
                        FriendCode.Encode(d); // 다시 코드로 만들 때도 문제없어야 함
                        verdict = "안전하게 받음 (이름: " + d["n"] + ")";
                    }
                }
                catch (Exception ex) { verdict = "문제(!) " + ex.GetType().Name; }
                sb.AppendLine("이상한 이름 → " + verdict);
            }
            foreach (var junk in new[] { "", "PKB1-", "PKB1-!!!!", "hello", "PKB1-" + new string('A', 5000) })
                sb.AppendLine("엉터리 코드 '" + (junk.Length > 12 ? junk.Substring(0, 12) + "…" : junk) + "' → " + (FriendCode.Decode(junk) == null ? "거부" : "통과(!)"));
            File.WriteAllText(outFile, sb.ToString(), new UTF8Encoding(false));
        }

        // 확인용: 엉터리·악의적인 친구 코드를 수천 개 넣어도 앱이 꺼질 일이 없는지
        public static void Fuzz(string outFile)
        {
            var rnd = new Random(12345);
            var sb = new StringBuilder();
            const string b64 = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";
            int thrown = 0;
            for (int i = 0; i < 20000; i++)
            {
                var s = new StringBuilder("PKB1-");
                int len = rnd.Next(0, 300);
                for (int k = 0; k < len; k++) s.Append(b64[rnd.Next(b64.Length)]);
                try { FriendCode.Decode(s.ToString()); } catch { thrown++; }
            }
            sb.AppendLine("무작위 코드 20000개 → 예외 " + thrown);

            // 만들기 화면에서 종류만 바꾼 최소 정의로도 모든 제스처가 그려지는지
            var minimal = new List<Dictionary<string, string>>();
            foreach (var sp in Mochi.Species)
            {
                var d0 = new Dictionary<string, string> { { "n", "x" }, { "col", "#F2C9A0" } };
                Parts.SetSpecies(d0, sp);
                minimal.Add(d0);
            }
            var hd = new Dictionary<string, string> { { "n", "x" }, { "col", "#F2C9A0" } }; Parts.SetSpecies(hd, "human"); minimal.Add(hd);
            foreach (var o in Parts.ObjNames.Keys) minimal.Add(new Dictionary<string, string> { { "n", "x" }, { "k", "o" }, { "s", o }, { "col", "#F2C9A0" } });
            foreach (var d0 in minimal.ToList())
                foreach (var h in Mochi.Hats.Concat(Mochi.Necks.Select(x => "neck:" + x)).Concat(Mochi.Items.Select(x => "item:" + x)).Concat(Mochi.Hairs.Select(x => "hair:" + x)).Concat(Mochi.Suits.Select(x => "suit:" + x)))
                {
                    var d1 = new Dictionary<string, string>(d0);
                    if (h.StartsWith("neck:")) d1["neck"] = h.Substring(5);
                    else if (h.StartsWith("item:")) d1["item"] = h.Substring(5);
                    else if (h.StartsWith("hair:")) { if (Parts.Get(d1, "k") != "h") continue; d1["hair"] = h.Substring(5); }
                    else if (h.StartsWith("suit:")) { if (Parts.Get(d1, "k") != "h") continue; d1["suit"] = h.Substring(5); }
                    else d1["hat"] = h;
                    foreach (var extra in new[] { "glasses", "antler", "elfEars", "snow" }) if (rnd.Next(3) == 0) d1[extra] = "1";
                    minimal.Add(d1);
                }
            var badKinds = new SortedSet<string>();
            foreach (var d0 in minimal)
                foreach (var g in Catalog.Gestures)
                {
                    if (g.NeedItem && !d0.ContainsKey("item")) continue;
                    try
                    {
                        var doc = new XmlDocument();
                        string svg0 = Mochi.Render(d0, g.Id, "u");
                        if (svg0.Contains("undefined") || svg0.Contains("NaN")) throw new Exception("빈 값");
                        doc.LoadXml(svg0);
                        new SvgBuilder(new Art(), doc.DocumentElement).Build();
                    }
                    catch { badKinds.Add((Parts.Get(d0, "k") == "h" ? "human" : Parts.Get(d0, "s")) + (d0.ContainsKey("hat") ? "+" + d0["hat"] : "") + (d0.ContainsKey("neck") ? "+neck:" + d0["neck"] : "") + (d0.ContainsKey("item") ? "+item:" + d0["item"] : "")); }
                }
            sb.AppendLine("만들기 조합 " + minimal.Count + "개 중 그림 실패: " + (badKinds.Count == 0 ? "없음" : string.Join(", ", badKinds.Take(60)) + (badKinds.Count > 60 ? " …(" + badKinds.Count + "개)" : "")));

            string[] keys = { "n", "s", "k", "col", "i", "x", "hc", "nc", "ic", "earC", "tailC", "l", "belly", "c1", "c2", "w", "y", "muz", "hand", "limb", "feetC", "wingC", "hairC", "clothes",
                              "hat", "neck", "item", "hair", "suit", "ear", "tail", "pat", "shape", "eyes", "mouth", "nose", "wings", "antler", "elfEars", "glasses", "beard", "teeth", "facePatch", "milk", "snow", "zz", "c", "d" };
            var pools = new List<string>();
            pools.AddRange(Mochi.Species); pools.AddRange(Mochi.Hats); pools.AddRange(Mochi.Necks); pools.AddRange(Mochi.Items); pools.AddRange(Mochi.Hairs); pools.AddRange(Mochi.Suits);
            pools.AddRange(Parts.ObjNames.Keys);
            pools.AddRange(new[] { "h", "o", "a", "1", "2", "0", "happy", "closed", "dragon", "angel", "tabby", "tux", "star", "box", "red", "carrot", "" });
            Func<string> junk = () =>
            {
                var j = new StringBuilder();
                int n = rnd.Next(0, 24);
                for (int k = 0; k < n; k++)
                {
                    int pick = rnd.Next(6);
                    if (pick == 0) j.Append((char)rnd.Next(0, 0x20));
                    else if (pick == 1) j.Append((char)rnd.Next(0xD800, 0xE000));     // 짝 잃은 서로게이트
                    else if (pick == 2) j.Append("<>&\"'|=%#;\n"[rnd.Next(11)]);
                    else if (pick == 3) j.Append((char)rnd.Next(0xAC00, 0xD7A4));
                    else if (pick == 4) j.Append((char)(0xFFF0 + rnd.Next(16)));
                    else j.Append((char)rnd.Next(0x20, 0x7F));
                }
                return j.ToString();
            };
            int accepted = 0, renderFail = 0, encodeFail = 0, decodeThrow = 0;
            string firstFail = null;
            for (int i = 0; i < 4000; i++)
            {
                var d = new Dictionary<string, string>();
                int nk = rnd.Next(1, 14);
                for (int k = 0; k < nk; k++)
                {
                    string key = keys[rnd.Next(keys.Length)];
                    int r = rnd.Next(4);
                    d[key] = r == 0 ? junk() : r == 1 ? pools[rnd.Next(pools.Count)] : r == 2 ? "#" + rnd.Next(0x1000000).ToString("X6") : "#" + junk();
                }
                if (rnd.Next(2) == 0) d["col"] = "#" + rnd.Next(0x1000000).ToString("X6");
                if (rnd.Next(2) == 0) d["s"] = Mochi.Species[rnd.Next(Mochi.Species.Length)];
                // 날것 그대로 압축해서 코드로 (Encode 를 거치지 않음 = 악의적인 코드 흉내)
                var q = string.Join("&", d.Select(kv => kv.Key + "=" + EscapeLoose(kv.Value)));
                byte[] raw = Encoding.UTF8.GetBytes(q);
                string code;
                using (var ms = new MemoryStream())
                {
                    using (var z = new DeflateStream(ms, CompressionMode.Compress, true)) z.Write(raw, 0, raw.Length);
                    code = "PKB1-" + Convert.ToBase64String(ms.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
                }
                Dictionary<string, string> got;
                try { got = FriendCode.Decode(code); } catch { decodeThrow++; continue; }
                if (got == null) continue;
                accepted++;
                try { FriendCode.Encode(got); } catch { encodeFail++; }
                foreach (var g in Catalog.Gestures)
                {
                    try
                    {
                        var doc = new XmlDocument();
                        doc.LoadXml(Mochi.Render(got, g.Id, "u"));
                        var art = new Art();
                        new SvgBuilder(art, doc.DocumentElement).Build();
                    }
                    catch (Exception ex) { renderFail++; if (firstFail == null) firstFail = ex.GetType().Name + ": " + ex.Message + " / " + FriendCode.ToQuery(got); }
                }
            }
            sb.AppendLine("무작위 친구 정의 4000개 → 받아들임 " + accepted + " / 해독 예외 " + decodeThrow + " / 다시 코드 만들기 실패 " + encodeFail + " / 그림 실패 " + renderFail);
            if (firstFail != null) sb.AppendLine("첫 실패: " + firstFail);
            File.WriteAllText(outFile, sb.ToString(), new UTF8Encoding(false));
        }

        static string EscapeLoose(string v)
        {
            var sb = new StringBuilder();
            foreach (byte b in Encoding.UTF8.GetBytes(v))
                if ((b >= 'A' && b <= 'Z') || (b >= 'a' && b <= 'z') || (b >= '0' && b <= '9')) sb.Append((char)b); else sb.Append('%').Append(b.ToString("X2"));
            return sb.ToString();
        }

        // 확인용: 친구끼리 마주 보고 하는 제스처 (오른쪽 친구는 좌우 뒤집음)
        public static void MakePairSheet(string png)
        {
            string[] gs = { "highfive", "wave", "cheer", "bow", "look" };
            var grid = new UniformGrid { Columns = gs.Length };
            foreach (var g in gs)
            {
                var cell = new StackPanel { Orientation = Orientation.Horizontal, Background = new SolidColorBrush(Color.FromRgb(0xFD, 0xF7, 0xF1)) };
                for (int i = 0; i < 2; i++)
                {
                    var f = Catalog.Friends[i == 0 ? 0 : 30];
                    var root = Art.Load(f, g).Root;
                    if (i == 1) root.RenderTransform = new ScaleTransform(-1, 1, 80, 0);
                    cell.Children.Add(new Viewbox { Width = 110, Height = 110, Child = root });
                }
                grid.Children.Add(cell);
            }
            SavePng(grid, 220 * gs.Length, 110, png);
        }

        public static void MakeGestureSheet(string png)
        {
            var grid = new UniformGrid { Columns = 9 };
            foreach (var g in Catalog.Gestures) grid.Children.Add(Cell(Catalog.Friends[0], g.Id, g.Name));
            SavePng(grid, 120 * 9, 136 * 2, png);
        }
    }
}
