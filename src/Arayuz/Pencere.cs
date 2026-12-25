using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Modelist
{
    /// <summary>Tek küçük pencere. Kapatınca saatin yanında çalışmayı sürdürür. Kendiliğinden yalnız göz için açılır;
    /// öbür uyarılar sağ altta küçük bildirim olarak çıkar.</summary>
    internal sealed class Pencere : Form
    {
        const int En = 320, Boy = 460;

        public readonly Defter D;
        public readonly Sayac Sy;
        public readonly GozDefteri Gd = new GozDefteri();
        public readonly Eklenti Ek = new Eklenti();
        public readonly Telefon Tel;
        readonly Goz goz;
        readonly Nobetci nobetci = new Nobetci();
        readonly GelisBakici gelis = new GelisBakici();

        /// <summary>Kalıptan uzaklaşınca ekrana çıkan göz. Ne açıldığı ekranda yazmaz, yalnız raporda görünür.</summary>
        public bool GozAcik;
        public float K = 1f;
        public GuncellemeBilgisi YeniSurum;
        public string GuncellemeDurumu = "";

        readonly bool arkadaBasla;
        readonly List<Alan> alanlar = new List<Alan>();
        string uzerinde, basili;

        readonly BugunSayfa bugunSayfa;
        readonly TakvimSayfa takvimSayfa;
        readonly RaporSayfa raporSayfa;
        readonly AyarSayfa ayarSayfa;
        readonly KaraSayfa karaSayfa;
        readonly EklentiSayfa eklentiSayfa;
        readonly TelefonSayfa telefonSayfa;
        Sayfa sayfa, oncekiSayfa;

        readonly System.Windows.Forms.Timer saat;
        readonly NotifyIcon tepsi;
        readonly Icon yesilIsik, kirmiziIsik;
        readonly Bildirim bildirim, mola;
        readonly ToolTip ipucu = new ToolTip { InitialDelay = 500, ReshowDelay = 100 };

        public Pencere(Defter d, bool arka, bool guncellendi)
        {
            D = d;
            Sy = new Sayac(d);
            goz = new Goz(Ek);
            Tel = new Telefon(i => { try { BeginInvoke(i); } catch { } }, TelefonaPaket, IzinGeldi) { Degisti = Invalidate };
            arkadaBasla = arka;
            Depo.GozYukle(Gd, Saat.Bugun);

            bugunSayfa = new BugunSayfa(this);
            takvimSayfa = new TakvimSayfa(this);
            raporSayfa = new RaporSayfa(this);
            ayarSayfa = new AyarSayfa(this);
            karaSayfa = new KaraSayfa(this);
            eklentiSayfa = new EklentiSayfa(this);
            telefonSayfa = new TelefonSayfa(this);
            sayfa = bugunSayfa;
            bildirim = new Bildirim(this);
            mola = new Bildirim(this);

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            AutoScaleMode = AutoScaleMode.None;
            Text = Program.Ad;
            Icon = Resim.Simge;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Renk.Zemin;
            K = EkranOlcegi();
            ClientSize = new Size((int)Math.Round(En * K), (int)Math.Round(Boy * K));

            yazim = new TextBox { BorderStyle = BorderStyle.None, BackColor = Renk.Kart, ForeColor = Renk.Murekkep, Visible = false };
            yazim.PreviewKeyDown += delegate (object s, PreviewKeyDownEventArgs e) { if (e.KeyCode == Keys.Tab) e.IsInputKey = true; };
            yazim.KeyDown += YazimTus;
            yazim.LostFocus += delegate { YazimBitir(true, false); };
            Controls.Add(yazim);

            var menu = new ContextMenuStrip();
            menu.Items.Add("Aç", null, delegate { Goster(); });
            menu.Items.Add("Çıkış", null, delegate { cikiliyor = true; Close(); });
            using (Bitmap y = Resim.Isikli(SystemInformation.SmallIconSize, true)) yesilIsik = Icon.FromHandle(y.GetHicon());
            using (Bitmap k = Resim.Isikli(SystemInformation.SmallIconSize, false)) kirmiziIsik = Icon.FromHandle(k.GetHicon());
            tepsi = new NotifyIcon { Text = Program.Ad, Icon = kirmiziIsik, ContextMenuStrip = menu, Visible = true };
            tepsi.MouseClick += delegate (object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Goster(); };

            saat = new System.Windows.Forms.Timer { Interval = 200 };
            saat.Tick += delegate { Tik(); };
            saat.Start();

            if (guncellendi)
            {
                Guncelleme.SonraTemizle();
                sonDakika = Saat.Simdi;     // güncelleme yazısı okunsun, öbür haberler on saniye sonra
                bugunSayfa.Soyle("Modelist güncellendi.", "Sürüm " + Program.Surum, Renk.Vurgu, 20);
            }
        }

        // ================================================================ çizim
        protected override void OnPaint(PaintEventArgs e) { Boya(e.Graphics); }

        public void Boya(Graphics g)
        {
            alanlar.Clear();
            g.Clear(Renk.Zemin);
            var t = new Tuval(g, K, alanlar, uzerinde, basili);
            if (sayfa == ayarSayfa)
            {
                t.YuvarlakOk("geri", 27, 27, false, true, delegate { SayfaAc(oncekiSayfa ?? bugunSayfa); }, "Geri");
                t.Yaz("Ayarlar", 16f, Kalinlik.Yari, Renk.Murekkep, 46, 12, 200, 30);
            }
            else if (sayfa == karaSayfa || sayfa == eklentiSayfa || sayfa == telefonSayfa)
            {
                t.YuvarlakOk("geri", 27, 27, false, true, delegate { SayfaAc(ayarSayfa); }, "Geri");
                t.Yaz(sayfa == karaSayfa ? "Kara liste" : sayfa == eklentiSayfa ? "Chrome eklentisi" : "Telefon", 16f, Kalinlik.Yari, Renk.Murekkep, 46, 12, 200, 30);
            }
            else Sekmeler(t);
            sayfa.Ciz(t);
            if (Deneme != null)
            {
                // Deneme sürüyor: her sayfada görünür
                t.Kutu(0, 432, 320, 28, 0, Renk.UyariAcik);
                t.Cizgi(Renk.UyariCizgi, 1f, 0, 432, 320, 432);
                int kalan = Math.Max(0, (int)(Deneme.Value - Saat.Simdi).TotalSeconds);
                t.Yaz("Deneme, kaydedilmiyor  " + (kalan / 60) + ":" + (kalan % 60).ToString("00"), 12.5f, Kalinlik.Yari, Renk.Uyari, 16, 433, 220, 27);
                t.Bag("denemebitir", "Bitir", 12.5f, Renk.Murekkep, 304, 437, Hiza.Sag, DenemeBitir);
            }
        }

        void Sekmeler(Tuval t)
        {
            const float x = 16, y = 12, w = 252, h = 30;
            t.Kutu(x, y, w, h, 9, Renk.Oluk);
            Sayfa[] s = { bugunSayfa, takvimSayfa, raporSayfa };
            string[] ad = { "Bugün", "Takvim", "Rapor" };
            float d = (w - 6) / 3;
            for (int i = 0; i < 3; i++)
            {
                float sx = x + 3 + i * d;
                Sayfa hedef = s[i];
                bool secili = sayfa == hedef;
                string id = "sekme" + i;
                if (secili)
                {
                    t.Kutu(sx, y + 3.6f, d, h - 6, 7, Color.FromArgb(28, 16, 38, 44));
                    t.Kutu(sx, y + 3, d, h - 6, 7, Renk.Kart);
                }
                t.Yaz(ad[i], 12.5f, Kalinlik.Yari, secili ? Renk.Murekkep : t.Uzerinde(id) ? Renk.Vurgu : Renk.Soluk, sx, y, d, h, Hiza.Orta);
                if (!secili) t.Alan(id, sx, y, d, h, delegate { SayfaAc(hedef); });
            }
            // Ayarlar: üç sürgü
            Color c = t.Uzerinde("ayar") ? Renk.Vurgu : Renk.Soluk;
            for (int i = 0; i < 3; i++)
            {
                float yy = 21 + i * 6, tx = i == 1 ? 296 : 288;
                t.Cizgi(c, 1.6f, 282, yy, 302, yy);
                t.Daire(tx, yy, 2.9f, Renk.Zemin);
                t.Daire(tx, yy, 2.2f, c);
            }
            if (YeniSurum != null) t.Daire(303, 16, 3.6f, Renk.UyariCizgi);
            t.Alan("ayar", 276, 10, 34, 34, delegate { SayfaAc(ayarSayfa); }, YeniSurum != null ? "Ayarlar (güncelleme var)" : "Ayarlar");
        }

        public void SayfaAc(Sayfa s)
        {
            YazimBitir(true, false);
            if (s == ayarSayfa && sayfa != ayarSayfa && sayfa != karaSayfa && sayfa != eklentiSayfa && sayfa != telefonSayfa) oncekiSayfa = sayfa;
            sayfa.Kapandi();
            sayfa = s;
            uzerinde = basili = null;
            s.Acildi();
            Invalidate();
        }

        public void AyarAc() { SayfaAc(ayarSayfa); }
        public void KaraAc() { SayfaAc(karaSayfa); }
        public void EklentiAc() { SayfaAc(eklentiSayfa); }
        public void TelefonAc() { SayfaAc(telefonSayfa); }
        public void RaporAc() { SayfaAc(raporSayfa); raporSayfa.DonemSec(Donem.Hafta); Invalidate(); }
        public void GunRaporuAc(DateTime g) { SayfaAc(raporSayfa); raporSayfa.GunSec(g); Invalidate(); }
        public void BugunAc() { if (sayfa != bugunSayfa) SayfaAc(bugunSayfa); }
        public void TakvimAc(DateTime gun) { SayfaAc(takvimSayfa); takvimSayfa.Git(gun); Invalidate(); }

        // ================================================================ fare
        Alan Bul(Point p)
        {
            for (int i = alanlar.Count - 1; i >= 0; i--) if (alanlar[i].Yer.Contains(p)) return alanlar[i];
            return null;
        }

        void UzerindeBak(Point p)
        {
            Alan a = Bul(p);
            string id = a == null ? null : a.Id;
            Cursor = a == null || a.Tik == null ? Cursors.Default : Cursors.Hand;
            if (id == uzerinde) return;
            uzerinde = id;
            ipucu.SetToolTip(this, a == null || a.Ipucu == null ? "" : Sure.Sar(a.Ipucu, 56));
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e) { UzerindeBak(e.Location); base.OnMouseMove(e); }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (uzerinde != null) { uzerinde = null; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            YazimBitir(true, false);
            if (e.Button == MouseButtons.Left)
            {
                Alan a = Bul(e.Location);
                uzerinde = basili = a == null ? null : a.Id;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && basili != null)
            {
                Alan a = Bul(e.Location);
                string b = basili;
                basili = null;
                if (a != null && a.Id == b && a.Tik != null) a.Tik();
                Invalidate();
                Update();
                UzerindeBak(PointToClient(MousePosition));
            }
            base.OnMouseUp(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e) { sayfa.Tekerlek(e.Delta); base.OnMouseWheel(e); }

        // ================================================================ yazı alanı (tek kutu, tıklanan yere gelir)
        readonly TextBox yazim;
        Action<string> yazimKaydet;
        Action yazimSonra;
        string yazimIlk;
        public string Yazilan { get; private set; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

        public void Yazdir(string id, float x, float y, float w, float h, string deger, string ipucuYazi, int uzunluk, HorizontalAlignment hiza, Color arka, Action<string> kaydet, Action sonra)
        {
            YazimBitir(true, false);
            Yazilan = id;
            yazimKaydet = kaydet;
            yazimSonra = sonra;
            yazimIlk = deger ?? "";
            yazim.Font = Yazi.Al(13f * K, Kalinlik.Duz);
            yazim.TextAlign = hiza;
            yazim.MaxLength = uzunluk;
            yazim.BackColor = arka;
            yazim.Text = yazimIlk;
            int th = yazim.PreferredHeight;
            yazim.Bounds = new Rectangle((int)Math.Round(x * K), (int)Math.Round((y + h / 2) * K - th / 2f), (int)Math.Round(w * K), th);
            yazim.Visible = true;
            try { SendMessage(yazim.Handle, 0x1501, (IntPtr)1, ipucuYazi); } catch { }
            Activate();
            yazim.Focus();
            yazim.SelectAll();
            Invalidate();
        }

        public void YazimBitir(bool kaydet, bool sonrakine)
        {
            if (Yazilan == null) return;
            string s = yazim.Text.Trim();
            Action<string> k = yazimKaydet;
            Action son = yazimSonra;
            Yazilan = null;
            yazimKaydet = null;
            yazimSonra = null;
            yazim.Visible = false;
            if (kaydet && s != yazimIlk && k != null) { k(s); Depo.Kaydet(D); }
            if (sonrakine && son != null) son();
            Invalidate();
        }

        void YazimTus(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Tab) { e.Handled = e.SuppressKeyPress = true; YazimBitir(true, true); }
            else if (e.KeyCode == Keys.Escape) { e.Handled = e.SuppressKeyPress = true; YazimBitir(false, false); }
        }

        // ================================================================ zaman
        [StructLayout(LayoutKind.Sequential)]
        struct SonGiris { public uint Boy; public uint Zaman; }
        [DllImport("user32.dll")]
        static extern bool GetLastInputInfo(ref SonGiris s);

        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int tus);
        static readonly int[] FareDugmeleri = { 1, 2, 4, 5, 6 };

        readonly Dokunus dokunus = new Dokunus();
        TimeSpan bosta, sonGirdi;       // gerçekten dokunulmayalı, Windows en küçük girdiyi göreli geçen süre
        bool gerberde;          // az önce önde Gerber vardı
        int gerberTik;          // Gerber'de görülen tıklama
        DateTime? araBasi;      // Gerber açıkken masadan kalkılan an

        /// <summary>Klavye ve fareye gerçekten en son ne kadar önce dokunuldu. Her tıkta bir kez bakılır.</summary>
        TimeSpan BostaBak(DateTime simdi)
        {
            try
            {
                var s = new SonGiris { Boy = 8 };
                if (!GetLastInputInfo(ref s)) return TimeSpan.Zero;
                sonGirdi = TimeSpan.FromMilliseconds(Math.Max(0, unchecked(Environment.TickCount - (int)s.Zaman)));
                bool tiklandi = false;
                foreach (int d in FareDugmeleri) if (GetAsyncKeyState(d) != 0) tiklandi = true;
                if (tiklandi && gerberde && goz.Onde) gerberTik++;
                Point f = Cursor.Position;
                return dokunus.Bak(simdi, sonGirdi, s.Zaman, f.X, f.Y, tiklandi);
            }
            catch { return TimeSpan.Zero; }
        }

        DateTime sonKayit, sonGun, sonDakika;
        bool kayitGerek;

        void Tik()
        {
            DateTime simdi = Saat.Simdi;
            bosta = BostaBak(simdi);
            if (simdi.Date != sonGun)
            {
                bool ilk = sonGun == default(DateTime);
                sonGun = simdi.Date;
                if (!ilk) { GozKaydet(simdi.AddDays(-1)); nobetci.YeniGun(); bugunSayfa.YeniGun(); ayrilis.Unut(); uzakSn = 0; }
                if (GelisBakici.GunAc(D, simdi.Date) | KaraListe.GunAc(D, simdi.Date)) Depo.Kaydet(D);
                Invalidate();
            }
            GozTik(simdi);
            Tel.Tik(simdi, Kalipta);
            if (kayitGerek && ((simdi - sonKayit).TotalSeconds >= 30 || simdi < sonKayit)) { kayitGerek = false; sonKayit = simdi; Depo.Kaydet(D); }

            bugunSayfa.Tik(simdi);
            if (Deneme != null)
            {
                if (simdi >= Deneme.Value || simdi.Date != denemeGunu) DenemeBitir();
                else if (Visible) Invalidate();
            }
            bildirim.Bak(simdi);

            if ((simdi - sonDakika).TotalSeconds >= 10 || simdi < sonDakika)
            {
                sonDakika = simdi;
                // Yazı yazarken, göz açıkken ve denemede araya girilmez.
                if (Deneme == null && Yazilan == null && !GozAcik) Uyarilar(simdi);
                BaslikYaz();
                if (Visible) Invalidate();
            }
        }

        void Uyarilar(DateTime simdi)
        {
            if (HedefPlani.Ayarla(D, simdi.Date)) Degisti();
            if (Izin.Var(D, simdi)) return;
            bool basinda = bosta.TotalSeconds < 60;
            string kod = Hatirlatici.Bak(D, simdi, basinda, uzakSn);
            Gun g = D.Al(simdi);
            bool haber = D.HedefHaber.Length > 0 && basinda && (D.HedefHaber == "ilk" || (g != null && g.Gelis > 0 && Zincir.Zorunlu(D, simdi)));
            if (kod == null && !haber) return;
            if (haber && (kod == null || kod == Hatirlatici.Sabah)) bugunSayfa.HedefSoyle();
            else bugunSayfa.Hatirlat(kod, uzakSn);
            Depo.Kaydet(D);
            HaberVer(kod == Hatirlatici.Sabah || haber ? 30 : 15);
        }

        /// <summary>Ana sayfadaki haberi sağ altta küçük bildirimle duyurur. Pencere açıksa yanında durur, onu öne getirmez.</summary>
        void HaberVer(int saniye)
        {
            if (bugunSayfa.Haber == null) return;
            bildirim.Goster(bugunSayfa.Haber, saniye, Engeller(true));
            Invalidate();
        }

        Rectangle[] Engeller(bool molaDa)
        {
            var l = new List<Rectangle>();
            if (Visible && WindowState != FormWindowState.Minimized) l.Add(Bounds);
            if (molaDa && mola.Visible) l.Add(mola.Bounds);
            return l.ToArray();
        }

        // ================================================================ göz
        DateTime gozSaati, gozKaydi;
        bool basinda, gozDegisti, gizliydi;
        int uzakSn;         // kalıptan sonra bilgisayarda başka yerde geçen süre
        static readonly TimeSpan OgleSuresi = TimeSpan.FromMinutes(30);

        public bool OgleArasi(DateTime t) { return t.TimeOfDay >= D.Ogle && t.TimeOfDay < D.Ogle + OgleSuresi; }

        /// <summary>İşte ve çalışma saatinde: geldi, öğle arası değil, iş sonu olmadı.</summary>
        bool Mesai(DateTime t)
        {
            Gun g = D.Al(t);
            return g != null && g.Gelis > 0 && Zincir.Zorunlu(D, t) && t.TimeOfDay < D.IsSonu && !OgleArasi(t);
        }

        readonly Ayrilis ayrilis = new Ayrilis();
        bool kalipOndeydi;

        /// <summary>
        /// Bugün kalıpta geçen süre, ekranda göründüğü hâliyle: kısa ayrılışta saymayı sürdürür, dönülmezse o kadar geri gider.
        /// Halka ancak kalıba dönülünce kapanır.
        /// </summary>
        public int BugunSn
        {
            get
            {
                int sn = D.Saniye(Saat.Bugun), hepsi = sn + ayrilis.Bekleyen, hedef = D.HedefOf(Saat.Bugun);
                return sn < hedef ? Math.Min(hepsi, hedef - 1) : hepsi;
            }
        }

        /// <summary>Her saniye öndeki yere bakar: süreyi sayar, günlüğe işler, gerekirse gözü açar.</summary>
        void GozTik(DateTime simdi)
        {
            int sn = (int)(simdi - gozSaati).TotalSeconds;
            if (sn == 0) return;
            if (sn < 0 || sn > 90) { gozSaati = simdi; basinda = false; Isik(false); return; }
            gozSaati = gozSaati.AddSeconds(sn);

            if (Deneme == null && Izin.Var(D, simdi)) { basinda = false; Isik(false); return; }      // başındaki o değil, ne yaptığına bakılmaz
            if (gelis.Bak(D, simdi, bosta, Gd.IlkGorulen(simdi))) { sonDakika = default(DateTime); kayitGerek = true; }
            Gun bugun = D.Al(simdi);
            if (Deneme == null && (bugun == null || bugun.Gelis == 0)) { basinda = false; Isik(false); return; }     // bilgisayar açık ama daha gelmedi

            Yer y = goz.Bak();
            char t;
            if (y != null && D.Turler.TryGetValue(y.Ad, out t)) y = new Yer(y.Ad, t, y.Site, y.Alan);
            if (y != null && KaraListe.Var(D, y.Alan)) y = new Yer(y.Ad, Tur.Oyun, true, y.Alan);
            gerberde = y != null && Taniyici.GerberMi(y);
            bool kalipOnde = y != null && y.Tur == Tur.Kalip;
            // Kalıptan çıkmak ve dönmek, Alt+Tab'la da olsa, masada biri olduğunu gösterir.
            if (kalipOnde != kalipOndeydi && sonGirdi.TotalSeconds < 3) { dokunus.Dokunuldu(simdi); bosta = TimeSpan.Zero; }
            kalipOndeydi = kalipOnde;
            // Gerber'de fareyi oynatmak yetmez, tıklamak gerekir. Gerber yönetici olarak açıldıysa Windows tıklamayı göstermez;
            // o zaman farenin oynaması da sayılır.
            TimeSpan durgun = gerberde && gerberTik >= 3 ? dokunus.Tiklamasiz : bosta;
            if (araBasi != null && (gerberde ? durgun : bosta).TotalSeconds < 5) AradanDondu(simdi);
            bool mesai = Deneme != null || (simdi >= hosgoru && Mesai(simdi));

            bool kapaliydi = Zincir.Halka(D, simdi);
            foreach (Bakis b in ayrilis.Bak(new Bakis { An = simdi, Saniye = sn, Yer = y, Durgun = durgun, Mesai = mesai })) GuneYaz(b);
            Isik(ayrilis.Kalipta);
            if (Visible && Kalipta) Invalidate();
            if (!kapaliydi && Zincir.Halka(D, simdi))
            {
                Depo.Kaydet(D);
                bugunSayfa.HalkaKapandi();
                HaberVer(12);
            }
            if (goz.Kendisi) return;
            if (y != null && (araBasi != null || durgun >= Taniyici.BosSiniri(y))) y = null;
            if (y != null && Tur.Oyalandi(y.Tur)) goz.Oyalaniyor();

            switch (nobetci.Bak(simdi, sn, y, mesai && Yazilan == null, (int)Math.Min(86400, durgun.TotalSeconds)))
            {
                case NobetIsi.Indir:
                    bool sekme = goz.SiteyiIndir(y != null && y.Tur == Tur.Oyun);
                    IndirdiKapatti(sekme ? "Sekmeyi kapattım." : "Pencereyi indirdim.", sekme);
                    break;
                case NobetIsi.Kapat:
                    string ne = goz.Kapanacak;
                    goz.Kapat();
                    IndirdiKapatti(char.ToUpper(ne[0], Defter.Tr) + ne.Substring(1) + " kapattım.", true);
                    break;
                case NobetIsi.IsineDon:
                    bugunSayfa.IsineDon();
                    HaberVer(10);
                    break;
                case NobetIsi.Mola:
                    bugunSayfa.Soyle("1 saattir çiziyorsun, güzel.", "5 dakika kalk: su iç, esne, uzağa bak. Telefon dinlendirmiyor.", Renk.Vurgu, 300);
                    mola.Goster(bugunSayfa.Haber, 0, Engeller(false));      // çarpıya basılana kadar durur
                    Invalidate();
                    break;
                case NobetIsi.GozuAc: GozuAc(); break;
                case NobetIsi.KasCat: Ortala(); break;
                case NobetIsi.GozuKapat: GozuKapat(); break;
            }
            if (gozDegisti && ((simdi - gozKaydi).TotalSeconds >= 60 || simdi < gozKaydi)) GozKaydet(simdi);
        }

        /// <summary>Bir bakışı günün süresine ve gözün günlüğüne işler.</summary>
        void GuneYaz(Bakis b)
        {
            Yer y = b.Yer;
            if (Sy.Tik(b.An, b.Saniye, b.Kalip, b.Durgun))
            {
                kayitGerek = true;
                // İki dakikadır tıklanmamış, o süre silindi: günün şeridinden de silinir
                if (!b.Kalip) { araBasi = b.An - b.Durgun; Gd.GeriAl(araBasi.Value); gozDegisti = true; }
            }
            if (b.Kalip) uzakSn = 0;
            else if (y != null && b.Durgun.TotalSeconds < 60) uzakSn += b.Saniye;

            if (y == null || araBasi != null || b.Durgun >= Taniyici.BosSiniri(y))
            {
                if (basinda && y != null) { Gd.GeriAl(b.An - b.Durgun); gozDegisti = true; }
                basinda = false;
                return;
            }
            basinda = true;
            // Öğle arası, iş sonrası ve tatil onundur: orada yalnız iş yazılır.
            if (b.Kalip || y.Tur == Tur.Is || b.Mesai) { Gd.Isle(b.An, b.Saniye, y); gozDegisti = true; }
            // Eleman hangi araçta olduğunu ilk değişiklikte yazar; o ana kadarki süre de o işindir.
            if (y.Ad == Taniyici.Asorti || y.Ad == Taniyici.Olcu) Gd.Birlestir(b.An, Taniyici.AsortiOlcu, y);
        }

        /// <summary>Gerber açıkken verilen aradan dönüldü: beş dakikadan uzunsa sayılmadığı ana ekranda bir süre yazar.</summary>
        void AradanDondu(DateTime simdi)
        {
            int dk = (int)Math.Round((simdi - araBasi.Value).TotalMinutes);
            bool bugun = araBasi.Value.Date == simdi.Date;
            araBasi = null;
            if (bugun && dk >= 5 && Deneme == null) bugunSayfa.Soyle(Sure.Uzun(dk * 60) + " ara verdin.", "Kalıba yazılmadı.", Renk.Murekkep, 90);
        }

        /// <param name="kapandi">Pencere inmedi; sekme ya da program kapandı</param>
        void IndirdiKapatti(string baslik, bool kapandi)
        {
            nobetci.Dondu(kapandi);
            GozuKapat();
            bugunSayfa.Soyle(baslik, goz.KalibaDon() ? "Kalıba dön, kaldığın yerden sür." : "Gerber'de kalıbı aç, gerisi gelir.", Renk.Uyari, 60);
            HaberVer(8);
        }

        // ---------------------------------------------------------------- izin
        /// <summary>Takvimden: günü izinli yapar, kaldırır ya da o günkü kayıtları siler (IzinKaydi'ndaki durumlar).</summary>
        public void IzinSec(DateTime gun, int durum)
        {
            IzinUygula(gun, new IzinKaydi { Durum = durum, An = Izin.An(D, gun, Saat.Simdi) });
            Tel.Acele();
            Degisti();
        }

        /// <summary>Telefonda işaretlenenler. Ekranda haber çıkmaz: bilgisayarın başında başkası olabilir.</summary>
        bool IzinGeldi(List<KeyValuePair<DateTime, IzinKaydi>> l)
        {
            bool degisti = false;
            foreach (KeyValuePair<DateTime, IzinKaydi> i in l)
            {
                if (!Izin.Yeni(D, i.Key, i.Value)) continue;
                IzinUygula(i.Key, i.Value);
                Kayit.Yaz("Telefondan: " + i.Key.ToString("dd.MM.yyyy") + (i.Value.Durum == IzinKaydi.Yok ? " izni kalktı" : " izinli"));
                degisti = true;
            }
            if (degisti) Degisti();
            return degisti;
        }

        void IzinUygula(DateTime gun, IzinKaydi k)
        {
            DenemeBitir();
            Depo.GozYukle(Gd, gun);
            Izin.Sonuc s = Izin.Uygula(D, Gd, gun, k);
            bool bugunku = gun == Saat.Bugun;
            if (bugunku)
            {
                // Gün ortasında başladı ya da bitti: yarım kalmış hiçbir şey sürmesin
                Isik(false);
                GozuKapat();
                nobetci.YeniGun();
                Sy.Unut();
                ayrilis.Unut();
                araBasi = null;
                uzakSn = 0;
                basinda = false;
                bugunSayfa.MesajSil();
                bildirim.Hide();
                mola.Hide();
            }
            if (s == Izin.Sonuc.KayitSilindi || (bugunku && gozDegisti))
            {
                if (bugunku) gozDegisti = false;
                Depo.GozKaydet(Gd, gun);
            }
        }

        /// <summary>Telefona gidecek kayıtlar. Deneme sürerken null: denenenler gerçek kayıt değildir.</summary>
        /// <param name="bas">Bu günden bugüne; verilmezse önceki kayıtlı günden</param>
        string TelefonaPaket(DateTime? bas)
        {
            if (Deneme != null) return null;
            DateTime simdi = Saat.Simdi, b = simdi.Date;
            if (bas != null) b = bas.Value;
            else foreach (var g in D.Gunler) if (g.Key < simdi.Date && (g.Value.Gelis > 0 || g.Value.Saniye > 0)) b = g.Key;
            for (DateTime ay = Rapor.AyBasi(b < Depo.IlkGoz ? Depo.IlkGoz : b); ay <= simdi; ay = ay.AddMonths(1)) Depo.GozYukle(Gd, ay);
            return TelefonPaketi.Hazirla(D, Gd, simdi, b, Kalipta, BugunSn);
        }

        void GozKaydet(DateTime simdi)
        {
            if (!gozDegisti) return;
            gozDegisti = false;
            gozKaydi = simdi;
            Depo.GozKaydet(Gd, simdi);
        }

        /// <summary>On saniyedir uzakta: göz baktığı ekranın ortasına geçer.</summary>
        void Ortala()
        {
            oncekiYer = Location;
            Rectangle a = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(a.Left + (a.Width - Width) / 2, a.Top + (a.Height - Height) / 2);
        }
        Point? oncekiYer;

        /// <summary>Kaş ve bu gidişte geçen süre (göz ekranı için).</summary>
        public bool KasCatik { get { return nobetci.KasCatik; } }
        public int BuGidis { get { return nobetci.BuGidis; } }
        /// <summary>Geri sayımın sonunda kapanacak program ("Chrome'u"); yalnız pencere inecekse null.</summary>
        public string Kapanacak { get { return nobetci.Kapatacak ? goz.Kapanacak : null; } }
        /// <summary>Geri sayımın sonunda ne olacağı.</summary>
        public string NeOlacak { get { return nobetci.Kapatacak ? goz.Kapanacak + " kapatacağım." : goz.SekmeBelli ? "sekmeyi kapatacağım." : "pencereyi indireceğim."; } }

        void GozuAc()
        {
            GozAcik = true;
            D.AlYadaAc(Saat.Bugun).GozSayisi++;
            Depo.Kaydet(D);
            gizliydi = !Visible || WindowState == FormWindowState.Minimized;
            BugunAc();
            SessizGoster();
            try { SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x0013); } catch { }     // işe dönene kadar üstte kalsın
            saat.Interval = 40;
        }

        // ---------------------------------------------------------------- deneme
        /// <summary>Denemenin biteceği an; deneme yoksa null.</summary>
        public DateTime? Deneme;
        string denemeDefteri;
        GozGunu denemeGozu;
        DateTime denemeGunu, hosgoru;

        /// <summary>On dakika her şey gerçekteki gibi çalışır; bitince kayıtlar eski hâline döner.</summary>
        public void DenemeBasla()
        {
            if (Deneme != null) return;
            DateTime simdi = Saat.Simdi;
            Depo.Kaydet(D);
            gozDegisti = true;
            GozKaydet(simdi);
            denemeDefteri = D.Yaz();
            denemeGunu = simdi.Date;
            GozGunu g = Gd.Al(simdi);
            denemeGozu = g == null ? null : g.Kopya();
            Depo.Dondur = true;
            Deneme = simdi.AddMinutes(10);
            nobetci.YeniGun();
            BugunAc();
            bugunSayfa.Soyle("Deneme başladı.", "Şimdi bir sosyal medya sitesi aç.", Renk.Vurgu, 600);
            Invalidate();
        }

        public void DenemeBitir()
        {
            if (Deneme == null) return;
            DateTime simdi = Saat.Simdi;
            Deneme = null;
            GozuKapat();
            D.KayitlariAl(Defter.Oku(denemeDefteri));
            Gd.Koy(denemeGunu, denemeGozu);
            denemeDefteri = null;
            denemeGozu = null;
            Depo.Dondur = false;
            nobetci.YeniGun();
            Sy.Unut();
            ayrilis.Unut();
            hosgoru = simdi.AddSeconds(30);
            Depo.Kaydet(D);
            Depo.GozKaydet(Gd, denemeGunu);
            BugunAc();
            bugunSayfa.Soyle("Deneme bitti.", "Kayıtların eski hâline döndü. Açtığın siteyi kapat.", Renk.Vurgu, 60);
            BaslikYaz();
            Invalidate();
        }

        void GozuKapat()
        {
            if (!GozAcik) return;
            GozAcik = false;
            saat.Interval = 200;
            if (oncekiYer != null) { Location = oncekiYer.Value; oncekiYer = null; }
            try { SetWindowPos(Handle, (IntPtr)(-2), 0, 0, 0, 0, 0x0013); } catch { }
            if (gizliydi) Hide();
            // Kalıba döndüyse bir söz: azar değil, dönüş kutlanır.
            if (Kalipta) { bugunSayfa.Soyle("Döndün.", "Kalıp kaldığı yerden sürüyor.", Renk.Vurgu, 20); if (gizliydi) HaberVer(4); }
            Invalidate();
        }

        /// <summary>Gözdeki düğme: Gerber'in kalıp penceresini öne getirir.</summary>
        public void KalibaDon()
        {
            if (GozAcik)
            {
                nobetci.Dondu(goz.SiteyiIndir(false));
            }
            if (goz.KalibaDon())
            {
                GozuKapat();
                bugunSayfa.MesajSil();
                return;
            }
            gizliydi = false;
            GozuKapat();
            bugunSayfa.Soyle("Gerber'de kalıp açık değil.", "Önce Gerber'de kalıbı aç.", Renk.Murekkep, 30);
        }

        /// <summary>Bugünün süresi, notları ve gözün bugünkü günlüğü silinir. İşe geliş durur.</summary>
        public void GunuSifirla()
        {
            Gun g = D.Al(Saat.Bugun);
            int gelisDk = g == null ? 0 : g.Gelis;
            bool izinli = g != null && g.Izinli;
            Sy.GunuSifirla(Saat.Simdi);
            if (gelisDk > 0) D.AlYadaAc(Saat.Bugun).Gelis = gelisDk;
            if (izinli) D.AlYadaAc(Saat.Bugun).Izinli = true;
            Gd.GunuSil(Saat.Bugun);
            ayrilis.Unut();
            gozDegisti = true;
            GozKaydet(Saat.Simdi);
        }

        public void TurSec(YerSuresi y, char tur)
        {
            D.Turler[y.Ad] = tur;
            foreach (GozGunu g in Gd.Gunler.Values)
                foreach (YerSuresi s in g.Yerler) if (s.Ad == y.Ad && s.Site == y.Site) s.Tur = tur;
            gozDegisti = true;
            Degisti();
        }

        void BaslikYaz()
        {
            int sn = BugunSn;
            string s = sn >= 60 ? Sure.Kisa(sn) + " · " + Program.Ad : Program.Ad;
            if (Text != s) Text = s;
            string z = Program.Ad + (Kalipta ? " · kalıbı sayıyor" : Izin.Var(D, Saat.Bugun) ? " · bugün izinli" : " · kalıbı saymıyor") + (sn >= 60 ? " · " + Sure.Uzun(sn) : "") + " · zincir " + Zincir.Say(D, Saat.Bugun) + " gün";
            if (tepsi.Text != z) tepsi.Text = z;
        }

        /// <summary>Kalıp şu an sayılıyor: çizim penceresinde ya da ayrılalı bir dakika olmadı.</summary>
        public bool Kalipta { get; private set; }

        /// <summary>Saatin yanındaki simgenin ışığı: kalıp sayılıyorsa yeşil, sayılmıyorsa kırmızı.</summary>
        void Isik(bool say)
        {
            if (say == Kalipta) return;
            Kalipta = say;
            tepsi.Icon = say ? yesilIsik : kirmiziIsik;
            BaslikYaz();
            Invalidate();
        }

        public void Degisti()
        {
            Depo.Kaydet(D);
            BaslikYaz();
            Invalidate();
        }

        // ================================================================ pencere
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr sonra, int x, int y, int cx, int cy, uint f);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int b);

        static float EkranOlcegi()
        {
            try { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return Math.Max(1f, g.DpiX / 96f); }
            catch { return 1f; }
        }

        bool sessiz, cikiliyor, tutamacHazir, basladi;
        protected override bool ShowWithoutActivation { get { return sessiz; } }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // Windows 11: başlık çubuğu pencerenin rengini alsın. Eskilerde etkisiz.
            try { int c = ColorTranslator.ToWin32(Renk.Zemin); DwmSetWindowAttribute(Handle, 35, ref c, 4); } catch { }
        }

        protected override void SetVisibleCore(bool value)
        {
            if (!tutamacHazir)
            {
                tutamacHazir = true;
                if (arkadaBasla)
                {
                    if (!IsHandleCreated) CreateHandle();
                    value = false;
                    BeginInvoke(new Action(Basla));
                }
                else Konumla();
            }
            base.SetVisibleCore(value);
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); Basla(); }

        void Basla()
        {
            if (basladi) return;
            basladi = true;
            BaslikYaz();
            GuncellemeyeBak();
            if (EklentiKurulum.Hazir) { EklentiKurulum.Hazirla(); Ek.Basla(); }
            Tel.Basla();
        }

        /// <summary>Son bırakılan yer; yoksa ya da ekran dışında kaldıysa sağ alt köşe.</summary>
        void Konumla()
        {
            Rectangle a = Screen.PrimaryScreen.WorkingArea;
            var p = new Point(a.Right - Width - (int)(14 * K), a.Bottom - Height - (int)(14 * K));
            string[] s = D.Konum.Split(',');
            int x, y;
            if (s.Length == 2 && int.TryParse(s[0], out x) && int.TryParse(s[1], out y))
            {
                var r = new Rectangle(x, y, Width, Height);
                foreach (Screen e in Screen.AllScreens)
                    if (e.WorkingArea.Contains(r)) { p = r.Location; break; }
            }
            Location = p;
        }

        protected override void OnResizeEnd(EventArgs e)
        {
            // Pencere elle taşındı: yerini hatırla.
            if (WindowState == FormWindowState.Normal && !GozAcik) { D.Konum = Location.X + "," + Location.Y; Depo.Kaydet(D); }
            base.OnResizeEnd(e);
        }

        public void Goster()
        {
            bildirim.Hide();
            if (!Visible) { Konumla(); Show(); if (sayfa == telefonSayfa) sayfa.Acildi(); }
            mola.Cekil(Engeller(false));
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            TopMost = true;
            Activate();
            TopMost = false;
            Invalidate();
        }

        /// <summary>Hatırlatma: pencere öne gelir ama yazdığın yerden odağı almaz, ses çıkarmaz.</summary>
        void SessizGoster()
        {
            sessiz = true;
            try
            {
                if (!Visible) { Konumla(); Show(); }
                if (WindowState == FormWindowState.Minimized) ShowWindow(Handle, 4);
                const uint f = 0x0001 | 0x0002 | 0x0010;
                SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, f);
                SetWindowPos(Handle, (IntPtr)(-2), 0, 0, 0, 0, f);
            }
            catch (Exception ex) { Kayit.Yaz("Hatırlatma gösterilemedi: " + ex.Message); }
            finally { sessiz = false; }
            Invalidate();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            YazimBitir(true, false);
            if (!cikiliyor && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                if (GozAcik)
                {
                    nobetci.Kapatti(Saat.Simdi);
                    gizliydi = true;
                    GozuKapat();
                    return;
                }
                Hide();
                sayfa.Kapandi();
                if (!D.TepsiBilgisi)
                {
                    D.TepsiBilgisi = true;
                    Depo.Kaydet(D);
                    try { tepsi.ShowBalloonTip(6000, "Modelist saatin yanında", "Günü izlemeye ve hatırlatmaya devam eder. Kapatmak için simgeye sağ tıkla, Çıkış.", ToolTipIcon.None); } catch { }
                }
                return;
            }
            saat.Stop();
            DenemeBitir();
            Depo.Kaydet(D);
            GozKaydet(Saat.Simdi);
            Ek.Dur();
            Tel.Kapan();
            bildirim.Dispose();
            mola.Dispose();
            tepsi.Visible = false;
            tepsi.Dispose();
            base.OnFormClosing(e);
        }

        // ================================================================ güncelleme
        bool guncelleniyor;

        readonly AutoResetEvent guncellemeSor = new AutoResetEvent(false);

        /// <summary>Ayarlar açılınca yeni sürüm var mı diye hemen bakılır.</summary>
        public void GuncellemeSor() { if (YeniSurum == null) guncellemeSor.Set(); }

        void GuncellemeyeBak()
        {
            var t = new Thread(delegate ()
            {
                while (true)
                {
                    GuncellemeBilgisi b = Guncelleme.Kontrol();
                    if (b != null) try { BeginInvoke(new Action(delegate { YeniSurum = b; Invalidate(); })); return; } catch { return; }
                    guncellemeSor.WaitOne(TimeSpan.FromHours(2));
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        public void Guncelle()
        {
            if (YeniSurum == null || guncelleniyor) return;
            guncelleniyor = true;
            GuncellemeDurumu = "İndiriliyor…";
            Invalidate();
            GuncellemeBilgisi b = YeniSurum;
            var t = new Thread(delegate ()
            {
                string yol = null, hata = null;
                try { yol = Guncelleme.Indir(b); } catch (Exception ex) { hata = ex.Message; }
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        if (yol == null)
                        {
                            guncelleniyor = false;
                            GuncellemeDurumu = "İndirilemedi, sonra tekrar dene.";
                            Kayit.Yaz("Güncelleme indirilemedi: " + hata);
                            Invalidate();
                            return;
                        }
                        DenemeBitir();
                        Depo.Kaydet(D);
                        Kurulum.Ac(yol, "/guncelle " + Process.GetCurrentProcess().Id);
                        cikiliyor = true;
                        Close();
                    }));
                }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }
    }
}
