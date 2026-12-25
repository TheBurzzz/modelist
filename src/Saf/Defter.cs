using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Modelist
{
    /// <summary>Bir günün kaydı.</summary>
    internal sealed class Gun
    {
        public int Saniye;              // o gün kalıp çizilen süre
        public int Hedef;               // o günün hedefi (sn); sonradan ayar değişse de geçmiş değişmez
        public bool Izinli;             // işte değildi ya da olmayacak (Izin.cs)
        public int GozSayisi;           // göz o gün kaç kez çıktı
        public int Gelis;               // bilgisayara ilk dokunulan an (günün dakikası); 0: o gün işte değil

        public bool Bos { get { return Saniye == 0 && !Izinli && GozSayisi == 0 && Gelis == 0; } }

        public Gun Kopya()
        {
            return new Gun { Saniye = Saniye, Hedef = Hedef, Izinli = Izinli, GozSayisi = GozSayisi, Gelis = Gelis };
        }
    }

    /// <summary>Bütün kayıtlar ve ayarlar. Dosyaya okunaklı düz yazı olarak yazılır.</summary>
    internal sealed class Defter
    {
        public static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public static readonly CultureInfo Tr = new CultureInfo("tr-TR");

        // --- ayarlar
        public int HedefDk = HedefPlani.Baslangic;
        public bool OtoHedef = true;            // hedefi haftada bir program ayarlasın
        public DateTime HedefHaftasi;           // hedefin en son bakıldığı hafta (pazartesi)
        public int HedefOnceki;                 // son değişiklikten önceki hedef (dk); 0: bu hafta değişmedi
        public string HedefHaber = "";          // söylenecek değişiklik: "ilk" ya da "hafta"
        public TimeSpan Ogle = new TimeSpan(12, 0, 0);
        public TimeSpan IsSonu = new TimeSpan(18, 0, 0);
        public bool Cumartesi;
        /// <summary>Kullanıcının değiştirdiği türler: yer adı → Tur.</summary>
        public readonly Dictionary<string, char> Turler = new Dictionary<string, char>();
        /// <summary>Kara listeye eklenen siteler (oyunlar zaten hep listededir).</summary>
        public readonly List<KaraSite> Kara = new List<KaraSite>();

        // --- kayıtlar
        public readonly SortedDictionary<DateTime, Gun> Gunler = new SortedDictionary<DateTime, Gun>();
        /// <summary>İzin işaretlerinin son değişiklikleri; kaldırılmış olanlar da durur ki telefondaki eski işaret geri gelmesin.</summary>
        public readonly SortedDictionary<DateTime, IzinKaydi> Izinler = new SortedDictionary<DateTime, IzinKaydi>();

        /// <summary>Geliş bu günden beri tutuluyor; son bakılan gün. İkisinin arasında hiç dokunulmayan gün işte sayılmaz.</summary>
        public DateTime GelisBasi, SonGun;

        /// <summary>Bugün gösterilen hatırlatmalar: kod → saat.</summary>
        public readonly Dictionary<string, TimeSpan> Hatirlatilan = new Dictionary<string, TimeSpan>();
        public DateTime HatirlatmaGunu;

        // --- pencerenin yeri (boş: sağ alt köşe)
        public string Konum = "";
        public bool TepsiBilgisi;       // "saatin yanında çalışıyor" bilgisi bir kez gösterildi

        public int HedefSn { get { return HedefDk * 60; } }

        public Gun Al(DateTime g)
        {
            Gun k;
            return Gunler.TryGetValue(g.Date, out k) ? k : null;
        }

        public Gun AlYadaAc(DateTime g)
        {
            Gun k;
            if (!Gunler.TryGetValue(g.Date, out k))
            {
                k = new Gun { Hedef = HedefSn };
                Gunler[g.Date] = k;
            }
            return k;
        }

        public int Saniye(DateTime g)
        {
            Gun k = Al(g);
            return k == null ? 0 : k.Saniye;
        }

        public int HedefOf(DateTime g)
        {
            Gun k = Al(g);
            return k == null || k.Hedef <= 0 ? HedefSn : k.Hedef;
        }

        /// <summary>İçinde hiçbir şey kalmayan günü siler.</summary>
        public void Temizle(DateTime g)
        {
            Gun k = Al(g);
            if (k != null && k.Bos) Gunler.Remove(g.Date);
        }

        /// <summary>İzin işaretini yazar. Kaldırılınca içinde başka bir şey olmayan gün silinir.</summary>
        public void IzinYaz(DateTime gun, IzinKaydi k)
        {
            Izinler[gun.Date] = k;
            Gun g = k.Durum != IzinKaydi.Yok ? AlYadaAc(gun) : Al(gun);
            if (g == null) return;
            g.Izinli = k.Durum != IzinKaydi.Yok;
            if (k.Durum == IzinKaydi.KayitSilindi) g.Saniye = g.Gelis = g.GozSayisi = 0;
            Temizle(gun);
        }

        /// <summary>Çizim kayıtlarını başka bir defterden alır; ayarlara dokunmaz (deneme bitince).</summary>
        public void KayitlariAl(Defter k)
        {
            Gunler.Clear();
            foreach (var g in k.Gunler) Gunler[g.Key] = g.Value;
            Hatirlatilan.Clear();
            foreach (var h in k.Hatirlatilan) Hatirlatilan[h.Key] = h.Value;
            HatirlatmaGunu = k.HatirlatmaGunu;
            foreach (DateTime g in Izinler.Keys.ToList()) IzinYaz(g, Izinler[g]);     // arada işaretlenen izin kalır
        }

        public int ToplamSaniye { get { return Gunler.Values.Sum(x => x.Saniye); } }

        // ---------------------------------------------------------------- yazı
        static string Tarih(DateTime g) { return g.ToString("yyyy'-'MM'-'dd", Inv); }

        static bool TarihOku(string s, out DateTime g)
        {
            return DateTime.TryParseExact(s, "yyyy'-'MM'-'dd", Inv, DateTimeStyles.None, out g);
        }

        public string Yaz()
        {
            var sb = new StringBuilder();
            Action<string, string> s = (k, v) => sb.Append(k).Append('=').Append(v).Append("\r\n");
            s("hedefdk", HedefDk.ToString(Inv));
            s("otohedef", OtoHedef ? "1" : "0");
            if (HedefHaftasi != default(DateTime)) s("hedefhafta", Tarih(HedefHaftasi));
            if (HedefOnceki > 0) s("hedefonceki", HedefOnceki.ToString(Inv));
            if (HedefHaber.Length > 0) s("hedefhaber", HedefHaber);
            s("ogle", Ogle.ToString(@"hh\:mm", Inv));
            s("issonu", IsSonu.ToString(@"hh\:mm", Inv));
            s("cumartesi", Cumartesi ? "1" : "0");
            foreach (var t in Turler) s("tur", t.Value + "|" + t.Key);
            foreach (KaraSite x in Kara) s("kara", Tarih(x.Eklendi) + "|" + (x.Cikis == default(DateTime) ? "" : Tarih(x.Cikis)) + "|" + x.Site);
            foreach (var g in Gunler)
            {
                if (g.Value.Bos) continue;
                string t = Tarih(g.Key);
                s("gun", t + "|" + g.Value.Saniye.ToString(Inv) + "|" + g.Value.Hedef.ToString(Inv) + "|" + (g.Value.Izinli ? "1" : "0") + (g.Value.Gelis > 0 ? "|" + g.Value.Gelis.ToString(Inv) : ""));
                if (g.Value.GozSayisi > 0) s("gozsayi", t + "|" + g.Value.GozSayisi.ToString(Inv));
            }
            foreach (var i in Izinler) s("izin", i.Value.Yaz(i.Key));
            foreach (var h in Hatirlatilan) s("hatirlatma", Tarih(HatirlatmaGunu) + "|" + h.Key + "|" + h.Value.ToString(@"hh\:mm", Inv));
            if (GelisBasi != default(DateTime)) { s("gelisbasi", Tarih(GelisBasi)); s("songun", Tarih(SonGun)); }
            s("konum", Konum);
            s("tepsibilgisi", TepsiBilgisi ? "1" : "0");
            s("son", "tamam");
            return sb.ToString();
        }

        /// <summary>Dosyanın sonuna kadar yazılıp yazılmadığını söyler (elektrik kesintisinde yarım kalan dosyayı ayırmak için).</summary>
        public static bool Tam(string metin)
        {
            return metin != null && metin.Contains("son=tamam");
        }

        /// <summary>3.0 ve öncesinde elle yazılmış not ya da model adı var mı. Artık tutulmuyorlar; dosyanın bir kopyası saklanır.</summary>
        public static bool YaziVar(string metin)
        {
            foreach (string ham in metin.Split('\n'))
            {
                string x = ham.TrimEnd('\r').TrimStart('\uFEFF');
                foreach (string k in new[] { "model=", "ogrendim=", "nereden=", "biten=" }) if (x.Length > k.Length && x.StartsWith(k, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        public static Defter Oku(string metin)
        {
            var d = new Defter();
            bool plan = false;
            foreach (string ham in metin.Split('\n'))
            {
                string satir = ham.TrimEnd('\r').TrimStart('\uFEFF');
                int i = satir.IndexOf('=');
                if (i <= 0) continue;
                string k = satir.Substring(0, i), v = satir.Substring(i + 1);
                int n;
                TimeSpan ts;
                DateTime t;
                switch (k)
                {
                    case "hedefdk": if (int.TryParse(v, NumberStyles.Integer, Inv, out n) && n >= 30 && n <= 720) d.HedefDk = n; break;
                    case "otohedef": plan = true; d.OtoHedef = v != "0"; break;
                    case "hedefhafta": if (TarihOku(v, out t)) d.HedefHaftasi = t; break;
                    case "hedefonceki": if (int.TryParse(v, NumberStyles.Integer, Inv, out n) && n > 0) d.HedefOnceki = n; break;
                    case "hedefhaber": d.HedefHaber = v; break;
                    case "gelisbasi": if (TarihOku(v, out t)) d.GelisBasi = t; break;
                    case "songun": if (TarihOku(v, out t)) d.SonGun = t; break;
                    case "ogle": if (TimeSpan.TryParseExact(v, @"hh\:mm", Inv, out ts)) d.Ogle = ts; break;
                    case "issonu": if (TimeSpan.TryParseExact(v, @"hh\:mm", Inv, out ts)) d.IsSonu = ts; break;
                    case "cumartesi": d.Cumartesi = v == "1"; break;
                    case "gozsayi":
                        {
                            string[] p = v.Split('|');
                            if (p.Length == 2 && TarihOku(p[0], out t) && int.TryParse(p[1], NumberStyles.Integer, Inv, out n) && n > 0) d.AlYadaAc(t).GozSayisi = n;
                            break;
                        }
                    case "tur": if (v.Length > 2 && v[1] == '|') d.Turler[v.Substring(2)] = v[0] == Tur.Gezinme ? Tur.Diger : v[0]; break;     // 3.1'de "Diğer" demek G yazıyordu
                    case "kara":
                        {
                            string[] p = v.Split('|');
                            DateTime c = default(DateTime);
                            if (p.Length == 3 && p[2].Length > 0 && TarihOku(p[0], out t) && (p[1].Length == 0 || TarihOku(p[1], out c))) d.Kara.Add(new KaraSite { Site = p[2], Eklendi = t, Cikis = c });
                            break;
                        }
                    case "gun":
                        {
                            string[] p = v.Split('|');
                            if (p.Length < 4 || !TarihOku(p[0], out t)) break;
                            Gun g = d.AlYadaAc(t);
                            if (int.TryParse(p[1], NumberStyles.Integer, Inv, out n)) g.Saniye = Math.Max(0, Math.Min(86400, n));
                            if (int.TryParse(p[2], NumberStyles.Integer, Inv, out n) && n > 0) g.Hedef = n;
                            g.Izinli = p[3] == "1";
                            if (p.Length > 4 && int.TryParse(p[4], NumberStyles.Integer, Inv, out n) && n > 0 && n < 1440) g.Gelis = n;
                            break;
                        }
                    case "izin":
                        {
                            KeyValuePair<DateTime, IzinKaydi>? izin = IzinKaydi.Oku(v);
                            if (izin != null) d.IzinYaz(izin.Value.Key, izin.Value.Value);
                            break;
                        }
                    case "hatirlatma":
                        {
                            string[] p = v.Split('|');
                            if (p.Length == 3 && TarihOku(p[0], out t) && TimeSpan.TryParseExact(p[2], @"hh\:mm", Inv, out ts))
                            {
                                d.HatirlatmaGunu = t;
                                d.Hatirlatilan[p[1]] = ts;
                            }
                            break;
                        }
                    case "konum": d.Konum = v; break;
                    case "tepsibilgisi": d.TepsiBilgisi = v == "1"; break;
                }
            }
            // 2.1 ve öncesinin elle seçilmemiş üç saati önerilen başlangıca iner; elle seçilen hedef kalır.
            if (!plan && d.HedefDk == 180)
            {
                d.HedefOnceki = d.HedefDk;
                d.HedefDk = HedefPlani.Baslangic;
                d.HedefHaber = "ilk";
            }
            return d;
        }
    }
}
