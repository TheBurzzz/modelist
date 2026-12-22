using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Modelist
{
    /// <summary>Chrome eklentisini kurma adımları. Chrome bunu dışarıdan yaptırmadığı için bir kez elle yüklenir; bağlanınca yalnız "Bağlı" yazar.</summary>
    internal sealed class EklentiSayfa : Sayfa
    {
        const string Uzantilar = "chrome://extensions";
        /// <summary>Gösterilen klasör; önizleme örnek bir yol koyar.</summary>
        public static string Yol = EklentiKurulum.Klasor;
        string kopyalanan;

        public EklentiSayfa(Pencere p) : base(p) { }

        public override void Acildi()
        {
            kopyalanan = null;
            EklentiKurulum.Hazirla();
            P.Ek.Basla();
        }

        public override void Ciz(Tuval t)
        {
            if (P.Ek.Bagli)
            {
                t.Daire(160, 118, 30, Renk.IyiAcik);
                t.Tik(160, 118, 28, Renk.Iyi, 4f);
                t.Yaz("Eklenti bağlı", 17f, Kalinlik.Yari, Renk.Iyi, 16, 160, 288, 26, Hiza.Orta);
                t.Paragraf("Girdiğin siteyi Chrome doğrudan söylüyor. Geri sayım bitince Chrome inmez, yalnız o sekme kapanır.", 13f, Kalinlik.Duz, Renk.Soluk, 30, 192, 260, 60, Hiza.Orta);
                t.Paragraf("Eklenti yalnız sitenin adını bu programa söyler, internete bir şey göndermez.", 12f, Kalinlik.Duz, Renk.Soluk, 30, 396, 260, 44, Hiza.Orta);
                return;
            }
            t.Paragraf("Göz, girdiğin siteyi Chrome'un kendisinden öğrensin. Bir kez kurulur.", 12.5f, Kalinlik.Duz, Renk.Soluk, 18, 48, 284, 38);

            float y = 94;
            y = Adim(t, 1, y, "Kopyala, Chrome'un adres çubuğuna yapıştırıp Enter'a bas.", Uzantilar, "Chrome'u aç", ChromeAc);
            y = Adim(t, 2, y, "Açılan sayfada sağ üstteki Geliştirici modu'nu aç, hep açık kalsın.", null, null, null);
            y = Adim(t, 3, y, "Sol üstte çıkan Paketlenmemiş öğe yükle'ye bas. Bunu kopyala, açılan pencerenin en altındaki kutuya yapıştır, Klasör Seç'e bas.", Yol, null, null);
            t.Yaz("Bağlanınca burada yeşil tik çıkar.", 12.5f, Kalinlik.Yari, Renk.Murekkep, 18, y + 2, 284, 20);
        }

        /// <summary>Numaralı adım; altında kopyalanacak yazı varsa kutusu ve düğmesi.</summary>
        float Adim(Tuval t, int no, float y, string yazi, string kopya, string ek, Action ekIs)
        {
            t.Daire(29, y + 11, 11, Renk.Acik);
            t.Yaz(no.ToString(), 12.5f, Kalinlik.Yari, Renk.VurguKoyu, 18, y + 1, 22, 20, Hiza.Orta);
            float h = Math.Max(20, t.Boy(yazi, 12.5f, 252));
            t.Paragraf(yazi, 12.5f, Kalinlik.Duz, Renk.Murekkep, 50, y + 1, 252, h + 4);
            y += h + 8;
            if (kopya != null)
            {
                string id = "kopya" + no;
                bool oldu = kopyalanan == id;
                t.Kutu(50, y, 254, 28, 7, Renk.Kart);
                t.Cerceve(50, y, 254, 28, 7, oldu ? Renk.Iyi : t.Uzerinde(id) ? Renk.Orta : Renk.Kenar);
                t.Yaz(kopya, 11.5f, Kalinlik.Duz, Renk.Soluk, 59, y, 166, 28);
                t.Yaz(oldu ? "Kopyalandı" : "Kopyala", 12.5f, Kalinlik.Yari, oldu ? Renk.Iyi : Renk.Vurgu, 222, y, 74, 28, Hiza.Sag);
                t.Alan(id, 50, y, 254, 28, delegate { try { Clipboard.SetText(kopya); kopyalanan = id; } catch { } });
                y += 34;
                if (ek != null) { t.Bag("ek" + no, ek, 12.5f, Renk.Vurgu, 50, y - 2, Hiza.Sol, ekIs); y += 22; }
            }
            return y + 8;
        }

        static void ChromeAc()
        {
            try { Process.Start("chrome.exe"); }
            catch (Exception ex) { Kayit.Yaz("Chrome açılamadı: " + ex.Message); }
        }
    }
}
