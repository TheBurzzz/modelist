using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;

namespace Modelist
{
    /// <summary>
    /// Önde hangi program, tarayıcıysa hangi site var. Yalnız program adına ve sitenin alan adına bakılır:
    /// sayfanın adresi, başlığı, yazılanlar ya da ekran görüntüsü kaydedilmez.
    /// </summary>
    internal sealed class Goz
    {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowExW(IntPtr ust, IntPtr sonra, string sinif, string ad);
        [DllImport("user32.dll")] static extern bool EnumWindows(PencereGez f, IntPtr p);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int n);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern void SwitchToThisWindow(IntPtr h, bool altTab);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint hak, bool miras, uint pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(IntPtr h, uint b, StringBuilder s, ref uint n);
        delegate bool PencereGez(IntPtr h, IntPtr p);

        sealed class Surec { public string Exe = "", Yol = "", Aciklama = ""; public DateTime Bakildi; }

        readonly Dictionary<uint, Surec> surecler = new Dictionary<uint, Surec>();
        readonly uint ben = (uint)Process.GetCurrentProcess().Id;
        readonly AdresOkuyucu adres = new AdresOkuyucu();
        bool? sonKalip;
        Yer sonInternet;

        /// <summary>En son bakılan pencere (Modelist'in kendisi değil) ve oyalanılan pencere.</summary>
        IntPtr sonPencere, oyalanan;
        string sonExe = "", oyalananExe = "";

        /// <summary>Son bakılan pencerede oyalanılıyor: indirilecek olan odur (sonradan tıklanan masaüstü ya da görev çubuğu değil).</summary>
        public void Oyalaniyor() { oyalanan = sonPencere; oyalananExe = sonExe; }

        /// <summary>Kapatılacak programın adı, cümledeki hâliyle: "Chrome'u".</summary>
        public string Kapanacak { get { return Taniyici.Belirt(oyalananExe); } }

        /// <summary>
        /// Kara listedeki yerin penceresini kapatır, içindeki bütün sekmelerle. Önce düzgünce; "çıkmak istiyor musunuz"
        /// diye sorup üç saniye sonra hâlâ açıksa programı durdurur.
        /// </summary>
        public void Kapat()
        {
            IntPtr h = oyalanan;
            string exe = oyalananExe;
            oyalanan = IntPtr.Zero;
            uint pid;
            if (h == IntPtr.Zero || GetWindowThreadProcessId(h, out pid) == 0 || pid == ben) return;
            PostMessageW(h, 0x0010, IntPtr.Zero, IntPtr.Zero);
            if (exe == "applicationframehost" || exe == "explorer") return;      // Windows'un ortak çerçevesi: durdurulmaz
            var t = new Thread(delegate ()
            {
                Thread.Sleep(3000);
                try
                {
                    uint p2;
                    if (!IsWindow(h) || !IsWindowVisible(h) || GetWindowThreadProcessId(h, out p2) == 0 || p2 != pid) return;
                    using (Process p = Process.GetProcessById((int)pid)) p.Kill();
                }
                catch (Exception ex) { Kayit.Yaz("Kapatılamadı: " + ex.Message); }
            });
            t.IsBackground = true;
            t.Start();
        }

        /// <summary>Oyalanılan pencereyi simge durumuna indirir. Kapatmaz, bir şey silinmez.</summary>
        public void SiteyiIndir()
        {
            try { if (oyalanan != IntPtr.Zero && IsWindowVisible(oyalanan) && !IsIconic(oyalanan)) ShowWindowAsync(oyalanan, 6); } catch { }
            oyalanan = IntPtr.Zero;
        }

        /// <summary>Önde Modelist'in kendisi var.</summary>
        public bool Kendisi { get; private set; }

