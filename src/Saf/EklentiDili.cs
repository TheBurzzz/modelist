using System;
using System.Globalization;
using System.Text;

namespace Modelist
{
    /// <summary>Chrome eklentisinin bildirdiği açık sekme.</summary>
    internal sealed class Sekme
    {
        public object Bag;          // hangi tarayıcıdan geldiği
        public string No = "", Alan = "", Baslik = "";
    }

    /// <summary>Eklentiyle konuşulan dil: "|" ile ayrılmış tek satır, JSON yazısı olarak ("sekme|12|site.com|Başlık").</summary>
    internal static class EklentiDili
    {
        public static string[] Coz(byte[] b)
        {
            string s = b == null ? "" : Encoding.UTF8.GetString(b).Trim();
            if (s.Length < 2 || s[0] != '"' || s[s.Length - 1] != '"') return new[] { "" };
            return s.Substring(1, s.Length - 2).Split('|');
        }

        public static byte[] Yaz(params string[] p) { return Encoding.UTF8.GetBytes("\"" + string.Join("|", p) + "\""); }

        /// <summary>Sekme haberi değilse ya da bozuksa null.</summary>
        public static Sekme SekmeOku(string[] p)
        {
            if (p.Length != 4 || p[0] != "sekme" || p[1].Length == 0) return null;
            string alan = p[2].Trim().ToLowerInvariant();
            if (alan.Length == 0) alan = Taniyici.BosSayfa;
            try { if (alan.Contains("xn--")) alan = new IdnMapping().GetUnicode(alan); } catch { }
            try { return new Sekme { No = p[1], Alan = alan, Baslik = Uri.UnescapeDataString(p[3]) }; }
            catch { return null; }
        }

        /// <summary>Öndeki pencere bu sekmenin penceresi mi: pencerenin başlığı sekmeninkiyle başlar.</summary>
        public static bool Uyar(string pencere, string sekme)
        {
            string a = Duz(pencere), b = Duz(sekme);
            if (b.Length > 100) b = b.Substring(0, 100);
            return b.Length > 0 && a.StartsWith(b, StringComparison.Ordinal);
        }

        /// <summary>Boşluklar teke iner, görünmeyen işaretler atılır; tarayıcı pencere başlığına yazarken de öyle yapar.</summary>
        static string Duz(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s ?? "")
            {
                if (char.IsWhiteSpace(c)) { if (sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' '); }
                else if (!char.IsControl(c) && char.GetUnicodeCategory(c) != UnicodeCategory.Format) sb.Append(c);
            }
            return sb.ToString().TrimEnd(' ');
        }
    }
}
