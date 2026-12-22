using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Modelist
{
    /// <summary>Kurulum yönetici izni istemez: program %LOCALAPPDATA%\Modelist'e konur,
    /// masaüstüne kısayol, Windows açılışına da (arka planda) başlatma eklenir.</summary>
    internal static class Kurulum
    {
        const string RunAnahtari = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunAdi = "Modelist";

        /// <summary>
        /// Programın başka bir kopyasını açar. Windows'un kabuğuyla açılır: öbür türlü yeni kopya bunun açık bağlantılarını
        /// devralır, eklentinin aracısı eski kopyanın kapandığını anlamaz ve yenisine bağlanmaz.
        /// </summary>
        public static void Ac(string exe, string arg)
        {
            using (Process.Start(new ProcessStartInfo(exe, arg) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) })) { }
        }

        public static string HedefExe { get { return Path.Combine(Depo.Klasor, "Modelist.exe"); } }
        static string Masaustu { get { return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); } }
        public static string KisayolYolu { get { return Path.Combine(Masaustu, Program.Ad + ".lnk"); } }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern bool DeleteFileW(string yol);

        public static bool KuruluMu() { return File.Exists(HedefExe); }

        public static void Kur(string kaynakExe)
        {
            Directory.CreateDirectory(Depo.Klasor);
            if (!string.Equals(Path.GetFullPath(kaynakExe), Path.GetFullPath(HedefExe), StringComparison.OrdinalIgnoreCase))
            {
                int ben = Process.GetCurrentProcess().Id;
                foreach (Process p in Process.GetProcessesByName("Modelist"))
                {
                    try { if (p.Id != ben) { p.Kill(); p.WaitForExit(5000); } } catch { }
                    finally { p.Dispose(); }
                }
                Exception son = null;
                for (int i = 0; i < 6; i++)
                {
                    try { File.Copy(kaynakExe, HedefExe, true); son = null; break; }
                    catch (Exception ex) { son = ex; Thread.Sleep(500); }
                }
                if (son != null) throw new Exception("Program kopyalanamadı: " + son.Message);
            }
            DeleteFileW(HedefExe + ":Zone.Identifier");
            Gocer.EskiProgramiKaldir();
            AcilisaEkle(HedefExe);
            try { KisayolOlustur(HedefExe); } catch (Exception ex) { Kayit.Yaz("Kısayol oluşturulamadı: " + ex.Message); }
            Kayit.Yaz("Kuruldu: " + Program.Surum);
        }

        public static void AcilisaEkle(string exe)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunAnahtari))
                    k.SetValue(RunAdi, "\"" + exe + "\" /arka");
            }
            catch (Exception ex) { Kayit.Yaz("Açılışa eklenemedi: " + ex.Message); }
        }

        public static void Kaldir()
        {
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunAnahtari, true)) if (k != null) k.DeleteValue(RunAdi, false); } catch { }
            try { if (File.Exists(KisayolYolu)) File.Delete(KisayolYolu); } catch { }
            EklentiKurulum.Kaldir();
            MessageBox.Show("Modelist açılıştan ve masaüstünden kaldırıldı.\nKayıtların " + Depo.Klasor + " klasöründe duruyor.", Program.Ad, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // Windows'un kendi kısayol nesnesi (IShellLink); betik motoruna (WScript) gerek kalmaz.
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        class KabukKisayolu { }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dosya, int boy, IntPtr veri, uint bayrak);
            void GetIDList(out IntPtr liste);
            void SetIDList(IntPtr liste);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder ad, int boy);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string ad);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder klasor, int boy);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string klasor);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder arg, int boy);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string arg);
            void GetHotkey(out short tus);
            void SetHotkey(short tus);
            void GetShowCmd(out int goster);
            void SetShowCmd(int goster);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder yol, int boy, out int sira);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string yol, int sira);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string yol, uint ayrilmis);
            void Resolve(IntPtr pencere, uint bayrak);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string dosya);
        }

        public static void KisayolOlustur(string exe)
        {
            var k = (IShellLinkW)new KabukKisayolu();
            try
            {
                k.SetPath(exe);
                k.SetWorkingDirectory(Path.GetDirectoryName(exe));
                k.SetIconLocation(exe, 0);
                k.SetDescription("Kalıp çizme zinciri");
                ((System.Runtime.InteropServices.ComTypes.IPersistFile)k).Save(KisayolYolu, true);
            }
            finally { Marshal.FinalReleaseComObject(k); }
        }
    }

    /// <summary>Aynı işin önceki denemesi "Kalıp Sezonu" kuruluysa açılış kaydını ve kısayolunu kaldırır.</summary>
    internal static class Gocer
    {
        public static void EskiProgramiKaldir()
        {
            try
            {
                foreach (Process p in Process.GetProcessesByName("KalipSezonu"))
                {
                    try { p.Kill(); p.WaitForExit(5000); } catch { }
                    finally { p.Dispose(); }
                }
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                    if (k != null) k.DeleteValue("KalipSezonu", false);
                string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Kalıp Sezonu.lnk");
                if (File.Exists(lnk)) File.Delete(lnk);
            }
            catch (Exception ex) { Kayit.Yaz("Eski Kalıp Sezonu kaldırılamadı: " + ex.Message); }
        }
    }

    internal sealed class GuncellemeBilgisi
    {
        public string Surum = "";
        public long Boyut;
        public string Sha256 = "";
        public string Notlar = "";
    }

    /// <summary>Program içinden güncelleme: GitHub'daki surum.txt'ye bakar, yeni exe'yi indirir,
    /// boyut ve SHA-256 ile doğrular, kendini değiştirip yeniden açar.</summary>
    internal static class Guncelleme
    {
#if GUNCELLEME_DENE
        const string GitHub = "http://127.0.0.1:8123/";     // yalnız deneme derlemesinde
#else
        const string GitHub = "https://raw.githubusercontent.com/TheBurzzz/modelist/main/";
#endif
        const string SurumAdresi = GitHub + "surum.txt";
        const string ExeAdresi = GitHub + "Modelist-Kurulum.exe";

        static string Klasor { get { return Path.Combine(Depo.Klasor, "guncelleme"); } }

        sealed class Istemci : WebClient
        {
            readonly int sure;
            public Istemci(int ms) { sure = ms; }
            protected override WebRequest GetWebRequest(Uri adres)
            {
                WebRequest r = base.GetWebRequest(adres);
                r.Timeout = sure;
                var h = r as HttpWebRequest;
                if (h != null) { h.ReadWriteTimeout = sure; h.UserAgent = "Modelist/" + Program.Surum; }
                return r;
            }
        }

        static void Hazirla() { try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { } }

        public static GuncellemeBilgisi Kontrol()
        {
            try
            {
                Hazirla();
                string metin;
                using (var w = new Istemci(10000))
                {
                    w.Encoding = Encoding.UTF8;
                    metin = w.DownloadString(SurumAdresi + "?t=" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
                }
                var b = new GuncellemeBilgisi();
                foreach (string ham in metin.Split('\n'))
                {
                    string s = ham.Trim().TrimStart('\uFEFF');
                    int i = s.IndexOf('=');
                    if (i <= 0) continue;
                    string k = s.Substring(0, i).Trim(), v = s.Substring(i + 1).Trim();
                    if (k == "surum") b.Surum = v;
                    else if (k == "boyut") long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out b.Boyut);
                    else if (k == "sha256") b.Sha256 = v.ToLowerInvariant();
                    else if (k == "notlar") b.Notlar = v;
                }
                Version yeni, simdiki;
                if (!Version.TryParse(b.Surum, out yeni) || !Version.TryParse(Program.Surum, out simdiki)) return null;
                if (yeni <= simdiki || b.Sha256.Length != 64) return null;
                return b;
            }
            catch { return null; }
        }

        public static string Indir(GuncellemeBilgisi b)
        {
            Hazirla();
            Directory.CreateDirectory(Klasor);
            string yol = Path.Combine(Klasor, "Modelist-" + b.Surum + ".exe");
            if (File.Exists(yol)) File.Delete(yol);
            using (var w = new Istemci(60000))
                w.DownloadFile(ExeAdresi + "?t=" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture), yol);
            long boyut = new FileInfo(yol).Length;
            string ozet;
            using (var s = SHA256.Create())
            using (FileStream f = File.OpenRead(yol))
            {
                var sb = new StringBuilder();
                foreach (byte x in s.ComputeHash(f)) sb.Append(x.ToString("x2", CultureInfo.InvariantCulture));
                ozet = sb.ToString();
            }
            if ((b.Boyut > 0 && boyut != b.Boyut) || ozet != b.Sha256)
            {
                try { File.Delete(yol); } catch { }
                throw new Exception("İndirilen dosya doğrulanamadı. Birazdan tekrar dene.");
            }
            Kurulum.DeleteFileW(yol + ":Zone.Identifier");
            return yol;
        }

        /// <summary>İndirilen yeni sürüm "/guncelle eskiPid" ile açılır: eskisinin kapanmasını bekler, kendini yerine koyar, yeniden açar.</summary>
        public static int Uygula(int eskiPid)
        {
            try
            {
                if (eskiPid > 0)
                {
                    try { using (Process p = Process.GetProcessById(eskiPid)) p.WaitForExit(20000); } catch { }
                }
                string kaynak = Path.GetFullPath(Application.ExecutablePath);
                Exception son = null;
                for (int i = 0; i < 12; i++)
                {
                    try { File.Copy(kaynak, Kurulum.HedefExe, true); son = null; break; }
                    catch (Exception ex) { son = ex; Thread.Sleep(500); }
                }
                if (son != null) throw son;
                Kurulum.DeleteFileW(Kurulum.HedefExe + ":Zone.Identifier");
                Kurulum.AcilisaEkle(Kurulum.HedefExe);
                Kayit.Yaz("Güncellendi: " + Program.Surum);
                Kurulum.Ac(Kurulum.HedefExe, "/guncellendi");
                return 0;
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Güncelleme uygulanamadı: " + ex);
                MessageBox.Show("Güncelleme tamamlanamadı:\n\n" + ex.Message, Program.Ad, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                try { Kurulum.Ac(Kurulum.HedefExe, ""); } catch { }
                return 1;
            }
        }

        public static void SonraTemizle()
        {
            var t = new Thread(delegate ()
            {
                Thread.Sleep(5000);
                try { if (Directory.Exists(Klasor)) foreach (string f in Directory.GetFiles(Klasor)) try { File.Delete(f); } catch { } }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }
    }
}
