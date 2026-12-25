using System;
using System.Drawing;

namespace Modelist
{
    /// <summary>Hangi gün kaç saat çizildi. Kapanan günler birbirine bağlı görünür. Üstteki yazıya basınca yıl açılır.
    /// İzin günleri de buradan, önceden işaretlenir.</summary>
    internal sealed class TakvimSayfa : Sayfa
    {
        DateTime ay, secili;
        bool yil, silSor;

        public TakvimSayfa(Pencere p) : base(p) { }

        public override void Acildi()
        {
            secili = Saat.Bugun;
            ay = Rapor.AyBasi(secili);
            yil = silSor = false;
        }

        public void Git(DateTime g) { secili = g; ay = Rapor.AyBasi(g); yil = silSor = false; Depo.GozYukle(P.Gd, ay); }
        public void YilAc() { yil = true; }

        public override void Tekerlek(int delta) { Kaydir(delta > 0 ? -1 : 1); P.Invalidate(); }

        void Kaydir(int n)
        {
            DateTime y = yil ? ay.AddYears(n) : ay.AddMonths(n);
            if (y.Year < 2024 || y.Year > 2099) return;
            ay = y;
            if (!yil) Depo.GozYukle(P.Gd, ay);
        }

        public override void Ciz(Tuval t)
        {
            DateTime bugun = Saat.Bugun;
            t.YuvarlakOk("geriay", 29, 68, false, true, delegate { Kaydir(-1); }, yil ? "Önceki yıl" : "Önceki ay");
            t.YuvarlakOk("ileriay", 291, 68, true, true, delegate { Kaydir(1); }, yil ? "Sonraki yıl" : "Sonraki ay");
            string baslik = yil ? ay.Year.ToString() : ay.ToString("MMMM yyyy", Defter.Tr);
            float bw = t.En(baslik, 15f, Kalinlik.Yari);
            bool u = t.Uzerinde("baslik");
            t.Yaz(baslik, 15f, Kalinlik.Yari, u ? Renk.Vurgu : Renk.Murekkep, 160 - bw / 2 - 6, 56, bw + 4, 24);
            float okx = 160 + bw / 2 + 6;
            Color okc = u ? Renk.Vurgu : Renk.Soluk;
            if (yil) t.Cizgi(okc, 1.6f, okx - 3.4f, 70.5f, okx, 67, okx + 3.4f, 70.5f);
            else t.Cizgi(okc, 1.6f, okx - 3.4f, 67, okx, 70.5f, okx + 3.4f, 67);
            t.Alan("baslik", 160 - bw / 2 - 12, 54, bw + 28, 28, delegate { yil = !yil; }, yil ? "Aya dön" : "Yılı göster");
            if (yil) Yil(t, bugun); else Ay(t, bugun);
        }

        // ---------------------------------------------------------------- ay
        const float X0 = 16, Adim = 41.14f, Satir = 40, Y0 = 104, Kg = 36, Ky = 35;

        void Ay(Tuval t, DateTime bugun)
        {
            string[] g = { "Pt", "Sa", "Ça", "Pe", "Cu", "Ct", "Pz" };
            for (int i = 0; i < 7; i++) t.Yaz(g[i], 11f, Kalinlik.Duz, i > 4 ? Renk.Silik : Renk.Soluk, X0 + i * Adim, 86, Adim, 16, Hiza.Orta);

            int bos = ((int)ay.DayOfWeek + 6) % 7, n = DateTime.DaysInMonth(ay.Year, ay.Month);
            // Önce halkaları birbirine bağlayan parçalar
            for (int i = 0; i < n - 1; i++)
            {
                int k = bos + i;
                if (k % 7 == 6 || !Zincir.Halka(D, ay.AddDays(i)) || !Zincir.Halka(D, ay.AddDays(i + 1))) continue;
                t.Kutu(X0 + (k % 7) * Adim + Adim / 2, Y0 + (k / 7) * Satir + Ky / 2 - 4, Adim, 8, 0, Renk.Vurgu);
            }
            for (int i = 0; i < n; i++)
            {
                DateTime d = ay.AddDays(i);
                int k = bos + i;
                Kutu(t, d, bugun, X0 + (k % 7) * Adim + (Adim - Kg) / 2, Y0 + (k / 7) * Satir);
            }
            Ayrinti(t, bugun);
        }

