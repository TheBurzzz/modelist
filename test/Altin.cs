using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Modelist
{
    /// <summary>
    /// Telefondaki hesaplar buradakilerin aynısı olmalı: uydurma bir defter ile bütün hesapların sonuçlarını dosyaya yazar,
    /// telefon uygulamasının testi aynı defterden aynı sonuçları çıkarır.
    ///   dotnet run --project test -- altin mobil/cekirdek/src/test/resources
    /// </summary>
    static class Altin
    {
        static readonly DateTime Bugun = new DateTime(2026, 12, 23);

        static string T(DateTime t) { return t.ToString("yyyy-MM-dd"); }
        static string B(bool b) { return b ? "1" : "0"; }
        static string Uc(DateTime? t) { return t == null ? "-" : T(t.Value); }

        static void Ornek(out Defter d, out GozDefteri g)
        {
            var r = new Random(23);
            d = Defter.Oku("hedefdk=135\r\notohedef=1\r\nhedefonceki=120\r\nogle=12:00\r\nissonu=18:00\r\ncumartesi=0\r\ntur=I|ornek-kalip.com\r\ntur=D|Hesap Makinesi\r\nkonum=5,5\r\n");
            d.GelisBasi = new DateTime(2026, 11, 2);
            d.SonGun = Bugun;
            g = new GozDefteri();
            var yerler = new[]
            {
                new Yer(Taniyici.GerberKalip, Tur.Kalip), new Yer(Taniyici.GerberPastal, Tur.Is), new Yer(Taniyici.Asorti, Tur.Is), new Yer("Excel", Tur.Is), new Yer("WhatsApp", Tur.Is, true, "web.whatsapp.com"),
                new Yer("E-posta", Tur.Is, true, "outlook.com"), new Yer("Google", Tur.Is, true, "google.com"), new Yer("ornek-kalip.com", Tur.Gezinme, true, "ornek-kalip.com"), new Yer("haber.com", Tur.Gezinme, true, "haber.com"),
                new Yer("Chrome", Tur.Is, true), new Yer("YouTube", Tur.Oyalanma, true, "youtube.com"), new Yer("Örnek oyun", Tur.Oyun, true, "oyun.com"), new Yer("Hesap Makinesi", Tur.Diger), new Yer(Taniyici.GerberExplorer, Tur.Is),
            };
            for (DateTime t = new DateTime(2026, 8, 5); t <= Bugun; t = t.AddDays(1))
            {
                bool hs = t.DayOfWeek == DayOfWeek.Saturday || t.DayOfWeek == DayOfWeek.Sunday;
                if (r.Next(100) < (hs ? 88 : 12)) continue;         // boş gün
                Gun k = d.AlYadaAc(t);
                k.Hedef = t.Month < 10 ? 7200 : t.Month < 12 ? 8100 : 7200 + 900 * r.Next(3);
                if (r.Next(100) < 4) { d.IzinYaz(t, new IzinKaydi { Durum = IzinKaydi.Izinli, An = t.AddHours(8) }); continue; }
                k.Saniye = r.Next(100) < 9 ? 0 : (int)(k.Hedef * (0.25 + r.NextDouble() * (t.Month == 11 ? 0.8 : 1.25)));
                if (t >= d.GelisBasi && r.Next(100) < 95) k.Gelis = 500 + r.Next(60);
                k.GozSayisi = r.Next(4);
                if (t < new DateTime(2026, 11, 20)) continue;
                DateTime an = t.AddMinutes(k.Gelis > 0 ? k.Gelis : 515);
                for (int dk = 0; dk < 480 + r.Next(80);)
                {
                    int n = 1 + r.Next(r.Next(4) == 0 ? 70 : 12);
                    Yer y = yerler[r.Next(3) == 0 ? 0 : r.Next(yerler.Length)];
                    if (r.Next(12) != 0) for (int i = 0; i < n; i++) g.Isle(an.AddMinutes(dk + i), 60 - (i == 0 ? r.Next(40) : 0), y);
                    dk += n;
                }
            }
        }

        public static void Yaz(string klasor)
        {
            Defter d;
            GozDefteri g;
            Ornek(out d, out g);
            // Önceden işaretlenen izinler: 24 Aralık, 31 Aralık ve 4–6 Ocak (arada tatil ve hafta sonu); 29'u kaldırılmış
            foreach (int g2 in new[] { 1, 6, 8, 12, 13, 14 }) d.IzinYaz(Bugun.AddDays(g2), new IzinKaydi { Durum = g2 == 6 ? IzinKaydi.Yok : IzinKaydi.Izinli, An = Bugun.AddHours(9).AddMinutes(g2) });
            d = Defter.Oku(d.Yaz());        // boş günler dosyaya yazılmaz
            string paket = TelefonPaketi.Hazirla(d, g, new DateTime(2026, 12, 23, 16, 52, 10), default(DateTime), true, d.Saniye(Bugun) + 35);
            // Telefon da ayarlardaki türleri eski kayıtlara uygular
            foreach (GozGunu x in g.Gunler.Values) foreach (YerSuresi y in x.Yerler) { char t; if (d.Turler.TryGetValue(y.Ad, out t)) y.Tur = t; }

            var s = new StringBuilder();
            Action<object[]> satir = v => s.Append(string.Join("|", v)).Append('\n');
            Action<string, object[]> yaz = (ad, v) => satir(new object[] { ad }.Concat(v).ToArray());
            foreach (int n in new[] { 0, 1, 59, 60, 61, 3599, 3600, 3661, 7200, 8099, 36000, 360000 }) yaz("sure", new object[] { n, Sure.Uzun(n), Sure.Kalan(n), Sure.Kisa(n), Sure.Kronometre(n), Sure.Toplam(n) });
            for (int dk = 480; dk < 1140; dk += 7) yaz("saatte", new object[] { dk, Sure.SaatteYazisi(Bugun.AddMinutes(dk)) });
            for (int saat = 7; saat < 21; saat++) yaz("saatte", new object[] { saat * 60, Sure.SaatteYazisi(Bugun.AddHours(saat)) });

            DateTime ilk = Zincir.Ilk(d).Value;
            for (DateTime t = Bugun.AddDays(-60); t <= Bugun.AddDays(20); t = t.AddDays(1))
                yaz("izin", new object[] { T(t), B(Izin.Var(d, t)), B(Izin.Olur(d, t, Bugun)), Izin.Say(d, t), T(Izin.Donus(d, t)), Uc(Izin.Uc(d, t, false)), Uc(Izin.Uc(d, t, true)), B(Izin.KayitVar(d, g, t)) });
            yaz("genel", new object[] { T(ilk), HedefPlani.Aliskanlik(d), d.ToplamSaniye });
            for (DateTime t = ilk.AddDays(-5); t <= Bugun.AddDays(5); t = t.AddDays(1))
                yaz("gun", new object[] { T(t), d.Saniye(t), d.HedefOf(t), B(Zincir.Zorunlu(d, t)), B(Zincir.Halka(d, t)), B(Zincir.Kacan(d, t, Bugun)), B(Zincir.Kirildi(d, t, Bugun)), B(Zincir.ResmiTatil(t)) });
            for (DateTime t = ilk; t <= Bugun; t = t.AddDays(1))
            {
                HedefPlani.Hafta h = HedefPlani.Say(d, Rapor.HaftaBasi(t), t);
                yaz("zincir", new object[] { T(t), Zincir.Say(d, t), Zincir.EnUzun(d, t), B(Zincir.Tehlikede(d, t)), h.Gun, h.Kapanan, HedefPlani.Gereken(d, t) });
            }
            Action<DateTime, bool, DateTime> rapor = (bas, ay, bugun) =>
            {
                Rapor r = Rapor.Hazirla(d, bas, ay, bugun);
                yaz("rapor", new object[] { T(bas), B(ay), T(bugun), T(r.Son), B(r.Suruyor), r.Toplam, r.GunSayisi, r.HalkaSayisi, r.IsGunu, r.Ortalama, r.OncekiOrtalama, r.HedefOrtalama, r.Gidis, r.Yon, r.Baslik, r.Aciklama, r.Adim });
            };
            for (DateTime t = Rapor.HaftaBasi(ilk.AddDays(-14)); t <= Bugun.AddDays(7); t = t.AddDays(7)) rapor(t, false, Bugun);
            for (DateTime t = Rapor.AyBasi(ilk.AddMonths(-1)); t <= Bugun; t = t.AddMonths(1)) rapor(t, true, Bugun);
            for (DateTime t = new DateTime(2026, 11, 2); t <= Bugun; t = t.AddDays(1)) { rapor(Rapor.HaftaBasi(t), false, t); rapor(Rapor.AyBasi(t), true, t); }

            Func<List<YerSuresi>, string> liste = null;
            liste = l => string.Join(";", l.Select(y => y.Ad + "," + y.Tur + "," + B(y.Site) + "," + y.Saniye + (y.Alt == null ? "" : "[" + liste(y.Alt) + "]")));
            foreach (var x in g.Gunler) yaz("goz", new object[] { T(x.Key), x.Value.EnUzunKalip(), x.Value.Toplam(Tur.IsGibi), x.Value.Toplam(Tur.Disi), string.Join(",", x.Value.Parcalar().Select(p => p.Bas + "-" + p.Son + ":" + p.Sira)) });
            foreach (DateTime t in new[] { Bugun, new DateTime(2026, 12, 21), new DateTime(2026, 12, 14), new DateTime(2026, 12, 1), new DateTime(2026, 11, 1) })
            {
                DateTime son = t.Day == 1 ? t.AddMonths(1).AddDays(-1) : t == Bugun ? t : t.AddDays(6);
                List<YerSuresi> l = g.Topla(t, son);
                yaz("topla", new object[] { T(t), T(son), g.GunSayisi(t, son), liste(l) });
                yaz("isler", new object[] { T(t), T(son), liste(Taniyici.Internetle(l.Where(v => !Tur.Disi(v.Tur)).ToList())) });
            }

            Anahtar a = Anahtar.Oku("MODELIST1:AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8");
            yaz("anahtar", new object[] { a.Yazi, a.Konu, a.TelefonKonusu });
            yaz("zarf", new object[] { "Şamil, ğüşıöç 1 sa 20 dk", Convert.ToBase64String(a.Kapat("Şamil, ğüşıöç 1 sa 20 dk", Enumerable.Range(1, 16).Select(x => (byte)x).ToArray())) });

            Directory.CreateDirectory(klasor);
            File.WriteAllText(Path.Combine(klasor, "ornek.txt"), paket, new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(klasor, "beklenen.txt"), s.ToString(), new UTF8Encoding(false));
            Console.WriteLine("ornek.txt " + paket.Length + ", beklenen.txt " + s.ToString().Split('\n').Length + " satır; şifreli paket " + a.Kapat(paket).Length + " bayt");
        }
    }
}
