using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Modelist
{
    /// <summary>
    /// Chrome eklentisiyle bağ. Eklenti açık sekmenin site adını bildirir, program isterse o sekmeyi kapattırır.
    /// Chrome konuşacağı programı kendisi açar; bunun için Modelist.exe'nin bir kopyası (Modelist-Kopru.exe) aracı olur
    /// ve Chrome'dan geleni bu bilgisayarın kendi içindeki bağlantıdan (127.0.0.1) buraya taşır.
    /// </summary>
    internal sealed class Eklenti
    {
        sealed class Bag
        {
            public Stream Akis;
            public Sekme Sekme;
            public volatile string Cevap;       // son kapatma isteğinin sonucu: "gitti" ya da "kaldi"
        }

        readonly List<Bag> baglar = new List<Bag>();
        string anahtar;
        TcpListener dinleyici;
        bool yenilendi;
        volatile bool bitti;

        public static string AnahtarDosyasi { get { return Path.Combine(Depo.Klasor, "kopru", "baglanti.txt"); } }

        public bool Bagli { get { lock (baglar) return baglar.Count > 0; } }

        /// <summary>Eklentiyi beklemeye başlar. Aynı anda bir kez açılır.</summary>
        public void Basla()
        {
            if (dinleyici != null) return;
            try
            {
                dinleyici = new TcpListener(IPAddress.Loopback, 0);
                dinleyici.Start();
                anahtar = Guid.NewGuid().ToString("N");
                Directory.CreateDirectory(Path.GetDirectoryName(AnahtarDosyasi));
                File.WriteAllText(AnahtarDosyasi, ((IPEndPoint)dinleyici.LocalEndpoint).Port + "|" + anahtar);
                new Thread(Dinle) { IsBackground = true }.Start();
            }
            catch (Exception ex) { Kayit.Yaz("Eklenti bağlantısı açılamadı: " + ex.Message); }
        }

        /// <summary>Program kapanırken: bağlantılar hemen bırakılır, aracı yeni açılan programı aramaya başlar.</summary>
        public void Dur()
        {
            if (dinleyici == null) return;
            bitti = true;
            try { dinleyici.Stop(); } catch { }
            Bag[] l;
            lock (baglar) l = baglar.ToArray();
            foreach (Bag b in l) try { b.Akis.Close(); } catch { }
        }

        void Dinle()
        {
            while (true)
            {
                TcpClient c;
                try { c = dinleyici.AcceptTcpClient(); }
                catch (Exception ex) { if (!bitti) Kayit.Yaz("Eklenti bağlantısı kapandı: " + ex.Message); return; }
                new Thread(delegate () { Konus(c); }) { IsBackground = true }.Start();
            }
        }

        void Konus(TcpClient c)
        {
            var b = new Bag();
            try
            {
                c.NoDelay = true;
                b.Akis = c.GetStream();
                b.Akis.ReadTimeout = 5000;
                byte[] m = Cerceve.Oku(b.Akis);
                if (m == null || Encoding.ASCII.GetString(m) != anahtar) return;       // Modelist'in köprüsü değil
                b.Akis.ReadTimeout = Timeout.Infinite;
                while ((m = Cerceve.Oku(b.Akis)) != null)
                {
                    string[] p = EklentiDili.Coz(m);
                    if (p[0] == "merhaba")
                    {
                        lock (baglar) if (!baglar.Contains(b)) baglar.Add(b);
                        Kayit.Yaz("Chrome eklentisi bağlandı.");
                        // Programla gelen eklenti yeniyse dosyaları yerinde değişti: kendini yeniden yükler.
                        if (!yenilendi && p.Length > 1 && p[1] != EklentiKurulum.Surum) { yenilendi = true; Yolla(b, "yenile"); }
                        else Yolla(b, "durum");
                    }
                    else if (p[0] == "gitti" || p[0] == "kaldi") b.Cevap = p[0];
                    else
                    {
                        Sekme s = EklentiDili.SekmeOku(p);
                        if (s != null) s.Bag = b;
                        b.Sekme = s;
                    }
                }
            }
            catch { }
            finally
            {
                lock (baglar) baglar.Remove(b);
                try { c.Close(); } catch { }
            }
        }

        static bool Yolla(Bag b, params string[] p)
        {
            try { lock (b) Cerceve.Yaz(b.Akis, EklentiDili.Yaz(p)); return true; }
            catch { return false; }
        }

        /// <summary>Öndeki tarayıcı penceresinde açık sekme; eklenti bağlı değilse ya da o pencereyi görmüyorsa null.</summary>
        public Sekme Bul(string pencereBasligi)
        {
            lock (baglar)
                foreach (Bag b in baglar)
                {
                    Sekme s = b.Sekme;
                    if (s != null && EklentiDili.Uyar(pencereBasligi, s.Baslik)) return s;
                }
            return null;
        }

        /// <summary>Bu sekmenin tarayıcısı hâlâ bağlı: kapatması istenebilir.</summary>
        public bool Ulasilir(Sekme s) { lock (baglar) return s != null && baglar.Contains(s.Bag as Bag); }

        /// <summary>Sekmeyi kapattırır; gerçekten kapandıysa true. Cevabı en çok üç saniye bekler, o yüzden arka planda çağrılır.</summary>
        /// <param name="hepsi">O sitenin arkadaki sekmeleri de</param>
        public bool Kapat(Sekme s, bool hepsi)
        {
            var b = s.Bag as Bag;
            if (b == null) return false;
            b.Cevap = null;
            if (!Yolla(b, "kapat", s.No, s.Alan, hepsi ? "1" : "0")) return false;
            for (int i = 0; i < 60 && b.Cevap == null; i++) Thread.Sleep(50);
            return b.Cevap == "gitti";
        }
    }

    /// <summary>Chrome'un kullandığı biçim: dört bayt uzunluk, ardından yazı.</summary>
    internal static class Cerceve
    {
        static bool Doldur(Stream s, byte[] b)
        {
            for (int i = 0; i < b.Length;)
            {
                int n = s.Read(b, i, b.Length - i);
                if (n <= 0) return false;
                i += n;
            }
            return true;
        }

        /// <summary>Bağlantı kapandıysa null.</summary>
        public static byte[] Oku(Stream s)
        {
            var b = new byte[4];
            if (!Doldur(s, b)) return null;
            int n = BitConverter.ToInt32(b, 0);
            if (n < 0 || n > 1 << 20) return null;
            var m = new byte[n];
            return Doldur(s, m) ? m : null;
        }

        public static void Yaz(Stream s, byte[] m)
        {
            var b = new byte[4 + m.Length];
            BitConverter.GetBytes(m.Length).CopyTo(b, 0);
            m.CopyTo(b, 4);
            s.Write(b, 0, b.Length);
            s.Flush();
        }
    }

    /// <summary>Chrome'un açtığı aracı (Modelist-Kopru.exe): eklentinin yazdığını programa, programın isteğini eklentiye taşır.
    /// Program kapalıysa açılmasını bekler, Chrome kapanınca kendisi de kapanır.</summary>
    internal static class Kopru
    {
        public static int Calistir()
        {
            Stream gir = Console.OpenStandardInput(), cik = Console.OpenStandardOutput(), program = null;
            byte[] merhaba = null;
            object kilit = new object();
            var t = new Thread(delegate ()
            {
                while (true)
                {
                    var c = new TcpClient();
                    try
                    {
                        string[] p = File.ReadAllText(Eklenti.AnahtarDosyasi).Split('|');
                        c.NoDelay = true;
                        c.Connect(IPAddress.Loopback, int.Parse(p[0]));
                        Stream s = c.GetStream();
                        Cerceve.Yaz(s, Encoding.ASCII.GetBytes(p[1]));
                        lock (kilit)
                        {
                            if (merhaba != null) Cerceve.Yaz(s, merhaba);
                            program = s;
                        }
                        byte[] m;
                        while ((m = Cerceve.Oku(s)) != null) Cerceve.Yaz(cik, m);
                    }
                    catch { }
                    lock (kilit) program = null;
                    try { c.Close(); } catch { }
                    Thread.Sleep(2000);
                }
            });
            t.IsBackground = true;
            t.Start();
            byte[] g;
            while ((g = Cerceve.Oku(gir)) != null)
                lock (kilit)
                {
                    if (merhaba == null) merhaba = g;       // eklentinin ilk sözü; program sonradan açılırsa ona da söylenir
                    if (program == null) continue;
                    try { Cerceve.Yaz(program, g); } catch { program = null; }
                }
            return 0;
        }
    }

    /// <summary>Eklentinin dosyalarını yazar ve Chrome'a aracının yerini bildirir. Eklentiyi Chrome'a yüklemek kullanıcının işidir;
    /// Chrome bunu dışarıdan yaptırmaz.</summary>
    internal static class EklentiKurulum
    {
        // Kimlik, manifest.json'daki "key"den çıkar; yüklendiği klasör değişse de aynı kalır.
        const string Kimlik = "jjgaagbeceklecdjcgkbdhdaplclnkgp", Ad = "com.theburzzz.modelist", KopruSurumu = "1";
        static readonly string[] Dosyalar = { "manifest.json", "goz.js", "simge16.png", "simge32.png", "simge48.png", "simge128.png" };
        static readonly string[] Tarayicilar = { @"Software\Google\Chrome", @"Software\Microsoft\Edge" };

        public static string Klasor { get { return Path.Combine(Depo.Klasor, "eklenti"); } }
        static string KopruKlasoru { get { return Path.Combine(Depo.Klasor, "kopru"); } }

        /// <summary>Kullanıcı eklenti sayfasını en az bir kez açtı.</summary>
        public static bool Hazir { get { return File.Exists(Path.Combine(Klasor, "manifest.json")); } }

        static byte[] Kaynak(string ad)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("eklenti/" + ad))
            using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
        }

        static string surum;
        public static string Surum
        {
            get
            {
                if (surum == null) surum = Regex.Match(Encoding.UTF8.GetString(Kaynak("manifest.json")), "\"version\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
                return surum;
            }
        }

        public static void Hazirla()
        {
            try
            {
                Directory.CreateDirectory(Klasor);
                foreach (string d in Dosyalar)
                {
                    string yol = Path.Combine(Klasor, d);
                    byte[] yeni = Kaynak(d);
                    if (!File.Exists(yol) || Convert.ToBase64String(File.ReadAllBytes(yol)) != Convert.ToBase64String(yeni)) File.WriteAllBytes(yol, yeni);
                }

                Directory.CreateDirectory(KopruKlasoru);
                // Aracı, Chrome açıkken çalıştığı için değiştirilemez; bu yüzden ancak kendisi değişince yenilenir.
                string exe = Path.Combine(KopruKlasoru, "Modelist-Kopru.exe"), sf = Path.Combine(KopruKlasoru, "surum.txt");
                if (!File.Exists(exe) || !File.Exists(sf) || File.ReadAllText(sf) != KopruSurumu)
                {
                    foreach (Process p in Process.GetProcessesByName("Modelist-Kopru"))
                    {
                        try { p.Kill(); p.WaitForExit(3000); } catch { }
                        finally { p.Dispose(); }
                    }
                    File.Copy(Application.ExecutablePath, exe, true);
                    File.WriteAllText(sf, KopruSurumu);
                }
                string bilgi = Path.Combine(KopruKlasoru, Ad + ".json");
                File.WriteAllText(bilgi, "{\"name\":\"" + Ad + "\",\"description\":\"Modelist\",\"path\":\"Modelist-Kopru.exe\",\"type\":\"stdio\",\"allowed_origins\":[\"chrome-extension://" + Kimlik + "/\"]}");
                foreach (string t in Tarayicilar)
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(t + @"\NativeMessagingHosts\" + Ad)) k.SetValue(null, bilgi);
            }
            catch (Exception ex) { Kayit.Yaz("Eklenti hazırlanamadı: " + ex.Message); }
        }

        public static void Kaldir()
        {
            foreach (string t in Tarayicilar) try { Registry.CurrentUser.DeleteSubKey(t + @"\NativeMessagingHosts\" + Ad, false); } catch { }
        }
    }
}