        void Kutu(Tuval t, DateTime d, DateTime bugun, float x, float y)
        {
            Gun g = D.Al(d);
            int sn = g == null ? 0 : g.Saniye;
            bool halka = Zincir.Halka(D, d), kacan = Zincir.Kacan(D, d, bugun), gelecek = d > bugun;
            bool izinli = g != null && g.Izinli;
            string id = "g" + d.Day;
            Color yazi = Renk.Murekkep, alt = Renk.Soluk;
            const float r = 9;

            if (halka) { t.Kutu(x, y, Kg, Ky, r, t.Uzerinde(id) ? Renk.VurguUzerinde : Renk.Vurgu); yazi = alt = Color.White; }
            else if (sn > 0)
            {
                t.Kutu(x, y, Kg, Ky, r, t.Uzerinde(id) ? Renk.Orta : Renk.Acik);
                if (kacan) t.Cerceve(x, y, Kg, Ky, r, Zincir.Kirildi(D, d, bugun) ? Renk.UyariCizgi : Renk.Orta, 1.2f, true);
                alt = Renk.VurguKoyu;
            }
            else
            {
                if (izinli || t.Uzerinde(id)) t.Kutu(x, y, Kg, Ky, r, izinli && t.Uzerinde(id) ? Renk.Karistir(Renk.Oluk, Renk.Silik, 0.25f) : Renk.Oluk);
                if (kacan) t.Cerceve(x, y, Kg, Ky, r, Zincir.Kirildi(D, d, bugun) ? Renk.UyariCizgi : Renk.Silik, 1.2f, true);
                if (izinli) yazi = alt = Renk.Soluk;
                else
                {
                    if (!Zincir.Zorunlu(D, d)) yazi = Renk.Silik;
                    else if (gelecek) yazi = Renk.Soluk;
                    alt = Renk.Silik;
                }
            }
            if (d == secili) t.Cerceve(x - 2.5f, y - 2.5f, Kg + 5, Ky + 5, r + 2.5f, Renk.Murekkep, 1.6f);
            string s = sn > 0 ? Sure.Kisa(sn) : izinli ? "izin" : Zincir.ResmiTatil(d) ? "tatil" : "";
            if (s.Length > 0)
            {
                t.Yaz(d.Day.ToString(), 11f, d == bugun ? Kalinlik.Yari : Kalinlik.Duz, yazi, x, y + 3, Kg, 14, Hiza.Orta);
                t.Yaz(s, sn > 0 ? 12f : 10f, sn > 0 ? Kalinlik.Yari : Kalinlik.Duz, alt, x, y + 16, Kg, 15, Hiza.Orta);
            }
            else t.Yaz(d.Day.ToString(), 12f, d == bugun ? Kalinlik.Yari : Kalinlik.Duz, yazi, x, y, Kg, Ky, Hiza.Orta);
            if (d == bugun && !halka) t.Daire(x + Kg - 6, y + 6, 2, Renk.Vurgu);
            t.Alan(id, x - 2, y - 2, Kg + 4, Ky + 4, delegate { secili = d; silSor = false; });
        }