        /// <summary>Öndeki yer; masa kilitliyse ya da belli değilse null.</summary>
        public Yer Bak()
        {
            Kendisi = false;
            IntPtr h = GetForegroundWindow();
            if (h == IntPtr.Zero || IsIconic(h)) return null;
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            if (pid == ben) { Kendisi = true; return null; }
            sonPencere = h;
            Surec s = SurecAl(pid);
            sonExe = s.Exe;
            if (s.Exe == "applicationframehost")
            {
                // Mağaza uygulamaları ortak bir çerçevede açılır; asıl program içindeki penceredir.
                IntPtr ic = FindWindowExW(h, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null);
                uint p2;
                if (ic != IntPtr.Zero && GetWindowThreadProcessId(ic, out p2) != 0 && p2 != pid) { s = SurecAl(p2); sonExe = "applicationframehost"; }
            }
            if (s.Exe.Length == 0 || s.Exe == "lockapp" || s.Exe == "logonui" || s.Exe.EndsWith(".scr", StringComparison.Ordinal)) return null;

            string baslik = "", site = "";
            bool internet = Taniyici.Tarayici(s.Exe, s.Yol), okunuyor = false;
            if (internet)
            {
                var sb = new StringBuilder(400);
                GetWindowTextW(h, sb, sb.Capacity);
                baslik = sb.ToString();
                site = adres.Site(h, baslik, out okunuyor);
            }
            Yer y = Taniyici.Bul(s.Exe, s.Yol, s.Aciklama, baslik, site, sonKalip);
            if (internet)
            {
                // Yeni sayfanın adresi bir an sonra okunacak: o ana kadar "Chrome" diye yazılmasın. Ama önceki yer
                // sosyal medya ya da oyunsa ona yakıştırılmaz: yalnız Chrome açılmış olabilir.
                if (okunuyor && sonInternet != null && !Tur.Oyalandi(sonInternet.Tur) && y.Tur == Tur.Is && y.Site) return sonInternet;
                sonInternet = y;
            }
            else sonInternet = null;
            if (y.Ad == Taniyici.Eleman) return new Yer(ElemanIsi(internet ? "" : s.Yol), Tur.Is);
            if (!Taniyici.OrtakGerber(s.Exe, s.Yol))
            {
                if (y.Ad == Taniyici.GerberKalip) sonKalip = true;
                else if (y.Ad == Taniyici.GerberPastal) sonKalip = false;
            }
            return y;
        }

        string elemanIsi;
        DateTime elemanKaydi, elemanBakildi;

