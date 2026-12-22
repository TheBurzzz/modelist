# Modelist

Her sabah kalıp çizme zinciri ve masanın başında seni izleyen bir göz. Tek küçük pencere: kalıba geçince kronometre başlar, hedef dolunca o günün halkası kapanır ve zincire eklenir.

![Ekranlar](docs/ekranlar.png)

## Ne yapar

- **Kronometre.** Gerber'de kalıba geçince yarım dakikada kendiliğinden başlar, Başlat / Bitir ile elle de çalışır. Yalnız kalıp çizilen süreyi sayar; başka programa ya da siteye geçince durur, dönünce sürer.
- **Göz.** Gün boyu öndeki programın ve sitenin adına, orada geçen süreye bakar. Sosyal medya, dizi, alışveriş ya da oyun açılınca 3 saniyede göz çıkar, 10 saniyede kaşını çatıp ekranın ortasına geçer, 20 saniyede siteyi simge durumuna indirir. "İş için açtım" gibi bir kaçış yoktur. WhatsApp iş haberleşmesi sayılır, göz çıkmaz. Öğle arası, izinli gün ve tatil serbesttir.
- **Gün dökümü.** Günün renkli şeridi, kalıp / başka iş / oyalanma süreleri, en uzun kesintisiz çizim ve program program döküm. Okuyan herkes anlasın diye program adı değil yapılan iş yazar: asorti hesaplama, ölçü tablosu hazırlama. Arkada açık duran program yazılmaz; önde boş duran da.
- **Deneme.** Ayarlar'daki "Gözü dene" on dakikalık deneme açar: göz gerçekteki gibi çalışır, hiçbir şey kaydedilmez.
- **Kendini ayarlayan hedef.** Günde 2 saat net çizimle başlar. Her hafta başı geçen haftaya bakar: 5 günün 4'ünde halka kapandıysa hedef 15 dakika artar, 3'ünde aynı kalır, daha azsa çizilebilen süreye doğru iner. 1 ile 4 saat arasında tutar. İstenirse elle değiştirilir ya da bu ayar kapatılır.
- **Zincir.** Hedefi dolduran her gün bir halka. Bir iş günü kaçarsa zincir kopmaz, ertesi iş günü kapatınca sürer. İki iş günü üst üste kaçarsa kırılır. Hafta sonu, resmî tatil ve izinli gün sayılmaz. Yanındaki "alışkanlık 23/66" kapanan bütün halkaları sayar, kaçan gün onu geri götürmez.
- **Takvim.** Hangi gün kaç saat çizildiği; aya ve yıla geri bakma, unutulan süreyi ekleme, izinli gün işaretleme.
- **Rapor.** Haftalık ve aylık döküm: günlük ortalama, önceki dönemle karşılaştırma, "İyi durumdasın / İyiye gidiyorsun / Yerinde sayıyorsun / Kötüye gidiyorsun" ve ne kadar daha çizince düzeleceği. Kesintisiz çizim uzuyor mu, oyalanma azalıyor mu, o da görünür.
- **Yazdırma.** Gün, hafta ve ay A4'e basılır. Kâğıtta site adları yazmaz: siteler "İnternet", WhatsApp ve e-posta "Haberleşme" diye toplanır.
- **İki kısa not.** "Bugün ne öğrendin?" raporda birikir. "Nereden devam edeceksin?" kalıba dönünce ya da ertesi sabah "Kaldığın yer" olarak çıkar.
- **Model.** Halkanın içine model adı yazılır; yanındaki yuvarlağa basınca biter ve kaç saat sürdüğü rapora geçer.
- **Hatırlatma.** İş başında, yarım saat sonra, öğlede, bir saat kesintisiz çizince (mola) ve zincir o gün kopacaksa ikindi. Pencere kendisi görünür; ses çıkarmaz, yazılan yerden odağı almaz.
- **Dürüst süre.** 10 dakika klavye ve fareye dokunulmazsa o ara sayılmaz (istenirse "Say" ile eklenir). Yarım saati geçerse kronometre bırakılan saatte durur.

## Kurulum

