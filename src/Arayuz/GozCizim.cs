using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Modelist
{
    /// <summary>Gözün kendisi ve gördüklerinin çizimi.</summary>
    internal static class GozCizim
    {
        static GraphicsPath Kapak(Tuval t, float cx, float cy, float w, float h)
        {
            float x0 = (cx - w / 2) * t.K, x1 = (cx + w / 2) * t.K, y = cy * t.K, k = h / 1.5f * t.K, u = w * 0.26f * t.K;
            var p = new GraphicsPath();
            p.AddBezier(x0, y, x0 + u, y - k, x1 - u, y - k, x1, y);
            p.AddBezier(x1, y, x1 - u, y + k, x0 + u, y + k, x0, y);
            p.CloseFigure();
            return p;
        }

        /// <summary>Satır içindeki küçük göz.</summary>
        public static void Kucuk(Tuval t, float cx, float cy, float w, Color renk)
        {
            using (GraphicsPath p = Kapak(t, cx, cy, w, w * 0.62f))
            using (var k = new Pen(renk, 1.5f * t.K) { LineJoin = LineJoin.Round }) t.G.DrawPath(k, p);
            t.Daire(cx, cy, w * 0.15f, renk);
        }

        /// <summary>Oyalanınca çıkan göz: fareyi izler, ara sıra kırpar.</summary>
        /// <param name="bakis">Gözden fareye doğru yön ve uzaklık (mantıksal piksel)</param>
        /// <param name="catik">Kaş çatık: on saniyedir hâlâ orada</param>
        public static void Buyuk(Tuval t, float cx, float cy, float w, PointF bakis, double saniye, Color renk, bool catik)
        {
            // Kaş: önce düz ve meraklı, sonra içe doğru inen
            float ky = cy - w * (catik ? 0.335f : 0.45f), kw = w * 0.40f;
            if (catik) t.Cizgi(Renk.Murekkep, 6.5f, cx - kw, ky - w * 0.10f, cx - kw * 0.1f, ky + w * 0.005f, cx + kw * 0.92f, ky + w * 0.075f);
            else
                using (var k = new Pen(Renk.Murekkep, 5.5f * t.K) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    t.G.DrawBezier(k, (cx - kw) * t.K, (ky + w * 0.05f) * t.K, (cx - kw * 0.45f) * t.K, (ky - w * 0.055f) * t.K, (cx + kw * 0.45f) * t.K, (ky - w * 0.055f) * t.K, (cx + kw) * t.K, (ky + w * 0.05f) * t.K);
            double kirp = saniye % 4.3;
            float acik = kirp < 0.09 ? 1 - (float)(kirp / 0.09) : kirp < 0.20 ? (float)((kirp - 0.09) / 0.11) : 1f;
            float h = Math.Max(3f, w * (catik ? 0.46f : 0.60f) * acik);
            using (GraphicsPath p = Kapak(t, cx, cy, w, h))
            {
                using (var b = new SolidBrush(Color.White)) t.G.FillPath(b, p);
                if (acik > 0.15f)
                {
                    float uz = (float)Math.Sqrt(bakis.X * bakis.X + bakis.Y * bakis.Y), o = uz < 1 ? 0 : Math.Min(1f, uz / 160f) / uz;
                    float ix = cx + bakis.X * o * w * 0.20f, iy = cy + bakis.Y * o * w * 0.10f, r = w * 0.185f;
                    GraphicsState s = t.G.Save();
                    t.G.SetClip(p, CombineMode.Intersect);
                    t.Daire(ix, iy, r, renk);
                    t.Daire(ix, iy, r * 0.52f, Renk.Murekkep);
                    t.Daire(ix + r * 0.34f, iy - r * 0.36f, r * 0.20f, Color.White);
                    t.G.Restore(s);
                }
                using (var k = new Pen(Renk.Murekkep, 3.2f * t.K) { LineJoin = LineJoin.Round }) t.G.DrawPath(k, p);
            }
        }

        public static Color TurRengi(char tur)
        {
            switch (tur)
            {
                case Tur.Kalip: return Renk.Vurgu;
                case Tur.Oyalanma: return Renk.UyariCizgi;
                case Tur.Oyun: return Renk.Uyari;
                default: return Renk.IsRengi;
            }
        }

        static Color TurZemini(char tur) { return tur == Tur.Kalip ? Renk.Acik : Tur.Oyalandi(tur) ? Renk.UyariAcik : Renk.Oluk; }

        /// <summary>Gün şeridinin saat aralığı (dakika): mesai başından, son görülen saate kadar.</summary>
        public static void Aralik(Defter d, GozGunu g, out int bas, out int son)
        {
            bas = (int)d.IsBasi.TotalMinutes / 60 * 60;
            son = bas + 240;
            foreach (int dk in g.Dakikalar.Keys) { bas = Math.Min(bas, dk / 60 * 60); break; }
            foreach (GozGunu.Parca p in g.Parcalar()) son = Math.Max(son, (p.Son + 59) / 60 * 60);
        }

        /// <summary>Günün şeridi. Üzerine gelinen parçayı döndürür.</summary>
        public static void Serit(Tuval t, GozGunu g, int bas, int son, float x, float y, float w, float h, string id)
        {
            t.Kutu(x, y, w, h, Math.Min(6, h / 2), Renk.Oluk);
            using (GraphicsPath p = Tuval.Yuvarlak(t.R(x, y, w, h), Math.Min(6, h / 2) * t.K))
            {
                GraphicsState s = t.G.Save();
                t.G.SetClip(p, CombineMode.Intersect);
                SmoothingMode eski = t.G.SmoothingMode;
                t.G.SmoothingMode = SmoothingMode.None;
                float dk = w / (son - bas);
                int i = 0;
                foreach (GozGunu.Parca a in g.Parcalar())
                {
                    if (a.Son <= bas || a.Bas >= son) continue;
                    YerSuresi y1 = g.Yerler[a.Sira];
                    string pid = id + i++;
                    float px = x + (a.Bas - bas) * dk, pw = (a.Son - a.Bas) * dk;
                    Color c = TurRengi(y1.Tur);
                    using (var b = new SolidBrush(id.Length > 0 && t.Uzerinde(pid) ? Renk.Karistir(c, Color.White, 0.25f) : c)) t.G.FillRectangle(b, t.R(px, y, pw + 0.4f, h));
                    if (id.Length > 0)
                        t.Alan(pid, px - 0.3f, y, Math.Max(2.5f, pw), h, null, Saati(a.Bas) + "–" + Saati(a.Son) + "  " + y1.Ad);
                }
                t.G.SmoothingMode = eski;
                t.G.Restore(s);
            }
        }

        public static string Saati(int dk) { return (dk / 60).ToString("00") + ":" + (dk % 60).ToString("00"); }

        /// <summary>Şeridin altındaki saatler.</summary>
        public static void Saatler(Tuval t, int bas, int son, float x, float y, float w)
        {
            int saat = (son - bas) / 60, adim = saat > 8 ? 2 : 1;
            for (int i = 0; i <= saat; i += adim)
            {
                float sx = x + w * i / saat;
                Hiza hz = i == 0 ? Hiza.Sol : i == saat ? Hiza.Sag : Hiza.Orta;
                float bx = i == 0 ? sx : i == saat ? sx - 30 : sx - 15;
                t.Yaz((bas / 60 + i).ToString("00"), 10.5f, Kalinlik.Duz, Renk.Soluk, bx, y, 30, 14, hz);
            }
        }

        /// <summary>Programlar ve siteler, çoktan aza. Satıra basınca türü değiştirilebilir. Yeni y'yi döndürür.</summary>
        public static float Liste(Tuval t, List<YerSuresi> yerler, float y, string acik, Action<string> ac, Action<YerSuresi, char> turSec, int enCok)
        {
            if (yerler.Count == 0) return y;
            float en = yerler[0].Saniye;
            int kalan = 0, n = 0;
            foreach (YerSuresi v in yerler)
            {
                if (v.Saniye < 60) continue;
                if (n >= enCok) { kalan += v.Saniye; continue; }
                n++;
                string k = (v.Site ? "s" : "p") + v.Ad, id = "yer" + k;
                YerSuresi yer = v;
                bool degisir = Taniyici.Degisir(v);
                if (degisir && t.Uzerinde(id)) t.Kutu(16, y, 288, 23, 6, Renk.Kart);
                t.Kutu(16, y, Math.Max(8, 288 * v.Saniye / en), 23, 6, TurZemini(v.Tur));
                t.Daire(28, y + 11.5f, 3.6f, TurRengi(v.Tur));
                t.Yaz(v.Ad, 12.5f, v.Tur == Tur.Kalip ? Kalinlik.Yari : Kalinlik.Duz, Renk.Murekkep, 39, y, 176, 23);
                t.Yaz(Sure.Uzun(v.Saniye), 12.5f, Kalinlik.Yari, Tur.Oyalandi(v.Tur) ? Renk.Uyari : Renk.Murekkep, 206, y, 90, 23, Hiza.Sag);
                if (degisir) t.Alan(id, 16, y, 288, 23, delegate { ac(acik == k ? null : k); }, "İş mi, oyalanma mı?");
                y += 26;
                if (acik != k || !degisir) continue;
                char[] tur = { Tur.Is, Tur.Oyalanma };
                string[] ad = { "İş", "Oyalanma" };
                float x = 39;
                for (int i = 0; i < 2; i++)
                {
                    char s = tur[i];
                    float w = t.En(ad[i], 12f, Kalinlik.Yari) + 24;
                    t.Hap("tur" + i, ad[i], x, y + 2, w, 25, v.Tur == s, delegate { turSec(yer, s); ac(null); });
                    x += w + 6;
                }
                y += 33;
            }
            if (kalan >= 60)
            {
                t.Yaz("Diğerleri", 12.5f, Kalinlik.Duz, Renk.Soluk, 39, y, 170, 20);
                t.Yaz(Sure.Uzun(kalan), 12.5f, Kalinlik.Yari, Renk.Soluk, 206, y, 90, 20, Hiza.Sag);
                y += 23;
            }
            return y;
        }
    }
}
