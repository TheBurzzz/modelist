using System;
using System.Collections.Generic;
using System.Text;

namespace Modelist
{
    /// <summary>En çok 62 harflik yazının karekodu (33×33 kare, sürüm 4; M düzeltme, yüzde on beşi okunmasa da çözülür).</summary>
    internal static class Karekod
    {
        public const int Boy = 33, EnUzun = 62;
        const int Veri = 64, Blok = 32, Duzeltme = 18;

        /// <summary>Dolu kareler: [satır, sütun].</summary>
        public static bool[,] Ciz(string yazi)
        {
            byte[] b = Encoding.UTF8.GetBytes(yazi);
            if (b.Length > EnUzun) throw new ArgumentException("Karekod için uzun yazı");

            // Veri: tür (4 bit), uzunluk (8 bit), harfler, dolgu
            var bit = new List<bool>();
            Action<int, int> ekle = (v, n) => { for (int i = n - 1; i >= 0; i--) bit.Add((v >> i & 1) != 0); };
            ekle(4, 4);
            ekle(b.Length, 8);
            foreach (byte x in b) ekle(x, 8);
            ekle(0, Math.Min(4, Veri * 8 - bit.Count));
            while (bit.Count % 8 != 0) bit.Add(false);
            for (int i = 0; bit.Count < Veri * 8; i++) ekle(i % 2 == 0 ? 0xEC : 0x11, 8);

            var veri = new byte[Veri];
            for (int i = 0; i < bit.Count; i++) if (bit[i]) veri[i / 8] |= (byte)(128 >> i % 8);

            // İki blok; harfleri sırayla karışır, ardından düzeltme harfleri
            byte[][] d = { Kalan(veri, 0), Kalan(veri, Blok) };
            var sira = new List<byte>();
            for (int i = 0; i < Blok; i++) { sira.Add(veri[i]); sira.Add(veri[Blok + i]); }
            for (int i = 0; i < Duzeltme; i++) { sira.Add(d[0][i]); sira.Add(d[1][i]); }

            var k = new bool[Boy, Boy];
            var sabit = new bool[Boy, Boy];
            Action<int, int, bool> koy = (r, c, v) => { if (r < 0 || c < 0 || r >= Boy || c >= Boy) return; k[r, c] = v; sabit[r, c] = true; };
            for (int i = 0; i < Boy; i++) { koy(6, i, i % 2 == 0); koy(i, 6, i % 2 == 0); }
            foreach (int[] m in new[] { new[] { 3, 3 }, new[] { 3, Boy - 4 }, new[] { Boy - 4, 3 } })
                for (int r = -4; r <= 4; r++) for (int c = -4; c <= 4; c++) { int u = Math.Max(Math.Abs(r), Math.Abs(c)); koy(m[0] + r, m[1] + c, u != 2 && u != 4); }
            for (int r = -2; r <= 2; r++) for (int c = -2; c <= 2; c++) koy(Boy - 7 + r, Boy - 7 + c, Math.Max(Math.Abs(r), Math.Abs(c)) != 1);

            // Biçim bilgisi: M düzeltme, 0 numaralı desen
            const int bicim = 0x5412;
            Func<int, bool> f = i => (bicim >> i & 1) != 0;
            for (int i = 0; i < 6; i++) koy(i, 8, f(i));
            koy(7, 8, f(6)); koy(8, 8, f(7)); koy(8, 7, f(8));
            for (int i = 9; i < 15; i++) koy(8, 14 - i, f(i));
            for (int i = 0; i < 8; i++) koy(8, Boy - 1 - i, f(i));
            for (int i = 8; i < 15; i++) koy(Boy - 15 + i, 8, f(i));
            koy(Boy - 8, 8, true);

            // Veri sağ alttan iki sütunluk şeritlerle yukarı aşağı dizilir; desen, karelerin satranç tahtası gibi yarısını çevirir
            int s = 0;
            for (int sag = Boy - 1; sag >= 1; sag -= 2)
            {
                if (sag == 6) sag = 5;
                bool yukari = (sag + 1 & 2) == 0;
                for (int i = 0; i < Boy; i++)
                    for (int j = 0; j < 2; j++)
                    {
                        int c = sag - j, r = yukari ? Boy - 1 - i : i;
                        if (sabit[r, c]) continue;
                        bool v = s < sira.Count * 8 && (sira[s / 8] >> 7 - s % 8 & 1) != 0;
                        s++;
                        k[r, c] = v ^ (r + c) % 2 == 0;
                    }
            }
            return k;
        }

        static int Carp(int a, int b)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--) { z = z << 1 ^ (z >> 7) * 0x11D; z ^= (b >> i & 1) * a; }
            return z & 255;
        }

        /// <summary>Bir bloğun düzeltme harfleri (Reed-Solomon).</summary>
        static byte[] Kalan(byte[] v, int bas)
        {
            var u = new int[Duzeltme];
            u[Duzeltme - 1] = 1;
            int kok = 1;
            for (int i = 0; i < Duzeltme; i++)
            {
                for (int j = 0; j < Duzeltme; j++) { u[j] = Carp(u[j], kok); if (j + 1 < Duzeltme) u[j] ^= u[j + 1]; }
                kok = Carp(kok, 2);
            }
            var r = new byte[Duzeltme];
            for (int n = 0; n < Blok; n++)
            {
                int c = v[bas + n] ^ r[0];
                Array.Copy(r, 1, r, 0, Duzeltme - 1);
                r[Duzeltme - 1] = 0;
                for (int j = 0; j < Duzeltme; j++) r[j] ^= (byte)Carp(u[j], c);
            }
            return r;
        }
    }
}
