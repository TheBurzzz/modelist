using System;
using System.Collections.Generic;
using System.Drawing;

namespace Modelist
{
    /// <summary>Haftalık ve aylık döküm: gidiş, gün gün süre, öğrenilenler, biten modeller.</summary>
    internal sealed class RaporSayfa : Sayfa
    {
        bool aylik;
        DateTime bas;
        float kaydir, boy;

        public RaporSayfa(Pencere p) : base(p) { }

        public static Color GidisRengi(Rapor r) { return r.Yon > 0 ? Renk.Iyi : r.Yon < 0 ? Renk.Uyari : Renk.Soluk; }
        static Color GidisZemini(Rapor r) { return r.Yon > 0 ? Renk.IyiAcik : r.Yon < 0 ? Renk.UyariAcik : Renk.Oluk; }

        public override void Acildi() { DonemSec(aylik); }

        public void DonemSec(bool ay)
        {
            aylik = ay;
            bas = ay ? Rapor.AyBasi(Saat.Bugun) : Rapor.HaftaBasi(Saat.Bugun);
            kaydir = 0;
        }

        public override void Tekerlek(int delta)
        {
            kaydir = Math.Max(0, Math.Min(Math.Max(0, boy - Gorunen), kaydir - delta / 120f * 40));
            P.Invalidate();
        }

        const float Ust = 86, Gorunen = 460 - Ust;

        public static string DonemAdi(Rapor r)
        {
            if (r.Ay) return r.Bas.ToString("MMMM yyyy", Defter.Tr);
            return r.Bas.Month == r.Son.Month
                ? r.Bas.Day + "–" + r.Son.ToString("d MMMM", Defter.Tr)
                : r.Bas.ToString("d MMM", Defter.Tr) + " – " + r.Son.ToString("d MMM", Defter.Tr);
        }

        public override void Ciz(Tuval t)
        {
            DateTime bugun = Saat.Bugun;
            Rapor r = Rapor.Hazirla(D, bas, aylik, bugun);
            Secim(t, r, bugun);

            t.Kirp(0, Ust, 320, Gorunen);
            float y = Ust + 4 - kaydir;
            y = Durum(t, r, y);
            y = Cubuklar(t, r, bugun, y);
            y = Sayilar(t, r, y);
            y = Listeler(t, r, y);
            if (r.Toplam > 0)
            {
                Rapor yaz = r;
                t.Bag("yazdir", "Yazdır", 12.5f, Renk.Vurgu, 16, y + 6, Hiza.Sol, delegate { Yazici.Yazdir(P, D, yaz); });
                y += 34;
            }
            boy = y + kaydir - Ust;
            if (boy > Gorunen)
            {
                float h = Math.Max(30, Gorunen * Gorunen / boy), kalan = Gorunen - h - 8;
                t.Kutu(314, Ust + 4 + kalan * kaydir / (boy - Gorunen), 3, h, 1.5f, Renk.Karistir(Renk.Silik, Renk.Zemin, 0.4f));
            }
            t.KirpmaBitti();
        }

        void Secim(Tuval t, Rapor r, DateTime bugun)
        {
            string[] ad = { "Hafta", "Ay" };
            float x = 16;
            for (int i = 0; i < 2; i++)
            {
                bool ay = i == 1, sec = aylik == ay;
                string id = "donem" + i;
                float w = t.En(ad[i], 13f, Kalinlik.Yari);
                t.Yaz(ad[i], 13f, Kalinlik.Yari, sec ? Renk.Vurgu : t.Uzerinde(id) ? Renk.Murekkep : Renk.Soluk, x, 56, w + 4, 22);
                if (sec) t.Cizgi(Renk.Vurgu, 2f, x + 1, 79, x + w - 1, 79);
                else t.Alan(id, x - 6, 52, w + 12, 30, delegate { DonemSec(ay); });
                x += w + 18;
            }
            string s = DonemAdi(r);
            bool ileri = Rapor.Sonraki(bas, aylik) <= bugun;
            t.YuvarlakOk("ileri", 291, 67, true, ileri, delegate { bas = Rapor.Sonraki(bas, aylik); kaydir = 0; }, "Sonraki");
            float sw = t.En(s, 13f, Kalinlik.Yari);
            t.Yaz(s, 13f, Kalinlik.Yari, Renk.Murekkep, 276 - sw, 56, sw + 2, 22);
            t.YuvarlakOk("geri", 276 - sw - 15, 67, false, true, delegate { bas = Rapor.Onceki(bas, aylik); kaydir = 0; }, "Önceki");
        }

