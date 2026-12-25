using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Modelist
{
    /// <summary>
    /// Telefondaki Modelist'e kayıtları gönderir. Telefon başka ağda olduğu için arada ntfy.sh durur; giden her şey karekodla
    /// telefona geçen anahtarla şifrelidir, arada duran içini göremez. Telefon eşleşmeden hiçbir şey gönderilmez.
    /// Uygulama açılınca telefon ister, buradan hemen gider; bakıldığı sürece değişiklikler de gider. Bakılmazken yirmi
    /// dakikada bir ve program kapanırken gider ki bilgisayar kapalıyken de telefonda son hâli görünsün.
    /// ntfy.sh mesajı on iki saat, dört bin harften uzun olduğu için dosya olarak gideni üç saat saklar. Aynı internet
    /// bağlantısından günde iki yüz elli mesaj alır ve Çıktı da oradan geçer; bu yüzden az mesaj gider.
    /// </summary>
    internal sealed class Telefon
    {
#if TELEFON_DENE
        const string Sunucu = "http://127.0.0.1:8124/";     // yalnız deneme derlemesinde
#else
        const string Sunucu = "https://ntfy.sh/";
#endif
        const int EnUzunMesaj = 4000, GundeEnCok = 120;
        static readonly TimeSpan Izleme = TimeSpan.FromSeconds(270);    // telefon bakıldıkça dört dakikada bir sorar
        const int SikSn = 180, SeyrekSn = 1200, IsikSn = 3;             // ışık yanıkken süreyi telefon kendi sayar

        readonly Action<Action> ekranda;
        readonly Func<DateTime?, string> hazirla;
        readonly Func<List<KeyValuePair<DateTime, IzinKaydi>>, bool> izinGeldi;

        /// <summary>Karekoddaki anahtar; daha hiç istenmediyse null.</summary>
        public Anahtar Anahtar { get; private set; }
        /// <summary>Bir telefon karekodu okuttu.</summary>
        public bool Bagli { get; private set; }
        public string Cihaz { get; private set; }
        /// <summary>Telefonun en son sorduğu an.</summary>
        public DateTime Gorusme { get; private set; }
        /// <summary>Değişince arayüz yenilensin.</summary>
        public Action Degisti = delegate { };

        DateTime izlemeSonu, sonDeneme, sayacGunu;
        DateTime enErken;           // gönderilemediyse bundan önce yeniden denenmez
        int hata;                   // arka arkaya gönderilemeyen
        bool kalipta, sonKalipta;   // ışık: şimdi ve son giden pakette
        bool acele;                 // telefona bakılıyorsa üç dakika beklenmez
        int gonderilen;             // bugün giden mesaj
        string sonGovde = "";       // telefona ulaşan son paketin gövdesi
        string sonMesaj = "";       // telefondan okunan son mesajın numarası
        volatile int dinleyen;      // süren dinlemenin numarası; değişince eskisi bırakır
        HttpWebRequest acik;

        /// <param name="ekrandaCalistir">Verileni arayüz iş parçacığında çalıştırır</param>
        /// <param name="paketHazirla">Verilen günden bugüne paketi yazar, gün verilmezse önceki kayıtlı günden; şu an gönderilmemesi gerekiyorsa null</param>
        /// <param name="izinler">Telefonda işaretlenen izinleri deftere geçirir; değişen bir şey olduysa true</param>
        public Telefon(Action<Action> ekrandaCalistir, Func<DateTime?, string> paketHazirla, Func<List<KeyValuePair<DateTime, IzinKaydi>>, bool> izinler)
        {
            ekranda = ekrandaCalistir;
            hazirla = paketHazirla;
            izinGeldi = izinler;
            Cihaz = "";
        }

        // ---------------------------------------------------------------- eşleştirme
        static string Dosya { get { return Path.Combine(Depo.Klasor, "telefon.txt"); } }

        /// <summary>Program açılınca: eşleşmiş telefon varsa dinlemeye başlar.</summary>
        public void Basla()
        {
            try
            {
                if (!File.Exists(Dosya)) return;
                foreach (string s in File.ReadAllLines(Dosya, Encoding.UTF8))
                {
                    int i = s.IndexOf('=');
                    if (i <= 0) continue;
                    string k = s.Substring(0, i).TrimStart('\uFEFF'), v = s.Substring(i + 1);
                    DateTime t;
                    if (k == "anahtar") Anahtar = Anahtar.Oku(v);
                    else if (k == "bagli") Bagli = v == "1";
                    else if (k == "cihaz") Cihaz = v;
                    else if (k == "sonmesaj") sonMesaj = v;
                    else if (k == "gorusme" && DateTime.TryParseExact(v, "yyyy'-'MM'-'dd HH':'mm", Defter.Inv, System.Globalization.DateTimeStyles.None, out t)) Gorusme = t;
                }
                if (Anahtar == null) Bagli = false;
                if (Bagli) Dinle();
            }
            catch (Exception ex) { Kayit.Yaz("Telefon kaydı okunamadı: " + ex.Message); }
        }

        void Kaydet()
        {
            try
            {
                if (Anahtar == null) { File.Delete(Dosya); return; }
                Directory.CreateDirectory(Depo.Klasor);
                File.WriteAllText(Dosya, "anahtar=" + Anahtar.Yazi + "\r\nbagli=" + (Bagli ? "1" : "0") + "\r\ncihaz=" + Cihaz + "\r\nsonmesaj=" + sonMesaj
                    + "\r\ngorusme=" + Gorusme.ToString("yyyy'-'MM'-'dd HH':'mm", Defter.Inv) + "\r\n", new UTF8Encoding(true));
            }
            catch (Exception ex) { Kayit.Yaz("Telefon kaydı yazılamadı: " + ex.Message); }
        }

        /// <summary>Karekod gösterilecek: anahtar yoksa üretir, telefonun okutmasını beklemeye başlar.</summary>
        public void Bekle()
        {
            if (Anahtar == null) { Anahtar = Anahtar.Yeni(); Kaydet(); }
            Dinle();
        }

        /// <summary>Karekod sayfasından okutulmadan çıkıldı.</summary>
        public void Bekleme() { if (!Bagli) Birak(); }

        /// <param name="haberVer">Telefon da bilsin; telefondan kaldırıldıysa gerekmez</param>
        public void BaglantiyiKaldir(bool haberVer = true)
        {
            Birak();
            if (Bagli && haberVer)
            {
                Anahtar a = Anahtar;
                ThreadPool.QueueUserWorkItem(delegate { try { Gonder(a, TelefonPaketi.Kaldirildi, 15000); } catch { } });
            }
            Anahtar = null;
            Bagli = false;
            Cihaz = sonGovde = sonMesaj = "";
            izlemeSonu = default(DateTime);
            Kaydet();
        }

        void Birak()
        {
            dinleyen++;
            HttpWebRequest a = acik;
            if (a != null) try { a.Abort(); } catch { }
        }

        // ---------------------------------------------------------------- telefonun istekleri
        static HttpWebRequest Istek(string adres, string yontem, int ms)
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
            var r = (HttpWebRequest)WebRequest.Create(Sunucu + adres);
            r.Method = yontem;
            r.UserAgent = "Modelist/" + Program.Surum;
            r.Timeout = r.ReadWriteTimeout = ms;
            r.ServicePoint.ConnectionLimit = 6;         // biri hep açık durur
            return r;
        }

        void Dinle()
        {
            Birak();
            int no = dinleyen;
            Anahtar a = Anahtar;
            string son = sonMesaj;
            new Thread(delegate ()
            {
                int bekle = 0;
                while (no == dinleyen)
                {
                    try
                    {
                        // Sunucu 45 saniyede bir yoklama satırı yollar; bir buçuk dakika ses çıkmazsa bağlantı kopmuştur.
                        // sched: telefon, izinleri bilgisayar kapalıysa beklesin diye üç gün sonraya da yazar; onlar şimdiden okunur.
                        HttpWebRequest r = Istek(a.TelefonKonusu + "/json?sched=1&since=" + (son.Length > 0 ? son : "10m"), "GET", 95000);
                        acik = r;
                        using (var y = (HttpWebResponse)r.GetResponse())
                        using (var o = new StreamReader(y.GetResponseStream(), Encoding.UTF8))
                        {
                            long sunucuSaati = 0;
                            string s;
                            while (no == dinleyen && (s = o.ReadLine()) != null)
                            {
                                bekle = 0;
                                long zaman;
                                long.TryParse(Alan(s, "time"), out zaman);
                                if (Alan(s, "event") != "message") { sunucuSaati = zaman; continue; }
                                bool bekletilen = zaman - sunucuSaati > Izleme.TotalSeconds, eski = bekletilen || sunucuSaati - zaman > Izleme.TotalSeconds;
                                if (!bekletilen) son = Alan(s, "id");      // bekletilen her bağlanışta yeniden gelir
                                TelefonIstegi istek = null;
                                try { istek = TelefonIstegi.Oku(a.Ac(Convert.FromBase64String(Alan(s, "message")))); } catch (Exception ex) { Kayit.Yaz("Telefonun isteği okunamadı: " + ex.Message); }
                                string mesaj = son;
                                if (istek != null) ekranda(delegate { if (no == dinleyen) IstekGeldi(istek, mesaj, eski); });
                            }
                        }
                    }
                    catch (Exception) { }           // internet yok ya da bağlantı kesildi: birazdan yeniden
                    if (no != dinleyen) return;
                    bekle = Math.Min(60, bekle == 0 ? 3 : bekle * 2);
                    Thread.Sleep(bekle * 1000);
                }
            }) { IsBackground = true, Name = "telefon" }.Start();
        }

        /// <summary>ntfy'nin tek satırlık cevabındaki bir alan. Beklenen değerlerde kaçış işareti yoktur.</summary>
        static string Alan(string satir, string ad)
        {
            Match m = Regex.Match(satir, "\"" + ad + "\":(?:\"([^\"]*)\"|([0-9]+))");
            return m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
        }

        void IstekGeldi(TelefonIstegi i, string mesaj, bool eski)
        {
            if (i.Kaldirdi)
            {
                Kayit.Yaz("Bağlantı telefondan kaldırıldı.");
                BaglantiyiKaldir(false);
                Degisti();
                return;
            }
            DateTime simdi = Saat.Simdi;
            bool yeni = !Bagli, izin = i.Izinler.Count > 0 && izinGeldi(i.Izinler);
            Bagli = true;
            sonMesaj = mesaj;
            Cihaz = i.Cihaz;
            if (yeni || !eski) Gorusme = simdi;
            if (i.Izliyor && !eski) izlemeSonu = simdi + Izleme;
            Kaydet();
            if (yeni) Kayit.Yaz("Telefon bağlandı: " + Cihaz);
            // Bilgisayar uyurken birikmiş isteklere cevap gerekmez, telefon açılınca yeniden sorar. İzin işlendiyse telefon bilsin.
            if (yeni || izin || !eski) Yolla(hazirla(i.Bende), simdi);
            Degisti();
        }

        // ---------------------------------------------------------------- gönderme
        /// <summary>Takvimden izin işaretlendi: telefona şu an bakılıyorsa hemen görünsün.</summary>
        public void Acele() { acele = true; }

        /// <summary>Saniyede bir çağrılır; vakti geldiyse ve bir şey değiştiyse gönderir.</summary>
        public void Tik(DateTime simdi, bool isik)
        {
            kalipta = isik;
            if (!Bagli) return;
            if (simdi < sonDeneme) sonDeneme = simdi;
            if (simdi < enErken && (enErken - simdi).TotalSeconds <= SeyrekSn) return;
            bool izleniyor = simdi < izlemeSonu;
            if ((simdi - sonDeneme).TotalSeconds < (!izleniyor ? SeyrekSn : acele || kalipta != sonKalipta ? IsikSn : SikSn)) return;
            sonDeneme = simdi;
            acele = false;
            if (simdi.Date != sayacGunu) { sayacGunu = simdi.Date; gonderilen = 0; }
            if (gonderilen >= GundeEnCok) return;
            string p = Kisa();
            if (p != null && TelefonPaketi.Govde(p) != sonGovde) Yolla(p, simdi);
        }

        /// <summary>İstenmeden giden paket: bugün ve önceki kayıtlı gün. Mesaja sığmazsa yalnız bugün; dosya olarak giden daha az saklanır.</summary>
        string Kisa(bool kapaniyor = false)
        {
            Func<DateTime?, string> al = b => { string h = hazirla(b); return h != null && kapaniyor ? TelefonPaketi.Kapanista(h) : h; };
            string p = al(null);
            return p != null && Convert.ToBase64String(Anahtar.Kapat(p)).Length > EnUzunMesaj ? al(Saat.Bugun) : p;
        }

        readonly object kilit = new object();
        string siradaki;
        Anahtar siradakiAnahtar;
        bool gonderiliyor;

        void Yolla(string paket, DateTime simdi)
        {
            if (paket == null || Anahtar == null) return;
            sonDeneme = simdi;
            sonKalipta = kalipta;
            lock (kilit)
            {
                siradaki = paket;
                siradakiAnahtar = Anahtar;
                if (gonderiliyor) return;       // giden bitince sonuncusu gider
                gonderiliyor = true;
            }
            ThreadPool.QueueUserWorkItem(delegate
            {
                while (true)
                {
                    string p;
                    Anahtar a;
                    lock (kilit)
                    {
                        p = siradaki;
                        a = siradakiAnahtar;
                        siradaki = null;
                        if (p == null) { gonderiliyor = false; return; }
                    }
                    // Anlık kopukluğa karşı üç kez; o arada yenisi hazırlandıysa o gider, bağlantı kaldırıldıysa hiçbiri
                    for (int i = 1; a == Anahtar; i++)
                    {
                        try
                        {
                            Gonder(a, p, 30000);
                            ekranda(delegate { sonGovde = TelefonPaketi.Govde(p); gonderilen++; hata = 0; enErken = default(DateTime); });
                            break;
                        }
                        catch (Exception ex)
                        {
                            string neden = ex.Message;
                            lock (kilit) if (siradaki != null) break;
                            if (i == 3) { ekranda(delegate { Gonderilemedi(neden); }); break; }
                            Thread.Sleep(4000);
                        }
                    }
                }
            });
        }

        /// <summary>İnternet yok ya da sunucunun günlük sınırı dolmuş: bir dakika sonra, olmadıkça arası açılarak yeniden denenir.</summary>
        void Gonderilemedi(string neden)
        {
            if (hata == 0) Kayit.Yaz("Telefona gönderilemedi: " + neden);
            int sn = Math.Min(SeyrekSn, 60 << Math.Min(hata, 5));
            hata++;
            enErken = Saat.Simdi.AddSeconds(sn);
            sonDeneme = enErken.AddSeconds(-SeyrekSn);
        }

        static void Gonder(Anahtar a, string paket, int ms)
        {
            byte[] zarf = a.Kapat(paket);
            string mesaj = Convert.ToBase64String(zarf);
            bool dosya = mesaj.Length > EnUzunMesaj;
            HttpWebRequest r = Istek(a.Konu, dosya ? "PUT" : "POST", ms);
            if (dosya) r.Headers["Filename"] = "k";
            byte[] v = dosya ? zarf : Encoding.ASCII.GetBytes(mesaj);
            r.ContentType = dosya ? "application/octet-stream" : "text/plain";
            r.ContentLength = v.Length;
            using (Stream s = r.GetRequestStream()) s.Write(v, 0, v.Length);
            using (r.GetResponse()) { }
        }

        /// <summary>Program ya da bilgisayar kapanıyor: son hâli gönderir, en çok üç saniye bekler.</summary>
        public void Kapan()
        {
            Birak();
            if (!Bagli) return;
            string p = Kisa(true);
            if (p == null) return;
            Anahtar a = Anahtar;
            var t = new Thread(delegate () { try { Gonder(a, p, 3000); } catch { } }) { IsBackground = true };
            t.Start();
            t.Join(3000);
        }
    }
}
