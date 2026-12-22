using System;

namespace Modelist
{
    /// <summary>Şimdiki zaman tek yerden okunur; önizleme ve testte değiştirilebilir.</summary>
    internal static class Saat
    {
        public static Func<DateTime> Kaynak = () => DateTime.Now;
        public static DateTime Simdi { get { return Kaynak(); } }
        public static DateTime Bugun { get { return Kaynak().Date; } }
    }

    /// <summary>Süre yazıları.</summary>
    internal static class Sure
    {
        /// <summary>"3 sa 20 dk", "45 dk", "3 sa"</summary>
        public static string Uzun(int sn)
        {
            if (sn < 0) sn = 0;
            int dk = sn / 60, s = dk / 60;
            dk %= 60;
            if (s == 0) return dk + " dk";
            return dk == 0 ? s + " sa" : s + " sa " + dk + " dk";
        }

        /// <summary>Kalan süre: yukarı yuvarlar, son saniyelerde "1 dk" der.</summary>
        public static string Kalan(int sn)
        {
            return Uzun((sn + 59) / 60 * 60);
        }

        /// <summary>Takvim kutusu için: "3:20"</summary>
        public static string Kisa(int sn)
        {
            if (sn < 0) sn = 0;
            return (sn / 3600) + ":" + (sn / 60 % 60).ToString("00");
        }

        /// <summary>Kronometre: "1:24:37"</summary>
        public static string Kronometre(int sn)
        {
            if (sn < 0) sn = 0;
            return (sn / 3600) + ":" + (sn / 60 % 60).ToString("00") + ":" + (sn % 60).ToString("00");
        }

        /// <summary>Toplamlar için: bir saatin altında dakika, üstünde yalnız saat ("86 sa").</summary>
        public static string Toplam(int sn)
        {
            if (sn < 3600) return Uzun(sn);
            return (sn / 3600) + " sa";
        }

        /// <summary>Uzun yazıyı kelime arasından satırlara böler.</summary>
        public static string Sar(string s, int en)
        {
            var sb = new System.Text.StringBuilder();
            int satir = 0;
            foreach (string k in s.Split(' '))
            {
                if (satir > 0 && satir + 1 + k.Length > en) { sb.Append('\n'); satir = 0; }
                else if (satir > 0) { sb.Append(' '); satir++; }
                sb.Append(k);
                satir += k.Length;
            }
            return sb.ToString();
        }

        /// <summary>"11:24'te", "12:00'de": saatin okunuşuna uyan ekle.</summary>
        public static string SaatteYazisi(DateTime t)
        {
            int n = t.Minute == 0 ? t.Hour : t.Minute;
            string ek;
            if (n % 10 != 0)
            {
                switch (n % 10)
                {
                    case 3: case 4: case 5: ek = "te"; break;
                    case 6: case 9: ek = "da"; break;
                    default: ek = "de"; break;
                }
            }
            else
            {
                switch (n)
                {
                    case 20: case 50: ek = "de"; break;
                    case 40: ek = "ta"; break;
                    default: ek = "da"; break;
                }
            }
            return t.Hour.ToString("00") + ":" + t.Minute.ToString("00") + "'" + ek;
        }
    }
}
