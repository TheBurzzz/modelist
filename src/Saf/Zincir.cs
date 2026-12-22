using System;
using System.Linq;

namespace Modelist
{
    /// <summary>
    /// Zincir kuralı: hedefi dolduran her gün bir halkadır. Bir iş günü açık kalırsa zincir kopmaz, ertesi iş günü
    /// kapatınca onarılır. İki iş günü üst üste açık kalırsa kırılır. Hafta sonu, resmî tatil, izinli gün ve işe gelinmeyen gün sayılmaz;
    /// o günlerde de hedef dolarsa halka eklenir.
    /// </summary>
    internal static class Zincir
    {
        public static bool ResmiTatil(DateTime g)
        {
            switch (g.Month * 100 + g.Day)
            {
                case 101: case 423: case 501: case 519: case 715: case 830: case 1029: return true;
                default: return false;
            }
        }

        /// <summary>O gün çizmek gerekiyor mu.</summary>
        public static bool Zorunlu(Defter d, DateTime g)
        {
            if (g.DayOfWeek == DayOfWeek.Sunday) return false;
            if (g.DayOfWeek == DayOfWeek.Saturday && !d.Cumartesi) return false;
            if (ResmiTatil(g)) return false;
            Gun k = d.Al(g);
            if (k != null && k.Izinli) return false;
            // Bilgisayara hiç dokunulmayan geçmiş gün: işte değildi.
            if (d.GelisBasi != default(DateTime) && g >= d.GelisBasi && g < d.SonGun) return k != null && (k.Gelis > 0 || k.Saniye > 0);
            return true;
        }

        public static bool Halka(Defter d, DateTime g)
        {
            Gun k = d.Al(g);
            return k != null && k.Saniye > 0 && k.Saniye >= (k.Hedef > 0 ? k.Hedef : d.HedefSn);
        }

        /// <summary>İlk çizilen gün. Ondan önceki günler "kaçan" sayılmaz.</summary>
        public static DateTime? Ilk(Defter d)
        {
            foreach (var g in d.Gunler) if (g.Value.Saniye > 0) return g.Key;
            return null;
        }

        /// <summary>Geçmişte kalmış, çizilmesi gereken ama halkası kapanmamış gün.</summary>
        public static bool Kacan(Defter d, DateTime g, DateTime bugun)
        {
            DateTime? ilk = Ilk(d);
            return ilk != null && g >= ilk.Value && g < bugun && Zorunlu(d, g) && !Halka(d, g);
        }

        public static int Say(Defter d, DateTime bugun)
        {
            DateTime? ilk = Ilk(d);
            if (ilk == null) return 0;
            int n = Halka(d, bugun) ? 1 : 0, kacan = 0;
            for (DateTime g = bugun.AddDays(-1); g >= ilk.Value; g = g.AddDays(-1))
            {
                if (Halka(d, g)) { n++; kacan = 0; }
                else if (Zorunlu(d, g) && ++kacan >= 2) break;
            }
            return n;
        }

        public static int EnUzun(Defter d, DateTime bugun)
        {
            DateTime? ilk = Ilk(d);
            if (ilk == null) return 0;
            int en = 0, n = 0, kacan = 0;
            for (DateTime g = ilk.Value; g <= bugun; g = g.AddDays(1))
            {
                if (Halka(d, g)) { n++; kacan = 0; if (n > en) en = n; }
                else if (g < bugun && Zorunlu(d, g) && ++kacan >= 2) n = 0;
            }
            return en;
        }

        /// <summary>Son iş günü açık kaldı: bugün de kapanmazsa zincir kırılır.</summary>
        public static bool Tehlikede(Defter d, DateTime bugun)
        {
            if (Halka(d, bugun) || !Zorunlu(d, bugun) || Say(d, bugun) == 0) return false;
            DateTime? ilk = Ilk(d);
            for (DateTime g = bugun.AddDays(-1); ilk != null && g >= ilk.Value; g = g.AddDays(-1))
            {
                if (Halka(d, g)) return false;
                if (Zorunlu(d, g)) return true;
            }
            return false;
        }

        /// <summary>Zincirin kırıldığı gün: üst üste ikinci kaçan iş günü (öncesinde en az bir halka varsa).</summary>
        public static bool Kirildi(Defter d, DateTime gun, DateTime bugun)
        {
            if (!Kacan(d, gun, bugun)) return false;
            DateTime ilk = Ilk(d).Value;
            int kacan = 1;
            for (DateTime g = gun.AddDays(-1); g >= ilk; g = g.AddDays(-1))
            {
                if (Halka(d, g)) return kacan == 2;
                if (Zorunlu(d, g) && ++kacan > 2) return false;
            }
            return false;
        }

        /// <summary>Kaldığın yer: bugün yazılmışsa o, yoksa çizilen son günün notu. Daha eski günlerin notu gösterilmez.</summary>
        public static string KaldiginYer(Defter d, DateTime bugun)
        {
            Gun b = d.Al(bugun);
            if (b != null && b.Nereden.Length > 0) return b.Nereden;
            Gun son = d.Gunler.Where(x => x.Key < bugun && (x.Value.Saniye > 0 || x.Value.Nereden.Length > 0)).Select(x => x.Value).LastOrDefault();
            return son == null ? "" : son.Nereden;
        }
    }
}
