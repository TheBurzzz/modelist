using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Modelist
{
    /// <summary>Raporun üstüne çizildiği kâğıt: yazıcı ya da PDF. Ölçü birimi 1/100 inç.</summary>
    internal interface IKagit
    {
        void DrawString(string s, Font f, Brush b, float x, float y);
        float En(string s, Font f);
        void FillRectangle(Brush b, float x, float y, float w, float h);
        void FillPath(Brush b, GraphicsPath p);
        void DrawLine(Pen k, float x1, float y1, float x2, float y2);
    }

    /// <summary>Yazıcı ya da önizleme.</summary>
    internal sealed class GdiKagit : IKagit
    {
        readonly Graphics g;
        public GdiKagit(Graphics cizim) { g = cizim; g.SmoothingMode = SmoothingMode.AntiAlias; }
        public void DrawString(string s, Font f, Brush b, float x, float y) { g.DrawString(s, f, b, x, y); }
        public float En(string s, Font f) { return g.MeasureString(s, f).Width; }
        public void FillRectangle(Brush b, float x, float y, float w, float h) { g.FillRectangle(b, x, y, w, h); }
        public void FillPath(Brush b, GraphicsPath p) { g.FillPath(b, p); }
        public void DrawLine(Pen k, float x1, float y1, float x2, float y2) { g.DrawLine(k, x1, y1, x2, y2); }
    }

    /// <summary>PDF. Yazıları Graphics'in koyduğu yere koyar: o, yazının iki yanında boyunun altıda biri kadar boşluk bırakır.</summary>
    internal sealed class PdfKagit : IKagit
    {
        readonly Pdf p;
        public PdfKagit(Pdf pdf) { p = pdf; }

        static int Renk(Color c) { return c.ToArgb() & 0xFFFFFF; }
        static int Renk(Brush f) { return Renk(((SolidBrush)f).Color); }
        static float Boy(Font f) { return f.SizeInPoints * 100 / 72; }
        Pdf.Tip Tip(Font f) { return p.Al(f.Name, () => Dosya(f)); }

        public void DrawString(string s, Font f, Brush r, float x, float y)
        {
            float boy = Boy(f);
            p.Yazi(s, Tip(f), boy, Renk(r), x + boy / 6, y + boy * f.FontFamily.GetCellAscent(f.Style) / f.FontFamily.GetEmHeight(f.Style));
        }

        public float En(string s, Font f) { return (float)Tip(f).En(s, Boy(f)) + Boy(f) / 3; }
        public void FillRectangle(Brush r, float x, float y, float w, float h) { p.Kutu(Renk(r), x, y, w, h); }
        public void DrawLine(Pen k, float x1, float y1, float x2, float y2) { p.Cizgi(Renk(k.Color), k.Width, x1, y1, x2, y2); }

        public void FillPath(Brush r, GraphicsPath yol)
        {
            PointF[] n = yol.PathPoints;
            p.Sekil(Renk(r), Array.ConvertAll(n, i => i.X), Array.ConvertAll(n, i => i.Y), yol.PathTypes);
        }

        /// <summary>Yazı tipinin dosyası, Windows'un çizerken kullandığı hâliyle.</summary>
        static byte[] Dosya(Font f)
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                IntPtr dc = g.GetHdc(), h = f.ToHfont(), eski = SelectObject(dc, h);
                try
                {
                    uint n = GetFontData(dc, 0, 0, null, 0);
                    var v = new byte[n == uint.MaxValue ? 0 : n];
                    if (v.Length == 0 || GetFontData(dc, 0, 0, v, n) != n) throw new Win32Exception(Marshal.GetLastWin32Error(), f.Name + " yazı tipi okunamadı.");
                    return v;
                }
                finally { SelectObject(dc, eski); DeleteObject(h); g.ReleaseHdc(dc); }
            }
        }

        [DllImport("gdi32.dll", SetLastError = true)] static extern uint GetFontData(IntPtr dc, uint tablo, uint yer, byte[] v, uint boy);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr n);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr n);
    }
}
