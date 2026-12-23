using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Modelist
{
    /// <summary>Telefondaki Modelist'i bağlama: karekod bir kez okutulur, bağlanınca yalnız "Bağlı" yazar.</summary>
    internal sealed class TelefonSayfa : Sayfa
    {
        const string Adres = "github.com/TheBurzzz/modelist";
        bool kopyalandi, goster, kaldirSor;

        public TelefonSayfa(Pencere p) : base(p) { }

        public override void Acildi()
        {
            kopyalandi = goster = kaldirSor = false;
            P.Tel.Bekle();
        }

        public override void Kapandi() { P.Tel.Bekleme(); }

        public override void Ciz(Tuval t)
        {
            if (P.Tel.Bagli && !goster) { Bagli(t); return; }
            if (P.Tel.Anahtar == null) P.Tel.Bekle();       // sayfa açıkken telefondan kaldırıldı

            t.Paragraf("Kayıtların telefonunda da görünsün.", 12.5f, Kalinlik.Duz, Renk.Soluk, 18, 48, 284, 20);
            No(t, 1, 78);
            t.Yaz("Telefonda bu sayfadan Modelist'i kur.", 12.5f, Kalinlik.Duz, Renk.Murekkep, 50, 78, 252, 20);
            t.Yaz(Adres, 12.5f, Kalinlik.Yari, Renk.Murekkep, 50, 98, 190, 20);
            t.Bag("adres", kopyalandi ? "Kopyalandı" : "Kopyala", 12.5f, kopyalandi ? Renk.Iyi : Renk.Vurgu, 304, 98, Hiza.Sag, delegate { try { Clipboard.SetText("https://" + Adres); kopyalandi = true; } catch { } });
            No(t, 2, 130);
            t.Yaz("Uygulamada Karekodu tara'ya bas, okut.", 12.5f, Kalinlik.Duz, Renk.Murekkep, 50, 130, 254, 20);
            Kod(t, 57, 162, 206);
            t.Paragraf("Kayıtlar şifreli gider, bu kodu okutmayan göremez. Okutana kadar hiçbir şey gönderilmez.", 12f, Kalinlik.Duz, Renk.Soluk, 30, 380, 260, 40, Hiza.Orta);
            if (P.Tel.Bagli) t.Bag("tamam", "Tamam", 12.5f, Renk.Vurgu, 160, 428, Hiza.Orta, delegate { goster = false; });
        }

        static void No(Tuval t, int no, float y)
        {
            t.Daire(29, y + 10, 11, Renk.Acik);
            t.Yaz(no.ToString(), 12.5f, Kalinlik.Yari, Renk.VurguKoyu, 18, y, 22, 20, Hiza.Orta);
        }

        /// <summary>Karekod, çevresinde okuyucunun istediği boşlukla. Kareler ekranın tam piksellerine oturur.</summary>
        void Kod(Tuval t, float x, float y, float w)
        {
            t.Kutu(x, y, w, w, 11, Color.White);
            t.Cerceve(x, y, w, w, 11, Renk.Kenar);
            bool[,] k = Karekod.Ciz(P.Tel.Anahtar.Yazi);
            int kare = (int)(w * t.K / (Karekod.Boy + 7)), x0 = (int)((x + w / 2) * t.K - kare * Karekod.Boy / 2f), y0 = (int)((y + w / 2) * t.K - kare * Karekod.Boy / 2f);
            SmoothingMode eski = t.G.SmoothingMode;
            t.G.SmoothingMode = SmoothingMode.None;
            using (var b = new SolidBrush(Renk.Murekkep))
                for (int r = 0; r < Karekod.Boy; r++) for (int c = 0; c < Karekod.Boy; c++) if (k[r, c]) t.G.FillRectangle(b, x0 + c * kare, y0 + r * kare, kare, kare);
            t.G.SmoothingMode = eski;
        }

        void Bagli(Tuval t)
        {
            t.Daire(160, 118, 30, Renk.IyiAcik);
            t.Tik(160, 118, 28, Renk.Iyi, 4f);
            t.Yaz("Telefon bağlı", 17f, Kalinlik.Yari, Renk.Iyi, 16, 160, 288, 26, Hiza.Orta);
            string son = P.Tel.Gorusme == default(DateTime) ? "" : "Son bakış " + (P.Tel.Gorusme.Date == Saat.Bugun ? "" : P.Tel.Gorusme.ToString("d MMMM ", Defter.Tr)) + P.Tel.Gorusme.ToString("HH:mm", Defter.Tr);
            t.Yaz(P.Tel.Cihaz.Length > 0 ? P.Tel.Cihaz : son, 13f, Kalinlik.Yari, Renk.Murekkep, 16, 188, 288, 20, Hiza.Orta);
            if (P.Tel.Cihaz.Length > 0) t.Yaz(son, 12.5f, Kalinlik.Duz, Renk.Soluk, 16, 208, 288, 18, Hiza.Orta);
            t.Paragraf("Telefonda açınca kayıtların son hâli gelir. Bilgisayar kapalıyken son gidenler görünür.", 13f, Kalinlik.Duz, Renk.Soluk, 18, 238, 284, 60, Hiza.Orta);

            if (kaldirSor)
            {
                const string s = "Artık gönderilmesin mi?";
                float x = 160 - (t.En(s, 12.5f, Kalinlik.Yari) + 14 + t.En("Kaldır", 12.5f, Kalinlik.Yari) + 14 + t.En("Kalsın", 12.5f, Kalinlik.Yari)) / 2;
                t.Yaz(s, 12.5f, Kalinlik.Yari, Renk.Murekkep, x, 400, 230, 19);
                x += t.En(s, 12.5f, Kalinlik.Yari) + 14;
                x += t.Bag("kaldirevet", "Kaldır", 12.5f, Renk.Uyari, x, 400, Hiza.Sol, delegate { P.Tel.BaglantiyiKaldir(); Acildi(); }) + 14;
                t.Bag("kaldirhayir", "Kalsın", 12.5f, Renk.Soluk, x, 400, Hiza.Sol, delegate { kaldirSor = false; });
                return;
            }
            t.Bag("karekod", "Karekodu göster", 12.5f, Renk.Vurgu, 160, 374, Hiza.Orta, delegate { goster = true; });
            t.Bag("kaldir", "Bağlantıyı kaldır", 12.5f, Renk.Soluk, 160, 402, Hiza.Orta, delegate { kaldirSor = true; });
        }
    }
}