        float Durum(Tuval t, Rapor r, float y)
        {
            string adim = r.Adim;
            float ah = adim.Length > 0 ? t.Boy(adim, 12f, 228, Kalinlik.Yari) : 0, h = 60 + ah;
            Color c = GidisRengi(r);
            t.Kutu(16, y, 288, h, 11, GidisZemini(r));
            t.Daire(42, y + 30, 15, Color.White);
            t.Gidis(42, y + 30, 15, r.Yon, c, 2.3f);
            t.Yaz(r.Baslik, 16.5f, Kalinlik.Yari, r.Yon == 0 ? Renk.Murekkep : c, 68, y + 9, 226, 22);
            t.Yaz(r.Aciklama, 12f, Kalinlik.Duz, Renk.Murekkep, 68, y + 31, 230, 18);
            if (adim.Length > 0) t.Paragraf(adim, 12f, Kalinlik.Yari, Renk.Murekkep, 68, y + 50, 228, ah + 4);
            return y + h + 12;
        }

        float Cubuklar(Tuval t, Rapor r, DateTime bugun, float y)
        {
            const float x = 16, w = 288, h = 92;
            int n = (r.Son - r.Bas).Days + 1;
            float etiket = aylik ? 6 : 16, ic = h - etiket;
            int hedef = r.HedefOrtalama, en = (int)(hedef * 1.15);
            for (int i = 0; i < n; i++) en = Math.Max(en, D.Saniye(r.Bas.AddDays(i)));
            float adim = w / n, bw = aylik ? adim - 2.6f : 24, taban = y + h;

            float hy = taban - ic * hedef / en;
            t.KesikCizgi(Renk.Silik, 1f, x, hy, x + w, hy);
            string uzeri = null;
            float ux = 0, uy = 0;
            for (int i = 0; i < n; i++)
            {
                DateTime g = r.Bas.AddDays(i);
                int sn = D.Saniye(g);
                float bx = x + i * adim + (adim - bw) / 2, bh = sn == 0 ? 0 : Math.Max(3, ic * sn / en);
                bool halka = Zincir.Halka(D, g);
                string id = "c" + i;
                bool u = t.Uzerinde(id);
                if (sn > 0) t.Kutu(bx, taban - bh, bw, bh, Math.Min(5, bw / 3), halka ? (u ? Renk.VurguUzerinde : Renk.Vurgu) : (u ? Renk.HalkaBas : Renk.Orta));
                else if (Zincir.Kacan(D, g, bugun)) t.Kutu(bx, taban - 3, bw, 3, 1.5f, Renk.Silik);
                else t.Kutu(bx, taban - 3, bw, 3, 1.5f, Renk.Oluk);
                if (!aylik)
                {
                    if (sn > 0) t.Yaz(Sure.Kisa(sn), 11f, Kalinlik.Yari, halka ? Renk.VurguKoyu : Renk.Soluk, bx - 8, taban - bh - 16, bw + 16, 14, Hiza.Orta);
                    string[] gun = { "Pt", "Sa", "Ça", "Pe", "Cu", "Ct", "Pz" };
                    t.Yaz(gun[i], 11f, g == bugun ? Kalinlik.Yari : Kalinlik.Duz, g == bugun ? Renk.Murekkep : Renk.Soluk, bx - 8, taban + 3, bw + 16, 14, Hiza.Orta);
                }
                else
                {
                    if (g.Day == 1 || g.Day % 5 == 0) t.Yaz(g.Day.ToString(), 10.5f, Kalinlik.Duz, Renk.Soluk, bx - 8, taban + 3, bw + 16, 14, Hiza.Orta);
                    if (u) { uzeri = g.ToString("d MMM", Defter.Tr) + "  " + (sn > 0 ? Sure.Uzun(sn) : "yok"); ux = bx + bw / 2; uy = taban - bh; }
                }
                if (g <= bugun) t.Alan(id, x + i * adim, y, adim, h + 16, delegate { P.TakvimAc(g); }, aylik ? null : "Takvimde aç");
            }
            if (uzeri != null)
            {
                float ew = t.En(uzeri, 11.5f, Kalinlik.Yari) + 14, ex = Math.Max(16, Math.Min(304 - ew, ux - ew / 2)), ey = Math.Max(y - 8, uy - 24);
                t.Kutu(ex, ey, ew, 20, 6, Renk.Koyu);
                t.Yaz(uzeri, 11.5f, Kalinlik.Yari, Color.White, ex, ey, ew, 20, Hiza.Orta);
            }
            return taban + 26;
        }

