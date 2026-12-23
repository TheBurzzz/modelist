using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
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
                    if (Defter.Tam(metin))
                    {
                        string kopya = Path.Combine(Klasor, "defter-3.0.txt");
                        if (Defter.YaziVar(metin) && !File.Exists(kopya)) try { File.Copy(yol, kopya); } catch { }
                        return Defter.Oku(metin);
                    }
                    Kayit.Yaz("Yarım kalmış dosya, yedeğe bakılıyor: " + yol);
                }
                catch (Exception ex) { Kayit.Yaz("Okunamadı: " + yol + " · " + ex.Message); }
            }
            return Eskiden();
        }

        /// <summary>1.0 sürümünün ayar dosyasından yalnız öğle saatini alır (o sürüm saat tutmuyordu).</summary>
        static Defter Eskiden()
        {
            var d = new Defter();
            try
            {
                string eski = Path.Combine(Klasor, "veri.txt");
                if (!File.Exists(eski)) return d;
                var sb = new StringBuilder();
                foreach (string s in File.ReadAllLines(eski, Utf8))
                    if (s.StartsWith("ogle=", StringComparison.Ordinal))
                        sb.Append(s).Append('\n');
                return Defter.Oku(sb.ToString());
            }
            catch { return d; }
        }

        static int hataSayisi;

        /// <summary>Deneme sürerken diske hiçbir şey yazılmaz.</summary>
        public static bool Dondur;

        public static bool Kaydet(Defter d) { return Dondur || Yaz(Dosya, Yedek, Bayt(d.Yaz())); }

        static byte[] Bayt(string metin)
        {
            using (var m = new MemoryStream())
            {
                byte[] on = Utf8.GetPreamble(), b = Utf8.GetBytes(metin);
                m.Write(on, 0, on.Length);
                m.Write(b, 0, b.Length);
                return m.ToArray();
            }
        }

        static bool Yaz(string dosya, string yedek, byte[] icerik)
        {
            try
            {
                Directory.CreateDirectory(Klasor);
                string gecici = dosya + ".yeni";
                using (var f = new FileStream(gecici, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    f.Write(icerik, 0, icerik.Length);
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

        // Sıkıştırılmış yazılır: klasörü açan biri Not Defteri'yle okuyamasın. (Şifre değildir.)
        static string GozDosyasi(DateTime ay) { return Path.Combine(Klasor, "goz-" + ay.ToString("yyyy'-'MM", Defter.Inv) + ".dat"); }
        /// <summary>2.x sürümünün düz yazı dosyası</summary>
        static string EskiGozDosyasi(DateTime ay) { return Path.ChangeExtension(GozDosyasi(ay), ".txt"); }

        static byte[] Sikistir(byte[] b)
        {
            using (var m = new MemoryStream())
            {
                using (var z = new GZipStream(m, CompressionMode.Compress)) z.Write(b, 0, b.Length);
                return m.ToArray();
            }
        }

        static string GozOku(string yol)
        {
            if (yol.IndexOf(".txt", StringComparison.Ordinal) >= 0) return File.ReadAllText(yol, Utf8);
            using (var f = File.OpenRead(yol)) using (var z = new GZipStream(f, CompressionMode.Decompress)) using (var r = new StreamReader(z, Utf8)) return r.ReadToEnd();
        }

        /// <summary>Göz kaydı bulunan ilk ay; hiç yoksa bu ay.</summary>
        public static DateTime IlkGoz
        {
            get
            {
                DateTime ilk = Rapor.AyBasi(Saat.Bugun), t;
                try
                {
                    foreach (string f in Directory.GetFiles(Klasor, "goz-*"))
                        if (DateTime.TryParseExact(Path.GetFileName(f).Substring(4, 7), "yyyy'-'MM", Defter.Inv, System.Globalization.DateTimeStyles.None, out t) && t < ilk) ilk = t;
                }
                catch { }
                return ilk;
            }
        }

        /// <summary>Bir ayın göz kaydını ilk istendiğinde okur.</summary>
        public static void GozYukle(GozDefteri g, DateTime ay)
        {
            if (!okunanAylar.Add(ay.ToString("yyyy'-'MM", Defter.Inv))) return;
            string yol = GozDosyasi(ay), eski = EskiGozDosyasi(ay);
            foreach (string y in new[] { yol, yol + ".yedek", eski, eski + ".yedek" })
            {
                try
                {
                    if (!File.Exists(y)) continue;
                    string metin = GozOku(y);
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
            if (!Yaz(GozDosyasi(ay), GozDosyasi(ay) + ".yedek", Sikistir(Bayt(g.Yaz(ay))))) return false;
            string eski = EskiGozDosyasi(ay);
            foreach (string y in new[] { eski, eski + ".yedek" }) try { if (File.Exists(y)) File.Delete(y); } catch { }
            return true;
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
