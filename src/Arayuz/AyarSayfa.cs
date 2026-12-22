using System;
using System.Drawing;

namespace Modelist
{
    internal sealed class AyarSayfa : Sayfa
    {
        public AyarSayfa(Pencere p) : base(p) { }

        public override void Ciz(Tuval t)
        {
            t.Kutu(16, 56, 288, 184, 11, Renk.Kart);
            t.Cerceve(16, 56, 288, 184, 11, Renk.Kenar);
            Satir(t, 0, "Günlük hedef", Sure.Uzun(D.HedefSn), delegate (int y)
            {
                D.HedefDk = Math.Max(30, Math.Min(600, D.HedefDk + y * 15));
                Gun g = D.Al(Saat.Bugun);
                if (g != null) g.Hedef = D.HedefSn;     // bugün yeni hedefe uyar, geçmiş günler değişmez
            });
            Satir(t, 1, "İş başı", D.IsBasi.ToString(@"hh\:mm"), delegate (int y) { D.IsBasi = Kaydir(D.IsBasi, y, 5, 11); });
            Satir(t, 2, "Öğle arası", D.Ogle.ToString(@"hh\:mm"), delegate (int y) { D.Ogle = Kaydir(D.Ogle, y, 11, 15); });

            float cy = 56 + 3 * 46;
            t.Yaz("Cumartesi çalışıyorum", 13.5f, Kalinlik.Duz, Renk.Murekkep, 30, cy, 190, 46);
            bool a = D.Cumartesi;
            t.Kutu(254, cy + 13, 36, 20, 10, a ? Renk.Vurgu : Renk.Silik);
            t.Daire(a ? 280 : 264, cy + 23, 7.4f, Color.White);
            t.Alan("cumartesi", 16, cy + 2, 288, 42, delegate { D.Cumartesi = !D.Cumartesi; P.Degisti(); });

            t.Paragraf("İş başında ve öğlede hatırlatır. Bir gün kaçarsa zincir kopmaz, ertesi iş günü kapatırsan sürer. İki gün üst üste kaçarsa kırılır.",
                12f, Kalinlik.Duz, Renk.Soluk, 20, 252, 280, 70);

            if (Resim.Logo != null) t.G.DrawImage(Resim.Logo, t.R(138, 334, 44, 44));
            t.Yaz("Modelist " + Program.Surum, 12.5f, Kalinlik.Yari, Renk.Murekkep, 16, 384, 288, 18, Hiza.Orta);
            if (P.GuncellemeDurumu.Length > 0) t.Yaz(P.GuncellemeDurumu, 12f, Kalinlik.Duz, Renk.Soluk, 16, 403, 288, 18, Hiza.Orta);
            else if (P.YeniSurum != null) t.Bag("guncelle", "Güncelle: " + P.YeniSurum.Surum, 12.5f, Renk.Vurgu, 160, 403, Hiza.Orta, P.Guncelle);
            t.Yaz("Created by Şamil Yeşil", 11f, Kalinlik.Duz, Renk.Silik, 16, 433, 288, 18, Hiza.Orta);
        }

        static TimeSpan Kaydir(TimeSpan s, int yon, int enAz, int enCok)
        {
            double dk = Math.Max(enAz * 60, Math.Min(enCok * 60, s.TotalMinutes + yon * 15));
            return TimeSpan.FromMinutes(dk);
        }

        void Satir(Tuval t, int i, string ad, string deger, Action<int> degistir)
        {
            float y = 56 + i * 46;
            t.Yaz(ad, 13.5f, Kalinlik.Duz, Renk.Murekkep, 30, y, 120, 46);
            t.YuvarlakOk("az" + i, 176, y + 23, false, true, delegate { degistir(-1); P.Degisti(); }, null);
            t.Yaz(deger, 13.5f, Kalinlik.Yari, Renk.Murekkep, 188, y, 80, 46, Hiza.Orta);
            t.YuvarlakOk("cok" + i, 280, y + 23, true, true, delegate { degistir(1); P.Degisti(); }, null);
            t.Cizgi(Renk.Kenar, 1f, 30, y + 46, 290, y + 46);
        }
    }
}
