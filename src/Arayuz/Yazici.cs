using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Modelist
{
    /// <summary>Günlük, haftalık ve aylık dökümü A4'e basar ya da PDF olarak kaydeder. Kâğıtta site adları yazmaz;
    /// siteler "İnternet", WhatsApp "Yazışma", sosyal medya ve oyun "Diğer" diye toplanır.</summary>
    internal static class Yazici
    {
        public static void Yazdir(IWin32Window sahip, Belge b)
        {
            try
            {
                using (b)
                using (var p = new PrintDialog { Document = b, UseEXDialog = true, AllowSomePages = false })
                    if (p.ShowDialog(sahip) == DialogResult.OK) b.Print();
            }
            catch (Exception ex) { Olmadi(sahip, "Yazdırılamadı", ex.Message, ex); }
        }

        /// <summary>Yerini sorup PDF olarak kaydeder. Dosyanın yolunu döndürür; vazgeçilirse ya da olmazsa null.</summary>
        public static string PdfKaydet(IWin32Window sahip, Belge b)
        {
            using (b)
            using (var p = new SaveFileDialog { Title = "Raporu PDF olarak kaydet", Filter = "PDF|*.pdf", DefaultExt = "pdf", FileName = b.DocumentName + ".pdf", RestoreDirectory = true })
                try
                {
                    if (p.ShowDialog(sahip) != DialogResult.OK) return null;
                    File.WriteAllBytes(p.FileName, b.PdfYap());
                    return p.FileName;
                }
                catch (Exception ex)
                {
                    Olmadi(sahip, "PDF kaydedilemedi", ex is IOException || ex is UnauthorizedAccessException
                        ? "Aynı adlı dosya başka bir programda açık olabilir. Kapatıp yeniden dene ya da başka bir ad, başka bir klasör seç." : ex.Message, ex);
                    return null;
                }
        }

        public static void PdfAc(IWin32Window sahip, string yol)
        {
            try { using (Process.Start(new ProcessStartInfo(yol) { UseShellExecute = true })) { } }
            catch (Exception ex) { Olmadi(sahip, "PDF açılamadı", ex.Message, ex); }
        }

        static void Olmadi(IWin32Window sahip, string ne, string neden, Exception ex)
        {
            Kayit.Yaz(ne + ": " + ex);
            MessageBox.Show(sahip, ne + ".\n\n" + neden, Program.Ad, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        internal sealed class Belge : PrintDocument
        {
            readonly Defter d;
            readonly GozDefteri goz;
            readonly Rapor r;           // hafta / ay; gün dökümünde null
            readonly DateTime tek;
            readonly List<DateTime> gunler = new List<DateTime>();
            int gun, sayfa, toplam;     // toplam: bilgisayarda geçen saniye
            bool altBolum;              // program dökümü yeni sayfaya geçti

            public Belge(Defter defter, GozDefteri g, Rapor rapor)
            {
                d = defter;
                goz = g;
                r = rapor;
                DocumentName = Ad(Donem(r));
                DateTime bugun = Saat.Bugun;
                for (DateTime t = r.Bas; t <= r.Son && t <= bugun; t = t.AddDays(1))
                {
                    Gun k = d.Al(t);
                    if ((k != null && !k.Bos) || Zincir.Kacan(d, t, bugun) || goz.Al(t) != null) gunler.Add(t);
                }
            }

            public Belge(Defter defter, GozDefteri g, DateTime t)
            {
                d = defter;
                goz = g;
                tek = t;
                gunler.Add(t);
                DocumentName = Ad(t.ToString("d MMMM yyyy", Defter.Tr));
            }

            /// <summary>Kaydedilen dosyanın ve yazdırma kuyruğundaki işin adı.</summary>
            static string Ad(string donem) { return "Kalıp raporu " + donem.Replace('–', '-'); }

            static string Donem(Rapor r)
            {
                if (r.Ay) return RaporSayfa.DonemAdi(r);
                if (r.Bas.Year == r.Son.Year) return RaporSayfa.DonemAdi(r) + " " + r.Son.Year;
                return r.Bas.ToString("d MMM yyyy", Defter.Tr) + " – " + r.Son.ToString("d MMM yyyy", Defter.Tr);
            }

            /// <summary>Yazıcıdan çıkanın aynısı, PDF olarak.</summary>
            public byte[] PdfYap()
            {
                var p = new Pdf();
                var k = new PdfKagit(p);
                do p.YeniSayfa(); while (Sayfala(k, new Rectangle(0, 0, 827, 1169)));
                return p.Bitir(DocumentName, Program.Ad + " " + Program.Surum, Saat.Simdi);
            }

            protected override void OnBeginPrint(PrintEventArgs e) { gun = 0; sayfa = 0; altBolum = false; base.OnBeginPrint(e); }

            // Ölçü birimi: 1/100 inç. A4 = 827 x 1169.
            protected override void OnPrintPage(PrintPageEventArgs e)
            {
                e.HasMorePages = Sayfala(e.Graphics, e.PageBounds.Width > 0 ? e.PageBounds : new Rectangle(0, 0, 827, 1169));
                base.OnPrintPage(e);
            }

            Font fb, f, fk, fs, fd;
            Brush m, s;

            public bool Sayfala(Graphics g, Rectangle kagit) { return Sayfala(new GdiKagit(g), kagit); }

            /// <summary>Bir sayfa çizer; arkası varsa true.</summary>
            bool Sayfala(IKagit g, Rectangle kagit)
            {
                sayfa++;
                const float x = 70;
                float w = kagit.Width - 140, y = 64, alt = kagit.Height - 80;
                using (fb = F(17, true)) using (f = F(9.5f, false)) using (fk = F(9.5f, true)) using (fs = F(8.5f, false)) using (fd = F(13, true))
                using (m = new SolidBrush(Renk.Murekkep)) using (s = new SolidBrush(Renk.Soluk))
                {
                    if (sayfa == 1) y = r != null ? DonemBasligi(g, x, y, w) : GunBasligi(g, x, y, w);
                    if (r != null && gun < gunler.Count && !Tablo(g, x, ref y, w, alt)) { Altlik(g, x, w, kagit); return true; }
                    List<YerSuresi> l = Yerler();
                    if (l.Count > 0)
                    {
                        if (!altBolum && y + 42 + 18 * l.Count > alt) { altBolum = true; Altlik(g, x, w, kagit); return true; }
                        YerleriCiz(g, l, x, y + 16, w);
                    }
                    Altlik(g, x, w, kagit);
                }
                return false;
            }

            void Kutular(IKagit g, float x, float y, float w, params string[] adDeger)
            {
                int n = adDeger.Length / 2;
                for (int i = 0; i < n; i++)
                {
                    g.DrawString(adDeger[2 * i], fs, s, x + i * w / n, y);
                    g.DrawString(adDeger[2 * i + 1], fd, m, x + i * w / n - 1, y + 14);
                }
            }

            static string Sr(int sn) { return sn < 60 ? "–" : Sure.Uzun(sn); }
            int Is(DateTime t) { GozGunu g = goz.Al(t); return g == null ? 0 : g.Toplam(Tur.IsGibi); }
            int Oy(DateTime t) { GozGunu g = goz.Al(t); return g == null ? 0 : g.Toplam(Tur.Disi); }

            float DonemBasligi(IKagit g, float x, float y, float w)
            {
                g.DrawString(Donem(r), fb, m, x, y);
                Sag(g, r.Ay ? "Aylık kalıp raporu" : "Haftalık kalıp raporu", f, s, x + w, y + 8);
                y += 42;
                Serit(g, x, y, w, r.Yon > 0 ? Renk.IyiAcik : r.Yon < 0 ? Renk.UyariAcik : Renk.Zemin);
                using (var c = new SolidBrush(r.Yon == 0 ? Renk.Murekkep : RaporSayfa.GidisRengi(r))) g.DrawString(r.Baslik, fd, c, x + 16, y + 9);
                g.DrawString(r.Aciklama, f, m, x + 16, y + 35);
                y += 78;
                Kutular(g, x, y, w, "Kalıp, toplam", Sure.Uzun(r.Toplam), "Günde ortalama", r.GunSayisi == 0 ? "–" : Sure.Uzun(r.Ortalama),
                    "Kapanan halka", r.HalkaSayisi + " / " + r.IsGunu, "Zincir", Zincir.Say(d, r.Suruyor ? Saat.Bugun : r.Son) + " gün");
                return y + 56;
            }

            float GunBasligi(IKagit g, float x, float y, float w)
            {
                Gun k = d.Al(tek);
                int sn = k == null ? 0 : k.Saniye;
                bool halka = Zincir.Halka(d, tek);
                g.DrawString(tek.ToString("d MMMM yyyy dddd", Defter.Tr), fb, m, x, y);
                Sag(g, "Günlük kalıp raporu", f, s, x + w, y + 8);
                y += 42;
                Serit(g, x, y, w, halka ? Renk.IyiAcik : Renk.Zemin);
                using (var c = new SolidBrush(halka ? Renk.Iyi : Renk.Murekkep)) g.DrawString("Kalıp " + Sure.Uzun(sn), fd, c, x + 16, y + 9);
                g.DrawString("Hedef " + Sure.Uzun(d.HedefOf(tek)) + (halka ? ", halka kapandı" : ""), f, m, x + 16, y + 35);
                y += 82;
                GozGunu gz = goz.Al(tek);
                if (gz != null && gz.Dakikalar.Count > 0)
                {
                    int b, so;
                    GozCizim.Aralik(d, tek, gz, out b, out so);
                    using (var z = new SolidBrush(Renk.Oluk)) g.FillRectangle(z, x, y, w, 26);
                    foreach (GozGunu.Parca p in gz.Parcalar())
                        using (var c = new SolidBrush(GozCizim.TurRengi(gz.Yerler[p.Sira].Tur)))
                            g.FillRectangle(c, x + (p.Bas - b) * w / (so - b), y, (p.Son - p.Bas) * w / (so - b) + 0.3f, 26);
                    int adim = so - b > 10 * 60 ? 2 : 1;
                    for (int i = (b + 59) / 60; i * 60 <= so; i++)
                    {
                        if (i % adim != 0) continue;
                        string yz = i.ToString("00");
                        float tw = g.En(yz, fs), sx = x + w * (i * 60 - b) / (so - b);
                        g.DrawString(yz, fs, s, Math.Max(x - 2, Math.Min(x + w - tw + 2, sx - tw / 2)), y + 28);
                    }
                    y += 56;
                    Kutular(g, x, y, w, "Kalıp", Sure.Uzun(sn), "İş, internet", Sr(Is(tek)), "Diğer", Sr(Oy(tek)));
                    y += 52;
                }
                return y;
            }

            static void Serit(IKagit g, float x, float y, float w, Color c)
            {
                using (var z = new SolidBrush(c))
                using (GraphicsPath k = Tuval.Yuvarlak(new RectangleF(x, y, w, 62), 10)) g.FillPath(z, k);
            }

            /// <summary>Gün gün tablo. Sayfaya sığmazsa false; kalanı sonraki sayfada.</summary>
            bool Tablo(IKagit g, float x, ref float y, float w, float alt)
            {
                bool gozVar = gunler.Any(t => goz.Al(t) != null);
                float kIs = x + 470, kOy = x + 590;
                g.DrawString("Gün", fs, s, x, y);
                g.DrawString("Kalıp", fs, s, x + 140, y);
                if (gozVar) { g.DrawString("İş, internet", fs, s, kIs, y); g.DrawString("Diğer", fs, s, kOy, y); }
                y += 18;
                int enCok = 1;
                foreach (DateTime t in gunler) enCok = Math.Max(enCok, Math.Max(d.Saniye(t), d.HedefOf(t)));
                for (; gun < gunler.Count; gun++)
                {
                    DateTime t = gunler[gun];
                    Gun k = d.Al(t);
                    const float h = 20;
                    if (y + h > alt) return false;
                    using (var kalem = new Pen(Renk.Kenar, 1)) g.DrawLine(kalem, x, y - 2, x + w, y - 2);
                    g.DrawString(t.ToString("d MMMM ddd", Defter.Tr), f, m, x, y);
                    int sn = k == null ? 0 : k.Saniye;
                    g.DrawString(sn > 0 ? Sure.Uzun(sn) : k != null && k.Izinli ? "izinli" : Zincir.Zorunlu(d, t) ? "çizilmedi" : "–", sn > 0 ? fk : f, sn > 0 ? m : s, x + 140, y);
                    if (sn > 0)
                        using (var c = new SolidBrush(Zincir.Halka(d, t) ? Renk.Vurgu : Renk.Orta))
                        using (GraphicsPath p = Tuval.Yuvarlak(new RectangleF(x + 222, y + 4, Math.Max(5, 210f * sn / enCok), 8), 4)) g.FillPath(c, p);
                    if (goz.Al(t) != null) { g.DrawString(Sr(Is(t)), f, m, kIs, y); g.DrawString(Sr(Oy(t)), f, m, kOy, y); }
                    y += h;
                }
                return true;
            }

            /// <summary>Programlar. Siteler "İnternet", sosyal medya ve oyun "Diğer" olarak toplanır.</summary>
            List<YerSuresi> Yerler()
            {
                List<YerSuresi> hepsi = r != null ? goz.Topla(r.Bas, r.Son) : goz.Topla(tek, tek);
                var l = new List<YerSuresi>();
                foreach (YerSuresi v in hepsi)
                {
                    string ad = Taniyici.KagitAdi(v);
                    YerSuresi e = l.Find(z => z.Ad == ad);
                    if (e == null) l.Add(e = new YerSuresi { Ad = ad, Tur = v.Tur });
                    e.Saniye += v.Saniye;
                }
                toplam = Math.Max(1, hepsi.Sum(v => v.Saniye));
                return l.Where(v => v.Saniye >= 60).OrderByDescending(v => v.Saniye).Take(14).ToList();
            }

            void YerleriCiz(IKagit g, List<YerSuresi> l, float x, float y, float w)
            {
                g.DrawString("Bilgisayarda", fd, m, x, y);
                y += 26;
                foreach (YerSuresi v in l)
                {
                    g.DrawString(v.Ad, v.Tur == Tur.Kalip ? fk : f, m, x, y);
                    g.DrawString(Sure.Uzun(v.Saniye), fk, m, x + 220, y);
                    using (var c = new SolidBrush(GozCizim.TurRengi(v.Tur)))
                    using (GraphicsPath p = Tuval.Yuvarlak(new RectangleF(x + 310, y + 4, Math.Max(4, (w - 370) * v.Saniye / l[0].Saniye), 8), 4)) g.FillPath(c, p);
                    Sag(g, "%" + Math.Max(1, (int)Math.Round(100.0 * v.Saniye / toplam)), f, s, x + w, y);
                    y += 18;
                }
            }

            void Altlik(IKagit g, float x, float w, Rectangle kagit)
            {
                g.DrawString("Modelist · Created by Şamil Yeşil", fs, s, x, kagit.Height - 62);
                Sag(g, "Sayfa " + sayfa, fs, s, x + w, kagit.Height - 62);
            }

            static Font F(float pt, bool yari) { return new Font(yari ? "Segoe UI Semibold" : "Segoe UI", pt, GraphicsUnit.Point); }

            static void Sag(IKagit g, string s, Font f, Brush b, float x, float y)
            {
                g.DrawString(s, f, b, x - g.En(s, f), y);
            }
        }
    }
}
