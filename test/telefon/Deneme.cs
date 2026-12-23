using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;

namespace Modelist
{
    // Programın geri kalanının yerine geçenler
    static class Program { public const string Surum = "deneme"; }
    static class Depo { public static string Klasor; }
    static class Kayit { public static void Yaz(string s) { Console.WriteLine("kayıt: " + s); } }

    /// <summary>
    /// Deneme &lt;klasör&gt; &lt;paket dosyası&gt;: dosyadaki kayıtlarla açılmış bir bilgisayar gibi davranır. Klasörde telefon.txt varsa eşleşmiş açılır.
    /// Komutlar: karekod, isik 0|1, ekle SANİYE, gun (dünü bitirir, bugünü açar), kaldir (bağlantıyı), kapat (programı), oldur (haber vermeden biter)
    /// </summary>
    static class Deneme
    {
        static int Main(string[] a)
        {
            Depo.Klasor = a[0];
            string metin = File.ReadAllText(a[1]);
            Defter d = Defter.Oku(metin);
            var g = new GozDefteri();
            g.Oku(metin);
            bool isik = false;
            DateTime fark = new DateTime(2026, 12, 23, 14, 0, 0);
            DateTime basladi = DateTime.UtcNow;
            Saat.Kaynak = () => fark + (DateTime.UtcNow - basladi);

            var isler = new BlockingCollection<Action>();
            Telefon t = null;
            t = new Telefon(i => isler.Add(i), bas =>
            {
                DateTime b = Saat.Bugun;
                if (bas != null) b = bas.Value;
                else foreach (DateTime x in d.Gunler.Keys) if (x < Saat.Bugun) b = x;
                return TelefonPaketi.Hazirla(d, g, Saat.Simdi, b, isik, d.Saniye(Saat.Bugun));
            }) { Degisti = () => Console.WriteLine("bağlı=" + t.Bagli + " " + t.Cihaz) };
            t.Basla();
            bool bitti = false;
            new Thread(() =>
            {
                string s;
                while ((s = Console.ReadLine()) != null)
                {
                    string k = s;
                    isler.Add(() =>
                    {
                        string[] p = k.Split(' ');
                        if (p[0] == "karekod") { t.Bekle(); Console.WriteLine("karekod " + t.Anahtar.Yazi); }
                        else if (p[0] == "isik") isik = p[1] == "1";
                        else if (p[0] == "ekle") { int n = int.Parse(p[1]); d.AlYadaAc(Saat.Bugun).Saniye += n; g.Isle(Saat.Simdi, n, new Yer(Taniyici.GerberKalip, Tur.Kalip)); }
                        else if (p[0] == "gun") { fark = fark.AddDays(1); d.AlYadaAc(Saat.Bugun).Saniye = 60; }
                        else if (p[0] == "kaldir") t.BaglantiyiKaldir();
                        else if (p[0] == "kapat") { t.Kapan(); bitti = true; }
                        else if (p[0] == "oldur") bitti = true;
                    });
                }
            }) { IsBackground = true }.Start();
            while (!bitti)
            {
                Action i;
                if (isler.TryTake(out i, 1000)) i();
                t.Tik(Saat.Simdi, isik);
            }
            Console.WriteLine("kapandı");
            return 0;
        }
    }
}
