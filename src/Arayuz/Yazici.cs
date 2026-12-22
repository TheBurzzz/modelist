using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;

namespace Modelist
{
    /// <summary>Günlük, haftalık ve aylık dökümü A4'e basar. Kâğıtta site adları yazmaz; iş siteleri "İnternet",
    /// WhatsApp ve e-posta "Haberleşme", iş dışı her şey "Diğer" diye toplanır.</summary>
    internal static class Yazici
    {
        public static void Yazdir(IWin32Window sahip, Defter d, GozDefteri g, Rapor r) { Bas(sahip, new Belge(d, g, r)); }
        public static void GunYazdir(IWin32Window sahip, Defter d, GozDefteri g, DateTime gun) { Bas(sahip, new Belge(d, g, gun)); }

        static void Bas(IWin32Window sahip, Belge b)
        {
            try
            {
                using (b)
                using (var p = new PrintDialog { Document = b, UseEXDialog = true, AllowSomePages = false })
                    if (p.ShowDialog(sahip) == DialogResult.OK) b.Print();
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Yazdırılamadı: " + ex);
                MessageBox.Show(sahip, "Yazdırılamadı:\n\n" + ex.Message, Program.Ad, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        internal sealed class Belge : PrintDocument
        {
            readonly Defter d;
            readonly GozDefteri goz;
            readonly Rapor r;           // hafta / ay; gün dökümünde null
            readonly DateTime tek;
            readonly List<DateTime> gunler = new List<DateTime>();
            int gun, sayfa;
            bool altBolum;

            public Belge(Defter defter, GozDefteri g, Rapor rapor)
            {
                d = defter;
                goz = g;
                r = rapor;
                DocumentName = "Modelist " + RaporSayfa.DonemAdi(r);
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
                DocumentName = "Modelist " + t.ToString("d MMMM yyyy", Defter.Tr);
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

            /// <summary>Bir sayfa çizer; arkası varsa true.</summary>
            public bool Sayfala(Graphics g, Rectangle kagit)
            {
                sayfa++;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                const float x = 70;
                float w = kagit.Width - 140, y = 64, alt = kagit.Height - 80;
                using (fb = F(17, true)) using (f = F(9.5f, false)) using (fk = F(9.5f, true)) using (fs = F(8.5f, false)) using (fd = F(13, true))
                using (m = new SolidBrush(Renk.Murekkep)) using (s = new SolidBrush(Renk.Soluk))
                {
                    if (sayfa == 1) y = r != null ? DonemBasligi(g, x, y, w) : GunBasligi(g, x, y, w);
                    if (r != null && gun < gunler.Count && !Tablo(g, x, ref y, w, alt)) { Altlik(g, x, w, kagit); return true; }
                    if (!altBolum)
                    {
                        altBolum = true;
                        if (r != null && y > alt - 200) { Altlik(g, x, w, kagit); return true; }
                    }
                    Yerler(g, x, ref y, w, alt);
                    Bitenler(g, x, ref y, alt);
                    Altlik(g, x, w, kagit);
                }
                return false;
            }

            void Kutular(Graphics g, float x, float y, float w, params string[] adDeger)
            {
                int n = adDeger.Length / 2;
                for (int i = 0; i < n; i++)
                {
                    g.DrawString(adDeger[2 * i], fs, s, x + i * w / n, y);
                    g.DrawString(adDeger[2 * i + 1], fd, m, x + i * w / n - 1, y + 14);
                }
            }

            static string Sr(int sn) { return sn < 60 ? "–" : Sure.Uzun(sn); }
            int Is(DateTime t) { GozGunu g = goz.Al(t); return g == null ? 0 : g.Toplam(v => v == Tur.Is); }
            int Oy(DateTime t) { GozGunu g = goz.Al(t); return g == null ? 0 : g.Toplam(Tur.Disi); }

            float DonemBasligi(Graphics g, float x, float y, float w)
            {
                g.DrawString(RaporSayfa.DonemAdi(r) + (r.Ay || r.Bas.Year != r.Son.Year ? "" : " " + r.Son.Year), fb, m, x, y);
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

            float GunBasligi(Graphics g, float x, float y, float w)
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
                        float tw = g.MeasureString(yz, fs).Width, sx = x + w * (i * 60 - b) / (so - b);
                        g.DrawString(yz, fs, s, Math.Max(x - 2, Math.Min(x + w - tw + 2, sx - tw / 2)), y + 28);
                    }
                    y += 56;
                    Kutular(g, x, y, w, "Kalıp", Sure.Uzun(sn), "Başka iş", Sr(Is(tek)), "Diğer", Sr(Oy(tek)));
                    y += 52;
                }
                foreach (var n in new[] { new[] { "Ne öğrendin", k == null ? "" : k.Ogrendim }, new[] { "Sıradaki", k == null ? "" : k.Nereden } })
                {
                    if (n[1].Length == 0) continue;
                    float h = g.MeasureString(n[1], f, (int)w).Height;
                    g.DrawString(n[0], fs, s, x, y);
                    g.DrawString(n[1], f, m, new RectangleF(x, y + 14, w, h + 4));
                    y += h + 28;
                }
                return y;
            }

            static void Serit(Graphics g, float x, float y, float w, Color c)
            {
                using (var z = new SolidBrush(c))
                using (GraphicsPath k = Tuval.Yuvarlak(new RectangleF(x, y, w, 62), 10)) g.FillPath(z, k);
            }

            /// <summary>Gün gün tablo. Sayfaya sığmazsa false; kalanı sonraki sayfada.</summary>
            bool Tablo(Graphics g, float x, ref float y, float w, float alt)
            {
                bool gozVar = gunler.Any(t => goz.Al(t) != null);
                float kIs = x + 330, kOy = x + 410, kNot = gozVar ? x + 490 : x + 340;
                g.DrawString("Gün", fs, s, x, y);
                g.DrawString("Kalıp", fs, s, x + 140, y);
                if (gozVar) { g.DrawString("Başka iş", fs, s, kIs, y); g.DrawString("Diğer", fs, s, kOy, y); }
                g.DrawString("Öğrendiklerin", fs, s, kNot, y);
                y += 18;
                int enCok = 1;
                foreach (DateTime t in gunler) enCok = Math.Max(enCok, Math.Max(d.Saniye(t), d.HedefOf(t)));
                for (; gun < gunler.Count; gun++)
                {
                    DateTime t = gunler[gun];
                    Gun k = d.Al(t);
                    string not = k == null ? "" : k.Ogrendim;
                    float nw = x + w - kNot, h = Math.Max(20, not.Length == 0 ? 0 : g.MeasureString(not, f, (int)nw).Height + 5);
                    if (y + h > alt) return false;
                    using (var kalem = new Pen(Renk.Kenar, 1)) g.DrawLine(kalem, x, y - 2, x + w, y - 2);
                    g.DrawString(t.ToString("d MMMM ddd", Defter.Tr), f, m, x, y);
                    int sn = k == null ? 0 : k.Saniye;
                    g.DrawString(sn > 0 ? Sure.Uzun(sn) : k != null && k.Izinli ? "izinli" : Zincir.Zorunlu(d, t) ? "çizilmedi" : "–", sn > 0 ? fk : f, sn > 0 ? m : s, x + 140, y);
                    if (sn > 0)
                        using (var c = new SolidBrush(Zincir.Halka(d, t) ? Renk.Vurgu : Renk.Orta))
                        using (GraphicsPath p = Tuval.Yuvarlak(new RectangleF(x + 222, y + 4, Math.Max(5, 90f * sn / enCok), 8), 4)) g.FillPath(c, p);
                    if (goz.Al(t) != null) { g.DrawString(Sr(Is(t)), f, m, kIs, y); g.DrawString(Sr(Oy(t)), f, m, kOy, y); }
                    if (not.Length > 0) g.DrawString(not, f, m, new RectangleF(kNot, y, nw, h));
                    y += h;
                }
                return true;
            }

            static readonly HashSet<string> Haberlesme = new HashSet<string> { "WhatsApp", "E-posta", "Gmail" };

            /// <summary>Programlar. İş siteleri "İnternet", iş dışı her şey "Diğer" olarak toplanır.</summary>
            void Yerler(Graphics g, float x, ref float y, float w, float alt)
            {
                List<YerSuresi> hepsi = r != null ? goz.Topla(r.Bas, r.Son) : goz.Topla(tek, tek);
                var l = new List<YerSuresi>();
                foreach (YerSuresi v in hepsi)
                {
                    bool oy = Tur.Disi(v.Tur);
                    string ad = oy ? "Diğer" : Haberlesme.Contains(v.Ad) ? "Haberleşme" : v.Site ? "İnternet" : v.Ad;
                    YerSuresi e = l.Find(z => z.Ad == ad);
                    if (e == null) l.Add(e = new YerSuresi { Ad = ad, Tur = v.Tur });
                    e.Saniye += v.Saniye;
                }
                l = l.Where(v => v.Saniye >= 60).OrderByDescending(v => v.Saniye).Take(14).ToList();
                if (l.Count == 0) return;
                y += 16;
                g.DrawString("Bilgisayarda", fd, m, x, y);
                y += 26;
                int toplam = Math.Max(1, hepsi.Sum(v => v.Saniye));
                foreach (YerSuresi v in l)
                {
                    if (y > alt - 18) return;
                    g.DrawString(v.Ad, v.Tur == Tur.Kalip ? fk : f, m, x, y);
                    g.DrawString(Sure.Uzun(v.Saniye), fk, m, x + 220, y);
                    using (var c = new SolidBrush(GozCizim.TurRengi(v.Tur)))
                    using (GraphicsPath p = Tuval.Yuvarlak(new RectangleF(x + 310, y + 4, Math.Max(4, (w - 370) * v.Saniye / l[0].Saniye), 8), 4)) g.FillPath(c, p);
                    Sag(g, "%" + Math.Max(1, (int)Math.Round(100.0 * v.Saniye / toplam)), f, s, x + w, y);
                    y += 18;
                }
            }

            void Bitenler(Graphics g, float x, ref float y, float alt)
            {
                List<BitenModel> l = r != null ? Enumerable.Reverse(r.Bitenler).ToList() : d.Bitenler.Where(v => v.Tarih == tek).ToList();
                if (l.Count == 0 || y > alt - 60) return;
                y += 16;
                g.DrawString("Biten modeller", fd, m, x, y);
                y += 26;
                foreach (BitenModel b in l)
                {
                    if (y > alt - 18) return;
                    g.DrawString(b.Ad, f, m, x, y);
                    g.DrawString(Sure.Uzun(b.Saniye), fk, m, x + 220, y);
                    g.DrawString(b.Tarih.ToString("d MMMM", Defter.Tr), f, s, x + 310, y);
                    y += 18;
                }
            }

            void Altlik(Graphics g, float x, float w, Rectangle kagit)
            {
                g.DrawString("Modelist · Created by Şamil Yeşil", fs, s, x, kagit.Height - 62);
                Sag(g, "Sayfa " + sayfa, fs, s, x + w, kagit.Height - 62);
            }

            static Font F(float pt, bool yari) { return new Font(yari ? "Segoe UI Semibold" : "Segoe UI", pt, GraphicsUnit.Point); }

            static void Sag(Graphics g, string s, Font f, Brush b, float x, float y)
            {
                g.DrawString(s, f, b, x - g.MeasureString(s, f).Width, y);
            }
        }
    }
}
