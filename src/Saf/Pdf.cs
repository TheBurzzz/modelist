using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Modelist
{
    /// <summary>
    /// Bir TrueType yazı tipinden PDF'e gerekenler: harfin numarası, eni ve yalnız kullanılan harfleri taşıyan küçük kopyası.
    /// Harf numaraları değişmez, kullanılmayanların içi boşaltılır.
    /// </summary>
    internal sealed class Ttf
    {
        readonly byte[] b;
        readonly Dictionary<string, int[]> tablo = new Dictionary<string, int[]>();      // ad → yer, boy
        readonly int cmap = -1;
        public readonly int Em, Sayi, Tavan, Taban;
        public readonly double[] Kutu = new double[4];

        public Ttf(byte[] dosya)
        {
            b = dosya;
            int n = U16(4);
            for (int i = 0; i < n; i++)
            {
                int k = 12 + 16 * i;
                tablo[Encoding.ASCII.GetString(b, k, 4)] = new[] { I32(k + 8), I32(k + 12) };
            }
            foreach (string t in new[] { "head", "hhea", "hmtx", "maxp", "loca", "glyf", "cmap" })
                if (!tablo.ContainsKey(t)) throw new InvalidDataException("Yazı tipinde " + t + " tablosu yok.");
            int head = tablo["head"][0], hhea = tablo["hhea"][0], c = tablo["cmap"][0];
            Em = U16(head + 18);
            for (int i = 0; i < 4; i++) Kutu[i] = Binde(S16(head + 36 + 2 * i));
            Sayi = U16(tablo["maxp"][0] + 4);
            Tavan = Binde(S16(hhea + 4));
            Taban = Binde(S16(hhea + 6));
            for (int i = 0; i < U16(c + 2); i++)
            {
                int k = c + 4 + 8 * i, yer = c + I32(k + 4);
                if (U16(k) == 3 && U16(k + 2) == 1 && U16(yer) == 4) cmap = yer;
            }
            if (cmap < 0) throw new InvalidDataException("Yazı tipinin harf tablosu okunamadı.");
        }

        int U16(int i) { return b[i] << 8 | b[i + 1]; }
        int S16(int i) { return (short)U16(i); }
        int I32(int i) { return b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3]; }
        int Binde(int v) { return (int)Math.Round(v * 1000.0 / Em); }

        /// <summary>Harfin yazı tipindeki numarası; yoksa 0.</summary>
        public int Harf(char ch)
        {
            int n = U16(cmap + 6) / 2, son = cmap + 14, bas = son + 2 * n + 2, fark = bas + 2 * n, yer = fark + 2 * n;
            for (int i = 0; i < n; i++)
            {
                if (ch > U16(son + 2 * i)) continue;
                int ilk = U16(bas + 2 * i), y = U16(yer + 2 * i);
                if (ch < ilk) return 0;
                if (y == 0) return (ch + U16(fark + 2 * i)) & 0xFFFF;
                int g = U16(yer + 2 * i + y + 2 * (ch - ilk));
                return g == 0 ? 0 : (g + U16(fark + 2 * i)) & 0xFFFF;
            }
            return 0;
        }

        /// <summary>Harfin eni, yazı boyunun binde biri olarak.</summary>
        public int En(int harf) { return Binde(U16(tablo["hmtx"][0] + 4 * Math.Min(harf, U16(tablo["hhea"][0] + 34) - 1))); }

        int Loca(int i) { int l = tablo["loca"][0]; return U16(tablo["head"][0] + 50) == 0 ? U16(l + 2 * i) * 2 : I32(l + 4 * i); }

        /// <summary>Yalnız verilen harfleri (ve ş, ğ gibi parçalı harflerin parçalarını) taşıyan yazı tipi dosyası.</summary>
        public byte[] Kirp(IEnumerable<int> harfler)
        {
            var hepsi = new SortedSet<int> { 0 };
            var sira = new Stack<int>(harfler);
            int glyf = tablo["glyf"][0];
            while (sira.Count > 0)
            {
                int g = sira.Pop();
                if (g < 0 || g >= Sayi || (!hepsi.Add(g) && g != 0)) continue;
                int p = glyf + Loca(g);
                if (Loca(g + 1) - Loca(g) < 10 || S16(p) >= 0) continue;
                p += 10;
                for (int bayrak = 0x20; (bayrak & 0x20) != 0;)
                {
                    bayrak = U16(p);
                    int parca = U16(p + 2);
                    if (!hepsi.Contains(parca)) sira.Push(parca);
                    p += 4 + ((bayrak & 1) != 0 ? 4 : 2) + ((bayrak & 8) != 0 ? 2 : (bayrak & 0x40) != 0 ? 4 : (bayrak & 0x80) != 0 ? 8 : 0);
                }
            }
            var yeniGlyf = new MemoryStream();
            var yeniLoca = new MemoryStream();
            for (int g = 0; g <= Sayi; g++)
            {
                Yaz32(yeniLoca, (uint)yeniGlyf.Length);
                if (g == Sayi || !hepsi.Contains(g)) continue;
                yeniGlyf.Write(b, glyf + Loca(g), Loca(g + 1) - Loca(g));
                while (yeniGlyf.Length % 4 != 0) yeniGlyf.WriteByte(0);
            }
            var cikti = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (string t in new[] { "cvt ", "fpgm", "head", "hhea", "hmtx", "maxp", "prep" })
                if (tablo.ContainsKey(t)) { cikti[t] = new byte[tablo[t][1]]; Buffer.BlockCopy(b, tablo[t][0], cikti[t], 0, tablo[t][1]); }
            cikti["glyf"] = yeniGlyf.ToArray();
            cikti["loca"] = yeniLoca.ToArray();
            byte[] h = cikti["head"];
            h[8] = h[9] = h[10] = h[11] = 0;
            h[50] = 0; h[51] = 1;       // loca dört baytlık

            var s = new MemoryStream();
            int ust = 1, us = 0;
            while (ust * 2 <= cikti.Count) { ust *= 2; us++; }
            Yaz32(s, 0x00010000);
            Yaz16(s, cikti.Count); Yaz16(s, ust * 16); Yaz16(s, us); Yaz16(s, cikti.Count * 16 - ust * 16);
            int yer = 12 + 16 * cikti.Count, bas = 0;
            foreach (KeyValuePair<string, byte[]> t in cikti)
            {
                if (t.Key == "head") bas = yer;
                s.Write(Encoding.ASCII.GetBytes(t.Key), 0, 4);
                Yaz32(s, Toplam(t.Value)); Yaz32(s, (uint)yer); Yaz32(s, (uint)t.Value.Length);
                yer += (t.Value.Length + 3) / 4 * 4;
            }
            foreach (byte[] t in cikti.Values) { s.Write(t, 0, t.Length); while (s.Length % 4 != 0) s.WriteByte(0); }
            uint denge = 0xB1B0AFBA - Toplam(s.ToArray());      // bütün dosyanın toplamı bu sayı olmalı
            s.Position = bas + 8;
            Yaz32(s, denge);
            return s.ToArray();
        }

        static uint Toplam(byte[] t)
        {
            uint u = 0;
            for (int i = 0; i < t.Length; i += 4) for (int j = 0; j < 4; j++) u += i + j < t.Length ? (uint)t[i + j] << (24 - 8 * j) : 0;
            return u;
        }

        static void Yaz16(Stream s, int v) { s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
        static void Yaz32(Stream s, uint v) { Yaz16(s, (int)(v >> 16)); Yaz16(s, (int)(v & 0xFFFF)); }
    }

    /// <summary>
    /// Raporu PDF'e yazar. Ölçü birimi yazıcıdaki gibi 1/100 inç, başlangıç sol üst köşe. Yazılar resim değil yazıdır: büyütünce
    /// bozulmaz, seçilip kopyalanabilir; kullanılan harfler dosyanın içine konur, her bilgisayarda aynı görünür.
    /// </summary>
    internal sealed class Pdf
    {
        internal sealed class Tip
        {
            public Ttf T;
            public string Ad;
            public readonly SortedDictionary<int, char> Harfler = new SortedDictionary<int, char>();     // yazılan harfler
            public double En(string metin, double boy) { return metin.Sum(c => T.En(T.Harf(c))) * boy / 1000; }
        }

        readonly Dictionary<string, Tip> tipler = new Dictionary<string, Tip>();
        readonly List<StringBuilder> sayfalar = new List<StringBuilder>();
        StringBuilder S { get { return sayfalar[sayfalar.Count - 1]; } }

        static string N(double v) { return Math.Round(v, 3).ToString("0.###", CultureInfo.InvariantCulture); }
        static string N(params double[] v) { return string.Join(" ", v.Select(x => N(x))); }

        public void YeniSayfa() { sayfalar.Add(new StringBuilder("0.72 0 0 -0.72 0 841.89 cm\n")); }

        /// <summary>Yazı tipi; dosyası ilk kullanıldığında istenir.</summary>
        public Tip Al(string ad, Func<byte[]> dosya)
        {
            Tip t;
            if (!tipler.TryGetValue(ad, out t)) tipler[ad] = t = new Tip { T = new Ttf(dosya()), Ad = "F" + (tipler.Count + 1) };
            return t;
        }

        /// <param name="y">Yazının oturduğu çizgi</param>
        public void Yazi(string metin, Tip t, double boy, int renk, double x, double y)
        {
            var h = new StringBuilder();
            foreach (char c in metin)
            {
                int g = t.T.Harf(c);
                if (!t.Harfler.ContainsKey(g)) t.Harfler[g] = c;
                h.Append(g.ToString("X4"));
            }
            S.Append(Renk(renk)).Append(" rg BT /").Append(t.Ad).Append(' ').Append(N(boy)).Append(" Tf 1 0 0 -1 ").Append(N(x, y)).Append(" Tm <").Append(h).Append("> Tj ET\n");
        }

        static string Renk(int rgb) { return N((rgb >> 16 & 255) / 255.0, (rgb >> 8 & 255) / 255.0, (rgb & 255) / 255.0); }

        public void Kutu(int renk, double x, double y, double w, double h) { S.Append(Renk(renk)).Append(" rg ").Append(N(x, y, w, h)).Append(" re f\n"); }

        public void Cizgi(int renk, double kalinlik, double x1, double y1, double x2, double y2)
        {
            S.Append(Renk(renk)).Append(" RG ").Append(N(kalinlik)).Append(" w ").Append(N(x1, y1)).Append(" m ").Append(N(x2, y2)).Append(" l S\n");
        }

        /// <summary>Köşesi yuvarlak dolu şekil. Türler GDI+'taki gibi: 0 başla, 1 düz, 3 eğri, 128 kapat.</summary>
        public void Sekil(int renk, float[] x, float[] y, byte[] tur)
        {
            S.Append(Renk(renk)).Append(" rg");
            for (int i = 0; i < tur.Length; i++)
            {
                int t = tur[i] & 7;
                if (t == 3 && i + 2 < tur.Length) { S.Append(' ').Append(N(x[i], y[i], x[i + 1], y[i + 1], x[i + 2], y[i + 2])).Append(" c"); i += 2; }
                else S.Append(' ').Append(N(x[i], y[i])).Append(t == 0 ? " m" : " l");
                if ((tur[i] & 128) != 0) S.Append(" h");
            }
            S.Append(" f\n");
        }

        // ---------------------------------------------------------------- dosya
        static byte[] L1(string s) { return Encoding.GetEncoding(28591).GetBytes(s); }

        static byte[] Sikistir(byte[] v)
        {
            var m = new MemoryStream();
            m.WriteByte(0x78); m.WriteByte(0x9C);
            using (var d = new DeflateStream(m, CompressionLevel.Optimal, true)) d.Write(v, 0, v.Length);
            uint a = 1, c = 0;
            foreach (byte x in v) { a = (a + x) % 65521; c = (c + a) % 65521; }
            uint ad = c << 16 | a;
            for (int i = 24; i >= 0; i -= 8) m.WriteByte((byte)(ad >> i));
            return m.ToArray();
        }

        static byte[] Akis(byte[] v, string ek = "")
        {
            byte[] z = Sikistir(v);
            return L1("<< /Length " + z.Length + " /Filter /FlateDecode" + ek + " >>\nstream\n").Concat(z).Concat(L1("\nendstream")).ToArray();
        }

        static string Metin(string s) { return "<FEFF" + string.Concat(s.Select(c => ((int)c).ToString("X4"))) + ">"; }

        public byte[] Bitir(string baslik, string yapan, DateTime an)
        {
            var nesne = new List<byte[]> { null, null };        // 1 katalog, 2 sayfa listesi
            Func<byte[], int> ekle = v => { nesne.Add(v); return nesne.Count; };
            var fontlar = new StringBuilder();
            foreach (Tip t in tipler.Values)
            {
                string ad = "MDLIST+Modelist" + t.Ad;
                byte[] dosya = t.T.Kirp(t.Harfler.Keys);
                int d = ekle(Akis(dosya, " /Length1 " + dosya.Length));
                int tanim = ekle(L1("<< /Type /FontDescriptor /FontName /" + ad + " /Flags 32 /FontBBox [" + N(t.T.Kutu) + "] /ItalicAngle 0 /Ascent " + t.T.Tavan
                    + " /Descent " + N(t.T.Taban) + " /CapHeight " + t.T.Tavan * 2 / 3 + " /StemV 80 /FontFile2 " + d + " 0 R >>"));
                int cid = ekle(L1("<< /Type /Font /Subtype /CIDFontType2 /BaseFont /" + ad + " /CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> /FontDescriptor " + tanim
                    + " 0 R /CIDToGIDMap /Identity /DW 1000 /W [" + string.Join(" ", t.Harfler.Keys.Select(g => g + " [" + t.T.En(g) + "]")) + "] >>"));
                int harita = ekle(Akis(L1(Harita(t.Harfler))));
                int f = ekle(L1("<< /Type /Font /Subtype /Type0 /BaseFont /" + ad + " /Encoding /Identity-H /DescendantFonts [" + cid + " 0 R] /ToUnicode " + harita + " 0 R >>"));
                fontlar.Append("/" + t.Ad + " " + f + " 0 R ");
            }
            var liste = new List<int>();
            foreach (StringBuilder s in sayfalar)
            {
                int c = ekle(Akis(L1(s.ToString())));
                liste.Add(ekle(L1("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595.28 841.89] /Resources << /Font << " + fontlar + ">> >> /Contents " + c + " 0 R >>")));
            }
            nesne[0] = L1("<< /Type /Catalog /Pages 2 0 R /Lang (tr-TR) /ViewerPreferences << /DisplayDocTitle true >> >>");
            nesne[1] = L1("<< /Type /Pages /Count " + liste.Count + " /Kids [" + string.Join(" ", liste.Select(i => i + " 0 R")) + "] >>");
            int bilgi = ekle(L1("<< /Title " + Metin(baslik) + " /Producer " + Metin(yapan) + " /CreationDate (D:" + an.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + ") >>"));

            var m = new MemoryStream();
            Action<string> yaz = s => { byte[] v = L1(s); m.Write(v, 0, v.Length); };
            yaz("%PDF-1.5\n%\u00e2\u00e3\u00cf\u00d3\n");
            var yer = new List<long>();
            for (int i = 0; i < nesne.Count; i++)
            {
                yer.Add(m.Length);
                yaz((i + 1) + " 0 obj\n");
                m.Write(nesne[i], 0, nesne[i].Length);
                yaz("\nendobj\n");
            }
            long xref = m.Length;
            yaz("xref\n0 " + (nesne.Count + 1) + "\n0000000000 65535 f \n");
            foreach (long y in yer) yaz(y.ToString("0000000000") + " 00000 n \n");
            yaz("trailer\n<< /Size " + (nesne.Count + 1) + " /Root 1 0 R /Info " + bilgi + " 0 R >>\nstartxref\n" + xref + "\n%%EOF\n");
            return m.ToArray();
        }

        /// <summary>Harf numarasından yazıya dönüş: PDF'ten kopyalanan yazı doğru çıksın.</summary>
        static string Harita(SortedDictionary<int, char> harfler)
        {
            var s = new StringBuilder("/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n/CMapName /Adobe-Identity-UCS def\n/CMapType 2 def\n1 begincodespacerange\n<0000> <FFFF>\nendcodespacerange\n");
            List<KeyValuePair<int, char>> l = harfler.Where(h => h.Key > 0).ToList();
            for (int i = 0; i < l.Count; i += 100)
            {
                List<KeyValuePair<int, char>> p = l.Skip(i).Take(100).ToList();
                s.Append(p.Count).Append(" beginbfchar\n");
                foreach (KeyValuePair<int, char> h in p) s.Append('<').Append(h.Key.ToString("X4")).Append("> <").Append(((int)h.Value).ToString("X4")).Append(">\n");
                s.Append("endbfchar\n");
            }
            return s.Append("endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend\n").ToString();
        }
    }
}
