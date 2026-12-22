using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Modelist
{
    /// <summary>Kayıtların dosyası: %LOCALAPPDATA%\Modelist\defter.txt. Önce geçici dosyaya yazılır, sonra yerine konur;
    /// bir önceki hâli defter.yedek.txt olarak durur.</summary>
    internal static class Depo
    {
        public static string Klasor
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Modelist"); }
        }

        static string Dosya { get { return Path.Combine(Klasor, "defter.txt"); } }
        static string Yedek { get { return Path.Combine(Klasor, "defter.yedek.txt"); } }
        static readonly Encoding Utf8 = new UTF8Encoding(true);

        public static Defter Yukle()
        {
            foreach (string yol in new[] { Dosya, Yedek })
            {
                try
                {
                    if (!File.Exists(yol)) continue;
                    string metin = File.ReadAllText(yol, Utf8);
                    if (Defter.Tam(metin)) return Defter.Oku(metin);
                    Kayit.Yaz("Yarım kalmış dosya, yedeğe bakılıyor: " + yol);
                }
                catch (Exception ex) { Kayit.Yaz("Okunamadı: " + yol + " · " + ex.Message); }
            }
            return Eskiden();
        }

        /// <summary>1.0 sürümünün ayar dosyasından yalnız iş başı ve öğle saatini alır (o sürüm saat tutmuyordu).</summary>
        static Defter Eskiden()
        {
            var d = new Defter();
            try
            {
                string eski = Path.Combine(Klasor, "veri.txt");
                if (!File.Exists(eski)) return d;
                var sb = new StringBuilder();
                foreach (string s in File.ReadAllLines(eski, Utf8))
                    if (s.StartsWith("isbasi=", StringComparison.Ordinal) || s.StartsWith("ogle=", StringComparison.Ordinal))
                        sb.Append(s).Append('\n');
                return Defter.Oku(sb.ToString());
            }
            catch { return d; }
        }

        static int hataSayisi;

        /// <summary>Deneme sürerken diske hiçbir şey yazılmaz.</summary>
        public static bool Dondur;

        public static bool Kaydet(Defter d) { return Dondur || Yaz(Dosya, Yedek, d.Yaz()); }

        static bool Yaz(string dosya, string yedek, string metin)
        {
            try
            {
                Directory.CreateDirectory(Klasor);
                string gecici = dosya + ".yeni";
                using (var f = new FileStream(gecici, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] on = Utf8.GetPreamble(), b = Utf8.GetBytes(metin);
                    f.Write(on, 0, on.Length);
                    f.Write(b, 0, b.Length);
                    f.Flush(true);
                }
                if (File.Exists(dosya)) File.Replace(gecici, dosya, yedek, true);
                else File.Move(gecici, dosya);
                hataSayisi = 0;
                return true;
            }
            catch (Exception ex)
            {
                if (hataSayisi++ % 60 == 0) Kayit.Yaz("Kaydedilemedi: " + ex.Message);
                return false;
            }
        }

        // ---------------------------------------------------------------- göz (ay ay)
        static readonly HashSet<string> okunanAylar = new HashSet<string>();

        static string GozDosyasi(DateTime ay) { return Path.Combine(Klasor, "goz-" + ay.ToString("yyyy'-'MM", Defter.Inv) + ".txt"); }

        /// <summary>Bir ayın göz kaydını ilk istendiğinde okur.</summary>
        public static void GozYukle(GozDefteri g, DateTime ay)
        {
            if (!okunanAylar.Add(ay.ToString("yyyy'-'MM", Defter.Inv))) return;
            string yol = GozDosyasi(ay);
            foreach (string y in new[] { yol, yol + ".yedek" })
            {
                try
                {
                    if (!File.Exists(y)) continue;
                    string metin = File.ReadAllText(y, Utf8);
                    if (!Defter.Tam(metin)) continue;
                    g.Oku(metin);
                    return;
                }
                catch (Exception ex) { Kayit.Yaz("Okunamadı: " + y + " · " + ex.Message); }
            }
        }

        public static bool GozKaydet(GozDefteri g, DateTime ay)
        {
            if (Dondur) return true;
            GozYukle(g, ay);        // okunmamış ayın üstüne yazılmasın
            return Yaz(GozDosyasi(ay), GozDosyasi(ay) + ".yedek", g.Yaz(ay));
        }
    }

    /// <summary>Küçük olay kaydı (kayit.txt): sorun olursa bakmak için.</summary>
    internal static class Kayit
    {
        static readonly object kilit = new object();

        public static void Yaz(string s)
        {
            try
            {
                lock (kilit)
                {
                    Directory.CreateDirectory(Depo.Klasor);
                    string yol = Path.Combine(Depo.Klasor, "kayit.txt");
                    var f = new FileInfo(yol);
                    if (f.Exists && f.Length > 200000) f.Delete();
                    File.AppendAllText(yol, DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss") + "  " + s + "\r\n", new UTF8Encoding(true));
                }
            }
            catch { }
        }
    }
}
