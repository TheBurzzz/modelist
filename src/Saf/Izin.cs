using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Modelist
{
    /// <summary>Bir günün izin işareti ve ne zaman konduğu.</summary>
    internal struct IzinKaydi
    {
        public const int Yok = 0, Izinli = 1, KayitSilindi = 2;
        /// <summary>Yok, Izinli ya da KayitSilindi (izinli; o gün yazılanlar onun değilmiş, silindi).</summary>
        public int Durum;
        public DateTime An;

        const string Bicim = "yyyy'-'MM'-'dd'T'HH':'mm':'ss";

        public string Yaz(DateTime gun)
        {
            return gun.ToString("yyyy'-'MM'-'dd", Defter.Inv) + "|" + Durum.ToString(Defter.Inv) + "|" + An.ToString(Bicim, Defter.Inv);
        }

        /// <summary>"2026-12-31|1|2026-12-25T10:48:00"; okunamazsa null.</summary>
        public static KeyValuePair<DateTime, IzinKaydi>? Oku(string s)
        {
            string[] p = s.Split('|');
            DateTime gun, an;
            if (p.Length != 3 || p[1].Length != 1 || p[1][0] < '0' || p[1][0] > '2') return null;
            if (!DateTime.TryParseExact(p[0], "yyyy'-'MM'-'dd", Defter.Inv, DateTimeStyles.None, out gun)) return null;
            if (!DateTime.TryParseExact(p[2], Bicim, Defter.Inv, DateTimeStyles.None, out an)) return null;
            return new KeyValuePair<DateTime, IzinKaydi>(gun, new IzinKaydi { Durum = p[1][0] - '0', An = an });
        }
    }

    /// <summary>
    /// İzinli gün: hasta, izinde ya da tatilde, bilgisayarın başındaki o değil. O gün hiçbir şey sayılmaz, uyarı çıkmaz,
    /// zincir bozulmaz. Bilgisayardaki ya da telefondaki takvimden, önceden de işaretlenir; ikisinden en son yapılan geçerlidir.
    /// </summary>
    internal static class Izin
    {
        const int EnCok = 60;       // art arda en çok bu kadar gün

        public static bool Var(Defter d, DateTime gun)
        {
            Gun k = d.Al(gun);
            return k != null && k.Izinli;
        }

        /// <summary>Takvimde bu gün izinli işaretlenebilir mi: iş günü, halkası kapanmamış, kayıtların başlamasından önce değil.</summary>
        public static bool Olur(Defter d, DateTime gun, DateTime bugun)
        {
            return Zincir.IsGunu(d, gun) && !Zincir.Halka(d, gun) && gun >= (Zincir.Ilk(d) ?? bugun);
        }

        /// <summary>Bu günden başlayan iznin iş günleri; aradaki hafta sonu ve resmî tatil sayılmaz.</summary>
        static List<DateTime> Gunler(Defter d, DateTime gun)
        {
            var l = new List<DateTime>();
            for (DateTime g = gun; l.Count < EnCok && (Var(d, g) || !Zincir.IsGunu(d, g)); g = g.AddDays(1)) if (Var(d, g)) l.Add(g);
            return l;
        }

        /// <summary>Bu günden başlayarak kaç iş günü izinli.</summary>
        public static int Say(Defter d, DateTime gun) { return Gunler(d, gun).Count; }

        /// <summary>İznin bittiği ilk iş günü.</summary>
        public static DateTime Donus(Defter d, DateTime gun)
        {
            DateTime g = gun.AddDays(1);
            while (Var(d, g) || !Zincir.IsGunu(d, g)) g = g.AddDays(1);
            return g;
        }

        /// <summary>İzni bir iş günü uzatmak ya da kısaltmak için değişecek gün; değişemiyorsa null (en az bir gün kalır, çizilmiş güne uzamaz).</summary>
        public static DateTime? Uc(Defter d, DateTime gun, bool uzat)
        {
            List<DateTime> l = Gunler(d, gun);
            if (!uzat) return l.Count < 2 ? (DateTime?)null : l[l.Count - 1];
            if (l.Count == 0 || l.Count >= EnCok) return null;
            DateTime g = Donus(d, l[l.Count - 1]);
            return d.Saniye(g) > 0 ? (DateTime?)null : g;
        }

        /// <summary>Şimdi yapılan değişikliğin anı. Saatler tutmasa da görülen son değişiklikten sonradır.</summary>
        public static DateTime An(Defter d, DateTime gun, DateTime simdi)
        {
            IzinKaydi k;
            var an = new DateTime(simdi.Year, simdi.Month, simdi.Day, simdi.Hour, simdi.Minute, simdi.Second);
            return d.Izinler.TryGetValue(gun, out k) && k.An >= an ? k.An.AddSeconds(1) : an;
        }

        /// <summary>Defterdekinden sonra yapılmış bir değişiklik mi.</summary>
        public static bool Yeni(Defter d, DateTime gun, IzinKaydi k)
        {
            IzinKaydi eski;
            return !d.Izinler.TryGetValue(gun, out eski) || eski.An < k.An;
        }

        public enum Sonuc { Degismedi, Degisti, KayitSilindi }

        /// <summary>
        /// İşareti koyar ya da kaldırır; elindeki daha yeniyse dokunmaz. O gün işaretten sonra yazılanlar ve birkaç dakikalık
        /// dokunmalar onun değildir, silinir (telefonun haberi bilgisayara geç ulaşmış olabilir). Daha uzunu, erken çıktığı gün
        /// olabilir diye durur; istenirse takvimden silinir.
        /// </summary>
        public static Sonuc Uygula(Defter d, GozDefteri g, DateTime gun, IzinKaydi yeni)
        {
            if (!Yeni(d, gun, yeni)) return Sonuc.Degismedi;
            bool sil = yeni.Durum == IzinKaydi.KayitSilindi || (yeni.Durum == IzinKaydi.Izinli && Yabanci(d, g, gun, yeni.An));
            if (sil)
            {
                yeni.Durum = IzinKaydi.KayitSilindi;
                g.GunuSil(gun);
            }
            d.IzinYaz(gun, yeni);
            return sil ? Sonuc.KayitSilindi : Sonuc.Degisti;
        }

        static int GozSn(GozDefteri g, DateTime gun)
        {
            GozGunu z = g.Al(gun);
            return z == null ? 0 : z.Yerler.Sum(y => y.Saniye);
        }

        static bool Kisa(Defter d, GozDefteri g, DateTime gun) { return d.Saniye(gun) < 60 && GozSn(g, gun) < 600; }

        /// <summary>O gün yazılanlar kesinlikle onun değil. Hiç kayıt yoksa false.</summary>
        static bool Yabanci(Defter d, GozDefteri g, DateTime gun, DateTime an)
        {
            Gun k = d.Al(gun);
            DateTime? ilk = g.IlkGorulen(gun);
            if (k != null && k.Gelis > 0 && (ilk == null || gun.AddMinutes(k.Gelis) < ilk.Value)) ilk = gun.AddMinutes(k.Gelis);
            if (ilk == null) return false;
            return ilk.Value >= an || Kisa(d, g, gun);
        }

        /// <summary>İzinli ama o gün için silinmemiş uzunca bir kayıt duruyor: onun mu, başkasının mı bilinmez.</summary>
        public static bool KayitVar(Defter d, GozDefteri g, DateTime gun) { return Var(d, gun) && !Kisa(d, g, gun); }

        /// <summary>Telefona gidecek satırlar: yeni konan ya da kaldırılan işaretler ve bugünden sonrası. Eskileri telefon zaten biliyor.</summary>
        public static IEnumerable<string> Gidecek(Defter d, DateTime an)
        {
            return d.Izinler.Where(x => x.Key >= an.Date || x.Value.An >= an.AddDays(-45)).Select(x => x.Value.Yaz(x.Key));
        }
    }
}
