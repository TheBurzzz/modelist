using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Modelist
{
    internal enum Hiza { Sol, Orta, Sag }

    /// <summary>Tıklanabilir bölge.</summary>
    internal sealed class Alan
    {
        public string Id, Ipucu;
        public RectangleF Yer;      // ekran pikseli
        public Action Tik;
    }

    /// <summary>Bütün ekran bununla çizilir. Ölçüler %100 ekran büyütmesine göre verilir, burada ekranın büyütmesiyle çarpılır.</summary>
    internal sealed class Tuval
    {
        public readonly Graphics G;
        public readonly float K;
        readonly List<Alan> alanlar;
        readonly string uzerinde, basili;
        RectangleF? kirpma;

        public Tuval(Graphics g, float olcek, List<Alan> a, string uzerindeki, string basilan)
        {
            G = g; K = olcek; alanlar = a; uzerinde = uzerindeki; basili = basilan;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        }

        public RectangleF R(float x, float y, float w, float h) { return new RectangleF(x * K, y * K, w * K, h * K); }

        // ------------------------------------------------------------ tıklama
        public void Alan(string id, float x, float y, float w, float h, Action tik, string ipucu = null)
        {
            RectangleF r = R(x, y, w, h);
            if (kirpma != null) r = RectangleF.Intersect(r, kirpma.Value);
            if (r.Width <= 0 || r.Height <= 0) return;
            alanlar.Add(new Alan { Id = id, Yer = r, Tik = tik, Ipucu = ipucu });
        }

        public bool Uzerinde(string id) { return uzerinde == id; }
        public bool Basili(string id) { return basili == id && uzerinde == id; }

        // ------------------------------------------------------------ kırpma (kaydırılan sayfa)
        public void Kirp(float x, float y, float w, float h)
        {
            kirpma = R(x, y, w, h);
            G.SetClip(kirpma.Value);
        }

        public void KirpmaBitti() { kirpma = null; G.ResetClip(); }

        // ------------------------------------------------------------ şekiller
        public static GraphicsPath Yuvarlak(RectangleF r, float yaricap)
        {
            var p = new GraphicsPath();
            float d = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
            if (d < 1f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public void Kutu(float x, float y, float w, float h, float yaricap, Color dolgu)
        {
            using (GraphicsPath p = Yuvarlak(R(x, y, w, h), yaricap * K))
            using (var b = new SolidBrush(dolgu)) G.FillPath(b, p);
        }

        /// <summary>Çizgi kutunun içinde kalır, dışarı taşmaz.</summary>
        public void Cerceve(float x, float y, float w, float h, float yaricap, Color renk, float kalinlik = 1f, bool kesik = false)
        {
            float t = Math.Max(1f, kalinlik * K);
            RectangleF r = R(x, y, w, h);
            r.Inflate(-t / 2, -t / 2);
            using (GraphicsPath p = Yuvarlak(r, yaricap * K - t / 2))
            using (var kalem = new Pen(renk, t))
            {
                if (!kesik) { G.DrawPath(kalem, p); return; }
                kalem.DashPattern = new[] { 3f / kalinlik, 2.6f / kalinlik };
                G.DrawPath(kalem, p);
                KesikSonrasi();
            }
        }

        public void Daire(float cx, float cy, float r, Color dolgu)
        {
            using (var b = new SolidBrush(dolgu)) G.FillEllipse(b, R(cx - r, cy - r, 2 * r, 2 * r));
        }

        public void Cember(float cx, float cy, float r, float kalinlik, Color renk)
        {
            using (var p = new Pen(renk, kalinlik * K)) G.DrawEllipse(p, R(cx - r, cy - r, 2 * r, 2 * r));
        }

        public void Cizgi(Color renk, float kalinlik, params float[] xy)
        {
            var n = new PointF[xy.Length / 2];
            for (int i = 0; i < n.Length; i++) n[i] = new PointF(xy[2 * i] * K, xy[2 * i + 1] * K);
            using (var p = new Pen(renk, kalinlik * K) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                G.DrawLines(p, n);
        }

        public void KesikCizgi(Color renk, float kalinlik, float x1, float y1, float x2, float y2)
        {
            using (var p = new Pen(renk, Math.Max(1f, kalinlik * K)) { DashPattern = new[] { 3f, 3f } })
                G.DrawLine(p, x1 * K, y1 * K, x2 * K, y2 * K);
            KesikSonrasi();
        }

        /// <summary>Yalnız önizlemede (mono): kesik çizgi ayarı sonraki dolgulara bulaşmasın.</summary>
        [System.Diagnostics.Conditional("ONIZLEME")]
        void KesikSonrasi() { using (var p = new Pen(Color.FromArgb(0, 0, 0, 0), 1)) G.DrawLine(p, -5, -5, -4, -4); }

        // ------------------------------------------------------------ küçük işaretler
        public void Tik(float cx, float cy, float s, Color renk, float kalinlik)
        {
            Cizgi(renk, kalinlik, cx - s * 0.5f, cy + s * 0.02f, cx - s * 0.12f, cy + s * 0.38f, cx + s * 0.5f, cy - s * 0.36f);
        }

        public void OkBasi(float cx, float cy, float s, bool saga, Color renk, float kalinlik)
        {
            float y = saga ? 1 : -1;
            Cizgi(renk, kalinlik, cx - y * s * 0.28f, cy - s * 0.5f, cx + y * s * 0.28f, cy, cx - y * s * 0.28f, cy + s * 0.5f);
        }

        /// <summary>Gidiş oku: 1 yukarı, -1 aşağı, 0 yatay.</summary>
        public void Gidis(float cx, float cy, float s, int yon, Color renk, float kalinlik)
        {
            float u = s * 0.5f, k = s * 0.36f;
            if (yon == 0)
            {
                Cizgi(renk, kalinlik, cx - u, cy, cx + u, cy);
                Cizgi(renk, kalinlik, cx + u - k, cy - k, cx + u, cy, cx + u - k, cy + k);
                return;
            }
            float d = yon > 0 ? 1 : -1;
            Cizgi(renk, kalinlik, cx, cy + d * u, cx, cy - d * u);
            Cizgi(renk, kalinlik, cx - k, cy - d * (u - k), cx, cy - d * u, cx + k, cy - d * (u - k));
        }

        // ------------------------------------------------------------ yazı
        const TextFormatFlags Ortak = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping;

        public float En(string s, float px, Kalinlik k = Kalinlik.Duz)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            return TextRenderer.MeasureText(G, s, Yazi.Al(px * K, k), new Size(int.MaxValue, int.MaxValue), Ortak | TextFormatFlags.SingleLine).Width / K;
        }

        public float Boy(string s, float px, float w, Kalinlik k = Kalinlik.Duz)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            return TextRenderer.MeasureText(G, s, Yazi.Al(px * K, k), new Size((int)(w * K), int.MaxValue), Ortak | TextFormatFlags.WordBreak).Height / K;
        }

        /// <summary>Tek satır; dikeyde ortalanır, sığmazsa "…" ile biter.</summary>
        public void Yaz(string s, float px, Kalinlik k, Color renk, float x, float y, float w, float h, Hiza hiza = Hiza.Sol)
        {
            if (string.IsNullOrEmpty(s)) return;
            TextFormatFlags f = Ortak | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            f |= hiza == Hiza.Orta ? TextFormatFlags.HorizontalCenter : hiza == Hiza.Sag ? TextFormatFlags.Right : TextFormatFlags.Left;
            TextRenderer.DrawText(G, s, Yazi.Al(px * K, k), Rectangle.Round(R(x, y, w, h)), renk, f);
        }

        /// <summary>Çok satır; kutuya sığdığı kadar.</summary>
        public void Paragraf(string s, float px, Kalinlik k, Color renk, float x, float y, float w, float h, Hiza hiza = Hiza.Sol)
        {
            if (string.IsNullOrEmpty(s)) return;
            TextFormatFlags f = Ortak | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.TextBoxControl;
            f |= hiza == Hiza.Orta ? TextFormatFlags.HorizontalCenter : hiza == Hiza.Sag ? TextFormatFlags.Right : TextFormatFlags.Left;
            TextRenderer.DrawText(G, s, Yazi.Al(px * K, k), Rectangle.Round(R(x, y, w, h)), renk, f);
        }

        // ------------------------------------------------------------ hazır parçalar
        /// <summary>Bağlantı yazısı. Genişliğini döndürür.</summary>
        public float Bag(string id, string s, float px, Color renk, float x, float y, Hiza hiza, Action tik)
        {
            float w = En(s, px, Kalinlik.Yari), h = px * 1.5f;
            float sx = hiza == Hiza.Sol ? x : hiza == Hiza.Sag ? x - w : x - w / 2;
            Yaz(s, px, Kalinlik.Yari, renk, sx, y, w + 2, h);
            if (Uzerinde(id)) Cizgi(renk, 1f, sx, y + h - 0.5f, sx + w - 1, y + h - 0.5f);
            Alan(id, sx - 5, y - 4, w + 10, h + 8, tik);
            return w;
        }

        /// <summary>Çerçeveli küçük düğme.</summary>
        public void Hap(string id, string s, float x, float y, float w, float h, bool secili, Action tik)
        {
            bool u = Uzerinde(id);
            Kutu(x, y, w, h, h / 2, secili ? Renk.Vurgu : u ? Renk.Acik : Renk.Kart);
            if (!secili) Cerceve(x, y, w, h, h / 2, u ? Renk.Orta : Renk.Kenar);
            Yaz(s, 12f, Kalinlik.Yari, secili ? Color.White : Renk.Murekkep, x, y, w, h, Hiza.Orta);
            Alan(id, x, y, w, h, tik);
        }

        public void YuvarlakOk(string id, float cx, float cy, bool saga, bool acik, Action tik, string ipucu)
        {
            if (acik && Uzerinde(id)) Daire(cx, cy, 13, Renk.Oluk);
            OkBasi(cx, cy, 9, saga, acik ? Renk.Murekkep : Renk.Karistir(Renk.Silik, Renk.Zemin, 0.55f), 1.7f);
            if (acik) Alan(id, cx - 15, cy - 15, 30, 30, tik, ipucu);
        }
    }

    /// <summary>Pencerenin içindeki bir ekran.</summary>
    internal abstract class Sayfa
    {
        protected readonly Pencere P;
        protected Defter D { get { return P.D; } }
        protected Sayfa(Pencere p) { P = p; }
        public abstract void Ciz(Tuval t);
        public virtual void Tekerlek(int delta) { }
        public virtual void Acildi() { }
        /// <summary>Başka sayfaya geçiliyor ya da pencere gizleniyor.</summary>
        public virtual void Kapandi() { }
    }
}
