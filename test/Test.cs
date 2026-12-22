using System;
using System.Collections.Generic;
using System.Linq;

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

        static int Main()
        {
            Sureler(); Zincirler(); KronometreT(); Raporlar(); Hatirlatmalar(); Dosya();
            Console.WriteLine(gecen + " geçti, " + kalan + " kaldı");
            return kalan == 0 ? 0 : 1;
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

            // Kaldığın yer
            d = Kur("12-07:180 12-08:180");
            d.Al(G(12, 7)).Nereden = "kol";
            Esit("dün not yoksa eski not gösterilmez", "", Zincir.KaldiginYer(d, G(12, 9)));
            d.Al(G(12, 8)).Nereden = "yaka";
            Esit("kaldığın yer", "yaka", Zincir.KaldiginYer(d, G(12, 9)));
            d.AlYadaAc(G(12, 9)).Saniye = 60;
            Esit("bugün başladı, dünkü not durur", "yaka", Zincir.KaldiginYer(d, G(12, 9)));
            d.Al(G(12, 9)).Nereden = "etek";
            Esit("bugün yazıldıysa o", "etek", Zincir.KaldiginYer(d, G(12, 9)));
        }

        static void KronometreT()
        {
            var d = new Defter(); var k = new Kronometre(d);
            DateTime t = S(12, 22, 8);
            k.Baslat(t);
            for (int i = 1; i <= 600; i++) k.Tik(t.AddSeconds(i), Yok);
            Esit("600 sn", 600, d.Saniye(t));
            // yarım saniyelik kaymalar kaybolmasın
            for (int i = 1; i <= 1000; i++) k.Tik(t.AddSeconds(600).AddMilliseconds(i * 1015), Yok);
            Bak("kayma birikmez", Math.Abs(d.Saniye(t) - 1615) <= 1);
            k.Bitir(t.AddSeconds(1616), Yok);
            int s1 = d.Saniye(t);
            k.Tik(t.AddSeconds(1700), Yok);
            Esit("durunca artmaz", s1, d.Saniye(t));
            k.Baslat(t.AddSeconds(3000)); k.Tik(t.AddSeconds(3010), Yok);
            Esit("devam eder", s1 + 10, d.Saniye(t));

            // uyku: 90 sn'den büyük boşluk sayılmaz
            int s2 = d.Saniye(t);
            k.Tik(t.AddSeconds(3010 + 1200), Yok);
            Esit("uyku sayılmaz", s2, d.Saniye(t));
            k.Tik(t.AddSeconds(3010 + 1201), Yok);
            Esit("uykudan sonra sürer", s2 + 1, d.Saniye(t));
            // saat geri alınırsa eksilmez
            k.Tik(t.AddSeconds(3010 + 300), Yok);
            Esit("saat geri", s2 + 1, d.Saniye(t));
            Bak("saat geri, sürüyor", d.Calisiyor);
            // uzun uyku: bırakılan saatte durur
            k.Tik(t.AddSeconds(3010 + 300 + 7200), Yok);
            Bak("uzun uykuda durur", !d.Calisiyor && k.KendiDurdu == t.AddSeconds(3010 + 300));
            Esit("uzun uyku sayılmaz", s2 + 1, d.Saniye(t));

            // öğle arasına Bitir'e basmadan çıkmak: kalktığı saatte durur, öğleden sonra sayılmaz
            d = new Defter(); k = new Kronometre(d); k.Baslat(t);
            for (int i = 1; i <= 3600; i++) k.Tik(t.AddSeconds(i), Yok);
            for (int i = 3601; i <= 7200; i++) k.Tik(t.AddSeconds(i), TimeSpan.FromSeconds(i - 3600));
            Bak("uzun arada durdu", !d.Calisiyor && !k.Arada);
            Esit("bırakılan saat", t.AddSeconds(3600), k.KendiDurdu.Value);
            for (int i = 7201; i <= 7300; i++) k.Tik(t.AddSeconds(i), Yok);
            Esit("öğleden sonra sayılmadı", 3600, d.Saniye(t));
            k.Baslat(t.AddSeconds(7300));
            Bak("başlayınca bilgi silinir", k.KendiDurdu == null);

            // 10 dk dokunmama: baştan sayılmaz, dönünce sürer
            d = new Defter { Model = "A" }; k = new Kronometre(d); k.Baslat(t);
            for (int i = 1; i <= 300; i++) k.Tik(t.AddSeconds(i), Yok);
            for (int i = 301; i <= 1500; i++) k.Tik(t.AddSeconds(i), TimeSpan.FromSeconds(i - 300));
            Bak("arada", k.Arada);
            Esit("ara geri alındı", 300, d.Saniye(t));
            Esit("model de geri alındı", 300, d.ModelSaniye);
            k.Tik(t.AddSeconds(1501), Yok);
            Bak("döndü", !k.Arada);
            Esit("ara süresi", 1201, k.SayilmayanAra);
            k.Tik(t.AddSeconds(1502), Yok);
            Esit("dönünce sürer", 301, d.Saniye(t));
            k.ArayiSay(t.AddSeconds(1502));
            Esit("ara sayıldı", 1502, d.Saniye(t));
            k.ArayiSay(t.AddSeconds(1502));
            Esit("iki kez sayılmaz", 1502, d.Saniye(t));

            // Başlamadan önceki dokunmama geri alınmaz
            d = new Defter(); d.AlYadaAc(t).Saniye = 5000; k = new Kronometre(d); k.Baslat(t);
            for (int i = 1; i <= 5; i++) k.Tik(t.AddSeconds(i), TimeSpan.FromMinutes(30));
            Esit("önceki süre korunur", 5000, d.Saniye(t));

            // Arada iken Bitir
            d = new Defter(); k = new Kronometre(d); k.Baslat(t);
            for (int i = 1; i <= 1200; i++) k.Tik(t.AddSeconds(i), TimeSpan.FromSeconds(Math.Max(0, i - 60)));
            k.Bitir(t.AddSeconds(1201), Yok);
            Esit("arada bitir", 60, d.Saniye(t));
            Bak("durdu", !d.Calisiyor && !k.Arada);

            // Gece yarısı
            d = new Defter(); k = new Kronometre(d); DateTime gece = S(12, 22, 23, 59, 50); k.Baslat(gece);
            for (int i = 1; i <= 20; i++) k.Tik(gece.AddSeconds(i), Yok);
            Bak("gece durur", !d.Calisiyor);
            Esit("o gün", 9, d.Saniye(gece));
            Esit("ertesi gün boş", 0, d.Saniye(gece.AddDays(1)));

            // Yeniden açılış
            d = new Defter(); k = new Kronometre(d); k.Baslat(t); k.Tik(t.AddSeconds(30), Yok);
            k = new Kronometre(d); k.Devral(t.AddSeconds(60));
            Bak("az önce kapandı, sürer", d.Calisiyor);
            k.Tik(t.AddSeconds(61), Yok);
            Esit("kapalıyken geçen sayılmaz", 31, d.Saniye(t));
            k = new Kronometre(d); k.Devral(t.AddMinutes(20));
            Bak("çok önce kapandı, durur", !d.Calisiyor);

            // Günü sıfırla
            d = new Defter { Model = "B", ModelSaniye = 4000 }; k = new Kronometre(d); k.Baslat(t);
            for (int i = 1; i <= 100; i++) k.Tik(t.AddSeconds(i), Yok);
            d.Al(t).Ogrendim = "x"; k.GunuSifirla(t.AddSeconds(100));
            Bak("sıfırlandı", d.Al(t) == null && !d.Calisiyor);
            Esit("modelin önceki süresi kaldı", 4000, d.ModelSaniye);

            // Model bitti
            BitenModel b = k.ModelBitti(t);
            Bak("model bitti", b.Ad == "B" && b.Saniye == 4000 && d.Model == "" && d.ModelSaniye == 0 && d.Bitenler.Count == 1);
            Bak("model yokken bitmez", k.ModelBitti(t) == null);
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
            // Öğrendiklerin yeni → eski
            d = Kur("12-14:180 12-15:180"); d.Al(G(12, 14)).Ogrendim = "a"; d.Al(G(12, 15)).Ogrendim = "b";
            d.Bitenler.Add(new BitenModel { Ad = "M", Tarih = G(12, 15), Saniye = 100 }); d.Bitenler.Add(new BitenModel { Ad = "N", Tarih = G(12, 22), Saniye = 100 });
            r = Rapor.Hazirla(d, G(12, 14), false, G(12, 23));
            Esit("öğrendiklerin", "b,a", string.Join(",", r.Ogrendiklerin.Select(x => x.Value)));
            Esit("bitenler", "M", string.Join(",", r.Bitenler.Select(x => x.Ad)));
            // Uzun aradan dönüş çökmesin
            r = Rapor.Hazirla(Kur("01-05:180"), G(12, 21), false, G(12, 22));
            Esit("uzun aradan sonra ilk gün", Gidis.Basinda, r.Gidis);
            r = Rapor.Hazirla(Kur("01-05:180"), G(12, 21), false, G(12, 24));
            Esit("uzun ara", Gidis.Kotulesiyor, r.Gidis);
        }

        static void Hatirlatmalar()
        {
            Defter d = Kur("12-21:180");
            Esit("erken", null, Hatirlatici.Bak(d, S(12, 22, 7, 59)));
            Esit("sabah", Hatirlatici.Sabah, Hatirlatici.Bak(d, S(12, 22, 8, 0)));
            Esit("tekrar yok", null, Hatirlatici.Bak(d, S(12, 22, 8, 1)));
            Esit("yarım saat", Hatirlatici.Hala, Hatirlatici.Bak(d, S(12, 22, 8, 30)));
            Esit("bir daha yok", null, Hatirlatici.Bak(d, S(12, 22, 9, 30)));
            d.AlYadaAc(G(12, 22)).Saniye = 600;
            Esit("öğle, yarım", Hatirlatici.Ogle, Hatirlatici.Bak(d, S(12, 22, 12, 0)));
            Esit("ikindi: dün kapalı, gerek yok", null, Hatirlatici.Bak(d, S(12, 22, 15, 0)));
            // dün açık kaldıysa ikindi hatırlatması
            d = Kur("12-18:180 12-21:20");
            Esit("ikindi", Hatirlatici.Ikindi, Hatirlatici.Bak(d, S(12, 22, 15, 0)));
            // kapandıysa öğle yok
            d = Kur("12-22:180");
            Esit("kapandı, öğle yok", null, Hatirlatici.Bak(d, S(12, 22, 12, 0)));
            d.Calisiyor = true;
            Esit("açık unutulmuş olabilir", Hatirlatici.Ogle, Hatirlatici.Bak(d, S(12, 22, 12, 0)));
            // hafta sonu, izin
            Esit("cumartesi yok", null, Hatirlatici.Bak(new Defter(), S(12, 26, 9)));
            Esit("izinli yok", null, Hatirlatici.Bak(Kur("12-22:i"), S(12, 22, 9)));
            // bilgisayar geç açıldıysa sabah hatırlatması yine gelir, öğleye yakınsa gelmez
            Esit("geç açılış", Hatirlatici.Sabah, Hatirlatici.Bak(new Defter(), S(12, 22, 10, 12)));
            Esit("öğleye yakın", null, Hatirlatici.Bak(new Defter(), S(12, 22, 11, 50)));
            // ertesi gün sıfırlanır
            d = new Defter(); Hatirlatici.Bak(d, S(12, 21, 8)); 
            Esit("ertesi gün", Hatirlatici.Sabah, Hatirlatici.Bak(d, S(12, 22, 8)));
        }

        static void Dosya()
        {
            Defter d = Kur("12-14:180 12-15:61 12-16:i");
            d.Al(G(12, 14)).Ogrendim = "pens = kapama | önce kol";
            d.Al(G(12, 15)).Nereden = "yaka\r\nsonra kol";
            d.Model = "ELBİSE-24"; d.ModelSaniye = 777; d.Cumartesi = true; d.HedefDk = 210;
            d.IsBasi = new TimeSpan(8, 30, 0); d.Ogle = new TimeSpan(12, 30, 0); d.Calisiyor = true; d.Nabiz = S(12, 15, 9, 1, 2); d.Konum = "10,20";
            d.Bitenler.Add(new BitenModel { Ad = "KAH|TIA", Tarih = G(12, 14), Saniye = 5 });
            Hatirlatici.Bak(d, S(12, 14, 9));
            string s = d.Yaz(); Defter e = Defter.Oku(s);
            Esit("aynı yazı", s, e.Yaz());
            Esit("öğrendim", "pens = kapama | önce kol", e.Al(G(12, 14)).Ogrendim);
            Esit("satır sonu düzleşti", "yaka  sonra kol", e.Al(G(12, 15)).Nereden);
            Bak("izin", e.Al(G(12, 16)).Izinli);
            Bak("ayarlar", e.HedefDk == 210 && e.Cumartesi && e.IsBasi.Minutes == 30 && e.Ogle.Hours == 12 && e.Calisiyor && e.Nabiz == d.Nabiz && e.Konum == "10,20");
            Bak("biten", e.Bitenler.Count == 1 && e.Bitenler[0].Ad == "KAH|TIA");
            Bak("tam", Defter.Tam(s) && !Defter.Tam(s.Substring(0, s.Length - 12)));
            // bozuk satırlar çökertmez
            Defter.Oku("gun=xx|1|2|3\ngun=2026-12-01\nhedefdk=abc\nbiten=1\n=\nogrendim=2026\nhatirlatma=1|2\nnabiz=?\n");
            Esit("bozuk hedef", 180, Defter.Oku("hedefdk=5").HedefDk);
        }
    }
}
