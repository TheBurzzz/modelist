using System;
using System.Collections.Generic;
using System.Linq;

namespace Modelist
{
    internal enum Gidis { KayitYok, Basinda, Iyi, Iyilesiyor, Ayni, Kotulesiyor, HedefAlti }

    /// <summary>Bir haftanın ya da ayın dökümü ve gidişi.</summary>
    internal sealed class Rapor
    {
        public bool Ay;
        public DateTime Bas, Son;            // dönemin ilk ve son günü
        public bool Suruyor;                 // bugün bu dönemin içinde
        public int Toplam;                   // çizilen toplam süre (sn)
        public int GunSayisi;                // değerlendirmeye giren gün
        public int HalkaSayisi, IsGunu;      // kapanan halka / geçen iş günü
        public int Ortalama;                 // gün başına (sn)
        public int OncekiOrtalama = -1;      // önceki dönem; -1: kayıt yok
        public int HedefOrtalama;            // gün başına hedef (sn)
        public Gidis Gidis;
        public readonly List<KeyValuePair<DateTime, string>> Ogrendiklerin = new List<KeyValuePair<DateTime, string>>();
        public readonly List<BitenModel> Bitenler = new List<BitenModel>();

        public static DateTime HaftaBasi(DateTime g) { return g.Date.AddDays(-(((int)g.DayOfWeek + 6) % 7)); }
        public static DateTime AyBasi(DateTime g) { return new DateTime(g.Year, g.Month, 1); }

        static DateTime Sonu(DateTime bas, bool ay) { return ay ? bas.AddMonths(1).AddDays(-1) : bas.AddDays(6); }
        public static DateTime Onceki(DateTime bas, bool ay) { return ay ? bas.AddMonths(-1) : bas.AddDays(-7); }
        public static DateTime Sonraki(DateTime bas, bool ay) { return ay ? bas.AddMonths(1) : bas.AddDays(7); }

        struct Olcum { public int Gun, Saniye, Hedef; public int Ort { get { return Gun == 0 ? 0 : Saniye / Gun; } } }

        /// <summary>
        /// Gün başına ortalama. Bugün henüz bitmediği için aleyhine sayılmaz: yalnız ortalamayı yükseltiyorsa
        /// ya da halkası kapandıysa girer.
        /// </summary>
        static Olcum Olc(Defter d, DateTime bas, DateTime son, DateTime bugun)
        {
            var o = new Olcum();
            DateTime? ilk = Zincir.Ilk(d);
            if (ilk == null) return o;
            for (DateTime g = bas < ilk.Value ? ilk.Value : bas; g <= son && g < bugun; g = g.AddDays(1))
            {
                int sn = d.Saniye(g);
                if (sn == 0 && !Zincir.Zorunlu(d, g)) continue;
                o.Gun++;
                o.Saniye += sn;
                o.Hedef += d.HedefOf(g);
            }
            if (bugun >= bas && bugun <= son)
            {
                int sn = d.Saniye(bugun);
                if (sn > 0 && (o.Gun == 0 || Zincir.Halka(d, bugun) || sn >= o.Ort))
                {
                    o.Gun++;
                    o.Saniye += sn;
                    o.Hedef += d.HedefOf(bugun);
                }
            }
            return o;
        }

