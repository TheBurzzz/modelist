using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace Modelist
{
    /// <summary>Haftalık / aylık dökümü A4'e basar.</summary>
    internal static class Yazici
    {
        public static void Yazdir(IWin32Window sahip, Defter d, Rapor r)
        {
            try
            {
                using (var b = new Belge(d, r))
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
            readonly Rapor r;
            readonly List<DateTime> gunler = new List<DateTime>();
            int gun, sayfa;

            public Belge(Defter defter, Rapor rapor)
            {
                d = defter;
                r = rapor;
                DocumentName = "Modelist " + RaporSayfa.DonemAdi(r);
                DateTime bugun = Saat.Bugun;
                for (DateTime g = r.Bas; g <= r.Son && g <= bugun; g = g.AddDays(1))
                {
                    Gun k = d.Al(g);
                    if ((k != null && !k.Bos) || Zincir.Kacan(d, g, bugun)) gunler.Add(g);
                }
            }

            protected override void OnBeginPrint(PrintEventArgs e) { gun = 0; sayfa = 0; base.OnBeginPrint(e); }

            // Ölçü birimi: 1/100 inç. A4 = 827 x 1169.
            protected override void OnPrintPage(PrintPageEventArgs e)
            {
                Sayfala(e.Graphics, e.MarginBounds.Width > 0 ? e.PageBounds : new Rectangle(0, 0, 827, 1169), e);
                base.OnPrintPage(e);
            }

            public bool Sayfala(Graphics g, Rectangle kagit, PrintPageEventArgs e)
            {
                sayfa++;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float x = 70, w = kagit.Width - 140, y = 64, alt = kagit.Height - 80;
                using (Font fb = F(17, true), f = F(9.5f, false), fk = F(9.5f, true), fs = F(8.5f, false), fd = F(13, true))
                using (var m = new SolidBrush(Renk.Murekkep)) using (var s = new SolidBrush(Renk.Soluk)) using (var v = new SolidBrush(Renk.Vurgu))
                using (var kalem = new Pen(Renk.Kenar, 1))
                {
                    if (sayfa == 1)
                    {
                        g.DrawString(RaporSayfa.DonemAdi(r) + (r.Ay || r.Bas.Year != r.Son.Year ? "" : " " + r.Son.Year), fb, m, x, y);
                        Sag(g, r.Ay ? "Aylık kalıp raporu" : "Haftalık kalıp raporu", f, s, x + w, y + 8);
                        y += 42;
                        using (var z = new SolidBrush(r.Yon > 0 ? Renk.IyiAcik : r.Yon < 0 ? Renk.UyariAcik : Renk.Zemin))
                        using (GraphicsPath k = Tuval.Yuvarlak(new RectangleF(x, y, w, 62), 10)) g.FillPath(z, k);
                        using (var c = new SolidBrush(r.Yon == 0 ? Renk.Murekkep : RaporSayfa.GidisRengi(r))) g.DrawString(r.Baslik, fd, c, x + 16, y + 9);
                        g.DrawString(r.Aciklama, f, m, x + 16, y + 35);
                        y += 78;
                        string[] ad = { "Toplam", "Günde ortalama", "Kapanan halka", "Zincir" };
                        string[] de = { Sure.Uzun(r.Toplam), r.GunSayisi == 0 ? "–" : Sure.Uzun(r.Ortalama), r.HalkaSayisi + " / " + r.IsGunu, Zincir.Say(d, r.Suruyor ? Saat.Bugun : r.Son) + " gün" };
                        for (int i = 0; i < 4; i++)
                        {
                            g.DrawString(ad[i], fs, s, x + i * w / 4, y);
                            g.DrawString(de[i], fd, m, x + i * w / 4 - 1, y + 14);
                        }
                        y += 56;
                    }
                    g.DrawString("Gün", fs, s, x, y); g.DrawString("Süre", fs, s, x + 170, y); g.DrawString("Öğrendiklerin", fs, s, x + 380, y);
                    y += 18;
                    int enCok = 1;
                    foreach (DateTime t in gunler) enCok = Math.Max(enCok, Math.Max(d.Saniye(t), d.HedefOf(t)));
                    for (; gun < gunler.Count; gun++)
                    {
                        DateTime t = gunler[gun];
                        Gun k = d.Al(t);
                        string not = k == null ? "" : k.Ogrendim;
                        float nw = w - 380, h = Math.Max(20, not.Length == 0 ? 0 : g.MeasureString(not, f, (int)nw).Height + 5);
                        if (y + h > alt) { Altlik(g, fs, s, x, w, kagit); if (e != null) e.HasMorePages = true; return true; }
                        g.DrawLine(kalem, x, y - 2, x + w, y - 2);
                        g.DrawString(t.ToString("d MMMM dddd", Defter.Tr), f, m, x, y);
                        int sn = k == null ? 0 : k.Saniye;
                        bool halka = Zincir.Halka(d, t);
                        g.DrawString(sn > 0 ? Sure.Uzun(sn) : k != null && k.Izinli ? "izinli" : "çizilmedi", sn > 0 ? fk : f, sn > 0 ? m : s, x + 170, y);
                        if (sn > 0)
                            using (var c = new SolidBrush(halka ? Renk.Vurgu : Renk.Orta))
                            using (GraphicsPath p = Tuval.Yuvarlak(new RectangleF(x + 262, y + 4, Math.Max(5, 100f * sn / enCok), 8), 4)) g.FillPath(c, p);
                        if (not.Length > 0) g.DrawString(not, f, m, new RectangleF(x + 380, y, nw, h));
                        y += h;
                    }
                    if (r.Bitenler.Count > 0)
                    {
                        if (y + 46 + r.Bitenler.Count * 18 > alt && sayfa == 1 && gunler.Count > 12) { Altlik(g, fs, s, x, w, kagit); if (e != null) e.HasMorePages = true; return true; }
                        y += 16;
                        g.DrawString("Biten modeller", fd, m, x, y);
                        y += 26;
                        for (int i = r.Bitenler.Count - 1; i >= 0 && y < alt; i--, y += 18)
                        {
                            BitenModel b = r.Bitenler[i];
                            g.DrawString(b.Tarih.ToString("d MMMM", Defter.Tr), f, s, x, y);
                            g.DrawString(b.Ad, f, m, x + 170, y);
                            g.DrawString(Sure.Uzun(b.Saniye), fk, m, x + 380, y);
                        }
                    }
                    Altlik(g, fs, s, x, w, kagit);
                }
                if (e != null) e.HasMorePages = false;
                return false;
            }

            void Altlik(Graphics g, Font f, Brush b, float x, float w, Rectangle kagit)
            {
                g.DrawString("Modelist · Created by Şamil Yeşil", f, b, x, kagit.Height - 62);
                Sag(g, "Sayfa " + sayfa, f, b, x + w, kagit.Height - 62);
            }

            static Font F(float pt, bool yari) { return new Font(yari ? "Segoe UI Semibold" : "Segoe UI", pt, GraphicsUnit.Point); }

            static void Sag(Graphics g, string s, Font f, Brush b, float x, float y)
            {
                g.DrawString(s, f, b, x - g.MeasureString(s, f).Width, y);
            }
        }
    }
}