        /// <summary>Eleman'da asorti mi, ölçü tablosu mu açık: Eleman'ın kendi yedek kaydına bakılır (yalnız okunur).</summary>
        string ElemanIsi(string exeYolu)
        {
            DateTime simdi = DateTime.UtcNow;
            if ((simdi - elemanBakildi).TotalSeconds >= 5)
            {
                elemanBakildi = simdi;
                try
                {
                    string kok = exeYolu.Length > 0 ? Path.GetDirectoryName(Path.GetDirectoryName(exeYolu)) : @"C:\AsortiAraci";
                    var f = new FileInfo(Path.Combine(kok ?? "", "yerel_kayit.json"));
                    if (f.Exists && f.LastWriteTimeUtc != elemanKaydi && f.Length < 40000000)
                    {
                        elemanKaydi = f.LastWriteTimeUtc;
                        // Eleman aynı anda yazabilsin diye paylaşımlı açılır.
                        using (var a = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                        using (var r = new StreamReader(a, Encoding.UTF8)) elemanIsi = Taniyici.ElemanIsi(r.ReadToEnd(), elemanIsi);
                    }
                }
                catch { }
            }
            return elemanIsi ?? Taniyici.AsortiOlcu;
        }

        Surec SurecAl(uint pid)
        {
            Surec s;
            DateTime simdi = DateTime.UtcNow;
            if (surecler.TryGetValue(pid, out s) && (simdi - s.Bakildi).TotalSeconds < 60) return s;
            if (surecler.Count > 200) surecler.Clear();
            string yol = YolAl(pid), exe = "";
            if (yol.Length > 0) exe = Path.GetFileNameWithoutExtension(yol).ToLowerInvariant();
            else
                try { using (Process p = Process.GetProcessById((int)pid)) exe = p.ProcessName.ToLowerInvariant(); } catch { }
            if (yol.EndsWith(".scr", StringComparison.OrdinalIgnoreCase)) exe += ".scr";
            string ac = "";
            if (s != null && s.Yol == yol) ac = s.Aciklama;
            else if (yol.Length > 0) try { ac = FileVersionInfo.GetVersionInfo(yol).FileDescription ?? ""; } catch { }
            surecler[pid] = s = new Surec { Exe = exe, Yol = yol, Aciklama = ac, Bakildi = simdi };
            return s;
        }

        static string YolAl(uint pid)
        {
            IntPtr p = OpenProcess(0x1000, false, pid);
            if (p == IntPtr.Zero) return "";
            try
            {
                var sb = new StringBuilder(1024);
                uint n = (uint)sb.Capacity;
                return QueryFullProcessImageNameW(p, 0, sb, ref n) ? sb.ToString() : "";
            }
            catch { return ""; }
            finally { CloseHandle(p); }
        }

        /// <summary>Gerber'in kalıp penceresini öne getirir. Açık değilse false.</summary>
        public bool KalibaDon()
        {
            IntPtr bulunan = IntPtr.Zero;
            PencereGez f = delegate (IntPtr h, IntPtr p)
            {
                if (!IsWindowVisible(h)) return true;
                uint pid;
                GetWindowThreadProcessId(h, out pid);
                if (SurecAl(pid).Exe != "sil2000") return true;
                var sb = new StringBuilder(200);
                if (GetWindowTextW(h, sb, sb.Capacity) == 0) return true;
                bulunan = h;
                return false;
            };
            try
            {
                EnumWindows(f, IntPtr.Zero);
                if (bulunan == IntPtr.Zero) return false;
                if (IsIconic(bulunan)) ShowWindow(bulunan, 9);
                // Windows, arkadaki programın pencere öne getirmesini bazen geri çevirir; o zaman Alt+Tab yolu.
                if (!SetForegroundWindow(bulunan)) try { SwitchToThisWindow(bulunan, true); } catch { }
                return true;
            }
            catch { return false; }
        }
    }

    /// <summary>
    /// Tarayıcının adres çubuğunu Windows'un erişilebilirlik yoluyla okur ve yalnız alan adını verir.
    /// Ayrı iş parçacığında çalışır; ekranı bekletmez. Okuyamazsa boş verir, o zaman pencere başlığına bakılır.
    /// </summary>
    internal sealed class AdresOkuyucu
    {
        readonly object kilit = new object();
        readonly AutoResetEvent uyan = new AutoResetEvent(false);
        Thread is_;
        IntPtr istenen;
        string istenenBaslik = "";
        DateTime istek;
        readonly AdresHafizasi hafiza = new AdresHafizasi();
        bool kapali, okundu;

        public string Site(IntPtr pencere, string baslik, out bool okunuyor)
        {
            okunuyor = false;
            lock (kilit)
            {
                if (kapali) return "";
                DateTime simdi = DateTime.UtcNow;
                bool yeni = pencere != istenen || baslik != istenenBaslik;
                if (yeni || (simdi - istek).TotalSeconds >= 3)
                {
                    istenen = pencere;
                    istenenBaslik = baslik;
                    istek = simdi;
                    if (is_ == null)
                    {
                        is_ = new Thread(Dongu) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
                        is_.SetApartmentState(ApartmentState.MTA);
                        is_.Start();
                    }
                    uyan.Set();
                }
                // Sayfa yeni değiştiyse eski siteyi yeni sayfaya yazma: önce okunsun (o arada başlığa bakılır).
                bool bekleniyor;
                string site = hafiza.Al(pencere.ToInt64(), baslik, out bekleniyor);
                okunuyor = bekleniyor && okundu;
                return site;
            }
        }

