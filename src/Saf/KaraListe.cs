using System;
using System.Collections.Generic;

namespace Modelist
{
    /// <summary>Kesinlikle girilmeyecek bir site.</summary>
    internal sealed class KaraSite
    {
        public string Site;         // alan adı
        public DateTime Eklendi;
        public DateTime Cikis;      // çıkarmanın istendiği gün; boşsa duruyor
    }

    internal enum KaraSonuc { Eklendi, Zaten, Gecersiz, IsSitesi }

    /// <summary>
    /// Kara liste. Oyunlar hep listededir; buraya kullanıcının ekledikleri yazılır. Listeye girince ilk geri sayım pencereyi
    /// indirir, aynı gün ikincisi programı kapatır. Eklenen site o gün hemen çıkarılabilir (yanlış yazılmış olabilir);
    /// sonraki günlerde çıkarma ertesi gün geçerli olur, o an vazgeçmek kaçış yolu olmasın.
    /// </summary>
    internal static class KaraListe
    {
        public static bool Var(Defter d, string alan)
        {
            if (string.IsNullOrEmpty(alan)) return false;
            foreach (KaraSite k in d.Kara) if (alan == k.Site || alan.EndsWith("." + k.Site, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <param name="yazi">Yapıştırılan link ya da alan adı</param>
        /// <param name="site">Linkten çıkan alan adı</param>
        public static KaraSonuc Ekle(Defter d, string yazi, DateTime bugun, out string site)
        {
            site = Taniyici.SiteAdi(yazi);
            if (site.Length == 0 || site == "pdf") return KaraSonuc.Gecersiz;
            string alan = site;
            KaraSite eski = d.Kara.Find(x => x.Site == alan);
            if (eski != null && eski.Cikis != default(DateTime)) { eski.Cikis = default(DateTime); return KaraSonuc.Eklendi; }      // çıkarmaktan vazgeçti
            Yer y = Taniyici.Bul("chrome", "", "", "", site, null);
            if (eski != null || Var(d, site) || y.Tur == Tur.Oyun) return KaraSonuc.Zaten;
            if (y.Tur == Tur.Is && y.Ad != "Spotify") return KaraSonuc.IsSitesi;
            d.Kara.Add(new KaraSite { Site = site, Eklendi = bugun });
            return KaraSonuc.Eklendi;
        }

        public static void Cikar(Defter d, KaraSite k, DateTime bugun)
        {
            if (k.Eklendi == bugun) d.Kara.Remove(k);
            else k.Cikis = bugun;
        }

        /// <summary>Dün ya da daha önce çıkarılması istenenler artık çıkar. Bir şey değiştiyse true.</summary>
        public static bool GunAc(Defter d, DateTime bugun)
        {
            return d.Kara.RemoveAll(k => k.Cikis != default(DateTime) && k.Cikis < bugun) > 0;
        }
    }
}
