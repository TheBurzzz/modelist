using System;
using System.Drawing;
using System.Windows.Forms;

namespace Modelist
{
    internal sealed class AyarSayfa : Sayfa
    {
        public AyarSayfa(Pencere p) : base(p) { }

        public override void Acildi() { P.GuncellemeSor(); }

        const float Bas = 50, Sat = 36;
        const int Satirlar = 6;

        public override void Ciz(Tuval t)
        {
            t.Kutu(16, Bas, 288, Satirlar * Sat, 11, Renk.Kart);
            t.Cerceve(16, Bas, 288, Satirlar * Sat, 11, Renk.Kenar);
            Satir(t, 0, "Günlük hedef", Sure.Uzun(D.HedefSn), delegate (int yon) { HedefPlani.Sec(D, D.HedefDk + yon * HedefPlani.Adim, Saat.Bugun); });
            Anahtar(t, 1, "otohedef", "Hedefi program ayarlasın", D.OtoHedef, delegate { D.OtoHedef = !D.OtoHedef; },
                "Her hafta başı geçen haftaya bakar: 5 günün 4'ünde halka kapandıysa hedef 15 dk artar, 3'ünde aynı kalır, daha azsa iner. 1 ile 4 saat arasında tutar. Elle değiştirince oradan devam eder.");
            Satir(t, 2, "Öğle arası", D.Ogle.ToString(@"hh\:mm"), delegate (int yon) { D.Ogle = Kaydir(D.Ogle, yon, 11, 15); });
            Satir(t, 3, "İş sonu", D.IsSonu.ToString(@"hh\:mm"), delegate (int yon) { D.IsSonu = Kaydir(D.IsSonu, yon, 15, 22); });
            Anahtar(t, 4, "cumartesi", "Cumartesi çalışıyorum", D.Cumartesi, delegate { D.Cumartesi = !D.Cumartesi; });
            Baglanti(t, 5, "karaliste", "Kara liste", D.Kara.Count == 0 ? "site ekle" : D.Kara.Count + " site", P.KaraAc);

            float y = Bas + Satirlar * Sat + 8;
            // Göz çıkınca gösterilen plan
            bool yaziliyor = P.Yazilan == "soz", uz = t.Uzerinde("soz");
            float ky = y;
            t.Kutu(16, y, 288, 29, 8, Renk.Kart);
            t.Cerceve(16, y, 288, 29, 8, yaziliyor ? Renk.Vurgu : uz ? Renk.Orta : Renk.Kenar, yaziliyor ? 1.4f : 1f);
            if (!yaziliyor)
            {
                bool bos = D.Soz.Length == 0;
                t.Yaz(bos ? "Göz çıkınca sana ne desin?" : "“" + D.Soz + "”", 13f, Kalinlik.Duz, bos ? Renk.Soluk : Renk.Murekkep, 27, y, 266, 29);
                t.Alan("soz", 16, y, 288, 29, delegate
                {
                    P.Yazdir("soz", 27, ky, 266, 29, D.Soz, "ör. Kalıptan çıkarsam hemen dönerim.", 80, HorizontalAlignment.Left, Renk.Kart, delegate (string s) { D.Soz = s; }, null);
                }, "Göz çıkınca gösterilir. “Olursa, yaparım” diye yazılan plan daha çok işe yarıyor.");
            }
            y += 36;
            float w = t.Bag("dene", "Gözü dene", 12.5f, Renk.Vurgu, 18, y, Hiza.Sol, P.DenemeBasla);
            t.Yaz("10 dakika, hiçbiri kaydedilmez", 12f, Kalinlik.Duz, Renk.Soluk, 18 + w + 10, y, 200, 19);
            y += 25;
            t.Paragraf("Gün, bilgisayara ilk dokunduğun an başlar. Göz yalnız öndeki programın ve sitenin adına, süresine bakar. Kayıt bu bilgisayarda kalır.",
                12f, Kalinlik.Duz, Renk.Soluk, 18, y, 284, 50);

            float vw = t.En("Modelist " + Program.Surum, 12.5f, Kalinlik.Yari) + 3, vx = 160 - (vw + 28) / 2;
            if (Resim.Logo != null) t.G.DrawImage(Resim.Logo, t.R(vx, 399, 20, 20));
            t.Yaz("Modelist " + Program.Surum, 12.5f, Kalinlik.Yari, Renk.Murekkep, vx + 28, 399, vw, 20);
            if (P.GuncellemeDurumu.Length > 0) t.Yaz(P.GuncellemeDurumu, 12f, Kalinlik.Duz, Renk.Soluk, 16, 419, 288, 18, Hiza.Orta);
            else if (P.YeniSurum != null) t.Bag("guncelle", "Güncelle: " + P.YeniSurum.Surum, 12.5f, Renk.Vurgu, 160, 419, Hiza.Orta, P.Guncelle);
            t.Yaz("Created by Şamil Yeşil", 11f, Kalinlik.Duz, Renk.Silik, 16, 439, 288, 16, Hiza.Orta);
        }

        static TimeSpan Kaydir(TimeSpan s, int yon, int enAz, int enCok)
        {
            double dk = Math.Max(enAz * 60, Math.Min(enCok * 60, s.TotalMinutes + yon * 15));
            return TimeSpan.FromMinutes(dk);
        }

        static void Ayrac(Tuval t, int i) { if (i > 0) t.Cizgi(Renk.Kenar, 1f, 30, Bas + i * Sat, 290, Bas + i * Sat); }

        void Anahtar(Tuval t, int i, string id, string ad, bool acik, Action isi, string ipucu = null)
        {
            float y = Bas + i * Sat;
            Ayrac(t, i);
            t.Yaz(ad, 13.5f, Kalinlik.Duz, Renk.Murekkep, 30, y, 214, Sat);
            t.Kutu(254, y + Sat / 2 - 10, 36, 20, 10, acik ? Renk.Vurgu : Renk.Silik);
            t.Daire(acik ? 280 : 264, y + Sat / 2, 7.4f, Color.White);
            t.Alan(id, 16, y + 1, 288, Sat - 2, delegate { isi(); P.Degisti(); }, ipucu);
        }

        void Baglanti(Tuval t, int i, string id, string ad, string deger, Action ac)
        {
            float y = Bas + i * Sat;
            Ayrac(t, i);
            Color c = t.Uzerinde(id) ? Renk.Vurgu : Renk.Soluk;
            t.Yaz(ad, 13.5f, Kalinlik.Duz, Renk.Murekkep, 30, y, 120, Sat);
            t.Yaz(deger, 13f, Kalinlik.Duz, c, 150, y, 118, Sat, Hiza.Sag);
            t.OkBasi(280, y + Sat / 2, 9, true, c, 1.7f);
            t.Alan(id, 16, y + 1, 288, Sat - 2, ac);
        }

        void Satir(Tuval t, int i, string ad, string deger, Action<int> degistir)
        {
            float y = Bas + i * Sat;
            Ayrac(t, i);
            t.Yaz(ad, 13.5f, Kalinlik.Duz, Renk.Murekkep, 30, y, 120, Sat);
            t.YuvarlakOk("az" + i, 170, y + Sat / 2, false, true, delegate { degistir(-1); P.Degisti(); }, null);
            t.Yaz(deger, 13.5f, Kalinlik.Yari, Renk.Murekkep, 183, y, 84, Sat, Hiza.Orta);
            t.YuvarlakOk("cok" + i, 280, y + Sat / 2, true, true, delegate { degistir(1); P.Degisti(); }, null);
        }
    }
}
