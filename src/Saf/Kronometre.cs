using System;
using System.Collections.Generic;

namespace Modelist
{
    /// <summary>
    /// Başlat / Bitir. Süre her saniye günün kaydına işlenir; böylece elektrik kesilse bile çizilen süre kaybolmaz.
    /// Göz açıkken yalnız kalıpta geçen saniyeler sayılır; başka yere geçince süre durur, dönünce sürer.
    /// Bilgisayar uyursa geçen süre sayılmaz. 10 dakikadan uzun süre klavye ve fareye dokunulmazsa o ara da sayılmaz.
    /// Kalıba yarım saat dönülmezse ya da yarım saat dokunulmazsa kronometre kendiliğinden durur.
    /// </summary>
    internal sealed class Kronometre
    {
        public static readonly TimeSpan AraSiniri = TimeSpan.FromMinutes(10);
        public static readonly TimeSpan DurmaSiniri = TimeSpan.FromMinutes(30);
        static readonly TimeSpan UykuSiniri = TimeSpan.FromSeconds(90);

        readonly Defter d;
        DateTime basladi, sonSayilan;
        struct Sayilan { public DateTime Zaman; public int Saniye; }
        readonly List<Sayilan> son = new List<Sayilan>();   // son dakikalarda sayılanlar (geri almak için)

        /// <summary>Kronometre açık ama başında kimse yok.</summary>
        public bool Arada { get; private set; }

        /// <summary>Son aradan dönünce sayılmayan süre (sn). Bilgi vermek için.</summary>
        public int SayilmayanAra { get; private set; }
        DateTime araBasi;

        /// <summary>Ara uzadığı için kendiliğinden durduysa, bırakılan saat.</summary>
        public DateTime? KendiDurdu { get; private set; }

        public Kronometre(Defter defter) { d = defter; }

        /// <summary>"Say": sayılmayan arayı güne ekler (kâğıt başında çalışılmışsa).</summary>
        public void ArayiSay(DateTime simdi)
        {
            if (SayilmayanAra <= 0) return;
            Ekle(simdi, SayilmayanAra);
            SayilmayanAra = 0;
        }

        /// <param name="alacak">Göz kendiliğinden başlattıysa, fark edene kadar kalıpta geçen saniyeler</param>
        public void Baslat(DateTime simdi, int alacak = 0)
        {
            if (d.Calisiyor) return;
            d.Calisiyor = true;
            d.Nabiz = basladi = sonSayilan = simdi;
            Arada = false;
            SayilmayanAra = 0;
            KendiDurdu = null;
            son.Clear();
            d.AlYadaAc(simdi).Hedef = d.HedefSn;
            if (alacak > 0) Ekle(simdi, alacak);
        }

        public void Bitir(DateTime simdi, TimeSpan bosta, bool sayilir = true)
        {
            if (!d.Calisiyor) return;
            Tik(simdi, bosta, sayilir);
            d.Calisiyor = false;
            Arada = false;
        }

        /// <summary>Program açılırken: az önce (güncelleme, yeniden başlatma) kapanmışsa kronometre sürer, eskiyse durur.</summary>
        public void Devral(DateTime simdi)
        {
            if (!d.Calisiyor) return;
            TimeSpan f = simdi - d.Nabiz;
            if (f < TimeSpan.Zero || f > TimeSpan.FromMinutes(3) || simdi.Date != d.Nabiz.Date) { d.Calisiyor = false; return; }
            d.Nabiz = basladi = sonSayilan = simdi;
        }

        /// <summary>Geçen süreyi işler. Görünen bir şey değiştiyse true döner.</summary>
        /// <param name="sayilir">Bu saniyeler kalıptan mı (göz kapalıysa hep true)</param>
        public bool Tik(DateTime simdi, TimeSpan bosta, bool sayilir = true)
        {
            if (!d.Calisiyor) return false;
            if (simdi.Date != d.Nabiz.Date)
            {
                // Gece yarısı: açık unutulmuş, günü kapat.
                d.Calisiyor = false;
                Arada = false;
                return true;
            }
            TimeSpan fark = simdi - d.Nabiz;
            if (Arada ? simdi - araBasi >= DurmaSiniri : fark >= DurmaSiniri)
            {
                KendiDurdu = Arada ? araBasi : d.Nabiz;
                d.Calisiyor = false;
                Arada = false;
                return true;
            }
            if (fark < TimeSpan.Zero || fark > UykuSiniri)
            {
                d.Nabiz = simdi;
                return false;
            }

            if (bosta >= AraSiniri)
            {
                bool yeni = !Arada;
                if (yeni)
                {
                    // Başından kalktığı andan beri sayılanı geri al.
                    DateTime sonDokunma = simdi - bosta;
                    araBasi = sonDokunma > basladi ? sonDokunma : basladi;
                    int geri = 0;
                    for (int i = son.Count - 1; i >= 0 && son[i].Zaman > araBasi; i--) { geri += son[i].Saniye; son.RemoveAt(i); }
                    if (geri > 0) Ekle(simdi, -geri);
                    Arada = true;
                }
                d.Nabiz = simdi;
                return yeni;
            }
            if (Arada)
            {
                Arada = false;
                // Ara kalıbın başında verildiyse sorulur ("Say"); başka yerdeyken verilen ara zaten sayılmıyordu.
                SayilmayanAra = sayilir ? (int)(simdi - araBasi).TotalSeconds : 0;
                sonSayilan = simdi;
                d.Nabiz = simdi;
                return true;
            }

            int sn = (int)fark.TotalSeconds;
            if (sn <= 0) return false;
            d.Nabiz = d.Nabiz.AddSeconds(sn);
            if (!sayilir)
            {
                if (simdi - sonSayilan < DurmaSiniri) return false;
                KendiDurdu = sonSayilan;
                d.Calisiyor = false;
                return true;
            }
            sonSayilan = simdi;
            Ekle(simdi, sn);
            son.Add(new Sayilan { Zaman = d.Nabiz, Saniye = sn });
            if (son.Count > 1500) son.RemoveRange(0, 500);
            return true;
        }

        void Ekle(DateTime simdi, int sn)
        {
            Gun g = d.AlYadaAc(simdi);
            g.Hedef = d.HedefSn;
            g.Saniye = Math.Max(0, g.Saniye + sn);
            if (d.Model.Length > 0) d.ModelSaniye = Math.Max(0, d.ModelSaniye + sn);
        }

        public void GunuSifirla(DateTime simdi)
        {
            d.Calisiyor = false;
            Arada = false;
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
