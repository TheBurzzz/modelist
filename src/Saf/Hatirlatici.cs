using System;
using System.Linq;

namespace Modelist
{
    /// <summary>Gün boyu sessiz uyarılar. Yalnız çizilmesi gereken günlerde; halka kapanınca gün sonuna kadar susar.</summary>
    internal static class Hatirlatici
    {
        public const string Sabah = "sabah";     // işe gelindi, kalıba daha geçilmedi
        public const string Hala = "hala";       // yarım saat sonra hâlâ geçilmedi
        public const string Uzak = "uzak";       // sabah, yarım saattir kalıptan uzakta (günde en çok üç)
        public const string Ogle = "ogle";       // öğle arası, halka yarım
        public const string Devam = "devam";     // öğleden sonra, halka hâlâ yarım
        public const string Ikindi = "ikindi";   // bugün de kapanmazsa zincir kırılacak
        public const string Aksam = "aksam";     // gün sonu: bugün ne öğrendin, yarın nereden

        static TimeSpan Dk(int n) { return TimeSpan.FromMinutes(n); }
        const int EnCokUzak = 3;

        /// <summary>Şimdi gösterilecek uyarının kodu, yoksa null. Dönen uyarı gösterildi sayılır.</summary>
        /// <param name="basinda">Bilgisayarın başında (az önce dokundu); değilken uyarı boşa gitmesin</param>
        /// <param name="uzakSn">Kalıptan sonra bilgisayarda başka yerde geçen süre</param>
        public static string Bak(Defter d, DateTime simdi, bool basinda, int uzakSn)
        {
            DateTime bugun = simdi.Date;
            TimeSpan t = simdi.TimeOfDay;
            if (d.HatirlatmaGunu != bugun)
            {
                d.HatirlatmaGunu = bugun;
                d.Hatirlatilan.Clear();
            }
            Gun g = d.Al(bugun);
            // İş başı: bilgisayara ilk dokunulan an. Bilgisayar açık ama kimse gelmediyse susar.
            if (!basinda || g == null || g.Gelis == 0 || !Zincir.Zorunlu(d, bugun)) return null;
            if (t >= d.IsSonu - Dk(15) && t < d.IsSonu + Dk(60)) return Bir(d, Aksam, t);
            if (Zincir.Halka(d, bugun)) return null;

            if (t < d.Ogle - Dk(15))
            {
                if (g.Saniye == 0)
                {
                    TimeSpan ilk;
                    if (!d.Hatirlatilan.TryGetValue(Sabah, out ilk)) return Bir(d, Sabah, t);
                    if (!d.Hatirlatilan.ContainsKey(Hala)) return t >= ilk + Dk(30) ? Bir(d, Hala, t) : null;
                }
                if (uzakSn < 30 * 60) return null;
                int n = d.Hatirlatilan.Keys.Count(k => k.StartsWith(Uzak, StringComparison.Ordinal));
                if (n >= EnCokUzak || (d.Hatirlatilan.Count > 0 && t < d.Hatirlatilan.Values.Max() + Dk(45))) return null;
                Bir(d, Uzak + (n + 1), t);
                return Uzak;
            }
            if (t >= d.Ogle && t < d.Ogle + Dk(45)) return Bir(d, Ogle, t);
            if (t >= d.Ogle + Dk(90) && t < Dk(15 * 60) && uzakSn >= 20 * 60) return Bir(d, Devam, t);
            if (t >= Dk(15 * 60) && t < Dk(17 * 60 + 30) && uzakSn >= 5 * 60 && Zincir.Tehlikede(d, bugun)) return Bir(d, Ikindi, t);
            return null;
        }

        static string Bir(Defter d, string kod, TimeSpan t)
        {
            if (d.Hatirlatilan.ContainsKey(kod)) return null;
            d.Hatirlatilan[kod] = t;
            return kod;
        }
    }
}
