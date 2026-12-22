using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Modelist
{
    internal static class Program
    {
#if GUNCELLEME_DENE
        public const string Surum = "1.9.0";
#else
        public const string Surum = "3.2.0";
#endif
        public const string Ad = "Modelist";
        const string TekKopyaAdi = "Local\\Modelist_Tek";
        const string GosterAdi = "Local\\Modelist_Goster";

        [STAThread]
        static int Main(string[] args)
        {
            // Chrome'un açtığı kopya: eklentiyle program arasında aracı
            if (args.Length > 0 && args[0].StartsWith("chrome-extension://", StringComparison.OrdinalIgnoreCase)) return Kopru.Calistir();
            string komut = args.Length > 0 ? args[0].Trim().TrimStart('/', '-').ToLowerInvariant() : "";
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate (object s, ThreadExceptionEventArgs e) { Hata(e.Exception); };
            AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e) { Hata(e.ExceptionObject as Exception); };

#if ONIZLEME
            if (komut == "onizleme") return Onizleme.Calistir(args);
#endif
            try
            {
                if (komut == "kaldir") { Kurulum.Kaldir(); return 0; }
                if (komut == "guncelle")
                {
                    int pid;
                    int.TryParse(args.Length > 1 ? args[1] : "0", out pid);
                    return Guncelleme.Uygula(pid);
                }

                string buExe = Path.GetFullPath(Application.ExecutablePath);
                bool kuruluKopya = string.Equals(buExe, Path.GetFullPath(Kurulum.HedefExe), StringComparison.OrdinalIgnoreCase);
                if (!kuruluKopya)
                {
                    // İndirilen dosya: kendini yerine koyar, kısayol ve açılış ekler, kurulu kopyayı açar.
                    Kurulum.Kur(buExe);
                    Process.Start(new ProcessStartInfo(Kurulum.HedefExe, "") { UseShellExecute = false, WorkingDirectory = Depo.Klasor });
                    return 0;
                }

                bool ilk;
                using (var tek = new Mutex(true, TekKopyaAdi, out ilk))
                {
                    if (!ilk)
                    {
                        // Zaten açık: penceresini öne getirsin.
                        try { using (EventWaitHandle e = EventWaitHandle.OpenExisting(GosterAdi)) e.Set(); } catch { }
                        return 0;
                    }
                    var goster = new EventWaitHandle(false, EventResetMode.AutoReset, GosterAdi);
                    var pencere = new Pencere(Depo.Yukle(), komut == "arka", komut == "guncellendi");
                    var dinle = new Thread(delegate ()
                    {
                        while (true)
                        {
                            goster.WaitOne();
                            try { pencere.BeginInvoke(new Action(pencere.Goster)); } catch { }
                        }
                    });
                    dinle.IsBackground = true;
                    dinle.Start();
                    Application.Run(pencere);
                }
                return 0;
            }
            catch (Exception ex)
            {
                Hata(ex);
                return 1;
            }
        }

        static int hataAcik;

        public static void Hata(Exception ex)
        {
            Kayit.Yaz("BEKLENMEDİK HATA: " + ex);
            if (Interlocked.Exchange(ref hataAcik, 1) == 1) return;
            try { MessageBox.Show("Beklenmedik bir hata oldu:\n\n" + (ex != null ? ex.Message : "?"), Ad, MessageBoxButtons.OK, MessageBoxIcon.Error); }
            catch { }
            finally { Interlocked.Exchange(ref hataAcik, 0); }
        }
    }
}