        float Sayilar(Tuval t, Rapor r, float y)
        {
            string[] ust = { r.Toplam < 60 ? "0 sa" : Sure.Uzun(r.Toplam), r.GunSayisi == 0 ? "–" : Sure.Uzun(r.Ortalama), r.IsGunu == 0 ? "–" : r.HalkaSayisi + " / " + r.IsGunu };
            string[] alt = { "toplam", "günde", "halka" };
            t.Kutu(16, y, 288, 50, 11, Renk.Kart);
            t.Cerceve(16, y, 288, 50, 11, Renk.Kenar);
            float[] sx = { 16, 122, 222 }, sw = { 106, 100, 82 };
            for (int i = 0; i < 3; i++)
            {
                t.Yaz(ust[i], 14f, Kalinlik.Yari, Renk.Murekkep, sx[i], y + 7, sw[i], 20, Hiza.Orta);
                t.Yaz(alt[i], 11.5f, Kalinlik.Duz, Renk.Soluk, sx[i], y + 26, sw[i], 16, Hiza.Orta);
            }
            return y + 50 + 14;
        }

        float Listeler(Tuval t, Rapor r, float y)
        {
            if (r.Ogrendiklerin.Count > 0)
            {
                t.Yaz("Öğrendiklerin", 13f, Kalinlik.Yari, Renk.Murekkep, 16, y, 200, 18);
                t.Yaz(r.Ogrendiklerin.Count.ToString(), 12f, Kalinlik.Duz, Renk.Soluk, 204, y, 100, 18, Hiza.Sag);
                y += 22;
                foreach (KeyValuePair<DateTime, string> o in r.Ogrendiklerin)
                {
                    float h = Math.Max(17, t.Boy(o.Value, 12.5f, 232));
                    t.Yaz(o.Key.ToString("d MMM", Defter.Tr), 11.5f, Kalinlik.Duz, Renk.Soluk, 16, y, 50, 17);
                    t.Paragraf(o.Value, 12.5f, Kalinlik.Duz, Renk.Murekkep, 68, y, 236, h + 2);
                    y += h + 7;
                }
                y += 6;
            }
            if (r.Bitenler.Count > 0)
            {
                t.Yaz("Biten modeller", 13f, Kalinlik.Yari, Renk.Murekkep, 16, y, 200, 18);
                t.Yaz(r.Bitenler.Count.ToString(), 12f, Kalinlik.Duz, Renk.Soluk, 204, y, 100, 18, Hiza.Sag);
                y += 22;
                foreach (BitenModel b in r.Bitenler)
                {
                    t.Yaz(b.Tarih.ToString("d MMM", Defter.Tr), 11.5f, Kalinlik.Duz, Renk.Soluk, 16, y, 50, 17);
                    t.Yaz(b.Ad, 12.5f, Kalinlik.Duz, Renk.Murekkep, 68, y, 140, 17);
                    t.Yaz(Sure.Uzun(b.Saniye), 12.5f, Kalinlik.Yari, Renk.Murekkep, 204, y, 100, 17, Hiza.Sag);
                    y += 22;
                }
                y += 6;
            }
            return y;
        }
    }
}
