// Yalnız önizleme derlemesinde bulunur (-p:DefineConstants=ONIZLEME). Ekranları örnek kayıtlarla PNG'ye çizer:
//   Modelist.exe /onizleme <klasör> [büyütme]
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
            var d = new Defter { Model = "ÖRNEK-24", ModelSaniye = 4 * 3600 + 1500, HedefDk = 180, HedefHaftasi = new DateTime(2026, 12, 21) };
            Gunler(d, "11-02:95 11-03:120 11-04:60 11-05:185 11-06:190 11-09:181 11-10:40 11-13:182 11-16:195 11-17:200 11-18:181 11-19:90 11-20:185 11-23:210 11-24:188 11-25:183 11-26:i 11-27:190 11-30:182");
            Gunler(d, "12-01:195 12-02:201 12-03:185 12-04:60 12-07:190 12-08:184 12-09:200 12-10:186 12-11:215 12-12:75 12-14:188 12-15:120 12-16:205 12-17:192 12-18:183 12-21:206");
            Action<int, string, string> n = (g, a, b) => { Gun k = d.AlYadaAc(new DateTime(2026, 12, g)); k.Ogrendim = a; k.Nereden = b; };
            n(21, "Kol takımında esneme payını ön koldan aldım.", "Yaka ve pat, sonra serileme.");
            n(18, "Pens kapatınca yan dikişi düzeltmeyi unutma.", "Kol evi");
            n(16, "Robada pastal payı 1 cm yetiyor.", "Arka beden");
            n(15, "Gerber'de simetrik parça kısayolu.", "");
            d.Bitenler.Add(new BitenModel { Ad = "ÖRNEK-19", Tarih = new DateTime(2026, 12, 9), Saniye = 9 * 3600 + 2400 });
            d.Bitenler.Add(new BitenModel { Ad = "ÖRNEK-21", Tarih = new DateTime(2026, 12, 16), Saniye = 7 * 3600 + 900 });
            return d;
        }

        static readonly Yer Kal = new Yer("Gerber, kalıp", Tur.Kalip), Pas = new Yer("Gerber, pastal", Tur.Is), Ele = new Yer(Taniyici.Asorti, Tur.Is), Olc = new Yer(Taniyici.Olcu, Tur.Is), Exc = new Yer("Excel", Tur.Is), Yt = new Yer("YouTube", Tur.Oyalanma, true),
            Ins = new Yer("Instagram", Tur.Oyalanma, true), Alf = new Yer("Alfa2", Tur.Oyun, true), Goo = new Yer("Google", Tur.Is, true), Win = new Yer("Windows", Tur.Is), Cla = new Yer("Claude", Tur.Is), Wha = new Yer("WhatsApp", Tur.Is);

        /// <summary>"8:02 K70 P12 Y6 -10 K55": saat, sonra yer harfi ve dakika; "-" boş</summary>
        static void Gorulen(GozDefteri g, int gun, string s)
        {
            string[] p = s.Split(' '), b = p[0].Split(':');
            DateTime t = new DateTime(2026, 12, gun, int.Parse(b[0]), int.Parse(b[1]), 0);
            for (int i = 1; i < p.Length; i++)
            {
                int dk = int.Parse(p[i].Substring(1));
                Yer y = null;
                switch (p[i][0]) { case 'K': y = Kal; break; case 'P': y = Pas; break; case 'E': y = Ele; break; case 'X': y = Exc; break; case 'Y': y = Yt; break; case 'I': y = Ins; break; case 'A': y = Alf; break; case 'G': y = Goo; break; case 'W': y = Win; break; case 'C': y = Cla; break; case 'H': y = Wha; break; case 'O': y = Olc; break; }
                for (int k = 0; k < dk * 60; k++) { t = t.AddSeconds(1); if (y != null) g.Isle(t.AddSeconds(-1), 1, y); }
            }
        }

        static void OrnekGoz(GozDefteri g)
        {
            Gorulen(g, 14, "8:05 K40 Y12 K45 I9 K50 W2 E12 K53 -30 P95 O60 X25 Y20 -12 P70 G8 E40");
            Gorulen(g, 15, "8:10 K25 A18 K35 I14 O40 K38 H7 K22 -34 P110 Y16 E45 -10 P60 X30 H6 I12");
            Gorulen(g, 16, "8:02 K72 W1 K40 Y8 K53 E10 K40 -30 E75 P120 -15 P55 X20 I10");
            Gorulen(g, 17, "8:04 K65 I6 K62 G3 K65 -30 P130 E50 -10 X35 P40 Y9");
            Gorulen(g, 18, "8:03 K80 W2 K50 Y5 K53 H8 -30 P90 O60 -12 P75 X20");
            Gorulen(g, 21, "8:01 K75 W2 K60 I4 K71 -32 P100 O55 -10 P60 X30 G6");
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

        public static int Calistir(string[] a)
        {
            klasor = a[1];
            Directory.CreateDirectory(klasor);
            if (a.Length > 2) olcek = float.Parse(a[2], CultureInfo.InvariantCulture);
            Saat.Kaynak = () => simdi;
            DateTime b = new DateTime(2026, 12, 22);
            Action<Pencere, string> uzeri = (p, id) => Yaz(p, "uzerinde", id);
            Action<Defter, int> bugun = (x, sn) => x.AlYadaAc(b).Saniye = sn;

            Ciz("01-baslamadi", Ornek(), b.AddHours(8.05), null);
            Defter d = new Defter();
            Ciz("02-ilk-acilis", d, b.AddHours(8.05), null);
            d = Ornek(); bugun(d, 5077); d.Calisiyor = true; d.Nabiz = b.AddHours(9.6);
            Ciz("03-suruyor", d, b.AddHours(9.6), null);
            d = Ornek(); bugun(d, 5077); d.Al(new DateTime(2026, 12, 21)).Nereden = "";
            d.Calisiyor = true; d.Nabiz = b.AddHours(9.6); d.Model = "";
            Ciz("04-suruyor-notsuz", d, b.AddHours(9.6), null);
            d = Ornek(); bugun(d, 11404); d.Calisiyor = true; d.Nabiz = b.AddHours(11.4);
            Ciz("05-halka-kapandi", d, b.AddHours(11.4), p => { ((BugunSayfa)Oku(p, "bugunSayfa")).HalkaKapandi(); });
            d = Ornek(); bugun(d, 11404);
            Ciz("06-durdu", d, b.AddHours(12), null);
            d = Ornek(); bugun(d, 11404); d.Al(b).Ogrendim = "Kol evinde 2 cm esneme bırakınca oturdu, bunu her modelde dene."; d.Al(b).Nereden = "Yaka serisi";
            Ciz("07-notlar", d, b.AddHours(12), p => Yaz(Oku(p, "bugunSayfa"), "sifirSor", true));
            d = Ornek(); d.Al(new DateTime(2026, 12, 21)).Saniye = 1800; d.Al(new DateTime(2026, 12, 21)).Nereden = "";
            Ciz("08-tehlike", d, b.AddHours(8), p => ((BugunSayfa)Oku(p, "bugunSayfa")).Hatirlat("sabah"));
            d = Ornek(); d.Gunler.Remove(new DateTime(2026, 12, 21)); d.Gunler.Remove(new DateTime(2026, 12, 18));
            Ciz("09-kirildi", d, b.AddHours(8), null);
            d = Ornek(); bugun(d, 4000);
            Ciz("10-model-bitti", d, b.AddHours(10), p => typeof(BugunSayfa).GetMethod("ModelBitti", Ozel).Invoke(Oku(p, "bugunSayfa"), null));
            d = Ornek(); bugun(d, 4000);
            Ciz("11-kendi-durdu", d, b.AddHours(13), p => ((BugunSayfa)Oku(p, "bugunSayfa")).KendiDurdu(b.AddHours(11).AddMinutes(58)));
            // Göz
            Action<Pencere, Yer, int, bool, float, float> gozac = (p, y, sn, catik, fx, fy) =>
            {
                p.GozAcik = true; p.OyalanmaYeri = y;
                object n = Oku(p, "nobetci"); Yaz(n, "oyalanmaSn", sn);
                typeof(Nobetci).GetProperty("KasCatik").SetValue(n, catik, null);
                ((BugunSayfa)Oku(p, "bugunSayfa")).Fare = () => new PointF(fx, fy);
            };
            d = Ornek(); bugun(d, 5077); d.Al(b).GozSayisi = 1;
            Ciz("13-goz", d, b.AddHours(9.6).AddSeconds(1), p => { Gorulen(p.Gd, 22, "8:03 K85"); gozac(p, Ins, 8, false, -300, -120); });
            d = Ornek(); bugun(d, 5077); d.Al(b).GozSayisi = 3;
            Ciz("14-goz-catik", d, b.AddHours(9.6).AddSeconds(1), p => { Gorulen(p.Gd, 22, "8:03 K70 Y4 K11"); gozac(p, Yt, 13, true, 260, 90); });
            d = Ornek(); bugun(d, 5077); d.Calisiyor = true; d.Nabiz = b.AddHours(9.6);
            Ciz("15-cizerken-goz", d, b.AddHours(9.6), p => p.Simdiki = Kal);
            Ciz("28-whatsapp", d, b.AddHours(9.6), p => { p.Simdiki = Wha; p.Disarida = b.AddHours(9.5); });
            Ciz("16-disarida", d, b.AddHours(9.6), p => { p.Simdiki = Pas; p.Disarida = b.AddHours(9.5); });
            Ciz("17-mola", d, b.AddHours(9.6), p => ((BugunSayfa)Oku(p, "bugunSayfa")).Soyle("1 saattir çiziyorsun, güzel.", "5 dakika kalk: su iç, esne, uzağa bak. Telefon dinlendirmiyor.", Renk.Vurgu, 300));
            Ciz("18-indirdi", d, b.AddHours(9.6), p => ((BugunSayfa)Oku(p, "bugunSayfa")).Soyle("Süre doldu, siteyi indirdim.", "Kalıba dön, kaldığın yerden sür.", Renk.Uyari, 60));
            d = Ornek();
            Ciz("19-deneme", d, b.AddHours(10.5), p => { p.Deneme = b.AddHours(10.5).AddSeconds(561); ((BugunSayfa)Oku(p, "bugunSayfa")).Soyle("Deneme başladı.", "Şimdi Instagram, YouTube ya da Alfa2'yi aç.", Renk.Vurgu, 600); });

            d = Ornek(); bugun(d, 9000);
            Ciz("12-ogle", d, b.AddHours(12), p => ((BugunSayfa)Oku(p, "bugunSayfa")).Hatirlat("ogle"));

            d = Ornek(); bugun(d, 11404); foreach (int g in new[] { 14, 15, 16, 17, 18, 21 }) d.Al(new DateTime(2026, 12, g)).GozSayisi = 22 - g;
            Ciz("24-gun", d, b.AddHours(12), p => p.GunRaporuAc(new DateTime(2026, 12, 15)));
            Ciz("25-gun-iyi", d, b.AddHours(12), p => p.GunRaporuAc(new DateTime(2026, 12, 18)));
            Ciz("26-gun-tur", d, b.AddHours(12), p => { p.GunRaporuAc(new DateTime(2026, 12, 15)); Yaz(Oku(p, "raporSayfa"), "acikYer", "sYouTube"); Yaz(Oku(p, "raporSayfa"), "kaydir", 150f); });
            Ciz("27-gun-bugun", d, b.AddHours(12), p => { Gorulen(p.Gd, 22, "8:03 K60 I4 K45 P12 K85"); p.GunRaporuAc(b); });
            Ciz("20-takvim", d, b.AddHours(12), p => p.TakvimAc(new DateTime(2026, 12, 18)));
            Ciz("21-takvim-duzelt", d, b.AddHours(12), p => { p.TakvimAc(new DateTime(2026, 12, 15)); Yaz(Oku(p, "takvimSayfa"), "duzelt", true); });
            Ciz("22-takvim-kasim", d, b.AddHours(12), p => p.TakvimAc(new DateTime(2026, 11, 12)));
            Ciz("23-yil", d, b.AddHours(12), p => { p.TakvimAc(b); Yaz(Oku(p, "takvimSayfa"), "yil", true); uzeri(p, "ay10"); });

            Ciz("30-hafta", d, b.AddHours(12), p => p.RaporAc());
            Ciz("31-gecen-hafta", d, b.AddHours(12), p => { p.RaporAc(); Yaz(Oku(p, "raporSayfa"), "bas", new DateTime(2026, 12, 14)); });
            Ciz("32-ay", d, b.AddHours(12), p => { p.RaporAc(); ((RaporSayfa)Oku(p, "raporSayfa")).DonemSec(Donem.Ay); });
            Ciz("33-ay-alt", d, b.AddHours(12), p =>
            {
                p.RaporAc();
                ((RaporSayfa)Oku(p, "raporSayfa")).DonemSec(Donem.Ay);
                using (var im = new Bitmap(320, 460)) using (Graphics g = Graphics.FromImage(im)) p.Boya(g);
                Yaz(Oku(p, "raporSayfa"), "kaydir", 190f); uzeri(p, "c9");
            });
            Defter k = Ornek(); k.Al(new DateTime(2026, 12, 21)).Saniye = 70 * 60; k.AlYadaAc(b).Saniye = 100 * 60; k.AlYadaAc(b.AddDays(1)).Saniye = 0;
            Ciz("34-kotuye", k, b.AddDays(1).AddHours(8), p => p.RaporAc());
            Ciz("36-kotuye-ana", k, b.AddDays(1).AddHours(8), null);
            k = Ornek(); foreach (int g in new[] { 14, 15, 16, 17, 18 }) k.Al(new DateTime(2026, 12, g)).Saniye = 95 * 60; k.Al(new DateTime(2026, 12, 21)).Saniye = 130 * 60; k.AlYadaAc(b).Saniye = 125 * 60;
            Ciz("37-iyiye", k, b.AddDays(1).AddHours(8), p => p.RaporAc());
            Ciz("35-bos-rapor", new Defter(), b.AddHours(8), p => p.RaporAc());
            Ciz("40-ayarlar", d, b.AddHours(12), p => { p.YeniSurum = new GuncellemeBilgisi { Surum = "2.2.1" }; p.SayfaAc((Sayfa)Oku(p, "ayarSayfa")); });

            // Kendini ayarlayan hedef
            Action<string, int, int, string, DateTime> hedef = (ad, once, yeni, haber, gun) =>
            {
                Defter h = Ornek(); h.Gunler.Remove(new DateTime(2026, 12, 21)); h.HedefDk = yeni; h.HedefOnceki = once; h.HedefHaber = haber;
                if (yeni < once) foreach (int g in new[] { 14, 16, 17 }) h.Al(new DateTime(2026, 12, g)).Saniye = 70 * 60;
                Ciz(ad, h, gun, p => ((BugunSayfa)Oku(p, "bugunSayfa")).HedefSoyle());
            };
            hedef("41-hedef-artti", 180, 195, "hafta", new DateTime(2026, 12, 21, 8, 1, 0));
            hedef("42-hedef-indi", 180, 165, "hafta", new DateTime(2026, 12, 21, 8, 1, 0));
            d = new Defter { HedefHaber = "ilk", HedefOnceki = 180 };
            Ciz("43-hedef-ilk", d, b.AddHours(11.3), p => ((BugunSayfa)Oku(p, "bugunSayfa")).HedefSoyle());
            d = Ornek(); bugun(d, 11404);
            Ciz("44-ayarlar", d, b.AddHours(12), p => p.AyarAc());

            // Yazdırma sayfası
            simdi = b.AddHours(12);
            var gz = new GozDefteri(); OrnekGoz(gz);
            for (int i = 0; i < 3; i++)
                using (var im = new Bitmap(827, 1169))
                using (Graphics g = Graphics.FromImage(im))
                using (var bel = i == 2 ? new Yazici.Belge(d, gz, new DateTime(2026, 12, 15)) : new Yazici.Belge(d, gz, Rapor.Hazirla(d, i == 1 ? new DateTime(2026, 12, 1) : new DateTime(2026, 12, 14), i == 1, b)))
                {
                    g.Clear(Color.White);
                    bel.Sayfala(g, new Rectangle(0, 0, 827, 1169));
                    im.Save(Path.Combine(klasor, new[] { "50-yazdir-hafta.png", "51-yazdir-ay.png", "52-yazdir-gun.png" }[i]), ImageFormat.Png);
                }
            return 0;
        }
    }
}
