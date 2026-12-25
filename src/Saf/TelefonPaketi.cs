using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Modelist
{
    /// <summary>Telefona giden yazı: o anki durum, hesaplara yetecek ayarlar ve bir günden bugüne bütün kayıtlar, dosyalardaki satırlarıyla.</summary>
    internal static class TelefonPaketi
    {
        /// <summary>Bağlantı bilgisayardan kaldırıldı: telefona giden son şey.</summary>
        public const string Kaldirildi = "paket=1\r\nkaldir=1\r\nson=tamam\r\n";

        /// <summary>Defterden giden satırlar. Kara liste, pencerenin yeri ve hatırlatmalar gitmez.</summary>
        static readonly string[] Gidenler = { "hedefdk", "otohedef", "hedefonceki", "ogle", "issonu", "cumartesi", "tur", "gelisbasi", "songun", "gun", "gozsayi" };

        static string Tarih(DateTime t) { return t.ToString("yyyy'-'MM'-'dd", Defter.Inv); }

        /// <param name="bas">Bu günden bugüne gider; telefon bu aralığı olduğu gibi değiştirir. En baştan için default</param>
        /// <param name="kalipta">Kalıp şu an sayılıyor</param>
        /// <param name="sn">Bugün kalıpta geçen süre, ekranda göründüğü hâliyle</param>
        public static string Hazirla(Defter d, GozDefteri g, DateTime an, DateTime bas, bool kalipta, int sn)
        {
            var sb = new StringBuilder();
            Action<string, string> yaz = (k, v) => sb.Append(k).Append('=').Append(v).Append("\r\n");
            yaz("paket", "1");
            yaz("bilir", "izin");       // telefondan gelen izin işaretlerini anlar (3.4.0 anlamıyordu)
            yaz("an", an.ToString("yyyy'-'MM'-'dd'T'HH':'mm':'ss", Defter.Inv));
            yaz("bas", Tarih(bas));
            yaz("kalipta", kalipta ? "1" : "0");
            yaz("sn", sn.ToString(Defter.Inv));
            foreach (string ham in d.Yaz().Split('\n'))
            {
                string s = ham.TrimEnd('\r');
                int i = s.IndexOf('=');
                if (i <= 0 || !Gidenler.Contains(s.Substring(0, i))) continue;
                if ((s.StartsWith("gun=", StringComparison.Ordinal) || s.StartsWith("gozsayi=", StringComparison.Ordinal)) && string.CompareOrdinal(s, i + 1, Tarih(bas), 0, 10) < 0) continue;
                sb.Append(s).Append("\r\n");
            }
            foreach (string s in Izin.Gidecek(d, an)) yaz("izin", s);
            foreach (DateTime t in g.Gunler.Keys) if (t >= bas) g.GunYaz(sb, t);
            yaz("son", "tamam");
            return sb.ToString();
        }

        /// <summary>Program kapanırken giden: artık sayılmıyor, telefon da bilgisayarı beklemesin.</summary>
        public static string Kapanista(string paket)
        {
            return paket.Replace("\r\nkalipta=1\r\n", "\r\nkalipta=0\r\n").Replace("\r\nson=tamam\r\n", "\r\nkapandi=1\r\nson=tamam\r\n");
        }

        /// <summary>Paketin değişip değişmediğine bakılacak kısmı: an ve o anki süre dışında kalan.</summary>
        public static string Govde(string paket)
        {
            return string.Join("\n", paket.Split('\n').Where(s => !s.StartsWith("an=", StringComparison.Ordinal) && !s.StartsWith("sn=", StringComparison.Ordinal)));
        }
    }

    /// <summary>Telefondan gelen istek.</summary>
    internal sealed class TelefonIstegi
    {
        /// <summary>Telefonda bu günden öncesi tam; default: hiçbir şey yok.</summary>
        public DateTime Bende;
        /// <summary>Uygulama açık, ekrana bakılıyor.</summary>
        public bool Izliyor;
        /// <summary>Telefondan bağlantı kaldırıldı, artık gönderilmesin.</summary>
        public bool Kaldirdi;
        public string Cihaz = "";
        /// <summary>Telefonda işaretlenen, bilgisayarın daha bilmediği izinler.</summary>
        public readonly List<KeyValuePair<DateTime, IzinKaydi>> Izinler = new List<KeyValuePair<DateTime, IzinKaydi>>();

        /// <summary>İstek değilse null.</summary>
        public static TelefonIstegi Oku(string metin)
        {
            TelefonIstegi r = null;
            foreach (string ham in (metin ?? "").Split('\n'))
            {
                string s = ham.TrimEnd('\r');
                int i = s.IndexOf('=');
                if (i <= 0) continue;
                string k = s.Substring(0, i), v = s.Substring(i + 1);
                if (k == "istek") r = new TelefonIstegi();
                else if (r == null) return null;
                else if (k == "bende") DateTime.TryParseExact(v, "yyyy'-'MM'-'dd", Defter.Inv, DateTimeStyles.None, out r.Bende);
                else if (k == "izle") r.Izliyor = v == "1";
                else if (k == "kaldir") r.Kaldirdi = v == "1";
                else if (k == "cihaz") r.Cihaz = v.Length > 40 ? v.Substring(0, 40) : v;
                else if (k == "izin")
                {
                    KeyValuePair<DateTime, IzinKaydi>? izin = IzinKaydi.Oku(v);
                    if (izin != null) r.Izinler.Add(izin.Value);
                }
            }
            return r;
        }
    }
}
