// 새 버전 확인과 업데이트 (GitHub Releases)
// - 켜고 20초 뒤(인터넷이 아직 안 붙어 실패하면 10분 뒤 다시, 최대 3번), 그리고 하루에 한 번 "최신 버전이 몇이야?"만 물어본다 (개인 정보는 보내지 않음)
// - 새 버전이 있으면 먼저 묻고, 받은 파일은 함께 올린 SHA-256 지문과 같을 때만 바꿔 끼운다
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace PeekabooFriends
{
    static class Updater
    {
        public const string Repo = "man-doo/peekaboo-friends";
        const string AssetName = "PeekabooFriends.exe";
        public static string ReleasesPage { get { return "https://github.com/" + Repo + "/releases/latest"; } }

        static Settings cfg;
        static DispatcherTimer timer;
        static bool busy;
        static int failures;                 // 연달아 자동 확인에 실패한 횟수
        public const int MaxRetries = 3;
        public const double FirstDelay = 20; // 초
        public const double RetryDelay = 600; // 초 (10분)

        class Release { public string Tag, Page, ExeUrl, ShaUrl, Notes; public Version Ver; }

        // 시험용 (PEEKABOO_DEV=1 일 때만):
        //   PEEKABOO_UPDATE_API     최신 버전 정보를 받을 주소 (가짜 서버, 또는 GitHub 의 특정 태그 /releases/tags/v1.1)
        //   PEEKABOO_UPDATE_DELAY   첫 확인까지 기다릴 초 (기본 20)
        //   PEEKABOO_UPDATE_RETRY   자동 확인에 실패했을 때 다시 하기까지 기다릴 초 (기본 600)
        //   PEEKABOO_UPDATE_AUTO=1  묻지 않고 바로 업데이트, 안내 창 대신 기록(PEEKABOO_LOG)만
        //   PEEKABOO_FAKE_VERSION   지금 버전을 이 숫자로 여김 (업데이트한 뒤 켜진 새 버전에는 적용 안 함)
        public static Version Current
        {
            get
            {
                string fake = Dev.Get("PEEKABOO_FAKE_VERSION");
                Version v;
                if (fake != null && !Program.AfterUpdate && Version.TryParse(fake, out v)) return v;
                return new Version(Program.Version);
            }
        }
        static bool Auto { get { return Dev.Get("PEEKABOO_UPDATE_AUTO") == "1"; } }

        public static void Start(Settings settings)
        {
            cfg = settings;
            CleanupLeftovers();
            timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Seconds("PEEKABOO_UPDATE_DELAY", FirstDelay)) };
            timer.Tick += delegate
            {
                timer.Interval = TimeSpan.FromHours(24);
                if (cfg.AutoUpdate) Check(false);
            };
            timer.Start();
        }

        static double Seconds(string name, double fallback)
        {
            double v;
            if (!double.TryParse(Dev.Get(name) ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) || v < 1) v = fallback;
            return v;
        }

        // 자동 확인에 실패하면(부팅 직후라 인터넷이 아직 안 붙었거나 잠깐 끊김) 10분 뒤 다시.
        // 3번까지만 다시 하고, 그래도 안 되면 원래대로 하루 뒤 (GitHub 확인 한도를 아끼려고)
        static void Failed()
        {
            failures++;
            if (timer == null) return;
            if (failures <= MaxRetries)
            {
                timer.Interval = TimeSpan.FromSeconds(Seconds("PEEKABOO_UPDATE_RETRY", RetryDelay));
                Dev.Log("update-retry " + failures);
            }
            else
            {
                failures = 0;
                timer.Interval = TimeSpan.FromHours(24);
                Dev.Log("update-retry-giveup");
            }
        }

        // 지난 업데이트에서 남은 옛 파일 정리 (바꿔 끼운 직후에는 아직 쓰는 중일 수 있어 조금 뒤 한 번 더)
        static void CleanupLeftovers()
        {
            string exe = Assembly.GetExecutingAssembly().Location;
            Action clean = () =>
            {
                foreach (var f in new[] { exe + ".old", exe + ".new" })
                    try { if (File.Exists(f)) File.Delete(f); } catch { }
            };
            clean();
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            t.Tick += delegate { t.Stop(); clean(); };
            t.Start();
        }

        static WebClient Client()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var wc = new WebClient { Encoding = Encoding.UTF8 };
            wc.Headers[HttpRequestHeader.UserAgent] = "PeekabooFriends/" + Program.Version;
            return wc;
        }

        static async Task<Release> FetchLatest()
        {
            string json;
            using (var wc = Client())
            {
                wc.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
                string api = "https://api.github.com/repos/" + Repo + "/releases/latest";
                if (Dev.Get("PEEKABOO_UPDATE_API") != null) api = Dev.Get("PEEKABOO_UPDATE_API"); // 확인용
                try { json = await wc.DownloadStringTaskAsync(api); }
                catch (WebException ex)
                {
                    var resp = ex.Response as HttpWebResponse;
                    if (resp != null && resp.StatusCode == HttpStatusCode.NotFound) return null; // 아직 배포한 버전이 없음
                    throw;
                }
            }
            var o = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
            var r = new Release();
            r.Tag = o.ContainsKey("tag_name") ? Convert.ToString(o["tag_name"]) : "";
            r.Page = o.ContainsKey("html_url") ? Convert.ToString(o["html_url"]) : ReleasesPage;
            r.Notes = o.ContainsKey("body") ? Convert.ToString(o["body"]) : "";
            var m = Regex.Match(r.Tag ?? "", @"(\d+)\.(\d+)(?:\.(\d+))?");
            if (!m.Success) return null;
            r.Ver = new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0);
            var assets = o.ContainsKey("assets") ? o["assets"] as System.Collections.ArrayList : null;
            if (assets != null)
                foreach (var a in assets.OfType<Dictionary<string, object>>())
                {
                    string name = Convert.ToString(a["name"]), url = Convert.ToString(a["browser_download_url"]);
                    if (name == AssetName) r.ExeUrl = url;
                    if (name == AssetName + ".sha256") r.ShaUrl = url;
                }
            return r;
        }

        // 도움말의 "업데이트 확인"에서 부름
        public static void CheckNow() { Check(true); }

        static async void Check(bool manual)
        {
            if (busy) return;
            // 고르기 창이 열려 있거나 다시 고르는 중이면 이번엔 건너뜀 (한 시간 뒤 다시)
            if (!manual && (Picker.Busy || Party.Restarting || Party.Figures.Count == 0)) { if (timer != null) timer.Interval = TimeSpan.FromHours(1); return; }
            busy = true;
            try
            {
                Release rel = null;
                try { rel = await FetchLatest(); }
                catch (Exception ex) { Dev.Log("update-check-failed " + ex.Message); if (manual) Info("업데이트를 확인하지 못했어요.\n인터넷 연결을 확인한 뒤 다시 해 주세요."); else Failed(); return; }
                if (!manual) failures = 0;
                var cur = Current;
                Dev.Log("update-check current=" + cur + " latest=" + (rel == null ? "-" : rel.Tag));
                if (rel == null || rel.Ver <= new Version(cur.Major, cur.Minor, Math.Max(0, cur.Build)))
                {
                    if (manual) Info("지금 쓰는 v" + Program.Version + " 이 가장 최신 버전이에요.");
                    return;
                }
                if (!manual && cfg != null && cfg.SkipVersion == rel.Tag) return;
                string choice = Ask(rel);
                if (choice == "skip" && cfg != null) { cfg.SkipVersion = rel.Tag; cfg.Save(); return; }
                if (choice != "update") return;
                try { await Apply(rel); }
                catch { Info("업데이트 중에 문제가 생겨서 멈췄어요. 지금 버전은 그대로 쓸 수 있어요."); }
            }
            finally { busy = false; }
        }

        static bool CanWrite(string dir)
        {
            try
            {
                string probe = Path.Combine(dir, ".peekaboo-write-test");
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch { return false; }
        }

        static async Task Apply(Release rel)
        {
            string exe = Assembly.GetExecutingAssembly().Location;
            if (rel.ExeUrl == null || rel.ShaUrl == null || !CanWrite(Path.GetDirectoryName(exe)))
            {
                // 자동으로 바꿀 수 없는 경우(파일이 없거나 쓰기 금지 폴더): 내려받는 페이지를 연다
                Info("이 위치에서는 자동으로 바꿀 수 없어서, 내려받는 페이지를 열게요.\n새 파일로 바꿔 끼우면 친구와 설정은 그대로예요.");
                try { Process.Start(rel.Page ?? ReleasesPage); } catch { }
                return;
            }
            byte[] data;
            string shaText;
            try
            {
                using (var wc = Client()) data = await wc.DownloadDataTaskAsync(rel.ExeUrl);
                using (var wc = Client()) shaText = await wc.DownloadStringTaskAsync(rel.ShaUrl);
            }
            catch { Info("새 버전을 내려받지 못했어요. 잠시 뒤에 다시 해 주세요."); return; }

            // 받은 파일이 올린 파일과 똑같은지 지문으로 확인
            var m = Regex.Match(shaText ?? "", "[0-9a-fA-F]{64}");
            string actual;
            using (var sha = SHA256.Create()) actual = string.Concat(sha.ComputeHash(data).Select(b => b.ToString("x2")));
            if (!m.Success || !string.Equals(m.Value, actual, StringComparison.OrdinalIgnoreCase) || data.Length < 1024 || data[0] != 'M' || data[1] != 'Z')
            {
                Info("내려받은 파일이 올바르지 않아서 업데이트를 멈췄어요. 지금 버전은 그대로 쓸 수 있어요.");
                return;
            }

            string fresh = exe + ".new", old = exe + ".old";
            try
            {
                File.WriteAllBytes(fresh, data);
                if (File.Exists(old)) File.Delete(old);
                File.Move(exe, old);       // 실행 중인 파일은 덮어쓸 수 없지만 이름은 바꿀 수 있다
                File.Move(fresh, exe);
                Dev.Log("update-swapped " + rel.Tag);
            }
            catch
            {
                try { if (!File.Exists(exe) && File.Exists(old)) File.Move(old, exe); } catch { }
                try { if (File.Exists(fresh)) File.Delete(fresh); } catch { }
                Info("파일을 바꾸지 못했어요. 지금 버전은 그대로 쓸 수 있어요.");
                return;
            }

            // 새 버전으로 다시 켜기 (친구·설정은 사용자 폴더에 있어서 그대로)
            Party.Exiting = true;
            Party.Save();
            Tray.Stop();
            try { Process.Start(exe, "--after-update"); } catch { }
            Application.Current.Shutdown();
        }

        static void Info(string text)
        {
            if (Dev.LogPath != null) { Dev.Log("info " + text.Replace("\n", " ")); return; } // 시험 중에는 창 대신 기록
            MessageBox.Show(text, Program.AppName, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // "새 버전이 있어요" 창: 지금 업데이트 / 나중에 / 이 버전 건너뛰기
        static string Ask(Release rel)
        {
            if (Auto) { Dev.Log("update-ask " + rel.Tag + " → update"); return "update"; }
            string result = "later";
            var ink = new SolidColorBrush(Color.FromRgb(0x2E, 0x2A, 0x33));
            var sp = new StackPanel { Margin = new Thickness(24, 20, 24, 18) };
            sp.Children.Add(new TextBlock { Text = "새 버전이 나왔어요!", FontFamily = Look.Cute, FontSize = 21, Foreground = ink });
            sp.Children.Add(new TextBlock { Text = "v" + Program.Version + "  →  " + rel.Tag, FontFamily = Look.Soft, FontSize = 13.5, Foreground = new SolidColorBrush(Color.FromRgb(0x6A, 0x63, 0x72)), Margin = new Thickness(0, 6, 0, 10) });
            string notes = (rel.Notes ?? "").Trim();
            if (notes.Length > 600) notes = notes.Substring(0, 600) + " …";
            if (notes.Length > 0)
                sp.Children.Add(new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(0xF8, 0xF6, 0xF4)), CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 0, 0, 12),
                    Child = new TextBlock { Text = notes, FontFamily = Look.Soft, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Foreground = ink, MaxHeight = 220 }
                });
            sp.Children.Add(new TextBlock { Text = "업데이트해도 친구와 설정은 그대로예요.", FontFamily = Look.Soft, FontSize = 12.5, Foreground = new SolidColorBrush(Color.FromRgb(0x6A, 0x63, 0x72)), Margin = new Thickness(0, 0, 0, 14) });
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var win = new Window
            {
                Title = Program.AppName + " 업데이트", Width = 420, SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize, Topmost = true, Background = Brushes.White, Content = sp
            };
            var ic = Tools.WindowIcon(); if (ic != null) win.Icon = ic;
            Func<string, string, bool, Button> btn = (text, value, primary) =>
            {
                var b = new Button
                {
                    Content = text, FontFamily = Look.Cute, FontSize = 14, Padding = new Thickness(14, 7, 14, 7), Margin = new Thickness(8, 0, 0, 0),
                    Background = primary ? new SolidColorBrush(Color.FromRgb(0xE2, 0x58, 0x6B)) : Brushes.White,
                    Foreground = primary ? Brushes.White : ink, BorderBrush = new SolidColorBrush(Color.FromRgb(0xEC, 0xE6, 0xEA)), IsDefault = primary
                };
                b.Click += delegate { result = value; win.Close(); };
                buttons.Children.Add(b);
                return b;
            };
            btn("이 버전 건너뛰기", "skip", false);
            btn("나중에", "later", false);
            btn("지금 업데이트", "update", true);
            sp.Children.Add(buttons);
            win.ShowDialog();
            return result;
        }
    }
}
