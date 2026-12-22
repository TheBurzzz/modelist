using System;

namespace Modelist
{
    /// <summary>Günde en çok dört sessiz hatırlatma. Yalnız çizilmesi gereken günlerde.</summary>
    internal static class Hatirlatici
    {
        public const string Sabah = "sabah";     // iş başı, henüz başlanmadı
        public const string Hala = "hala";       // yarım saat sonra hâlâ başlanmadı
        public const string Ogle = "ogle";       // öğle arası: kronometre açık ya da halka yarım
        public const string Ikindi = "ikindi";   // bugün de kapanmazsa zincir kırılacak

        /// <summary>Şimdi gösterilecek hatırlatmanın kodu, yoksa null. Dönen hatırlatma gösterildi sayılır.</summary>
        public static string Bak(Defter d, DateTime simdi)
        {
            DateTime bugun = simdi.Date;
            TimeSpan t = simdi.TimeOfDay;
            if (d.HatirlatmaGunu != bugun)
            {
                d.HatirlatmaGunu = bugun;
                d.Hatirlatilan.Clear();
            }
            if (!Zincir.Zorunlu(d, bugun)) return null;

            bool kapandi = Zincir.Halka(d, bugun);
            bool hic = !d.Calisiyor && d.Saniye(bugun) == 0;
            TimeSpan sabahSonu = d.Ogle - TimeSpan.FromMinutes(15);

            if (hic && t >= d.IsBasi && t < sabahSonu)
            {
                TimeSpan ilk;
                if (!d.Hatirlatilan.TryGetValue(Sabah, out ilk)) return Isaretle(d, Sabah, t);
                if (t >= ilk + TimeSpan.FromMinutes(30) && !d.Hatirlatilan.ContainsKey(Hala)) return Isaretle(d, Hala, t);
            }
            if (t >= d.Ogle && t < d.Ogle + TimeSpan.FromMinutes(45) && (d.Calisiyor || !kapandi) && !d.Hatirlatilan.ContainsKey(Ogle))
                return Isaretle(d, Ogle, t);
            if (t >= new TimeSpan(15, 0, 0) && t < new TimeSpan(17, 30, 0) && !d.Calisiyor && Zincir.Tehlikede(d, bugun) && !d.Hatirlatilan.ContainsKey(Ikindi))
                return Isaretle(d, Ikindi, t);
            return null;
        }

        static string Isaretle(Defter d, string kod, TimeSpan t)
        {
            d.Hatirlatilan[kod] = t;
            return kod;
        }
    }
}