`Modelist-Kurulum.exe` dosyasını indirip aç. Yönetici izni istemez: kendini `%LOCALAPPDATA%\Modelist` klasörüne koyar, masaüstüne kısayol, Windows açılışına başlatma ekler. .NET Framework 4.8 gerekir (Windows 10 ve 11'de hazır gelir). Yeni sürüm çıkınca Ayarlar'da "Güncelle" görünür.

## Ne kaydeder

Kayıtlar yalnız bilgisayarda, `%LOCALAPPDATA%\Modelist` klasöründe düz yazı olarak durur; bir önceki hâlleri de yanında saklanır.

- `defter.txt`: günlük süreler, notlar, ayarlar.
- `goz-2026-12.txt` (her aya bir dosya): öndeki programın adı ya da sitenin alan adı (`instagram.com` gibi), kaç saniye kalındığı ve günün dakika şeridi.

Sayfanın tam adresi, başlığı, yazılanlar ve ekran görüntüsü kaydedilmez. Hiçbir kayıt bilgisayardan çıkmaz; program internete yalnız yeni sürüm var mı diye bakmak için bağlanır. "Günü sıfırla" o günün süresini ve göz kaydını siler, "Göz beni izlesin" kapatılınca göz hiç bakmaz.

Kaldırmak için: `Modelist.exe /kaldir`

## Neye dayanıyor

| Programda | Dayanak |
|---|---|
| Saatlerin takvimde ve raporda görünmesi, çıktısının alınması | İlerlemeyi izlemek hedefe ulaşmayı artırıyor; kayıt yazılı tutulunca ve başkasıyla paylaşılınca etki büyüyor. [Harkin ve ark. 2016](https://eprints.whiterose.ac.uk/87431), 138 çalışma |
| "Yarın nereden başlayacaksın?" ve sabah "Kaldığın yer" | "Ne zaman, nerede, nasıl başlayacağım" planı hedefe ulaşmayı belirgin artırıyor. [Gollwitzer ve Sheeran 2006](https://kops.uni-konstanz.de/entities/publication/2e749bfb-8533-437c-8203-7e788c910c5f), 94 test |
| "Bugün ne öğrendin?" | İş sonunda kısa değerlendirme performansı ortalama yaklaşık %25 artırıyor. [Tannenbaum ve Cerasoli 2013](https://journals.sagepub.com/doi/abs/10.1177/0018720812448394), 46 örneklem |
| Hedefin 2 saatten başlaması ve 4 saati geçmemesi | Dikkat isteyen çalışmada 2 saatten sonra kazanç azalıyor, 4 saatten sonrası bir şey katmıyor. [Ericsson, Krampe ve Tesch-Römer 1993](https://doi.org/10.1037/0033-295X.100.3.363), derleme |
| Hedefin tutma oranına göre artıp inmesi | Kişinin kendi gidişine göre artıp azalan günlük hedef, sabit hedeften iyi sonuç verdi. [Adams ve ark. 2017](https://pmc.ncbi.nlm.nih.gov/articles/PMC5372290) (adım sayısıyla, 4 aylık deney) |
| "alışkanlık 23/66" ve bir kaçan günün sayıyı bozmaması | Yeni bir davranışın kendiliğinden yapılır hâle gelmesi ortalama 66 gün sürdü (18 ile 254 arası); tek bir gün kaçırmak süreci bozmadı. [Lally ve ark. 2010](https://doi.org/10.1002/ejsp.674), 96 kişi |
| Bir kaçan günün zinciri koparmaması | Kırılan seri isteği düşürüyor, onarma imkânı bunu yumuşatıyor. [Silverman ve Barasch 2023](https://www.colorado.edu/business/faculty-research/2023/04/19/or-track-how-broken-streaks-affect-consumer-decisions), yedi çalışma |
| Puan ve ödül olmaması, yerine bilgi veren geri bildirim | Beklenen ödüller işe olan ilgiyi azaltıyor, olumlu geri bildirim artırıyor. [Deci, Koestner ve Ryan 1999](https://pubmed.ncbi.nlm.nih.gov/10589297/), 128 çalışma |
| Göz çıkınca önüne gelen "Kalıba dön" | Dalınan uygulama açılırken araya girip vazgeçmeyi öneren ekran, açma denemelerinin üçte birinden fazlasını geri çevirdi ve denemeleri azalttı. [Grüning ve ark. 2023](https://pmc.ncbi.nlm.nih.gov/articles/PMC9974409) (telefonda yapıldı) |
| Sitenin simge durumuna inmesi | Oyalayan siteler engellenince çalışanlar odaklarını ve verimlerini daha yüksek buldu; en çok sosyal medyaya dalanlar yararlandı. [Mark, Czerwinski ve Iqbal 2018](https://www.microsoft.com/en-us/research/publication/effects-individual-differences-blocking-workplace-distractions/), 32 çalışan |
| Bir saatte bir mola | 10 dakikaya kadar molalar dinçliği biraz artırıyor, yorgunluğu biraz azaltıyor; verimde genel bir kazanç görülmedi. [Albulescu ve ark. 2022](https://journals.plos.org/plosone/article?id=10.1371/journal.pone.0272460), 22 örneklem |
| "Telefon dinlendirmiyor" | Molasını telefonda geçirenler sonraki işte daha yavaş ve daha az başarılıydı. [Kang ve Kurtzberg 2019](https://pmc.ncbi.nlm.nih.gov/articles/PMC7044622), 414 kişi |
| "Dönünce nereden devam edeceksin?" | Yarım kalan işe nereden dönüleceğini not etmek aklın orada kalmasını azaltıyor. [Leroy ve Glomb 2018](https://doi.org/10.1287/orsc.2017.1184), dört çalışma |
| Gözün altındaki kendi cümlen | "Şu olursa bunu yaparım" planı süren işi araya giren isteklerden koruyor. [Achtziger, Gollwitzer ve Sheeran 2008](https://pubmed.ncbi.nlm.nih.gov/18272806/), iki deney |
| Biten modeller ve süreleri | Emek ilerleme getirdikçe tutku artıyor. [Gielnik ve ark. 2015](https://bps.org.uk/research-digest/put-more-effort-project-and-youll-become-more-passionate-about-it) (girişimcilerle yapıldı) |

Bu tür programların etkisi gerçek ama mucize değil: 2023'teki toplu değerlendirme küçük ile orta arası buluyor ([Monge Roffarello ve De Russis](https://iris.polito.it/handle/11583/2972709)).

## Derleme

```
dotnet build Modelist.csproj -c Release
dotnet run --project test                 # zincir, kronometre, göz, rapor ve hatırlatma testleri
```

`src/Saf` pencereye bağlı olmayan mantık, `src/Arayuz` ekranlar, `src/Kurulum.cs` kurulum ve güncelleme. Simge `araclar/simge.py` ile çizilir. Ekranları örnek kayıtlarla PNG'ye çizmek için `-p:DefineConstants=ONIZLEME` ile derleyip `Modelist.exe /onizleme <klasör>` çalıştır.

Created by Şamil Yeşil
