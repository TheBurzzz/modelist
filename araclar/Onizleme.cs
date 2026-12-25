// Yalnız önizleme derlemesinde bulunur (-p:DefineConstants=ONIZLEME). Ekranları örnek kayıtlarla PNG'ye çizer:
//   Modelist.exe /onizleme <klasör> [büyütme] [kagit]      "kagit": yalnız yazdırılan sayfalar, Windows'ta PDF'leriyle
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Reflection;

namespace Modelist
{
    internal static class Onizleme
    {
        const BindingFlags Ozel = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static object Oku(object o, string ad) { return o.GetType().GetField(ad, Ozel).GetValue(o); }
        static void Yaz(object o, string ad, object v) { o.GetType().GetField(ad, Ozel).SetValue(o, v); }
        static void Ozellik(object o, string ad, object v) { o.GetType().GetProperty(ad).SetValue(o, v, null); }
        static void Kalipta(Pencere p) { Ozellik(p, "Kalipta", true); }

        static DateTime simdi;
        static float olcek = 1;
        static string klasor;

        /// <summary>"12-07:180" → 7 Aralık 180 dk; "i" izinli</summary>
        static void Gunler(Defter d, string s)
        {
            foreach (string p in s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] x = p.Split(':'), t = x[0].Split('-');
                Gun g = d.AlYadaAc(new DateTime(2026, int.Parse(t[0]), int.Parse(t[1])));
                if (x[1] == "i") g.Izinli = true; else g.Saniye = int.Parse(x[1]) * 60 + (int.Parse(t[1]) * 7) % 60;
            }
        }

        static Defter Ornek()
        {
            var d = new Defter { HedefHaftasi = new DateTime(2026, 12, 21), GelisBasi = new DateTime(2026, 12, 14), SonGun = new DateTime(2026, 12, 22) };
            Gunler(d, "11-02:45 11-03:70 11-04:30 11-05:125 11-06:130 11-09:121 11-10:20 11-13:122 11-16:135 11-17:140 11-18:121 11-19:50 11-20:125 11-23:150 11-24:128 11-25:123 11-26:i 11-27:130 11-30:122");
            Gunler(d, "12-01:135 12-02:141 12-03:125 12-04:30 12-07:130 12-08:124 12-09:140 12-10:126 12-11:155 12-12:45 12-14:128 12-15:80 12-16:145 12-17:132 12-18:123 12-21:146");
            int[] gun = { 14, 15, 16, 17, 18, 21, 22 }, gelis = { 521, 532, 516, 528, 519, 524, 523 };
            for (int i = 0; i < gun.Length; i++) d.AlYadaAc(new DateTime(2026, 12, gun[i])).Gelis = gelis[i];
            return d;
        }

        static readonly Yer Kal = new Yer("Gerber, kalıp", Tur.Kalip), Pas = new Yer("Gerber, pastal", Tur.Is), Ele = new Yer(Taniyici.Asorti, Tur.Is), Olc = new Yer(Taniyici.Olcu, Tur.Is), Exc = new Yer("Excel", Tur.Is), Yt = new Yer("YouTube", Tur.Oyalanma, true),
            Ins = new Yer("Instagram", Tur.Oyalanma, true), Alf = new Yer("Alfa2", Tur.Oyun, true), Goo = new Yer("Google", Tur.Is, true), Win = new Yer("Windows", Tur.Is), Cla = new Yer("Claude", Tur.Is), Wha = new Yer("WhatsApp", Tur.Is),
            Kals = new Yer("ornek-kalip.com", Tur.Gezinme, true), Cev = new Yer("Google Çeviri", Tur.Is, true), Kums = new Yer("ornek-kumas.net", Tur.Gezinme, true), Gor = new Yer("Google Görseller", Tur.Is, true), Epo = new Yer("E-posta", Tur.Is);