        void Ayrinti(Tuval t, DateTime bugun)
        {
            // Başka aya geçilince seçili gün o ayda değilse ayın toplamı görünür.
            const float x = 16, w = 288;
            int satir = (((int)ay.DayOfWeek + 6) % 7 + DateTime.DaysInMonth(ay.Year, ay.Month) + 6) / 7;
            float y = Y0 + satir * Satir + (satir < 6 ? 10 : 4);
            t.Cizgi(Renk.Kenar, 1f, x, y - 3, x + w, y - 3);
            if (secili.Year != ay.Year || secili.Month != ay.Month)
            {
                Rapor r = Rapor.Hazirla(D, ay, true, bugun);
                t.Yaz(ay.ToString("MMMM", Defter.Tr), 14f, Kalinlik.Yari, Renk.Murekkep, x, y + 4, 150, 20);
                t.Yaz(r.Toplam > 0 ? Sure.Uzun(r.Toplam) : "kayıt yok", 14f, Kalinlik.Yari, r.Toplam > 0 ? Renk.Vurgu : Renk.Silik, x + 120, y + 4, w - 120, 20, Hiza.Sag);
                if (r.HalkaSayisi > 0) t.Yaz(r.HalkaSayisi + " halka", 12f, Kalinlik.Duz, Renk.Soluk, x, y + 24, w, 18);
                return;
            }

            DateTime d = secili;
            Gun g = D.Al(d);
            int sn = g == null ? 0 : g.Saniye;
            bool izinli = g != null && g.Izinli;
            t.Yaz(d.ToString("d MMMM dddd", Defter.Tr), 14f, Kalinlik.Yari, Renk.Murekkep, x, y + 4, 180, 20);
            string sag;
            Color sr = Renk.Silik;
            if (sn > 0) { sag = Sure.Uzun(sn); sr = Zincir.Halka(D, d) ? Renk.Vurgu : Renk.Murekkep; }
            else if (izinli) { sag = "izinli"; sr = Renk.Soluk; }
            else if (Zincir.ResmiTatil(d)) sag = "resmî tatil";
            else if (Zincir.Kacan(D, d, bugun)) { sag = Zincir.Kirildi(D, d, bugun) ? "zincir kırıldı" : "çizilmedi"; sr = Zincir.Kirildi(D, d, bugun) ? Renk.Uyari : Renk.Soluk; }
            else sag = "";
            t.Yaz(sag, 14f, Kalinlik.Yari, sr, x + 160, y + 4, w - 160, 20, Hiza.Sag);

            float ny = y + 26;
            GozGunu goz = P.Gd.Al(d);
            if (goz != null && goz.Dakikalar.Count > 0)
            {
                // O günün şeridi; basınca günün dökümü açılır.
                int b, s;
                GozCizim.Aralik(D, d, goz, out b, out s);
                GozCizim.Serit(t, goz, b, s, x, ny + 2, w, 11, "", Gorunum.YalnizKalip);
                t.Yaz("Günün dökümü", 12f, Kalinlik.Duz, t.Uzerinde("gundokum") ? Renk.Vurgu : Renk.Soluk, x, ny + 16, w - 20, 18);
                t.OkBasi(x + w - 5, ny + 25, 8, true, t.Uzerinde("gundokum") ? Renk.Vurgu : Renk.Soluk, 1.6f);
                t.Alan("gundokum", x, ny - 2, w, 38, delegate { P.GunRaporuAc(d); }, null);
                ny += 38;
            }
            if (izinli && Izin.KayitVar(D, P.Gd, d)) { KayitSil(t, d, ny); ny += 21; }
            else if (izinli)
            {
                DateTime don = Izin.Donus(D, d);
                if (don > bugun) { t.Yaz("İşe dönüş " + don.ToString("d MMMM dddd", Defter.Tr), 12.5f, Kalinlik.Duz, Renk.Soluk, x, ny, w, 18); ny += 23; }
            }
            else if (sn > 0 && !Zincir.Halka(D, d) && d < bugun) { t.Yaz("Hedef " + Sure.Uzun(D.HedefOf(d)) + " idi.", 12.5f, Kalinlik.Duz, Renk.Soluk, x, ny, w, 18); ny += 21; }
            IzinSatiri(t, d, bugun, Math.Min(ny + 1, 433));
            int toplam = Rapor.Hazirla(D, ay, true, bugun).Toplam;
            if (toplam > 0) t.Yaz((ay == Rapor.AyBasi(bugun) ? "Bu ay" : ay.ToString("MMMM", Defter.Tr)) + " " + Sure.Uzun(toplam), 12f, Kalinlik.Duz, Renk.Soluk, x + 160, 433, w - 160, 18, Hiza.Sag);
        }

        /// <summary>Günü izinli işaretlemek; işaretliyse kaç iş günü sürdüğü ve kaldırmak.</summary>
        void IzinSatiri(Tuval t, DateTime d, DateTime bugun, float y)
        {
            float x = 16;
            if (!Izin.Var(D, d))
            {
                if (Izin.Olur(D, d, bugun)) t.Bag("izin", "İzinli işaretle", 12f, Renk.Vurgu, x, y, Hiza.Sol, delegate { P.IzinSec(d, IzinKaydi.Izinli); });
                return;
            }
            DateTime? az = Izin.Uc(D, d, false), cok = Izin.Uc(D, d, true);
            if (D.Saniye(d) > 0)
            {
                float w = t.En("İzinli", 12.5f);     // üstte çizdiği süre yazıyor
                t.Yaz("İzinli", 12.5f, Kalinlik.Duz, Renk.Soluk, x, y, w + 2, 18);
                x += w + 10;
            }
            t.YuvarlakOk("izinaz", x + 5, y + 9, false, az != null, delegate { P.IzinSec(az.Value, IzinKaydi.Yok); }, "Bir gün az");
            t.Yaz(Izin.Say(D, d) + " gün", 12.5f, Kalinlik.Yari, Renk.Murekkep, x + 16, y, 44, 18, Hiza.Orta);
            t.YuvarlakOk("izincok", x + 71, y + 9, true, cok != null, delegate { P.IzinSec(cok.Value, IzinKaydi.Izinli); }, "Bir gün daha");
            t.Bag("izinkaldir", "Kaldır", 12f, Renk.Soluk, x + 94, y, Hiza.Sol, delegate { P.IzinSec(d, IzinKaydi.Yok); });
        }

