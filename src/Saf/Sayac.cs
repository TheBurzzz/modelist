using System;
using System.Collections.Generic;

namespace Modelist
{
    internal enum SayacIsi { Yok, Degisti, AradanDondu }

    /// <summary>
    /// Kalıpta geçen süreyi kendiliğinden sayar; başlatma ve durdurma yok. Önde Gerber'in kalıbı varken geçen her saniye
    /// günün kaydına işlenir. On dakika dokunulmazsa o ara baştan geri alınır; dönünce istenirse eklenir.
    /// </summary>
    internal sealed class Sayac
    {
        public static readonly TimeSpan AraSiniri = TimeSpan.FromMinutes(10);
        static readonly TimeSpan EnUzunAra = TimeSpan.FromHours(2);     // daha uzunu kâğıt işi sayılmaz, sorulmaz
        static readonly TimeSpan OglePayi = TimeSpan.FromMinutes(30);

        readonly Defter d;
        struct Sayilan { public DateTime Zaman; public int Saniye; }
        readonly List<Sayilan> son = new List<Sayilan>();       // son dakikalarda sayılanlar (geri almak için)
        DateTime? araBasi;                                      // kalıbın başından kalkılan an

        /// <summary>Aradan dönünce sayılmamış süre (sn): "Say" denirse eklenir.</summary>
        public int SayilmayanAra { get; private set; }

        public Sayac(Defter defter) { d = defter; }

        /// <summary>Geçen saniyeleri işler.</summary>
        /// <param name="kalip">Önde kalıp var</param>
        /// <param name="bosta">Klavye ve fareye ne kadardır dokunulmadı</param>
        public SayacIsi Tik(DateTime simdi, int sn, bool kalip, TimeSpan bosta)
        {
            if (son.Count > 0 && son[son.Count - 1].Zaman.Date != simdi.Date) Unut();
            if (bosta >= AraSiniri)
            {
                if (!kalip || araBasi != null) return SayacIsi.Yok;
                araBasi = simdi - bosta;
                int geri = 0;
                for (int i = son.Count - 1; i >= 0 && son[i].Zaman > araBasi.Value; i--) { geri += son[i].Saniye; son.RemoveAt(i); }
                if (geri > 0) Ekle(simdi, -geri);
                return SayacIsi.Degisti;
            }
            if (araBasi != null)
            {
                DateTime b = araBasi.Value;
                araBasi = null;
                bool ogle = b.TimeOfDay < d.Ogle + OglePayi && simdi.TimeOfDay > d.Ogle;
                if (b.Date == simdi.Date && simdi - b <= EnUzunAra && !ogle)
                {
                    SayilmayanAra = (int)(simdi - b).TotalSeconds;
                    return SayacIsi.AradanDondu;
                }
            }
            if (!kalip || sn <= 0) return SayacIsi.Yok;
            Ekle(simdi, sn);
            son.Add(new Sayilan { Zaman = simdi, Saniye = sn });
            if (son.Count > 1500) son.RemoveRange(0, 500);
            return SayacIsi.Degisti;
        }

        void Ekle(DateTime simdi, int sn)
        {
            Gun g = d.AlYadaAc(simdi);
            g.Hedef = d.HedefSn;
            g.Saniye = Math.Max(0, g.Saniye + sn);
            if (d.Model.Length > 0) d.ModelSaniye = Math.Max(0, d.ModelSaniye + sn);
        }

        /// <summary>"Say": sayılmayan arayı güne ekler (kâğıt başında çalışılmışsa).</summary>
        public void ArayiSay(DateTime simdi)
        {
            if (SayilmayanAra <= 0) return;
            Ekle(simdi, SayilmayanAra);
            SayilmayanAra = 0;
        }

        /// <summary>Yarım kalan ara ve geri alma bilgisi silinir (yeni gün, deneme bitti).</summary>
        public void Unut()
        {
            son.Clear();
            araBasi = null;
            SayilmayanAra = 0;
        }

        public void GunuSifirla(DateTime simdi)
        {
            Unut();
            Gun g = d.Al(simdi);
            if (g == null) return;
            d.ModelSaniye = Math.Max(0, d.ModelSaniye - g.Saniye);
            d.Gunler.Remove(simdi.Date);
        }

        /// <summary>Şu anki modeli bitmiş olarak kaydeder ve döndürür.</summary>
        public BitenModel ModelBitti(DateTime simdi)
        {
            if (d.Model.Length == 0) return null;
            var b = new BitenModel { Ad = d.Model, Tarih = simdi.Date, Saniye = d.ModelSaniye };
            d.Bitenler.Add(b);
            d.Model = "";
            d.ModelSaniye = 0;
            return b;
        }
    }
}
