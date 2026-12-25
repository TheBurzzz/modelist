using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Modelist
{
    static class Test
    {
        static int gecen, kalan;
        static void Bak(string ad, bool dogru) { if (dogru) gecen++; else { kalan++; Console.WriteLine("  KALDI: " + ad); } }
        static void Esit<T>(string ad, T beklenen, T bulunan)
        {
            bool ok = EqualityComparer<T>.Default.Equals(beklenen, bulunan);
            if (ok) gecen++; else { kalan++; Console.WriteLine("  KALDI: " + ad + "  beklenen=<" + beklenen + "> bulunan=<" + bulunan + ">"); }
        }
        static DateTime G(int a, int g) { return new DateTime(2026, a, g); }
        static DateTime S(int a, int g, int s, int dk = 0, int sn = 0) { return new DateTime(2026, a, g, s, dk, sn); }
        static readonly TimeSpan Yok = TimeSpan.Zero;

        /// <summary>"12-07:180 12-08:60" biçiminden defter (gün:dakika; i = izinli)</summary>
        static Defter Kur(string s, int hedefDk = 180)
        {
            var d = new Defter { HedefDk = hedefDk };
            foreach (string p in s.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] x = p.Split(':'); string[] t = x[0].Split('-');
                Gun g = d.AlYadaAc(G(int.Parse(t[0]), int.Parse(t[1])));
                if (x[1] == "i") g.Izinli = true; else g.Saniye = int.Parse(x[1]) * 60;
            }
            return d;
        }

        static int Main(string[] arg)
        {
            if (arg.Length == 2 && arg[0] == "altin") { Altin.Yaz(arg[1]); return 0; }
            Sureler(); Zincirler(); SayacT(); AyrilisT(); DokunusT(); GelisT(); Raporlar(); Hatirlatmalar(); Dosya(); Tanima(); GozDefteriT(); NobetciT(); HedefT(); PdfT(); TelefonT(); IzinT();
            Console.WriteLine(gecen + " geçti, " + kalan + " kaldı");
            return kalan == 0 ? 0 : 1;
        }

        // ---------------------------------------------------------------- izin
        static IzinKaydi Iz(int durum, DateTime an) { return new IzinKaydi { Durum = durum, An = an }; }

        static void IzinT()
        {
            // 24 Aralık 2026 perşembe; 31'i perşembe, 1 Ocak resmî tatil (cuma), 4 Ocak pazartesi
            DateTime bugun = G(12, 25), ocak1 = new DateTime(2027, 1, 1), ocak4 = new DateTime(2027, 1, 4);
            var g = new GozDefteri();
            Defter d = Kur("12-22:180 12-23:180 12-24:180");
            d.GelisBasi = G(12, 22); d.SonGun = bugun;

            // Önceden işaretleme: iş günü sayılmaz, zincir atlar, bir şey silinmez
            Esit("ileri gün", Izin.Sonuc.Degisti, Izin.Uygula(d, g, G(12, 31), Iz(1, S(12, 25, 10, 48))));
            Bak("işaretli", Izin.Var(d, G(12, 31)) && !Zincir.Zorunlu(d, G(12, 31)) && Zincir.IsGunu(d, G(12, 31)));
            Esit("dönüş: tatil ve hafta sonu atlanır", ocak4, Izin.Donus(d, G(12, 31)));
            Esit("bir gün", 1, Izin.Say(d, G(12, 31))); Esit("öbür gün izinli değil", 0, Izin.Say(d, G(12, 30)));

            // Uzatma ve kısaltma: hafta sonu ile tatili atlar, en az bir gün kalır
            Esit("uzar", ocak4, Izin.Uc(d, G(12, 31), true).Value);
            Izin.Uygula(d, g, ocak4, Iz(1, S(12, 25, 10, 48)));
            Esit("iki iş günü", 2, Izin.Say(d, G(12, 31))); Esit("ortasından", 1, Izin.Say(d, ocak4)); Esit("dönüş 5 Ocak", ocak4.AddDays(1), Izin.Donus(d, G(12, 31)));
            Esit("kısalır: son gün", ocak4, Izin.Uc(d, G(12, 31), false).Value); Bak("tek gün kısalmaz", Izin.Uc(d, ocak4, false) == null);
            Defter c = Kur("12-23:180 12-24:i 12-25:20"); Bak("çizilmiş güne uzamaz", Izin.Uc(c, G(12, 24), true) == null); Bak("izinsiz uzamaz", Izin.Uc(c, G(12, 28), true) == null);
            c = Kur("12-23:180 12-25:i"); c.Cumartesi = true; Esit("cumartesi iş günüyse ona uzar", G(12, 26), Izin.Uc(c, G(12, 25), true).Value);
            c = Kur("12-01:180"); for (int i = 0; i < 100; i++) if (Zincir.IsGunu(c, G(12, 2).AddDays(i))) Izin.Uygula(c, g, G(12, 2).AddDays(i), Iz(1, S(12, 1, 9)));
            Esit("en çok 60 gün", 60, Izin.Say(c, G(12, 2))); Bak("60'tan uzamaz", Izin.Uc(c, G(12, 2), true) == null);

            // Nerede işaretlenebilir
            Bak("bugün ve sonrası", Izin.Olur(d, bugun, bugun) && Izin.Olur(d, G(12, 30), bugun)); Bak("halkası kapanan gün değil", !Izin.Olur(d, G(12, 24), bugun));
            Bak("hafta sonu, tatil değil", !Izin.Olur(d, G(12, 26), bugun) && !Izin.Olur(d, ocak1, bugun)); Bak("kayıtlardan önce değil", !Izin.Olur(d, G(12, 21), bugun));
            Bak("boş defterde bugünden sonrası", Izin.Olur(new Defter(), bugun, bugun) && !Izin.Olur(new Defter(), G(12, 24), bugun));

            // En son yapılan geçerli; aynısı yeniden gelirse değişmez
            Esit("aynısı", Izin.Sonuc.Degismedi, Izin.Uygula(d, g, G(12, 31), Iz(1, S(12, 25, 10, 48)))); Esit("eskisi", Izin.Sonuc.Degismedi, Izin.Uygula(d, g, G(12, 31), Iz(0, S(12, 25, 10, 47))));
            Esit("kaldırma", Izin.Sonuc.Degisti, Izin.Uygula(d, g, G(12, 31), Iz(0, S(12, 25, 11)))); Bak("kalktı, gün boş kalmaz", !Izin.Var(d, G(12, 31)) && d.Al(G(12, 31)) == null);
            Esit("kaldırdıktan sonra eski işaret gelirse", Izin.Sonuc.Degismedi, Izin.Uygula(d, g, G(12, 31), Iz(1, S(12, 25, 10, 48)))); Bak("geri gelmez", !Izin.Var(d, G(12, 31)));
            Esit("an: şimdi", S(12, 25, 12), Izin.An(d, G(12, 31), S(12, 25, 12))); Esit("an: saat geri olsa da sonra", S(12, 25, 11, 0, 1), Izin.An(d, G(12, 31), S(12, 25, 10))); Esit("an: hiç yoksa", S(12, 25, 10), Izin.An(d, G(12, 30), S(12, 25, 10).AddMilliseconds(700)));

            // Hasta gün: birisi dokunmuş, birkaç dakika bakmış → silinir
            Func<int, int, int, Defter> dokunulmus = (kalipSn, goz, bas) =>
            {
                Defter x = Kur("12-22:180 12-23:180 12-24:180"); x.GelisBasi = G(12, 22); x.SonGun = bugun; g.GunuSil(bugun);
                Gun k = x.AlYadaAc(bugun); k.Gelis = bas; k.Saniye = kalipSn; k.GozSayisi = 1;
                if (goz > 0) g.Isle(bugun.AddMinutes(bas), goz, Pas);
                if (kalipSn > 0) g.Isle(bugun.AddMinutes(bas + 5), kalipSn, Kal);
                return x;
            };
            d = dokunulmus(0, 300, 515);
            Esit("kısa dokunma silinir", Izin.Sonuc.KayitSilindi, Izin.Uygula(d, g, bugun, Iz(1, S(12, 25, 9))));
            Bak("işe gelmemiş", d.Al(bugun).Gelis == 0 && d.Al(bugun).GozSayisi == 0 && g.Al(bugun) == null && Izin.Var(d, bugun) && !Izin.KayitVar(d, g, bugun)); Esit("silindiği yazılır", IzinKaydi.KayitSilindi, d.Izinler[bugun].Durum);
            // Telefonda sabah işaretlendi, bilgisayara öğlen ulaştı: arada çizen başkası
            d = dokunulmus(5400, 3600, 515);
            Esit("işaretten sonrakiler silinir", Izin.Sonuc.KayitSilindi, Izin.Uygula(d, g, bugun, Iz(1, S(12, 25, 8)))); Bak("hepsi", d.Saniye(bugun) == 0 && g.Al(bugun) == null);
            // Öğlene kadar çalıştı, sonra çıktı: durur
            d = dokunulmus(5400, 3600, 515);
            Esit("erken çıktığı gün durur", Izin.Sonuc.Degisti, Izin.Uygula(d, g, bugun, Iz(1, S(12, 25, 13)))); Bak("kayıtlar yerinde", d.Saniye(bugun) == 5400 && d.Al(bugun).Gelis == 515 && g.Al(bugun) != null && Izin.KayitVar(d, g, bugun));
            Bak("o gün kaçan sayılmaz", !Zincir.Kacan(d, bugun, G(12, 28)) && Zincir.Say(d, G(12, 28)) == 3);
            Esit("istenirse silinir", Izin.Sonuc.KayitSilindi, Izin.Uygula(d, g, bugun, Iz(2, S(12, 25, 13, 1)))); Bak("silindi", d.Saniye(bugun) == 0 && !Izin.KayitVar(d, g, bugun) && Izin.Var(d, bugun));
            d = dokunulmus(0, 700, 515); Izin.Uygula(d, g, bugun, Iz(1, S(12, 25, 13))); Bak("uzun ama kalıpsız kayıt da durur", Izin.KayitVar(d, g, bugun));
            // Aynı gün kaldırınca yeniden iş günü
            d = dokunulmus(0, 300, 515); Izin.Uygula(d, g, bugun, Iz(1, S(12, 25, 9))); Izin.Uygula(d, g, bugun, Iz(0, S(12, 25, 9, 1))); Bak("yeniden iş günü", Zincir.Zorunlu(d, bugun) && d.Al(bugun) == null);

            // Uyarı ve geliş: izinli günde susar
            d = dokunulmus(5400, 3600, 515); Izin.Uygula(d, g, bugun, Iz(1, S(12, 25, 13))); Bak("uyarı yok", Hatirlatici.Bak(d, S(12, 25, 13, 30), true, 4000) == null);

            // Dosya: yazılır, okunur, kaldırılmış olan da durur; bozuk satır çökertmez
            d = Kur("12-22:180"); Izin.Uygula(d, g, G(12, 31), Iz(1, S(12, 25, 10, 48, 5))); Izin.Uygula(d, g, G(12, 30), Iz(1, S(12, 25, 9))); Izin.Uygula(d, g, G(12, 30), Iz(0, S(12, 25, 9, 30)));
            string yazi = d.Yaz(); Defter e = Defter.Oku(yazi);
            Bak("yazıldı", yazi.Contains("izin=2026-12-31|1|2026-12-25T10:48:05\r\n") && yazi.Contains("izin=2026-12-30|0|2026-12-25T09:30:00\r\n")); Esit("aynı yazı", yazi, e.Yaz());
            Bak("okundu", Izin.Var(e, G(12, 31)) && !Izin.Var(e, G(12, 30)) && e.Izinler.Count == 2);
            foreach (string s in new[] { "", "2026-12-31", "2026-12-31|3|2026-12-25T10:48:05", "2026-12-31||2026-12-25T10:48:05", "2026-12-31|1|2026-12-25", "x|1|2026-12-25T10:48:05", "2026-12-31|1|2026-12-25T10:48:05|" }) Bak("izin değil: " + s, IzinKaydi.Oku(s) == null);

            // Deneme bitince kayıtlar geri döner ama arada konan izin kalır
            e = Defter.Oku(yazi); string once = e.Yaz(); Izin.Uygula(e, g, G(12, 29), Iz(1, S(12, 25, 11))); Izin.Uygula(e, g, G(12, 31), Iz(0, S(12, 25, 11))); e.KayitlariAl(Defter.Oku(once));
            Bak("denemede konan izin", Izin.Var(e, G(12, 29)) && !Izin.Var(e, G(12, 31)) && e.Saniye(G(12, 22)) == 180 * 60);

            // Telefona giden: ileri günler ve yeni değişiklikler; bir yıl öncesinin işareti gitmez
            Izin.Uygula(d, g, G(9, 1), Iz(1, S(9, 1, 8))); Izin.Uygula(d, g, G(12, 1), Iz(1, S(12, 1, 8)));
            Esit("giden izinler", "2026-12-01 2026-12-30 2026-12-31", string.Join(" ", Izin.Gidecek(d, S(12, 26, 9)).Select(x => x.Substring(0, 10))));
            string p = TelefonPaketi.Hazirla(d, g, S(12, 26, 9), G(12, 24), false, 0);
            Bak("pakette", p.Contains("\r\nizin=2026-12-31|1|2026-12-25T10:48:05\r\n") && p.Contains("\r\ngun=2026-12-31|0|10800|1\r\n"));
            string pg = TelefonPaketi.Govde(p); Izin.Uygula(d, g, G(12, 31), Iz(0, S(12, 26, 9))); Bak("izin değişince yeniden gider", TelefonPaketi.Govde(TelefonPaketi.Hazirla(d, g, S(12, 26, 9), G(12, 24), false, 0)) != pg);
            TelefonIstegi t = TelefonIstegi.Oku("istek=1\nbende=2026-12-24\nizin=2026-12-31|1|2026-12-25T10:48:05\nizin=bozuk\nizin=2026-12-30|0|2026-12-25T09:30:00\ncihaz=x\n");
            Esit("istekteki izinler", "2026-12-31|1|2026-12-25T10:48:05 2026-12-30|0|2026-12-25T09:30:00", string.Join(" ", t.Izinler.Select(x => x.Value.Yaz(x.Key)))); Bak("izinsiz istek", TelefonIstegi.Oku("istek=1\n").Izinler.Count == 0);
        }

        // ---------------------------------------------------------------- telefon
        static void TelefonT()
        {
            // Anahtar: karekodun içi, geri okunması, bozuk yazı
            Anahtar a = Anahtar.Yeni(), b = Anahtar.Yeni();
            Bak("her anahtar başka", a.Yazi != b.Yazi && a.Konu != b.Konu);
            Bak("karekoda sığar", Encoding.UTF8.GetByteCount(a.Yazi) <= Karekod.EnUzun);
            Esit("geri okunur", a.Konu, Anahtar.Oku(a.Yazi).Konu);
            Bak("konu tahmin edilmez, yazıda geçmez", a.Konu.Length == 29 && a.Konu.StartsWith("md-") && !a.Yazi.Contains(a.Konu.Substring(3)));
            foreach (string s in new[] { null, "", "MODELIST1:", "MODELIST1:kısa", "MODELIST1:AAAA", "CIKTI1:" + a.Yazi.Substring(10), a.Yazi + "AA" }) Bak("anahtar değil: " + s, Anahtar.Oku(s) == null);

            // Şifre: açılır, her seferinde başka, tek bit değişse ya da başka anahtarla açılmaz
            string metin = "paket=1\r\nyer=2026-12-23|K|p|60|Kalıp çizimi ğüşıöç\r\n" + new string('x', 5000);
            byte[] z = a.Kapat(metin);
            Esit("açılır", metin, a.Ac(z)); Bak("her zarf başka", !z.SequenceEqual(a.Kapat(metin)));
            Bak("başka anahtar açmaz", b.Ac(z) == null); Bak("boş", a.Ac(null) == null && a.Ac(new byte[10]) == null);
            foreach (int i in new[] { 0, 1, 16, 17, z.Length / 2, z.Length - 33, z.Length - 1 }) { byte[] y = (byte[])z.Clone(); y[i] ^= 1; Bak("bozuk bayt " + i, a.Ac(y) == null); }
            Bak("kısalmış", a.Ac(z.Take(z.Length - 16).ToArray()) == null);

            // Karekod: python'daki qrcode kitaplığının çizdiğiyle aynı
            bool[,] k = Karekod.Ciz("MODELIST1:AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8");
            var kare = new StringBuilder();
            foreach (bool x in k) kare.Append(x ? '1' : '0');
            using (var sha = System.Security.Cryptography.SHA256.Create())
                Esit("karekod", "65526352D5F19B6A72FC49D10B92D3AA0DAF19DFD6BC9F294555B6F4C6B0A839", BitConverter.ToString(sha.ComputeHash(Encoding.ASCII.GetBytes(kare.ToString()))).Replace("-", ""));

            // Paket: yalnız istenen günden sonrası; kara liste, pencere yeri ve hatırlatmalar gitmez
            Defter d = Defter.Oku("hedefdk=135\r\ntur=O|bir-site.com\r\nkara=2026-12-20||gizli-site.com\r\nkonum=5,5\r\n");
            var g = new GozDefteri();
            for (int i = 0; i < 4; i++) { Gun x = d.AlYadaAc(G(12, 20 + i)); x.Saniye = 600 * (i + 1); x.Hedef = 8100; x.GozSayisi = i; g.Isle(S(12, 20 + i, 9), 60, Kal); }
            string p = TelefonPaketi.Hazirla(d, g, S(12, 23, 14, 5, 9), G(12, 22), true, 2460);
            string[] satir = p.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
            Esit("başı", "paket=1 bilir=izin an=2026-12-23T14:05:09 bas=2026-12-22 kalipta=1 sn=2460", string.Join(" ", satir.Take(6))); Esit("sonu", "son=tamam", satir.Last());
            Esit("günler", 2, satir.Count(x => x.StartsWith("gun="))); Esit("göz sayıları", 2, satir.Count(x => x.StartsWith("gozsayi="))); Esit("yerler", 2, satir.Count(x => x.StartsWith("yer="))); Esit("şeritler", 2, satir.Count(x => x.StartsWith("serit=")));
            Bak("önceki gün yok", !p.Contains("2026-12-21")); Bak("tür düzeltmesi gider", p.Contains("tur=O|bir-site.com")); Bak("kara liste var", d.Yaz().Contains("gizli-site.com")); Bak("kara liste ve pencere gitmez", !p.Contains("gizli") && !p.Contains("konum"));
            string hepsi = TelefonPaketi.Hazirla(d, g, S(12, 23, 14, 5, 9), default(DateTime), false, 2460);
            Esit("en baştan", 4, hepsi.Split('\n').Count(x => x.StartsWith("gun="))); Bak("en baştan diye yazar", hepsi.Contains("bas=0001-01-01\r\n"));

            // Yalnız saat ilerlediyse yeniden gitmez; ışık ya da kayıt değişince gider
            Esit("saat değişti", TelefonPaketi.Govde(p), TelefonPaketi.Govde(TelefonPaketi.Hazirla(d, g, S(12, 23, 14, 9), G(12, 22), true, 2470)));
            Bak("ışık değişti", TelefonPaketi.Govde(p) != TelefonPaketi.Govde(TelefonPaketi.Hazirla(d, g, S(12, 23, 14, 5, 9), G(12, 22), false, 2460)));
            d.AlYadaAc(G(12, 23)).Saniye += 60;
            Bak("kayıt değişti", TelefonPaketi.Govde(p) != TelefonPaketi.Govde(TelefonPaketi.Hazirla(d, g, S(12, 23, 14, 5, 9), G(12, 22), true, 2460)));

            // Kapanırken: ışık söner, telefon bilgisayarın kapandığını bilir
            Esit("kapanışta", "kalipta=0 kapandi=1", string.Join(" ", TelefonPaketi.Kapanista(p).Split(new[] { "\r\n" }, StringSplitOptions.None).Where(x => x.StartsWith("kalipta=") || x.StartsWith("kapandi="))));
            Bak("kapanışta sonu aynı", TelefonPaketi.Kapanista(p).EndsWith("\r\nkapandi=1\r\nson=tamam\r\n"));

            // Telefonun isteği
            TelefonIstegi t = TelefonIstegi.Oku("istek=1\nbende=2026-12-21\nizle=1\ncihaz=Galaxy S25=x\n");
            Esit("bende", G(12, 21), t.Bende); Bak("izliyor", t.Izliyor); Esit("cihaz", "Galaxy S25=x", t.Cihaz);
            t = TelefonIstegi.Oku("istek=1\n");
            Bak("ilk istek hepsini ister", t.Bende == default(DateTime) && !t.Izliyor && t.Cihaz == "");
            Bak("kaldırma isteği", TelefonIstegi.Oku("istek=1\nkaldir=1\n").Kaldirdi && !t.Kaldirdi);
            Bak("istek değil", TelefonIstegi.Oku(p) == null && TelefonIstegi.Oku("") == null && TelefonIstegi.Oku(null) == null);
        }

        // ---------------------------------------------------------------- PDF
        /// <summary>Altı harflik yazı tipi: 0 kutu, 1 a, 2 b, 3 ş (1 ile 4'ten), 4 çengel, 5 kullanılmayan.</summary>
        static byte[] DenemeTipi()
        {
            Func<int[], byte[]> iki = v => v.SelectMany(x => new[] { (byte)(x >> 8), (byte)x }).ToArray();
            byte[][] harf = new byte[6][];
            for (int i = 0; i < 6; i++) harf[i] = iki(new[] { 1, 0, 0, 10 * i, 10 * i, 0, 0, 0 });
            harf[3] = iki(new[] { 0xFFFF, 0, 0, 0, 0, 0x0021, 1, 0, 0, 0x0009, 4, 0, 0, 0x4000 });
            var loca = new List<int> { 0 };
            foreach (byte[] h in harf) loca.Add(loca.Last() + h.Length / 2);
            var t = new SortedDictionary<string, byte[]>(StringComparer.Ordinal)
            {
                { "head", iki(new[] { 1, 0, 1, 0, 0, 0, 0x5F0F, 0x3CF5, 0, 2000, 0, 0, 0, 0, 0, 0, 0, 0, 0xFE0C, 2000, 1800, 0, 8, 2, 0, 0 }) },
                { "hhea", iki(new[] { 1, 0, 1800, 0xFE0C, 0, 2000, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 3 }) },
                { "maxp", iki(new[] { 1, 0, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }) },
                { "hmtx", iki(new[] { 500, 0, 1000, 0, 1200, 0, 0, 0, 0 }) },
                { "loca", iki(loca.ToArray()) },
                { "glyf", harf.SelectMany(h => h).ToArray() },
                // a-b fark ile, ş (015F) dizi ile
                { "cmap", iki(new[] { 0, 1, 3, 1, 0, 12, 4, 42, 0, 6, 0, 0, 0, 98, 0x15F, 0xFFFF, 0, 97, 0x15F, 0xFFFF, 0x10000 - 96, 0, 1, 0, 4, 0, 3 }) },
            };
            var bas = new List<byte>(iki(new[] { 1, 0, t.Count, 0, 0, 0 }));
            var govde = new List<byte>();
            foreach (KeyValuePair<string, byte[]> k in t)
            {
                bas.AddRange(Encoding.ASCII.GetBytes(k.Key));
                bas.AddRange(iki(new[] { 0, 0, 0, 12 + 16 * t.Count + govde.Count, 0, k.Value.Length }));
                govde.AddRange(k.Value);
                while (govde.Count % 4 != 0) govde.Add(0);
            }
            return bas.Concat(govde).ToArray();
        }

        static int B32(byte[] b, int i) { return b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3]; }

        static void PdfT()
        {
            byte[] dosya = DenemeTipi();
            var t = new Ttf(dosya);
            Esit("harf sayısı", 6, t.Sayi); Esit("tavan", 900, t.Tavan); Esit("taban", -250, t.Taban);
            Esit("a", 1, t.Harf('a')); Esit("b", 2, t.Harf('b')); Esit("ş diziden", 3, t.Harf('ş')); Esit("olmayan", 0, t.Harf('c')); Esit("en son", 0, t.Harf('\uFFFE'));
            Esit("en", 500, t.En(1)); Esit("sondaki harflerin eni son ölçü", 600, t.En(4));

            // yalnız ş yazıldı: kendisi, iki parçası ve kutu kalır
            byte[] k = t.Kirp(new[] { 3 });
            var yer = new Dictionary<string, int>();
            Func<int, int, uint> topla = (b, boy) => { uint u = 0; for (int j = 0; j < (boy + 3) / 4; j++) u += (uint)B32(k, b + 4 * j); return u; };
            Esit("dosyanın toplamı", 0xB1B0AFBA, topla(0, k.Length));
            for (int i = 0; i < (k[4] << 8 | k[5]); i++)
            {
                string ad = Encoding.ASCII.GetString(k, 12 + 16 * i, 4);
                yer[ad] = B32(k, 12 + 16 * i + 8);
                Esit("toplamı doğru: " + ad, (uint)B32(k, 12 + 16 * i + 4), topla(yer[ad], B32(k, 12 + 16 * i + 12)) - (ad == "head" ? (uint)B32(k, yer[ad] + 8) : 0));
            }
            Esit("kalan harfler", "0 1 3 4", string.Join(" ", Enumerable.Range(0, 6).Where(i => B32(k, yer["loca"] + 4 * i + 4) > B32(k, yer["loca"] + 4 * i))));
            Esit("harfin içi aynı", 40, k[yer["glyf"] + B32(k, yer["loca"] + 16) + 7]);
            Bak("harf haritası gitmez", !yer.ContainsKey("cmap"));

            int istek = 0;
            var p = new Pdf();
            Pdf.Tip a = p.Al("Deneme", () => { istek++; return dosya; });
            Esit("yazının eni", 11.0, a.En("ab", 10));
            p.YeniSayfa(); p.Yazi("aş", a, 13.5, 0x0A807E, 70, 100.25); p.Kutu(0xFFFFFF, 1, 2, 3, 4); p.Cizgi(0, 1, 0, 5, 9, 5);
            p.Sekil(0, new float[] { 0, 1, 2, 3, 4 }, new float[] { 0, 1, 2, 3, 4 }, new byte[] { 0, 3, 3, 3, 129 });
            p.YeniSayfa(); p.Yazi("b", p.Al("Deneme", null), 9, 0, 1, 2);
            Esit("dosya bir kez istenir", 1, istek);
            byte[] f = p.Bitir("Kalıp (1)", "Modelist", S(12, 23, 14, 30, 5));
            string y = Encoding.Latin1.GetString(f);
            Bak("imza", y.StartsWith("%PDF-1.5\n") && y.EndsWith("%%EOF\n"));
            string[] tablo = y.Substring(int.Parse(y.Substring(y.LastIndexOf("startxref\n") + 10).Split('\n')[0])).Split('\n');
            Esit("yer tablosu", "xref", tablo[0]);
            int n = int.Parse(tablo[1].Split(' ')[1]);
            Bak("her nesne yerinde", Enumerable.Range(1, n - 1).All(i => tablo[2 + i].Length == 19 && y.Substring(int.Parse(tablo[2 + i].Substring(0, 10))).StartsWith(i + " 0 obj\n")));
            Bak("nesne sayısı", tablo.Contains("<< /Size " + n + " /Root 1 0 R /Info " + (n - 1) + " 0 R >>"));
            Bak("iki sayfa", y.Contains("/Count 2 "));
            Bak("başlık", y.Contains("/Title <FEFF" + string.Concat("Kalıp (1)".Select(c => ((int)c).ToString("X4"))) + ">"));
            Bak("tarih", y.Contains("(D:20261223143005)"));
            var akis = new List<string>();
            for (int i = y.IndexOf("stream\n"); i >= 0; i = y.IndexOf("stream\n", y.IndexOf("endstream", i) + 10))
            {
                int bas = i + 7, son = y.IndexOf("\nendstream", bas);
                using (var z = new ZLibStream(new MemoryStream(f, bas, son - bas), CompressionMode.Decompress)) using (var m = new MemoryStream()) { z.CopyTo(m); akis.Add(Encoding.Latin1.GetString(m.ToArray())); }
            }
            Esit("akışlar: tip, harita, iki sayfa", 4, akis.Count);
            Bak("yazı", akis[2].Contains("0.039 0.502 0.494 rg BT /F1 13.5 Tf 1 0 0 -1 70 100.25 Tm <00010003> Tj ET\n"));
            Bak("şekil", akis[2].Contains("rg 0 0 m 1 1 2 2 3 3 c 4 4 l h f\n"));
            Bak("ikinci sayfa", akis[3].Contains("<0002> Tj") && !akis[3].Contains("0003"));
            Bak("kopyalanınca ş", akis[1].Contains("<0003> <015F>"));
        }

        static void Sureler()
        {
            Esit("uzun 0", "0 dk", Sure.Uzun(0));
            Esit("uzun 45", "45 dk", Sure.Uzun(45 * 60 + 59));
            Esit("uzun 3sa", "3 sa", Sure.Uzun(3 * 3600));
            Esit("uzun 3sa20", "3 sa 20 dk", Sure.Uzun(3 * 3600 + 20 * 60));
            Esit("kalan yuvarlar", "1 dk", Sure.Kalan(1));
            Esit("kalan tam", "2 sa", Sure.Kalan(2 * 3600));
            Esit("kalan 1:36", "1 sa 36 dk", Sure.Kalan(3600 + 35 * 60 + 1));
            Esit("kisa", "3:05", Sure.Kisa(3 * 3600 + 5 * 60 + 59));
            Esit("kronometre", "1:04:09", Sure.Kronometre(3600 + 4 * 60 + 9));
            Esit("toplam", "86 sa", Sure.Toplam(86 * 3600 + 3000));
            Esit("sar", "aa bb\ncccc\nd", Sure.Sar("aa bb cccc d", 5));
            Esit("sar kısa", "tek satır", Sure.Sar("tek satır", 20));
            Esit("ek 24", "11:24'te", Sure.SaatteYazisi(S(12, 22, 11, 24)));
            Esit("ek 12:00", "12:00'de", Sure.SaatteYazisi(S(12, 22, 12, 0)));
            Esit("ek 10:00", "10:00'da", Sure.SaatteYazisi(S(12, 22, 10, 0)));
            Esit("ek 40", "09:40'ta", Sure.SaatteYazisi(S(12, 22, 9, 40)));
            Esit("ek 58", "11:58'de", Sure.SaatteYazisi(S(12, 22, 11, 58)));
            Esit("ek 06", "13:06'da", Sure.SaatteYazisi(S(12, 22, 13, 6)));
        }

        static void Zincirler()
        {
            // 2026-12-07 Pazartesi
            Defter d = Kur("");
            Esit("boş", 0, Zincir.Say(d, G(12, 8)));
            Bak("boşken tehlike yok", !Zincir.Tehlikede(d, G(12, 8)));

            d = Kur("12-07:180 12-08:190 12-09:200");
            Esit("üç gün, bugün başlamadı", 3, Zincir.Say(d, G(12, 10)));
            Esit("üç gün, bugün dahil", 3, Zincir.Say(d, G(12, 9)));
            Bak("dün kapalı, tehlike yok", !Zincir.Tehlikede(d, G(12, 10)));

            // Hafta sonu zinciri bozmaz
            d = Kur("12-10:180 12-11:180 12-14:180");
            Esit("hafta sonu atlanır", 3, Zincir.Say(d, G(12, 14)));
            Esit("hafta sonu, pazar bakış", 2, Zincir.Say(Kur("12-10:180 12-11:180"), G(12, 13)));
            // Hafta sonu çizmek de halka
            Esit("cumartesi de çizdi", 3, Zincir.Say(Kur("12-10:180 12-11:180 12-12:180"), G(12, 13)));
            // Cumartesi az çizmek ceza değil
            Esit("cumartesi yarım", 2, Zincir.Say(Kur("12-10:180 12-11:180 12-12:20"), G(12, 14)));

            // Bir gün kaçar: kopmaz, tehlikede; kapatınca sürer
            d = Kur("12-07:180 12-08:180 12-09:60");
            Esit("dün açık kaldı, zincir duruyor", 2, Zincir.Say(d, G(12, 10)));
            Bak("tehlikede", Zincir.Tehlikede(d, G(12, 10)));
            d.AlYadaAc(G(12, 10)).Saniye = 180 * 60;
            Esit("onarıldı", 3, Zincir.Say(d, G(12, 10)));
            Bak("kapandı, tehlike yok", !Zincir.Tehlikede(d, G(12, 10)));
            // Kaçan cuma, pazartesi tehlikede; cumartesi bakınca değil (zorunlu gün değil)
            d = Kur("12-10:180");
            Bak("pazartesi tehlikede", Zincir.Tehlikede(d, G(12, 14)));
            Bak("cumartesi tehlikede değil", !Zincir.Tehlikede(d, G(12, 12)));
            // Hafta sonu çizerek onarım
            d = Kur("12-10:180 12-12:180");
            Bak("cumartesi onardı", !Zincir.Tehlikede(d, G(12, 14)));
            Esit("cumartesi onardı, sayı", 2, Zincir.Say(d, G(12, 14)));

            // İki gün üst üste: kırılır
            d = Kur("12-07:180 12-08:180");
            Esit("iki kaçan", 0, Zincir.Say(d, G(12, 11)));
            Bak("kırılma günü ikinci kaçan", Zincir.Kirildi(d, G(12, 10), G(12, 11)));
            Bak("ilk kaçan kırılma değil", !Zincir.Kirildi(d, G(12, 9), G(12, 11)));
            d = Kur("12-07:180 12-08:180 12-15:180");
            Bak("üçüncü kaçan kırılma sayılmaz", !Zincir.Kirildi(d, G(12, 11), G(12, 15)));
            Esit("yeni zincir", 1, Zincir.Say(d, G(12, 15)));
            Esit("en uzun", 2, Zincir.EnUzun(d, G(12, 15)));
            Bak("bugün daha kapanmadı diye kırılmaz", !Zincir.Kirildi(Kur("12-08:180"), G(12, 10), G(12, 10)));

            // Kaçan, kapanan, kaçan, kapanan: kopmaz ama kaçanlar sayılmaz
            d = Kur("12-07:180 12-09:180 12-11:180");
            Esit("bir atlamalı", 3, Zincir.Say(d, G(12, 11)));
            Esit("bir atlamalı en uzun", 3, Zincir.EnUzun(d, G(12, 11)));

            // İzin ve resmî tatil
            d = Kur("12-07:180 12-08:i 12-09:i 12-10:i 12-11:180");
            Esit("izinli günler", 2, Zincir.Say(d, G(12, 11)));
            Bak("1 Ocak tatil", !Zincir.Zorunlu(new Defter(), new DateTime(2027, 1, 1)));
            Bak("31 Aralık iş günü", Zincir.Zorunlu(new Defter(), G(12, 31)));
            d = Kur("12-07:180");
            Bak("sonradan izinli işaretlenince onarılır", Zincir.Say(d, G(12, 10)) == 0);
            d.AlYadaAc(G(12, 8)).Izinli = true;
            Esit("izin sonrası", 1, Zincir.Say(d, G(12, 10)));

            // Cumartesi iş günüyse
            d = Kur("12-10:180 12-11:180"); d.Cumartesi = true;
            Bak("cumartesi zorunlu", Zincir.Kacan(d, G(12, 12), G(12, 14)));
            Bak("cumartesi açılınca pazartesi tehlikede", Zincir.Tehlikede(d, G(12, 14)));

            // İlk kayıttan önceki günler kaçan değil
            Bak("önceki gün kaçan değil", !Zincir.Kacan(Kur("12-09:180"), G(12, 8), G(12, 10)));

            // Hedef sonradan değişse de geçmiş halka kalır
            d = Kur("12-07:120 12-08:120", 120); d.HedefDk = 240;
            Esit("hedef büyüdü, geçmiş duruyor", 2, Zincir.Say(d, G(12, 9)));
        }

        static void SayacT()
        {
            var d = new Defter(); var k = new Sayac(d);
            DateTime t = S(12, 22, 9);
            Func<int, int, bool, int, bool> say = (bas, son, kalip, dokunma) => { bool r = false; for (int i = bas; i <= son; i++) r |= k.Tik(t.AddSeconds(i), 1, kalip, TimeSpan.FromSeconds(dokunma < 0 ? 0 : i - dokunma)); return r; };
            Bak("değişti", say(1, 600, true, -1)); Esit("kalıpta kendisi sayar", 600, d.Saniye(t));
            Bak("değişmedi", !say(601, 900, false, -1)); Esit("başka yerde saymaz", 600, d.Saniye(t));
            say(901, 1000, true, -1); Esit("dönünce sürer", 700, d.Saniye(t));
            k.Tik(t.AddSeconds(1010), 10, true, Yok); Esit("gecikmeli saniyeler", 710, d.Saniye(t));

            // İki dakikadan kısa düşünmek sayılır, iki dakika dolunca o iki dakika da sonrası da silinir; bir şey sorulmaz
            d = new Defter(); k = new Sayac(d); say(1, 300, true, -1); say(301, 419, true, 300); Esit("2 dakikadan kısa ara sayılır", 419, d.Saniye(t));
            Bak("geri alındığı bildirilir", say(420, 420, true, 300)); Esit("2. dakikada baştan silinir", 300, d.Saniye(t)); say(421, 1500, true, 300); Esit("sonrası da yazılmaz", 300, d.Saniye(t));
            say(1501, 1502, true, -1); Esit("dönünce sürer", 302, d.Saniye(t));
            say(1503, 3000, true, 1502); Esit("ikinci ara da", 302, d.Saniye(t)); say(3001, 3001, true, -1); Esit("yine sürer", 303, d.Saniye(t));
            d = new Defter(); k = new Sayac(d); say(1, 100, true, -1); say(101, 1500, false, 100); Esit("başka yerdeki ara eksiltmez", 100, d.Saniye(t));
            // masadan kalktıktan sonra öne kendiliğinden başka pencere geldi: kalıba yazılan boş süre yine silinir
            d = new Defter(); k = new Sayac(d); say(1, 100, true, -1); say(101, 150, true, 100); say(151, 900, false, 100); Esit("öne pencere gelse de silinir", 100, d.Saniye(t));
            // önceki süre korunur
            t = S(12, 22, 9); d = new Defter(); d.AlYadaAc(t).Saniye = 5000; k = new Sayac(d); k.Tik(t, 1, true, TimeSpan.FromMinutes(30)); k.Tik(t.AddSeconds(1), 1, true, TimeSpan.FromMinutes(30)); Esit("önceki süre korunur", 5000, d.Saniye(t));
            // gece yarısı: yeni gün yeni kayıt, eskisinden düşmez
            d = new Defter(); k = new Sayac(d); t = S(12, 22, 23, 59, 50); say(1, 30, true, -1); Esit("o gün", 9, d.Saniye(t)); Esit("ertesi gün", 21, d.Saniye(t.AddDays(1)));

            // Günü sıfırla
            t = S(12, 22, 9); d = new Defter(); k = new Sayac(d); say(1, 100, true, -1); k.GunuSifirla(t.AddSeconds(100));
            Bak("sıfırlandı", d.Al(t) == null); say(101, 110, true, -1); Esit("baştan sayar", 10, d.Saniye(t));
        }

        static void AyrilisT()
        {
            Yer kalip = new Yer(Taniyici.GerberKalip, Tur.Kalip), pdf = new Yer("PDF", Tur.Is), oyun = new Yer("Alfa2", Tur.Oyun, true, "alfa2.org"), haber = new Yer("haber.com", Tur.Gezinme, true, "haber.com");
            Defter d = null; Sayac s = null; GozDefteri g = null; Ayrilis a = null; DateTime t = default(DateTime);
            Action basla = () => { d = new Defter(); s = new Sayac(d); g = new GozDefteri(); a = new Ayrilis(); t = S(12, 23, 14); };
            // Pencere'deki gibi: yeri belli olan her bakış süreye ve günlüğe işlenir
            Action<Bakis> bak = b => { foreach (Bakis x in a.Bak(b)) { if (s.Tik(x.An, x.Saniye, x.Kalip, x.Durgun) && !x.Kalip) g.GeriAl(x.An - x.Durgun); else if (x.Yer != null && x.Durgun < Taniyici.BosSiniri(x.Yer)) g.Isle(x.An, x.Saniye, x.Yer); } };
            Action<Yer, int> gec = (y, sn) => { for (int i = 0; i < sn; i++) { t = t.AddSeconds(1); bak(new Bakis { An = t, Saniye = 1, Yer = y, Mesai = true }); } };
            Func<string, int> yer = ad => { GozGunu x = g.Al(t); YerSuresi y = x == null ? null : x.Yerler.Find(z => z.Ad == ad); return y == null ? 0 : y.Saniye; };
            Func<string> son = () => d.Saniye(t) + " " + yer(Taniyici.GerberKalip) + " " + yer("PDF") + " " + a.Bekleyen + (a.Kalipta ? " yeşil" : " kırmızı");

            basla(); gec(kalip, 100); Esit("çizerken", "100 100 0 0 yeşil", son());
            gec(pdf, 40); Esit("nota bakarken hâlâ kalıpta, daha yazılmadı", "100 100 0 40 yeşil", son());
            gec(kalip, 1); Esit("dönünce aradaki de kalıp", "141 141 0 0 yeşil", son());
            gec(pdf, 59); gec(kalip, 1); Esit("altmışıncı saniyede dönünce sayılır", "201 201 0 0 yeşil", son());
            gec(pdf, 60); Esit("bir dakika doldu", "201 201 0 60 yeşil", son()); gec(pdf, 1); Esit("dönmedi: o dakika kalıba yazılmaz", "201 201 61 0 kırmızı", son());
            gec(pdf, 30); Esit("sonrası da", "201 201 91 0 kırmızı", son()); gec(kalip, 5); Esit("sonra dönünce kaldığı yerden", "206 206 91 0 yeşil", son());

            // birkaç pencere değişse de süre ilk çıkıştan sayılır; masaüstü, kilit ve Modelist (null) de ayrılıştır
            basla(); gec(kalip, 10); gec(null, 5); gec(pdf, 20); gec(haber, 20); gec(null, 5); gec(kalip, 1); Esit("pencereler arası", "61 61 0 0 yeşil", son());
            basla(); gec(kalip, 10); gec(pdf, 30); gec(null, 20); gec(pdf, 11); Esit("belli olmayan yerler hiçbir yere yazılmaz", "10 10 41 0 kırmızı", son());
            basla(); gec(kalip, 10); for (int i = 0; i < 5; i++) { gec(pdf, 50); gec(kalip, 5); } Esit("sık sık bakınca", "285 285 0 0 yeşil", son());

            // oyunda ve sosyal medyada bekleme yok
            basla(); gec(kalip, 10); gec(pdf, 20); gec(oyun, 1); Esit("oyuna geçince hemen biter", "10 10 20 0 kırmızı", son()); gec(kalip, 1); Esit("dönse de oyun kalıp olmaz", "11 11 20 0 yeşil", son()); Esit("oyun kendi yerinde", 1, yer("Alfa2"));

            // kalıpta değilken ve çizim bırakılmışken çıkınca pay yok
            basla(); gec(pdf, 10); Esit("önce kalıp yoksa bekletilmez", "0 0 10 0 kırmızı", son());
            basla(); gec(kalip, 200);
            for (int i = 1; i <= 130; i++) { t = t.AddSeconds(1); bak(new Bakis { An = t, Saniye = 1, Yer = kalip, Durgun = TimeSpan.FromSeconds(i) }); } Esit("iki dakika tıklanmadı", "200 200 0 0 kırmızı", son());
            gec(pdf, 20); Esit("bırakıldıktan sonra çıkış", "200 200 20 0 kırmızı", son());
            // çıkmadan önce dokunulmamıştı: iki dakika, öne pencere gelse de baştan silinir
            basla(); gec(kalip, 200);
            for (int i = 1; i <= 125; i++) { t = t.AddSeconds(1); bak(new Bakis { An = t, Saniye = 1, Yer = i <= 100 ? kalip : pdf, Durgun = TimeSpan.FromSeconds(i) }); } Bak("öne kendiliğinden pencere geldi: " + son(), d.Saniye(t) == 200 && yer(Taniyici.GerberKalip) == 200 && !a.Kalipta);

            // bilgisayar uyudu ya da saat değişti
            basla(); gec(kalip, 10); gec(pdf, 10); t = t.AddMinutes(40); gec(kalip, 1); Esit("uykudan sonra dönüş sayılmaz", "11 11 10 0 yeşil", son());
            basla(); gec(kalip, 10); gec(pdf, 10); t = t.AddHours(-1); gec(pdf, 1); Esit("saat geri alındı", "kırmızı", son().Split(' ')[4]); Esit("bekleyen kalmadı", 0, a.Bekleyen);
            basla(); gec(kalip, 10); gec(pdf, 10); a.Unut(); gec(pdf, 1); Esit("unutunca", "10 10 1 0 kırmızı", son());

            // günün şeridi: çıkılan dakikanın rengi dönüşe göre
            basla(); gec(kalip, 150); gec(pdf, 55); gec(kalip, 60); Esit("dönülen dakikalar kalıp", "840 841 842 843 844", string.Join(" ", g.Al(t).Dakikalar.Where(x => g.Al(t).Yerler[x.Value].Tur == Tur.Kalip).Select(x => x.Key)));
            basla(); gec(kalip, 150); gec(pdf, 130); Esit("dönülmeyen dakikalar değil", "840 841 842", string.Join(" ", g.Al(t).Dakikalar.Where(x => g.Al(t).Yerler[x.Value].Tur == Tur.Kalip).Select(x => x.Key)));
        }

        /// <summary>Saniyede beş kez bakılan masa: her bakışta fare nerede, girdi oldu mu, tıklandı mı.</summary>
        sealed class Masa
        {
            public readonly Dokunus K = new Dokunus();
            public DateTime T = S(12, 22, 15); public int X = 500, Y = 400;
            DateTime girdi; uint no = 1;
            public Masa(TimeSpan bosta) { girdi = T - bosta; Bosta = K.Bak(T, bosta, no, X, Y, false); }
            public TimeSpan Bosta;
            /// <param name="ne">Kaçıncı bakış → farenin kayması (x, y), girdi var mı, tıklama var mı</param>
            public Masa Gec(double sn, Func<int, (int, int, bool, bool)> ne)
            {
                for (int i = 0; i < (int)Math.Round(sn * 5); i++)
                {
                    T = T.AddMilliseconds(200);
                    var (dx, dy, g, tik) = ne(i);
                    X += dx; Y += dy;
                    if (g || tik || dx != 0 || dy != 0) { girdi = T.AddMilliseconds(-40); no += 40; }
                    Bosta = K.Bak(T, T - girdi, no, X, Y, tik);
                }
                return this;
            }
            public Masa Bos(double sn) { return Gec(sn, i => (0, 0, false, false)); }
            public Masa Ciz(double sn) { return Gec(sn, i => (i % 10 < 5 ? 14 : -14, i % 6 < 3 ? 5 : -5, false, i % 15 == 0)); }
            public int Sn { get { return (int)Math.Round(Bosta.TotalSeconds); } }
        }

        static void DokunusT()
        {
            var m = new Masa(TimeSpan.FromMinutes(30)); Esit("açılışta Windows'un saydığı", 1800, m.Sn);
            m.Ciz(60); Esit("çizerken", 0, m.Sn);
            m.Bos(240); Esit("elini çekince", 240, m.Sn); m.Ciz(1); Bak("tıklayınca hemen", m.Sn <= 1);
            // moladayken masaya çarpıldı: fare bir saniye oynadı, tıklanmadı
            m = new Masa(Yok).Ciz(30).Bos(200); int once = m.Sn; m.Gec(1, i => (9, 3, false, false)).Bos(100); Bak("çarpma mola saatini sıfırlamaz", Math.Abs(m.Sn - once - 101) <= 1);
            // masa titriyor: fare on beş dakika boyunca bir iki piksel gidip geliyor
            var r = new Random(7); m = new Masa(Yok).Ciz(30); m.Gec(900, i => (r.Next(4) == 0 ? r.Next(-1, 2) : 0, r.Next(5) == 0 ? r.Next(-1, 2) : 0, r.Next(3) == 0, false)); Bak("titreyen fare dokunma sayılmaz: " + m.Sn, m.Sn >= 880);
            // arada bir titreme
            m = new Masa(Yok).Ciz(30); m.Gec(600, i => (i % 40 == 0 ? (i % 80 == 0 ? 1 : -1) : 0, 0, false, false)); Bak("arada bir titreme: " + m.Sn, m.Sn >= 580);
            // fareye dokunmadan yazmak, tekerlekle kaydırmak
            m = new Masa(Yok).Ciz(5).Bos(120).Gec(6, i => (0, 0, i % 2 == 0, false)); Bak("yazarken", m.Sn <= 1);
            // tek tuş yetmez, üç saniye fare oynatmak yeter
            m = new Masa(Yok).Ciz(5).Bos(120).Gec(1, i => (0, 0, i == 0, false)).Bos(5); Bak("tek tuş", m.Sn >= 120);
            m = new Masa(Yok).Ciz(5).Bos(400).Gec(4, i => (6, 2, false, false)); Bak("dönünce fareyi oynattı", m.Sn <= 1);
            // yalnız tıklama (fare kıpırdamadan)
            m = new Masa(Yok).Bos(290).Gec(0.2, i => (0, 0, false, true)); Esit("yerinde tıklama", 0, m.Sn);
            // dört buçuk dakikada bir tıklayarak düşünmek beş dakikaya varmaz
            m = new Masa(Yok); int en = 0; for (int k = 0; k < 6; k++) { m.Bos(270); en = Math.Max(en, m.Sn); m.Gec(0.2, i => (0, 0, false, true)); } Esit("arada tıklayınca", 270, en);
            // Alt+Tab tek tuştur, dokunma sayılmaz; pencere değişince dışarıdan bildirilir
            m = new Masa(Yok).Ciz(5).Bos(110); m.K.Dokunuldu(m.T); m.Bos(20); Bak("pencere değiştirmek dokunmaktır", m.Sn <= 21 && m.K.Tiklamasiz.TotalSeconds <= 21);
            // saat geri alınırsa baştan
            m = new Masa(Yok).Ciz(5); Bak("saat geri", m.K.Bak(m.T.AddHours(-1), TimeSpan.FromSeconds(3), 9, 1, 1, false).TotalSeconds == 3);

            // Tıklamadan geçen süre: fareyi oynatmak yetmez, tıklamak ya da yazmak gerekir
            Func<Masa, int> tiksiz = z => (int)Math.Round(z.K.Tiklamasiz.TotalSeconds);
            m = new Masa(TimeSpan.FromMinutes(12)); Esit("açılışta tıklamasız", 720, tiksiz(m)); m.Ciz(30); Bak("çizerken tıklamasız: " + tiksiz(m), tiksiz(m) <= 3);
            m.Gec(100, i => (i % 20 < 10 ? 9 : -9, 0, false, false)); Bak("fare oynuyor, tıklama yok: " + tiksiz(m), m.Sn <= 1 && tiksiz(m) >= 99 && tiksiz(m) <= 103);
            m.Gec(6, i => (0, 0, i % 2 == 0, false)); Bak("sayı yazmak tıklama gibidir: " + tiksiz(m), tiksiz(m) <= 6); m.Gec(6, i => (0, 0, i % 2 == 0, false)); Bak("yazmayı sürdürünce", tiksiz(m) <= 1);

            // Bugünkü gibi: moladayken fare bir kez oynadı, Gerber önde. Eskiden araya giren süre işe yazılıyordu.
            var d = new Defter(); var s = new Sayac(d); m = new Masa(Yok); DateTime t0 = m.T;
            Action<Masa> isle = z => s.Tik(z.T, 1, true, z.K.Tiklamasiz);
            for (int i = 0; i < 600; i++) isle(m.Ciz(1)); for (int i = 0; i < 720; i++) isle(m.Bos(1)); isle(m.Gec(1, i => (9, 0, false, false))); for (int i = 0; i < 540; i++) isle(m.Bos(1));
            Bak("moladan hiçbir şey yazılmaz: " + d.Saniye(t0), d.Saniye(t0) >= 599 && d.Saniye(t0) <= 601);
            for (int i = 0; i < 60; i++) isle(m.Ciz(1)); Bak("dönünce sürer: " + d.Saniye(t0), d.Saniye(t0) >= 659 && d.Saniye(t0) <= 661);
        }

        static void GelisT()
        {
            // Bilgisayar 07:30'da kendisi açılır, 08:41'de masaya gelir
            var d = new Defter(); var g = new GelisBakici(); DateTime acilis = S(12, 22, 7, 30), geldi = S(12, 22, 8, 41);
            GelisBakici.GunAc(d, G(12, 22)); bool oldu = false;
            for (DateTime t = acilis; t < geldi; t = t.AddSeconds(1)) oldu |= g.Bak(d, t, t - acilis, null);
            Bak("kimse yokken iş başı yok", !oldu && d.Al(G(12, 22)) == null);
            // masaya çarpma: iki saniye kıpırdadı
            g.Bak(d, geldi, Yok, null); g.Bak(d, geldi.AddSeconds(1), Yok, null);
            for (int i = 2; i < 300; i++) oldu |= g.Bak(d, geldi.AddSeconds(i), TimeSpan.FromSeconds(i - 1), null);
            Bak("kıpırtı sayılmaz", !oldu);
            int n = 0; for (int i = 300; i < 330 && !oldu; i++) { n++; oldu = g.Bak(d, geldi.AddSeconds(i), Yok, null); }
            Bak("on saniye dokununca", oldu && n == 10); Esit("geliş saati", 8 * 60 + 46, d.Al(G(12, 22)).Gelis);
            Bak("günde bir kez", !g.Bak(d, geldi.AddHours(1), Yok, null));
            // gün ortasında yeniden açılırsa gözün ilk gördüğü an
            d = new Defter(); g = new GelisBakici(); for (int i = 0; i < 10; i++) g.Bak(d, S(12, 22, 11, 0, i), Yok, S(12, 22, 8, 44)); Esit("ilk görülen", 8 * 60 + 44, d.Al(G(12, 22)).Gelis);
            Defter e = Defter.Oku(d.Yaz()); Esit("dosyadan geliş", 8 * 60 + 44, e.Al(G(12, 22)).Gelis);

            // Hiç dokunulmayan gün işte sayılmaz, zinciri bozmaz; gelip çizmediği gün kaçar
            d = Kur("12-14:180 12-15:180"); GelisBakici.GunAc(d, G(12, 15)); d.Al(G(12, 15)).Gelis = 520;
            GelisBakici.GunAc(d, G(12, 18)); Bak("gelmediği gün zorunlu değil", !Zincir.Zorunlu(d, G(12, 16)) && !Zincir.Zorunlu(d, G(12, 17)) && Zincir.Zorunlu(d, G(12, 18)) && Zincir.Zorunlu(d, G(12, 21)));
            Esit("zincir durur", 2, Zincir.Say(d, G(12, 18))); Bak("tehlikede değil", !Zincir.Tehlikede(d, G(12, 18)));
            d.AlYadaAc(G(12, 16)).Gelis = 530; d.AlYadaAc(G(12, 17)).Gelis = 515; Esit("gelip çizmedi: kırılır", 0, Zincir.Say(d, G(12, 18)));
            Bak("geçiş gününden öncesi eski kural", Zincir.Kacan(Kur("12-07:180"), G(12, 8), G(12, 10)));
            e = Defter.Oku(d.Yaz()); Bak("dosyadan günler", e.GelisBasi == G(12, 15) && e.SonGun == G(12, 18) && e.Al(G(12, 17)).Gelis == 515); Bak("aynı gün bir kez", !GelisBakici.GunAc(e, G(12, 18)) && GelisBakici.GunAc(e, G(12, 21)));
            // hedef planı da gelinmeyen günü saymaz
            d = Kur("12-14:120 12-15:120 12-16:120", 120); GelisBakici.GunAc(d, G(12, 14)); foreach (int gn in new[] { 14, 15, 16 }) d.Al(G(12, gn)).Gelis = 520; GelisBakici.GunAc(d, G(12, 21)); Esit("3 gün geldi, 3 halka: artar", 135, HedefPlani.Yeni(d, G(12, 14)));
        }

        static void Raporlar()
        {
            Esit("hafta başı pazar", G(12, 21), Rapor.HaftaBasi(G(12, 27)));
            Esit("hafta başı pazartesi", G(12, 21), Rapor.HaftaBasi(G(12, 21)));

            // Kayıt yok
            Rapor r = Rapor.Hazirla(new Defter(), G(12, 21), false, G(12, 22));
            Esit("kayıt yok", Gidis.KayitYok, r.Gidis);

            // Geçen hafta günde 2 sa, bu hafta 2,5 sa → iyiye
            string gecen = "12-14:120 12-15:120 12-16:120 12-17:120 12-18:120 ";
            r = Rapor.Hazirla(Kur(gecen + "12-21:150 12-22:150"), G(12, 21), false, G(12, 23));
            Esit("iyiye", Gidis.Iyilesiyor, r.Gidis); Esit("iyiye yön", 1, r.Yon);
            Esit("ortalama", 150 * 60, r.Ortalama); Esit("önceki", 120 * 60, r.OncekiOrtalama);
            Esit("açıklama", "Günde 2 sa 30 dk  ·  geçen hafta 2 sa", r.Aciklama);
            Esit("adım", "Hedefe günde 30 dk kaldı.", r.Adim);
            // Aynı
            r = Rapor.Hazirla(Kur(gecen + "12-21:120 12-22:125"), G(12, 21), false, G(12, 23));
            Esit("aynı", Gidis.Ayni, r.Gidis);
            // Kötüye
            r = Rapor.Hazirla(Kur(gecen + "12-21:120 12-22:30"), G(12, 21), false, G(12, 23));
            Esit("kötüye", Gidis.Kotulesiyor, r.Gidis); Esit("kötüye yön", -1, r.Yon);
            Esit("kötüye adım", "Günde 45 dk fazla çizersen geçen haftayı yakalarsın.", r.Adim);
            // Hedefe yakın → iyi (geçen haftadan düşük olsa bile)
            r = Rapor.Hazirla(Kur("12-14:300 12-15:300 12-21:170 12-22:165"), G(12, 21), false, G(12, 23));
            Esit("hedefte, iyi", Gidis.Iyi, r.Gidis);
            // Tek kötü gün yargı için yetmez
            r = Rapor.Hazirla(Kur(gecen + "12-21:30"), G(12, 21), false, G(12, 22));
            Esit("tek kötü gün", Gidis.Basinda, r.Gidis); Esit("tek kötü gün yazı", "Hafta yeni başladı", r.Baslik); Esit("tek kötü gün yön", 0, r.Yon);
            r = Rapor.Hazirla(Kur(gecen + "12-21:180"), G(12, 21), false, G(12, 22));
            Esit("tek iyi gün yeter", Gidis.Iyi, r.Gidis);
            // Bugün yarım: aleyhine sayılmaz
            r = Rapor.Hazirla(Kur(gecen + "12-21:180 12-22:10"), G(12, 21), false, G(12, 22));
            Esit("bugün daha bitmedi", Gidis.Iyi, r.Gidis); Esit("bugün sayılmadı", 1, r.GunSayisi);
            Esit("toplamda bugün var", 190 * 60, r.Toplam);
            // Haftanın ilk günü, daha başlanmadı
            r = Rapor.Hazirla(Kur(gecen), G(12, 21), false, G(12, 21));
            Esit("yeni başladı", Gidis.Basinda, r.Gidis); Esit("yeni başladı yazı", "Hafta yeni başladı", r.Baslik);
            Esit("yeni başladı açıklama", "Geçen hafta günde 2 sa.", r.Aciklama);
            // İlk hafta
            r = Rapor.Hazirla(Kur("12-21:60 12-22:60"), G(12, 21), false, G(12, 23));
            Esit("ilk günler", "Yolun başındasın", r.Baslik);
            r = Rapor.Hazirla(Kur("12-21:60 12-22:60 12-23:60"), G(12, 21), false, G(12, 24));
            Esit("ilk hafta hedef altı", Gidis.HedefAlti, r.Gidis);
            // Hiç çizilmeyen hafta
            r = Rapor.Hazirla(Kur(gecen), G(12, 21), false, G(12, 24));
            Esit("çizilmeyen hafta", Gidis.Kotulesiyor, r.Gidis);
            // Geçmiş hafta, geçmiş zaman
            r = Rapor.Hazirla(Kur(gecen + "12-21:150"), G(12, 14), false, G(12, 23));
            Esit("geçmiş hafta", false, r.Suruyor); Esit("geçmiş hafta yazı", "Hedefin altında kalmış", r.Baslik);
            Esit("geçmişte adım yok", "", r.Adim);
            // Halka ve iş günü sayısı; izin sayılmaz
            Defter d = Kur("12-14:180 12-15:60 12-16:i 12-17:200 12-18:180 12-19:180");
            r = Rapor.Hazirla(d, G(12, 14), false, G(12, 23));
            Esit("halka", 4, r.HalkaSayisi); Esit("iş günü", 5, r.IsGunu);
            // Ay
            r = Rapor.Hazirla(Kur("11-02:60 11-03:60 12-01:180 12-02:180"), G(12, 1), true, G(12, 3));
            Esit("ay iyi", "İyi durumdasın", r.Baslik); Esit("ay sonu", G(12, 31), r.Son);
            Esit("boş rapor", "Kalıp çizdiğin gün burası dolmaya başlar.", Rapor.Hazirla(new Defter(), G(12, 21), false, G(12, 22)).Aciklama);
            // Uzun aradan dönüş çökmesin
            r = Rapor.Hazirla(Kur("01-05:180"), G(12, 21), false, G(12, 22));
            Esit("uzun aradan sonra ilk gün", Gidis.Basinda, r.Gidis);
            r = Rapor.Hazirla(Kur("01-05:180"), G(12, 21), false, G(12, 24));
            Esit("uzun ara", Gidis.Kotulesiyor, r.Gidis);
        }

        static void Hatirlatmalar()
        {
            // geldi: günün geliş dakikası; uzak: kalıptan beri başka yerde (dk)
            Func<Defter, DateTime, int, string> bak = (x, z, uzak) => Hatirlatici.Bak(x, z, true, uzak * 60);
            Defter d = Kur("12-21:180");
            Esit("bilgisayar açık, gelen yok", null, bak(d, S(12, 22, 8, 0), 0));
            d.AlYadaAc(G(12, 22)).Gelis = 8 * 60 + 41;
            Esit("gelir gelmez", Hatirlatici.Sabah, bak(d, S(12, 22, 8, 41), 0));
            Esit("tekrar yok", null, bak(d, S(12, 22, 8, 42), 1));
            Esit("masada değilken susar", null, Hatirlatici.Bak(d, S(12, 22, 9, 15), false, 1800));
            Esit("yarım saat", Hatirlatici.Hala, bak(d, S(12, 22, 9, 11), 30));
            Esit("hemen ardından yok", null, bak(d, S(12, 22, 9, 40), 59));
            Esit("45 dk sonra uzak", Hatirlatici.Uzak, bak(d, S(12, 22, 9, 56), 75)); Esit("ardından yok", null, bak(d, S(12, 22, 10, 30), 100));
            Esit("ikinci uzak", Hatirlatici.Uzak, bak(d, S(12, 22, 10, 41), 120)); Esit("üçüncü uzak", Hatirlatici.Uzak, bak(d, S(12, 22, 11, 26), 160)); Esit("en çok üç", null, bak(d, S(12, 22, 11, 44), 180));
            // çizdi, sonra pastala geçti
            d = Kur("12-21:180"); d.AlYadaAc(G(12, 22)).Gelis = 520; d.Al(G(12, 22)).Saniye = 2400;
            Esit("20 dk uzak: daha değil", null, bak(d, S(12, 22, 10, 0), 20)); Esit("30 dk uzak", Hatirlatici.Uzak, bak(d, S(12, 22, 10, 10), 30));
            Esit("kalıba döndü", null, bak(d, S(12, 22, 11, 0), 0));
            Esit("öğle, yarım", Hatirlatici.Ogle, bak(d, S(12, 22, 12, 0), 5)); Esit("öğle bir kez", null, bak(d, S(12, 22, 12, 30), 5));
            Esit("öğleden sonra", Hatirlatici.Devam, bak(d, S(12, 22, 13, 31), 25)); Esit("ikindi: dün kapalı, gerek yok", null, bak(d, S(12, 22, 15, 0), 60));
            Esit("gün sonunda bir şey sormaz", null, bak(d, S(12, 22, 17, 45), 60));
            // dün açık kaldıysa ikindi uyarısı
            d = Kur("12-18:180 12-21:20"); d.AlYadaAc(G(12, 22)).Gelis = 520; Esit("ikindi", Hatirlatici.Ikindi, bak(d, S(12, 22, 15, 0), 10));
            // halka kapandıysa susar
            d = Kur("12-22:180"); d.Al(G(12, 22)).Gelis = 520; Esit("kapandı, öğle yok", null, bak(d, S(12, 22, 12, 0), 60)); Esit("kapandı, öğleden sonra yok", null, bak(d, S(12, 22, 14, 0), 60)); Esit("kapandı, gün sonu yok", null, bak(d, S(12, 22, 17, 46), 0));
            // hafta sonu, izin
            d = new Defter(); d.AlYadaAc(G(12, 26)).Gelis = 540; Esit("cumartesi yok", null, bak(d, S(12, 26, 9), 60));
            d = Kur("12-22:i"); d.Al(G(12, 22)).Gelis = 540; Esit("izinli yok", null, bak(d, S(12, 22, 9), 60));
            // geç geldiyse yine gelir, öğleye yakınsa gelmez
            d = new Defter(); d.AlYadaAc(G(12, 22)).Gelis = 612; Esit("geç geliş", Hatirlatici.Sabah, bak(d, S(12, 22, 10, 12), 0));
            d = new Defter(); d.AlYadaAc(G(12, 22)).Gelis = 710; Esit("öğleye yakın", null, bak(d, S(12, 22, 11, 50), 0));
            // ertesi gün sıfırlanır
            d = new Defter(); d.AlYadaAc(G(12, 21)).Gelis = 520; d.AlYadaAc(G(12, 22)).Gelis = 525; bak(d, S(12, 21, 8, 40), 0); Esit("ertesi gün", Hatirlatici.Sabah, bak(d, S(12, 22, 8, 45), 0));
        }

        static void Dosya()
        {
            Defter d = Kur("12-14:180 12-15:61 12-16:i");
            d.Cumartesi = true; d.HedefDk = 210;
            d.IsSonu = new TimeSpan(17, 30, 0); d.Al(G(12, 15)).GozSayisi = 4; d.AlYadaAc(G(12, 17)).GozSayisi = 1; d.Turler["YouTube"] = 'I'; d.Turler["a=b|c"] = 'K';
            d.Ogle = new TimeSpan(12, 30, 0); d.Konum = "10,20"; d.Al(G(12, 14)).Gelis = 521;
            Hatirlatici.Bak(d, S(12, 14, 9), true, 0);
            string s = d.Yaz(); Defter e = Defter.Oku(s);
            Esit("aynı yazı", s, e.Yaz());
            Bak("izin", e.Al(G(12, 16)).Izinli);
            Bak("göz sayısı", e.Al(G(12, 15)).GozSayisi == 4 && e.Al(G(12, 17)).GozSayisi == 1);
            Bak("türler", e.Turler.Count == 2 && e.Turler["YouTube"] == 'I' && e.Turler["a=b|c"] == 'K');
            Bak("ayarlar", e.HedefDk == 210 && e.Cumartesi && e.IsSonu == d.IsSonu && e.Ogle.Hours == 12 && e.Al(G(12, 14)).Gelis == 521 && e.Konum == "10,20" && e.Hatirlatilan.Count == 0);
            Bak("eski kayıtlar okunur", Defter.Oku("model=A\nmodelsn=5\nsoz=x\nogrendim=2026-12-21|a\nnereden=2026-12-21|b\nbiten=2026-12-21|5|M\nisbasi=08:00\ngoz=0\ncalisiyor=1\nnabiz=2026-12-22T09:00:00\ngun=2026-12-22|60|7200|0").Saniye(G(12, 22)) == 60);
            Bak("yazı varsa kopya alınır", Defter.YaziVar("\uFEFFmodel=ELBİSE\r\n") && Defter.YaziVar("model=\r\nnereden=2026-12-21|b\r\n") && !Defter.YaziVar("model=\r\nmodelsn=0\r\ngun=2026-12-21|5|7200|0\r\n") && !Defter.YaziVar(s));
            Bak("tam", Defter.Tam(s) && !Defter.Tam(s.Substring(0, s.Length - 12)));
            // bozuk satırlar çökertmez
            Defter.Oku("gun=xx|1|2|3\ngun=2026-12-01\nhedefdk=abc\nbiten=1\n=\nogrendim=2026\nhatirlatma=1|2\nnabiz=?\n");
            Esit("bozuk hedef", HedefPlani.Baslangic, Defter.Oku("hedefdk=5").HedefDk);
        }

        static string T(string exe, string baslik = "", string site = "", string yol = "", string aciklama = "")
        {
            Yer y = Taniyici.Bul(exe, yol, aciklama, baslik, site);
            return y.Tur + " " + y.Ad;
        }

        static void Tanima()
        {
            const string G12 = @"C:\Program Files\Gerber Technology\AccuMark V12\AccuMark\";
            Esit("PDS", "K Gerber, kalıp", T("sil2000", yol: G12));
            Esit("pastal", "I Gerber, pastal", T("medpro", yol: G12));
            Esit("easy marking", "I Gerber, pastal", T("marking", yol: G12));
            Esit("sipariş", "I Gerber, pastal", T("order", yol: G12));
            // Kalıp yalnız çizim penceresinde sayılır: Sil2000Launcher.exe açar, pencere sil2000.exe'nindir
            Esit("kalıbı açan program", "K Gerber, kalıp", T("sil2000launcher", yol: G12));
            Esit("AccuMark Explorer kalıp değil", "I AccuMark Explorer", T("amxplore", yol: G12));
            foreach (string e in "ruletable ruleeditor gradeviewer gradechecker notch pdsnotch wdigit editdigitize pieceplot model yenibirsey".Split(' ')) Esit("kalıp sayılmaz: " + e, "I Gerber, diğer", T(e, yol: G12));
            foreach (string ad in new[] { Taniyici.GerberKalip, Taniyici.GerberPastal, Taniyici.GerberExplorer, Taniyici.GerberDiger }) Bak("tıklama kuralı: " + ad, Taniyici.GerberMi(new Yer(ad, Tur.Is)));
            Esit("Eleman exe", "I Eleman", T("asortiaraci"));
            Esit("Eleman Edge'de", "I Eleman", T("msedge", "Eleman", "127.0.0.1"));
            Esit("Excel", "I Excel", T("excel"));
            Esit("bilinmeyen", "I PDFgear Reader", T("xyz", aciklama: "PDFgear Reader"));
            Esit("bilinmeyen, açıklamasız", "I Xyz", T("xyz"));

            Esit("alfa2 adresten", "X Alfa2", T("chrome", "Oyna - Google Chrome", "play.alfa2.org"));
            Esit("alfa2 başlıktan", "X Alfa2", T("firefox", "Alfa2 - Online — Mozilla Firefox"));
            Esit("alfa2 Dolphin", "X Alfa2", T("chrome", "x", "play.alfa2.org", @"C:\Users\a\AppData\Roaming\dolphin_anty\browser\chrome.exe"));
            Esit("dolphin exe", "X Alfa2", T("dolphin anty", "Alfa2"));
            Esit("youtube", "O YouTube", T("chrome", "", "youtube.com"));
            Esit("youtube mobil", "O YouTube", T("chrome", "", "m.youtube.com"));
            Esit("youtube başlıktan", "O YouTube", T("msedge", "Gerber pens - YouTube - Profil 1 - Microsoft Edge"));
            Esit("instagram", "O Instagram", T("chrome", "", "instagram.com"));
            Esit("instagram başlıktan, büyük I", "O Instagram", T("chrome", "Instagram • Mesajlar - Google Chrome"));
            Esit("asorti aracı başlıktan", "I Asorti hesaplama", T("msedge", "ASORTİ ARACI")); Esit("ölçü aracı başlıktan", "I Ölçü tablosu hazırlama", T("msedge", "Ölçü Tablosu Aracı"));
            // Raporda Eleman yazmaz, orada yapılan iş yazar
            {
                var gd = new GozDefteri(); Yer bel = new Yer(Taniyici.AsortiOlcu, 'I'), olc = new Yer(Taniyici.Olcu, 'I'), klp = new Yer("Gerber, kalıp", 'K');
                DateTime z = S(12, 22, 9); Action<int, Yer> isle = (n, y) => { for (int j = 0; j < n; j++) { gd.Isle(z, 1, y); z = z.AddSeconds(1); } };
                isle(120, klp); isle(90, bel); gd.Birlestir(z, Taniyici.AsortiOlcu, olc); isle(30, olc); gd.Birlestir(z, Taniyici.AsortiOlcu, olc);
                GozGunu gg = gd.Al(z); Func<string, int> sn = a => gg.Yerler.Where(y => y.Ad == a).Sum(y => y.Saniye);
                Esit("belirsiz süre ölçüye geçti", 120, sn(Taniyici.Olcu)); Esit("belirsiz kalmadı", 0, sn(Taniyici.AsortiOlcu)); Esit("kalıp aynı", 120, sn("Gerber, kalıp"));
                Bak("şerit de geçti", gg.Dakikalar[9 * 60 + 2] == gg.Dakikalar[9 * 60 + 3] && gg.Yerler[gg.Dakikalar[9 * 60 + 2]].Ad == Taniyici.Olcu && gg.Yerler[gg.Dakikalar[9 * 60 + 1]].Ad == "Gerber, kalıp");
                gd.GeriAl(S(12, 22, 9, 3)); Esit("geri alma da doğru yerden", 61, sn(Taniyici.Olcu));
                Esit("listede belirsiz yok", 2, gd.Topla(z.Date, z.Date).Count);
                gd.Birlestir(z.AddDays(3), Taniyici.AsortiOlcu, olc);
            }
            Esit("eleman: asorti", "Asorti hesaplama", Taniyici.ElemanIsi("{\"asorti-sayfalar\":\"{}\",\"eleman-son\":\"asorti\",\"eleman-yedek-t\":\"1\"}", null));
            Esit("eleman: ölçü", "Ölçü tablosu hazırlama", Taniyici.ElemanIsi("{\"eleman-son\":\"olcu\"}", "Asorti hesaplama"));
            Esit("eleman: ana sayfa, önceki sürer", "Asorti hesaplama", Taniyici.ElemanIsi("{\"eleman-son\":\"ana\"}", "Asorti hesaplama")); Esit("eleman: belli değil", "Asorti ve ölçü tablosu", Taniyici.ElemanIsi("{\"eleman-son\":\"ana\"}", null));
            Esit("eleman: içteki yazı sayılmaz", "Asorti hesaplama", Taniyici.ElemanIsi("{\"asorti-x\":\"{\\\"eleman-son\\\":\\\"olcu\\\"}\",\"eleman-son\":\"asorti\"}", null));
            Esit("eleman: bozuk kayıt", "Asorti ve ölçü tablosu", Taniyici.ElemanIsi("{\"eleman-son\":\"ol", null)); Esit("eleman: boş", "Asorti ve ölçü tablosu", Taniyici.ElemanIsi(null, null));
            Esit("ekşi başlıktan", "O Ekşi Sözlük", T("firefox", "Ekşi Sözlük - kutsal bilgi kaynağı"));
            Esit("Eleman boş dururken 1 dk", 1.0, Taniyici.BosSiniri(new Yer(Taniyici.Asorti, 'I')).TotalMinutes); Esit("ölçü de", 1.0, Taniyici.BosSiniri(new Yer(Taniyici.Olcu, 'I')).TotalMinutes); Esit("belirsiz de", 1.0, Taniyici.BosSiniri(new Yer(Taniyici.AsortiOlcu, 'I')).TotalMinutes);
            Esit("kalıp 2 dk", 2.0, Taniyici.BosSiniri(new Yer("Gerber, kalıp", 'K')).TotalMinutes); Esit("pastal 2 dk", 2.0, Taniyici.BosSiniri(new Yer("Gerber, pastal", 'I')).TotalMinutes); Esit("gerber sitesi 5 dk", 5.0, Taniyici.BosSiniri(new Yer("Gerber", 'I', true)).TotalMinutes); Esit("excel 5 dk", 5.0, Taniyici.BosSiniri(new Yer("Excel", 'I')).TotalMinutes); Esit("video 20 dk", 20.0, Taniyici.BosSiniri(new Yer("YouTube", 'O', true)).TotalMinutes);
            // Kara liste
            {
                var kd = new Defter(); string st; DateTime g1 = G(12, 22), g2 = G(12, 23);
                Esit("link eklendi", KaraSonuc.Eklendi, KaraListe.Ekle(kd, " https://www.ornek-sitesi.net/tr/giris?x=1 ", g1, out st)); Esit("alan adı", "ornek-sitesi.net", st);
                Bak("listede", KaraListe.Var(kd, "ornek-sitesi.net") && KaraListe.Var(kd, "play.ornek-sitesi.net") && !KaraListe.Var(kd, "baskaornek-sitesi.net") && !KaraListe.Var(kd, ""));
            }
            {
                var kd = new Defter(); string st; DateTime g1 = G(12, 22), g2 = G(12, 23), g3 = G(12, 24);
                Esit("haber sitesi eklenir", KaraSonuc.Eklendi, KaraListe.Ekle(kd, "https://www.haberler.com/spor", g1, out st)); Esit("iki kez", KaraSonuc.Zaten, KaraListe.Ekle(kd, "haberler.com", g1, out st)); Esit("alt sayfa da", KaraSonuc.Zaten, KaraListe.Ekle(kd, "https://spor.haberler.com", g1, out st));
                Esit("instagram eklenir", KaraSonuc.Eklendi, KaraListe.Ekle(kd, "https://www.instagram.com/reels/", g1, out st)); Esit("oyun zaten", KaraSonuc.Zaten, KaraListe.Ekle(kd, "https://play.alfa2.org/", g1, out st));
                Esit("google eklenmez", KaraSonuc.IsSitesi, KaraListe.Ekle(kd, "https://www.google.com/search?q=a", g1, out st)); Esit("whatsapp eklenmez", KaraSonuc.IsSitesi, KaraListe.Ekle(kd, "https://web.whatsapp.com", g1, out st)); Esit("link değil", KaraSonuc.Gecersiz, KaraListe.Ekle(kd, "alfa oyunu", g1, out st));
                Esit("iki site", 2, kd.Kara.Count); Defter ke = Defter.Oku(kd.Yaz()); Bak("dosyadan döner", ke.Kara.Count == 2 && ke.Kara[1].Site == "instagram.com" && ke.Kara[1].Eklendi == g1 && ke.Kara[1].Cikis == default(DateTime));
                KaraListe.Cikar(kd, kd.Kara[0], g1); Esit("eklendiği gün hemen çıkar", 1, kd.Kara.Count);
                KaraListe.Cikar(kd, kd.Kara[0], g2); Bak("sonraki gün çıkarınca o gün durur", KaraListe.Var(kd, "instagram.com") && !KaraListe.GunAc(kd, g2) && kd.Kara.Count == 1); ke = Defter.Oku(kd.Yaz()); Esit("çıkış günü dosyada", g2, ke.Kara[0].Cikis);
                KaraListe.Ekle(ke, "instagram.com", g2, out st); Bak("yeniden ekleyince kalır", ke.Kara.Count == 1 && ke.Kara[0].Cikis == default(DateTime));
                Bak("ertesi gün çıkar", KaraListe.GunAc(kd, g3) && kd.Kara.Count == 0);
                Yer yr = Taniyici.Bul("chrome", "", "", "x", "play.alfa2.org"); Esit("alan adı taşınır", "play.alfa2.org", yr.Alan); Esit("chrome'u", "Chrome'u", Taniyici.Belirt("chrome")); Esit("edge'i", "Edge'i", Taniyici.Belirt("msedge")); Esit("program", "programı", Taniyici.Belirt("metin2client"));
                Esit("aramada geçen ad oyun değil", "I Google", T("chrome", "metin2 - Google'da Ara - Google Chrome", ""));
            }
            // Instagram'dan çıkıp Chrome'u yeniden açınca Instagram sanılmaz
            {
                var a = new AdresHafizasi(); bool bek; DateTime zb = S(12, 22, 9); Func<double, DateTime> z = sn => zb.AddSeconds(sn);
                Esit("daha okunmadı", "", a.Al(10, "Instagram - Google Chrome", z(0), out bek)); Bak("bekleniyor", bek);
                a.Yaz(10, "Instagram - Google Chrome", "instagram.com", z(0)); Esit("okundu", "instagram.com", a.Al(10, "Instagram - Google Chrome", z(0), out bek)); Bak("beklenmiyor", !bek);
                a.Yaz(10, "Instagram - Google Chrome", null, z(0)); Esit("aynı sayfada adres yazarken durur", "instagram.com", a.Al(10, "Instagram - Google Chrome", z(0), out bek));
                Esit("yeni pencere: daha okunmadı", "", a.Al(20, "Yeni Sekme - Google Chrome", z(0), out bek)); Bak("yeni pencere bekleniyor", bek);
                a.Yaz(20, "Yeni Sekme - Google Chrome", null, z(0)); Esit("yeni pencere, adres boş", "", a.Al(20, "Yeni Sekme - Google Chrome", z(0), out bek)); Bak("artık beklenmiyor", !bek);
                Esit("yalnız Chrome yazar", "I Chrome", T("chrome", "Yeni Sekme - Google Chrome", a.Al(20, "Yeni Sekme - Google Chrome", z(0), out bek)));
                a.Yaz(20, "Instagram - Google Chrome", "instagram.com", z(0)); a.Yaz(20, "Yeni Sekme - Google Chrome", null, z(0)); Esit("aynı pencerede yeni sekme", "", a.Al(20, "Yeni Sekme - Google Chrome", z(0), out bek));
            
                // başlığı durmadan değişen sayfa: yeni okunan adres geçerli olur, önceki sitede kalmaz
                a = new AdresHafizasi(); a.Yaz(30, "Arama", "google.com", z(1)); Esit("aramada", "google.com", a.Al(30, "Arama", z(2), out bek));
                Esit("siteye girdi, daha okunmadı", "", a.Al(30, "(1) Yeni mesaj", z(3), out bek)); Bak("bekler", bek); a.Yaz(30, "(1) Yeni mesaj", "ornek-kalip.com", z(3.1));
                Esit("başlık yine değişti", "ornek-kalip.com", a.Al(30, "Ornek", z(4), out bek)); Bak("beklemez", !bek); a.Yaz(30, "Ornek", "ornek-kalip.com", z(4.1)); Esit("değişmeyi sürdürür", "ornek-kalip.com", a.Al(30, "(1) Yeni mesaj", z(5), out bek));
                Esit("başka pencere bekler", "", a.Al(31, "Yeni", z(6), out bek)); Bak("başka pencere", bek);
            }
            // Chrome eklentisinin dili
            {
                Func<string, string[]> coz = x => EklentiDili.Coz(System.Text.Encoding.UTF8.GetBytes(x));
                Sekme sk = EklentiDili.SekmeOku(coz("\"sekme|12|Ornek-Kalip.com|Etek%20kal%C4%B1b%C4%B1%20%7C%20Ders\"")); Bak("sekme okundu", sk != null && sk.No == "12" && sk.Alan == "ornek-kalip.com" && sk.Baslik == "Etek kalıbı | Ders");
                Bak("odak yok", EklentiDili.SekmeOku(coz("\"yok\"")) == null); Bak("kapatma cevabı sekme değil", EklentiDili.SekmeOku(coz("\"gitti|12\"")) == null && coz("\"kaldi|12\"")[0] == "kaldi"); Bak("bozuk", EklentiDili.SekmeOku(coz("{}")) == null && EklentiDili.SekmeOku(coz("")) == null && EklentiDili.SekmeOku(coz("\"sekme|1|a.com\"")) == null && EklentiDili.Coz(null).Length == 1);
                Esit("boş sekme adı", Taniyici.BosSayfa, EklentiDili.SekmeOku(coz("\"sekme|5||\"")).Alan); Esit("türkçe alan adı", "türk.com", EklentiDili.SekmeOku(coz("\"sekme|5|xn--trk-hoa.com|a\"")).Alan);
                Esit("istek", "\"kapat|12|a.com|1\"", System.Text.Encoding.UTF8.GetString(EklentiDili.Yaz("kapat", "12", "a.com", "1")));
                Bak("pencere uyar", EklentiDili.Uyar("Etek kalıbı | Ders - Google Chrome", "Etek kalıbı | Ders") && EklentiDili.Uyar("Etek  kalıbı\u200E - Google Chrome", " Etek kalıbı ") && EklentiDili.Uyar(new string('a', 300) + " - Google Chrome", new string('a', 120)));
                Bak("pencere uymaz", !EklentiDili.Uyar("Gelen Kutusu - Google Chrome", "Etek kalıbı") && !EklentiDili.Uyar("Adsız - Google Chrome", "") && !EklentiDili.Uyar("", "a"));
            }
            Esit("başka site: gezinme", "G hurriyet.com.tr", T("chrome", "Haberler", "hurriyet.com.tr")); Esit("google iş", "I Google", T("chrome", "", "google.com")); Esit("çeviri iş", "I DeepL", T("chrome", "", "deepl.com"));
            Esit("alışveriş: gezinme", "G Trendyol", T("chrome", "", "trendyol.com")); Esit("haber: gezinme", "G Mynet", T("chrome", "", "www.mynet.com")); Esit("video: göz", "O Netflix", T("chrome", "", "netflix.com"));
            Esit("şirket postası iş", "I E-posta", T("chrome", "", "mail.firma.com.tr")); Esit("yazıcı sayfası iş", "I 192.168.1.20", T("chrome", "", "192.168.1.20")); Bak("iş dışı", Tur.Disi('D') && Tur.Disi('O') && Tur.Disi('X') && !Tur.Disi('G') && !Tur.Disi('I') && !Tur.Disi('K') && !Tur.Oyalandi('G') && !Tur.Oyalandi('D'));
            Bak("iş, internet", Tur.IsGibi('I') && Tur.IsGibi('G') && !Tur.IsGibi('K') && !Tur.IsGibi('D') && !Tur.IsGibi('O')); Bak("uzarsa uyarılan", Tur.Gezildi('G') && Tur.Gezildi('D') && !Tur.Gezildi('I'));
            // Google'ın yüzleri ayrı adla
            Esit("çeviri", "I Google Çeviri", T("chrome", "Google Çeviri", "translate.google.com")); Esit("haritalar", "maps.google.com", Taniyici.SiteAdi("google.com/maps/place/x")); Esit("görseller", "images.google.com", Taniyici.SiteAdi("https://www.google.com/search?q=etek&udm=2&sa=1")); Esit("görseller eski", "images.google.com", Taniyici.SiteAdi("google.com/search?tbm=isch&q=a")); Esit("arama", "google.com", Taniyici.SiteAdi("google.com/search?q=udm=22")); Esit("görseller adı", "I Google Görseller", T("chrome", "", "images.google.com")); Esit("google haberler", "G Google Haberler", T("chrome", "", "news.google.com"));
            // adres eski kaldıysa Google denmez
            Esit("başlık Google değil", "G Başka site", T("chrome", "Etek kalıbı nasıl çizilir - Google Chrome", "google.com")); Esit("başlık Google", "I Google", T("chrome", "etek kalıbı - Google'da Ara - Google Chrome", "google.com")); Esit("başlık yok", "I Google", T("chrome", "", "google.com"));
            // site olmayan sayfada başlıktaki kelimeye bakılmaz
            // WhatsApp ayrı pencerede: adres çubuğu yok, tarayıcının adı başlıkta yazmaz; Chrome kapatılırken ona dokunulmaz
            Esit("ayrı penceredeki WhatsApp", "I WhatsApp", T("chrome", "WhatsApp Web", "")); Esit("ayrı penceredeki WhatsApp, mesaj var", "I WhatsApp", T("chrome", "WhatsApp Web - (2) WhatsApp", "")); Esit("eklentiden WhatsApp", "I WhatsApp", T("chrome", "(2) WhatsApp", "web.whatsapp.com"));
            Esit("sekmeli pencerenin eki", " - Google Chrome", Taniyici.TarayiciEki("Etek - Kalıp - Google Chrome")); Esit("yeni sekme eki", " - Google Chrome", Taniyici.TarayiciEki("Yeni Sekme - Google Chrome")); Esit("firefox eki", " \u2014 Mozilla Firefox", Taniyici.TarayiciEki("Örnek - Sayfa \u2014 Mozilla Firefox"));
            Bak("uygulama penceresinde ek yok", Taniyici.TarayiciEki("WhatsApp Web") == "" && Taniyici.TarayiciEki("") == "" && Taniyici.TarayiciEki(null) == "" && Taniyici.TarayiciEki("WhatsApp Web - (2) WhatsApp") != " - Google Chrome");
            Esit("boş sayfa", "I Chrome", T("chrome", "YouTube geçmişi - Google Chrome", Taniyici.BosSayfa)); Esit("boş sayfa Eleman olabilir", "I " + Taniyici.Asorti, T("chrome", "Asorti Aracı - Google Chrome", Taniyici.BosSayfa));
            // Siteler İnternet başlığında
            {
                Func<string, char, bool, int, YerSuresi> v = (a, u, si, sn) => new YerSuresi { Ad = a, Tur = u, Site = si, Saniye = sn };
                var l = new List<YerSuresi> { v("Gerber, pastal", 'I', false, 5000), v("Google", 'I', true, 300), v("Excel", 'I', false, 400), v("WhatsApp", 'I', true, 900), v("ornek-kalip.com", 'G', true, 250) };
                List<YerSuresi> r = Taniyici.Internetle(l); Esit("sıra", "Gerber, pastal,WhatsApp,İnternet,Excel".Length, string.Join(",", r.Select(x => x.Ad)).Length); Esit("başlık toplamı", 550, r.Find(x => x.Ad == "İnternet").Saniye); Esit("altındakiler", "Google,ornek-kalip.com", string.Join(",", r.Find(x => x.Ad == "İnternet").Alt.Select(x => x.Ad)));
                l.RemoveAt(4); Bak("tek site başlıksız", Taniyici.Internetle(l).Any(x => x.Ad == "Google") && Taniyici.Internetle(l).All(x => x.Alt == null)); Esit("boş sekme", "Boş sekme", Taniyici.SiteYazisi("Chrome")); Esit("site adı", "Google", Taniyici.SiteYazisi("Google"));
                Bak("diğer denen site İnternet'te durmaz", !Taniyici.InternetMi(v("x.com", 'D', true, 1)) && !Taniyici.InternetMi(v("Instagram", 'O', true, 1)));
                Defter dt = Defter.Oku("tur=G|site.com\ntur=I|Google\n"); Bak("3.1'in Diğer'i", dt.Turler["site.com"] == 'D' && dt.Turler["Google"] == 'I');
            }
            Bak("gezinilen site iş yapılabilir", Taniyici.Degisir(new YerSuresi { Ad = "hurriyet.com.tr", Tur = 'G', Site = true }));
            // Yazdırılan rapordaki adlar
            Func<string, char, bool, string> kagit = (ad, tur, site) => Taniyici.KagitAdi(new YerSuresi { Ad = ad, Tur = tur, Site = site });
            Esit("kâğıtta e-posta", "E-posta", kagit("E-posta", Tur.Is, false)); Esit("kâğıtta webmail", "E-posta", kagit("E-posta", Tur.Is, true)); Esit("kâğıtta gmail", "E-posta", kagit("Gmail", Tur.Is, true));
            Esit("kâğıtta whatsapp", "Yazışma", kagit("WhatsApp", Tur.Is, true)); Esit("kâğıtta site", "İnternet", kagit("ornek.com", Tur.Gezinme, true)); Esit("kâğıtta program", "Excel", kagit("Excel", Tur.Is, false));
            Esit("kâğıtta sosyal medya", "Diğer", kagit("YouTube", Tur.Oyalanma, true)); Esit("diğer denen e-posta", "Diğer", kagit("E-posta", Tur.Diger, false));

            // WhatsApp iş yerinde haberleşme: hiçbir hâlinde göz çıkmaz
            Esit("whatsapp programı", "I WhatsApp", T("whatsapp")); Esit("whatsapp yeni program", "I WhatsApp", T("whatsapp.root")); Esit("whatsapp web", "I WhatsApp", T("chrome", "", "web.whatsapp.com"));
            Esit("whatsapp web başlıktan", "I WhatsApp", T("msedge", "(3) WhatsApp - Profil 1 - Microsoft Edge")); Esit("whatsapp business", "I WhatsApp", T("chrome", "WhatsApp Business"));
            { var w = new Nobetci(); bool sus = true; for (int j = 1; j < 1200; j++) if (w.Bak(S(12, 22, 9).AddSeconds(j), 1, Taniyici.Bul("whatsapp", "", "", "", ""), true) != NobetIsi.Yok) sus = false; Bak("whatsapp'ta göz susar", sus); }
            Esit("tiktok", "O TikTok", T("chrome", "", "tiktok.com")); Esit("x", "O X", T("chrome", "", "x.com")); Esit("facebook alt alan", "O Facebook", T("msedge", "", "tr-tr.facebook.com"));
            Esit("dizi sitesi", "O dizifilmizle.net", T("chrome", "", "dizifilmizle.net")); Esit("oyun sitesi", "X oyunlar1.com", T("chrome", "", "oyunlar1.com"));
            Esit("gmail google sayılmaz", "I Gmail", T("chrome", "", "mail.google.com"));
            Esit("google", "I Google", T("chrome", "", "google.com"));
            Esit("başka site", "G kariyer.net", T("chrome", "", "kariyer.net"));
            Esit("benzer ad karışmaz", "G notalfa2.org", T("chrome", "", "notalfa2.org"));
            Esit("x.com ile biten başka site", "G linux.com", T("chrome", "", "linux.com"));
            Esit("pdf adresten", "I PDF", T("chrome", "", "pdf"));
            Esit("pdf başlıktan", "I PDF", T("msedge", "olcu.pdf - Microsoft Edge"));
            Esit("site okunamadı", "I Chrome", T("chrome", "Yeni Sekme - Google Chrome"));
            Func<string, char, bool> dgs = (a, tr) => Taniyici.Degisir(new YerSuresi { Ad = a, Tur = tr });
            Bak("kaçış yolu yok", !dgs("Instagram", 'O') && !dgs("Alfa2", 'X') && !dgs("Discord", 'O') && !dgs("YouTube", 'I') && !dgs("Gerber, kalıp", 'K') && dgs("kariyer.net", 'I') && dgs("Excel", 'I') && dgs("kariyer.net", 'O'));
            Bak("site işareti", Taniyici.Bul("chrome", "", "", "", "youtube.com").Site && !Taniyici.Bul("excel", "", "", "", "").Site);

            Esit("adres", "play.alfa2.org", Taniyici.SiteAdi("https://play.alfa2.org/oyun?x=1#a"));
            Esit("adres, şemasız", "youtube.com", Taniyici.SiteAdi("youtube.com/watch?v=abc"));
            Esit("adres, www", "instagram.com", Taniyici.SiteAdi("www.instagram.com"));
            Esit("adres, kapı no", "192.168.1.5", Taniyici.SiteAdi("http://192.168.1.5:8080/a"));
            Esit("adres, arama yazısı", "", Taniyici.SiteAdi("gerber pens nasıl"));
            Esit("adres, yarım yazı", "", Taniyici.SiteAdi("alfa"));
            Esit("adres, boş", "", Taniyici.SiteAdi(""));
            Esit("adres, chrome içi", "", Taniyici.SiteAdi("chrome://settings"));
            Esit("adres, pdf", "pdf", Taniyici.SiteAdi("file:///C:/olcu tablosu.pdf"));
            Esit("adres, internetteki pdf", "pdf", Taniyici.SiteAdi("https://site.com/a.pdf?x=1"));
            Esit("adres, kullanıcı", "site.com", Taniyici.SiteAdi("https://a:b@site.com/"));
        }

        static readonly Yer Kal = new Yer("Gerber, kalıp", Tur.Kalip), Pas = new Yer("Gerber, pastal", Tur.Is), Yt = new Yer("YouTube", Tur.Oyalanma, true), Alfa = new Yer("Alfa2", Tur.Oyun, true);

        static void GozDefteriT()
        {
            var g = new GozDefteri();
            DateTime t = S(12, 22, 8, 0);
            for (int i = 1; i <= 600; i++) g.Isle(t.AddSeconds(i), 1, Kal);                  // 08:00-08:10 kalıp
            for (int i = 601; i <= 780; i++) g.Isle(t.AddSeconds(i), 1, Yt);                 // 08:10-08:13 YouTube
            for (int i = 781; i <= 800; i++) g.Isle(t.AddSeconds(i), 1, Pas);                // 20 sn pastal: dakikanın rengi olmaz
            for (int i = 801; i <= 1200; i++) g.Isle(t.AddSeconds(i), 1, Kal);
            GozGunu d = g.Al(t);
            Esit("kalıp saniye", 1000, d.Yerler[0].Saniye); Esit("youtube saniye", 180, d.Yerler[1].Saniye); Esit("pastal saniye", 20, d.Yerler[2].Saniye);
            Esit("oyalanma toplamı", 180, d.Toplam(Tur.Oyalandi));
            string p = string.Join(" ", d.Parcalar().Select(x => x.Bas + "-" + x.Son + ":" + x.Sira));
            Esit("şerit", "480-490:0 490-493:1 493-500:0", p.Replace(" 500-501:0", "").Replace("493-501", "493-500"));

            // 10 dk dokunulmadı: geri al
            var h = new GozDefteri();
            for (int i = 1; i <= 1500; i++) h.Isle(t.AddSeconds(i), 1, i <= 900 ? Kal : Yt);
            h.GeriAl(t.AddSeconds(900));
            Esit("geri alındı", 0, h.Al(t).Yerler[1].Saniye); Esit("öncesi duruyor", 900, h.Al(t).Yerler[0].Saniye);
            Esit("şerit de geri alındı", 494, h.Al(t).Dakikalar.Keys.Last());

            // yazıp okuma
            g.Isle(S(12, 23, 9, 0, 1), 1, new Yer("a|b = c", Tur.Is));
            string m = g.Yaz(G(12, 1)); var o = new GozDefteri(); o.Oku(m);
            Esit("aynı yazı", m, o.Yaz(G(12, 1)));
            Esit("çubuklu ad", "a|b = c", o.Al(G(12, 23)).Yerler[0].Ad);
            Bak("site işareti kalır", o.Al(t).Yerler[1].Site && !o.Al(t).Yerler[0].Site);
            Esit("başka ay yazılmaz", "son=tamam\r\n", g.Yaz(G(11, 1)));
            o = new GozDefteri(); o.Oku("yer=2026-12-22|K\nserit=2026-12-22|x,1+2,3+4:9,5+99999:0\nyer=?|K|p|1|a\nserit=\n");
            Bak("bozuk satır çökertmez", true);

            // en uzun kesintisiz kalıp: 2 dk pastal bozmaz, YouTube bozar
            var u = new GozDefteri(); int z = 0;
            Action<int, Yer> dk = (kac, y) => { for (int j = 0; j < kac * 60; j++) u.Isle(S(12, 24, 8).AddSeconds(z++), 1, y); };
            dk(20, Kal); dk(2, Pas); dk(15, Kal); Esit("kısa pastal bozmaz", 37, u.Al(G(12, 24)).EnUzunKalip());
            dk(1, Yt); dk(30, Kal); Esit("youtube bozar", 37, u.Al(G(12, 24)).EnUzunKalip()); dk(10, Kal); Esit("yeni en uzun", 40, u.Al(G(12, 24)).EnUzunKalip());
            dk(5, Pas); dk(10, Kal); Esit("uzun pastal bozar", 40, u.Al(G(12, 24)).EnUzunKalip());
            // deneme: kopyayı geri koy
            GozGunu kopya = u.Al(G(12, 24)).Kopya(); dk(3, Yt); u.Koy(G(12, 24), kopya);
            Esit("deneme geri alındı", 60, u.Al(G(12, 24)).Toplam(Tur.Oyalandi)); u.Koy(G(12, 24), null); Bak("boşa döndü", u.Al(G(12, 24)) == null);
            var dd = Kur("12-21:180"); string once = dd.Yaz(); dd.Cumartesi = true; dd.AlYadaAc(G(12, 22)).Saniye = 500;
            dd.KayitlariAl(Defter.Oku(once)); Bak("defter geri alındı", dd.Al(G(12, 22)) == null && dd.Cumartesi && dd.Saniye(G(12, 21)) == 180 * 60);

            // dönem toplamı
            List<YerSuresi> l = g.Topla(G(12, 21), G(12, 27));
            Esit("toplam sırası", "Gerber, kalıp,YouTube,Gerber, pastal,a|b = c", string.Join(",", l.Select(x => x.Ad)));
            Esit("gün sayısı", 2, g.GunSayisi(G(12, 21), G(12, 27)));
            // tür değişince günün toplamı yeni türe geçer
            g.Isle(t.AddSeconds(1201), 1, new Yer("YouTube", Tur.Is, true));
            Esit("tür değişti", 0, g.Al(t).Toplam(Tur.Oyalandi));
            g.GunuSil(t); Bak("gün silindi", g.Al(t) == null && g.Al(G(12, 23)) != null);
        }

        static void HedefT()
        {
            // 2026-12-07 Pazartesi. Hedef 120 dk.
            DateTime pzt = G(12, 7), sonraki = G(12, 14);
            Func<string, int, int> yeni = (s, h) => HedefPlani.Yeni(Kur(s, h), pzt);
            Esit("5/5 artar", 135, yeni("12-07:120 12-08:130 12-09:120 12-10:150 12-11:121", 120));
            Esit("4/5 artar", 135, yeni("12-07:120 12-08:130 12-09:20 12-10:150 12-11:121", 120));
            Esit("3/5 aynı", 120, yeni("12-07:120 12-08:130 12-09:20 12-10:150 12-11:60", 120));
            Esit("2/5 iner: 15", 105, yeni("12-07:120 12-08:130 12-09:110 12-10:115 12-11:100", 120));
            Esit("2/5 iner, ortanca düşük: en çok 30", 90, yeni("12-07:120 12-08:130 12-09:20 12-10:30 12-11:10", 120));
            Esit("0/5 iner", 90, yeni("12-07:10 12-08:0", 120));
            Esit("ortancaya iner", 150, yeni("12-07:155 12-08:160 12-09:150 12-10:20 12-11:158", 180));
            Esit("bir saatin altına inmez", 60, yeni("12-07:5 12-08:5", 75)); Esit("60 kalır", 60, yeni("12-07:5 12-08:5", 60)); Esit("elle 45 yapılmışsa inmez", 45, yeni("12-07:5", 45));
            Esit("dört saatte durur", 240, yeni("12-07:240 12-08:240 12-09:240 12-10:240 12-11:240", 240)); Esit("dört saate yaklaşır", 240, yeni("12-07:230 12-08:230 12-09:230 12-10:230 12-11:230", 230));
            Esit("elle beş saat kalır", 300, yeni("12-07:300 12-08:300 12-09:300 12-10:300 12-11:300", 300)); Esit("elle beş saat tutmazsa iner", 270, yeni("12-07:100 12-08:100", 300));
            Esit("izinli gün sayılmaz: 3/3", 135, yeni("12-07:120 12-08:i 12-09:i 12-10:150 12-11:121", 120));
            Esit("kısa haftada karar yok", 120, yeni("12-07:120 12-08:i 12-09:i 12-10:i 12-11:121", 120)); Esit("kısa hafta, kötü", 120, yeni("12-07:20 12-08:i 12-09:i 12-10:i 12-11:12", 120));
            Esit("cumartesi telafi", 135, yeni("12-07:120 12-08:130 12-09:20 12-10:150 12-11:60 12-12:120", 120));
            Esit("çarşamba başlayan: 3/3", 135, yeni("12-09:120 12-10:150 12-11:121", 120)); Esit("perşembe başlayan: karar yok", 120, yeni("12-10:150 12-11:121", 120));
            Esit("kayıt yok", 120, yeni("", 120));

            // Hafta başında bir kez
            Defter d = Kur("12-07:120 12-08:130 12-09:120 12-10:150 12-11:121", 120);
            Bak("ilk bakış değiştirmez", HedefPlani.Ayarla(d, G(12, 8)) && d.HedefDk == 120 && d.HedefHaftasi == pzt && d.HedefHaber == "");
            Bak("aynı hafta bakmaz", !HedefPlani.Ayarla(d, G(12, 13)));
            d.AlYadaAc(sonraki).Gelis = 520;
            Bak("pazartesi artar", HedefPlani.Ayarla(d, sonraki)); Esit("yeni hedef", 135, d.HedefDk); Esit("önceki", 120, d.HedefOnceki); Esit("haber", "hafta", d.HedefHaber); Esit("bugün de uyar", 135 * 60, d.HedefOf(sonraki));
            Esit("geçmiş hedef durur", 120 * 60, d.HedefOf(G(12, 9))); Esit("zincir sürer", 5, Zincir.Say(d, sonraki));
            Bak("bir kez", !HedefPlani.Ayarla(d, G(12, 15)) && d.HedefDk == 135);
            Defter o = Defter.Oku(d.Yaz()); Bak("dosyadan", o.HedefDk == 135 && o.HedefOnceki == 120 && o.HedefHaber == "hafta" && o.HedefHaftasi == sonraki && o.OtoHedef);
            HedefPlani.Sec(o, 120, sonraki); Bak("eskisi kalsın", o.HedefDk == 120 && o.HedefHaber == "" && o.HedefOf(sonraki) == 7200); Esit("elle üst sınır", 600, Sinir(o, 900)); Esit("elle alt sınır", 30, Sinir(o, 5));
            // çarşamba açıldıysa da o hafta bir kez
            d = Kur("12-07:10 12-08:10", 120); HedefPlani.Ayarla(d, pzt); HedefPlani.Ayarla(d, G(12, 16)); Esit("çarşamba açılış", 90, d.HedefDk); Esit("haber indi", "hafta", d.HedefHaber);
            // kapalıysa dokunmaz
            d = Kur("12-07:120 12-08:130 12-09:120 12-10:150 12-11:121", 120); d.OtoHedef = false; HedefPlani.Ayarla(d, pzt); HedefPlani.Ayarla(d, sonraki); Bak("kapalı", d.HedefDk == 120 && d.HedefHaber == "" && !Defter.Oku(d.Yaz()).OtoHedef);

            // 2.1'den geçiş
            o = Defter.Oku("hedefdk=180\r\nisbasi=08:00\r\ngun=2026-12-22|4000|10800|0\r\nson=tamam\r\n");
            Bak("üç saatlik ilk ayar iki saate", o.HedefDk == 120 && o.HedefHaber == "ilk" && o.HedefOnceki == 180); HedefPlani.Ayarla(o, G(12, 22)); Esit("bugünün hedefi de", 7200, o.HedefOf(G(12, 22))); Esit("haber durur", "ilk", o.HedefHaber);
            Bak("bir kez iner", Defter.Oku(o.Yaz()).HedefDk == 120 && Defter.Oku("hedefdk=180\r\notohedef=1\r\nson=tamam").HedefDk == 180);
            o = Defter.Oku("hedefdk=150\r\nson=tamam"); Bak("elle seçilmiş hedef kalır", o.HedefDk == 150 && o.HedefHaber == "" && o.OtoHedef); Bak("yeni kullanıcı", new Defter().HedefDk == 120 && new Defter().HedefHaber == "" && Defter.Oku("").HedefDk == 120);

            // Bu hafta ne gerek
            d = Kur("12-07:120 12-08:130", 120); Esit("salı bitti: 2 daha", 2, HedefPlani.Gereken(d, G(12, 8))); Esit("çarşamba sabahı: 2", 2, HedefPlani.Gereken(d, G(12, 9)));
            d = Kur("12-07:120 12-08:130 12-09:120 12-10:125", 120); Esit("dört oldu", 0, HedefPlani.Gereken(d, G(12, 10)));
            d = Kur("12-07:20 12-08:30", 120); Esit("çarşamba, 3 gün 4 halka: olmaz", -1, HedefPlani.Gereken(d, G(12, 9)));
            d = Kur("12-07:20 12-08:130", 120); Esit("çarşamba, 3 gün 3 halka", 3, HedefPlani.Gereken(d, G(12, 9)));
            d = Kur("12-07:240", 240); Esit("tavanda yok", -1, HedefPlani.Gereken(d, G(12, 8))); d = Kur("12-07:120", 120); d.OtoHedef = false; Esit("kapalıysa yok", -1, HedefPlani.Gereken(d, G(12, 8))); Esit("kayıt yoksa yok", -1, HedefPlani.Gereken(new Defter(), G(12, 8)));

            Esit("alışkanlık", 3, HedefPlani.Aliskanlik(Kur("12-07:120 12-08:20 12-09:20 12-10:20 12-11:120 12-14:130", 120)));
        }

        static int Sinir(Defter d, int dk) { HedefPlani.Sec(d, dk, G(12, 14)); return d.HedefDk; }

        static void NobetciT()
        {
            DateTime t = S(12, 22, 9);
            var n = new Nobetci(); int i = 0, bosta = 0;
            Func<int, Yer, bool, NobetIsi> bak = (kac, y, _) => { NobetIsi r = NobetIsi.Yok; for (int j = 0; j < kac; j++) { NobetIsi x = n.Bak(t.AddSeconds(++i), 1, y, true, bosta); if (x != NobetIsi.Yok) r = x; } return r; };

            // oyun: 3 sn
            n = new Nobetci(); Esit("oyun 2 sn", NobetIsi.Yok, bak(2, Alfa, false)); Esit("oyun 3 sn", NobetIsi.GozuAc, bak(1, Alfa, false)); Bak("göz açık", n.Acik);
            Esit("açıkken tekrar yok", NobetIsi.Yok, bak(6, Alfa, false));
            Esit("işe döndü", NobetIsi.GozuKapat, bak(3, Pas, false)); Bak("göz kapandı", !n.Acik);
            // sosyal medya da aynı
            Esit("youtube 2", NobetIsi.Yok, bak(2, Yt, false)); Esit("youtube 3", NobetIsi.GozuAc, bak(1, Yt, false)); Bak("kaş düz", !n.KasCatik);
            Esit("9 sn", NobetIsi.Yok, bak(6, Yt, false)); Esit("10 sn: kaş çatık", NobetIsi.KasCat, bak(1, Yt, false)); Bak("kaş çatık", n.KasCatik); Esit("bu gidiş", 10, n.BuGidis);
            Esit("19 sn, inmedi", NobetIsi.Yok, bak(9, Yt, false)); Esit("20 sn: indir", NobetIsi.Indir, bak(1, Yt, false));
            Esit("bir kez", NobetIsi.Yok, bak(100, Yt, false));
            // indirme kapalıysa ve göz elle kapatıldıysa: 1 dk sonra yeniden, kaşı da çatık
            n.Kapatti(t.AddSeconds(i)); Esit("1 dk sessiz", NobetIsi.Yok, bak(59, Yt, false)); Esit("sonra yeniden", NobetIsi.GozuAc, bak(1, Yt, false)); Esit("hemen kaş", NobetIsi.KasCat, bak(1, Yt, false));
            // gözü kapatmak süreyi uzatmaz
            n = new Nobetci(); bak(5, Yt, false); n.Kapatti(t.AddSeconds(i)); Esit("kapatsa da 20 sn'de iner", NobetIsi.Indir, bak(15, Yt, false));
            // X'e basıp işe döndü, sonra yine girdi: bir dakika beklenmez
            n = new Nobetci(); bak(4, Yt, false); n.Kapatti(t.AddSeconds(i)); bak(5, Kal, true); Esit("X'ten sonra yeniden girince", NobetIsi.GozuAc, bak(3, Yt, false));
            n = new Nobetci(); bak(4, Yt, false); n.Kapatti(t.AddSeconds(i)); bak(16, Yt, false); n.Dondu(); Esit("X, indirme, yeniden", NobetIsi.GozuAc, bak(8, Yt, false));
            // indirildikten sonra yeniden açarsa baştan
            n = new Nobetci(); bak(20, Yt, false); n.Dondu(); Esit("indirdikten sonra 7 sn", NobetIsi.Yok, bak(7, Yt, false)); Esit("indirdikten sonra 8 sn", NobetIsi.GozuAc, bak(1, Yt, false)); bak(5, Kal, true); bak(3, Yt, false);
            Esit("döndü", NobetIsi.GozuKapat, bak(3, Kal, true)); Bak("kaş düzeldi", !n.KasCatik && n.BuGidis == 0);
            // bir saniyelik geçiş sayacı sıfırlamaz
            n = new Nobetci(); bak(2, Yt, false); bak(2, Pas, false); Esit("göz kandırılmaz", NobetIsi.GozuAc, bak(1, Yt, false));
            // Instagram'dan YouTube'a geçmek de sayacı sıfırlamaz
            n = new Nobetci(); bak(2, new Yer("Instagram", Tur.Oyalanma, true), false); Esit("siteden siteye", NobetIsi.GozuAc, bak(1, Yt, false));
            // mola: bir saat kesintisiz çizince bir kez
            n = new Nobetci(); Esit("59 dk", NobetIsi.Yok, bak(3599, Kal, true)); Esit("60 dk: mola", NobetIsi.Mola, bak(1, Kal, true)); Esit("mola bir kez", NobetIsi.Yok, bak(3700, Kal, true));
            n = new Nobetci(); bak(2000, Kal, true); bak(90, Pas, true); Esit("kısa pastal bozmaz", NobetIsi.Mola, bak(1600, Kal, true));
            n = new Nobetci(); bak(3000, Kal, true); bak(130, Pas, true); Esit("iki dakikayı geçince yeniden", NobetIsi.Yok, bak(3000, Kal, true));
            n = new Nobetci(); bak(3000, Kal, true); bosta = 200; bak(1, Kal, true); bosta = 0; Esit("üç dakika dinlendi, yeniden", NobetIsi.Yok, bak(3000, Kal, true)); Esit("dinlenmeden sonra bir saat", NobetIsi.Mola, bak(600, Kal, true));
            n = new Nobetci(); bak(3500, Kal, true); Esit("oyalanmak bozar", NobetIsi.Yok, bak(2, Yt, true)); Esit("oyalanınca baştan", NobetIsi.Yok, bak(3000, Kal, true));
            // mesai dışında uyarmaz
            n = new Nobetci(); NobetIsi u = NobetIsi.Yok; for (int j = 0; j < 500; j++) { NobetIsi x = n.Bak(t.AddSeconds(++i), 1, Alfa, false); if (x != NobetIsi.Yok) u = x; }
            Esit("öğle arasında uyarmaz", NobetIsi.Yok, u); Esit("öğle bitince önce göz", NobetIsi.GozuAc, bak(3, Alfa, false));
            // başka siteler: önce ne yaptığına bakılır, iki dakika gezinirse sağ altta haber
            Yer hab = new Yer("haber.com", Tur.Gezinme, true), ggl = new Yer("Google", Tur.Is, true), krm = new Yer("Chrome", Tur.Is, true), alv = new Yer("spor.com", Tur.Gezinme, true);
            n = new Nobetci(); Esit("yalnız Chrome açık", NobetIsi.Yok, bak(1000, krm, false)); Esit("google'da aramak", NobetIsi.Yok, bak(1000, ggl, false));
            Esit("sitede ilk iki dakika", NobetIsi.Yok, bak(119, hab, false)); Esit("iki dakika gezindi", NobetIsi.IsineDon, bak(1, hab, false)); Esit("ne kadar", 120, n.Gezinme); Bak("göz çıkmaz", !n.Acik);
            Esit("hemen yinelemez", NobetIsi.Yok, bak(299, hab, false)); Esit("beş dakika sonra yine", NobetIsi.IsineDon, bak(1, hab, false));
            bak(61, Kal, true); Esit("işe dönünce sıfırlanır", 0, n.Gezinme); Esit("sonra yine iki dakika", NobetIsi.IsineDon, bak(120, hab, false));
            n = new Nobetci(); Esit("diğer denen program da", NobetIsi.IsineDon, bak(120, new Yer("Bulmaca", Tur.Diger), false));
            n = new Nobetci(); bak(60, hab, false); bak(20, ggl, false); Esit("siteden siteye birikir", NobetIsi.IsineDon, bak(60, alv, false));
            n = new Nobetci(); u = NobetIsi.Yok; for (int j = 0; j < 500; j++) { NobetIsi x = n.Bak(t.AddSeconds(++i), 1, hab, false); if (x != NobetIsi.Yok) u = x; } Esit("öğle arasında gezinebilir", NobetIsi.Yok, u);
            n = new Nobetci(); Esit("instagramda yine göz", NobetIsi.GozuAc, bak(3, Yt, false)); bak(3, Kal, true);
            // öğle bitince gezinme baştan sayılır
            n = new Nobetci(); for (int j = 0; j < 500; j++) n.Bak(t.AddSeconds(++i), 1, hab, false); Esit("öğleden sonra yine önce bakar", NobetIsi.Yok, bak(119, hab, false)); Esit("sonra söyler", NobetIsi.IsineDon, bak(1, hab, false));
            // indirilen pencere Chrome'a basınca geri gelir: sekmeyi kapatacak kadar beklenir
            // kara liste: ilk geri sayım indirir, aynı gün ikincisi kapatır
            n = new Nobetci(); Esit("oyun ilk: iner", NobetIsi.Indir, bak(20, Alfa, false)); Bak("ilkinde kapatmaz", !n.Kapatacak); n.Dondu(); bak(5, Kal, false);
            Esit("oyun ikinci: göz üçüncü saniyede", NobetIsi.GozuAc, bak(3, Alfa, false)); Bak("bu kez kapatacak", n.Kapatacak); Esit("19. saniyede daha değil", NobetIsi.KasCat, bak(16, Alfa, false)); Esit("ikinci geri sayım: kapatır", NobetIsi.Kapat, bak(1, Alfa, false));
            n.Dondu(); bak(5, Kal, false); Esit("üçüncüde yine kapatır", NobetIsi.Kapat, bak(20, Alfa, false)); n.Dondu(); bak(5, Kal, false);
            Esit("instagram hep iner", NobetIsi.Indir, bak(20, Yt, false)); Bak("instagramda kapatmaz", !n.Kapatacak); n.Dondu(); bak(5, Kal, false); Esit("instagram ikinci: yine iner", NobetIsi.Indir, bak(20, Yt, false));
            n.YeniGun(); Esit("ertesi gün baştan", NobetIsi.Indir, bak(20, Alfa, false));
            n = new Nobetci(); bak(20, Alfa, false); n.Dondu(); bak(5, Kal, false); bak(12, Alfa, false); bak(4, Kal, false); Esit("sayım bitmeden dönerse kapatmaz", NobetIsi.KasCat, bak(19, Alfa, false));
            n = new Nobetci(); bak(20, Alfa, false); n.Dondu(); { NobetIsi x = NobetIsi.Yok; for (int j = 0; j < 100; j++) { NobetIsi q = n.Bak(t.AddSeconds(++i), 1, Alfa, false); if (q != NobetIsi.Yok) x = q; } Esit("öğle arasında kapatmaz", NobetIsi.Yok, x); }

            n = new Nobetci(); Esit("indir", NobetIsi.Indir, bak(20, Yt, false)); n.Dondu(); bak(5, Kal, false);
            Esit("geri açılınca hemen çıkmaz", NobetIsi.Yok, bak(7, Yt, false)); bak(3, krm, false); Esit("sekmeyi kapattıysa hiç çıkmaz", NobetIsi.Yok, bak(100, krm, false));
            Esit("sonraki girişte yine üç saniye", NobetIsi.GozuAc, bak(3, Yt, false)); bak(3, Kal, true);
            n = new Nobetci(); bak(20, Yt, false); n.Dondu(); bak(5, Kal, false); Esit("kapatmazsa sekizinci saniyede", NobetIsi.GozuAc, bak(8, Yt, false));
            n = new Nobetci(); bak(20, Yt, false); n.Dondu(true); bak(5, Kal, false); Esit("sekme kapandıysa yine üç saniyede", NobetIsi.GozuAc, bak(3, Yt, false));

            // başından kalktı: göz kapanır
            n = new Nobetci(); bak(3, Alfa, false);
            Esit("kimse yok", NobetIsi.GozuKapat, bak(3, null, false));
        }
    }
}