        void Dongu()
        {
            int hata = 0;
            while (true)
            {
                uyan.WaitOne();
                IntPtr h;
                string b;
                lock (kilit) { h = istenen; b = istenenBaslik; }
                string s = null;
                try { s = Oku(h); hata = 0; }
                catch (Exception ex)
                {
                    if (hata == 0) Kayit.Yaz("Adres okunamadı, başlığa bakılıyor: " + ex.GetType().Name + " " + ex.Message);
                    if (++hata >= 40 || ex is FileNotFoundException || ex is TypeLoadException || ex is BadImageFormatException)
                    {
                        Kayit.Yaz("Adres okuma kapatıldı.");
                        lock (kilit) kapali = true;
                        return;
                    }
                }
                lock (kilit)
                {
                    hafiza.Yaz(h.ToInt64(), b, s);
                    okundu = true;
                }
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        string Oku(IntPtr h) { return UiAdres.Oku(h); }
    }

    /// <summary>UI Automation ile konuşan tek yer.</summary>
    internal static class UiAdres
    {
        static IntPtr pencere;
        static AutomationElement cubuk;
        static DateTime arandi;
        static bool ilkYazildi;

        /// <summary>Alan adı; adres çubuğu bulunamadıysa ya da imleç oradaysa (yeni sekme, adres yazılırken) null.</summary>
        public static string Oku(IntPtr h)
        {
            if (h != pencere) { pencere = h; cubuk = null; arandi = DateTime.MinValue; }
            for (int deneme = 0; deneme < 2; deneme++)
            {
                if (cubuk == null)
                {
                    if ((DateTime.UtcNow - arandi).TotalSeconds < 10) return null;
                    arandi = DateTime.UtcNow;
                    int butce = 900;
                    cubuk = Bul(AutomationElement.FromHandle(h), 0, ref butce);
                    if (!ilkYazildi)
                    {
                        ilkYazildi = true;
                        Kayit.Yaz(cubuk != null ? "Adres çubuğu bulundu." : "Adres çubuğu bulunamadı, başlığa bakılıyor.");
                    }
                    if (cubuk == null) return null;
                }
                try
                {
                    if (cubuk.Current.HasKeyboardFocus) return null;
                    object v;
                    if (!cubuk.TryGetCurrentPattern(ValuePattern.Pattern, out v)) { cubuk = null; continue; }
                    return Taniyici.SiteAdi(((ValuePattern)v).Current.Value);
                }
                catch (ElementNotAvailableException) { cubuk = null; arandi = DateTime.MinValue; }
            }
            return null;
        }

        // Sayfanın içine girmeden (Document) yalnız tarayıcının kendi çubuklarında aranır; böylece hızlı kalır ve tarayıcıyı yormaz.
        static AutomationElement Bul(AutomationElement ust, int derinlik, ref int butce)
        {
            if (derinlik > 14) return null;
            TreeWalker w = TreeWalker.RawViewWalker;
            for (AutomationElement e = w.GetFirstChild(ust); e != null && butce > 0; e = w.GetNextSibling(e))
            {
                butce--;
                AutomationElement.AutomationElementInformation b = e.Current;
                ControlType t = b.ControlType;
                if (t == ControlType.Edit && AdresMi(b)) return e;
                if (t == ControlType.Document || t == ControlType.Edit || t == ControlType.Button || t == ControlType.TabItem || t == ControlType.Tab || t == ControlType.Text || t == ControlType.Image) continue;
                string c = b.ClassName ?? "";
                if (c.StartsWith("Chrome_RenderWidgetHost", StringComparison.Ordinal) || c.StartsWith("Intermediate D3D", StringComparison.Ordinal) || c.IndexOf("WebView", StringComparison.Ordinal) >= 0 || c.IndexOf("TabStrip", StringComparison.Ordinal) >= 0) continue;
                AutomationElement a = Bul(e, derinlik + 1, ref butce);
                if (a != null) return a;
            }
            return null;
        }

        static bool AdresMi(AutomationElement.AutomationElementInformation b)
        {
            if (b.ClassName == "OmniboxViewViews" || b.AutomationId == "urlbar-input" || b.AccessKey == "Ctrl+L") return true;
            string ad = (b.Name ?? "").ToLowerInvariant();
            return ad.StartsWith("adres", StringComparison.Ordinal) || ad.StartsWith("address", StringComparison.Ordinal) || ad.Contains("adres yaz") || ad.Contains("enter address");
        }
    }
}