        /// <summary>"8:02 K70 P12 Y6 -10 K55 B40s": saat, sonra yer harfi ve dakika ("s" varsa saniye); "-" boş</summary>
        static void Gorulen(GozDefteri g, int gun, string s)
        {
            string[] p = s.Split(' '), b = p[0].Split(':');
            DateTime t = new DateTime(2026, 12, gun, int.Parse(b[0]), int.Parse(b[1]), 0);
            for (int i = 1; i < p.Length; i++)
            {
                int sn = p[i].EndsWith("s") ? int.Parse(p[i].Substring(1).TrimEnd('s')) : int.Parse(p[i].Substring(1)) * 60;
                Yer y = null;
                switch (p[i][0]) { case 'K': y = Kal; break; case 'P': y = Pas; break; case 'E': y = Ele; break; case 'X': y = Exc; break; case 'Y': y = Yt; break; case 'I': y = Ins; break; case 'A': y = Alf; break; case 'G': y = Goo; break; case 'W': y = Win; break; case 'C': y = Cla; break; case 'H': y = Wha; break; case 'O': y = Olc; break; case 'B': y = Kals; break; case 'D': y = Cev; break; case 'N': y = Kums; break; case 'R': y = Gor; break; case 'M': y = Epo; break; }
                for (int k = 0; k < sn; k++) { t = t.AddSeconds(1); if (y != null) g.Isle(t.AddSeconds(-1), 1, y); }
            }
        }

        static void OrnekGoz(GozDefteri g)
        {
            Gorulen(g, 14, "8:41 K40 Y12 K45 I9 K43 P20 E15 -45 P95 E40 X25 Y10 -12 P40 G4 B7 D2 E20 O20 P45");
            Gorulen(g, 15, "8:52 K25 A18 K35 I14 E40 K20 H7 P20 -39 P110 Y16 O45 -10 P60 X20 M10 H6 I12 P30");
            Gorulen(g, 16, "8:36 K72 W1 K40 Y8 K33 E35 -45 E75 P120 -15 P35 X12 M8 I10 P25");
            Gorulen(g, 17, "8:48 K65 I6 K62 G3 K5 P30 -49 P130 E50 -10 X35 P40 Y9 P20");
            Gorulen(g, 18, "8:39 K70 W2 K30 Y5 K23 H8 E40 -52 P90 O60 -12 P75 X20 P30");
            Gorulen(g, 21, "8:44 K75 W2 K50 I4 K21 P20 -52 P100 O55 -10 P60 X30 G6 N3 R2 P15");
        }

        static void Ciz(string ad, Defter d, DateTime saat, Action<Pencere> hazirla, float s = 0)
        {
            simdi = saat;
            using (var p = new Pencere(d, true, false))
            {
                if (d.Gunler.Count > 5) OrnekGoz(p.Gd);
                p.K = s > 0 ? s : olcek;
                object b = Oku(p, "bugunSayfa");
                Yaz(b, "parlamaBasi", new DateTime(2000, 1, 1));
                if (hazirla != null) hazirla(p);
                using (var im = new Bitmap((int)Math.Round(320 * p.K), (int)Math.Round(460 * p.K), PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(im)) p.Boya(g);
                    im.Save(Path.Combine(klasor, ad + ".png"), ImageFormat.Png);
                }
                var tepsi = (System.Windows.Forms.NotifyIcon)Oku(p, "tepsi");
                tepsi.Visible = false;
                ((System.Windows.Forms.Timer)Oku(p, "saat")).Stop();
            }
        }

        /// <summary>Yazdırılan sayfalar. Yazı tipinin dosyasını yalnız Windows verdiği için PDF orada yapılır.</summary>
        static void Kagitlar()
        {
            simdi = new DateTime(2026, 12, 22, 17, 45, 0);
            Defter d = Ornek();
            d.AlYadaAc(simdi.Date).Saniye = 7740;
            var g = new GozDefteri(); OrnekGoz(g);
            Action<string, Func<Yazici.Belge>> kagit = (ad, belge) =>
            {
                ad = Path.Combine(klasor, ad);
                using (var im = new Bitmap(827, 1169))
                {
                    im.SetResolution(100, 100);
                    using (Graphics c = Graphics.FromImage(im)) { c.Clear(Color.White); belge().Sayfala(c, new Rectangle(0, 0, 827, 1169)); }
                    im.Save(ad + ".png", ImageFormat.Png);
                }
                if (Environment.OSVersion.Platform == PlatformID.Win32NT) File.WriteAllBytes(ad + ".pdf", belge().PdfYap());
            };
            Func<int, bool, Func<Yazici.Belge>> donem = (gun, ay) => () => new Yazici.Belge(d, g, Rapor.Hazirla(d, new DateTime(2026, 12, gun), ay, simdi.Date));
            kagit("50-yazdir-hafta", donem(14, false));
            kagit("51-yazdir-ay", donem(1, true));
            kagit("52-yazdir-gun", () => new Yazici.Belge(d, g, new DateTime(2026, 12, 15)));
        }

