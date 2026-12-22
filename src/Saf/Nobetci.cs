using System;

namespace Modelist
{
    internal enum NobetIsi { Yok, GozuAc, KasCat, Indir, Kapat, GozuKapat, IsineDon, Mola }

    /// <summary>
    /// Gözün kararları. Sosyal medyada ve oyunda üç saniyede göz çıkar, onuncu saniyede ekranın ortasına geçip kaşını
    /// çatar, yirminci saniyede pencere simge durumuna iner. Oyun ya da kara listedeki bir siteyse aynı gün ikinci geri
    /// sayımın sonunda program kapatılır. İşe dönülünce göz kapanır. Başka sitelerde önce ne yapıldığına bakılır; iki dakika
    /// gezinilirse sağ altta "İşine dön" denir. Bir saat kesintisiz çizince mola hatırlatır.
    /// </summary>
    internal sealed class Nobetci
    {
        public const int GozSn = 3, KasSn = 10, IndirSn = 20, GezinmeSn = 120, MolaSn = 3600;
        static readonly TimeSpan Erteleme = TimeSpan.FromMinutes(1), GezinmeArasi = TimeSpan.FromMinutes(5);
        const int DonusSn = 3, KisaAyrilisSn = 120, DinlenmeSn = 180, IndirildiSn = 8;

        int oyalanmaSn, donusSn;
        int kesintisizSn, ayrilisSn;
        int gezinmeSn, gezinmeDisiSn;
        int gozSn = GozSn;      // indirilen pencere geri açılınca orada kalmış sekmeyi kapatacak kadar bekler
        bool molaSoylendi, indirildi;
        bool karaIndi;          // kara listedeki bir yer bugün bir kez indirildi: bundan sonrası kapatılır
        DateTime sessiz = DateTime.MinValue, gezinmeSessiz = DateTime.MinValue;

        /// <summary>Göz açık mı.</summary>
        public bool Acik { get; private set; }
        /// <summary>On saniyedir hâlâ orada.</summary>
        public bool KasCatik { get; private set; }
        /// <summary>Bu geri sayımın sonunda pencere inmeyecek, program kapanacak.</summary>
        public bool Kapatacak { get; private set; }
        /// <summary>Bu gidişte oyalanılan süre (sn).</summary>
        public int BuGidis { get { return oyalanmaSn; } }
        /// <summary>İnternette gezinilen süre (sn); bir dakika başka işe dönülünce sıfırlanır.</summary>
        public int Gezinme { get { return gezinmeSn; } }

        /// <param name="yer">Öndeki yer; bilgisayar başında kimse yoksa null</param>
        /// <param name="uyarabilir">İş günü ve mesai içinde (öğle arası değil)</param>
        /// <param name="bostaSn">Klavye ve fareye ne kadardır dokunulmadı</param>
        public NobetIsi Bak(DateTime simdi, int sn, Yer yer, bool uyarabilir, int bostaSn = 0)
        {
            bool kalip = yer != null && yer.Tur == Tur.Kalip, oyalanma = yer != null && Tur.Oyalandi(yer.Tur);

            // Kesintisiz çizim: iki dakikaya kadar başka işe bakmak bozmaz; oyalanmak ya da üç dakika dinlenmek bozar.
            if (kalip && bostaSn < DinlenmeSn) { kesintisizSn += sn; ayrilisSn = 0; }
            else
            {
                ayrilisSn += sn;
                if (oyalanma || bostaSn >= DinlenmeSn || ayrilisSn > KisaAyrilisSn) { kesintisizSn = 0; molaSoylendi = false; }
            }

            // Gezinme: Chrome'u açmak, Google'da aramak sayılmaz; başka sitelerde geçen süre birikir.
            bool gezinme = yer != null && Tur.Gezildi(yer.Tur);
            if (!uyarabilir) gezinmeSn = 0;
            else if (gezinme) { gezinmeSn += sn; gezinmeDisiSn = 0; }
            else if ((gezinmeDisiSn += sn) >= 60) { gezinmeSn = 0; gezinmeSessiz = DateTime.MinValue; }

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
                bool kara = yer.Tur == Tur.Oyun;
                Kapatacak = kara && karaIndi;
                // Göz elle kapatılmış olsa da süre dolunca site iner; kara listedeyse ikincide kapanır.
                if (!indirildi && oyalanmaSn >= IndirSn)
                {
                    indirildi = true;
                    if (Kapatacak) return NobetIsi.Kapat;
                    if (kara) karaIndi = true;
                    return NobetIsi.Indir;
                }
                if (!Acik && simdi >= sessiz && oyalanmaSn >= (kara ? GozSn : gozSn))
                {
                    Acik = true;
                    gozSn = GozSn;
                    KasCatik = false;
                    return NobetIsi.GozuAc;
                }
                if (Acik && !KasCatik && oyalanmaSn >= KasSn) { KasCatik = true; return NobetIsi.KasCat; }
                return NobetIsi.Yok;
            }

            donusSn += sn;
            if (donusSn >= DonusSn)
            {
                if (oyalanmaSn > 0) gozSn = GozSn;
                oyalanmaSn = 0;
                KasCatik = indirildi = false;
                sessiz = DateTime.MinValue;     // gidip geldiyse göz yine hemen çıkar
                if (Acik) { Acik = false; return NobetIsi.GozuKapat; }
            }

            if (gezinme && uyarabilir && gezinmeSn >= GezinmeSn && simdi >= gezinmeSessiz) { gezinmeSessiz = simdi + GezinmeArasi; return NobetIsi.IsineDon; }
            if (kalip && uyarabilir && !molaSoylendi && kesintisizSn >= MolaSn) { molaSoylendi = true; return NobetIsi.Mola; }
            return NobetIsi.Yok;
        }

        public void YeniGun()
        {
            oyalanmaSn = donusSn = kesintisizSn = ayrilisSn = 0;
            gozSn = GozSn;
            molaSoylendi = indirildi = KasCatik = karaIndi = Kapatacak = false;
            gezinmeSn = gezinmeDisiSn = 0;
            sessiz = gezinmeSessiz = DateTime.MinValue;
        }

        /// <summary>
        /// Site indirildi ya da "Kalıba dön"e basıldı: göz kapanır. İndirilen pencere Chrome'a basınca aynı sayfayla geri
        /// gelir; bir sonraki seferde göz çıkmadan önce onu kapatmaya yetecek kadar beklenir.
        /// </summary>
        /// <param name="sekmeKapandi">Eklenti sekmeyi kapattı: geri gelecek bir sayfa yok, beklenmez</param>
        public void Dondu(bool sekmeKapandi = false)
        {
            gozSn = sekmeKapandi ? GozSn : IndirildiSn;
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
