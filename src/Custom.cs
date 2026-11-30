// 나만의 친구: 부품 이름·색 팔레트·설명 만들기, 친구 코드(PKB1-…) 만들고 읽기
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace PeekabooFriends
{
    static class Parts
    {
        public static readonly Dictionary<string, string> HatNames = new Dictionary<string, string>
        {
            { "santa", "산타 모자" }, { "beanie", "털모자" }, { "elf", "요정 모자" }, { "antlerband", "루돌프 머리띠" }, { "earmuff", "귀마개" },
            { "crown", "왕관" }, { "halo", "천사 고리" }, { "tophat", "실크 모자" }, { "beret", "베레모" }, { "chef", "요리사 모자" },
            { "wizard", "마법사 모자" }, { "shako", "병정 모자" }, { "bow", "리본" }, { "holly", "호랑가시 장식" }
        };
        static readonly HashSet<string> Wear = new HashSet<string> { "antlerband", "earmuff", "bow", "holly", "halo" };
        public static readonly Dictionary<string, string> NeckNames = new Dictionary<string, string>
        {
            { "scarf", "목도리" }, { "bell", "방울 목걸이" }, { "bowtie", "나비넥타이" }, { "ribbon", "리본" }
        };
        public static readonly Dictionary<string, string> ItemNames = new Dictionary<string, string>
        {
            { "gift", "선물 상자" }, { "mug", "코코아" }, { "carrot", "당근" }, { "cane", "지팡이 사탕" }, { "fish", "생선" },
            { "snowball", "눈뭉치" }, { "cookie", "쿠키" }, { "wand", "별 지팡이" }, { "lantern", "등불" }, { "acorn", "도토리" },
            { "honey", "꿀단지" }, { "book", "노래책" }, { "ornament", "오너먼트" }, { "letter", "편지" }, { "bellItem", "방울" }
        };
        public static readonly Dictionary<string, string> ObjNames = new Dictionary<string, string>
        {
            { "snowman", "눈사람" }, { "ginger", "진저쿠키" }, { "tree", "트리" }, { "gift", "선물상자" }, { "ball", "오너먼트" },
            { "bell", "방울" }, { "star", "별" }, { "candle", "초" }, { "mug", "머그컵" }
        };
        public static readonly Dictionary<string, string> HairNames = new Dictionary<string, string>
        {
            { "short", "짧은 머리" }, { "buns", "똥머리" }, { "pigtails", "양갈래" }, { "curly", "곱슬머리" }, { "spiky", "삐죽머리" }, { "white", "흰머리" }
        };
        public static readonly Dictionary<string, string> SuitNames = new Dictionary<string, string>
        {
            { "", "무늬 없음" }, { "santa", "산타 옷" }, { "elf", "요정 옷" }, { "knit", "니트" }, { "robe", "망토 깃" }, { "soldier", "병정 옷" }, { "angel", "천사 옷" }
        };
        public static readonly Dictionary<string, string> EyeNames = new Dictionary<string, string>
        {
            { "", "동글동글" }, { "happy", "웃는 눈" }, { "closed", "감은 눈" }
        };
        // 색을 바꿀 수 있는 모자·소품
        public static readonly HashSet<string> HatColor = new HashSet<string> { "santa", "beanie", "elf", "earmuff", "tophat", "beret", "wizard", "bow" };
        public static readonly HashSet<string> ItemColor = new HashSet<string> { "gift", "mug", "ornament" };

        public static readonly string[] BodyColors =
        {
            "#FFFFFF", "#F7E7D3", "#F2C9A0", "#D9A97F", "#B98860", "#8A6A55", "#FFB3A7", "#FFD3E2",
            "#FFE08A", "#CDE8B5", "#BFE0F5", "#C9B8F0", "#A7A9B4", "#5A5560", "#3C3A44"
        };
        public static readonly string[] SkinColors = { "#F8D9BF", "#F3CFB0", "#E8B994", "#D9A47E", "#B98060", "#8A5A3E" };
        public static readonly string[] AccentColors = { "#F26B6B", "#FF9EB5", "#FFCF5C", "#5DBE7E", "#7FB2F0", "#6E8FD6", "#A98BF0", "#FFFFFF", "#3C3A44", "#C98A4B" };
        public static readonly string[] HairColors = { "#3C3434", "#4A3A32", "#6B4A3A", "#8A5A3A", "#C98A4B", "#E3A65A", "#F2C46D", "#F4F1EE", "#E87A5A", "#A98BF0" };

        public static string SpeciesLabel(string id)
        {
            if (id == "lop") return "토끼(처진 귀)";
            if (id == "bunny") return "토끼(쫑긋 귀)";
            return Mochi.SpeciesName(id);
        }

        public static string Kind(IDictionary<string, string> d)
        {
            string k = Get(d, "k"), s = Get(d, "s");
            if (k == "h") return "사람";
            if (k == "o") return ObjNames.ContainsKey(s) ? ObjNames[s] : "물건";
            return Mochi.Species.Contains(s) ? Mochi.SpeciesName(s) : "친구";
        }

        public static string Get(IDictionary<string, string> d, string k)
        {
            string v;
            return d.TryGetValue(k, out v) && v != null ? v : "";
        }

        static string Josa(string w, string a, string b) { return Lines.Josa(w, a, b); }

        public static string Describe(IDictionary<string, string> d)
        {
            string hat = Get(d, "hat"), neck = Get(d, "neck"), item = Get(d, "item");
            var bits = new List<string>();
            if (HatNames.ContainsKey(hat)) bits.Add(Josa(HatNames[hat], "을", "를") + (Wear.Contains(hat) ? " 하고" : " 쓰고"));
            if (NeckNames.ContainsKey(neck) && item == "") bits.Add(Josa(NeckNames[neck], "을", "를") + " 하고");
            if (ItemNames.ContainsKey(item)) return (string.Join(" ", bits) + " " + Josa(ItemNames[item], "을", "를") + " 꼭 쥐고 있어요.").Trim();
            return bits.Count > 0 ? string.Join(" ", bits) + " 놀러 왔어요." : "내가 직접 만든 친구예요.";
        }

        public static string Tags(IDictionary<string, string> d)
        {
            var t = new List<string> { "내가 만든 친구", Kind(d) };
            string hat = Get(d, "hat"), neck = Get(d, "neck"), item = Get(d, "item");
            if (HatNames.ContainsKey(hat)) t.Add(HatNames[hat]);
            if (NeckNames.ContainsKey(neck)) t.Add(NeckNames[neck]);
            if (ItemNames.ContainsKey(item)) t.Add(ItemNames[item]);
            return string.Join(" · ", t);
        }

        // ── 종류 바꾸기: 원래 종류에만 맞는 값(무늬·귀·꼬리 등)은 지운다 ──
        static readonly string[] SpeciesOnly = { "pat", "x", "ear", "earC", "tail", "tailC", "l", "c1", "c2", "w", "y", "muz", "shape", "nose", "i", "limb", "hand", "facePatch", "milk", "wings", "wingC", "teeth" };
        static readonly string[] HumanOnly = { "hair", "hairC", "clothes", "suit", "beard", "feetC" };

        public static void SetSpecies(Dictionary<string, string> d, string species)
        {
            bool wasHuman = Get(d, "k") == "h";
            foreach (var k in SpeciesOnly) d.Remove(k);
            if (species == "human")
            {
                d["k"] = "h"; d.Remove("s");
                if (wasHuman == false) d["col"] = SkinColors[0];
                if (!d.ContainsKey("hair")) d["hair"] = "short";
                if (!d.ContainsKey("hairC")) d["hairC"] = HairColors[2];
                if (!d.ContainsKey("clothes")) d["clothes"] = AccentColors[0];
                if (!d.ContainsKey("feetC")) d["feetC"] = "#4A4450";
            }
            else
            {
                d.Remove("k"); d["s"] = species;
                foreach (var k in HumanOnly) d.Remove(k);
                if (wasHuman) d["col"] = BodyColors[2];
            }
            FillSpeciesDefaults(d);
        }

        // 몇몇 종류는 그림에 추가 색이 꼭 필요하다 (부엉이 얼굴, 유니콘 갈기). 없으면 기본 색을 채운다
        public static void FillSpeciesDefaults(Dictionary<string, string> d)
        {
            if (Get(d, "k") != "") return;
            string s = Get(d, "s");
            if (s == "owl" && !d.ContainsKey("l")) d["l"] = "#F1E3CF";
            if (s == "unicorn") { if (!d.ContainsKey("x")) d["x"] = "#FFB3D1"; if (!d.ContainsKey("y")) d["y"] = "#B9A2F5"; }
        }

        // ── 친구 코드로 들어온 값 검사 (그림에 들어가므로 아는 값만 받는다) ──
        static readonly HashSet<string> ColorKeys = new HashSet<string> { "col", "i", "x", "hc", "nc", "ic", "earC", "tailC", "l", "belly", "c1", "c2", "w", "y", "muz", "hand", "limb", "feetC", "wingC", "hairC", "clothes" };
        static readonly HashSet<string> FlagKeys = new HashSet<string> { "elfEars", "glasses", "beard", "teeth", "facePatch", "milk", "snow" };
        static readonly string[] EnumKeys = { "ear", "tail", "pat", "shape", "eyes", "mouth", "nose", "wings" };
        static Dictionary<string, HashSet<string>> known;

        static Dictionary<string, HashSet<string>> Known()
        {
            if (known != null) return known;
            known = new Dictionary<string, HashSet<string>>();
            foreach (var k in EnumKeys) known[k] = new HashSet<string>();
            known["eyes"].Add("happy"); known["eyes"].Add("closed");
            foreach (var f in Catalog.Friends.Where(x => !x.Custom))
                foreach (var k in EnumKeys) { string v; if (f.Def.TryGetValue(k, out v)) known[k].Add(v); }
            return known;
        }

        static readonly Regex Hex = new Regex("^#[0-9A-Fa-f]{6}$");

        public static Dictionary<string, string> Sanitize(IDictionary<string, string> src)
        {
            var d = new Dictionary<string, string>();
            foreach (var kv in src)
            {
                string k = kv.Key, v = (kv.Value ?? "").Trim();
                if (v == "") continue;
                if (k == "n") { v = CleanName(v); if (v != "") d[k] = v; }
                else if (ColorKeys.Contains(k)) { if (Hex.IsMatch(v)) d[k] = v.ToUpperInvariant(); }
                else if (FlagKeys.Contains(k)) d[k] = "1";
                else if (k == "antler") { if (v == "1" || v == "2") d[k] = v; }
                else if (k == "k") { if (v == "h" || v == "o") d[k] = v; }
                else if (k == "s") { if (Mochi.Species.Contains(v) || ObjNames.ContainsKey(v)) d[k] = v; }
                else if (k == "hat") { if (Mochi.Hats.Contains(v)) d[k] = v; }
                else if (k == "neck") { if (Mochi.Necks.Contains(v)) d[k] = v; }
                else if (k == "item") { if (Mochi.Items.Contains(v)) d[k] = v; }
                else if (k == "hair") { if (Mochi.Hairs.Contains(v)) d[k] = v; }
                else if (k == "suit") { if (Mochi.Suits.Contains(v)) d[k] = v; }
                else if (Known().ContainsKey(k)) { if (Known()[k].Contains(v)) d[k] = v; }
            }
            string kind = Get(d, "k");
            if (!d.ContainsKey("col")) return null;
            if (kind == "") { if (!Mochi.Species.Contains(Get(d, "s"))) return null; }
            else if (kind == "o") { if (!ObjNames.ContainsKey(Get(d, "s"))) return null; }
            else d.Remove("s");
            if (!d.ContainsKey("n")) d["n"] = "나만의 " + Kind(d);
            FillSpeciesDefaults(d);
            return d;
        }

        // 이름에는 화면에 그릴 수 있는 글자만 남긴다 (XML 에 못 넣는 글자·짝 잃은 이모지 반쪽·제어 문자 제거)
        public static string CleanName(string v)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < (v ?? "").Length; i++)
            {
                char c = v[i];
                if (char.IsHighSurrogate(c) && i + 1 < v.Length && char.IsLowSurrogate(v[i + 1])) { sb.Append(c).Append(v[i + 1]); i++; continue; }
                if (char.IsSurrogate(c) || char.IsControl(c) || !System.Xml.XmlConvert.IsXmlChar(c) || c == '\uFFFE' || c == '\uFFFF') continue;
                if ("<>&\"'|=".IndexOf(c) >= 0) continue;
                sb.Append(c);
            }
            string s = Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
            // 16글자로 자를 때 이모지 같은 글자를 반으로 쪼개지 않음
            var si = new System.Globalization.StringInfo(s);
            return si.LengthInTextElements > 16 ? si.SubstringByTextElements(0, 16).Trim() : s;
        }
    }

    // 친구 코드: "PKB1-" + (정의를 압축해서 URL 안전한 base64 로)
    static class FriendCode
    {
        const string Prefix = "PKB1-";

        public static Dictionary<string, string> ParseQuery(string q)
        {
            var d = new Dictionary<string, string>();
            foreach (var part in (q ?? "").Split('&'))
            {
                int i = part.IndexOf('=');
                if (i <= 0) continue;
                d[part.Substring(0, i)] = Uri.UnescapeDataString(part.Substring(i + 1));
            }
            return d;
        }

        public static string ToQuery(IDictionary<string, string> d)
        {
            return string.Join("&", d.Where(kv => kv.Key != "c" && !string.IsNullOrEmpty(kv.Value)).Select(kv => kv.Key + "=" + Uri.EscapeDataString(kv.Value)));
        }

        public static string Encode(IDictionary<string, string> d)
        {
            byte[] raw = Encoding.UTF8.GetBytes(ToQuery(d));
            using (var ms = new MemoryStream())
            {
                using (var z = new DeflateStream(ms, CompressionMode.Compress, true)) z.Write(raw, 0, raw.Length);
                return Prefix + Convert.ToBase64String(ms.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            }
        }

        static bool CodeChar(char c) { return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_'; }

        // 메신저에서 복사하면 코드 앞뒤에 다른 말이 붙거나, 긴 코드가 줄바꿈으로 끊겨 올 수 있다.
        // PKB1- 뒤에서 코드 글자만 모으되, 띄어쓰기로 끊긴 조각은 하나씩 이어 붙여 보며 처음 읽히는 것을 쓴다.
        public static Dictionary<string, string> Decode(string text)
        {
            text = text ?? "";
            int at = text.IndexOf(Prefix, StringComparison.OrdinalIgnoreCase);
            if (at < 0) return null;
            var pieces = new List<string>();
            foreach (var raw in Regex.Split(text.Substring(at + Prefix.Length), @"\s+"))
            {
                if (raw.Length == 0) continue;
                int n = 0;
                while (n < raw.Length && CodeChar(raw[n])) n++;
                if (n > 0) pieces.Add(raw.Substring(0, n));
                if (n < raw.Length || pieces.Count == 0) break; // 코드가 아닌 글자를 만나면 거기까지
                if (pieces.Count >= 8) break;
            }
            string joined = "";
            foreach (var piece in pieces)
            {
                joined += piece;
                var d = DecodeBody(joined);
                if (d != null) return d;
            }
            return null;
        }

        static Dictionary<string, string> DecodeBody(string body)
        {
            try
            {
                string s = body.Replace('-', '+').Replace('_', '/');
                if (s.Length == 0 || s.Length > 4000) return null;
                s = s.PadRight(s.Length + (4 - s.Length % 4) % 4, '=');
                byte[] packed = Convert.FromBase64String(s);
                using (var z = new DeflateStream(new MemoryStream(packed), CompressionMode.Decompress))
                using (var ms = new MemoryStream())
                {
                    var buf = new byte[1024];
                    int n;
                    while ((n = z.Read(buf, 0, buf.Length)) > 0) { ms.Write(buf, 0, n); if (ms.Length > 8192) return null; }
                    return Parts.Sanitize(ParseQuery(Encoding.UTF8.GetString(ms.ToArray())));
                }
            }
            catch { return null; }
        }
    }
}
