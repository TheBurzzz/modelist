using System;
using System.Collections.Generic;

namespace Modelist
{
    /// <summary>
    /// Kendini ayarlayan günlük hedef. Haftada bir, geçen haftaya bakar: günlerin en az beşte dördünde halka kapandıysa
    /// hedef 15 dakika artar, yarısından azında kapandıysa çizilebilen süreye doğru iner, arada aynı kalır.
    /// Elle değiştirilen hedefe uyar, sonraki hafta oradan devam eder.
    /// </summary>
    internal static class HedefPlani
    {
        /// <summary>Dakika. Dikkat isteyen çalışmada iki saatten sonra kazanç azalıyor, dört saatten sonra bitiyor.</summary>
        public const int Baslangic = 120, EnAz = 60, EnCok = 240, Adim = 15;
        /// <summary>Yeni bir alışkanlığın oturması ortalama 66 gün.</summary>
        public const int AliskanlikGunu = 66;

        const int EnAzGun = 3;      // bundan kısa haftaya bakıp karar verilmez

        public struct Hafta { public int Gun, Kapanan; }

        /// <summary>Bir haftanın çizilmesi gereken günleri ve kapanan halkaları (hafta sonu kapanan halka da sayılır).</summary>
        /// <param name="sinir">Bu günden sonrası sayılmaz</param>
        public static Hafta Say(Defter d, DateTime pazartesi, DateTime sinir)
        {
            var h = new Hafta();
            DateTime? ilk = Zincir.Ilk(d);
            for (int i = 0; i < 7; i++)
            {
                DateTime g = pazartesi.AddDays(i);
                if (ilk == null || g < ilk.Value || g > sinir) continue;
                if (Zincir.Zorunlu(d, g)) h.Gun++;
                if (Zincir.Halka(d, g)) h.Kapanan++;
            }
            return h;
        }

        /// <summary>Verilen haftaya göre sonraki haftanın hedefi (dakika).</summary>
        public static int Yeni(Defter d, DateTime pazartesi)
        {
            int hedef = d.HedefDk;
            Hafta h = Say(d, pazartesi, pazartesi.AddDays(6));
            if (h.Gun < EnAzGun) return hedef;
            if (h.Kapanan * 5 >= h.Gun * 4) return hedef >= EnCok ? hedef : Math.Min(EnCok, hedef + Adim);
            if (h.Kapanan * 2 >= h.Gun || hedef <= EnAz) return hedef;

            // Çizebildiği ortanca süreye iner, ama bir haftada en çok yarım saat.
            var l = new List<int>();
            DateTime ilk = Zincir.Ilk(d).Value;
            for (int i = 0; i < 7; i++)
            {
                DateTime g = pazartesi.AddDays(i);
                if (g >= ilk && Zincir.Zorunlu(d, g)) l.Add(d.Saniye(g) / 60);
            }
            l.Sort();
            int orta = l[l.Count / 2] / Adim * Adim;
            return Math.Max(EnAz, Math.Max(hedef - 2 * Adim, Math.Min(hedef - Adim, orta)));
        }

        /// <summary>Hafta değiştiyse hedefi bir kez ayarlar. Defterde bir şey değiştiyse true.</summary>
        public static bool Ayarla(Defter d, DateTime bugun)
        {
            DateTime hafta = Rapor.HaftaBasi(bugun);
            if (d.HedefHaftasi == hafta) return false;
            bool ilk = d.HedefHaftasi == default(DateTime);
            d.HedefHaftasi = hafta;
            if (ilk)
            {
                if (d.HedefHaber.Length > 0) BuguneYaz(d, bugun);
                return true;
            }
            d.HedefOnceki = 0;
            d.HedefHaber = "";
            if (!d.OtoHedef) return true;
            int yeni = Yeni(d, hafta.AddDays(-7));
            if (yeni == d.HedefDk) return true;
            d.HedefOnceki = d.HedefDk;
            d.HedefDk = yeni;
            d.HedefHaber = "hafta";
            BuguneYaz(d, bugun);
            return true;
        }

        /// <summary>Elle seçilen hedef: bugün de ona uyar, geçmiş günler değişmez.</summary>
        public static void Sec(Defter d, int dakika, DateTime bugun)
        {
            d.HedefDk = Math.Max(30, Math.Min(600, dakika));
            d.HedefHaber = "";
            BuguneYaz(d, bugun);
        }

        static void BuguneYaz(Defter d, DateTime bugun)
        {
            Gun g = d.Al(bugun);
            if (g != null) g.Hedef = d.HedefSn;
        }

        /// <summary>Bu hafta hedefin artması için gereken halka: 0 tamam, -1 bu hafta artmaz.</summary>
        public static int Gereken(Defter d, DateTime bugun)
        {
            if (!d.OtoHedef || d.HedefDk >= EnCok) return -1;
            DateTime pzt = Rapor.HaftaBasi(bugun);
            Hafta h = Say(d, pzt, bugun);
            int gun = h.Gun, kalan = Zincir.Zorunlu(d, bugun) && !Zincir.Halka(d, bugun) ? 1 : 0;
            if (Zincir.Ilk(d) == null) return -1;
            for (DateTime g = bugun.AddDays(1); g < pzt.AddDays(7); g = g.AddDays(1)) if (Zincir.Zorunlu(d, g)) { gun++; kalan++; }
            if (gun < EnAzGun) return -1;
            int gerek = (gun * 4 + 4) / 5 - h.Kapanan;
            return gerek <= 0 ? 0 : gerek <= kalan ? gerek : -1;
        }

        /// <summary>Alışkanlığa giden yolda kapanan halka sayısı. Kaçan gün geri götürmez.</summary>
        public static int Aliskanlik(Defter d)
        {
            int n = 0;
            foreach (var g in d.Gunler) if (Zincir.Halka(d, g.Key)) n++;
            return n;
        }
    }
}
