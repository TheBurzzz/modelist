using System;
using System.Drawing;
using System.Windows.Forms;

namespace Modelist
{
    /// <summary>Kara liste: link yapıştırılır, site eklenir. Oyunların adı tek tek yazmaz, hep listede oldukları söylenir.</summary>
    internal sealed class KaraSayfa : Sayfa
    {
        const float Ust = 156, Sat = 36, Gorunen = 6 * Sat;

        float kaydir;
        string soz = "";
        bool uyari;

        public KaraSayfa(Pencere p) : base(p) { }

        public override void Acildi() { soz = ""; kaydir = 0; }

        float EnCok { get { return Math.Max(0, (D.Kara.Count + 1) * Sat - Gorunen); } }

        public override void Tekerlek(int delta)
        {
            kaydir = Math.Max(0, Math.Min(EnCok, kaydir - delta / 120f * Sat));
            P.Invalidate();
        }

        public override void Ciz(Tuval t)
        {
            t.Paragraf("Buradaki sitelere ilk girişte " + (P.Ek.Bagli ? "sekme kapanır" : "pencere iner") + ". Aynı gün yine girersen Chrome bütün sekmeleriyle kapanır.", 12.5f, Kalinlik.Duz, Renk.Soluk, 18, 48, 284, 38);

            const float ky = 94;
            bool yaziliyor = P.Yazilan == "kara", uz = t.Uzerinde("kara");
            t.Kutu(16, ky, 288, 32, 8, Renk.Kart);
            t.Cerceve(16, ky, 288, 32, 8, yaziliyor ? Renk.Vurgu : uz ? Renk.Orta : Renk.Kenar, yaziliyor ? 1.4f : 1f);
            if (!yaziliyor)
            {
                t.Yaz("Sitenin linkini yapıştır", 13f, Kalinlik.Duz, Renk.Soluk, 27, ky, 266, 32);
                t.Alan("kara", 16, ky, 288, 32, delegate
                {
                    soz = "";
                    P.Yazdir("kara", 27, ky, 266, 32, "", "ör. site.com", 2000, HorizontalAlignment.Left, Renk.Kart, Ekle, null);
                });
            }
            string alt = soz.Length > 0 ? soz : yaziliyor ? "Yapıştırıp Enter'a bas." : "";
            t.Yaz(alt, 12f, soz.Length > 0 ? Kalinlik.Yari : Kalinlik.Duz, soz.Length == 0 ? Renk.Soluk : uyari ? Renk.Uyari : Renk.Vurgu, 18, ky + 35, 284, 20);

            kaydir = Math.Min(kaydir, EnCok);
            int n = D.Kara.Count + 1;
            float boy = Math.Min(n * Sat, Gorunen);
            t.Kutu(16, Ust, 288, boy, 11, Renk.Kart);
            t.Kirp(16, Ust, 288, boy);
            for (int i = 0; i < n; i++)
            {
                float y = Ust + i * Sat - kaydir;
                if (y + Sat <= Ust || y >= Ust + boy) continue;
                if (i > 0) t.Cizgi(Renk.Kenar, 1f, 30, y, 290, y);
                if (i == 0)
                {
                    t.Yaz("Oyun siteleri", 13.5f, Kalinlik.Duz, Renk.Murekkep, 30, y, 150, Sat);
                    t.Yaz("hep listede", 12f, Kalinlik.Duz, Renk.Soluk, 180, y, 110, Sat, Hiza.Sag);
                    continue;
                }
                KaraSite k = D.Kara[i - 1];
                bool cikiyor = k.Cikis != default(DateTime);
                t.Yaz(k.Site, 13.5f, Kalinlik.Duz, cikiyor ? Renk.Soluk : Renk.Murekkep, 30, y, cikiyor ? 122 : 206, Sat);
                if (cikiyor)
                {
                    float w = t.Bag("kara" + i, "Vazgeç", 12f, Renk.Vurgu, 290, y + 9, Hiza.Sag, delegate { k.Cikis = default(DateTime); P.Degisti(); });
                    t.Yaz("yarın çıkıyor", 12f, Kalinlik.Duz, Renk.Soluk, 290 - w - 100, y, 92, Sat, Hiza.Sag);
                }
                else t.Bag("kara" + i, "Çıkar", 12f, Renk.Soluk, 290, y + 9, Hiza.Sag, delegate { Cikar(k); });
            }
            t.KirpmaBitti();
            t.Cerceve(16, Ust, 288, boy, 11, Renk.Kenar);
            if (n > 1) t.Paragraf("Eklediğin gün hemen çıkarabilirsin. Sonra çıkarırsan ertesi gün serbest kalır.", 12f, Kalinlik.Duz, Renk.Soluk, 18, Ust + boy + 10, 284, 36);
        }

        void Ekle(string yazi)
        {
            string site;
            KaraSonuc s = KaraListe.Ekle(D, yazi, Saat.Bugun, out site);
            uyari = s != KaraSonuc.Eklendi;
            soz = s == KaraSonuc.Eklendi ? site + " eklendi." : s == KaraSonuc.Zaten ? site + " zaten listede." : s == KaraSonuc.IsSitesi ? site + " işte lazım, eklemedim." : "Bu bir site linki değil.";
            if (s == KaraSonuc.Eklendi) { kaydir = float.MaxValue; P.Degisti(); }
        }

        void Cikar(KaraSite k)
        {
            KaraListe.Cikar(D, k, Saat.Bugun);
            soz = "";
            P.Degisti();
        }
    }
}
