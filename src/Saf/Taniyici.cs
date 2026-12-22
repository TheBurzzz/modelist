using System;
using System.Collections.Generic;

namespace Modelist
{
    /// <summary>
    /// Kalıp: halkayı doldurur. İş: başka iş. Oyalanma (sosyal medya, video): göz çıkar, pencereyi indirir.
    /// Oyun ve kara listedeki siteler: ilkinde pencere iner, aynı gün ikincisinde program kapanır.
    /// Gezinme: başka siteler; raporda "İnternet" altında adıyla durur, uzarsa sağ altta "İşine dön" denir.
    /// Diger: kullanıcının raporda "Diğer" dediği program ya da site.
    /// </summary>
    internal static class Tur
    {
        public const char Kalip = 'K', Is = 'I', Oyalanma = 'O', Oyun = 'X', Gezinme = 'G', Diger = 'D';
        public static bool Oyalandi(char t) { return t == Oyalanma || t == Oyun; }
        /// <summary>Raporda "Diğer" altında toplanan: sosyal medya, oyun ve kullanıcının "Diğer" dedikleri.</summary>
        public static bool Disi(char t) { return Oyalandi(t) || t == Diger; }
        /// <summary>Raporda "iş, internet" sayılan.</summary>
        public static bool IsGibi(char t) { return t == Is || t == Gezinme; }
        /// <summary>Uzarsa "İşine dön" denen: iş diye işaretlenmemiş siteler ve "Diğer" denenler.</summary>
        public static bool Gezildi(char t) { return t == Gezinme || t == Diger; }
    }

    /// <summary>Şu an önde olan yer: bir program ya da tarayıcıdaki bir site.</summary>
    internal sealed class Yer
    {
        public readonly string Ad;
        public readonly char Tur;
        public readonly bool Site;
        /// <summary>Tarayıcıda okunan alan adı; okunamadıysa ya da programsa boş.</summary>
        public readonly string Alan;
        public Yer(string ad, char tur, bool site = false, string alan = "") { Ad = ad; Tur = tur; Site = site; Alan = alan; }
    }

    /// <summary>
    /// Öndeki pencerenin hangi iş olduğunu söyler. Gerber program adları AccuMark V12.2 klasöründen alındı:
    /// Sil2000Launcher.exe'nin açtığı sil2000.exe kalıp çizimi (PDS), medpro.exe ve Marking.exe pastal, Amxplore.exe AccuMark
    /// Explorer. Kalıp yalnız çizim penceresinde sayılır.
    /// </summary>
    internal static class Taniyici
    {
        public const string GerberKalip = "Gerber, kalıp", GerberPastal = "Gerber, pastal", GerberExplorer = "AccuMark Explorer", GerberDiger = "Gerber, diğer";
        /// <summary>Masaüstü, görev çubuğu, klasörler.</summary>
        public const string Windows = "Windows";
        /// <summary>Raporu başkaları da okur: Eleman'ın adı değil, orada yapılan iş yazılır.</summary>
        public const string Eleman = "Eleman", Asorti = "Asorti hesaplama", Olcu = "Ölçü tablosu hazırlama", AsortiOlcu = "Asorti ve ölçü tablosu";

        static HashSet<string> K(string s) { return new HashSet<string>(s.Split(' ')); }

        static readonly HashSet<string> KalipExe = K("sil2000 sil2000launcher");
        static readonly HashSet<string> PastalExe = K("medpro marking markerwizard automarkedit markplot markplotpt cutgen cutgenpt cutplot order easyorder orderproc easyplan laylimit laysearch blockbuff matching annotation batch bengine amsubmit queuesubmit");
        /// <summary>Gerber'in öbür pencereleri: seri kuralı, çıt, dijitayzer, parça çıktısı, model… Klasöründen tanınır.</summary>
        static bool GerberKlasoru(string yol) { return yol.IndexOf("gerber technology", StringComparison.OrdinalIgnoreCase) >= 0; }

        static readonly Dictionary<string, string> TarayiciAdi = new Dictionary<string, string>
        {
            { "chrome", "Chrome" }, { "msedge", "Edge" }, { "firefox", "Firefox" }, { "opera", "Opera" }, { "brave", "Brave" },
            { "vivaldi", "Vivaldi" }, { "browser", "Yandex" }, { "iexplore", "Internet Explorer" }, { "chromium", "Chromium" }
        };

