using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace Modelist
{
    /// <summary>
    /// Telefonla paylaşılan gizli anahtar; karekodla geçer, başka hiçbir yere gitmez. Mesajların konduğu yerin adı, şifre ve
    /// doğrulama anahtarı ondan türetilir. Telefondaki Sifre.kt ile birebir aynı olmalı.
    /// Zarf: 1 | IV (16) | AES-256-CBC (gzip'li metin) | HMAC-SHA256 (öncesinin tümü).
    /// </summary>
    internal sealed class Anahtar
    {
        public const string Onek = "MODELIST1:";

        readonly byte[] gizli, sifre, dogrulama;

        /// <summary>Bilgisayarın yazıp telefonun okuduğu yer.</summary>
        public readonly string Konu;
        /// <summary>Telefonun yazıp bilgisayarın okuduğu yer.</summary>
        public string TelefonKonusu { get { return Konu + "-t"; } }

        Anahtar(byte[] g)
        {
            gizli = g;
            sifre = Turet("modelist-sifre");
            dogrulama = Turet("modelist-dogrulama");
            Konu = "md-" + Taban32(Turet("modelist-konu")).Substring(0, 26);
        }

        byte[] Turet(string ad) { using (var h = new HMACSHA256(gizli)) return h.ComputeHash(Encoding.UTF8.GetBytes(ad)); }

        public static Anahtar Yeni()
        {
            var g = new byte[32];
            using (var r = RandomNumberGenerator.Create()) r.GetBytes(g);
            return new Anahtar(g);
        }

        /// <summary>Karekodun içindeki yazı.</summary>
        public string Yazi { get { return Onek + Convert.ToBase64String(gizli).TrimEnd('=').Replace('+', '-').Replace('/', '_'); } }

        /// <summary>Yazı bizim anahtarımız değilse null.</summary>
        public static Anahtar Oku(string s)
        {
            if (s == null || !s.StartsWith(Onek, StringComparison.Ordinal)) return null;
            try
            {
                byte[] g = Convert.FromBase64String(s.Substring(Onek.Length).Trim().Replace('-', '+').Replace('_', '/') + "=");
                return g.Length == 32 ? new Anahtar(g) : null;
            }
            catch (FormatException) { return null; }
        }

        static string Taban32(byte[] v)
        {
            const string harf = "abcdefghijklmnopqrstuvwxyz234567";
            var s = new StringBuilder();
            int tampon = 0, bit = 0;
            foreach (byte b in v)
            {
                tampon = (tampon << 8 | b) & 0xFFFF;
                for (bit += 8; bit >= 5; bit -= 5) s.Append(harf[tampon >> (bit - 5) & 31]);
            }
            return s.ToString();
        }

        Aes Aes_(byte[] iv)
        {
            Aes a = Aes.Create();
            a.Mode = CipherMode.CBC;
            a.Padding = PaddingMode.PKCS7;
            a.Key = sifre;
            a.IV = iv;
            return a;
        }

        byte[] Etiket(byte[] z, int n) { using (var h = new HMACSHA256(dogrulama)) return h.ComputeHash(z, 0, n); }

        /// <param name="iv">Yalnız testte verilir</param>
        public byte[] Kapat(string metin, byte[] iv = null)
        {
            if (iv == null) using (var r = RandomNumberGenerator.Create()) r.GetBytes(iv = new byte[16]);
            var m = new MemoryStream();
            using (var z = new GZipStream(m, CompressionMode.Compress, true)) { byte[] b = Encoding.UTF8.GetBytes(metin); z.Write(b, 0, b.Length); }
            byte[] acik = m.ToArray(), kapali;
            using (Aes a = Aes_(iv)) using (ICryptoTransform t = a.CreateEncryptor()) kapali = t.TransformFinalBlock(acik, 0, acik.Length);
            var s = new byte[17 + kapali.Length + 32];
            s[0] = 1;
            Buffer.BlockCopy(iv, 0, s, 1, 16);
            Buffer.BlockCopy(kapali, 0, s, 17, kapali.Length);
            Buffer.BlockCopy(Etiket(s, 17 + kapali.Length), 0, s, 17 + kapali.Length, 32);
            return s;
        }

        /// <summary>Bu anahtarla kapatılmamışsa ya da bozulmuşsa null.</summary>
        public string Ac(byte[] zarf)
        {
            if (zarf == null || zarf.Length < 17 + 16 + 32 || zarf[0] != 1) return null;
            int n = zarf.Length - 32, fark = 0;
            byte[] e = Etiket(zarf, n), iv = new byte[16];
            for (int i = 0; i < 32; i++) fark |= e[i] ^ zarf[n + i];
            if (fark != 0) return null;
            Buffer.BlockCopy(zarf, 1, iv, 0, 16);
            byte[] acik;
            using (Aes a = Aes_(iv)) using (ICryptoTransform t = a.CreateDecryptor()) acik = t.TransformFinalBlock(zarf, 17, n - 17);
            using (var z = new GZipStream(new MemoryStream(acik), CompressionMode.Decompress)) using (var r = new StreamReader(z, Encoding.UTF8)) return r.ReadToEnd();
        }
    }
}
