using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Modelist
{
    /// <summary>Ana ekran: bugünün halkası, Başlat / Bitir, zincir.</summary>
    internal sealed class BugunSayfa : Sayfa
    {
        sealed class Mesaj
        {
            public string Baslik, Metin, Eylem;
            public Color Renk;
            public Action Is;
            public DateTime Bitis;
        }

        Mesaj mesaj;
        bool sifirSor;
        DateTime parlamaBasi;       // halka kapanınca kısa parlama

        public BugunSayfa(Pencere p) : base(p) { }

        // ---------------------------------------------------------------- mesajlar
        public void Soyle(string baslik, string metin, Color renk, int saniye, string eylem = null, Action isi = null)
        {
            mesaj = new Mesaj { Baslik = baslik, Metin = metin, Renk = renk, Bitis = Saat.Simdi.AddSeconds(saniye), Eylem = eylem, Is = isi };
        }

        public void Basladi() { mesaj = null; sifirSor = false; }
        public void Durdu() { mesaj = null; sifirSor = false; }
        public void YeniGun() { mesaj = null; sifirSor = false; }
        public override void Acildi() { sifirSor = false; }

        public void HalkaKapandi()
        {
            int z = Zincir.Say(D, Saat.Bugun);
            parlamaBasi = Saat.Simdi;
            if (HedefPlani.Aliskanlik(D) == HedefPlani.AliskanlikGunu) Soyle(HedefPlani.AliskanlikGunu + ". halka. Artık alışkanlık.", "Zincir " + z + " gün.", Renk.Vurgu, 24 * 3600);
            else Soyle("Halka kapandı.", z == 1 ? "Zincirin ilk halkası." : "Zincir " + z + " gün.", Renk.Vurgu, 90);
        }

        /// <summary>Hafta başında değişen hedef; istemezse eskisi kalır.</summary>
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
            Soyle(baslik, metin, renk, 3600, onceki > 0 ? Sure.Uzun(onceki * 60) + " kalsın" : null, delegate
            {
                HedefPlani.Sec(D, onceki, Saat.Bugun);
                mesaj = null;
                P.Degisti();
            });
        }

        public void AradanDondu()
        {
            int ara = P.Kr.SayilmayanAra;
            Soyle(Sure.Uzun(ara) + " ara sayılmadı.", "Bilgisayara dokunmadın. Kâğıtta çalıştıysan say.", Renk.Murekkep, 180, "Say",
                delegate { P.Kr.ArayiSay(Saat.Simdi); mesaj = null; P.Degisti(); });
        }

        public void KendiDurdu(DateTime saat)
        {
            Soyle("Kronometre " + Sure.SaatteYazisi(saat) + " durdu.", "Uzun süre başında yoktun, sonrası sayılmadı.", Renk.Murekkep, 24 * 3600);
        }

        public void Hatirlat(string kod)
        {
            DateTime bugun = Saat.Bugun;
            int z = Zincir.Say(D, bugun);
            string kalan = Sure.Kalan(Math.Max(0, D.HedefOf(bugun) - D.Saniye(bugun))), not = Zincir.KaldiginYer(D, bugun);
            const int birSaat = 3600;
            switch (kod)
            {
                case Hatirlatici.Sabah:
                    // Dün akşam yazılan başlangıç yeri tam bu anda görünsün: "saat gelince şuradan başlayacağım".
                    string nereden = not.Length > 0 ? "Kaldığın yer: " + not : "Başlat'a bas, ilk çizgiyi çek.";
                    if (Zincir.Tehlikede(D, bugun)) Soyle("Bugün kapatırsan zincir kopmaz.", nereden, Renk.Uyari, birSaat);
                    else Soyle(z > 0 ? "Kalıp vakti. Zincir " + z + " gün." : "Kalıp vakti.", nereden, Renk.Vurgu, birSaat);
                    break;
                case Hatirlatici.Hala:
                    Soyle("Canın istemiyor olabilir.", "Sadece 10 dakika çiz, sonra karar ver.", Renk.Murekkep, birSaat);
                    break;
                case Hatirlatici.Ogle:
                    if (!D.Calisiyor) Soyle("Öğle oldu, halkaya " + kalan + " var.", "Öğleden sonra tamamlayabilirsin.", Renk.Murekkep, birSaat);
                    else Soyle("Öğle oldu.", (Zincir.Halka(D, bugun) ? "Halka tamam. " : "Halkaya " + kalan + " var. ") + "Ara veriyorsan Bitir'e bas.", Renk.Murekkep, birSaat);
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
            if (P.GozAcik && P.OyalanmaYeri != null) GozCiz(t, bugun);
            else
            {
                HalkaCiz(t, bugun);
                OrtaAlan(t, bugun);
                AnaDugme(t, bugun);
            }
            ZincirKarti(t, bugun);
            Alt(t, bugun);
        }

        /// <summary>Önizlemede farenin yeri elle verilir.</summary>
        public Func<PointF> Fare;

        /// <summary>Oyalanma ekranı: seni izleyen göz, nerede olduğun ve bugün orada geçen süre.</summary>
        void GozCiz(Tuval t, DateTime bugun)
        {
            Yer yer = P.OyalanmaYeri;
            GozGunu g = P.Gd.Al(bugun);
            int sn = 0;
            if (g != null) foreach (YerSuresi y in g.Yerler) if (y.Ad == yer.Ad && y.Site == yer.Site) sn = y.Saniye;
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

            // Yer ve akan süre
            int bu = P.BuGidis;
            string ad = yer.Ad, sure = (bu / 60) + ":" + (bu % 60).ToString("00");
            float aw = Math.Min(190, t.En(ad, 19f, Kalinlik.Yari) + 3), sw = t.En(sure, 19f, Kalinlik.Yari) + 3, bx = Cx - (aw + 8 + sw) / 2;
            t.Yaz(ad, 19f, Kalinlik.Yari, Renk.Uyari, bx, 233, aw, 26);
            t.Yaz(sure, 19f, Kalinlik.Yari, Renk.Murekkep, bx + aw + 8, 233, sw, 26);

            int kalan = Nobetci.IndirSn - bu;
            string alt = D.Indir && kalan > 0 ? kalan + " saniye sonra siteyi indireceğim." : sn >= 60 ? "Bugün toplam " + Sure.Uzun(sn) + "." : "Rapora yazılıyor.";
            t.Yaz(alt, 12.5f, Kalinlik.Duz, Renk.Soluk, 24, 258, 272, 18, Hiza.Orta);
            t.Paragraf(GozSozu(bugun), 13f, Kalinlik.Yari, Renk.Murekkep, 24, 276, 272, 36, Hiza.Orta);

            const float x = 16, dy = 314, w = 288, h = 42;
            bool u = t.Uzerinde("kalibadon"), b = t.Basili("kalibadon");
            t.Kutu(x, dy, w, h, 11, b ? Renk.VurguKoyu : u ? Renk.VurguUzerinde : Renk.Vurgu);
            t.Yaz("Kalıba dön", 15.5f, Kalinlik.Yari, Color.White, x, dy - 1, w, h, Hiza.Orta);
            t.Alan("kalibadon", x, dy, w, h, P.KalibaDon);
        }

        /// <summary>Gözün sözü: kendi yazdığı cümle; yoksa kaybettiği şey. Kişiye değil, geçen süreye söylenir.</summary>
        string GozSozu(DateTime bugun)
        {
            if (D.Soz.Length > 0) return "“" + D.Soz + "”";
            int z = Zincir.Say(D, bugun);
            return z > 1 && !Zincir.Halka(D, bugun) ? z + " günlük zincir seni bekliyor." : "Patron arkanda, rapora yazılıyor.";
        }

        void HalkaCiz(Tuval t, DateTime bugun)
        {
            int sn = D.Saniye(bugun), hedef = D.HedefOf(bugun);
            bool kapandi = Zincir.Halka(D, bugun), arada = D.Calisiyor && (P.Kr.Arada || DisaridaMi());
            float oran = Math.Min(1f, sn / (float)hedef);

            double p = (Saat.Simdi - parlamaBasi).TotalSeconds / 1.4;
            if (p >= 0 && p < 1)
                t.Cember(Cx, Cy, Cap + 5 + (float)p * 12, 3f * (float)(1 - p) + 0.3f, Renk.Karistir(Renk.HalkaBas, Renk.Zemin, (float)p));

            t.Cember(Cx, Cy, Cap, Kal, Renk.Oluk);
            if (oran > 0)
            {
                RectangleF r = t.R(Cx - Cap, Cy - Cap, 2 * Cap, 2 * Cap);
                RectangleF dis = RectangleF.Inflate(r, Kal * t.K, Kal * t.K);
                using (var f = new LinearGradientBrush(dis, arada ? Renk.Silik : Renk.HalkaBas, arada ? Renk.Silik : Renk.Vurgu, 60f))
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

            ModelSatiri(t);

            t.Yaz(Sure.Kronometre(sn), 34f, Kalinlik.Yari, sn == 0 && !D.Calisiyor ? Renk.Silik : arada ? Renk.Soluk : Renk.Murekkep, Cx - 68, 122, 136, 44, Hiza.Orta);

            string alt;
            Color c = Renk.Soluk;
            if (arada) { alt = P.Kr.Arada ? "ara, sayılmıyor" : "durdu"; c = Renk.Uyari; }
            else if (kapandi) { alt = "halka tamam"; c = Renk.Vurgu; }
            else if (sn == 0 && !D.Calisiyor) alt = "hedef " + Sure.Uzun(hedef);
            else alt = Sure.Kalan(hedef - sn) + " kaldı";
            bool hedefYazisi = sn == 0 && !D.Calisiyor && !arada;
            t.Yaz(alt, 12f, kapandi ? Kalinlik.Yari : Kalinlik.Duz, hedefYazisi && t.Uzerinde("hedef") ? Renk.Vurgu : c, Cx - 62, 165, 124, 18, Hiza.Orta);
            if (hedefYazisi) t.Alan("hedef", Cx - 45, 163, 90, 22, P.AyarAc, "Hedefi değiştir");
            if (kapandi && !arada && sn - hedef >= 60) t.Yaz("+" + Sure.Uzun(sn - hedef), 11.5f, Kalinlik.Duz, Renk.Soluk, Cx - 50, 181, 100, 16, Hiza.Orta);
        }

        /// <summary>Beş saniyeden uzun süredir kalıptan başka yerde (kısa geçişlerde ekran oynamasın).</summary>
        bool DisaridaMi()
        {
            DateTime? d = P.Disarida;
            return d != null && (Saat.Simdi - d.Value).TotalSeconds >= 5;
        }

        /// <summary>Küçük göz ve şu an nerede olduğun.</summary>
        void NeredeSatiri(Tuval t, float y)
        {
            if (P.Simdiki == null) return;
            bool kalip = P.Simdiki.Tur == Tur.Kalip;
            Color c = kalip ? Renk.Vurgu : Tur.Oyalandi(P.Simdiki.Tur) ? Renk.Uyari : Renk.Soluk;
            float w = Math.Min(200, t.En(P.Simdiki.Ad, 13f, Kalinlik.Yari) + 3), x = Cx - (w + 25) / 2;
            GozCizim.Kucuk(t, x + 9, y + 10, 18, c);
            t.Yaz(P.Simdiki.Ad, 13f, Kalinlik.Yari, c, x + 25, y, w, 20);
        }

        /// <summary>Halkanın içinde: "○ ELBİSE-24". Yuvarlağa basınca model biter, ada basınca değişir.</summary>
        void ModelSatiri(Tuval t)
        {
            const float y = 102, h = 20;
            if (P.Yazilan == "model")
            {
                t.Kutu(Cx - 56, y - 1, 112, h + 4, 6, Renk.Kart);
                t.Cerceve(Cx - 56, y - 1, 112, h + 4, 6, Renk.Vurgu, 1.2f);
                return;
            }
            if (D.Model.Length == 0)
            {
                bool u = t.Uzerinde("model");
                t.Yaz("model adı yaz", 12f, Kalinlik.Duz, u ? Renk.Vurgu : Renk.Soluk, Cx - 56, y, 112, h, Hiza.Orta);
                t.Alan("model", Cx - 50, y - 3, 100, h + 6, ModelYaz);
                return;
            }
            const float d = 14;
            float w = Math.Min(t.En(D.Model, 12.5f, Kalinlik.Yari) + 3, 86), x = Cx - (d + 5 + w) / 2;
            bool ub = t.Uzerinde("modelbitti");
            t.Cember(x + d / 2, y + h / 2, d / 2 - 0.8f, 1.5f, ub ? Renk.Vurgu : Renk.Silik);
            if (ub) t.Tik(x + d / 2, y + h / 2, 6.5f, Renk.Vurgu, 1.6f);
            t.Yaz(D.Model, 12.5f, Kalinlik.Yari, t.Uzerinde("model") ? Renk.Vurgu : Renk.Murekkep, x + d + 5, y, w, h);
            t.Alan("model", x + d + 3, y - 3, w + 6, h + 6, ModelYaz, D.Model + ": " + Sure.Uzun(D.ModelSaniye) + ". Adını değiştir");
            t.Alan("modelbitti", x - 5, y - 4, d + 8, h + 8, ModelBitti, "Model bitti");
        }

        void ModelYaz()
        {
            P.Yazdir("model", Cx - 50, 101, 100, 24, D.Model, "ör. ELBİSE-24", 40, HorizontalAlignment.Center, Renk.Kart, delegate (string s)
            {
                if (s.Length == 0) { D.Model = ""; return; }
                // Ad ilk kez yazılıyorsa bugün çizilen süre de o modelindir.
                if (D.Model.Length == 0 && D.ModelSaniye == 0 && !BugunBittiMi()) D.ModelSaniye = D.Saniye(Saat.Bugun);
                D.Model = s;
            }, null);
        }

        bool BugunBittiMi()
        {
            foreach (BitenModel b in D.Bitenler) if (b.Tarih == Saat.Bugun) return true;
            return false;
        }

        void ModelBitti()
        {
            BitenModel onceki = D.Bitenler.Count > 0 ? D.Bitenler[D.Bitenler.Count - 1] : null;
            BitenModel b = P.Kr.ModelBitti(Saat.Simdi);
            if (b == null) return;
            string metin = b.Saniye < 60 ? "" : Sure.Uzun(b.Saniye) + " sürdü.";
            if (onceki != null && b.Saniye >= 60 && onceki.Saniye - b.Saniye >= 60) metin = Sure.Uzun(b.Saniye) + ". Öncekinden " + Sure.Uzun(onceki.Saniye - b.Saniye) + " kısa.";
            Soyle(b.Ad + " bitti.", metin, Renk.Vurgu, 60, "Geri al", delegate
            {
                D.Bitenler.Remove(b);
                D.ModelSaniye += b.Saniye;
                D.Model = b.Ad;
                mesaj = null;
                P.Degisti();
            });
            P.Degisti();
        }

        // ---------------------------------------------------------------- halkanın altı
        void OrtaAlan(Tuval t, DateTime bugun)
        {
            const float x = 24, w = 272, y = 240;
            if (mesaj != null)
            {
                Mesaj m = mesaj;
                t.Yaz(m.Baslik, 14f, Kalinlik.Yari, m.Renk, x, y, w, 20, Hiza.Orta);
                float ey = y + 21;
                if (m.Metin.Length > 0)
                {
                    float b = Math.Min(33, t.Boy(m.Metin, 12f, w));
                    t.Paragraf(m.Metin, 12f, Kalinlik.Duz, Renk.Soluk, x, ey, w, 34, Hiza.Orta);
                    ey += b + 2;
                }
                if (m.Eylem != null) t.Bag("eylem", m.Eylem, 12.5f, Renk.Vurgu, Cx, Math.Min(ey, 288), Hiza.Orta, m.Is);
                t.Alan("mesajkapat", 288, y - 4, 22, 22, delegate { mesaj = null; }, "Kapat");
                Color c = t.Uzerinde("mesajkapat") ? Renk.Murekkep : Renk.Silik;
                t.Cizgi(c, 1.4f, 296, y + 4, 302, y + 10);
                t.Cizgi(c, 1.4f, 302, y + 4, 296, y + 10);
                return;
            }

            Gun g = D.Al(bugun);
            int sn = g == null ? 0 : g.Saniye;
            if (!D.Calisiyor && sn > 0)
            {
                Kutucuk(t, "ogrendim", "Bugün ne öğrendin?", g.Ogrendim, 240, s => D.AlYadaAc(bugun).Ogrendim = s,
                    delegate { YaziAc("nereden", SonrakiSoru(), D.AlYadaAc(bugun).Nereden, 274, s => D.AlYadaAc(bugun).Nereden = s, null); });
                Kutucuk(t, "nereden", SonrakiSoru(), g.Nereden, 274, s => D.AlYadaAc(bugun).Nereden = s, null);
                return;
            }

            string not = Zincir.KaldiginYer(D, bugun);
            if (D.Calisiyor)
            {
                if (P.Kr.Arada) { t.Yaz("Dokununca kaldığı yerden sürer.", 12f, Kalinlik.Duz, Renk.Soluk, x, 258, w, 20, Hiza.Orta); return; }
                if (DisaridaMi())
                {
                    NeredeSatiri(t, 246);
                    t.Yaz("Kalıba dönünce süre devam eder.", 12.5f, Kalinlik.Duz, Renk.Soluk, x, 268, w, 20, Hiza.Orta);
                    return;
                }
                string kapanis = "";
                if (!Zincir.Halka(D, bugun))
                {
                    DateTime b = Saat.Simdi.AddSeconds(D.HedefOf(bugun) - sn);
                    if (b.Date == bugun) kapanis = "Halka " + Sure.SaatteYazisi(b) + " kapanır.";
                }
                if (not.Length > 0 && sn < 45 * 60) NotYaz(t, not, kapanis);     // ilk 45 dakika; sonra zaten başka yerdesin
                else if (P.Simdiki == null) t.Yaz(kapanis, 13f, Kalinlik.Duz, Renk.Soluk, x, 258, w, 20, Hiza.Orta);
                else
                {
                    NeredeSatiri(t, kapanis.Length > 0 ? 246 : 256);
                    t.Yaz(kapanis, 12.5f, Kalinlik.Duz, Renk.Soluk, x, 268, w, 20, Hiza.Orta);
                }
                return;
            }

            string baslik, metin;
            Color renk = Renk.Murekkep;
            if (Zincir.Tehlikede(D, bugun)) { baslik = "Dün halka açık kaldı."; metin = "Bugün kapatırsan zincir kopmaz."; renk = Renk.Uyari; }
            else if (!Zincir.Zorunlu(D, bugun)) { baslik = "Bugün iş günü değil."; metin = "Çizersen o da halka olur."; }
            else if (Zincir.Say(D, bugun) == 0 && D.ToplamSaniye > 0) { baslik = "Zincir kırıldı. Olur."; metin = "Çizdiğin " + Sure.Toplam(D.ToplamSaniye) + " duruyor. Bugün yeni zincir."; }
            else { baslik = "Otur, ilk çizgiyi çek."; metin = "Gerisi gelir."; }

            if (not.Length > 0) NotYaz(t, not, renk == Renk.Uyari ? "Dün açık kaldı. Bugün kapatırsan zincir kopmaz." : "");
            else
            {
                t.Yaz(baslik, 14f, Kalinlik.Yari, renk, x, 246, w, 22, Hiza.Orta);
                t.Yaz(metin, 12.5f, Kalinlik.Duz, Renk.Soluk, x, 268, w, 20, Hiza.Orta);
            }
        }

        /// <summary>Gün içinde ara verirken de nereden devam edeceğini yazmak, araya giren işte aklın kalıpta kalmasını azaltır.</summary>
        static string SonrakiSoru()
        {
            if (Saat.Simdi.Hour < 15) return "Dönünce nereden devam edeceksin?";
            return (Saat.Simdi.DayOfWeek == DayOfWeek.Friday ? "Pazartesi" : "Yarın") + " nereden başlayacaksın?";
        }

        void NotYaz(Tuval t, string not, string ek)
        {
            const float x = 24, w = 272;
            bool uyari = ek.StartsWith("Dün", StringComparison.Ordinal);
            float y = ek.Length > 0 ? 238 : 246;
            t.Yaz("Kaldığın yer", 11.5f, Kalinlik.Duz, Renk.Soluk, x, y, w, 16, Hiza.Orta);
            float tam = t.Boy(not, 13.5f, w, Kalinlik.Yari), b = Math.Min(37, tam);
            t.Paragraf(not, 13.5f, Kalinlik.Yari, Renk.Murekkep, x, y + 16, w, 38, Hiza.Orta);
            if (tam > 38) t.Alan("not", x, y, w, 54, null, not);     // sığmayan notun tamamı üzerine gelince
            if (ek.Length > 0) t.Yaz(ek, 12f, uyari ? Kalinlik.Yari : Kalinlik.Duz, uyari ? Renk.Uyari : Renk.Soluk, 16, y + 18 + b, 288, 18, Hiza.Orta);
        }

        void Kutucuk(Tuval t, string id, string soru, string deger, float y, Action<string> kaydet, Action sonra)
        {
            bool yaziliyor = P.Yazilan == id, u = t.Uzerinde(id);
            t.Kutu(16, y, 288, 29, 8, Renk.Kart);
            t.Cerceve(16, y, 288, 29, 8, yaziliyor ? Renk.Vurgu : u ? Renk.Orta : Renk.Kenar, yaziliyor ? 1.4f : 1f);
            if (yaziliyor) return;
            t.Yaz(deger.Length > 0 ? deger : soru, 13f, Kalinlik.Duz, deger.Length > 0 ? Renk.Murekkep : Renk.Soluk, 27, y, 266, 29);
            t.Alan(id, 16, y, 288, 29, delegate { YaziAc(id, soru, deger, y, kaydet, sonra); }, deger.Length > 0 ? deger : null);
        }

        void YaziAc(string id, string soru, string deger, float y, Action<string> kaydet, Action sonra)
        {
            P.Yazdir(id, 27, y, 266, 29, deger, soru, 200, HorizontalAlignment.Left, Renk.Kart, kaydet, sonra);
        }

        // ---------------------------------------------------------------- büyük düğme
        void AnaDugme(Tuval t, DateTime bugun)
        {
            const float x = 16, y = 314, w = 288, h = 42;
            bool u = t.Uzerinde("ana"), b = t.Basili("ana");
            Color c = D.Calisiyor ? (b ? Renk.KoyuBasili : u ? Renk.KoyuUzerinde : Renk.Koyu) : (b ? Renk.VurguKoyu : u ? Renk.VurguUzerinde : Renk.Vurgu);
            t.Kutu(x, y, w, h, 11, c);
            string s = D.Calisiyor ? "Bitir" : D.Saniye(bugun) > 0 ? "Devam et" : "Başlat";
            float yw = t.En(s, 15.5f, Kalinlik.Yari), bx = x + (w - yw - 20) / 2;
            float my = y + h / 2;
            if (D.Calisiyor) t.Kutu(bx, my - 5, 10, 10, 2.2f, Color.White);
            else
                using (var f = new SolidBrush(Color.White))
                    t.G.FillPolygon(f, new[] { new PointF((bx + 0.5f) * t.K, (my - 6) * t.K), new PointF((bx + 11) * t.K, my * t.K), new PointF((bx + 0.5f) * t.K, (my + 6) * t.K) });
            t.Yaz(s, 15.5f, Kalinlik.Yari, Color.White, bx + 20, y - 1, yw + 4, h);
            t.Alan("ana", x, y, w, h, P.BaslatBitir);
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
            if (P.GozAcik)
            {
                Gun gk = D.Al(bugun);
                int kez = gk == null ? 1 : Math.Max(1, gk.GozSayisi);
                t.Yaz("Göz bugün " + kez + ". kez çıktı", 12f, Kalinlik.Duz, Renk.Soluk, 16, y, 288, 18, Hiza.Orta);
                return;
            }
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
            if (g != null && (g.Saniye > 0 || g.Ogrendim.Length > 0 || g.Nereden.Length > 0))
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

        /// <summary>Haftanın günleri, sağa dayalı. Kapanan gün dolu, bugün çizildiği kadar dolu, kaçan gün kesik çizgi.</summary>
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
            t.Cerceve(x, y, w, h, h / 2, kapali ? Renk.Vurgu : Renk.Oluk, k);
            if (kapali || oran <= 0) return;
            GraphicsState s = t.G.Save();
            t.G.IntersectClip(t.R(x, y - 1, w * oran, h + 2));
            t.Cerceve(x, y, w, h, h / 2, g == bugun ? Renk.HalkaBas : Renk.Orta, k);
            t.G.Restore(s);
        }
    }
}