        /// <summary>"… kapatacağım" cümlesi için: Chrome'u, Edge'i. Tarayıcı değilse "programı".</summary>
        public static string Belirt(string exe)
        {
            string ad;
            if (!TarayiciAdi.TryGetValue(exe ?? "", out ad)) return (exe ?? "").Contains("anty") ? "tarayıcıyı" : "programı";
            string ek = ad == "Edge" || ad == "Brave" || ad == "Yandex" ? "i" : ad == "Opera" ? "yı" : ad == "Vivaldi" ? "yi" : ad == "Internet Explorer" ? "ı" : "u";
            return ad + "'" + ek;
        }

        public static bool Tarayici(string exe, string yol)
        {
            return TarayiciAdi.ContainsKey(exe) || exe.Contains("anty") || yol.IndexOf("dolphin", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Sekmeli pencerelerin başlığında sayfadan sonra gelen ek: " - Google Chrome". Yoksa boş; ayrı pencerede açılan
        /// uygulamalarda (WhatsApp) tarayıcının adı yazmaz, o yüzden onlar ayırt edilir.</summary>
        public static string TarayiciEki(string baslik)
        {
            string b = baslik ?? "";
            int i = Math.Max(b.LastIndexOf(" - ", StringComparison.Ordinal), b.LastIndexOf(" \u2014 ", StringComparison.Ordinal));
            return i < 0 ? "" : b.Substring(i);
        }

        static readonly Dictionary<string, Yer> Programlar = new Dictionary<string, Yer>();

        static void P(string exeler, string ad, char tur) { foreach (string e in exeler.Split(' ')) Programlar[e] = new Yer(ad, tur); }

        // Site: alan adının sonu → görünen ad, tür. Listede olmayan site kendi alan adıyla ve "gezinme" olarak yazılır.
        static readonly Dictionary<string, Yer> Siteler = new Dictionary<string, Yer>();
        // Adres okunamazsa pencere başlığında aranacak kelimeler
        static readonly List<KeyValuePair<string, Yer>> Kelimeler = new List<KeyValuePair<string, Yer>>();

        static void S(string alan, string ad, char tur, string kelime = null)
        {
            var y = new Yer(ad, tur, true);
            Siteler[alan] = y;
            if (kelime != null) Kelimeler.Add(new KeyValuePair<string, Yer>(Duzle(kelime), y));
        }

        static Taniyici()
        {
            P("excel et", "Excel", Tur.Is); P("winword", "Word", Tur.Is); P("wps wpsoffice", "WPS", Tur.Is); P("powerpnt wpp", "PowerPoint", Tur.Is);
            P("outlook olk hxoutlook thunderbird", "E-posta", Tur.Is);
            P("acrord32 acrobat sumatrapdf foxitreader foxitpdfreader pdfgear pdfxedit pdfviewer", "PDF", Tur.Is);
            P("asortiaraci eleman", Eleman, Tur.Is); P("kalipyedek", "Kalıp yedekleme", Tur.Is); P("cikti", "Yazdırma", Tur.Is); P("claude", "Claude", Tur.Is);
            P("explorer searchhost startmenuexperiencehost shellexperiencehost searchapp textinputhost taskmgr systemsettings", Windows, Tur.Is);
            P("anydesk", "AnyDesk", Tur.Is); P("teamviewer", "TeamViewer", Tur.Is); P("whatsapp whatsapp.root", "WhatsApp", Tur.Is);
            P("notepad notepad++", "Not Defteri", Tur.Is); P("mspaint photosapp microsoft.photos photos snippingtool screenclippinghost", "Resim", Tur.Is);
            P("vlc video.ui microsoft.media.player wmplayer mpc-hc mpc-hc64 potplayermini64", "Video", Tur.Is); P("bdcam", "Bandicam", Tur.Is); P("bandicut", "Bandicut", Tur.Is);
            P("spotify", "Spotify", Tur.Is); P("telegram", "Telegram", Tur.Oyalanma); P("discord", "Discord", Tur.Oyalanma); P("instagram", "Instagram", Tur.Oyalanma); P("tiktok", "TikTok", Tur.Oyalanma);
            P("metin2 metin2client metin2release alfa2", "Alfa2", Tur.Oyun);
            P("steam steamwebhelper epicgameslauncher riotclientux leagueclientux valorant-win64-shipping cs2 robloxplayerbeta minecraft battle.net", "Oyun", Tur.Oyun);

            S("alfa2.org", "Alfa2", Tur.Oyun, "alfa2"); S("alfa2.com", "Alfa2", Tur.Oyun); S("kader2.com", "Kader2", Tur.Oyun, "kader2"); S("metin2.com", "Metin2", Tur.Oyun, "metin2");
            S("poki.com", "Oyun sitesi", Tur.Oyun); S("crazygames.com", "Oyun sitesi", Tur.Oyun); S("oyunskor.com", "Oyun sitesi", Tur.Oyun); S("chess.com", "Chess", Tur.Oyun);
            S("youtube.com", "YouTube", Tur.Oyalanma, "youtube"); S("youtu.be", "YouTube", Tur.Oyalanma);
            S("instagram.com", "Instagram", Tur.Oyalanma, "instagram"); S("facebook.com", "Facebook", Tur.Oyalanma, "facebook"); S("tiktok.com", "TikTok", Tur.Oyalanma, "tiktok");
            S("x.com", "X", Tur.Oyalanma); S("twitter.com", "X", Tur.Oyalanma); S("reddit.com", "Reddit", Tur.Oyalanma, "reddit"); S("twitch.tv", "Twitch", Tur.Oyalanma, "twitch"); S("kick.com", "Kick", Tur.Oyalanma);
            S("netflix.com", "Netflix", Tur.Oyalanma, "netflix"); S("discord.com", "Discord", Tur.Oyalanma, "discord"); S("eksisozluk.com", "Ekşi Sözlük", Tur.Oyalanma, "ekşi sözlük"); S("pinterest.com", "Pinterest", Tur.Oyalanma, "pinterest");
            S("trendyol.com", "Trendyol", Tur.Gezinme, "trendyol"); S("hepsiburada.com", "Hepsiburada", Tur.Gezinme, "hepsiburada"); S("n11.com", "n11", Tur.Gezinme); S("amazon.com.tr", "Amazon", Tur.Gezinme); S("sahibinden.com", "Sahibinden", Tur.Gezinme, "sahibinden"); S("dolap.com", "Dolap", Tur.Gezinme);
            S("onedio.com", "Onedio", Tur.Gezinme); S("mynet.com", "Mynet", Tur.Gezinme);
            S("snapchat.com", "Snapchat", Tur.Oyalanma, "snapchat"); S("threads.net", "Threads", Tur.Oyalanma); S("threads.com", "Threads", Tur.Oyalanma); S("web.telegram.org", "Telegram", Tur.Oyalanma, "telegram web");
            S("dailymotion.com", "Dailymotion", Tur.Oyalanma); S("exxen.com", "Exxen", Tur.Oyalanma); S("primevideo.com", "Prime Video", Tur.Oyalanma, "prime video"); S("disneyplus.com", "Disney+", Tur.Oyalanma, "disney+"); S("tabii.com", "Tabii", Tur.Oyalanma); S("gain.tv", "GAİN", Tur.Oyalanma); S("hbomax.com", "HBO Max", Tur.Oyalanma); S("max.com", "HBO Max", Tur.Oyalanma);
            S("temu.com", "Temu", Tur.Gezinme, "temu"); S("shein.com", "Shein", Tur.Gezinme); S("letgo.com", "Letgo", Tur.Gezinme);
            S("whatsapp.com", "WhatsApp", Tur.Is, "whatsapp"); S("mail.google.com", "Gmail", Tur.Is, "gmail"); S("claude.ai", "Claude", Tur.Is, "claude"); S("github.com", "GitHub", Tur.Is, "github");
            S("open.spotify.com", "Spotify", Tur.Is, "spotify");
            S("translate.google.com", "Google Çeviri", Tur.Is); S("translate.google.com.tr", "Google Çeviri", Tur.Is); S("images.google.com", "Google Görseller", Tur.Is); S("maps.google.com", "Google Haritalar", Tur.Is); S("drive.google.com", "Google Drive", Tur.Is); S("docs.google.com", "Google Dokümanlar", Tur.Is);
            S("photos.google.com", "Google Fotoğraflar", Tur.Is); S("calendar.google.com", "Google Takvim", Tur.Is); S("meet.google.com", "Google Meet", Tur.Is); S("gemini.google.com", "Gemini", Tur.Is); S("news.google.com", "Google Haberler", Tur.Gezinme); S("play.google.com", "Google Play", Tur.Gezinme); S("sites.google.com", "sites.google.com", Tur.Gezinme);
            S("google.com", "Google", Tur.Is); S("google.com.tr", "Google", Tur.Is); S("bing.com", "Bing", Tur.Is); S("yandex.com.tr", "Yandex", Tur.Is); S("yandex.com", "Yandex", Tur.Is); S("deepl.com", "DeepL", Tur.Is);
            S("outlook.com", "E-posta", Tur.Is); S("live.com", "E-posta", Tur.Is); S("office.com", "Office", Tur.Is); S("office365.com", "E-posta", Tur.Is); S("sharepoint.com", "OneDrive", Tur.Is); S("wetransfer.com", "WeTransfer", Tur.Is);
            S("gerbertechnology.com", "Gerber", Tur.Is); S("lectra.com", "Gerber", Tur.Is); S("chatgpt.com", "ChatGPT", Tur.Is); S("anydesk.com", "AnyDesk", Tur.Is);
        }

        /// <summary>Eleman'da hangi aracın açık olduğu, Eleman'ın kendi kaydındaki "eleman-son"dan. Ana sayfadaysa önceki iş sürer.</summary>
        public static string ElemanIsi(string kayit, string onceki)
        {
            const string ara = "\"eleman-son\":\"";
            string k = kayit ?? "";
            for (int i = k.IndexOf(ara, StringComparison.Ordinal); i >= 0; i = k.IndexOf(ara, i + 1, StringComparison.Ordinal))
            {
                if (i > 0 && k[i - 1] == '\\') continue;        // başka bir kaydın içindeki yazı
                int b = i + ara.Length, s = k.IndexOf('"', b);
                string v = s < 0 ? "" : k.Substring(b, s - b);
                if (v == "asorti") return Asorti;
                if (v == "olcu") return Olcu;
                break;
            }
            return onceki ?? AsortiOlcu;
        }

        /// <summary>
        /// Bu kadar dokunulmazsa orada durulan süre yazılmaz (baştan silinir). Gerber'de iki, çoğu zaman
        /// boş açık duran Eleman'da bir dakika, oyalanmada (video izlerken dokunulmaz) yirmi, okunan öbür yerlerde beş.
        /// </summary>
        public static TimeSpan BosSiniri(Yer y)
        {
            if (Tur.Oyalandi(y.Tur)) return TimeSpan.FromMinutes(20);
            if (GerberMi(y)) return Sayac.AraSiniri;
            return TimeSpan.FromMinutes(y.Ad == Asorti || y.Ad == Olcu || y.Ad == AsortiOlcu ? 1 : 5);
        }

        public static bool GerberMi(Yer y) { return y.Ad == GerberKalip || y.Ad == GerberPastal || y.Ad == GerberExplorer || y.Ad == GerberDiger; }

        /// <summary>Türü raporda değiştirilebilir mi: sosyal medya, oyun ve Gerber'in kendisi değiştirilemez; kaçış yolu olmasın.</summary>
        public static bool Degisir(YerSuresi y)
        {
            if (y.Tur == Tur.Kalip || y.Tur == Tur.Oyun) return false;
            foreach (Yer s in Siteler.Values) if (s.Ad == y.Ad && Tur.Oyalandi(s.Tur)) return false;
            foreach (Yer p in Programlar.Values) if (p.Ad == y.Ad && Tur.Oyalandi(p.Tur)) return false;
            return true;
        }

        /// <param name="exe">Küçük harfle, uzantısız program adı</param>
        /// <param name="site">Tarayıcıdaki sitenin alan adı; okunamadıysa boş</param>
        public static Yer Bul(string exe, string yol, string aciklama, string baslik, string site)
        {
            if (KalipExe.Contains(exe)) return new Yer(GerberKalip, Tur.Kalip);
            if (PastalExe.Contains(exe)) return new Yer(GerberPastal, Tur.Is);
            if (exe == "amxplore") return new Yer(GerberExplorer, Tur.Is);
            if (GerberKlasoru(yol)) return new Yer(GerberDiger, Tur.Is);
            if (Tarayici(exe, yol)) return Internet(exe, baslik, site);
            Yer y;
            if (Programlar.TryGetValue(exe, out y)) return y;
            string ad = (aciklama ?? "").Trim();
            if (ad.Length == 0) ad = exe.Length > 0 ? char.ToUpperInvariant(exe[0]) + exe.Substring(1) : "Bilinmeyen";
            if (ad.Length > 32) ad = ad.Substring(0, 32).Trim();
            return new Yer(ad.Replace('|', ' '), Tur.Is);
        }

        /// <summary>Küçük harf, noktasız ı'lar i. Türkçe küçültme "Instagram"ı "ınstagram" yapardı, o yüzden kullanılmaz.</summary>
        static string Duzle(string s)
        {
            return (s ?? "").Replace('İ', 'i').ToLowerInvariant().Replace('ı', 'i');
        }

        static bool Iceriyor(string s, params string[] parca) { foreach (string p in parca) if (s.IndexOf(p, StringComparison.Ordinal) >= 0) return true; return false; }

        static Yer Internet(string exe, string baslik, string site)
        {
            string b = Duzle(baslik);
            // Eleman, WebView2 yoksa Edge / Chrome penceresinde açılır.
            if (b.StartsWith("asorti araci", StringComparison.Ordinal)) return new Yer(Asorti, Tur.Is);
            if (b.StartsWith("ölçü tablosu araci", StringComparison.Ordinal)) return new Yer(Olcu, Tur.Is);
            if (b.StartsWith("eleman", StringComparison.Ordinal)) return new Yer(Eleman, Tur.Is);
            if (site == "pdf" || (string.IsNullOrEmpty(site) && b.Contains(".pdf"))) return new Yer("PDF", Tur.Is);
            string ad;
            if (site == BosSayfa) return new Yer(TarayiciAdi.TryGetValue(exe, out ad) ? ad : "Tarayıcı", Tur.Is, true);
            // Adres Google diyor, sayfanın başlığı demiyor: adres çubuğu yenilenmemiş, asıl site bilinmiyor.
            if ((site == "google.com" || site == "google.com.tr") && b.Length > 0 && b.Replace("google chrome", "").IndexOf("google", StringComparison.Ordinal) < 0) return new Yer(BaskaSite, Tur.Gezinme, true);
            if (!string.IsNullOrEmpty(site))
            {
                for (string s = site; ; )
                {
                    Yer y;
                    if (Siteler.TryGetValue(s, out y)) return new Yer(y.Ad, y.Tur, true, site);
                    int i = s.IndexOf('.');
                    if (i < 0 || s.IndexOf('.', i + 1) < 0) break;
                    s = s.Substring(i + 1);
                }
                if (site.StartsWith("mail.", StringComparison.Ordinal) || site.StartsWith("webmail.", StringComparison.Ordinal) || site.StartsWith("posta.", StringComparison.Ordinal)) return new Yer("E-posta", Tur.Is, true, site);
                char tur = Iceriyor(site, "oyun", "game", "metin2") ? Tur.Oyun : Iceriyor(site, "dizi", "film", "izle", "bahis", "casino", "sinema") ? Tur.Oyalanma : YerelAdres(site) ? Tur.Is : Tur.Gezinme;
                return new Yer(site.Length > 32 ? site.Substring(0, 32) : site, tur, true, site);
            }
            // Aramada geçen kelime o siteye girildiği anlamına gelmez.
            if (b.Contains("google'da ara") || b.Contains("google search")) return Siteler["google.com"];
            foreach (var k in Kelimeler) if (b.Contains(k.Key)) return k.Value;
            return new Yer(TarayiciAdi.TryGetValue(exe, out ad) ? ad : "Tarayıcı", Tur.Is, true);
        }

        /// <summary>Yazıcının ya da bu bilgisayardaki bir programın sayfası (127.0.0.1, 192.168.1.20).</summary>
        static bool YerelAdres(string site)
        {
            if (site == "localhost") return true;
            foreach (char c in site) if (!char.IsDigit(c) && c != '.') return false;
            return true;
        }

        /// <summary>Tarayıcıda site olmayan sayfa açık (yeni sekme, ayarlar, geçmiş): başlığa bakıp site aranmaz.</summary>
        public const string BosSayfa = "-";
        /// <summary>Hangi site olduğu okunamadı.</summary>
        public const string BaskaSite = "Başka site";

        static readonly HashSet<string> Haberlesme = new HashSet<string> { "WhatsApp", "E-posta", "Gmail" };
        public static bool HaberlesmeMi(YerSuresi v) { return Haberlesme.Contains(v.Ad); }
        /// <summary>Raporda "İnternet" başlığının altına giren site.</summary>
        public static bool InternetMi(YerSuresi v) { return v.Site && !HaberlesmeMi(v) && !Tur.Disi(v.Tur); }
        /// <summary>
        /// Yazdırılan rapordaki satır adı. Kâğıtta site adı yazmaz: siteler "İnternet", sosyal medya ve oyun "Diğer" olur.
        /// E-posta kendi adıyla, WhatsApp "Yazışma" diye durur; ikisine birden "Haberleşme" denince telefonla konuşma sanılıyordu.
        /// </summary>
        public static string KagitAdi(YerSuresi v)
        {
            if (Tur.Disi(v.Tur)) return "Diğer";
            if (v.Ad == "WhatsApp") return "Yazışma";
            return HaberlesmeMi(v) ? "E-posta" : v.Site ? "İnternet" : v.Ad;
        }
        /// <summary>Ekranda yazacak ad: tarayıcının kendisi görünüyorsa boş sekmedir.</summary>
        public static string SiteYazisi(string ad) { return TarayiciAdi.ContainsValue(ad) || ad == "Tarayıcı" ? "Boş sekme" : ad; }

        /// <summary>Siteleri "İnternet" başlığı altında toplar, çoktan aza. Tek site varsa başlıksız, kendi adıyla kalır.</summary>
        public static List<YerSuresi> Internetle(List<YerSuresi> l)
        {
            List<YerSuresi> alt = l.FindAll(InternetMi);
            if (alt.Count < 2) return l;
            alt.Sort((a, b) => b.Saniye.CompareTo(a.Saniye));
            int sn = 0;
            foreach (YerSuresi v in alt) sn += v.Saniye;
            List<YerSuresi> r = l.FindAll(v => !InternetMi(v));
            int i = r.FindIndex(v => v.Saniye < sn);
            r.Insert(i < 0 ? r.Count : i, new YerSuresi { Ad = "İnternet", Tur = Tur.Is, Saniye = sn, Alt = alt });
            return r;
        }

        /// <summary>Adres çubuğundaki yazıdan yalnız siteyi alır ("https://play.alfa2.org/oyun?x=1" → "play.alfa2.org"). Adres değilse boş.</summary>
        public static string SiteAdi(string adres)
        {
            string s = (adres ?? "").Trim();
            if (s.Length == 0 || s.IndexOf(' ') >= 0 && s.IndexOf("://", StringComparison.Ordinal) < 0) return "";
            string kucuk = s.ToLowerInvariant();
            int soru = kucuk.IndexOfAny(new[] { '?', '#' });
            if ((soru < 0 ? kucuk : kucuk.Substring(0, soru)).EndsWith(".pdf", StringComparison.Ordinal)) return "pdf";
            int i = kucuk.IndexOf("://", StringComparison.Ordinal);
            if (i >= 0)
            {
                string sema = kucuk.Substring(0, i);
                if (sema != "http" && sema != "https") return "";
                kucuk = kucuk.Substring(i + 3);
            }
            int son = kucuk.IndexOfAny(new[] { '/', '?', '#' });
            string kalan = son >= 0 ? kucuk.Substring(son) : "";
            if (son >= 0) kucuk = kucuk.Substring(0, son);
            int at = kucuk.LastIndexOf('@');
            if (at >= 0) kucuk = kucuk.Substring(at + 1);
            int iki = kucuk.LastIndexOf(':');
            if (iki >= 0) kucuk = kucuk.Substring(0, iki);
            if (kucuk.StartsWith("www.", StringComparison.Ordinal)) kucuk = kucuk.Substring(4);
            if (kucuk.IndexOf('.') <= 0 || kucuk.EndsWith(".", StringComparison.Ordinal)) return "";
            foreach (char c in kucuk) if (!char.IsLetterOrDigit(c) && c != '.' && c != '-') return "";
            if (kucuk == "google.com" || kucuk == "google.com.tr")
            {
                // Google'ın aynı adresteki öbür yüzleri
                if (kalan.StartsWith("/maps", StringComparison.Ordinal)) return "maps.google.com";
                if (kalan.Contains("udm=2&") || kalan.EndsWith("udm=2", StringComparison.Ordinal) || kalan.Contains("tbm=isch")) return "images.google.com";
            }
            return kucuk;
        }
    }
}
