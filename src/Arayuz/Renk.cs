using System;
using System.Collections.Generic;
using System.Drawing;

namespace Modelist
{
    /// <summary>Programın renkleri: petrol. Kalıp Yedek mor, Çıktı turuncu; karışmasın.</summary>
    internal static class Renk
    {
        static Color H(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }

        public static readonly Color Zemin = H(0xF3F7F8);
        public static readonly Color Kart = H(0xFFFFFF);
        public static readonly Color Kenar = H(0xDAE5E7);
        public static readonly Color Oluk = H(0xDFEAEB);
        public static readonly Color Murekkep = H(0x10262C);
        public static readonly Color Soluk = H(0x546A71);
        public static readonly Color Silik = H(0x93A5AA);

        public static readonly Color Vurgu = H(0x0B7F80);
        public static readonly Color VurguUzerinde = H(0x0E9190);
        public static readonly Color VurguKoyu = H(0x086668);
        public static readonly Color HalkaBas = H(0x22C4B6);
        public static readonly Color Acik = H(0xE2F3F2);
        public static readonly Color Orta = H(0xA9DDD8);

        /// <summary>Kalıp dışındaki iş (pastal, asorti, Excel…)</summary>
        public static readonly Color IsRengi = H(0x8FB0B6);
        /// <summary>İş dışı. Başkası görürse ele vermesin diye sönük; asıl rengi yalnız raporda "Diğer" açılınca görünür.</summary>
        public static readonly Color DigerRengi = H(0xBDCFD3);

        public static readonly Color Koyu = H(0x18353D);
        public static readonly Color KoyuUzerinde = H(0x234A54);
        public static readonly Color KoyuBasili = H(0x0F262C);

        public static readonly Color Iyi = H(0x15803D);
        public static readonly Color IyiAcik = H(0xE3F5E9);
        public static readonly Color Uyari = H(0xB45309);
        public static readonly Color UyariAcik = H(0xFDF0DC);
        public static readonly Color UyariCizgi = H(0xE0A458);

        public static Color Karistir(Color a, Color b, float t)
        {
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
    }

    internal enum Kalinlik { Duz, Yari }

    /// <summary>Yazı tipleri piksel ölçüsüyle açılır ve saklanır.</summary>
    internal static class Yazi
    {
        static readonly Dictionary<string, Font> acik = new Dictionary<string, Font>();

        public static Font Al(float px, Kalinlik k)
        {
            string ad = k == Kalinlik.Yari ? "Segoe UI Semibold" : "Segoe UI";
            string anahtar = ad + px.ToString("0.00");
            Font f;
            if (!acik.TryGetValue(anahtar, out f)) acik[anahtar] = f = new Font(ad, px, FontStyle.Regular, GraphicsUnit.Pixel);
            return f;
        }
    }

    internal static class Resim
    {
        static System.IO.Stream Ac(string ad) { return typeof(Resim).Assembly.GetManifestResourceStream(ad); }

        static Icon simge;
        /// <summary>Bütün boyları içeren program simgesi.</summary>
        public static Icon Simge
        {
            get
            {
                if (simge == null)
                {
                    try { using (var s = Ac("simge.ico")) simge = new Icon(s); }
                    catch { simge = SystemIcons.Application; }
                }
                return simge;
            }
        }

        public static Icon SimgeBoy(Size boy)
        {
            try { using (var s = Ac("simge.ico")) return new Icon(s, boy); }
            catch { return Simge; }
        }

        /// <summary>
        /// Saatin yanındaki simge: sağ altında küçük bir ışık. Yeşil: kalıbı şu an sayıyor, kırmızı: saymıyor.
        /// Simge orada on altı piksel olduğu için ışığın çevresi bir piksel boş bırakılır, yoksa zemine karışır.
        /// </summary>
        public static Bitmap Isikli(Size boy, bool yesil)
        {
            var b = new Bitmap(boy.Width, boy.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Icon i = SimgeBoy(boy)) using (Graphics g = Graphics.FromImage(b)) g.DrawIcon(i, new Rectangle(Point.Empty, boy));
            float r = boy.Width * 0.235f, mx = boy.Width - r - 0.1f, my = boy.Height - r - 0.1f;
            Color isik = yesil ? Color.FromArgb(74, 230, 74) : Color.FromArgb(255, 56, 48);
            for (int y = 0; y < b.Height; y++)
                for (int x = 0; x < b.Width; x++)
                {
                    float dx = x + 0.5f - mx, dy = y + 0.5f - my, uz = (float)Math.Sqrt(dx * dx + dy * dy);
                    float bos = Math.Max(0, Math.Min(1, r + 1.1f + 0.5f - uz)), dolu = Math.Max(0, Math.Min(1, r + 0.5f - uz));
                    if (bos <= 0) continue;
                    Color c = b.GetPixel(x, y);
                    float px = dx + r * 0.3f, py = dy + r * 0.3f, parlak = Math.Max(0, 1 - (float)Math.Sqrt(px * px + py * py) / (r * 0.8f)) * 0.55f;
                    float a0 = c.A / 255f * (1 - bos), a = dolu + a0 * (1 - dolu);
                    if (a <= 0) { b.SetPixel(x, y, Color.FromArgb(0, 0, 0, 0)); continue; }
                    Func<int, int, int> kar = (eski, yeni) => (int)Math.Round(((yeni + (255 - yeni) * parlak) * dolu + eski * a0 * (1 - dolu)) / a);
                    b.SetPixel(x, y, Color.FromArgb((int)Math.Round(a * 255), kar(c.R, isik.R), kar(c.G, isik.G), kar(c.B, isik.B)));
                }
            return b;
        }

        static Image logo;
        public static Image Logo
        {
            get
            {
                if (logo == null) try { using (var s = Ac("logo.png")) logo = new Bitmap(s); } catch { }
                return logo;
            }
        }
    }
}
