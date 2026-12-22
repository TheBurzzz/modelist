using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Modelist
{
    /// <summary>Bir program ya da sitede geçen süre.</summary>
    internal sealed class YerSuresi
    {
        public string Ad;
        public char Tur;
        public bool Site;
        public int Saniye;
        /// <summary>Başlık satırıysa altındakiler ("İnternet"in altındaki siteler); değilse null.</summary>
        public List<YerSuresi> Alt;
    }

    /// <summary>Gözün bir günde gördükleri: hangi yerde kaç saniye ve dakika dakika şerit.</summary>
    internal sealed class GozGunu
    {
        public readonly List<YerSuresi> Yerler = new List<YerSuresi>();
        /// <summary>Günün dakikası → Yerler sırası. Kayıt olmayan dakika: bilgisayar başında değil.</summary>
        public readonly SortedDictionary<int, int> Dakikalar = new SortedDictionary<int, int>();

        public int Sira(Yer y)
        {
            for (int i = 0; i < Yerler.Count; i++) if (Yerler[i].Ad == y.Ad && Yerler[i].Site == y.Site) { Yerler[i].Tur = y.Tur; return i; }
            Yerler.Add(new YerSuresi { Ad = y.Ad, Tur = y.Tur, Site = y.Site });
            return Yerler.Count - 1;
        }

        public int Toplam(Func<char, bool> tur) { return Yerler.Where(x => tur(x.Tur)).Sum(x => x.Saniye); }

        /// <summary>En uzun kesintisiz kalıp (dakika). İki dakikaya kadar başka işe bakmak bozmaz, oyalanmak bozar.</summary>
        public int EnUzunKalip()
        {
            int en = 0, bas = -1, son = -1;
            foreach (var d in Dakikalar)
            {
                char t = Yerler[d.Value].Tur;
                if (t == Tur.Kalip)
                {
                    if (bas < 0 || d.Key - son > 3) bas = d.Key;
                    son = d.Key;
                    en = Math.Max(en, son - bas + 1);
                }
                else if (Tur.Oyalandi(t)) bas = -1;
            }
            return en;
        }

        public GozGunu Kopya()
        {
            var k = new GozGunu();
            foreach (YerSuresi y in Yerler) k.Yerler.Add(new YerSuresi { Ad = y.Ad, Tur = y.Tur, Site = y.Site, Saniye = y.Saniye });
            foreach (var d in Dakikalar) k.Dakikalar[d.Key] = d.Value;
            return k;
        }

        public struct Parca { public int Bas, Son, Sira; }

        /// <summary>Şeridi ardışık parçalara çevirir (Bas dahil, Son hariç; dakika).</summary>
        public List<Parca> Parcalar()
        {
            var l = new List<Parca>();
            foreach (var d in Dakikalar)
            {
                if (l.Count > 0 && l[l.Count - 1].Son == d.Key && l[l.Count - 1].Sira == d.Value)
                {
                    Parca p = l[l.Count - 1];
                    p.Son = d.Key + 1;
                    l[l.Count - 1] = p;
                }
                else l.Add(new Parca { Bas = d.Key, Son = d.Key + 1, Sira = d.Value });
            }
            return l;
        }
    }

    /// <summary>Gözün defteri. Saniye saniye işlenir, uzun dokunmama olunca geri alınır, ay ay ayrı dosyaya yazılır.</summary>
    internal sealed class GozDefteri
    {
        public readonly SortedDictionary<DateTime, GozGunu> Gunler = new SortedDictionary<DateTime, GozGunu>();

        // Son yarım saatin izi: dokunulmadığı anlaşılan süreyi geri almak için.
        struct Iz { public DateTime Zaman; public int Saniye, Sira; }
        readonly List<Iz> izler = new List<Iz>();

        // Dolmakta olan dakika
        DateTime dakika;
        readonly Dictionary<int, int> dakikada = new Dictionary<int, int>();

        public GozGunu Al(DateTime g)
        {
            GozGunu k;
            return Gunler.TryGetValue(g.Date, out k) ? k : null;
        }

        /// <summary>O gün görülen ilk dakika; hiç görülmediyse null.</summary>
        public DateTime? IlkGorulen(DateTime gun)
        {
            GozGunu g = Al(gun);
            if (g != null) foreach (int dk in g.Dakikalar.Keys) return gun.Date.AddMinutes(dk);
            return null;
        }

        /// <summary>O gün kalıpta görülen son dakikanın sonu; hiç görülmediyse null.</summary>
        public DateTime? SonKalip(DateTime gun)
        {
            GozGunu g = Al(gun);
            if (g == null) return null;
            int son = -1;
            foreach (var x in g.Dakikalar) if (g.Yerler[x.Value].Tur == Tur.Kalip) son = x.Key;
            return son < 0 ? (DateTime?)null : gun.Date.AddMinutes(son + 1);
        }

        static DateTime Dk(DateTime t) { return new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0); }

        public void Isle(DateTime simdi, int sn, Yer y)
        {
            if (sn <= 0) return;
            GozGunu g = Al(simdi);
            if (g == null) Gunler[simdi.Date] = g = new GozGunu();
            int i = g.Sira(y);
            g.Yerler[i].Saniye += sn;
            if (izler.Count > 0 && izler[0].Zaman.Date != simdi.Date) izler.Clear();
            izler.Add(new Iz { Zaman = simdi, Saniye = sn, Sira = i });
            if (izler.Count > 2400) izler.RemoveRange(0, izler.Count - 2000);

            if (Dk(simdi) != dakika) { dakika = Dk(simdi); dakikada.Clear(); }
            int t;
            dakikada.TryGetValue(i, out t);
            dakikada[i] = t + sn;
            // Dakikanın rengi: o dakikada en çok kalınan yer
            g.Dakikalar[simdi.Hour * 60 + simdi.Minute] = dakikada.OrderByDescending(x => x.Value).ThenBy(x => x.Key).First().Key;
        }

        /// <summary>Ne yapıldığı sonradan belli olan sürenin o günkü payını asıl yerine taşır.</summary>
        public void Birlestir(DateTime gun, string belirsiz, Yer asil)
        {
            GozGunu g = Al(gun);
            int b = g == null ? -1 : g.Yerler.FindIndex(y => y.Ad == belirsiz && y.Saniye > 0);
            if (b < 0) return;
            int a = g.Sira(asil);
            g.Yerler[a].Saniye += g.Yerler[b].Saniye;
            g.Yerler[b].Saniye = 0;
            foreach (int d in g.Dakikalar.Where(x => x.Value == b).Select(x => x.Key).ToList()) g.Dakikalar[d] = a;
            for (int i = 0; i < izler.Count; i++) if (izler[i].Sira == b) izler[i] = new Iz { Zaman = izler[i].Zaman, Saniye = izler[i].Saniye, Sira = a };
            int t, t2;
            if (!dakikada.TryGetValue(b, out t)) return;
            dakikada.Remove(b);
            dakikada.TryGetValue(a, out t2);
            dakikada[a] = t + t2;
        }

        /// <summary>Verilen andan sonrasını siler (başında kimse yokmuş).</summary>
        public void GeriAl(DateTime bas)
        {
            GozGunu g = Al(bas);
            if (g == null) return;
            for (int k = izler.Count - 1; k >= 0 && izler[k].Zaman > bas; k--)
            {
                YerSuresi y = g.Yerler[izler[k].Sira];
                y.Saniye = Math.Max(0, y.Saniye - izler[k].Saniye);
                izler.RemoveAt(k);
            }
            int ilk = bas.Hour * 60 + bas.Minute + (bas.Second >= 30 ? 1 : 0);
            foreach (int d in g.Dakikalar.Keys.Where(x => x >= ilk).ToList()) g.Dakikalar.Remove(d);
            dakikada.Clear();
        }

        /// <summary>Günü verilen hâline döndürür (deneme bitince); null ise siler.</summary>
        public void Koy(DateTime g, GozGunu k)
        {
            GunuSil(g);
            if (k != null) Gunler[g.Date] = k;
        }

        public void GunuSil(DateTime g)
        {
            Gunler.Remove(g.Date);
            izler.Clear();
            dakikada.Clear();
        }

        /// <summary>Bir dönemin toplamı, çoktan aza.</summary>
        public List<YerSuresi> Topla(DateTime bas, DateTime son)
        {
            var d = new Dictionary<string, YerSuresi>();
            foreach (var g in Gunler)
            {
                if (g.Key < bas || g.Key > son) continue;
                foreach (YerSuresi y in g.Value.Yerler)
                {
                    if (y.Saniye <= 0) continue;
                    string k = (y.Site ? "s" : "p") + y.Ad;
                    YerSuresi t;
                    if (!d.TryGetValue(k, out t)) d[k] = t = new YerSuresi { Ad = y.Ad, Site = y.Site };
                    t.Tur = y.Tur;
                    t.Saniye += y.Saniye;
                }
            }
            return d.Values.OrderByDescending(x => x.Saniye).ToList();
        }

        /// <summary>Gözün baktığı gün sayısı ve oyalanılan toplam süre.</summary>
        public int GunSayisi(DateTime bas, DateTime son) { return Gunler.Count(x => x.Key >= bas && x.Key <= son && x.Value.Yerler.Any(y => y.Saniye > 0)); }

        // ---------------------------------------------------------------- yazı (bir ay)
        public string Yaz(DateTime ay)
        {
            var sb = new StringBuilder();
            foreach (var g in Gunler)
            {
                if (g.Key.Year != ay.Year || g.Key.Month != ay.Month) continue;
                string t = g.Key.ToString("yyyy'-'MM'-'dd", Defter.Inv);
                for (int i = 0; i < g.Value.Yerler.Count; i++)
                {
                    YerSuresi y = g.Value.Yerler[i];
                    sb.Append("yer=").Append(t).Append('|').Append(y.Tur).Append('|').Append(y.Site ? 's' : 'p').Append('|')
                        .Append(y.Saniye.ToString(Defter.Inv)).Append('|').Append(y.Ad.Replace("\r", " ").Replace("\n", " ")).Append("\r\n");
                }
                if (g.Value.Dakikalar.Count > 0)
                    sb.Append("serit=").Append(t).Append('|').Append(string.Join(",", g.Value.Parcalar().Select(p => p.Bas + "+" + (p.Son - p.Bas) + ":" + p.Sira))).Append("\r\n");
            }
            sb.Append("son=tamam\r\n");
            return sb.ToString();
        }

        /// <summary>Bir ayın dosyasını ekler.</summary>
        public void Oku(string metin)
        {
            foreach (string ham in metin.Split('\n'))
            {
                string s = ham.TrimEnd('\r').TrimStart('\uFEFF');
                bool yer = s.StartsWith("yer=", StringComparison.Ordinal), serit = s.StartsWith("serit=", StringComparison.Ordinal);
                if (!yer && !serit) continue;
                string[] p = s.Substring(s.IndexOf('=') + 1).Split(new[] { '|' }, yer ? 5 : 2);
                DateTime t;
                if (p.Length < 2 || !DateTime.TryParseExact(p[0], "yyyy'-'MM'-'dd", Defter.Inv, DateTimeStyles.None, out t)) continue;
                GozGunu g = Al(t);
                if (g == null) Gunler[t] = g = new GozGunu();
                int n;
                if (yer)
                {
                    if (p.Length == 5 && p[1].Length == 1 && int.TryParse(p[3], NumberStyles.Integer, Defter.Inv, out n))
                        g.Yerler.Add(new YerSuresi { Tur = p[1][0], Site = p[2] == "s", Saniye = Math.Max(0, Math.Min(86400, n)), Ad = p[4] });
                    continue;
                }
                foreach (string parca in p[1].Split(','))
                {
                    int a = parca.IndexOf('+'), b = parca.IndexOf(':'), bas, uz, sira;
                    if (a <= 0 || b <= a || !int.TryParse(parca.Substring(0, a), out bas) || !int.TryParse(parca.Substring(a + 1, b - a - 1), out uz) || !int.TryParse(parca.Substring(b + 1), out sira)) continue;
                    if (sira < 0 || sira >= g.Yerler.Count) continue;
                    for (int d = Math.Max(0, bas); d < bas + uz && d < 1440; d++) g.Dakikalar[d] = sira;
                }
            }
        }
    }
}