        /// <summary>İzinli günde uzunca bir kayıt var: erken çıktığı gün olabilir, bilgisayarı başkası da kullanmış olabilir.</summary>
        void KayitSil(Tuval t, DateTime d, float y)
        {
            const float x = 16;
            if (!silSor) { t.Bag("kayitsil", "Bu kayıt benim değil", 12f, Renk.Soluk, x, y, Hiza.Sol, delegate { silSor = true; }); return; }
            float w = t.En("Silinsin mi?", 12f, Kalinlik.Yari);
            t.Yaz("Silinsin mi?", 12f, Kalinlik.Yari, Renk.Murekkep, x, y, w + 2, 18);
            w += 14 + t.Bag("silevet", "Evet", 12f, Renk.Uyari, x + w + 14, y, Hiza.Sol, delegate { silSor = false; P.IzinSec(d, IzinKaydi.KayitSilindi); });
            t.Bag("silhayir", "Hayır", 12f, Renk.Soluk, x + w + 16, y, Hiza.Sol, delegate { silSor = false; });
        }

        // ---------------------------------------------------------------- yıl
        void Yil(Tuval t, DateTime bugun)
        {
            const float px = 11, sutun = 98, satir = 86, y0 = 92;
            long toplam = 0;
            for (int m = 0; m < 12; m++)
            {
                DateTime a = new DateTime(ay.Year, m + 1, 1);
                float x = 18 + (m % 3) * sutun, y = y0 + (m / 3) * satir;
                int n = DateTime.DaysInMonth(a.Year, a.Month), bos = ((int)a.DayOfWeek + 6) % 7, at = 0;
                for (int i = 0; i < n; i++) at += D.Saniye(a.AddDays(i));
                toplam += at;
                string id = "ay" + m;
                bool u = t.Uzerinde(id), buAy = a.Year == bugun.Year && a.Month == bugun.Month;
                if (u) t.Kutu(x - 6, y - 4, 90, 85, 8, Renk.Kart);
                t.Yaz(a.ToString("MMM", Defter.Tr), 11.5f, Kalinlik.Yari, buAy ? Renk.Vurgu : Renk.Murekkep, x, y - 1, 36, 14);
                if (at > 0) t.Yaz(Sure.Toplam(at), 11f, Kalinlik.Duz, Renk.Soluk, x + 30, y - 1, 46, 14, Hiza.Sag);
                for (int i = 0; i < n; i++)
                {
                    DateTime d = a.AddDays(i);
                    int k = bos + i, sn = D.Saniye(d);
                    float cx = x + (k % 7) * px, cy = y + 15 + (k / 7) * px;
                    Color c;
                    if (Zincir.Halka(D, d)) c = Renk.Vurgu;
                    else if (sn > 0) c = Renk.Orta;
                    else if (Zincir.Kirildi(D, d, bugun)) c = Renk.UyariCizgi;
                    else c = Renk.Oluk;
                    bool izinli = sn == 0 && Izin.Var(D, d);
                    if (sn == 0 && (izinli || d.DayOfWeek == DayOfWeek.Sunday || d.DayOfWeek == DayOfWeek.Saturday || d > bugun)) c = Renk.Karistir(Renk.Oluk, Renk.Zemin, 0.45f);
                    t.Kutu(cx, cy, 9.4f, 9.4f, 2.4f, c);
                    if (izinli) t.Cerceve(cx, cy, 9.4f, 9.4f, 2.4f, Renk.Silik, 1.2f);
                    if (d == bugun) t.Cerceve(cx - 1, cy - 1, 11.4f, 11.4f, 3, Renk.Murekkep, 1.2f);
                }
                t.Alan(id, x - 6, y - 4, 90, 85, delegate { ay = a; yil = false; Depo.GozYukle(P.Gd, ay); }, a.ToString("MMMM", Defter.Tr));
            }
            t.Yaz("Toplam " + Sure.Toplam((int)Math.Min(int.MaxValue, toplam)), 12f, Kalinlik.Yari, Renk.Murekkep, 18, 436, 140, 18);
            int en = Zincir.EnUzun(D, bugun);
            t.Yaz("En uzun zincir " + en + " gün", 12f, Kalinlik.Duz, Renk.Soluk, 150, 436, 152, 18, Hiza.Sag);
        }
    }
}
