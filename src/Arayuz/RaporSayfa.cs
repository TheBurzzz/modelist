using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Modelist
{
    internal enum Donem { Gun, Hafta, Ay }

    /// <summary>Günlük, haftalık ve aylık döküm: gidiş, gün gün süre, gözün gördükleri, öğrenilenler, biten modeller.</summary>
    internal sealed class RaporSayfa : Sayfa
    {
        Donem donem = Donem.Gun;
        DateTime bas;
        float kaydir, boy;
        string acikYer;     // türü değiştirilmekte olan satır
        bool digerAcik;     // "Diğer" açılmadıkça iş dışında ne yapıldığı görünmez; sayfadan çıkınca kapanır

        public RaporSayfa(Pencere p) : base(p) { }

        public static Color GidisRengi(Rapor r) { return r.Yon > 0 ? Renk.Iyi : r.Yon < 0 ? Renk.Uyari : Renk.Soluk; }
        static Color GidisZemini(Rapor r) { return r.Yon > 0 ? Renk.IyiAcik : r.Yon < 0 ? Renk.UyariAcik : Renk.Oluk; }

        public override void Acildi() { digerAcik = false; DonemSec(donem); }

        public void DonemSec(Donem d)
        {
            donem = d;
            DateTime b = Saat.Bugun;
            Git(d == Donem.Gun ? b : d == Donem.Ay ? Rapor.AyBasi(b) : Rapor.HaftaBasi(b));
        }

        public void GunSec(DateTime g) { donem = Donem.Gun; Git(g.Date); }

        void Git(DateTime b)
        {
            bas = b;
            kaydir = 0;
            acikYer = null;
            // Bu dönemin ve karşılaştırılan önceki dönemin göz kaydı
            Depo.GozYukle(P.Gd, bas);
            Depo.GozYukle(P.Gd, Kay(bas, 1).AddDays(-1));
            Depo.GozYukle(P.Gd, Kay(bas, -1));
        }

        DateTime Kay(DateTime b, int n) { return donem == Donem.Gun ? b.AddDays(n) : donem == Donem.Hafta ? b.AddDays(7 * n) : b.AddMonths(n); }

        /// <summary>Gün gün gezerken kayıt olmayan hafta sonlarını atlar.</summary>
        DateTime Komsu(int yon)
        {
            DateTime b = Kay(bas, yon);
            if (donem != Donem.Gun) return b;
            for (int i = 0; i < 6 && b <= Saat.Bugun; i++, b = b.AddDays(yon))
            {
                Depo.GozYukle(P.Gd, b);
                if (Zincir.Zorunlu(D, b) || D.Saniye(b) > 0 || P.Gd.Al(b) != null || b == Saat.Bugun) return b;
            }
            return Kay(bas, yon);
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
            Rapor r = donem == Donem.Gun ? null : Rapor.Hazirla(D, bas, donem == Donem.Ay, bugun);
            Secim(t, r, bugun);

            t.Kirp(0, Ust, 320, Gorunen);
            float y = Ust + 4 - kaydir;
            if (r == null) y = GunSayfasi(t, bugun, y);
            else
            {
                y = Durum(t, r, y);
                y = Cubuklar(t, r, bugun, y);
                y = Sayilar(t, y, r.Toplam < 60 ? "0 sa" : Sure.Uzun(r.Toplam), "toplam", r.GunSayisi == 0 ? "–" : Sure.Uzun(r.Ortalama), "günde", r.IsGunu == 0 ? "–" : r.HalkaSayisi + " / " + r.IsGunu, "halka");
                float once = y;
                y = Kesintisiz(t, r, Plan(t, r, bugun, y));
                if (y > once) y += 10;
                y = Yerler(t, r, r.Bas, r.Son, y, 10);
                y = Listeler(t, r, y);
                if (r.Toplam > 0) y = YazdirBagi(t, y, delegate { Yazici.Yazdir(P, D, P.Gd, r); });
            }
            boy = y + kaydir - Ust;
            if (boy > Gorunen)
            {
                float h = Math.Max(30, Gorunen * Gorunen / boy), kalan = Gorunen - h - 8;
                t.Kutu(314, Ust + 4 + kalan * Math.Min(1, kaydir / (boy - Gorunen)), 3, h, 1.5f, Renk.Karistir(Renk.Silik, Renk.Zemin, 0.4f));
            }
            t.KirpmaBitti();
        }

        float YazdirBagi(Tuval t, float y, Action isi)
        {
            t.Bag("yazdir", "Yazdır", 12.5f, Renk.Vurgu, 16, y + 6, Hiza.Sol, isi);
            return y + 34;
        }

        void Secim(Tuval t, Rapor r, DateTime bugun)
        {
            string[] ad = { "Gün", "Hafta", "Ay" };
            float x = 16;
            for (int i = 0; i < 3; i++)
            {
                Donem d = (Donem)i;
                bool sec = donem == d;
                string id = "donem" + i;
                float w = t.En(ad[i], 13f, Kalinlik.Yari);
                t.Yaz(ad[i], 13f, Kalinlik.Yari, sec ? Renk.Vurgu : t.Uzerinde(id) ? Renk.Murekkep : Renk.Soluk, x, 56, w + 4, 22);
                if (sec) t.Cizgi(Renk.Vurgu, 2f, x + 1, 79, x + w - 1, 79);
                else t.Alan(id, x - 6, 52, w + 12, 30, delegate { DonemSec(d); });
                x += w + 14;
            }
            string s = r != null ? DonemAdi(r) : bas == bugun ? "Bugün" : bas.ToString("d MMMM", Defter.Tr);
            bool ileri = Kay(bas, 1) <= bugun;
            t.YuvarlakOk("ileri", 291, 67, true, ileri, delegate { Git(Komsu(1)); }, "Sonraki");
            float sw = t.En(s, 13f, Kalinlik.Yari);
            t.Yaz(s, 13f, Kalinlik.Yari, Renk.Murekkep, 276 - sw, 56, sw + 2, 22);
            t.YuvarlakOk("geri", 276 - sw - 15, 67, false, true, delegate { Git(Komsu(-1)); }, "Önceki");
        }

        // ---------------------------------------------------------------- gün
        float GunSayfasi(Tuval t, DateTime bugun, float y)
        {
            Gun k = D.Al(bas);
            GozGunu g = P.Gd.Al(bas);
            int sn = k == null ? 0 : k.Saniye, hedef = D.HedefOf(bas);
            bool halka = Zincir.Halka(D, bas), kacan = Zincir.Kacan(D, bas, bugun);

            string baslik;
            if (halka) baslik = "Halka kapandı";
            else if (kacan) baslik = "Halka açık kaldı";
            else if (sn == 0 && k != null && k.Izinli) baslik = "İzinli";
            else if (sn == 0 && !Zincir.Zorunlu(D, bas)) baslik = "İş günü değil";
            else baslik = Sure.Kalan(Math.Max(0, hedef - sn)) + " kaldı";
            Color c = halka ? Renk.Iyi : kacan ? Renk.Uyari : Renk.Vurgu;
            t.Kutu(16, y, 288, 60, 11, halka ? Renk.IyiAcik : kacan ? Renk.UyariAcik : Renk.Oluk);
            t.Daire(42, y + 30, 15, Color.White);
            if (halka) t.Tik(42, y + 30, 13, c, 2.4f);
            else
            {
                t.Cember(42, y + 30, 9.5f, 3f, Renk.Oluk);
                float oran = Math.Min(1f, sn / (float)hedef);
                if (oran > 0.01f) using (var p = new Pen(c, 3f * t.K)) t.G.DrawArc(p, t.R(32.5f, y + 20.5f, 19, 19), -90, 360 * oran);
            }
            t.Yaz(baslik, 16.5f, Kalinlik.Yari, halka || kacan ? c : Renk.Murekkep, 68, y + 9, 226, 22);
            t.Yaz("Kalıp " + Sure.Uzun(sn) + "  ·  hedef " + Sure.Uzun(hedef), 12f, Kalinlik.Duz, Renk.Murekkep, 68, y + 31, 230, 18);
            y += 74;

            if (g != null && g.Dakikalar.Count > 0)
            {
                int b, s;
                GozCizim.Aralik(D, bas, g, out b, out s);
                GozCizim.Serit(t, g, b, s, 16, y, 288, 28, "serit", digerAcik ? Gorunum.Acik : Gorunum.Sade);
                GozCizim.Saatler(t, b, s, 16, y + 30, 288);
                y += 52;
                int isSn = g.Toplam(x => x == Tur.Is), oy = g.Toplam(Tur.Disi);
                y = Sayilar(t, y, Sure.Uzun(sn), "kalıp", Sure.Uzun(isSn), "başka iş", Sure.Uzun(oy), "diğer", true);
                int uzun = g.EnUzunKalip();
                if (uzun > 0) { t.Yaz("En uzun kesintisiz çizim " + Sure.Uzun(uzun * 60), 12f, Kalinlik.Duz, Renk.Soluk, 16, y - 6, 288, 18, Hiza.Orta); y += 22; }
                y = Yerler(t, null, bas, bas, y, 12);
            }
            else if (bas == bugun) { t.Yaz("Göz yeni açıldı, birazdan dolmaya başlar.", 12.5f, Kalinlik.Duz, Renk.Soluk, 16, y, 288, 20); y += 30; }
            else if (sn == 0) { t.Yaz("Kayıt yok.", 12.5f, Kalinlik.Duz, Renk.Soluk, 16, y, 288, 20); y += 30; }

            if (k != null && k.Ogrendim.Length > 0) y = Not(t, "Ne öğrendin", k.Ogrendim, y);
            if (k != null && k.Nereden.Length > 0) y = Not(t, "Sıradaki", k.Nereden, y);
            List<BitenModel> biten = D.Bitenler.Where(x => x.Tarih == bas).ToList();
            if (biten.Count > 0) y = Bitenler(t, biten, y);
            if (sn > 0 || g != null) { DateTime gun = bas; y = YazdirBagi(t, y, delegate { Yazici.GunYazdir(P, D, P.Gd, gun); }); }
            return y;
        }

        static float Not(Tuval t, string baslik, string metin, float y)
        {
            float h = Math.Max(17, t.Boy(metin, 12.5f, 288));
            t.Yaz(baslik, 13f, Kalinlik.Yari, Renk.Murekkep, 16, y, 200, 18);
            t.Paragraf(metin, 12.5f, Kalinlik.Duz, Renk.Murekkep, 16, y + 20, 288, h + 2);
            return y + h + 32;
        }

        // ---------------------------------------------------------------- hafta ve ay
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
            bool aylik = r.Ay;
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
                if (g <= bugun) t.Alan(id, x + i * adim, y, adim, h + 16, delegate { GunSec(g); }, aylik ? null : "O günü aç");
            }
            if (uzeri != null)
            {
                float ew = t.En(uzeri, 11.5f, Kalinlik.Yari) + 14, ex = Math.Max(16, Math.Min(304 - ew, ux - ew / 2)), ey = Math.Max(y - 8, uy - 24);
                t.Kutu(ex, ey, ew, 20, 6, Renk.Koyu);
                t.Yaz(uzeri, 11.5f, Kalinlik.Yari, Color.White, ex, ey, ew, 20, Hiza.Orta);
            }
            return taban + 26;
        }

        /// <param name="renkli">Gün sayfasında: şeritteki renklerin açıklaması olsun diye adların yanına nokta konur</param>
        static float Sayilar(Tuval t, float y, string a, string an, string b, string bn, string c, string cn, bool renkli = false)
        {
            char[] tur = { Tur.Kalip, Tur.Is, Tur.Oyalanma };
            string[] ust = { a, b, c }, alt = { an, bn, cn };
            t.Kutu(16, y, 288, 50, 11, Renk.Kart);
            t.Cerceve(16, y, 288, 50, 11, Renk.Kenar);
            for (int i = 0; i < 3; i++)
            {
                t.Yaz(ust[i], 14f, Kalinlik.Yari, Renk.Murekkep, 16 + i * 96, y + 7, 96, 20, Hiza.Orta);
                if (renkli)
                {
                    float w = t.En(alt[i], 11.5f) + 2, x = 16 + i * 96 + (96 - w - 11) / 2;
                    t.Daire(x + 3.2f, y + 34.5f, 3.2f, GozCizim.TurRengi(tur[i]));
                    t.Yaz(alt[i], 11.5f, Kalinlik.Duz, Renk.Soluk, x + 11, y + 26, w, 16);
                }
                else t.Yaz(alt[i], 11.5f, Kalinlik.Duz, Renk.Soluk, 16 + i * 96, y + 26, 96, 16, Hiza.Orta);
            }
            return y + 50 + 14;
        }

        /// <summary>Bu hafta plana uyunca haftaya hedefin ne olacağı.</summary>
        float Plan(Tuval t, Rapor r, DateTime bugun, float y)
        {
            int n = r.Ay || !r.Suruyor ? -1 : HedefPlani.Gereken(D, bugun);
            if (n < 0) return y;
            string yeni = Sure.Uzun(Math.Min(HedefPlani.EnCok, D.HedefDk + HedefPlani.Adim) * 60);
            Color c = n == 0 ? Renk.Iyi : Renk.Vurgu;
            t.Gidis(24, y + 9, 10, 1, c, 1.8f);
            t.Yaz(n == 0 ? "Haftaya hedefin " + yeni : n + " halka daha: haftaya hedefin " + yeni, 12.5f, Kalinlik.Yari, n == 0 ? c : Renk.Murekkep, 38, y, 266, 19);
            return y + 22;
        }

        /// <summary>Kalıp çizilen günlerde en uzun kesintisiz çizimin ortalaması (dakika); yoksa -1.</summary>
        int Odak(DateTime a, DateTime b)
        {
            List<int> l = P.Gd.Gunler.Where(v => v.Key >= a && v.Key <= b).Select(v => v.Value.EnUzunKalip()).Where(v => v > 0).ToList();
            return l.Count == 0 ? -1 : (int)l.Average();
        }

        /// <summary>Kesintisiz çizim uzuyor mu.</summary>
        float Kesintisiz(Tuval t, Rapor r, float y)
        {
            DateTime ob = Rapor.Onceki(r.Bas, r.Ay);
            int o1 = Odak(r.Bas, r.Son), o0 = Odak(ob, r.Bas.AddDays(-1));
            if (o1 <= 0) return y;
            Color c = o0 < 0 ? Renk.Soluk : o1 >= o0 * 1.1 ? Renk.Iyi : o1 <= o0 * 0.9 ? Renk.Uyari : Renk.Soluk;
            t.Gidis(24, y + 9, 10, c == Renk.Iyi ? 1 : c == Renk.Uyari ? -1 : 0, c, 1.8f);
            string ks = Sure.Uzun(o1 * 60) + (o0 > 0 ? ", " + Onceki(r) + " " + Sure.Uzun(o0 * 60) : "");
            t.Yaz((t.En("Kesintisiz çizim " + ks, 12.5f, Kalinlik.Yari) < 264 ? "Kesintisiz çizim " : "Kesintisiz ") + ks, 12.5f, Kalinlik.Yari, c == Renk.Soluk ? Renk.Murekkep : c, 38, y, 266, 19);
            return y + 22;
        }

        static string Onceki(Rapor r) { return (r.Suruyor ? "geçen " : "önceki ") + (r.Ay ? "ay" : "hafta"); }

        /// <summary>Gözün gördükleri. İş dışındaki her şey "Diğer"de toplanır, basınca açılır.</summary>
        float Yerler(Tuval t, Rapor r, DateTime b, DateTime s, float y, int enCok)
        {
            List<YerSuresi> l = P.Gd.Topla(b, s);
            if (!l.Any(v => v.Saniye >= 60)) return y;
            List<YerSuresi> isler = l.Where(v => !Tur.Disi(v.Tur)).ToList(), diger = l.Where(v => Tur.Disi(v.Tur)).ToList();
            float en = l.Max(v => v.Saniye);
            t.Yaz("Bilgisayarda", 13f, Kalinlik.Yari, Renk.Murekkep, 16, y, 160, 18);
            t.Yaz(Sure.Uzun(l.Sum(v => v.Saniye)), 12f, Kalinlik.Duz, Renk.Soluk, 184, y, 120, 18, Hiza.Sag);
            y = GozCizim.Liste(t, isler, y + 23, en, acikYer, delegate (string k) { acikYer = k; }, P.TurSec, enCok);

            int ds = diger.Sum(v => v.Saniye);
            if (ds >= 60)
            {
                bool u = t.Uzerinde("diger");
                t.Kutu(16, y, Math.Max(8, Math.Min(288, 288 * ds / en)), 23, 6, Renk.Karistir(Renk.Oluk, Renk.Zemin, u ? 0f : 0.45f));
                t.Daire(28, y + 11.5f, 3.6f, Renk.DigerRengi);
                t.Yaz("Diğer", 12.5f, Kalinlik.Duz, u ? Renk.Vurgu : Renk.Murekkep, 39, y, 60, 23);
                float ox = 39 + t.En("Diğer", 12.5f) + 11;
                if (digerAcik) t.Cizgi(Renk.Soluk, 1.6f, ox - 3.4f, y + 10, ox, y + 13.5f, ox + 3.4f, y + 10);
                else t.OkBasi(ox, y + 11.5f, 7, true, u ? Renk.Vurgu : Renk.Soluk, 1.6f);
                t.Yaz(Sure.Uzun(ds), 12.5f, Kalinlik.Yari, Renk.Murekkep, 206, y, 90, 23, Hiza.Sag);
                t.Alan("diger", 16, y, 288, 23, delegate { digerAcik = !digerAcik; acikYer = null; }, null);
                y += 28;
                if (digerAcik) y = DigerAyrinti(t, r, diger, ds, y);
            }
            return y + 12;
        }

        /// <summary>Yalnız "Diğer" açılınca görünen kısım: nerede ne kadar, göz kaç kez çıktı, öncekine göre nasıl.</summary>
        float DigerAyrinti(Tuval t, Rapor r, List<YerSuresi> diger, int ds, float y)
        {
            y = GozCizim.Liste(t, diger, y, diger[0].Saniye * 2, acikYer, delegate (string k) { acikYer = k; }, P.TurSec, 12) + 2;
            Func<DateTime, DateTime, int> say = (a, b) => D.Gunler.Where(v => v.Key >= a && v.Key <= b).Sum(v => v.Value.GozSayisi);
            DateTime bas1 = r == null ? bas : r.Bas, son1 = r == null ? bas : r.Son;
            int kez = say(bas1, son1);
            if (r != null)
            {
                DateTime ob = Rapor.Onceki(r.Bas, r.Ay), os = r.Bas.AddDays(-1);
                int gun = Math.Max(1, P.Gd.GunSayisi(r.Bas, r.Son)), oGun = P.Gd.GunSayisi(ob, os), simdi = ds / gun;
                int once = oGun == 0 ? -1 : P.Gd.Topla(ob, os).Where(v => Tur.Disi(v.Tur)).Sum(v => v.Saniye) / oGun;
                Color c = once >= 0 && simdi <= once * 0.9 ? Renk.Iyi : once >= 0 && simdi >= once * 1.1 ? Renk.Uyari : Renk.Soluk;
                t.Gidis(28, y + 9, 10, c == Renk.Iyi ? -1 : c == Renk.Uyari ? 1 : 0, c, 1.8f);
                t.Yaz("Günde " + Sure.Uzun(simdi) + (once >= 60 ? ", " + Onceki(r) + " " + Sure.Uzun(once) : ""), 12.5f, Kalinlik.Yari, c == Renk.Soluk ? Renk.Murekkep : c, 43, y, 260, 19);
                y += 22;
            }
            if (kez > 0)
            {
                GozCizim.Kucuk(t, 28, y + 9, 15, Renk.Soluk);
                t.Yaz("Göz " + kez + " kez çıktı", 12.5f, Kalinlik.Duz, Renk.Murekkep, 43, y, 260, 19);
                y += 22;
            }
            return y;
        }

        static float BaslikSatiri(Tuval t, string ad, int sayi, float y)
        {
            t.Yaz(ad, 13f, Kalinlik.Yari, Renk.Murekkep, 16, y, 200, 18);
            t.Yaz(sayi.ToString(), 12f, Kalinlik.Duz, Renk.Soluk, 204, y, 100, 18, Hiza.Sag);
            return y + 22;
        }

        static float Bitenler(Tuval t, List<BitenModel> l, float y)
        {
            y = BaslikSatiri(t, "Biten modeller", l.Count, y);
            foreach (BitenModel b in l)
            {
                t.Yaz(b.Tarih.ToString("d MMM", Defter.Tr), 11.5f, Kalinlik.Duz, Renk.Soluk, 16, y, 50, 17);
                t.Yaz(b.Ad, 12.5f, Kalinlik.Duz, Renk.Murekkep, 68, y, 140, 17);
                t.Yaz(Sure.Uzun(b.Saniye), 12.5f, Kalinlik.Yari, Renk.Murekkep, 204, y, 100, 17, Hiza.Sag);
                y += 22;
            }
            return y + 6;
        }

        static float Listeler(Tuval t, Rapor r, float y)
        {
            if (r.Ogrendiklerin.Count > 0)
            {
                y = BaslikSatiri(t, "Öğrendiklerin", r.Ogrendiklerin.Count, y);
                foreach (KeyValuePair<DateTime, string> o in r.Ogrendiklerin)
                {
                    float h = Math.Max(17, t.Boy(o.Value, 12.5f, 232));
                    t.Yaz(o.Key.ToString("d MMM", Defter.Tr), 11.5f, Kalinlik.Duz, Renk.Soluk, 16, y, 50, 17);
                    t.Paragraf(o.Value, 12.5f, Kalinlik.Duz, Renk.Murekkep, 68, y, 236, h + 2);
                    y += h + 7;
                }
                y += 6;
            }
            return r.Bitenler.Count > 0 ? Bitenler(t, r.Bitenler, y) : y;
        }
    }
}
