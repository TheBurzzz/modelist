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
            var d = new Defter { Model = "ÖRNEK-24", ModelSaniye = 4 * 3600 + 1500 };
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

        static void Ciz(string ad, Defter d, DateTime saat, Action<Pencere> hazirla, float s = 0)
        {
            simdi = saat;
            using (var p = new Pencere(d, true, false))
            {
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
            d = Ornek(); bugun(d, 9000);
            Ciz("12-ogle", d, b.AddHours(12), p => ((BugunSayfa)Oku(p, "bugunSayfa")).Hatirlat("ogle"));

            d = Ornek(); bugun(d, 11404);
            Ciz("20-takvim", d, b.AddHours(12), p => p.TakvimAc(new DateTime(2026, 12, 18)));
            Ciz("21-takvim-duzelt", d, b.AddHours(12), p => { p.TakvimAc(new DateTime(2026, 12, 15)); Yaz(Oku(p, "takvimSayfa"), "duzelt", true); });
            Ciz("22-takvim-kasim", d, b.AddHours(12), p => p.TakvimAc(new DateTime(2026, 11, 12)));
            Ciz("23-yil", d, b.AddHours(12), p => { p.TakvimAc(b); Yaz(Oku(p, "takvimSayfa"), "yil", true); uzeri(p, "ay10"); });

            Ciz("30-hafta", d, b.AddHours(12), p => p.RaporAc());
            Ciz("31-gecen-hafta", d, b.AddHours(12), p => { p.RaporAc(); Yaz(Oku(p, "raporSayfa"), "bas", new DateTime(2026, 12, 14)); });
            Ciz("32-ay", d, b.AddHours(12), p => { p.RaporAc(); ((RaporSayfa)Oku(p, "raporSayfa")).DonemSec(true); });
            Ciz("33-ay-alt", d, b.AddHours(12), p =>
            {
                p.RaporAc();
                ((RaporSayfa)Oku(p, "raporSayfa")).DonemSec(true);
                using (var im = new Bitmap(320, 460)) using (Graphics g = Graphics.FromImage(im)) p.Boya(g);
                Yaz(Oku(p, "raporSayfa"), "kaydir", 190f); uzeri(p, "c9");
            });
            Defter k = Ornek(); k.Al(new DateTime(2026, 12, 21)).Saniye = 70 * 60; k.AlYadaAc(b).Saniye = 100 * 60; k.AlYadaAc(b.AddDays(1)).Saniye = 0;
            Ciz("34-kotuye", k, b.AddDays(1).AddHours(8), p => p.RaporAc());
            Ciz("36-kotuye-ana", k, b.AddDays(1).AddHours(8), null);
            k = Ornek(); foreach (int g in new[] { 14, 15, 16, 17, 18 }) k.Al(new DateTime(2026, 12, g)).Saniye = 95 * 60; k.Al(new DateTime(2026, 12, 21)).Saniye = 130 * 60; k.AlYadaAc(b).Saniye = 125 * 60;
            Ciz("37-iyiye", k, b.AddDays(1).AddHours(8), p => p.RaporAc());
            Ciz("35-bos-rapor", new Defter(), b.AddHours(8), p => p.RaporAc());
            Ciz("40-ayarlar", d, b.AddHours(12), p => { p.YeniSurum = new GuncellemeBilgisi { Surum = "2.0.1" }; p.SayfaAc((Sayfa)Oku(p, "ayarSayfa")); });

            // Yazdırma sayfası
            simdi = b.AddHours(12);
            foreach (bool ay in new[] { false, true })
                using (var im = new Bitmap(827, 1169))
                using (Graphics g = Graphics.FromImage(im))
                using (var bel = new Yazici.Belge(d, Rapor.Hazirla(d, ay ? new DateTime(2026, 12, 1) : new DateTime(2026, 12, 14), ay, b)))
                {
                    g.Clear(Color.White);
                    bel.Sayfala(g, new Rectangle(0, 0, 827, 1169), null);
                    im.Save(Path.Combine(klasor, ay ? "51-yazdir-ay.png" : "50-yazdir-hafta.png"), ImageFormat.Png);
                }
            return 0;
        }
    }
}
