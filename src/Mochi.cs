/* 빼꼼 친구들 — 말랑 찹쌀떡 그림체 엔진 (mochi.js 를 그대로 옮긴 C# 판)
   viewBox 0 0 160 160, 바닥 y=150. 머리와 몸이 하나인 떡 모양 + 몸에 콩 붙은 짧은 손.
   Render(friend, gestureId, uid) → <svg> 문자열. 움직임은 CSS 클래스(bob, blink, wave …)로 준다.
   친구 정의: 키는 JS 객체 키 그대로, 값은 모두 문자열 (JS true → "1", 없는 키 = undefined).
   숫자는 JS 의 Number→String 규칙대로 찍어서 mochi.js 와 글자 하나까지 같은 SVG 를 낸다. */
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace PeekabooFriends
{
internal static class Mochi
{
  // ── 편집 화면용 목록 ──
  public static readonly string[] Species;   // SP 키 (JS 순서)
  public static readonly string[] Hats;      // HATS 키
  public static readonly string[] Necks;     // NECKS 키
  public static readonly string[] Items;     // ITEMS 키
  public static readonly string[] Hairs = { "short", "buns", "pigtails", "curly", "spiky", "white" };   // short = 기본 앞머리(cap)
  public static readonly string[] Suits = { "santa", "elf", "soldier", "robe", "knit", "angel" };

  public static string SpeciesName(string id)
  {
    Dictionary<string, string> sp;
    return id != null && SP.TryGetValue(id, out sp) ? sp["n"] : null;
  }

  // ── 자료형 ──
  sealed class Geo
  {
    public string path;
    public double top, eyeY, eyeDX, mouthY, blushY, blushDX, earX, earY, neckY, neckL, neckR, side;
    public double[] belly;
    public Geo(string path, double top, double eyeY, double eyeDX, double mouthY, double blushY, double blushDX, double earX, double earY, double neckY, double neckL, double neckR, double side, double[] belly)
    {
      this.path = path; this.top = top; this.eyeY = eyeY; this.eyeDX = eyeDX; this.mouthY = mouthY; this.blushY = blushY; this.blushDX = blushDX;
      this.earX = earX; this.earY = earY; this.neckY = neckY; this.neckL = neckL; this.neckR = neckR; this.side = side; this.belly = belly;
    }
  }

  // 친구 정의(또는 SP 항목)를 JS 객체처럼 읽는다: 없는 키 → null(undefined)
  sealed class Fr
  {
    readonly IDictionary<string, string> d;
    readonly bool overX; readonly string xv;
    public Fr(IDictionary<string, string> d) { this.d = d; }
    // Object.assign({ x }, f): f 에 x 키가 없을 때만 x 를 채운다
    public Fr(IDictionary<string, string> d, string x) { this.d = d; if (d == null || !d.ContainsKey("x")) { overX = true; xv = x; } }
    public string this[string k]
    {
      get
      {
        if (overX && k == "x") return xv;
        string v;
        return d != null && k != null && d.TryGetValue(k, out v) ? v : null;
      }
    }
  }

  sealed class Hand
  {
    public string c, e;
    public string paw(double x, double y, double r = 0, double rx = 6.6, double ry = 5.6) { return E(x, y, rx, ry, c, F("stroke=\"{0}\" stroke-width=\"1.6\" {1}", e, rot(r, x, y))); }
    public string nub(double x, double y, double r) { return paw(x, y, r, 7.2, 6); }
  }

  sealed class Pose
  {
    public string eyes, body, mouth, hands, over;
    public bool blush;
  }

  // ── JS 흉내 ──
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static bool T(string s) { return !string.IsNullOrEmpty(s); }          // JS 참/거짓
  static string Or(string a, string b) { return T(a) ? a : b; }         // a || b
  static string Def(string a, string d) { return a ?? d; }              // 기본값 매개변수 (undefined 일 때만)
  static string J(IEnumerable<string> parts) { return string.Concat(parts); }   // .join('')

  // 템플릿 문자열: {0}… 자리에 JS 방식으로 값을 넣는다
  static string F(string fmt, params object[] a)
  {
    var sb = new StringBuilder(fmt.Length + 16 * a.Length);
    for (int i = 0; i < fmt.Length; i++)
    {
      char ch = fmt[i];
      if (ch == '{')
      {
        int j = i + 1, n = 0;
        while (j < fmt.Length && fmt[j] >= '0' && fmt[j] <= '9') { n = n * 10 + (fmt[j] - '0'); j++; }
        if (j > i + 1 && j < fmt.Length && fmt[j] == '}') { sb.Append(Str(a[n])); i = j; continue; }
      }
      sb.Append(ch);
    }
    return sb.ToString();
  }
  static string Str(object o)
  {
    if (o == null) return "undefined";
    var s = o as string;
    if (s != null) return s;
    if (o is double) return Num((double)o);
    if (o is int) return ((int)o).ToString(CI);
    if (o is bool) return (bool)o ? "true" : "false";
    return Convert.ToString(o, CI);
  }

  // Number.prototype.toString(): 가장 짧게 되돌아오는 십진수
  static string Num(double d)
  {
    if (double.IsNaN(d)) return "NaN";
    if (double.IsInfinity(d)) return d > 0 ? "Infinity" : "-Infinity";
    if (d == 0) return "0";
    if (d == Math.Floor(d) && Math.Abs(d) < 1e15) return ((long)d).ToString(CI);
    string e = null;
    for (int p = 1; p <= 17; p++)
    {
      e = d.ToString("E" + (p - 1), CI);
      if (double.Parse(e, NumberStyles.Float, CI) == d) break;
    }
    // e: "-d.dddE+xxx"
    bool neg = e[0] == '-';
    if (neg) e = e.Substring(1);
    int ei = e.IndexOf('E');
    string digits = e.Substring(0, ei).Replace(".", "").TrimEnd('0');
    if (digits.Length == 0) digits = "0";
    int exp = int.Parse(e.Substring(ei + 1), NumberStyles.AllowLeadingSign, CI);
    int k = digits.Length, n = exp + 1;
    string r;
    if (k <= n && n <= 21) r = digits + new string('0', n - k);
    else if (0 < n && n <= 21) r = digits.Substring(0, n) + "." + digits.Substring(n);
    else if (-6 < n && n <= 0) r = "0." + new string('0', -n) + digits;
    else
    {
      int x = n - 1;
      string es = (x < 0 ? "-" : "+") + Math.Abs(x).ToString(CI);
      r = (k == 1 ? digits : digits.Substring(0, 1) + "." + digits.Substring(1)) + "e" + es;
    }
    return neg ? "-" + r : r;
  }

  // Number.prototype.toFixed(fd): double 의 정확한 값을 반올림 (fd ≤ 2)
  static string ToFixed(double x, int fd)
  {
    if (double.IsNaN(x)) return "NaN";
    string s = "";
    if (x < 0) { s = "-"; x = -x; }
    if (x >= 1e15) return s + Num(x);
    long bits = BitConverter.DoubleToInt64Bits(x);
    int ex = (int)((bits >> 52) & 0x7FF);
    long man = bits & 0xFFFFFFFFFFFFFL;
    if (ex == 0) ex = 1; else man |= 1L << 52;
    ex -= 1075;                                   // x = man * 2^ex
    long scale = fd == 0 ? 1 : fd == 1 ? 10 : 100;
    long n;
    if (ex >= 0) n = (man << ex) * scale;         // x < 1e15 이므로 넘치지 않음
    else
    {
      int sh = -ex;
      long v = man * scale;                       // < 2^60
      if (sh > 62) n = 0;
      else n = (v >> sh) + ((v >> (sh - 1)) & 1); // 반올림(같으면 큰 쪽)
    }
    string ds = n.ToString(CI);
    if (fd == 0) return s + ds;
    if (ds.Length <= fd) ds = new string('0', fd + 1 - ds.Length) + ds;
    return s + ds.Substring(0, ds.Length - fd) + "." + ds.Substring(ds.Length - fd);
  }

  // Math.round: 가장 가까운 정수, 같으면 +∞ 쪽
  static double JsRound(double v)
  {
    if (double.IsNaN(v) || double.IsInfinity(v)) return v;
    double f = Math.Floor(v);
    return v - f >= 0.5 ? f + 1 : f;
  }

  // parseInt(s, 16)
  static double ParseHex(string s)
  {
    int i = 0;
    while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
    double sign = 1;
    if (i < s.Length && (s[i] == '+' || s[i] == '-')) { if (s[i] == '-') sign = -1; i++; }
    if (i + 1 < s.Length && s[i] == '0' && (s[i + 1] == 'x' || s[i + 1] == 'X')) i += 2;
    double v = 0; int start = i;
    for (; i < s.Length; i++)
    {
      int h = s[i] >= '0' && s[i] <= '9' ? s[i] - '0' : s[i] >= 'a' && s[i] <= 'f' ? s[i] - 'a' + 10 : s[i] >= 'A' && s[i] <= 'F' ? s[i] - 'A' + 10 : -1;
      if (h < 0) break;
      v = v * 16 + h;
    }
    return i == start ? double.NaN : sign * v;
  }
  static string Substr(string s, int i, int len) { return i >= s.Length ? "" : s.Substring(i, Math.Min(len, s.Length - i)); }
  // (n).toString(16).padStart(2, '0')
  static string Hex2(double v)
  {
    string h;
    if (double.IsNaN(v)) h = "NaN";
    else if (v < 0) h = "-" + Convert.ToString((long)(-v), 16);
    else h = Convert.ToString((long)v, 16);
    return h.Length < 2 ? h.PadLeft(2, '0') : h;
  }

  // ── 색 ──
  static double[] hx(string c)
  {
    if (c == null) return new[] { double.NaN, double.NaN, double.NaN };   // JS 는 여기서 오류가 나지만 그리기는 계속한다
    return new[] { ParseHex(Substr(c, 1, 2)), ParseHex(Substr(c, 3, 2)), ParseHex(Substr(c, 5, 2)) };
  }
  static string mix(string a, string b, double t)
  {
    double[] x = hx(a), y = hx(b);
    var sb = new StringBuilder("#");
    for (int i = 0; i < 3; i++) sb.Append(Hex2(JsRound(x[i] + (y[i] - x[i]) * t)));
    return sb.ToString();
  }
  static string lt(string c, double t) { return mix(c, "#ffffff", t); }
  static string dk(string c, double t) { return mix(c, "#000000", t); }
  static double lum(string c) { var v = hx(c); return (0.299 * v[0] + 0.587 * v[1] + 0.114 * v[2]) / 255; }
  static bool isWhite(string c) { return lum(c) > .93; }
  const string EYE = "#3A2E2A", PINK = "#FFB3C1", RED = "#F26B6B", GOLD = "#FFCF5C", BLUE = "#7FB2F0", GREEN = "#5DBE7E";

  // ── 도형 ──
  static string el(string t, string a) { return F("<{0} {1}/>", t, a); }
  static string P(string d, string f, string x = "") { return el("path", F("d=\"{0}\" fill=\"{1}\" {2}", d, f, x)); }
  static string E(double cx, double cy, double rx, double ry, string f, string x = "") { return el("ellipse", F("cx=\"{0}\" cy=\"{1}\" rx=\"{2}\" ry=\"{3}\" fill=\"{4}\" {5}", cx, cy, rx, ry, f, x)); }
  static string C(double cx, double cy, double r, string f, string x = "") { return el("circle", F("cx=\"{0}\" cy=\"{1}\" r=\"{2}\" fill=\"{3}\" {4}", cx, cy, r, f, x)); }
  static string C(string cx, string cy, double r, string f, string x = "") { return el("circle", F("cx=\"{0}\" cy=\"{1}\" r=\"{2}\" fill=\"{3}\" {4}", cx, cy, r, f, x)); }   // toFixed 문자열 좌표
  static string R(double x0, double y, double w, double h, double rx, string f, string x = "") { return el("rect", F("x=\"{0}\" y=\"{1}\" width=\"{2}\" height=\"{3}\" rx=\"{4}\" fill=\"{5}\" {6}", x0, y, w, h, rx, f, x)); }
  static string L(string d, string c, double w, string x = "") { return el("path", F("d=\"{0}\" fill=\"none\" stroke=\"{1}\" stroke-width=\"{2}\" stroke-linecap=\"round\" stroke-linejoin=\"round\" {3}", d, c, w, x)); }
  static string G(string cls, double ox, double oy, string inner) { return F("<g class=\"{0}\" style=\"transform-origin:{1}px {2}px\">{3}</g>", cls, ox, oy, inner); }
  static string MIR(string s) { return F("<g transform=\"matrix(-1 0 0 1 160 0)\">{0}</g>", s); }
  static string pair(string s) { return s + MIR(s); }
  static string rot(double deg, double x, double y) { return F("transform=\"rotate({0} {1} {2})\"", deg, x, y); }

  // ── 몸 모양 ──
  static readonly Dictionary<string, Geo> GEO = new Dictionary<string, Geo> {
    { "round", new Geo("M 28,130 C 24,96 44,58 80,58 C 116,58 136,96 132,130 C 130,148 30,148 28,130 Z", 58, 100, 14, 107, 107, 26, 48, 72, 118, 30, 130, 30, new double[] { 80, 124, 22, 14 }) },
    { "flat", new Geo("M 18,132 C 16,106 42,80 80,80 C 118,80 144,106 142,132 C 140,148 20,148 18,132 Z", 80, 110, 16, 117, 117, 31, 42, 92, 124, 20, 140, 20, new double[] { 80, 130, 28, 11 }) },
    { "box", new Geo("M 34,140 L 34,84 Q 34,76 42,76 L 118,76 Q 126,76 126,84 L 126,140 Q 126,146 120,146 L 40,146 Q 34,146 34,140 Z", 76, 104, 14, 111, 111, 26, 50, 86, 122, 34, 126, 34, null) },
    { "ball", new Geo("M 80,62 C 106,62 126,82 126,108 C 126,134 106,148 80,148 C 54,148 34,134 34,108 C 34,82 54,62 80,62 Z", 62, 102, 14, 109, 109, 26, 50, 74, 120, 36, 124, 34, null) },
    { "bell", new Geo("M 80,64 C 104,64 112,86 114,112 C 116,128 124,134 130,140 Q 132,146 124,146 L 36,146 Q 28,146 30,140 C 36,134 44,128 46,112 C 48,86 56,64 80,64 Z", 64, 102, 13, 109, 109, 24, 52, 76, 120, 44, 116, 38, null) },
    { "tree", new Geo("M 80,40 C 92,56 116,92 130,128 C 134,140 130,146 120,146 L 40,146 C 30,146 26,140 30,128 C 44,92 68,56 80,40 Z", 44, 108, 14, 115, 115, 26, 56, 70, 124, 34, 126, 32, null) },
    { "mug", new Geo("M 38,140 L 38,80 Q 38,74 44,74 L 116,74 Q 122,74 122,80 L 122,140 Q 122,146 116,146 L 44,146 Q 38,146 38,140 Z", 74, 106, 14, 113, 113, 26, 52, 84, 124, 38, 122, 38, null) },
    { "candle", new Geo("M 50,140 L 50,82 Q 50,72 60,72 L 100,72 Q 110,72 110,82 L 110,140 Q 110,146 104,146 L 56,146 Q 50,146 50,140 Z", 72, 104, 12, 111, 111, 21, 58, 80, 124, 50, 110, 50, null) },
    { "star", new Geo(StarPath(), 46, 100, 12, 107, 107, 23, 56, 70, 120, 50, 110, 36, null) },
  };
  // 별 모양(모서리 둥글게)
  static string StarPath()
  {
    string d = "";
    for (int i = 0; i < 10; i++)
    {
      double t = -Math.PI / 2 + i * Math.PI / 5, r = i % 2 != 0 ? 30 : 64;
      d += (i != 0 ? " L " : "M ") + ToFixed(80 + Math.Cos(t) * r, 1) + "," + ToFixed(104 + Math.Sin(t) * r, 1);
    }
    return d + " Z";
  }

  // ── 귀 (왼쪽 기준, 오른쪽은 거울) ──
  static readonly Dictionary<string, Func<Geo, string, string, string>> EARS = new Dictionary<string, Func<Geo, string, string, string>> {
    { "cat", (g, c, i) => pair(P(F("M {0},{1} Q {2},{3} {4},{5} Q {6},{7} {8},{9} L {10},{11} Z", g.earX - 14, g.earY + 10, g.earX - 15, g.earY - 20, g.earX - 5, g.earY - 27, g.earX + 1, g.earY - 30, g.earX + 7, g.earY - 23, g.earX + 18, g.earY + 2), c) + P(F("M {0},{1} Q {2},{3} {4},{5} L {6},{7} Z", g.earX - 7, g.earY, g.earX - 8, g.earY - 15, g.earX - 3, g.earY - 19, g.earX + 7, g.earY - 6), i)) },
    { "big", (g, c, i) => pair(P(F("M {0},{1} Q {2},{3} {4},{5} Q {6},{7} {8},{9} L {10},{11} Z", g.earX - 18, g.earY + 12, g.earX - 22, g.earY - 26, g.earX - 8, g.earY - 34, g.earX, g.earY - 37, g.earX + 6, g.earY - 28, g.earX + 20, g.earY), c) + P(F("M {0},{1} Q {2},{3} {4},{5} L {6},{7} Z", g.earX - 10, g.earY + 2, g.earX - 13, g.earY - 20, g.earX - 6, g.earY - 25, g.earX + 8, g.earY - 6), i)) },
    { "small", (g, c, i) => pair(P(F("M {0},{1} Q {2},{3} {4},{5} Q {6},{7} {8},{9} L {10},{11} Z", g.earX - 6, g.earY + 8, g.earX - 8, g.earY - 12, g.earX, g.earY - 17, g.earX + 5, g.earY - 19, g.earX + 9, g.earY - 13, g.earX + 18, g.earY + 2), c) + P(F("M {0},{1} Q {2},{3} {4},{5} L {6},{7} Z", g.earX, g.earY + 2, g.earX - 1, g.earY - 8, g.earX + 2, g.earY - 11, g.earX + 10, g.earY - 2), i)) },
    { "round", (g, c, i) => pair(C(g.earX, g.earY - 6, 12.5, c) + C(g.earX, g.earY - 6, 6.5, i)) },
    { "roundS", (g, c, i) => pair(C(g.earX + 4, g.earY - 4, 9, c) + C(g.earX + 4, g.earY - 4, 4.6, i)) },
    { "mouse", (g, c, i) => pair(C(g.earX - 4, g.earY - 8, 17, c) + C(g.earX - 4, g.earY - 8, 10, i)) },
    { "koala", (g, c, i) => pair(C(g.earX - 8, g.earY - 2, 16, c) + C(g.earX - 7, g.earY - 1, 9.5, "#F4F1F4")) },
    { "long", (g, c, i) => pair(E(g.earX + 10, g.earY - 26, 9.5, 25, c, rot(-8, g.earX + 10, g.earY - 26)) + E(g.earX + 10, g.earY - 24, 4.5, 17, i, rot(-8, g.earX + 10, g.earY - 24))) },
    { "longS", (g, c, i) => pair(E(g.earX + 6, g.earY - 16, 7, 15, c, rot(-14, g.earX + 6, g.earY - 16)) + E(g.earX + 6, g.earY - 15, 3.2, 9, i, rot(-14, g.earX + 6, g.earY - 15))) },
    { "deer", (g, c, i) => pair(E(g.earX - 6, g.earY + 6, 11, 5.5, c, rot(-25, g.earX - 6, g.earY + 6)) + E(g.earX - 6, g.earY + 6, 6, 2.6, i, rot(-25, g.earX - 6, g.earY + 6))) },
    { "pig", (g, c, i) => pair(P(F("M {0},{1} Q {2},{3} {4},{5} Q {6},{7} {8},{9} Z", g.earX - 4, g.earY + 6, g.earX - 10, g.earY - 14, g.earX + 4, g.earY - 16, g.earX + 14, g.earY - 8, g.earX + 16, g.earY + 2), c) + P(F("M {0},{1} Q {2},{3} {4},{5} Q {6},{7} {8},{9} Z", g.earX, g.earY + 2, g.earX - 3, g.earY - 9, g.earX + 5, g.earY - 10, g.earX + 10, g.earY - 5, g.earX + 11, g.earY + 1), i)) },
    { "side", (g, c, i) => pair(E(g.earX - 14, g.earY + 16, 12, 6, c, rot(-18, g.earX - 14, g.earY + 16)) + E(g.earX - 14, g.earY + 16, 6.5, 3, i, rot(-18, g.earX - 14, g.earY + 16))) },
    { "owl", (g, c, i) => pair(P(F("M {0},{1} L {2},{3} L {4},{5} Z", g.earX, g.earY + 4, g.earX - 2, g.earY - 16, g.earX + 14, g.earY - 2), c)) },
    { "monkey", (g, c, i) => pair(C(g.side - 2, g.eyeY - 2, 10, c) + C(g.side - 2, g.eyeY - 2, 5.5, i)) },
    { "none", (g, c, i) => "" },
  };
  // 앞으로 늘어진 귀 (몸 위에 그림)
  static readonly Dictionary<string, Func<Geo, string, string, string>> FRONT_EARS = new Dictionary<string, Func<Geo, string, string, string>> {
    { "floppy", (g, c, i) => pair(G("flop", g.earX, g.earY, E(g.earX - 10, g.earY + 18, 10, 19, c, rot(14, g.earX - 10, g.earY + 18)))) },
    { "lop", (g, c, i) => pair(E(g.earX - 12, g.earY + 20, 9.5, 22, c, rot(10, g.earX - 12, g.earY + 20)) + E(g.earX - 12, g.earY + 22, 4.5, 15, i, rot(10, g.earX - 12, g.earY + 22))) },
    { "sheep", (g, c, i) => pair(E(g.earX - 14, g.earY + 22, 11, 5.5, c, rot(20, g.earX - 14, g.earY + 22)) + E(g.earX - 14, g.earY + 22, 6, 2.6, i, rot(20, g.earX - 14, g.earY + 22))) },
  };

  // ── 꼬리 (몸 뒤, 오른쪽에 살짝 보임) ──
  static readonly Dictionary<string, Func<string, string, string, string>> TAILS = new Dictionary<string, Func<string, string, string, string>> {
    { "cat", (c, l, x) => G("tail", 128, 132, L("M 126,134 C 144,136 152,124 148,112 C 146,106 150,102 154,104", c, 7)) },
    { "fox", (c, l, x) => G("tail", 124, 136, P("M 120,140 C 146,148 162,132 156,110 C 154,102 146,98 140,102 C 146,116 140,130 122,130 Z", c) + P("M 156,110 C 154,102 146,98 140,102 C 143,106 146,110 147,115 C 151,117 154,115 156,110 Z", l)) },
    { "squirrel", (c, l, x) => G("tail", 122, 136, P("M 118,140 C 150,150 168,118 158,90 C 152,74 132,74 130,86 C 142,86 148,98 144,112 C 140,126 128,130 118,130 Z", c) + L("M 136,88 C 146,92 150,106 144,118", l, 2.4, "opacity=\".7\"")) },
    { "wag", (c, l, x) => G("wag", 126, 128, L("M 126,128 Q 142,120 140,106", c, 7)) },
    { "curl", (c, l, x) => L("M 124,128 C 142,130 148,114 138,110 C 131,107 127,116 134,119", c, 7) },
    { "pig", (c, l, x) => L("M 128,128 C 136,128 139,122 135,119 C 131,116 129,122 133,123 C 137,124 141,120 140,116", dk(c, .12), 2.6) },
    { "lion", (c, l, x) => G("tail", 126, 134, L("M 126,134 C 144,138 152,128 150,116", c, 3.4) + C(150, 112, 6, x)) },
    { "dragon", (c, l, x) => G("tail", 122, 138, P("M 118,142 C 138,150 156,142 160,126 L 168,122 L 160,116 L 156,126 C 150,136 136,136 122,132 Z", c)) },
    { "mouse", (c, l, x) => G("tail", 126, 138, L("M 126,138 C 150,144 158,128 150,118", "#F4A7B5", 2.6)) },
    { "pom", (c, l, x) => C(130, 136, 7.5, Or(l, "#FFFFFF")) },
    { "none", (c, l, x) => "" },
  };


  // ── 얼굴 ──
  static string eyes(Geo g, string kind, bool dark)
  {
    double xl = 80 - g.eyeDX, xr = 80 + g.eyeDX, y = g.eyeY;
    Func<double, string> bas = x => dark ? E(x, y, 5.6, 6.4, "#FFFFFF") : "";
    Func<double, string> dot = x => bas(x) + E(x, y, 3.4, 4.3, EYE) + C(x + 1.2, y - 1.5, 1.15, "#fff");
    string lineC = dark ? "#FFFFFF" : EYE;
    Func<double, string> happy = x => L(F("M {0},{1} Q {2},{3} {4},{5}", x - 4, y + 1, x, y - 4, x + 4, y + 1), lineC, 2.4);
    Func<double, string> closed = x => L(F("M {0},{1} Q {2},{3} {4},{5}", x - 4, y + 1, x, y + 4, x + 4, y + 1), lineC, 2.2);
    if (kind == "happy") return happy(xl) + happy(xr);
    if (kind == "closed") return closed(xl) + closed(xr);
    if (kind == "wink") return happy(xl) + F("<g class=\"blink\">{0}</g>", dot(xr));
    if (kind == "look") return F("<g class=\"look\"><g class=\"blink\">{0}{1}</g></g>", dot(xl), dot(xr));
    return F("<g class=\"blink\">{0}{1}</g>", dot(xl), dot(xr));
  }
  static string blush(Geo g, bool big) { return E(80 - g.blushDX, g.blushY, big ? 9 : 7, big ? 5.4 : 4.3, PINK, "opacity=\".75\"") + E(80 + g.blushDX, g.blushY, big ? 9 : 7, big ? 5.4 : 4.3, PINK, "opacity=\".75\""); }
  static string mouthW(Geo g, string c = EYE) { return L(F("M 75,{0} Q 77.5,{1} 80,{2} Q 82.5,{3} 85,{4}", g.mouthY, g.mouthY + 3, g.mouthY, g.mouthY + 3, g.mouthY), c, 1.7); }
  static string mouthSmile(Geo g, string c = EYE) { return L(F("M 77,{0} Q 80,{1} 83,{2}", g.mouthY + 1.5, g.mouthY + 4, g.mouthY + 1.5), c, 1.5); }
  static string mouthOpen(Geo g) { return P(F("M 75,{0} Q 80,{1} 85,{2} Z", g.mouthY, g.mouthY + 8, g.mouthY), "#B8424F") + E(80, g.mouthY + 3.6, 2.4, 1.6, "#FF8FA3"); }
  static string mouthO(Geo g) { return E(80, g.mouthY + 2, 2.6, 3.2, "#B8424F"); }


  static readonly Dictionary<string, Func<Geo, Fr, string>> NOSES = new Dictionary<string, Func<Geo, Fr, string>> {
    { "cat", (g, f) => P(F("M 77.5,{0} L 82.5,{1} L 80,{2} Z", g.mouthY - 4, g.mouthY - 4, g.mouthY - 1.5), "#F58C9E") },
    { "muzzle", (g, f) => E(80, g.mouthY, 9.5, 6.5, Or(f["muz"], lt(f["col"], .45))) + E(80, g.mouthY - 3, 3, 2.2, EYE) },
    { "dog", (g, f) => E(80, g.mouthY - 3, 3.2, 2.3, EYE) },
    { "red", (g, f) => C(80, g.mouthY - 1, 4.8, "#F2545F") + C(78.6, g.mouthY - 2.5, 1.3, "#fff") },
    { "pig", (g, f) => E(80, g.mouthY, 8, 5.5, dk(f["col"], .08)) + E(77, g.mouthY, 1.4, 2, dk(f["col"], .4)) + E(83, g.mouthY, 1.4, 2, dk(f["col"], .4)) },
    { "tiny", (g, f) => E(80, g.mouthY - 2.5, 2.2, 1.6, "#F58C9E") },
    { "beak", (g, f) => P(F("M 76,{0} L 84,{1} L 80,{2} Z", g.mouthY - 3, g.mouthY - 3, g.mouthY + 1.5), "#FFB54A") },
    { "bill", (g, f) => E(80, g.mouthY - 1, 8, 4, "#FFB54A") },
    { "puffin", (g, f) => P(F("M 75,{0} L 85,{1} L 80,{2} Z", g.mouthY - 4, g.mouthY - 4, g.mouthY + 4), "#FF7A3D") + L(F("M 76,{0} L 84,{1}", g.mouthY - 2, g.mouthY - 2), "#E8EDF3", 1.6) },
    { "koala", (g, f) => E(80, g.mouthY - 2, 5, 6, "#4A4A56") },
    { "carrot", (g, f) => P(F("M 80,{0} L 92,{1} L 80,{2} Z", g.mouthY - 4, g.mouthY - 1.5, g.mouthY + 1), "#FF9E4A") },
    { "capy", (g, f) => E(80, g.mouthY - 1, 11, 7, "#B58A62") + E(76.5, g.mouthY - 2, 1.4, 2, "#5A3A26") + E(83.5, g.mouthY - 2, 1.4, 2, "#5A3A26") },
    { "horse", (g, f) => E(80, g.mouthY + 1, 11, 7, lt(f["col"], .3)) + E(76, g.mouthY, 1.4, 2, dk(f["col"], .45)) + E(84, g.mouthY, 1.4, 2, dk(f["col"], .45)) },
    { "none", (g, f) => "" },
  };

  // ── 무늬 (몸 안쪽에 맞춰 자름) ──
  static readonly Dictionary<string, Func<Geo, Fr, string>> PATS = new Dictionary<string, Func<Geo, Fr, string>> {
    { "tabby", (g, f) => L(F("M 80,{0} L 80,{1} M 72,{2} L 73,{3} M 88,{4} L 87,{5}", g.top + 3, g.top + 11, g.top + 5, g.top + 11, g.top + 5, g.top + 11), Or(f["x"], dk(f["col"], .14)), 3) },
    { "tiger", (g, f) => L(F("M 80,{0} L 80,{1} M 72,{2} L 73,{3} M 88,{4} L 87,{5} M {6},{7} L {8},{9} M {10},{11} L {12},{13} M {14},{15} L {16},{17} M {18},{19} L {20},{21}", g.top + 3, g.top + 12, g.top + 5, g.top + 11, g.top + 5, g.top + 11, g.side + 2, g.eyeY, g.side + 12, g.eyeY + 2, g.side + 2, g.eyeY + 8, g.side + 11, g.eyeY + 8, 158 - g.side, g.eyeY, 148 - g.side, g.eyeY + 2, 158 - g.side, g.eyeY + 8, 149 - g.side, g.eyeY + 8), "#6B4A3A", 3) },
    { "tux", (g, f) => P(F("M 20,{0} C 50,{1} 70,{2} 80,{3} C 90,{4} 110,{5} 140,{6} L 150,160 L 10,160 Z", g.eyeY + 2, g.eyeY + 14, g.eyeY - 6, g.eyeY - 14, g.eyeY - 6, g.eyeY + 14, g.eyeY + 2), "#FFFFFF") },
    { "calico", (g, f) => E(48, g.top + 24, 26, 22, f["c1"]) + E(118, g.top + 18, 20, 16, f["c2"]) },
    { "point", (g, f) => E(80, g.eyeY + 4, 26, 18, dk(f["col"], .5), "opacity=\".45\"") + E(80, g.eyeY + 4, 18, 12, dk(f["col"], .5), "opacity=\".25\"") },
    { "panda", (g, f) => E(80 - g.eyeDX, g.eyeY + 1, 8, 10, f["x"], rot(25, 80 - g.eyeDX, g.eyeY + 1)) + E(80 + g.eyeDX, g.eyeY + 1, 8, 10, f["x"], rot(-25, 80 + g.eyeDX, g.eyeY + 1)) },
    { "mask", (g, f) => P(F("M 34,{0} Q 50,{1} 66,{2} Q 80,{3} 94,{4} Q 110,{5} 126,{6} Q 122,{7} 98,{8} Q 80,{9} 62,{10} Q 38,{11} 34,{12} Z", g.eyeY, g.eyeY - 12, g.eyeY - 4, g.eyeY + 2, g.eyeY - 4, g.eyeY - 12, g.eyeY, g.eyeY + 14, g.eyeY + 10, g.eyeY + 6, g.eyeY + 10, g.eyeY + 14, g.eyeY), f["x"]) },
    { "fox", (g, f) => P(F("M 20,{0} C 40,{1} 62,{2} 80,{3} C 98,{4} 120,{5} 140,{6} L 150,160 L 10,160 Z", g.eyeY + 2, g.eyeY + 4, g.eyeY + 8, g.mouthY + 2, g.eyeY + 8, g.eyeY + 4, g.eyeY + 2), Or(f["l"], "#FFFFFF")) },
    { "husky", (g, f) => P(F("M 80,{0} C 74,{1} 54,{2} 30,{3} L 20,160 L 140,160 L 130,{4} C 106,{5} 86,{6} 80,{7} Z", g.top + 6, g.top + 24, g.eyeY - 8, g.eyeY + 2, g.eyeY + 2, g.eyeY - 8, g.top + 24, g.top + 6), "#FFFFFF") },
    { "redpanda", (g, f) => E(80 - g.eyeDX, g.eyeY - 9, 6, 3, "#FFF5E6") + E(80 + g.eyeDX, g.eyeY - 9, 6, 3, "#FFF5E6") + E(80, g.mouthY + 1, 16, 9, "#FFF5E6") + L(F("M {0},{1} L {2},{3} M {4},{5} L {6},{7}", 80 - g.eyeDX, g.eyeY + 6, 80 - g.eyeDX - 3, g.eyeY + 18, 80 + g.eyeDX, g.eyeY + 6, 80 + g.eyeDX + 3, g.eyeY + 18), "#8E3A22", 4) },
    { "spots", (g, f) => E(52, g.top + 26, 9, 7, f["x"]) + E(114, g.top + 40, 7, 6, f["x"]) + E(104, g.top + 14, 5, 4, f["x"]) + E(46, 132, 7, 6, f["x"]) + E(118, 128, 8, 6, f["x"]) },
    { "deer", (g, f) => C(66, g.top + 14, 3, "#FFF7EC") + C(80, g.top + 9, 3.4, "#FFF7EC") + C(94, g.top + 14, 3, "#FFF7EC") },
    { "penguin", (g, f) => E(80, g.eyeY + 6, 38, 34, "#FFFFFF") },
    { "owl", (g, f) => C(80 - g.eyeDX, g.eyeY, 11, f["l"]) + C(80 + g.eyeDX, g.eyeY, 11, f["l"]) + L("M 70,128 l 4,4 l 4,-4 M 82,128 l 4,4 l 4,-4 M 76,136 l 4,4 l 4,-4", dk(f["l"], .25), 1.6) },
    { "puffin", (g, f) => E(80, g.eyeY + 2, 36, 22, "#FFFFFF") },
    { "cow", (g, f) => E(50, g.top + 22, 14, 11, f["x"]) + E(118, g.top + 30, 10, 8, f["x"]) + E(108, 132, 10, 7, f["x"]) },
    { "pug", (g, f) => E(80, g.mouthY - 1, 16, 11, "#5A463C") },
    { "gingerbread", (g, f) => L(F("M 40,{0} Q 80,{1} 120,{2}", g.top + 22, g.top + 2, g.top + 22), "#FFFFFF", 2.4, "stroke-dasharray=\"5 4\"") + C(80, 126, 3.6, "#E85A6A") + C(80, 137, 3.6, GREEN) },
  };

  // ── 털·뿔 같은 머리 위 장식 ──
  static readonly Dictionary<string, Func<Geo, Fr, string>> TOPS = new Dictionary<string, Func<Geo, Fr, string>> {
    { "mane", (g, f) => J(Enumerable.Range(0, 12).Select(i => { double t = Math.PI * (.95 + i * .1); return C(ToFixed(80 + Math.Cos(t) * 50, 1), ToFixed(100 + Math.Sin(t) * 42, 1), 13, f["x"]); })) },
    { "wool", (g, f) => J(new double[] { 64, 80, 96, 72, 88 }.Select((x, i) => C(x, g.top + (i > 2 ? -4 : 4), 11, Or(f["w"], "#FFFFFF"), F("stroke=\"{0}\" stroke-width=\"1\"", dk(Or(f["w"], "#FFFFFF"), .06))))) },
    { "spikes", (g, f) => { string d = ""; for (int i = 0; i <= 18; i++) { double t = Math.PI * (1.08 + i * .84 / 18), r = i % 2 != 0 ? 58 : 46; d += (i != 0 ? " L " : "M ") + ToFixed(80 + Math.Cos(t) * r, 1) + "," + ToFixed(104 + Math.Sin(t) * r * .92, 1); } return P(d + " Z", f["x"]); } },
    { "horn", (g, f) => P(F("M 75,{0} L 80,{1} L 85,{2} Z", g.top + 4, g.top - 20, g.top + 4), GOLD) + L(F("M 77,{0} L 83,{1} M 78,{2} L 82,{3}", g.top - 2, g.top - 4, g.top - 9, g.top - 11), "#E0A92A", 1.4) },
    { "unimane", (g, f) => C(64, g.top + 8, 9, f["x"]) + C(74, g.top + 2, 8, f["y"]) + C(56, g.top + 18, 7, f["y"]) },
    { "dragon", (g, f) => pair(P(F("M {0},{1} Q {2},{3} {4},{5} Q {6},{7} {8},{9} Z", g.earX + 4, g.top + 12, g.earX + 2, g.top - 6, g.earX + 10, g.top - 10, g.earX + 12, g.top + 2, g.earX + 16, g.top + 8), "#FFE7A8")) },
    { "backspikes", (g, f) => J(new double[] { 66, 80, 94 }.Select(x => P(F("M {0},{1} L {2},{3} L {4},{5} Z", x - 6, g.top + 4, x, g.top - 9, x + 6, g.top + 4), f["x"]))) },
    { "frog", (g, f) => pair(C(80 - g.eyeDX - 2, g.top + 6, 15, f["col"])) },
    { "tuft", (g, f) => L(F("M 78,{0} Q 74,{1} 80,{2} M 81,{3} Q 84,{4} 90,{5}", g.top + 2, g.top - 10, g.top - 14, g.top + 2, g.top - 10, g.top - 10), dk(f["col"], .12), 2.6) },
    { "antler", (g, f) => pair(L(F("M {0},{1} Q {2},{3} {4},{5} M {6},{7} Q {8},{9} {10},{11}", g.earX + 12, g.earY - 4, g.earX + 6, g.earY - 18, g.earX + 10, g.earY - 30, g.earX + 8, g.earY - 16, g.earX - 2, g.earY - 18, g.earX - 6, g.earY - 25), "#A9764E", 4.6)) },
    { "antlerBig", (g, f) => pair(L(F("M {0},{1} Q {2},{3} {4},{5} M {6},{7} Q {8},{9} {10},{11} M {12},{13} Q {14},{15} {16},{17}", g.earX + 12, g.earY - 2, g.earX + 2, g.earY - 20, g.earX + 8, g.earY - 38, g.earX + 6, g.earY - 22, g.earX - 6, g.earY - 24, g.earX - 12, g.earY - 34, g.earX + 8, g.earY - 32, g.earX + 14, g.earY - 38, g.earX + 18, g.earY - 40), "#9A6A45", 5)) },
    { "cowhorn", (g, f) => pair(P(F("M {0},{1} Q {2},{3} {4},{5} Q {6},{7} {8},{9} Z", g.earX + 6, g.top + 8, g.earX + 2, g.top - 4, g.earX + 8, g.top - 8, g.earX + 12, g.top, g.earX + 14, g.top + 6), "#F3E3C3")) },
    { "horsemane", (g, f) => P(F("M 58,{0} Q 76,{1} 100,{2} Q 90,{3} 88,{4} Q 80,{5} 72,{6} Q 66,{7} 58,{8} Z", g.top + 10, g.top - 8, g.top + 2, g.top + 6, g.top + 14, g.top + 6, g.top + 16, g.top + 8, g.top + 10), f["x"]) },
  };

  // ── 모자·목·소품 ──
  static readonly Dictionary<string, Func<Geo, string, string>> HATS = new Dictionary<string, Func<Geo, string, string>> {
    { "santa", (g, c0) => { var c = Def(c0, RED); return P(F("M 76,{0} Q 88,{1} 112,{2} Q 119,{3} 116,{4} Z", g.top + 8, g.top - 22, g.top - 16, g.top - 10, g.top + 2), c) + R(72, g.top + 1, 46, 10, 5, "#FFFFFF", rot(16, 95, g.top + 6)) + G("pom", 112, g.top - 12, C(115, g.top - 18, 6, "#FFFFFF")); } },
    { "beanie", (g, c0) => { var c = Def(c0, BLUE); return P(F("M 50,{0} Q 50,{1} 80,{2} Q 110,{3} 110,{4} Z", g.top + 16, g.top - 16, g.top - 18, g.top - 16, g.top + 16), c) + L(F("M 56,{0} L 62,{1} L 68,{2} L 74,{3} L 80,{4} L 86,{5} L 92,{6} L 98,{7} L 104,{8}", g.top, g.top - 5, g.top, g.top - 5, g.top, g.top - 5, g.top, g.top - 5, g.top), lt(c, .45), 2) + R(46, g.top + 8, 68, 12, 6, dk(c, .1)) + G("pom", 80, g.top - 14, C(80, g.top - 19, 7.5, "#FFFFFF")); } },
    { "elf", (g, c0) => { var c = Def(c0, GREEN); return P(F("M 54,{0} Q 60,{1} 82,{2} Q 100,{3} 116,{4} Q 104,{5} 102,{6} Q 108,{7} 106,{8} Z", g.top + 12, g.top - 14, g.top - 24, g.top - 30, g.top - 26, g.top - 18, g.top - 10, g.top, g.top + 12), c) + R(50, g.top + 4, 60, 11, 5.5, RED) + G("pom", 116, g.top - 26, C(118, g.top - 26, 5, GOLD)); } },
    { "antlerband", (g, c0) => L(F("M 48,{0} Q 80,{1} 112,{2}", g.top + 18, g.top - 10, g.top + 18), RED, 4) + pair(L(F("M 62,{0} Q 56,{1} 60,{2} M 59,{3} Q 51,{4} 48,{5}", g.top + 4, g.top - 8, g.top - 18, g.top - 6, g.top - 8, g.top - 14), "#A9764E", 4)) },
    { "earmuff", (g, c0) => { var c = Def(c0, "#FF9EB5"); return L(F("M {0},{1} Q 80,{2} {3},{4}", g.side + 4, g.eyeY - 10, g.top - 30, 156 - g.side, g.eyeY - 10), c, 4) + pair(C(g.side + 4, g.eyeY - 8, 10, lt(c, .4)) + C(g.side + 4, g.eyeY - 8, 6, c)); } },
    { "crown", (g, c0) => P(F("M 64,{0} L 66,{1} L 73,{2} L 80,{3} L 87,{4} L 94,{5} L 96,{6} Z", g.top + 6, g.top - 12, g.top - 3, g.top - 16, g.top - 3, g.top - 12, g.top + 6), GOLD) + C(80, g.top - 1, 2.6, RED) },
    { "halo", (g, c0) => G("halo", 80, g.top - 12, E(80, g.top - 12, 20, 5, "none", F("stroke=\"{0}\" stroke-width=\"3.6\"", GOLD))) },
    { "tophat", (g, c0) => { var c = Def(c0, RED); return E(80, g.top + 4, 26, 5, "#3C3A44") + R(64, g.top - 22, 32, 27, 3, "#3C3A44") + R(64, g.top - 6, 32, 5, 0, c); } },
    { "beret", (g, c0) => { var c = Def(c0, RED); return E(78, g.top + 2, 30, 11, c, rot(-8, 78, g.top + 2)) + C(80, g.top - 9, 3, dk(c, .1)); } },
    { "chef", (g, c0) => C(68, g.top - 8, 12, "#FFFFFF") + C(92, g.top - 8, 12, "#FFFFFF") + C(80, g.top - 14, 14, "#FFFFFF") + R(62, g.top - 4, 36, 14, 5, "#FFFFFF", "stroke=\"#EEE8EE\" stroke-width=\"1\"") },
    { "wizard", (g, c0) => { var c = Def(c0, "#7B5CE0"); return P(F("M 56,{0} Q 70,{1} 84,{2} Q 88,{3} 106,{4} Z", g.top + 8, g.top - 10, g.top - 36, g.top - 12, g.top + 8), c) + E(80, g.top + 8, 32, 6, dk(c, .1)) + C(82, g.top - 12, 2.4, GOLD) + C(74, g.top - 2, 1.8, GOLD); } },
    { "shako", (g, c0) => R(66, g.top - 22, 28, 30, 4, "#3C3A44") + R(66, g.top + 2, 28, 5, 0, GOLD) + C(80, g.top - 25, 5, RED) },
    { "bow", (g, c0) => { var c = Def(c0, BLUE); return bow(160 - g.earX - 2, g.earY - 6, c); } },
    { "holly", (g, c0) => E(104, g.top + 6, 7, 3.5, GREEN, rot(-30, 104, g.top + 6)) + E(114, g.top + 10, 7, 3.5, GREEN, rot(20, 114, g.top + 10)) + C(108, g.top + 10, 3, RED) + C(111, g.top + 5, 2.6, RED) },
  };
  static string bow(double x, double y, string c) { return P(F("M {0},{1} C {2},{3} {4},{5} {6},{7} C {8},{9} {10},{11} {12},{13} Z", x, y, x - 10, y - 9, x - 16, y + 2, x - 8, y + 6, x - 4, y + 8, x, y + 3, x, y), c) + P(F("M {0},{1} C {2},{3} {4},{5} {6},{7} C {8},{9} {10},{11} {12},{13} Z", x, y, x + 10, y - 9, x + 16, y + 2, x + 8, y + 6, x + 4, y + 8, x, y + 3, x, y), c) + C(x, y + 1, 2.8, dk(c, .15)); }
  static readonly Dictionary<string, Func<Geo, string, string>> NECKS = new Dictionary<string, Func<Geo, string, string>> {
    { "scarf", (g, c0) => { var c = Def(c0, RED); return P(F("M {0},{1} Q 80,{2} {3},{4} L {5},{6} Q 80,{7} {8},{9} Z", g.neckL, g.neckY, g.neckY + 12, g.neckR, g.neckY, g.neckR + 1, g.neckY + 9, g.neckY + 21, g.neckL - 1, g.neckY + 9), c) + R(98, g.neckY + 10, 11, 17, 4.5, c, rot(8, 103, g.neckY + 10)); } },
    { "bell", (g, c0) => { var c = Def(c0, RED); return L(F("M {0},{1} Q 80,{2} {3},{4}", g.neckL + 8, g.neckY + 2, g.neckY + 11, g.neckR - 8, g.neckY + 2), c, 4) + G("bell", 80, g.neckY + 8, C(80, g.neckY + 11, 5, GOLD)); } },
    { "bowtie", (g, c0) => { var c = Def(c0, RED); return P(F("M 80,{0} L 70,{1} L 70,{2} Z", g.neckY + 8, g.neckY + 2, g.neckY + 14), c) + P(F("M 80,{0} L 90,{1} L 90,{2} Z", g.neckY + 8, g.neckY + 2, g.neckY + 14), c) + C(80, g.neckY + 8, 3, dk(c, .15)); } },
    { "ribbon", (g, c0) => { var c = Def(c0, "#FF9EB5"); return bow(80, g.neckY + 6, c); } },
  };
  static readonly Dictionary<string, Func<Geo, string, string>> ITEMS = new Dictionary<string, Func<Geo, string, string>> {
    { "gift", (g, c0) => { var c = Def(c0, RED); var y = g.neckY - 6; return R(68, y, 24, 20, 3, c) + R(77.5, y, 5, 20, 0, GOLD) + R(68, y + 7.5, 24, 5, 0, GOLD) + E(75, y - 2, 5, 3.2, GOLD, rot(-20, 75, y - 2)) + E(85, y - 2, 5, 3.2, GOLD, rot(20, 85, y - 2)); } },
    { "mug", (g, c0) => { var c = Def(c0, BLUE); var y = g.neckY - 6; return G("steam", 76, y - 4, L(F("M 72,{0} Q 69,{1} 72,{2} M 80,{3} Q 77,{4} 80,{5}", y - 2, y - 8, y - 13, y - 2, y - 8, y - 13), "#fff", 1.8, "opacity=\".85\"")) + L(F("M 90,{0} Q 98,{1} 98,{2} Q 98,{3} 90,{4}", y + 4, y + 4, y + 10, y + 16, y + 16), c, 3.4) + R(66, y, 25, 22, 5, c) + E(78.5, y + 1.5, 10.5, 2.6, "#8A5A3A") + R(72, y - 3, 6, 5, 1.5, "#fff"); } },
    { "carrot", (g, c0) => { var y = g.neckY - 6; return P(F("M 70,{0} L 94,{1} Q 96,{2} 90,{3} L 70,{4} Q 64,{5} 70,{6} Z", y, y + 16, y + 20, y + 19, y + 8, y + 4, y), "#FF9E4A") + L(F("M 70,{0} Q 64,{1} 67,{2} M 71,{3} Q 72,{4} 78,{5}", y + 1, y - 7, y - 12, y, y - 8, y - 9), GREEN, 2.6); } },
    { "cane", (g, c0) => { var y = g.neckY - 10; return L(F("M 76,{0} L 78,{1} Q 78,{2} 85,{3} Q 92,{4} 92,{5}", y + 28, y + 6, y - 2, y - 2, y - 2, y + 5), "#fff", 5.5) + L(F("M 76,{0} L 78,{1} Q 78,{2} 85,{3} Q 92,{4} 92,{5}", y + 28, y + 6, y - 2, y - 2, y - 2, y + 5), RED, 5.5, "stroke-dasharray=\"4 4\""); } },
    { "fish", (g, c0) => { var y = g.neckY + 4; return E(78, y, 13, 7, "#9CC9F2") + P(F("M 90,{0} L 99,{1} L 99,{2} Z", y, y - 7, y + 7), "#9CC9F2") + C(71, y - 2, 1.6, EYE); } },
    { "snowball", (g, c0) => C(80, g.neckY + 4, 11, "#FFFFFF", "stroke=\"#E3E6EE\" stroke-width=\"1.4\"") },
    { "cookie", (g, c0) => { var y = g.neckY + 4; return C(80, y, 11, "#E3A866") + C(76, y - 3, 1.8, "#6B4423") + C(84, y - 1, 1.8, "#6B4423") + C(79, y + 4, 1.8, "#6B4423"); } },
    { "wand", (g, c0) => { var y = g.neckY - 8; return L(F("M 72,{0} L 86,{1}", y + 26, y + 2), "#A9764E", 3) + G("spark", 88, y - 2, P(F("M 88,{0} L 91,{1} L 98,{2} L 92.5,{3} L 94.5,{4} L 88,{5} L 81.5,{6} L 83.5,{7} L 78,{8} L 85,{9} Z", y - 10, y - 3, y - 2, y + 2.5, y + 9.5, y + 5.5, y + 9.5, y + 2.5, y - 2, y - 3), GOLD)); } },
    { "lantern", (g, c0) => { var y = g.neckY - 6; return L(F("M 76,{0} Q 80,{1} 84,{2}", y - 2, y - 8, y - 2), "#3C3A44", 2) + G("glow", 80, y + 10, C(80, y + 10, 16, "#FFD36B", "opacity=\".35\"")) + R(70, y, 20, 22, 4, "#FFD36B", "stroke=\"#3C3A44\" stroke-width=\"2.4\""); } },
    { "acorn", (g, c0) => { var y = g.neckY + 4; return E(80, y + 2, 9, 11, "#C98A4B") + P(F("M 69,{0} Q 69,{1} 80,{2} Q 91,{3} 91,{4} Z", y - 3, y - 13, y - 13, y - 13, y - 3), "#8B5E3C"); } },
    { "honey", (g, c0) => { var y = g.neckY - 4; return P(F("M 68,{0} Q 66,{1} 80,{2} Q 94,{3} 92,{4} Z", y + 2, y + 24, y + 24, y + 24, y + 2), "#F2B84B") + R(66, y - 4, 28, 7, 3, "#C98A4B"); } },
    { "book", (g, c0) => { var y = g.neckY - 4; return R(64, y, 32, 22, 2, RED) + R(67, y + 3, 26, 16, 1, "#FFF8EC") + L(F("M 80,{0} L 80,{1}", y + 3, y + 19), "#D9CDB8", 1.4); } },
    { "ornament", (g, c0) => { var c = Def(c0, BLUE); var y = g.neckY + 4; return R(76, y - 15, 8, 5, 1.5, GOLD) + C(80, y, 11, c) + L(F("M 69,{0} Q 80,{1} 91,{2}", y, y + 5, y), GOLD, 2.2); } },
    { "letter", (g, c0) => { var y = g.neckY - 4; return R(64, y, 32, 21, 2, "#FFF8EC", "stroke=\"#E3D8C6\" stroke-width=\"1.2\"") + L(F("M 64,{0} L 80,{1} L 96,{2}", y + 1, y + 12, y + 1), "#D9CDB8", 1.4) + C(80, y + 14, 3, RED); } },
    { "bellItem", (g, c0) => { var y = g.neckY - 4; return P(F("M 80,{0} C 72,{1} 70,{2} 69,{3} L 66,{4} L 94,{5} L 91,{6} C 90,{7} 88,{8} 80,{9} Z", y, y, y + 9, y + 18, y + 22, y + 22, y + 18, y + 9, y, y), GOLD) + C(80, y + 25, 3, "#E0A92A"); } },
  };


  // ── 종류(동물) ── 각 줄: 키, 그다음 이름/값 쌍
  static readonly string[][] SP_DEF = {
    new[] { "cat", "n", "고양이", "ear", "cat", "nose", "cat", "tail", "cat" },
    new[] { "dog", "n", "강아지", "ear", "none", "front", "floppy", "nose", "muzzle", "tail", "wag" },
    new[] { "shiba", "n", "시바견", "ear", "small", "nose", "muzzle", "tail", "curl", "pat", "fox" },
    new[] { "corgi", "n", "웰시코기", "ear", "big", "nose", "muzzle", "tail", "none", "pat", "fox" },
    new[] { "wolf", "n", "늑대", "ear", "cat", "nose", "dog", "tail", "fox", "pat", "husky" },
    new[] { "bear", "n", "곰", "ear", "round", "nose", "muzzle", "tail", "none" },
    new[] { "panda", "n", "판다", "ear", "round", "nose", "dog", "tail", "none", "pat", "panda", "earC", "#3C3A44", "limb", "#3C3A44", "x", "#3C3A44" },
    new[] { "koala", "n", "코알라", "ear", "koala", "nose", "koala", "tail", "none" },
    new[] { "bunny", "n", "토끼", "ear", "long", "nose", "tiny", "tail", "pom" },
    new[] { "lop", "n", "토끼", "ear", "none", "front", "lop", "nose", "tiny", "tail", "pom" },
    new[] { "fox", "n", "여우", "ear", "big", "nose", "dog", "tail", "fox", "pat", "fox" },
    new[] { "raccoon", "n", "너구리", "ear", "small", "nose", "dog", "tail", "none", "pat", "mask" },
    new[] { "redpanda", "n", "레서판다", "ear", "small", "nose", "dog", "tail", "fox", "pat", "redpanda" },
    new[] { "squirrel", "n", "다람쥐", "ear", "small", "nose", "tiny", "tail", "squirrel" },
    new[] { "deer", "n", "사슴", "ear", "deer", "nose", "muzzle", "tail", "none" },
    new[] { "hedgehog", "n", "고슴도치", "ear", "roundS", "nose", "dog", "tail", "none", "top", "spikes" },
    new[] { "mouse", "n", "생쥐", "ear", "mouse", "nose", "tiny", "tail", "mouse" },
    new[] { "hamster", "n", "햄스터", "ear", "roundS", "nose", "tiny", "tail", "none", "shape", "flat" },
    new[] { "pig", "n", "돼지", "ear", "pig", "nose", "pig", "tail", "pig" },
    new[] { "cow", "n", "젖소", "ear", "side", "nose", "muzzle", "tail", "none", "top", "cowhorn", "pat", "cow" },
    new[] { "sheep", "n", "양", "ear", "none", "front", "sheep", "nose", "tiny", "tail", "none", "top", "wool" },
    new[] { "alpaca", "n", "알파카", "ear", "longS", "nose", "tiny", "tail", "none", "top", "wool" },
    new[] { "poodle", "n", "푸들", "ear", "none", "front", "floppy", "nose", "muzzle", "tail", "pom", "top", "wool" },
    new[] { "horse", "n", "망아지", "ear", "small", "nose", "horse", "tail", "none", "top", "horsemane" },
    new[] { "unicorn", "n", "유니콘", "ear", "small", "nose", "horse", "tail", "none", "top", "unimane", "horn", "1" },
    new[] { "monkey", "n", "원숭이", "ear", "monkey", "nose", "muzzle", "tail", "none" },
    new[] { "otter", "n", "수달", "ear", "roundS", "nose", "muzzle", "tail", "none" },
    new[] { "seal", "n", "물범", "ear", "none", "nose", "dog", "tail", "none", "shape", "flat" },
    new[] { "capy", "n", "카피바라", "ear", "roundS", "nose", "capy", "tail", "none", "shape", "flat" },
    new[] { "frog", "n", "개구리", "ear", "none", "nose", "none", "tail", "none", "top", "frog", "shape", "flat" },
    new[] { "tiger", "n", "호랑이", "ear", "round", "nose", "cat", "tail", "cat", "pat", "tiger" },
    new[] { "lion", "n", "사자", "ear", "round", "nose", "muzzle", "tail", "lion", "top", "mane" },
    new[] { "dragon", "n", "아기 용", "ear", "none", "nose", "tiny", "tail", "dragon", "top", "dragon", "back", "wings" },
    new[] { "dino", "n", "아기 공룡", "ear", "none", "nose", "tiny", "tail", "dragon", "top", "backspikes" },
    new[] { "penguin", "n", "펭귄", "ear", "none", "nose", "beak", "tail", "none", "pat", "penguin", "limb", "dark" },
    new[] { "chick", "n", "병아리", "ear", "none", "nose", "beak", "tail", "none", "top", "tuft" },
    new[] { "duck", "n", "오리", "ear", "none", "nose", "bill", "tail", "none", "top", "tuft" },
    new[] { "owl", "n", "부엉이", "ear", "owl", "nose", "beak", "tail", "none", "pat", "owl" },
    new[] { "puffin", "n", "퍼핀", "ear", "none", "nose", "puffin", "tail", "none", "pat", "puffin" },
    new[] { "ghost", "n", "꼬마 유령", "ear", "none", "nose", "none", "tail", "none" },
  };
  static readonly Dictionary<string, Dictionary<string, string>> SP = BuildSP();
  static Dictionary<string, Dictionary<string, string>> BuildSP()
  {
    var d = new Dictionary<string, Dictionary<string, string>>();
    foreach (var a in SP_DEF)
    {
      var e = new Dictionary<string, string>();
      for (int i = 1; i + 1 < a.Length; i += 2) e[a[i]] = a[i + 1];
      d[a[0]] = e;
    }
    return d;
  }

  // ── 손 ──
  static Hand handKit(Fr f, string shapeLimb)
  {
    string c = Or(f["hand"], Or(shapeLimb, isWhite(f["col"]) ? "#F6F1F6" : dk(f["col"], .05)));
    string e = isWhite(c) ? "#E3D8E3" : dk(c, .16);
    return new Hand { c = c, e = e };
  }
  static string heart(double x, double y, double s = 1.3, string c = "#FF7A93") { return F("<path d=\"M {0},{1} C {2},{3} {4},{5} {6},{7} C {8},{9} {10},{11} {12},{13} C {14},{15} {16},{17} {18},{19} C {20},{21} {22},{23} {24},{25} Z\" fill=\"{26}\"/>", x, y + 6 * s, x - 6 * s, y, x - 9 * s, y - 4 * s, x - 5 * s, y - 7 * s, x - 2 * s, y - 9 * s, x, y - 6 * s, x, y - 4 * s, x, y - 6 * s, x + 2 * s, y - 9 * s, x + 5 * s, y - 7 * s, x + 9 * s, y - 4 * s, x + 6 * s, y, x, y + 6 * s, c); }
  static string star(double x, double y, double r, string c = GOLD) { return P(F("M {0},{1} L {2},{3} L {4},{5} L {6},{7} L {8},{9} L {10},{11} L {12},{13} L {14},{15} Z", x, y - r, x + r * .3, y - r * .3, x + r, y, x + r * .3, y + r * .3, x, y + r, x - r * .3, y + r * .3, x - r, y, x - r * .3, y - r * .3), c); }
  static string note(double x, double y) { return L(F("M {0},{1} L {2},{3} L {4},{5} L {6},{7}", x, y, x, y - 12, x + 7, y - 14, x + 7, y - 3), "#8FA4C8", 1.8) + E(x - 2, y, 3, 2.3, "#8FA4C8") + E(x + 5, y - 3, 3, 2.3, "#8FA4C8"); }
  static string zee(double x, double y, double s) { return L(F("M {0},{1} L {2},{3} L {4},{5} L {6},{7}", x, y, x + 7 * s, y, x, y + 8 * s, x + 7 * s, y + 8 * s), "#8FA4C8", 1.8 * s); }

  // 표에서 찾기 (없으면 기본 항목)
  static V Look<V>(Dictionary<string, V> d, string k, string fallback)
  {
    V v;
    if (k != null && d.TryGetValue(k, out v)) return v;
    return d[fallback];
  }
  // JS 는 모르는 소품이면 오류지만 여기서는 그리지 않는다
  static string Item(string id, Geo g, string c)
  {
    Func<Geo, string, string> fn;
    return id != null && ITEMS.TryGetValue(id, out fn) ? fn(g, c) : "";
  }

  // ── 제스처 ──
  static Pose pose(string id, Geo g, Hand h, Fr f)
  {
    double sl = g.side + 3, sr = 160 - g.side - 3, hy = g.neckY;
      var sides = h.nub(sl, hy, 20) + h.nub(sr, hy, -20);
    switch (id) {
      case "hold": return new Pose { hands = Item(f["item"], g, f["ic"]) + h.paw(65, hy + 4, 20) + h.paw(95, hy + 4, -20) };
      case "look": return new Pose { eyes = "look", body = "sway", hands = sides };
      case "wave": return new Pose { hands = h.nub(sl + 1, hy - 2, 20) + G("wave", sr - 5, hy - 6, h.nub(sr + 1, hy - 12, -30)) };
      case "hum": return new Pose { eyes = "closed", body = "sway", hands = sides, over = F("<g class=\"zz\">{0}</g><g class=\"zz zz2\">{1}</g>", note(112, g.top + 14), note(124, g.top + 4)) };
      case "cheer": return new Pose { eyes = "happy", body = "hop", mouth = "open", hands = G("cheer", sl + 3, g.eyeY - 14, h.nub(sl + 3, g.eyeY - 14, -30)) + G("cheer", sr - 3, g.eyeY - 14, h.nub(sr - 3, g.eyeY - 14, 30)) };
      case "cheek": return new Pose { eyes = "happy", blush = true, hands = h.paw(80 - g.blushDX + 2, g.blushY + 3, 25) + h.paw(80 + g.blushDX - 2, g.blushY + 3, -25) };
      case "heart": return new Pose { eyes = "happy", blush = true, hands = h.paw(72, hy + 8, 20) + h.paw(88, hy + 8, -20), over = G("floatup", 80, hy - 6, heart(80, hy - 6)) };
      case "giggle": return new Pose { eyes = "happy", blush = true, body = "giggle", mouth = "none", hands = h.nub(sl, hy, 20) + h.paw(84, g.mouthY + 3, -15) };
      case "clap": return new Pose { eyes = "happy", mouth = "open", hands = G("clapL", 73, hy + 4, h.paw(73, hy + 4, 20)) + G("clapR", 87, hy + 4, h.paw(87, hy + 4, -20)), over = L(F("M 64,{0} L 60,{1} M 96,{2} L 100,{3} M 80,{4} L 80,{5}", hy - 6, hy - 10, hy - 6, hy - 10, hy - 8, hy - 13), GOLD, 2.2, "class=\"spark\"") };
      case "highfive": return new Pose { mouth = "open", hands = h.nub(sl, hy, 20) + h.paw(sr + 5, g.eyeY - 14, 20, 8, 7), over = F("<g class=\"spark\">{0}</g>", star(sr + 19, g.eyeY - 26, 5)) };
      case "thumb": return new Pose { eyes = "wink", mouth = "open", hands = h.nub(sl, hy, 20) + h.paw(sr - 1, g.eyeY + 4, 0, 7, 6) + E(sr - 1, g.eyeY - 5, 2.8, 5, h.c, F("stroke=\"{0}\" stroke-width=\"1.4\"", h.e)), over = F("<g class=\"spark\">{0}</g>", star(sr + 13, g.eyeY - 14, 6)) };
      case "vsign": return new Pose { eyes = "wink", mouth = "open", hands = h.nub(sl, hy, 20) + G("vsign", 113, g.eyeY, E(110, g.eyeY - 12, 2.5, 5.5, h.c, F("stroke=\"{0}\" stroke-width=\"1.4\" {1}", h.e, rot(-14, 110, g.eyeY - 12))) + E(117, g.eyeY - 12, 2.5, 5.5, h.c, F("stroke=\"{0}\" stroke-width=\"1.4\" {1}", h.e, rot(14, 117, g.eyeY - 12))) + h.paw(113, g.eyeY - 4, 0)) };
      case "scratch": return new Pose { eyes = "wink", hands = h.nub(sl, hy, 20) + G("scratch", 108, g.top + 8, h.paw(108, g.top + 8, -35)), over = G("drip", 122, g.top + 24, P(F("M 122,{0} Q 126,{1} 122,{2} Q 118,{3} 122,{4} Z", g.top + 20, g.top + 26, g.top + 29, g.top + 26, g.top + 20), "#9CC9F2")) };
      case "stretch": return new Pose { eyes = "closed", body = "stretch", mouth = "o", hands = h.paw(42, g.top + 12, -30) + h.paw(118, g.top + 12, 30) };
      case "bow": return new Pose { eyes = "closed", body = "bowdown", hands = h.paw(72, hy + 8, 20) + h.paw(88, hy + 8, -20) };
      case "sleep": return new Pose { eyes = "closed", body = "breathe", mouth = "sleep", hands = h.paw(58, g.eyeY + 16, 30) + h.nub(sr, hy, -20), over = F("<g class=\"zz\">{0}</g><g class=\"zz zz2\">{1}</g>", zee(110, g.top + 6, 1.1), zee(122, g.top - 4, .8)) };
      default: return new Pose { hands = sides };
    }
  }

  // ── 그리기 ──
  public static string Render(IDictionary<string, string> fd, string gestureId, string uid)
  {
    var f = new Fr(fd);
    Dictionary<string, string> spd = null;
    if (f["s"] != null) SP.TryGetValue(f["s"], out spd);
    var sp = new Fr(spd);
    string kind = Or(f["k"], "a");
    Geo g;
    string gk = Or(f["shape"], Or(sp["shape"], kind == "o" ? f["s"] : "round"));
    if (gk == null || !GEO.TryGetValue(gk, out g)) g = GEO["round"];
    string col = f["col"];
    string inner = Or(f["i"], PINK);
    string x = Or(f["x"], Or(sp["x"], dk(col, .4)));
    var ff = new Fr(fd, x);
    string clipId = (uid ?? "undefined") + "b";
    bool dark = lum(col) < .35 && !new[] { "penguin", "puffin" }.Contains(Or(sp["pat"], "")) && !T(f["facePatch"]);
    string gid = Or(gestureId, T(f["item"]) ? "hold" : "idle");
    if (gid == "hold" && !T(f["item"])) gid = "idle";
    string limb = sp["limb"] == "dark" ? dk(col, .12) : Or(f["limb"], sp["limb"]);
    var h = handKit(f, f["k"] == "o" && f["s"] == "snowman" ? RED : limb);
    var ps = pose(gid, g, h, f);

    string back = "", body = "", face = "", top = "";
    // 뒤
    if (sp["back"] == "wings" || f["wings"] == "dragon") back += pair(P("M 40,108 C 26,94 14,96 10,104 C 18,106 18,112 16,118 C 22,114 28,118 30,122 C 34,116 38,116 44,118 Z", Or(f["wingC"], dk(col, .12))));
    if (f["wings"] == "angel") back += G("flapw", 80, 110, pair(P("M 38,112 C 22,98 8,104 8,116 C 14,116 14,122 20,124 C 26,126 32,124 40,120 Z", "#FFFFFF", "stroke=\"#E6E0EA\" stroke-width=\"1.4\"")));
    back += Look(TAILS, Or(f["tail"], Or(sp["tail"], "none")), "none")(Or(f["tailC"], col), Or(f["l"], "#FFFFFF"), x);
    if (kind == "a" || kind == "h") back += Look(EARS, Or(f["ear"], Or(sp["ear"], "none")), "none")(g, Or(f["earC"], Or(sp["earC"], col)), inner);
    if (T(f["elfEars"])) back += pair(P(F("M {0},{1} L {2},{3} L {4},{5} Z", g.side + 6, g.eyeY - 6, g.side - 12, g.eyeY - 16, g.side + 4, g.eyeY + 6), col));
    string spTop = sp["top"];
    if (spTop == "mane") back += TOPS["mane"](g, ff);
    if (spTop == "spikes") back += TOPS["spikes"](g, ff);
    if (spTop == "frog") back += TOPS["frog"](g, ff);
    if (spTop == "dragon" || spTop == "cowhorn") back += TOPS[spTop](g, ff);
    if (spTop == "backspikes") back += TOPS["backspikes"](g, ff);
    if (T(f["antler"])) back += TOPS[f["antler"] == "2" ? "antlerBig" : "antler"](g, ff);

    // 발
    string footC = T(limb) && limb != "dark" ? limb : (isWhite(col) ? "#EEE8EE" : dk(col, .08));
    if (kind != "o" || new[] { "snowman", "ginger", "gift", "tree", "mug" }.Contains(f["s"]))
    {
      if (f["s"] != "ghost") body += E(62, 145, 9, 5, Or(f["feetC"], footC)) + E(98, 145, 9, 5, Or(f["feetC"], footC));
    }

    // 몸
    string shapePath = g.path;
    if (f["s"] == "ghost") shapePath = "M 28,128 C 24,94 44,58 80,58 C 116,58 136,94 132,128 L 132,146 Q 124,138 116,146 Q 108,138 100,146 Q 92,138 84,146 Q 76,138 68,146 Q 60,138 52,146 Q 44,138 36,146 Q 30,140 28,146 Z";
    string stroke = isWhite(col) ? "stroke=\"#E8E1EA\" stroke-width=\"1.3\"" : "";
    if (f["s"] == "star") body += P(shapePath, col, F("stroke=\"{0}\" stroke-width=\"12\" stroke-linejoin=\"round\"", col));
    else body += P(shapePath, col, stroke);
    string inside = "";
    if (T(f["belly"])) { var b = g.belly ?? new double[] { 80, 124, 22, 14 }; inside += E(b[0], b[1], b[2], b[3], f["belly"]); }
    string pat = Or(f["pat"], sp["pat"]);
    Func<Geo, Fr, string> patFn;
    if (T(pat) && PATS.TryGetValue(pat, out patFn)) inside += patFn(g, ff);
    if (T(f["clothes"])) inside += clothes(g, f);
    if (T(f["snow"])) inside += snowCap(g, f["s"] == "tree");
    if (T(inside)) body += F("<clipPath id=\"{0}\"><path d=\"{1}\"/></clipPath><g clip-path=\"url(#{0})\">{2}</g>", clipId, shapePath, inside);
    if (f["s"] == "tree")
    {
      var lights = new[] { new double[] { 60, 96 }, new double[] { 80, 99 }, new double[] { 98, 94 }, new double[] { 48, 126 }, new double[] { 70, 132 }, new double[] { 92, 132 }, new double[] { 114, 124 } };
      var lc = new[] { RED, GOLD, BLUE, "#FF9EB5" };
      body += L("M 52,94 Q 80,104 106,90 M 40,124 Q 80,138 120,120", "#FFE38A", 1.6) + J(lights.Select((p, i) => C(p[0], p[1], 3, lc[i % 4], F("class=\"tw\" style=\"animation-delay:-{0}s\"", ToFixed(i * .4, 1))))) + G("spark", 80, 36, star(80, 36, 10));
    }
    if (f["s"] == "gift") body += R(74, 76, 12, 70, 0, Or(f["c2"], GOLD)) + R(34, 128, 92, 9, 0, Or(f["c2"], GOLD)) + G("pom", 80, 74, bow(80, 72, Or(f["c2"], GOLD)));
    if (f["s"] == "ball") body += R(72, 54, 16, 10, 3, GOLD) + L("M 80,54 Q 74,44 80,40 Q 86,36 88,42", "#C9A04A", 2) + L("M 36,126 Q 80,138 124,126", Or(f["c2"], GOLD), 5);
    if (f["s"] == "bell") body += R(28, 140, 104, 8, 4, "#E8B63E") + C(80, 151, 5, "#E8B63E") + bow(80, 62, RED);
    if (f["s"] == "mug") body += L("M 122,92 Q 146,92 146,112 Q 146,132 122,132", col, 9) + E(80, 78, 40, 6, T(f["milk"]) ? "#FFFDF6" : "#8A5A3A") + (T(f["milk"]) ? "" : R(62, 68, 14, 12, 3, "#FFFFFF") + R(82, 66, 14, 12, 3, "#FFEFF2")) + G("steam", 80, 60, L("M 68,62 Q 64,54 68,47 M 92,62 Q 88,54 92,47", "#FFFFFF", 2.4, "opacity=\".8\""));
    if (f["s"] == "candle") body += P("M 50,86 Q 50,72 60,72 L 100,72 Q 110,72 110,86 Q 106,94 102,86 Q 96,98 90,86 Q 84,96 78,86 Q 70,96 64,86 Q 58,94 54,86 Z", lt(col, .5)) + L("M 80,72 L 80,64", "#3C3A44", 2) + G("glow", 80, 52, C(80, 52, 16, "#FFD36B", "opacity=\".35\"")) + G("flame", 80, 64, P("M 80,40 Q 89,52 86,60 Q 83,65 80,65 Q 74,65 74,58 Q 74,50 80,40 Z", "#FFB52E") + P("M 80,50 Q 84,56 83,60 Q 82,62 80,62 Q 77,62 77,59 Q 77,55 80,50 Z", "#FFF3C0"));
    if (f["s"] == "ginger") body += L("M 40,134 l 4,5 l 4,-5 l 4,5 M 112,134 l 4,5 l 4,-5 l 4,5", "#FFFFFF", 2);

    // 앞쪽 머리 장식
    if (spTop == "wool") top += TOPS["wool"](g, ff);
    if (spTop == "tuft") top += TOPS["tuft"](g, ff);
    if (spTop == "horsemane" || spTop == "unimane") top += TOPS[spTop](g, ff);
    if (T(sp["horn"])) top += TOPS["horn"](g, ff);
    if (T(sp["front"])) top += FRONT_EARS[sp["front"]](g, Or(f["earC"], Or(sp["earC"], col)), inner);
    if (T(f["hair"])) top += hair(g, f);

    // 얼굴
    string eyesKind = Or(ps.eyes, Or(f["eyes"], "round"));
    face += eyes(g, eyesKind, dark);
    if (T(f["glasses"])) face += C(80 - g.eyeDX, g.eyeY, 8, "none", "stroke=\"#5A3A26\" stroke-width=\"2\"") + C(80 + g.eyeDX, g.eyeY, 8, "none", "stroke=\"#5A3A26\" stroke-width=\"2\"") + L(F("M {0},{1} L {2},{3}", 80 - g.eyeDX + 8, g.eyeY, 80 + g.eyeDX - 8, g.eyeY), "#5A3A26", 2);
    face += blush(g, ps.blush);
    string noseK = Or(f["nose"], Or(sp["nose"], kind == "o" ? (f["s"] == "snowman" ? "carrot" : "none") : "none"));
    if (T(f["beard"])) face += P(F("M 46,{0} Q 50,{1} 80,{2} Q 110,{3} 114,{4} Q 98,{5} 80,{6} Q 62,{7} 46,{8} Z", g.mouthY - 6, g.mouthY + 30, g.mouthY + 32, g.mouthY + 30, g.mouthY - 6, g.mouthY + 2, g.mouthY, g.mouthY + 2, g.mouthY - 6), "#FFFFFF", "stroke=\"#ECE6EE\" stroke-width=\"1.2\"") + E(72, g.mouthY, 9, 5, "#FFFFFF", "stroke=\"#ECE6EE\" stroke-width=\"1\"") + E(88, g.mouthY, 9, 5, "#FFFFFF", "stroke=\"#ECE6EE\" stroke-width=\"1\"") + C(80, g.mouthY - 5, 3.6, "#F0A08A");
    else face += Look(NOSES, noseK, "none")(g, ff);
    string mk = Or(ps.mouth, f["mouth"]);
    if (!T(f["beard"]))
    {
      if (mk == "open") face += mouthOpen(g);
      else if (mk == "o") face += mouthO(g);
      else if (mk == "sleep") face += mouthSmile(g);
      else if (mk == "none") face += "";
      else if (new[] { "muzzle", "dog", "red", "pig", "koala", "capy", "horse" }.Contains(noseK)) face += mouthSmile(g, noseK == "pig" ? dk(col, .45) : EYE);
      else if (!new[] { "beak", "bill", "puffin" }.Contains(noseK))
        face += noseK == "carrot" ? J(new[] { new double[] { 74, 1 }, new double[] { 77, 3 }, new double[] { 80, 4 }, new double[] { 83, 3 }, new double[] { 86, 1 } }.Select(p => C(p[0], g.mouthY + 4 + p[1], 1.2, EYE))) : mouthW(g, dark ? "#FFFFFF" : EYE);
    }
    if (T(f["teeth"])) face += R(78, g.mouthY + 2, 4, 3.4, 1, "#FFFFFF", "stroke=\"#D9D0D6\" stroke-width=\".8\"");

    // 소품 (JS 는 모르는 키면 오류, 여기서는 건너뜀)
    string acc = "";
    Func<Geo, string, string> fn;
    if (T(f["neck"]) && NECKS.TryGetValue(f["neck"], out fn)) acc += fn(g, f["nc"]);
    if (T(f["hat"]) && HATS.TryGetValue(f["hat"], out fn)) acc += fn(g, f["hc"]);

    string bodyCls = Or(ps.body, "bob");
    double shadowW = f["s"] == "candle" ? 30 : 44;
    return F("<svg viewBox=\"0 0 160 160\" class=\"art\" role=\"img\" aria-label=\"{0}\"><ellipse cx=\"80\" cy=\"151\" rx=\"{1}\" ry=\"5\" fill=\"#3A2E3A\" opacity=\".1\"/>", Attr(f["n"]), shadowW)
      + F("<g class=\"{0}\">{1}{2}{3}{4}{5}{6}</g>{7}</svg>", bodyCls, back, body, top, face, acc, ps.hands, Or(ps.over, ""));
  }
  // 이름을 속성값에 넣을 때 XML 특수문자만 바꾼다 (mochi.js 는 그대로 넣음 — 기존 이름에는 해당 문자가 없음)
  static string Attr(string s)
  {
    if (s == null) return null;
    return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
  }

  // 사람 친구: 살색 떡 + 아래쪽 옷 + 머리카락
  // 머리 위에 소복이 쌓인 눈 (몸 모양에 맞춰 잘림). 트리는 가운데 가지에도 눈이 얹힘
  static string snowCap(Geo g, bool tree)
  {
    double y = g.top + (tree ? 26 : 13), t0 = g.top - 12;
    var d = new StringBuilder(F("M 0,{0} L 160,{0} L 160,{1}", t0, y));
    for (int x = 160; x > 0; x -= 16) d.Append(F(" Q {0},{1} {2},{3}", x - 8, y + 6, x - 16, y));
    string s = P(d.Append(" Z").ToString(), "#FFFFFF");
    if (tree) for (int x = 44; x <= 116; x += 14) s += E(x, 108, 9, 4.5, "#FFFFFF");
    return s;
  }

  static string clothes(Geo g, Fr f)
  {
    double y = g.neckY + 2; string c = f["clothes"];
    string s = R(0, y, 160, 60, 0, c);
    if (f["suit"] == "santa") s += R(0, y, 160, 6, 0, "#FFFFFF") + R(0, y + 14, 160, 6, 0, "#3C3A44") + R(74, y + 12.5, 12, 9, 2, "none", F("stroke=\"{0}\" stroke-width=\"2\"", GOLD));
    if (f["suit"] == "elf") s += P(F("M 20,{0} L 140,{1} L 136,{2} L 128,{3} L 120,{4} L 112,{5} L 104,{6} L 96,{7} L 88,{8} L 80,{9} L 72,{10} L 64,{11} L 56,{12} L 48,{13} L 40,{14} L 32,{15} L 24,{16} Z", y, y, y + 6, y + 1, y + 8, y + 1, y + 8, y + 1, y + 8, y + 1, y + 8, y + 1, y + 8, y + 1, y + 8, y + 1, y + 6), RED);
    if (f["suit"] == "soldier") s += L(F("M 56,{0} L 104,{1} M 104,{2} L 56,{3}", y, y + 30, y, y + 30), "#FFFFFF", 4) + C(80, y + 8, 2, GOLD) + C(80, y + 18, 2, GOLD);
    if (f["suit"] == "robe") s += P(F("M 52,{0} Q 80,{1} 108,{2} L 104,{3} Q 80,{4} 56,{5} Z", y, y + 14, y, y + 8, y + 22, y + 8), "#FFFFFF");
    if (f["suit"] == "knit") s += L(F("M 30,{0} L 36,{1} L 42,{2} L 48,{3} L 54,{4} L 60,{5} L 66,{6} L 72,{7} L 78,{8} L 84,{9} L 90,{10} L 96,{11} L 102,{12} L 108,{13} L 114,{14} L 120,{15} L 126,{16}", y + 10, y + 5, y + 10, y + 5, y + 10, y + 5, y + 10, y + 5, y + 10, y + 5, y + 10, y + 5, y + 10, y + 5, y + 10, y + 5, y + 10), "#FFFFFF", 2);
    if (f["suit"] == "angel") s += L(F("M 40,{0} Q 80,{1} 120,{2}", y + 1, y + 8, y + 1), GOLD, 2.4);
    return s;
  }
  static string hair(Geo g, Fr f)
  {
    string c = f["hairC"]; double t = g.top;
    string cap = P(F("M 34,{0} C 34,{1} 56,{2} 80,{3} C 104,{4} 126,{5} 126,{6} Q 116,{7} 102,{8} Q 92,{9} 80,{10} Q 68,{11} 58,{12} Q 44,{13} 34,{14} Z", t + 34, t + 4, t - 4, t - 4, t - 4, t + 4, t + 34, t + 20, t + 24, t + 14, t + 22, t + 14, t + 24, t + 20, t + 34), c);
    switch (f["hair"])
    {
      case "buns": return cap + C(48, t + 4, 11, c) + C(112, t + 4, 11, c);
      case "pigtails": return cap + pair(E(28, g.eyeY + 4, 8, 14, c, rot(15, 28, g.eyeY + 4)) + C(32, g.eyeY - 8, 3.4, RED));
      case "curly": return J(new double[] { 44, 58, 72, 88, 102, 116 }.Select((cx, i) => C(cx, t + (i == 0 || i == 5 ? 22 : 8), 12, c))) + C(80, t + 4, 13, c);
      case "spiky": return P(F("M 36,{0} L 34,{1} L 48,{2} L 50,{3} L 62,{4} L 70,{5} L 80,{6} L 90,{7} L 98,{8} L 110,{9} L 112,{10} L 126,{11} L 124,{12} Q 104,{13} 80,{14} Q 56,{15} 36,{16} Z", t + 30, t + 8, t + 12, t - 6, t + 6, t - 12, t + 4, t - 12, t + 6, t - 6, t + 12, t + 8, t + 30, t + 16, t + 18, t + 16, t + 30), c);
      case "white": return P(F("M 34,{0} C 32,{1} 56,{2} 80,{3} C 104,{4} 128,{5} 126,{6} Q 120,{7} 80,{8} Q 40,{9} 34,{10} Z", t + 40, t + 10, t, t, t, t + 10, t + 40, t + 24, t + 24, t + 24, t + 40), "#F4F1EE");
      default: return cap;
    }
  }

  static Mochi()
  {
    Species = SP_DEF.Select(a => a[0]).ToArray();
    Hats = HATS.Keys.ToArray();
    Necks = NECKS.Keys.ToArray();
    Items = ITEMS.Keys.ToArray();
  }
}
}
