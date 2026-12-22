using System;
using System.Collections.Generic;

namespace Modelist
{
    /// <summary>
    /// Kalıpta geçen süreyi kendiliğinden sayar. Önde Gerber'in kalıbı varken geçen her saniye günün kaydına işlenir.
    /// İki dakika tıklanmazsa çizim bırakılmış sayılır: o iki dakika geri alınır, tıklanana kadar da sayılmaz.
    /// </summary>
    internal sealed class Sayac
    {
        public static readonly TimeSpan AraSiniri = TimeSpan.FromMinutes(2);

        readonly Defter d;
        struct Sayilan { public DateTime Zaman; public int Saniye; }
        readonly List<Sayilan> son = new List<Sayilan>();       // son dakikalarda sayılanlar (geri almak için)
        bool ara;                                               // masadan kalkıldı

        public Sayac(Defter defter) { d = defter; }

        /// <summary>Geçen saniyeleri işler. Günün süresi değiştiyse true.</summary>
        /// <param name="kalip">Önde kalıp var</param>
        /// <param name="bosta">Ne kadardır tıklanmadı</param>
        public bool Tik(DateTime simdi, int sn, bool kalip, TimeSpan bosta)
        {
            if (son.Count > 0 && son[son.Count - 1].Zaman.Date != simdi.Date) Unut();
            if (bosta >= AraSiniri)
            {
                // Bu arada öne başka bir pencere gelmiş olsa da kalıba yazılan boş süre silinir.
                if (ara) return false;
                ara = true;
                DateTime b = simdi - bosta;
                int geri = 0;
                for (int i = son.Count - 1; i >= 0 && son[i].Zaman > b; i--) { geri += son[i].Saniye; son.RemoveAt(i); }
                if (geri > 0) Ekle(simdi, -geri);
                return geri > 0;
            }
            ara = false;
            if (!kalip || sn <= 0) return false;
            Ekle(simdi, sn);
            son.Add(new Sayilan { Zaman = simdi, Saniye = sn });
            if (son.Count > 1500) son.RemoveRange(0, 500);
            return true;
        }

        void Ekle(DateTime simdi, int sn)
        {
            Gun g = d.AlYadaAc(simdi);
            g.Hedef = d.HedefSn;
            g.Saniye = Math.Max(0, g.Saniye + sn);
        }

        /// <summary>Geri alma bilgisi silinir (yeni gün, deneme bitti).</summary>
        public void Unut()
        {
            son.Clear();
            ara = false;
        }

        public void GunuSifirla(DateTime simdi)
        {
            Unut();
            d.Gunler.Remove(simdi.Date);
        }
    }
}
