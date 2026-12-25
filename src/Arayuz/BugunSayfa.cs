using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Modelist
{
    internal sealed class Mesaj
    {
        public string Baslik, Metin;
        public Color Renk;
        public DateTime Bitis;
    }

    /// <summary>Ana ekran: bugünün halkası, gözün gördüğü, bütün günün şeridi, zincir. Hiçbir şey sorulmaz, yazılmaz; başka ne yapıldığı da görünmez.</summary>
    internal sealed class BugunSayfa : Sayfa
    {
        Mesaj mesaj;
        /// <summary>Şu an gösterilen haber (küçük bildirim de bunu gösterir).</summary>
        public Mesaj Haber { get { return mesaj; } }
        bool sifirSor;
        DateTime parlamaBasi;       // halka kapanınca kısa parlama

        public BugunSayfa(Pencere p) : base(p) { }

        // ---------------------------------------------------------------- mesajlar
        public void Soyle(string baslik, string metin, Color renk, int saniye)
        {
            mesaj = new Mesaj { Baslik = baslik, Metin = metin, Renk = renk, Bitis = Saat.Simdi.AddSeconds(saniye) };
        }

        public void MesajSil() { mesaj = null; }
        public void YeniGun() { mesaj = null; sifirSor = false; }
        public override void Acildi() { sifirSor = false; }

        public void HalkaKapandi()
        {
            int z = Zincir.Say(D, Saat.Bugun);
            parlamaBasi = Saat.Simdi;
            if (HedefPlani.Aliskanlik(D) == HedefPlani.AliskanlikGunu) Soyle(HedefPlani.AliskanlikGunu + ". halka. Artık alışkanlık.", "Zincir " + z + " gün.", Renk.Vurgu, 24 * 3600);
            else Soyle("Halka kapandı.", z == 1 ? "Zincirin ilk halkası." : "Zincir " + z + " gün.", Renk.Vurgu, 90);
        }

        /// <summary>Hafta başında değişen hedef; istenirse Ayarlar'dan değiştirilir.</summary>
        public void HedefSoyle()
        {
            string haber = D.HedefHaber, hedef = Sure.Uzun(D.HedefSn), baslik, metin;
            int onceki = D.HedefOnceki;
            Color renk = Renk.Vurgu;
            HedefPlani.Hafta h = HedefPlani.Say(D, Rapor.HaftaBasi(Saat.Bugun).AddDays(-7), Saat.Bugun);
            D.HedefHaber = "";
            if (haber == "ilk") { baslik = "Günlük hedefin " + hedef + "."; metin = "Tuttukça haftada " + HedefPlani.Adim + " dk artar, zorlanırsan iner."; }
            else if (D.HedefDk > onceki) { baslik = "Yeni hedefin " + hedef + "."; metin = "Geçen hafta " + h.Gun + " günde " + h.Kapanan + " halka kapattın."; }
            else
            {
                baslik = "Bu hafta hedefin " + hedef + ".";
                metin = h.Kapanan == 0 ? "Geçen hafta halka kapanmadı, önce düzen otursun." : "Geçen hafta " + h.Gun + " günde " + h.Kapanan + " halka, önce düzen otursun.";
                renk = Renk.Murekkep;
            }
            Soyle(baslik, metin, renk, 3600);
        }

        /// <summary>İnternette gezinme uzadı. Başkası görürse ele vermesin diye nerede ne kadar kaldığı yazmaz.</summary>
        public void IsineDon()
        {
            DateTime bugun = Saat.Bugun;
            int kalan = D.HedefOf(bugun) - D.Saniye(bugun);
            Soyle("İşine dön.", kalan > 0 ? "Halkaya " + Sure.Kalan(kalan) + " var." : "", Renk.Uyari, 60);
        }

        /// <param name="uzakSn">Kalıptan sonra bilgisayarda başka yerde geçen süre</param>
        public void Hatirlat(string kod, int uzakSn = 0)
        {
            DateTime bugun = Saat.Bugun;
            int z = Zincir.Say(D, bugun), sn = D.Saniye(bugun);
            string kalan = Sure.Kalan(Math.Max(0, D.HedefOf(bugun) - sn));
            const int birSaat = 3600;
            switch (kod)
            {
                case Hatirlatici.Sabah:
                    const string ilk = "Gerber'i aç, ilk çizgiyi çek.";
                    if (Zincir.Tehlikede(D, bugun)) Soyle("Bugün kapatırsan zincir kopmaz.", ilk, Renk.Uyari, birSaat);
                    else Soyle(z > 0 ? "Kalıp vakti. Zincir " + z + " gün." : "Kalıp vakti.", ilk, Renk.Vurgu, birSaat);
                    break;
                case Hatirlatici.Hala:
                    Soyle("Canın istemiyor olabilir.", "Sadece 10 dakika çiz, sonra karar ver.", Renk.Murekkep, birSaat);
                    break;
                case Hatirlatici.Uzak:
                    Soyle(sn == 0 ? "Bugün kalıba daha geçmedin." : uzakSn / 300 * 5 + " dakikadır kalıpta değilsin.",
                        "Halkaya " + kalan + " var.", Renk.Uyari, birSaat);
                    break;
                case Hatirlatici.Ogle:
                    Soyle("Öğle oldu, halkaya " + kalan + " var.", "Öğleden sonra tamamlayabilirsin.", Renk.Murekkep, birSaat);
                    break;
                case Hatirlatici.Devam:
                    DateTime b = Saat.Simdi.AddSeconds(D.HedefOf(bugun) - sn);
                    Soyle("Halkaya " + kalan + " var.", b.TimeOfDay < D.IsSonu && b.Date == bugun ? "Şimdi oturursan " + Sure.SaatteYazisi(b) + " kapanır." : "Yarım kalmasın, biraz daha çiz.", Renk.Vurgu, birSaat);
                    break;
                case Hatirlatici.Ikindi:
                    Soyle("Zincir bugün kopabilir.", kalan + " çizersen " + z + " günlük zincir durur.", Renk.Uyari, birSaat);
                    break;
            }
        }

        public void Tik(DateTime simdi)
        {
            if (mesaj != null && simdi > mesaj.Bitis) { mesaj = null; P.Invalidate(); }
            if (P.GozAcik || (simdi - parlamaBasi).TotalSeconds < 1.6) P.Invalidate();
        }

        // ---------------------------------------------------------------- çizim
        const float Cx = 160, Cy = 146, Cap = 75.5f, Kal = 13;

        public override void Ciz(Tuval t)
        {
            DateTime bugun = Saat.Bugun;
            if (P.GozAcik) GozCiz(t, bugun);
            else
            {
                HalkaCiz(t, bugun);
                OrtaAlan(t, bugun);
                GunSeridi(t, bugun);
            }
            ZincirKarti(t, bugun);
            Alt(t, bugun);
        }

        /// <summary>Önizlemede farenin yeri elle verilir.</summary>
        public Func<PointF> Fare;

        /// <summary>Kalıptan uzaklaşınca çıkan göz. Başkası görürse ele vermesin diye ne açıldığı yazmaz, yalnız geçen süre.</summary>
        void GozCiz(Tuval t, DateTime bugun)
        {
            PointF bakis;
            if (Fare != null) bakis = Fare();
            else
            {
                Point c = P.PointToScreen(new Point((int)(Cx * t.K), (int)(Cy * t.K))), f = Cursor.Position;
                bakis = new PointF((f.X - c.X) / t.K, (f.Y - c.Y) / t.K);
            }
            bool catik = P.KasCatik;
            t.Daire(Cx, Cy, 82, catik ? Renk.Karistir(Renk.UyariAcik, Renk.UyariCizgi, 0.45f) : Renk.UyariAcik);
            GozCizim.Buyuk(t, Cx, Cy + 9, 122, bakis, Saat.Simdi.TimeOfDay.TotalSeconds, Renk.Vurgu, catik);

            int bu = P.BuGidis;
            string ad = "Kalıp bekliyor", sure = (bu / 60) + ":" + (bu % 60).ToString("00");
            float aw = t.En(ad, 19f, Kalinlik.Yari) + 3, sw = t.En(sure, 19f, Kalinlik.Yari) + 3, bx = Cx - (aw + 8 + sw) / 2;
            t.Yaz(ad, 19f, Kalinlik.Yari, Renk.Uyari, bx, 233, aw, 26);
            t.Yaz(sure, 19f, Kalinlik.Yari, Renk.Murekkep, bx + aw + 8, 233, sw, 26);

            int kalan = Nobetci.IndirSn - bu;
            string kapanacak = P.Kapanacak;
            t.Yaz(kalan <= 0 ? "Seni bekliyorum." : kalan + " saniye sonra " + P.NeOlacak,
                12.5f, kapanacak != null ? Kalinlik.Yari : Kalinlik.Duz, kapanacak != null ? Renk.Uyari : Renk.Soluk, 24, 258, 272, 18, Hiza.Orta);
            t.Paragraf(GozSozu(bugun), 13f, Kalinlik.Yari, Renk.Murekkep, 24, 276, 272, 36, Hiza.Orta);

            const float x = 16, dy = 314, w = 288, h = 42;
            bool u = t.Uzerinde("kalibadon"), b = t.Basili("kalibadon");
            t.Kutu(x, dy, w, h, 11, b ? Renk.VurguKoyu : u ? Renk.VurguUzerinde : Renk.Vurgu);
            t.Yaz("Kalıba dön", 15.5f, Kalinlik.Yari, Color.White, x, dy - 1, w, h, Hiza.Orta);
            t.Alan("kalibadon", x, dy, w, h, P.KalibaDon);
        }

        /// <summary>Gözün sözü: azar değil, kaybedilecek şey.</summary>
        string GozSozu(DateTime bugun)
        {
            if (Zincir.Halka(D, bugun)) return "Halka tamam ama iş bitmedi.";
            int z = Zincir.Say(D, bugun);
            return z > 1 ? z + " günlük zincir seni bekliyor." : "Dön, gerisi gelir.";
        }

        void HalkaCiz(Tuval t, DateTime bugun)
        {
            int sn = P.BugunSn, hedef = D.HedefOf(bugun);
            bool kapandi = Zincir.Halka(D, bugun);
            float oran = Math.Min(1f, sn / (float)hedef);

            double p = (Saat.Simdi - parlamaBasi).TotalSeconds / 1.4;
            if (p >= 0 && p < 1)
                t.Cember(Cx, Cy, Cap + 5 + (float)p * 12, 3f * (float)(1 - p) + 0.3f, Renk.Karistir(Renk.HalkaBas, Renk.Zemin, (float)p));

            t.Cember(Cx, Cy, Cap, Kal, Renk.Oluk);
            if (oran > 0)
            {
                RectangleF r = t.R(Cx - Cap, Cy - Cap, 2 * Cap, 2 * Cap);
                RectangleF dis = RectangleF.Inflate(r, Kal * t.K, Kal * t.K);
                using (var f = new LinearGradientBrush(dis, Renk.HalkaBas, Renk.Vurgu, 60f))
                using (var kalem = new Pen(f, Kal * t.K) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    if (oran >= 0.999f) t.G.DrawEllipse(kalem, r);
                    else t.G.DrawArc(kalem, r, -90, Math.Max(0.5f, oran * 360));
                }
            }
            if (kapandi)
            {
                t.Daire(Cx, Cy - Cap, 14.5f, Renk.Zemin);
                t.Daire(Cx, Cy - Cap, 11.5f, Renk.Vurgu);
                t.Tik(Cx, Cy - Cap, 10, Color.White, 2.2f);
            }

            bool izinli = Izinli(bugun);
            if (izinli && sn == 0) t.Yaz("İzinli", 28f, Kalinlik.Yari, Renk.Soluk, Cx - 68, 115, 136, 40, Hiza.Orta);
            else t.Yaz(Sure.Kronometre(sn), 34f, Kalinlik.Yari, sn == 0 ? Renk.Silik : Renk.Murekkep, Cx - 68, 113, 136, 44, Hiza.Orta);
            if (izinli && !kapandi) { t.Yaz(sn == 0 ? "bugün sayılmıyor" : "izinli, sayılmıyor", 12f, Kalinlik.Duz, Renk.Soluk, Cx - 62, 156, 124, 18, Hiza.Orta); return; }
            string alt = kapandi ? "halka tamam" : sn == 0 ? "hedef " + Sure.Uzun(hedef) : Sure.Kalan(hedef - sn) + " kaldı";
            t.Yaz(alt, 12f, kapandi ? Kalinlik.Yari : Kalinlik.Duz, kapandi || (sn == 0 && t.Uzerinde("hedef")) ? Renk.Vurgu : Renk.Soluk, Cx - 62, 156, 124, 18, Hiza.Orta);
            if (sn == 0) t.Alan("hedef", Cx - 45, 154, 90, 22, P.AyarAc, "Hedefi değiştir");
            if (kapandi && sn - hedef >= 60) t.Yaz("+" + Sure.Uzun(sn - hedef), 11.5f, Kalinlik.Duz, Renk.Soluk, Cx - 50, 173, 100, 16, Hiza.Orta);
        }

        bool Izinli(DateTime bugun) { return Izin.Var(D, bugun) && P.Deneme == null; }

        // ---------------------------------------------------------------- halkanın altı
        void OrtaAlan(Tuval t, DateTime bugun)
        {
            if (mesaj != null)
            {
                Durum(t, mesaj.Baslik, mesaj.Metin, mesaj.Renk);
                t.Alan("mesajkapat", 288, 236, 22, 22, delegate { mesaj = null; }, "Kapat");
                Color c = t.Uzerinde("mesajkapat") ? Renk.Murekkep : Renk.Silik;
                t.Cizgi(c, 1.4f, 296, 244, 302, 250);
                t.Cizgi(c, 1.4f, 302, 244, 296, 250);
                return;
            }

            if (Izinli(bugun))
            {
                Durum(t, "İşe dönüş " + Izin.Donus(D, bugun).ToString("d MMMM dddd", Defter.Tr), "", Renk.Murekkep);
                t.Bag("isteyim", "İşteyim, saymaya başla", 12.5f, Renk.Vurgu, Cx, 272, Hiza.Orta, delegate { P.IzinSec(bugun, IzinKaydi.Yok); });
                return;
            }

            DateTime simdi = Saat.Simdi;
            int sn = P.BugunSn, kalan = D.HedefOf(bugun) - sn;
            bool halka = Zincir.Halka(D, bugun);
            string var = halka ? "" : "Halkaya " + Sure.Kalan(kalan) + " var.";
            // Şimdi sürerse halkanın kapanacağı saat (öğle arası düşülmez, bir tahmindir)
            DateTime b = simdi.AddSeconds(kalan);
            string kapanir = !halka && b.Date == bugun && b.TimeOfDay < D.IsSonu ? "alka " + Sure.SaatteYazisi(b) + " kapanır." : "";

            if (P.Kalipta) Durum(t, "Kalıptasın", kapanir.Length > 0 ? "H" + kapanir : var, Renk.Vurgu, true);
            else if (!Zincir.Zorunlu(D, bugun)) Durum(t, "Bugün iş günü değil.", "Çizersen o da halka olur.", Renk.Murekkep);
            else if (P.OgleArasi(simdi)) Durum(t, "Öğle arası", var, Renk.Soluk);
            else if (simdi.TimeOfDay >= D.IsSonu) Durum(t, "İş bitti", halka ? "Eline sağlık." : var, Renk.Soluk);
            else if (halka) Durum(t, "Bugünkü kalıp tamam", "Göz yine seni izliyor.", Renk.Vurgu, true);
            else if (sn > 0) Durum(t, "Kalıpta değilsin", kapanir.Length > 0 ? "Şimdi dönersen h" + kapanir : var, Renk.Murekkep, true);
            else if (Zincir.Tehlikede(D, bugun)) Durum(t, "Dün halka açık kaldı.", "Bugün kapatırsan zincir kopmaz.", Renk.Uyari);
            else if (Zincir.Say(D, bugun) == 0 && D.ToplamSaniye > 0) Durum(t, "Zincir kırıldı. Olur.", "Çizdiğin " + Sure.Toplam(D.ToplamSaniye) + " duruyor. Bugün yeni zincir.", Renk.Murekkep);
            else Durum(t, "Otur, ilk çizgiyi çek.", "Gerisi gelir.", Renk.Murekkep);
        }

        /// <summary>Halkanın altındaki tek yazı yeri: başlık (isteğe göre yanında küçük göz) ve altında bir cümle.</summary>
        static void Durum(Tuval t, string baslik, string metin, Color renk, bool goz = false)
        {
            float w = Math.Min(t.En(baslik, 14.5f, Kalinlik.Yari) + 3, 256), x = Cx - (w + (goz ? 27 : 0)) / 2;
            if (goz) GozCizim.Kucuk(t, x + 10, 257, 20, renk);
            t.Yaz(baslik, 14.5f, Kalinlik.Yari, renk, x + (goz ? 27 : 0), 246, w, 22);
            if (metin.Length > 0) t.Paragraf(metin, 12.5f, Kalinlik.Duz, Renk.Soluk, 24, 270, 272, 36, Hiza.Orta);
        }

        // ---------------------------------------------------------------- günün şeridi
        static readonly GozGunu BosGun = new GozGunu();

        /// <summary>Bütün gün: kalıp koyu, gerisi sönük. Başka ne yapıldığı ayırt edilmez; basınca günün dökümü açılır.</summary>
        void GunSeridi(Tuval t, DateTime bugun)
        {
            const float x = 16, y = 319, w = 288, h = 21;
            GozGunu g = P.Gd.Al(bugun) ?? BosGun;
            int bas, son;
            GozCizim.Aralik(D, bugun, g, out bas, out son);
            GozCizim.Serit(t, g, bas, son, x, y, w, h, "", Gorunum.YalnizKalip);
            GozCizim.Saatler(t, bas, son, x, y + h + 2, w);
            int simdi = (int)Saat.Simdi.TimeOfDay.TotalMinutes;
            if (simdi > bas && simdi < son)
            {
                float nx = x + w * (simdi - bas) / (son - bas);
                t.Cizgi(Renk.Murekkep, 1.6f, nx, y - 4, nx, y + h);
            }
            t.Alan("gunserit", x, y - 4, w, h + 20, delegate { P.GunRaporuAc(bugun); }, "Günün dökümü");
        }

        // ---------------------------------------------------------------- zincir
        void ZincirKarti(Tuval t, DateTime bugun)
        {
            const float x = 16, y = 366, w = 288, h = 58;
            t.Kutu(x, y, w, h, 11, Renk.Kart);
            t.Cerceve(x, y, w, h, 11, Renk.Kenar);
            int z = Zincir.Say(D, bugun), en = Zincir.EnUzun(D, bugun);
            bool tehlike = Zincir.Tehlikede(D, bugun);
            string s = z.ToString();
            float nw = t.En(s, 27f, Kalinlik.Yari);
            t.Yaz(s, 27f, Kalinlik.Yari, z == 0 ? Renk.Silik : tehlike ? Renk.Uyari : Renk.Vurgu, x + 14, y, nw + 4, h - 1);
            float lx = x + 14 + nw + 8;
            t.Yaz("günlük zincir", 12f, Kalinlik.Yari, Renk.Murekkep, lx, y + 13, 90, 16);
            int al = HedefPlani.Aliskanlik(D);
            t.Yaz(al == 0 ? "her gün bir halka" : al < HedefPlani.AliskanlikGunu ? "alışkanlık " + al + "/" + HedefPlani.AliskanlikGunu : en > z ? "en uzun " + en : "en uzun zincirin",
                11.5f, Kalinlik.Duz, Renk.Soluk, lx, y + 29, 96, 16);
            if (al > 0 && al < HedefPlani.AliskanlikGunu)
                t.Alan("aliskanlik", x + 8, y + 6, lx + 88 - x, h - 12, null, "Yeni bir alışkanlığın oturması ortalama 66 gün sürüyor (kişiye göre 18 ile 254 arası). Bir gün kaçırmak bozmuyor, sayı geri gitmez.");

            var gunler = new List<DateTime>();
            DateTime pzt = Rapor.HaftaBasi(bugun);
            for (int i = 0; i < 7; i++)
            {
                DateTime g = pzt.AddDays(i);
                bool hs = g.DayOfWeek == DayOfWeek.Sunday || (g.DayOfWeek == DayOfWeek.Saturday && !D.Cumartesi);
                if (!hs || D.Saniye(g) > 0 || g == bugun) gunler.Add(g);
            }
            ZincirCizim.Hafta(t, D, gunler, bugun, x + w - 12, y + 13);
        }

        // ---------------------------------------------------------------- en alt satır
        void Alt(Tuval t, DateTime bugun)
        {
            const float y = 433;
            if (P.Deneme != null) return;
            if (P.GozAcik) return;
            if (sifirSor)
            {
                const string s = "Bugün silinsin mi?";
                t.Yaz(s, 12f, Kalinlik.Yari, Renk.Murekkep, 18, y, 130, 18);
                float x = 18 + t.En(s, 12f, Kalinlik.Yari) + 14;
                x += t.Bag("sifirevet", "Evet", 12f, Renk.Uyari, x, y, Hiza.Sol, delegate
                {
                    P.GunuSifirla();
                    sifirSor = false;
                    mesaj = null;
                    P.Degisti();
                }) + 16;
                t.Bag("sifirhayir", "Hayır", 12f, Renk.Soluk, x, y, Hiza.Sol, delegate { sifirSor = false; });
                return;
            }
            Gun g = D.Al(bugun);
            if ((g != null && g.Saniye > 0) || P.Gd.Al(bugun) != null)
                t.Bag("sifirla", "Günü sıfırla", 12f, Renk.Soluk, 18, y, Hiza.Sol, delegate { sifirSor = true; });

            Rapor r = Rapor.Hazirla(D, Rapor.HaftaBasi(bugun), false, bugun);
            if (r.Gidis == Gidis.KayitYok) return;
            Color c = RaporSayfa.GidisRengi(r);
            t.Gidis(297, y + 9, 10, r.Yon, c, 1.8f);
            t.Bag("gidis", r.Baslik, 12f, c, 286, y, Hiza.Sag, P.RaporAc);
        }
    }

    /// <summary>İç içe geçen halkalar.</summary>
    internal static class ZincirCizim
    {
        static readonly string[] Harf = { "P", "S", "Ç", "P", "C", "C", "P" };

        /// <summary>Haftanın günleri, sağa dayalı. Kapanan gün dolu, bugün çizildiği kadar dolu, izinli gün ince, kaçan gün kesik çizgi.</summary>
        public static void Hafta(Tuval t, Defter d, List<DateTime> gunler, DateTime bugun, float sag, float y)
        {
            int n = gunler.Count;
            float w = n <= 5 ? 32 : n == 6 ? 28 : 25, h = 18, ust = 8, k = 4.2f;
            float adim = w - ust, x0 = sag - (w + (n - 1) * adim);
            for (int i = 0; i < n; i++) Halka(t, d, gunler[i], bugun, x0 + i * adim, y, w, h, k, false);
            // Zincir görünümü: her halka bir sonrakinin altından geçsin diye sağ alt yarısı yeniden çizilir.
            for (int i = 0; i < n - 1; i++)
            {
                float x = x0 + i * adim;
                GraphicsState s = t.G.Save();
                t.G.SetClip(t.R(x + w - ust - 1, y + h / 2, ust + 2, h / 2 + 2));
                Halka(t, d, gunler[i], bugun, x, y, w, h, k, true);
                t.G.Restore(s);
            }
            for (int i = 0; i < n; i++)
            {
                bool b = gunler[i] == bugun;
                t.Yaz(Harf[((int)gunler[i].DayOfWeek + 6) % 7], 10.5f, b ? Kalinlik.Yari : Kalinlik.Duz, b ? Renk.Murekkep : Renk.Soluk, x0 + i * adim, y + h + 2, w, 14, Hiza.Orta);
            }
        }

        static void Halka(Tuval t, Defter d, DateTime g, DateTime bugun, float x, float y, float w, float h, float k, bool yalnizCizgi)
        {
            bool kapali = Zincir.Halka(d, g), kacan = Zincir.Kacan(d, g, bugun);
            float oran = kapali ? 1 : Math.Min(1f, d.Saniye(g) / (float)d.HedefOf(g));
            if (!yalnizCizgi || kapali) t.Cerceve(x - 1.3f, y - 1.3f, w + 2.6f, h + 2.6f, (h + 2.6f) / 2, Renk.Kart, k + 2.6f);
            if (kacan && oran == 0) { t.Cerceve(x + 0.8f, y + 0.8f, w - 1.6f, h - 1.6f, h / 2 - 0.8f, Renk.Silik, 1.4f, true); return; }
            // İzinli gün boş ama zinciri koparmaz: ince halka
            if (oran == 0 && Izin.Var(d, g)) { t.Cerceve(x + 0.6f, y + 0.6f, w - 1.2f, h - 1.2f, h / 2 - 0.6f, Renk.Vurgu, 1.4f); return; }
            t.Cerceve(x, y, w, h, h / 2, kapali ? Renk.Vurgu : Renk.Oluk, k);
            if (kapali || oran <= 0) return;
            GraphicsState s = t.G.Save();
            t.G.IntersectClip(t.R(x, y - 1, w * oran, h + 2));
            t.Cerceve(x, y, w, h, h / 2, g == bugun ? Renk.HalkaBas : Renk.Orta, k);
            t.G.Restore(s);
        }
    }
}
