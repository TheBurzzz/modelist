using System;

namespace Modelist
{
    internal enum NobetIsi { Yok, Baslat, GozuAc, KasCat, Indir, GozuKapat, Mola }

    /// <summary>
    /// Gözün kararları. Kalıba geçilince kronometreyi başlatır. Sosyal medyada ve oyunda üç saniyede göz çıkar, onuncu
    /// saniyede ekranın ortasına geçip kaşını çatar, yirminci saniyede site simge durumuna iner. İşe dönülünce göz kapanır.
    /// Bir saat kesintisiz çizince mola hatırlatır.
    /// </summary>
    internal sealed class Nobetci
    {
        public const int BaslatSn = 30, GozSn = 3, KasSn = 10, IndirSn = 20, MolaSn = 3600;
        static readonly TimeSpan Erteleme = TimeSpan.FromMinutes(1), BitirAcikligi = TimeSpan.FromMinutes(2);
        const int DonusSn = 3, KisaAyrilisSn = 120, DinlenmeSn = 180;

        DateTime? kalipDisi;        // kalıptan çıkılan an
        bool bitirdi;               // Bitir'e elle basıldı: kalıptan bir çıkıp dönene kadar kendiliğinden başlamaz
        int kalipSn, oyalanmaSn, donusSn;
        int kesintisizSn, ayrilisSn;
        bool molaSoylendi, indirildi;
        DateTime sessiz = DateTime.MinValue;

        /// <summary>Göz açık mı.</summary>
        public bool Acik { get; private set; }
        /// <summary>On saniyedir hâlâ orada.</summary>
        public bool KasCatik { get; private set; }
        /// <summary>Bu gidişte oyalanılan süre (sn).</summary>
        public int BuGidis { get { return oyalanmaSn; } }

        /// <summary>Kendiliğinden başlarken kronometreye yazılacak süre: başlamadan önce kalıpta geçen saniyeler.</summary>
        public int Alacak { get { return kalipSn; } }

        /// <param name="yer">Öndeki yer; bilgisayar başında kimse yoksa null</param>
        /// <param name="uyarabilir">İş günü ve mesai içinde (öğle arası değil)</param>
        /// <param name="bostaSn">Klavye ve fareye ne kadardır dokunulmadı</param>
        public NobetIsi Bak(DateTime simdi, int sn, Yer yer, bool calisiyor, bool uyarabilir, int bostaSn = 0)
        {
            bool kalip = yer != null && yer.Tur == Tur.Kalip, oyalanma = yer != null && Tur.Oyalandi(yer.Tur);

            // Kesintisiz çizim: iki dakikaya kadar başka işe bakmak bozmaz; oyalanmak ya da üç dakika dinlenmek bozar.
            if (kalip && bostaSn < DinlenmeSn) { kesintisizSn += sn; ayrilisSn = 0; }
            else
            {
                ayrilisSn += sn;
                if (oyalanma || bostaSn >= DinlenmeSn || ayrilisSn > KisaAyrilisSn) { kesintisizSn = 0; molaSoylendi = false; }
            }

            if (kalip) kalipDisi = null;
            else
            {
                if (kalipDisi == null) kalipDisi = simdi;
                if (bitirdi && simdi - kalipDisi.Value >= BitirAcikligi) bitirdi = false;
                if (simdi - kalipDisi.Value > TimeSpan.FromSeconds(60)) kalipSn = 0;
            }

            if (oyalanma)
            {
                donusSn = 0;
                if (!uyarabilir)
                {
                    // Öğle arası ya da mesai dışı: süre birikmesin, mesai başlayınca önce göz çıksın.
                    oyalanmaSn = 0;
                    KasCatik = indirildi = false;
                    if (!Acik) return NobetIsi.Yok;
                    Acik = false;
                    return NobetIsi.GozuKapat;
                }
                oyalanmaSn += sn;
                // Göz elle kapatılmış olsa da süre dolunca site iner.
                if (!indirildi && oyalanmaSn >= IndirSn) { indirildi = true; return NobetIsi.Indir; }
                if (!Acik && simdi >= sessiz && oyalanmaSn >= GozSn)
                {
                    Acik = true;
                    KasCatik = false;
                    return NobetIsi.GozuAc;
                }
                if (Acik && !KasCatik && oyalanmaSn >= KasSn) { KasCatik = true; return NobetIsi.KasCat; }
                return NobetIsi.Yok;
            }

            donusSn += sn;
            if (donusSn >= DonusSn)
            {
                oyalanmaSn = 0;
                KasCatik = indirildi = false;
                sessiz = DateTime.MinValue;     // gidip geldiyse göz yine hemen çıkar
                if (Acik) { Acik = false; return NobetIsi.GozuKapat; }
            }

            if (kalip && !calisiyor && !bitirdi)
            {
                kalipSn += sn;
                if (kalipSn >= BaslatSn) return NobetIsi.Baslat;
            }
            if (kalip && calisiyor && uyarabilir && !molaSoylendi && kesintisizSn >= MolaSn) { molaSoylendi = true; return NobetIsi.Mola; }
            return NobetIsi.Yok;
        }

        public void Basladi() { kalipSn = 0; bitirdi = false; }
        public void ElleBitti() { kalipSn = 0; bitirdi = true; }

        public void YeniGun()
        {
            kalipSn = oyalanmaSn = donusSn = kesintisizSn = ayrilisSn = 0;
            bitirdi = molaSoylendi = indirildi = KasCatik = false;
            sessiz = DateTime.MinValue;
        }

        /// <summary>Site indirildi ya da "Kalıba dön"e basıldı: göz kapanır, yeniden girerse hemen çıkar.</summary>
        public void Dondu()
        {
            Acik = KasCatik = indirildi = false;
            oyalanmaSn = 0;
            sessiz = DateTime.MinValue;
        }

        /// <summary>Gözü elle kapattı: hâlâ oradaysa bir dakika sonra yeniden çıkar.</summary>
        public void Kapatti(DateTime simdi)
        {
            Acik = KasCatik = false;
            sessiz = simdi + Erteleme;
        }
    }
}