        public static int Calistir(string[] a)
        {
            klasor = a[1];
            Directory.CreateDirectory(klasor);
            if (a.Length > 2) olcek = float.Parse(a[2], CultureInfo.InvariantCulture);
            Saat.Kaynak = () => simdi;
            if (a.Length > 3) { Kagitlar(); return 0; }
            DateTime b = new DateTime(2026, 12, 22);
            Action<Pencere, string> uzeri = (p, id) => Yaz(p, "uzerinde", id);
            Action<Defter, int> bugun = (x, sn) => x.AlYadaAc(b).Saniye = sn;

            Func<Pencere, BugunSayfa> ana = p => (BugunSayfa)Oku(p, "bugunSayfa");
            const string Sabah = "8:43 K52 W1 K32";
            Defter d = Ornek();
            Ciz("01-geldi", d, b.AddMinutes(524), p => ana(p).Hatirlat("sabah"));
            Ciz("02-ilk-acilis", new Defter(), b.AddMinutes(524), null);
            d = Ornek(); bugun(d, 5077);
            Ciz("03-kalipta", d, b.AddMinutes(609), p =>
            {
                Gorulen(p.Gd, 22, Sabah);
                Kalipta(p);
                // Aynı anın telefondaki hâli buradan çizilir (mobil: EkranTest)
                File.WriteAllText(Path.Combine(klasor, "telefon-paketi.txt"), TelefonPaketi.Hazirla(d, p.Gd, simdi, default(DateTime), true, 5077));
            });
            d = Ornek(); bugun(d, 5077);
            Ciz("05-baska-is", d, b.AddMinutes(640), p => Gorulen(p.Gd, 22, Sabah + " P31"));
            d = Ornek(); bugun(d, 3300);
            Ciz("06-uzak", d, b.AddMinutes(624), p => { Gorulen(p.Gd, 22, "8:43 K55 P35 H11"); ana(p).Hatirlat("uzak", 2760); });
            d = Ornek(); bugun(d, 7204);
            Ciz("07-halka-kapandi", d, b.AddMinutes(650), p => { Gorulen(p.Gd, 22, Sabah + " P6 K36"); Kalipta(p); ana(p).HalkaKapandi(); });
            const string Gun22 = "8:43 K52 W1 K32 P6 I4 K45 E30 -48 P105 O40 -12 P32 G3 B9 D2 N3 R40s G1 P5 X25 Y6 H9 P41";
            d = Ornek(); bugun(d, 7740);
            Ciz("08-tamam", d, b.AddMinutes(1055), p => Gorulen(p.Gd, 22, Gun22));
            Ciz("09-is-bitti", d, b.AddMinutes(1085), p => { Gorulen(p.Gd, 22, Gun22); Yaz(ana(p), "sifirSor", true); });
            d = Ornek(); d.Al(new DateTime(2026, 12, 21)).Saniye = 1800;
            Ciz("10-tehlike", d, b.AddMinutes(524), p => ana(p).Hatirlat("sabah"));
            d = Ornek(); d.Al(new DateTime(2026, 12, 21)).Saniye = 0; d.Al(new DateTime(2026, 12, 18)).Saniye = 0;
            Ciz("11-kirildi", d, b.AddMinutes(524), null);
            d = Ornek(); bugun(d, 4000);
            Ciz("12-ogle-arasi", d, b.AddMinutes(729), p => Gorulen(p.Gd, 22, "8:43 K66 P132"));
            Ciz("12-ogle", d, b.AddMinutes(721), p => { Gorulen(p.Gd, 22, "8:43 K66 P132"); ana(p).Hatirlat("ogle"); });
            Ciz("12-devam", d, b.AddMinutes(812), p => { Gorulen(p.Gd, 22, "8:43 K66 P90 -40 P93"); ana(p).Hatirlat("devam"); });
            // Göz
            Action<Pencere, int, bool, float, float> gozac = (p, sn, catik, fx, fy) =>
            {
                p.GozAcik = true;
                object n = Oku(p, "nobetci"); Yaz(n, "oyalanmaSn", sn);
                typeof(Nobetci).GetProperty("KasCatik").SetValue(n, catik, null);
                ana(p).Fare = () => new PointF(fx, fy);
            };
            d = Ornek(); bugun(d, 5077);
            Ciz("13-goz", d, b.AddMinutes(609).AddSeconds(1), p => gozac(p, 8, false, -300, -120));
            Ciz("14-goz-catik", d, b.AddMinutes(609).AddSeconds(1), p => gozac(p, 13, true, 260, 90));
            Ciz("15-goz-kapatacak", d, b.AddMinutes(609).AddSeconds(1), p => { gozac(p, 8, false, -120, -260); typeof(Nobetci).GetProperty("Kapatacak").SetValue(Oku(p, "nobetci"), true, null); Yaz(Oku(p, "goz"), "oyalananExe", "chrome"); });
            Ciz("17-mola", d, b.AddMinutes(609), p => { Gorulen(p.Gd, 22, Sabah); ana(p).Soyle("1 saattir çiziyorsun, güzel.", "5 dakika kalk: su iç, esne, uzağa bak. Telefon dinlendirmiyor.", Renk.Vurgu, 300); });
            Ciz("18-indirdi", d, b.AddMinutes(609), p => { Gorulen(p.Gd, 22, Sabah); ana(p).Soyle("Pencereyi indirdim.", "Kalıba dön, kaldığın yerden sür.", Renk.Uyari, 60); });
            Ciz("19-deneme", Ornek(), b.AddMinutes(630), p => { p.Deneme = simdi.AddSeconds(561); ana(p).Soyle("Deneme başladı.", "Şimdi bir sosyal medya sitesi aç.", Renk.Vurgu, 600); });

            // Sağ alttaki küçük haberler
            Action<string, Defter, Action<BugunSayfa>> kucuk = (ad, x, ne) =>
            {
                using (var p = new Pencere(x, true, false))
                {
                    ne(ana(p));
                    float h;
                    using (var im = new Bitmap(10, 10)) using (Graphics g = Graphics.FromImage(im)) h = Bildirim.Ciz(new Tuval(g, olcek, new List<Alan>(), null, null), ana(p).Haber, 0, null);
                    using (var im = new Bitmap((int)Math.Round(292 * olcek), (int)Math.Round(h * olcek), PixelFormat.Format32bppArgb))
                    {
                        using (Graphics g = Graphics.FromImage(im)) { g.Clear(Renk.Kart); Bildirim.Ciz(new Tuval(g, olcek, new List<Alan>(), null, null), ana(p).Haber, h, null); }
                        im.Save(Path.Combine(klasor, ad + ".png"), ImageFormat.Png);
                    }
                    ((System.Windows.Forms.NotifyIcon)Oku(p, "tepsi")).Visible = false;
                    ((System.Windows.Forms.Timer)Oku(p, "saat")).Stop();
                }
            };
            simdi = b.AddMinutes(609);
            d = Ornek(); bugun(d, 5077);
            kucuk("59-haber-sabah", Ornek(), x => x.Hatirlat("sabah"));
            kucuk("60-haber-isine-don", d, x => x.IsineDon());
            kucuk("61-haber-indirdi", d, x => x.Soyle("Pencereyi indirdim.", "Kalıba dön, kaldığın yerden sür.", Renk.Uyari, 60));
            kucuk("69-haber-sekme", d, x => x.Soyle("Sekmeyi kapattım.", "Kalıba dön, kaldığın yerden sür.", Renk.Uyari, 60));
            kucuk("68-haber-kapatti", d, x => x.Soyle("Chrome'u kapattım.", "Kalıba dön, kaldığın yerden sür.", Renk.Uyari, 60));
            kucuk("62-haber-uzak", d, x => x.Hatirlat("uzak", 2760));
            kucuk("63-haber-mola", d, x => x.Soyle("1 saattir çiziyorsun, güzel.", "5 dakika kalk: su iç, esne, uzağa bak. Telefon dinlendirmiyor.", Renk.Vurgu, 300));
            kucuk("65-haber-dondun", d, x => x.Soyle("Döndün.", "Kalıp kaldığı yerden sürüyor.", Renk.Vurgu, 20));
            d = Ornek(); bugun(d, 7204);
            kucuk("66-haber-halka", d, x => x.HalkaKapandi());
            kucuk("67-haber-isine-don-kapali", d, x => x.IsineDon());

            d = Ornek(); bugun(d, 7740); foreach (int g in new[] { 14, 15, 16, 17, 18, 21 }) d.Al(new DateTime(2026, 12, g)).GozSayisi = 22 - g;
            Action<Pencere> diger = p => Yaz(Oku(p, "raporSayfa"), "digerAcik", true);
            Ciz("24-gun", d, b.AddMinutes(1065), p => p.GunRaporuAc(new DateTime(2026, 12, 15)));
            Ciz("25-gun-diger", d, b.AddMinutes(1065), p => { p.GunRaporuAc(new DateTime(2026, 12, 15)); diger(p); Yaz(Oku(p, "raporSayfa"), "kaydir", 130f); });
            Ciz("26-gun-iyi", d, b.AddMinutes(1065), p => { p.GunRaporuAc(new DateTime(2026, 12, 18)); Yaz(Oku(p, "raporSayfa"), "acikYer", "pExcel"); });
            Ciz("27-gun-bugun", d, b.AddMinutes(1065), p => { Gorulen(p.Gd, 22, Gun22); p.GunRaporuAc(b); });
            Ciz("28-gun-internet", d, b.AddMinutes(1065), p => { Gorulen(p.Gd, 22, Gun22); p.GunRaporuAc(b); Yaz(Oku(p, "raporSayfa"), "acikYer", "sornek-kalip.com"); Yaz(Oku(p, "raporSayfa"), "kaydir", 150f); });
            Ciz("29-gun-pdf", d, b.AddMinutes(1065), p => { Gorulen(p.Gd, 22, Gun22); p.GunRaporuAc(b); RaporSayfa r = (RaporSayfa)Oku(p, "raporSayfa"); using (var im = new Bitmap(320, 460)) using (Graphics g = Graphics.FromImage(im)) p.Boya(g); r.Tekerlek(-99999); Yaz(r, "pdf", "x"); });
            Ciz("29-gun-siteler", d, b.AddMinutes(1065), p => { Gorulen(p.Gd, 22, Gun22); p.GunRaporuAc(b); Yaz(Oku(p, "raporSayfa"), "kaydir", 136f); });
            Ciz("20-takvim", d, b.AddMinutes(1065), p => p.TakvimAc(new DateTime(2026, 12, 18)));
            // İzin: telefonda ya da takvimde işaretlenen günler
            Func<Defter> izinli = () => { Defter x = Ornek(); bugun(x, 7740); foreach (int g in new[] { 24, 30, 31 }) x.IzinYaz(new DateTime(2026, 12, g), new IzinKaydi { Durum = 1, An = b }); for (int g = 4; g < 9; g++) x.IzinYaz(new DateTime(2027, 1, g), new IzinKaydi { Durum = 1, An = b }); return x; };
            Ciz("21-izin-sec", d, b.AddMinutes(1065), p => p.TakvimAc(new DateTime(2026, 12, 31)));
            Ciz("21-izin-tek", izinli(), b.AddMinutes(1065), p => p.TakvimAc(new DateTime(2026, 12, 24)));
            Ciz("21-izin-hafta", izinli(), b.AddMinutes(1065), p => p.TakvimAc(new DateTime(2027, 1, 4)));
            Ciz("21-izin-yil", izinli(), b.AddMinutes(1065), p => { p.TakvimAc(b); Yaz(Oku(p, "takvimSayfa"), "yil", true); });
            Defter erken = Ornek(); bugun(erken, 7740); erken.IzinYaz(new DateTime(2026, 12, 15), new IzinKaydi { Durum = 1, An = b });
            Ciz("21-izin-kayitli", erken, b.AddMinutes(1065), p => p.TakvimAc(new DateTime(2026, 12, 15)));
            Ciz("21-izin-sil", erken, b.AddMinutes(1065), p => { p.TakvimAc(new DateTime(2026, 12, 15)); Yaz(Oku(p, "takvimSayfa"), "silSor", true); });
            Ciz("21-izin-kayitli-gun", erken, b.AddMinutes(1065), p => p.GunRaporuAc(new DateTime(2026, 12, 15)));
            foreach (int kalip in new[] { 0, 5077 })
            {
                Defter x = Ornek(); if (kalip > 0) bugun(x, kalip); x.Al(b).Gelis = kalip > 0 ? 523 : 0; x.IzinYaz(b, new IzinKaydi { Durum = 1, An = b }); if (kalip == 0) for (int g = 23; g < 25; g++) x.IzinYaz(new DateTime(2026, 12, g), new IzinKaydi { Durum = 1, An = b });
                Ciz("21-izin-bugun" + (kalip > 0 ? "-erken" : ""), x, b.AddMinutes(620), p => { if (kalip > 0) Gorulen(p.Gd, 22, Sabah); });
                Ciz("21-izin-bugun-gun" + (kalip > 0 ? "-erken" : ""), x, b.AddMinutes(620), p => { if (kalip > 0) Gorulen(p.Gd, 22, Sabah); p.GunRaporuAc(b); });
            }
            Ciz("22-takvim-kasim", d, b.AddMinutes(1065), p => p.TakvimAc(new DateTime(2026, 11, 12)));
            Ciz("23-yil", d, b.AddMinutes(1065), p => { p.TakvimAc(b); Yaz(Oku(p, "takvimSayfa"), "yil", true); uzeri(p, "ay10"); });

            Ciz("30-hafta", d, b.AddMinutes(1065), p => { Gorulen(p.Gd, 22, Gun22); p.RaporAc(); });
            Ciz("31-gecen-hafta", d, b.AddMinutes(1065), p => { p.RaporAc(); Yaz(Oku(p, "raporSayfa"), "bas", new DateTime(2026, 12, 14)); });
            Ciz("32-ay", d, b.AddMinutes(1065), p => { Gorulen(p.Gd, 22, Gun22); p.RaporAc(); ((RaporSayfa)Oku(p, "raporSayfa")).DonemSec(Donem.Ay); });
            Ciz("33-ay-diger", d, b.AddMinutes(1065), p =>
            {
                p.RaporAc();
                ((RaporSayfa)Oku(p, "raporSayfa")).DonemSec(Donem.Ay);
                diger(p);
                using (var im = new Bitmap(320, 460)) using (Graphics g = Graphics.FromImage(im)) p.Boya(g);
                Yaz(Oku(p, "raporSayfa"), "kaydir", 330f);
            });
            Defter k = Ornek(); k.Al(new DateTime(2026, 12, 21)).Saniye = 50 * 60; k.AlYadaAc(b).Saniye = 70 * 60; k.AlYadaAc(b.AddDays(1)).Saniye = 0;
            Ciz("34-kotuye", k, b.AddDays(1).AddHours(9), p => p.RaporAc());
            k = Ornek(); foreach (int g in new[] { 14, 15, 16, 17, 18 }) k.Al(new DateTime(2026, 12, g)).Saniye = 65 * 60; k.Al(new DateTime(2026, 12, 21)).Saniye = 90 * 60; k.AlYadaAc(b).Saniye = 85 * 60;
            Ciz("37-iyiye", k, b.AddDays(1).AddHours(9), p => p.RaporAc());
            Ciz("35-bos-rapor", new Defter(), b.AddHours(9), p => p.RaporAc());
            Ciz("40-ayarlar", d, b.AddMinutes(1065), p => { p.YeniSurum = new GuncellemeBilgisi { Surum = "3.0.1" }; p.AyarAc(); });

            // Kendini ayarlayan hedef
            Action<string, int, int> hedef = (ad, once, yeni) =>
            {
                simdi = new DateTime(2026, 12, 21, 8, 44, 0);
                Defter h = Ornek(); h.Gunler.Remove(new DateTime(2026, 12, 21)); h.HedefDk = yeni; h.HedefOnceki = once; h.HedefHaber = "hafta";
                if (yeni < once) foreach (int g in new[] { 14, 16, 17 }) h.Al(new DateTime(2026, 12, g)).Saniye = 50 * 60;
                kucuk(ad, h, x => x.HedefSoyle());
            };
            hedef("41-hedef-artti", 120, 135);
            hedef("42-hedef-indi", 135, 120);
            d = Ornek(); bugun(d, 7740);
            Ciz("44-ayarlar", d, b.AddMinutes(1065), p => p.AyarAc());

            // Chrome eklentisi: sayfa açılırken dosya yazmasın diye doğrudan gösterilir
            Action<Pencere> bagla = p =>
            {
                Type bag = typeof(Eklenti).GetNestedType("Bag", BindingFlags.NonPublic);
                ((System.Collections.IList)Oku(p.Ek, "baglar")).Add(Activator.CreateInstance(bag, true));
            };
            EklentiSayfa.Yol = @"C:\Users\kullanici\AppData\Local\Modelist\eklenti";
            Ciz("70-eklenti-adimlar", d, b.AddMinutes(1065), p => Yaz(p, "sayfa", Oku(p, "eklentiSayfa")));
            Ciz("71-eklenti-bagli", d, b.AddMinutes(1065), p => { bagla(p); Yaz(p, "sayfa", Oku(p, "eklentiSayfa")); });
            Ciz("72-ayarlar-bagli", d, b.AddMinutes(1065), p => { bagla(p); p.AyarAc(); });
            Action<Pencere, bool> telefon = (p, bagli) =>
            {
                Ozellik(p.Tel, "Anahtar", Anahtar.Oku("MODELIST1:AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8"));
                if (bagli) { Ozellik(p.Tel, "Bagli", true); Ozellik(p.Tel, "Cihaz", "Galaxy S25 Ultra"); Ozellik(p.Tel, "Gorusme", b.AddMinutes(1012)); }
                Yaz(p, "sayfa", Oku(p, "telefonSayfa"));
            };
            Ciz("75-telefon", d, b.AddMinutes(1065), p => telefon(p, false));
            Ciz("76-telefon-bagli", d, b.AddMinutes(1065), p => telefon(p, true));
            Ciz("77-telefon-kaldir", d, b.AddMinutes(1065), p => { telefon(p, true); Yaz(Oku(p, "telefonSayfa"), "kaldirSor", true); });
            Ciz("78-ayarlar-telefon", d, b.AddMinutes(1065), p => { bagla(p); telefon(p, true); p.YeniSurum = new GuncellemeBilgisi { Surum = "3.4.1" }; Yaz(p, "sayfa", Oku(p, "ayarSayfa")); });
            Ciz("73-goz-sekme", d, b.AddMinutes(609).AddSeconds(1), p => { gozac(p, 8, false, -300, -120); Yaz(Oku(p, "goz"), "oyalananSekme", new Sekme()); });
            Ciz("74-kara-bagli", d, b.AddMinutes(609), p => { bagla(p); p.KaraAc(); });

            // Kara liste
            Ciz("45-kara-bos", d, b.AddMinutes(609), p => p.KaraAc());
            string st;
            foreach (string l in new[] { "https://www.ornek-haber.com/spor", "ornek-video.net", "https://ornek-alisveris.com/" }) KaraListe.Ekle(d, l, b.AddDays(-3), out st);
            KaraListe.Cikar(d, d.Kara[1], b);
            Ciz("46-kara", d, b.AddMinutes(609), p => { p.KaraAc(); object ks = Oku(p, "karaSayfa"); Yaz(ks, "soz", "ornek-alisveris.com eklendi."); });
            for (int i = 1; i < 8; i++) KaraListe.Ekle(d, "ornek-site-" + i + ".com", b, out st);
            Ciz("47-kara-uzun", d, b.AddMinutes(609), p => { p.KaraAc(); Yaz(Oku(p, "karaSayfa"), "kaydir", 1000f); });
            Ciz("48-ayarlar-kara", d, b.AddMinutes(609), p => p.AyarAc());

            // Saatin yanındaki simge: koyu ve açık görev çubuğunda, gerçek boyda ve sekiz kat büyük
            int[] boylar = { 16, 20, 24, 32 };
            using (var im = new Bitmap(1520, 620))
            using (Graphics g = Graphics.FromImage(im))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                for (int zemin = 0; zemin < 2; zemin++)
                {
                    using (var f = new SolidBrush(zemin == 0 ? Color.FromArgb(30, 30, 30) : Color.FromArgb(230, 230, 230))) g.FillRectangle(f, 0, zemin * 310, 1520, 310);
                    int px = 20;
                    foreach (int boy in boylar)
                        for (int y = 0; y < 2; y++)
                            using (Bitmap i = Resim.Isikli(new Size(boy, boy), y == 0))
                            {
                                int kat = boy <= 20 ? 8 : 128 / boy + 2;
                                g.DrawImage(i, new Rectangle(px, zemin * 310 + 20, boy * kat, boy * kat));
                                g.DrawImage(i, new Rectangle(px + 40, zemin * 310 + 255, boy, boy));
                                px += boy * kat + 22;
                            }
                }
                im.Save(Path.Combine(klasor, "80-tepsi.png"), ImageFormat.Png);
            }

            Kagitlar();
            return 0;
        }
    }
}