        public static Rapor Hazirla(Defter d, DateTime bas, bool ay, DateTime bugun)
        {
            var r = new Rapor { Ay = ay, Bas = bas, Son = Sonu(bas, ay) };
            r.Suruyor = bugun >= r.Bas && bugun <= r.Son;
            DateTime? ilk = Zincir.Ilk(d);
            for (DateTime g = r.Bas; g <= r.Son && g <= bugun; g = g.AddDays(1))
            {
                Gun k = d.Al(g);
                if (k != null)
                {
                    r.Toplam += k.Saniye;
                    if (k.Ogrendim.Length > 0) r.Ogrendiklerin.Add(new KeyValuePair<DateTime, string>(g, k.Ogrendim));
                }
                bool halka = Zincir.Halka(d, g);
                if (halka) r.HalkaSayisi++;
                if (halka || (ilk != null && g >= ilk.Value && g < bugun && Zincir.Zorunlu(d, g))) r.IsGunu++;
            }
            r.Ogrendiklerin.Reverse();
            r.Bitenler.AddRange(d.Bitenler.Where(x => x.Tarih >= r.Bas && x.Tarih <= r.Son).Reverse());

            Olcum o = Olc(d, r.Bas, r.Son, bugun);
            DateTime ob = Onceki(bas, ay);
            Olcum onceki = Olc(d, ob, Sonu(ob, ay), bugun);
            r.GunSayisi = o.Gun;
            r.Ortalama = o.Ort;
            r.HedefOrtalama = o.Gun == 0 ? d.HedefSn : o.Hedef / o.Gun;
            if (onceki.Gun > 0) r.OncekiOrtalama = onceki.Ort;

            // Tek güne bakıp "kötüye" denmez: hafta en az iki, ay en az üç gün görülmeden yargı verilmez.
            int enAz = ay || onceki.Gun == 0 ? 3 : 2;
            if (o.Gun == 0) r.Gidis = r.Suruyor && onceki.Gun > 0 ? Gidis.Basinda : Gidis.KayitYok;
            else if (o.Saniye >= o.Hedef * 0.9) r.Gidis = Gidis.Iyi;
            else if (r.Suruyor && o.Gun < enAz) r.Gidis = Gidis.Basinda;
            else if (onceki.Gun == 0) r.Gidis = Gidis.HedefAlti;
            else if (onceki.Saniye == 0) r.Gidis = o.Saniye > 0 ? Gidis.Iyilesiyor : Gidis.Kotulesiyor;
            else
            {
                double oran = (double)o.Ort / onceki.Ort;
                r.Gidis = oran >= 1.1 ? Gidis.Iyilesiyor : oran <= 0.9 ? Gidis.Kotulesiyor : Gidis.Ayni;
            }
            return r;
        }

        /// <summary>1: yukarı, -1: aşağı, 0: yatay ya da belirsiz.</summary>
        public int Yon
        {
            get
            {
                switch (Gidis)
                {
                    case Gidis.Iyi: case Gidis.Iyilesiyor: return 1;
                    case Gidis.Kotulesiyor: case Gidis.HedefAlti: return -1;
                    default: return 0;
                }
            }
        }

        string Donem { get { return Ay ? "ay" : "hafta"; } }

        public string Baslik
        {
            get
            {
                switch (Gidis)
                {
                    case Gidis.Iyi: return Suruyor ? "İyi durumdasın" : "İyi bir " + Donem;
                    case Gidis.Iyilesiyor: return Suruyor ? "İyiye gidiyorsun" : "İyiye gitmişsin";
                    case Gidis.Ayni: return Suruyor ? "Yerinde sayıyorsun" : "Yerinde saymışsın";
                    case Gidis.Kotulesiyor: return Suruyor ? "Kötüye gidiyorsun" : "Kötüye gitmişsin";
                    case Gidis.HedefAlti: return Suruyor ? "Hedefin altındasın" : "Hedefin altında kalmış";
                    case Gidis.Basinda: return OncekiOrtalama < 0 ? "Yolun başındasın" : Ay ? "Ay yeni başladı" : "Hafta yeni başladı";
                    default: return "Kayıt yok";
                }
            }
        }

        public string Aciklama
        {
            get
            {
                if (Gidis == Gidis.KayitYok) return Suruyor ? "Başlat'a bastığın gün burası dolmaya başlar." : "Bu " + Donem + " kalıp çizilmemiş.";
                string onceki = OncekiOrtalama < 0 ? "" : (Suruyor ? "geçen " : "önceki ") + Donem + " " + Sure.Uzun(OncekiOrtalama);
                if (GunSayisi == 0) return (Suruyor ? "Geçen " : "Önceki ") + Donem + " günde " + Sure.Uzun(OncekiOrtalama) + ".";
                return "Günde " + Sure.Uzun(Ortalama) + (onceki.Length > 0 ? "  ·  " + onceki : "  ·  hedef " + Sure.Uzun(HedefOrtalama));
            }
        }

        /// <summary>Kötü ya da yatay gidişte ne yapınca düzeleceği; suçlamadan, tek somut adım.</summary>
        public string Adim
        {
            get
            {
                if (!Suruyor || GunSayisi == 0) return "";
                int fark;
                if (Gidis == Gidis.Kotulesiyor && OncekiOrtalama > Ortalama)
                {
                    fark = OncekiOrtalama - Ortalama;
                    return "Günde " + Sure.Kalan(fark) + " fazla çizersen geçen " + (Ay ? "ayı" : "haftayı") + " yakalarsın.";
                }
                if (Gidis == Gidis.Ayni || Gidis == Gidis.HedefAlti || Gidis == Gidis.Iyilesiyor)
                {
                    fark = HedefOrtalama - Ortalama;
                    if (fark >= 60) return "Hedefe günde " + Sure.Kalan(fark) + " kaldı.";
                }
                return "";
            }
        }
    }
}
