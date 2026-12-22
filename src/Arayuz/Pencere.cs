using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Modelist
{
    /// <summary>Tek küçük pencere. Kapatınca saatin yanında çalışmayı sürdürür; hatırlatma zamanı kendisi görünür,
    /// ama yazılan yerden odağı almaz.</summary>
    internal sealed class Pencere : Form
    {
        const int En = 320, Boy = 460;

        public readonly Defter D;
        public readonly Kronometre Kr;
        public readonly GozDefteri Gd = new GozDefteri();
        readonly Goz goz = new Goz();
        readonly Nobetci nobetci = new Nobetci();

        /// <summary>Gözün gördüğü son yer (Modelist'in kendisi sayılmaz).</summary>
        public Yer Simdiki;
        /// <summary>Gözü açtıran site ya da oyun.</summary>
        public Yer OyalanmaYeri;
        /// <summary>Kronometre açık ama kalıptan başka yerde; bu andan beri süre durdu.</summary>
        public DateTime? Disarida;
        /// <summary>Oyalanırken ekrana çıkan göz.</summary>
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
        Sayfa sayfa, oncekiSayfa;

        readonly System.Windows.Forms.Timer saat;
        readonly NotifyIcon tepsi;
        readonly ToolTip ipucu = new ToolTip { InitialDelay = 500, ReshowDelay = 100 };
        ToolStripItem tepsiDugme;

        public Pencere(Defter d, bool arka, bool guncellendi)
        {
            D = d;
            Kr = new Kronometre(d);
            Kr.Devral(Saat.Simdi);
            arkadaBasla = arka;
            Depo.GozYukle(Gd, Saat.Bugun);

            bugunSayfa = new BugunSayfa(this);
            takvimSayfa = new TakvimSayfa(this);
            raporSayfa = new RaporSayfa(this);
            ayarSayfa = new AyarSayfa(this);
            sayfa = bugunSayfa;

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
            tepsiDugme = menu.Items.Add("Başlat", null, delegate { BaslatBitir(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Çıkış", null, delegate { cikiliyor = true; Close(); });
            menu.Opening += delegate { tepsiDugme.Text = D.Calisiyor ? "Bitir" : D.Saniye(Saat.Bugun) > 0 ? "Devam et" : "Başlat"; };
            tepsi = new NotifyIcon { Text = Program.Ad, Icon = Resim.SimgeBoy(SystemInformation.SmallIconSize), ContextMenuStrip = menu, Visible = true };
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
            if (s == ayarSayfa && sayfa != ayarSayfa) oncekiSayfa = sayfa;
            sayfa = s;
            uzerinde = basili = null;
            s.Acildi();
            Invalidate();
        }

        public void AyarAc() { SayfaAc(ayarSayfa); }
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
            gizlenecek = null;      // dokunuldu: kendiliğinden gizlenmesin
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

        // ================================================================ kronometre
        [StructLayout(LayoutKind.Sequential)]
        struct SonGiris { public uint Boy; public uint Zaman; }
        [DllImport("user32.dll")]
        static extern bool GetLastInputInfo(ref SonGiris s);

        /// <summary>Klavye ve fareye en son ne kadar önce dokunuldu.</summary>
        static TimeSpan Bosta()
        {
            try
            {
                var s = new SonGiris { Boy = 8 };
                if (!GetLastInputInfo(ref s)) return TimeSpan.Zero;
                return TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - s.Zaman));
            }
            catch { return TimeSpan.Zero; }
        }

        public void BaslatBitir()
        {
            DateTime simdi = Saat.Simdi;
            if (D.Calisiyor) { Kr.Bitir(simdi, Bosta(), !D.Goz); nobetci.ElleBitti(); bugunSayfa.Durdu(); }
            else { Kr.Baslat(simdi); nobetci.Basladi(); bugunSayfa.Basladi(); }
            Disarida = null;
            Depo.Kaydet(D);
            BaslikYaz();
            Invalidate();
        }

        DateTime sonKayit, sonGun, sonDakika;
        bool donusteGoster;

        void Tik()
        {
            DateTime simdi = Saat.Simdi;
            if (simdi.Date != sonGun)
            {
                bool ilk = sonGun == default(DateTime);
                sonGun = simdi.Date;
                if (!ilk) { GozKaydet(simdi.AddDays(-1)); nobetci.YeniGun(); bugunSayfa.YeniGun(); donusteGoster = false; Invalidate(); }
            }
            bool sayilir = GozTik(simdi);

            if (D.Calisiyor)
            {
                bool kapaliydi = Zincir.Halka(D, simdi), aradaydi = Kr.Arada;
                if (sayilir || Kr.Arada) { if (Disarida != null) { Disarida = null; Invalidate(); } }
                else if (Disarida == null) { Disarida = simdi; disaridaYazildi = false; }
                else if (!disaridaYazildi && (simdi - Disarida.Value).TotalSeconds >= 5) { disaridaYazildi = true; BaslikYaz(); Invalidate(); }
                if (Disarida == null) disaridaYazildi = false;
                if (Kr.Tik(simdi, Bosta(), sayilir))
                {
                    if (!kapaliydi && Zincir.Halka(D, simdi)) { Depo.Kaydet(D); bugunSayfa.HalkaKapandi(); }
                    if (Kr.KendiDurdu != null)
                    {
                        Depo.Kaydet(D);
                        Disarida = null;
                        // Göz açıkken kalıba dönünce kronometre kendiliğinden başlar; ayrıca haber vermeye gerek yok.
                        if (!D.Goz)
                        {
                            bugunSayfa.KendiDurdu(Kr.KendiDurdu.Value);
                            donusteGoster = !Zincir.Halka(D, simdi);
                        }
                    }
                    else if (aradaydi && !Kr.Arada && D.Calisiyor && Kr.SayilmayanAra > 0) bugunSayfa.AradanDondu();
                    BaslikYaz();
                    if (Visible) Invalidate();
                }
                if ((simdi - sonKayit).TotalSeconds >= 30 || simdi < sonKayit) { sonKayit = simdi; Depo.Kaydet(D); }
            }
            bugunSayfa.Tik(simdi);
            if (Deneme != null)
            {
                if (simdi >= Deneme.Value || simdi.Date != denemeGunu) DenemeBitir();
                else if (Visible) Invalidate();
            }
            if (gizlenecek != null && simdi >= gizlenecek.Value)
            {
                gizlenecek = null;
                if (!GozAcik && !goz.Kendisi && Deneme == null) Hide();
            }
            if (donusteGoster && Bosta().TotalSeconds < 3)
            {
                // Aradan döndü: kronometrenin durduğunu görsün, saymıyorken çizmesin.
                donusteGoster = false;
                if (!D.Calisiyor) { BugunAc(); SessizGoster(); }
            }

            if ((simdi - sonDakika).TotalSeconds >= 10 || simdi < sonDakika)
            {
                sonDakika = simdi;
                if (Deneme == null && HedefPlani.Ayarla(D, simdi.Date)) Degisti();
                string kod = Yazilan != null ? null : Hatirlatici.Bak(D, simdi);     // yazı yazarken araya girme
                if (kod != null)
                {
                    BugunAc();
                    if (kod == Hatirlatici.Sabah && D.HedefHaber.Length > 0) bugunSayfa.HedefSoyle();
                    else bugunSayfa.Hatirlat(kod);
                    Depo.Kaydet(D);
                    SessizGoster();
                }
                else if (D.HedefHaber.Length > 0 && Yazilan == null && !GozAcik && Deneme == null
                    && (D.HedefHaber == "ilk" || (Zincir.Zorunlu(D, simdi) && simdi.TimeOfDay >= D.IsBasi)))
                {
                    BugunAc();
                    bugunSayfa.HedefSoyle();
                    Depo.Kaydet(D);
                    GeciciGoster(60);
                }
                BaslikYaz();
            }
        }

        // ================================================================ göz
        DateTime gozSaati, gozKaydi;
        bool basinda, gozDegisti, disaridaYazildi, gizliydi;
        static readonly TimeSpan OgleSuresi = TimeSpan.FromMinutes(30), OyalanmaBosta = TimeSpan.FromMinutes(20);

        bool OgleArasi(DateTime t) { return t.TimeOfDay >= D.Ogle && t.TimeOfDay < D.Ogle + OgleSuresi; }

        /// <summary>Öndeki yere bakar, günlüğe işler, gerekirse kronometreyi başlatır ya da gözü açar. Şu an kalıptaysa true.</summary>
        bool GozTik(DateTime simdi)
        {
            if (!D.Goz) { Simdiki = null; return true; }
            int sn = (int)(simdi - gozSaati).TotalSeconds;
            if (sn == 0) return kalipta;
            if (sn < 0 || sn > 90) { gozSaati = simdi; basinda = false; return kalipta = false; }
            gozSaati = gozSaati.AddSeconds(sn);

            Yer y = goz.Bak();
            if (goz.Kendisi) return kalipta = false;
            char t;
            if (y != null && D.Turler.TryGetValue(y.Ad, out t)) y = new Yer(y.Ad, t, y.Site);
            bool oyalanma = y != null && Tur.Oyalandi(y.Tur);
            TimeSpan bosta = Bosta();
            if (y == null || bosta >= (oyalanma ? OyalanmaBosta : Kronometre.AraSiniri))
            {
                if (basinda && y != null) Gd.GeriAl(simdi - bosta);
                basinda = false;
                y = null;
            }
            else
            {
                basinda = true;
                // Öğle arası onundur: orada oyalanma yazılmaz. Denemede açtığı siteyi kapatırken geçen süre de yazılmaz.
                if (!(oyalanma && (OgleArasi(simdi) || simdi < hosgoru))) { Gd.Isle(simdi, sn, y); gozDegisti = true; }
                // Eleman hangi araçta olduğunu ilk değişiklikte yazar; o ana kadarki süre de o işindir.
                if (y.Ad == Taniyici.Asorti || y.Ad == Taniyici.Olcu) Gd.Birlestir(simdi, Taniyici.AsortiOlcu, y);
                if (oyalanma) { OyalanmaYeri = y; goz.Oyalaniyor(); }
                if (Simdiki == null || Simdiki.Ad != y.Ad) Invalidate();
                Simdiki = y;
            }
            kalipta = y != null && y.Tur == Tur.Kalip;

            bool mesai = Deneme != null || (simdi >= hosgoru && Zincir.Zorunlu(D, simdi) && simdi.TimeOfDay >= D.IsBasi && !OgleArasi(simdi));
            switch (nobetci.Bak(simdi, sn, y, D.Calisiyor, mesai && Yazilan == null, (int)Math.Min(86400, bosta.TotalSeconds)))
            {
                case NobetIsi.Indir:
                    if (!D.Indir) break;
                    goz.SiteyiIndir();
                    nobetci.Dondu();
                    GozuKapat(15);
                    bugunSayfa.Soyle("Süre doldu, siteyi indirdim.", goz.KalibaDon() ? "Kalıba dön, kaldığın yerden sür." : "Gerber'de kalıbı aç, gerisi gelir.", Renk.Uyari, 60);
                    // Göz elle kapatılmışsa sitenin neden gittiği görünsün.
                    if (!Visible || WindowState == FormWindowState.Minimized) { BugunAc(); GeciciGoster(15); }
                    break;
                case NobetIsi.Mola:
                    bugunSayfa.Soyle("1 saattir çiziyorsun, güzel.", "5 dakika kalk: su iç, esne, uzağa bak. Telefon dinlendirmiyor.", Renk.Vurgu, 300);
                    BugunAc();
                    GeciciGoster(40);
                    break;
                case NobetIsi.Baslat:
                    Kr.Baslat(simdi, nobetci.Alacak);
                    nobetci.Basladi();
                    Disarida = null;
                    bugunSayfa.Basladi();
                    bugunSayfa.Soyle("Kalıba geçtin, kronometre başladı.", "", Renk.Vurgu, 20);
                    Degisti();
                    break;
                case NobetIsi.GozuAc: GozuAc(); break;
                case NobetIsi.KasCat: Ortala(); break;
                case NobetIsi.GozuKapat: GozuKapat(); break;
            }
            if (gozDegisti && ((simdi - gozKaydi).TotalSeconds >= 60 || simdi < gozKaydi)) GozKaydet(simdi);
            return kalipta;
        }
        bool kalipta;

        void GozKaydet(DateTime simdi)
        {
            if (!gozDegisti) return;
            gozDegisti = false;
            gozKaydi = simdi;
            Depo.GozKaydet(Gd, simdi);
        }

        /// <summary>On saniyedir oyalanıyor: göz baktığı ekranın ortasına geçer.</summary>
        void Ortala()
        {
            oncekiYer = Location;
            Rectangle a = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(a.Left + (a.Width - Width) / 2, a.Top + (a.Height - Height) / 2);
        }
        Point? oncekiYer;

        /// <summary>Oyalanmadaki kaş ve bu gidişte geçen süre (göz ekranı için).</summary>
        public bool KasCatik { get { return nobetci.KasCatik; } }
        public int BuGidis { get { return nobetci.BuGidis; } }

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
            bugunSayfa.Soyle("Deneme başladı.", "Şimdi Instagram, YouTube ya da Alfa2'yi aç.", Renk.Vurgu, 600);
            Invalidate();
        }

        public void DenemeBitir()
        {
            if (Deneme == null) return;
            DateTime simdi = Saat.Simdi;
            Deneme = null;
            GozuKapat(0);
            D.KayitlariAl(Defter.Oku(denemeDefteri));
            if (D.Calisiyor && simdi.Date == denemeGunu) { D.Nabiz = simdi; Kr.Devral(simdi); }
            else D.Calisiyor = false;
            Gd.Koy(denemeGunu, denemeGozu);
            denemeDefteri = null;
            denemeGozu = null;
            Depo.Dondur = false;
            nobetci.YeniGun();
            hosgoru = simdi.AddSeconds(30);
            Simdiki = null;
            Disarida = null;
            Depo.Kaydet(D);
            Depo.GozKaydet(Gd, denemeGunu);
            BugunAc();
            bugunSayfa.Soyle("Deneme bitti.", "Kayıtların eski hâline döndü. Açtığın siteyi kapat.", Renk.Vurgu, 60);
            BaslikYaz();
            Invalidate();
        }

        /// <summary>Kapalıysa bir süreliğine görünür, dokunulmazsa kendisi gizlenir.</summary>
        void GeciciGoster(int saniye)
        {
            bool gizli = !Visible || WindowState == FormWindowState.Minimized;
            SessizGoster();
            if (gizli) gizlenecek = Saat.Simdi.AddSeconds(saniye);
        }
        DateTime? gizlenecek;

        /// <param name="bekle">Göz çıkmadan önce pencere kapalıysa kaç saniye sonra gizlensin</param>
        void GozuKapat(int bekle = 0)
        {
            if (!GozAcik) return;
            GozAcik = false;
            saat.Interval = 200;
            if (oncekiYer != null) { Location = oncekiYer.Value; oncekiYer = null; }
            try { SetWindowPos(Handle, (IntPtr)(-2), 0, 0, 0, 0, 0x0013); } catch { }
            // Kalıba döndüyse bir söz: azar değil, dönüş kutlanır.
            if (kalipta) bugunSayfa.Soyle("Döndün.", "Kalıp kaldığı yerden sürüyor.", Renk.Vurgu, 20);
            if (gizliydi && bekle == 0) Hide();
            else if (gizliydi) gizlenecek = Saat.Simdi.AddSeconds(bekle);
            Invalidate();
        }

        /// <summary>Gözdeki düğme: Gerber'in kalıp penceresini öne getirir.</summary>
        public void KalibaDon()
        {
            if (GozAcik)
            {
                goz.SiteyiIndir();
                nobetci.Dondu();
            }
            if (goz.KalibaDon())
            {
                GozuKapat(1);
                bugunSayfa.Basladi();
                return;
            }
            gizliydi = false;
            GozuKapat();
            bugunSayfa.Soyle("Gerber'de kalıp açık değil.", "Önce Gerber'de kalıbı aç.", Renk.Murekkep, 30);
        }

        /// <summary>Bugünün süresi, notları ve gözün bugünkü günlüğü silinir.</summary>
        public void GunuSifirla()
        {
            Kr.GunuSifirla(Saat.Simdi);
            Gd.GunuSil(Saat.Bugun);
            gozDegisti = true;
            GozKaydet(Saat.Simdi);
            nobetci.ElleBitti();
            Disarida = null;
        }

        /// <summary>Ayarlardaki "Göz beni izlesin" düğmesi.</summary>
        public void GozDegistir()
        {
            D.Goz = !D.Goz;
            Simdiki = null;
            Disarida = null;
            gozSaati = Saat.Simdi;
            nobetci.YeniGun();
            if (!D.Goz) GozuKapat();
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
            string s = D.Calisiyor ? Sure.Kisa(D.Saniye(Saat.Bugun)) + (disaridaYazildi ? " (durdu)" : "") + " · " + Program.Ad : Program.Ad;
            if (Text != s) Text = s;
            string z = Program.Ad + " · zincir " + Zincir.Say(D, Saat.Bugun) + " gün" + (D.Calisiyor ? " · " + Sure.Uzun(D.Saniye(Saat.Bugun)) : "");
            if (tepsi.Text != z) tepsi.Text = z;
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
            if (!Visible) { Konumla(); Show(); }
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
                if (!D.TepsiBilgisi)
                {
                    D.TepsiBilgisi = true;
                    Depo.Kaydet(D);
                    try { tepsi.ShowBalloonTip(6000, "Modelist saatin yanında", "Kronometre ve hatırlatmalar çalışmaya devam eder. Kapatmak için simgeye sağ tıkla, Çıkış.", ToolTipIcon.None); } catch { }
                }
                return;
            }
            saat.Stop();
            DenemeBitir();
            // Çıkış'a basıldıysa kronometre de biter; Windows kapanıyorsa ya da güncelleniyorsa açılınca kaldığı yerden sürebilir.
            if (cikiliyor && !guncelleniyor) Kr.Bitir(Saat.Simdi, Bosta(), !D.Goz);
            Depo.Kaydet(D);
            GozKaydet(Saat.Simdi);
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
                        Process.Start(new ProcessStartInfo(yol, "/guncelle " + Process.GetCurrentProcess().Id) { UseShellExecute = false });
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
