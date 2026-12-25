# Modelist

Masanın başında bütün gün seni izleyen bir göz ve her gün büyüyen bir kalıp çizme zinciri. Başlatma, durdurma, yazı yazma yok: bilgisayara ilk dokunduğun an gün başlar, Gerber'de kalıpta geçen süre kendiliğinden sayılır, hedef dolunca o günün halkası kapanır ve zincire eklenir.

**İndir:** [bilgisayar için](https://github.com/TheBurzzz/modelist/raw/main/Modelist-Kurulum.exe), [Android telefon için](https://github.com/TheBurzzz/modelist/blob/main/mobil/apk/Modelist-3.5.0.apk) (açılan sayfada sağdaki `⋯`, sonra **Download**)

![Ekranlar](docs/ekranlar.png)

## Ne yapar

- **Bütün günü kendisi izler.** Bilgisayar açık ama kimse dokunmuyorsa iş başı yapılmamış sayılır; ilk dokunuşla gün başlar. Yalnız Gerber'in kalıp çizim penceresinde geçen süre halkaya yazılır; AccuMark Explorer ve pastal ayrı iştir. Çizerken nota, ölçüye bakmak için pencere aşağı alınabilir: bir dakika içinde dönülürse aradaki süre de çizimdir, dönülmezse o dakika da yazılmaz. Oyuna ya da sosyal medyaya geçince beklenmez. Gerber önde açık dursa da iki dakika tıklanmazsa çizim bırakılmış sayılır: o iki dakika silinir, yeniden tıklanana kadar da sayılmaz. Öbür programlarda bu sınır beş dakikadır. Masa titreyince ya da çarpınca oynayan fare dokunma sayılmaz.
- **Simgedeki ışık.** Saatin yanındaki simgenin sağ altında küçük bir ışık yanar: yeşilse kalıbın süresi o an sayılıyor, kırmızıysa sayılmıyor. Sayıp saymadığını görmek için programı açmak gerekmez.
- **Göz.** Sosyal medya ya da video sitesi açılınca 3 saniyede göz çıkar, 10 saniyede kaşını çatıp ekranın ortasına geçer, 20 saniyede pencereyi simge durumuna indirir; Chrome eklentisi kuruluysa yalnız o sekmeyi kapatır. "İş için açtım" gibi bir kaçış yoktur. WhatsApp iş haberleşmesi sayılır, göz çıkmaz. Öğle arası, iş sonrası, iş günü olmayan gün serbesttir.
- **Kara liste.** Kesinlikle girilmeyecek siteler. İlk girişte geri sayım bitince pencere iner (eklentiyle: sekme kapanır); aynı gün yine girilirse ikinci geri sayımın sonunda tarayıcı bütün sekmeleriyle kapanır. Ayrı pencerede açılan WhatsApp Web açık kalır. Oyunlar hep listededir, istenen site linki yapıştırılarak eklenir. Eklendiği gün hemen çıkarılabilir, sonraki günlerde çıkarma ertesi gün geçerli olur.
- **"İşine dön."** Haber, alışveriş gibi başka sitelerde önce ne yapıldığına bakar; iki dakika gezinilirse sağ altta küçük bir haber çıkar, beş dakikada bir yineler. Chrome'u açmak ya da Google'da aramak sayılmaz. İş için kullanılan site raporda "İş" diye işaretlenebilir.
- **Chrome eklentisi.** İsteğe bağlı. Girilen siteyi Chrome'un kendisi bildirir, geri sayım bitince pencere inmez, yalnız o sekme kapanır. Kurulumu aşağıda.
- **Ekranda ele vermez.** Göz çıkınca da ana sayfada da ne açıldığı yazmaz, yalnız "Kalıp bekliyor" der. Raporda sosyal medya, video ve oyun "Diğer" satırıdır; adları yalnız o satıra basınca görünür.
- **Kendini ayarlayan hedef.** Günde 2 saat net çizimle başlar. Her hafta başı geçen haftaya bakar: 5 günün 4'ünde halka kapandıysa hedef 15 dakika artar, 3'ünde aynı kalır, daha azsa çizilebilen süreye doğru iner. 1 ile 4 saat arasında tutar. İstenirse elle değiştirilir ya da bu ayar kapatılır.
- **Zincir.** Hedefi dolduran her gün bir halka. Bir iş günü kaçarsa zincir kopmaz, ertesi iş günü kapatınca sürer. İki iş günü üst üste kaçarsa kırılır. Hafta sonu, resmî tatil, izinli gün ve bilgisayara hiç dokunulmayan gün sayılmaz. Yanındaki "alışkanlık 23/66" kapanan bütün halkaları sayar, kaçan gün onu geri götürmez.
- **Takvim.** Hangi gün kaç saat çizildiği; aya ve yıla geri bakma. İzin günleri de buradan işaretlenir.
- **İzinli gün.** Hasta, izinde ya da tatilde olunan gün, bilgisayardan da telefondan da, önceden de işaretlenir: takvimde güne basıp "İzinli işaretle", sonra oklarla kaç iş günü süreceği. O gün bilgisayara kim dokunursa dokunsun göz kapalıdır: hiçbir şey sayılmaz, kaydedilmez, uyarı çıkmaz, zincir bozulmaz. Gün başladıktan sonra işaretlenirse, işaretten sonra yazılanlar ve on dakikadan kısa dokunmalar silinir; daha uzun kayıt, erken çıkılan gün olabilir diye durur, istenirse "Bu kayıt benim değil" ile silinir. İzinli güne gelinirse ana sayfadaki "İşteyim, saymaya başla" yeter.
- **Rapor.** Gün, hafta ve ay: kalıp / iş ve internet / diğer süreleri, en uzun kesintisiz çizim, program program döküm; "İnternet"in altında girilen siteler kendi adıyla ve süresiyle, önceki dönemle karşılaştırma, "İyi durumdasın / İyiye gidiyorsun / Yerinde sayıyorsun / Kötüye gidiyorsun" ve ne kadar daha çizince düzeleceği. Okuyan herkes anlasın diye program adı değil yapılan iş yazar: asorti hesaplama, ölçü tablosu hazırlama. Arkada ya da önde boş duran program yazılmaz.
- **Yazdırma ve PDF.** Gün, hafta ve ay A4'e basılır ya da PDF olarak kaydedilir; ikisi aynı sayfadır. Kâğıtta site adı yazmaz: siteler "İnternet", WhatsApp "Yazışma", sosyal medya ve oyun "Diğer" diye toplanır; e-posta kendi adıyla durur.
- **Uyarılar.** İşe gelince, yarım saat sonra, sabah kalıptan uzak kalınca, öğlede, bir saat kesintisiz çizince (mola), halka kapanınca ve zincir o gün kopacaksa ikindi. Hepsi sağ altta küçük bir haber olarak çıkar, ses çıkarmaz, yazılan yerden odağı almaz. Mola haberi çarpıya basılana kadar durur, öbürleri kendiliğinden gider. Pencere kendiliğinden yalnız göz için açılır.
- **Deneme.** Ayarlar'daki "Gözü dene" on dakikalık deneme açar: göz gerçekteki gibi çalışır (Chrome'u da kapatır), hiçbir şey kaydedilmez.

## Kurulum

`Modelist-Kurulum.exe` dosyasını indirip aç. Yönetici izni istemez: kendini `%LOCALAPPDATA%\Modelist` klasörüne koyar, masaüstüne kısayol, Windows açılışına başlatma ekler. .NET Framework 4.8 gerekir (Windows 10 ve 11'de hazır gelir). Yeni sürüm çıkınca Ayarlar'da "Güncelle" görünür.

### Chrome eklentisi

Chrome, mağaza dışından eklenti kurulmasına yalnız elle izin verir; bu yüzden bir kez yüklenir. Ayarlar'da "Chrome eklentisi"ne bas, sayfa adresleri kopyalatır:

1. Chrome'un adres çubuğuna `chrome://extensions` yapıştır.
2. Sağ üstteki **Geliştirici modu**'nu aç; kapatılırsa eklenti de durur.
3. **Paketlenmemiş öğe yükle**'ye bas, `%LOCALAPPDATA%\Modelist\eklenti` klasörünü seç.

Eklenti açık sekmenin site adını bu bilgisayardaki Modelist'e söyler ve onun istediği sekmeyi kapatır. Sayfaların içini okumaz, internete bir şey göndermez. Aradaki aracı `Modelist-Kopru.exe`'dir: Chrome onu kendisi açar, program ile yalnız bilgisayarın kendi içinden (127.0.0.1) konuşur. Sekmenin başlığı da gelir ama yalnız öndeki pencerenin o sekme olduğunu anlamak için kullanılır, kaydedilmez. Güncellemeler eklentiyi de yeniler, yeniden yüklemek gerekmez. Eklenti yokken program eskisi gibi pencereye ve adres çubuğuna bakarak çalışır.

### Telefon

![Telefon](docs/telefon.png)

Bilgisayardaki kayıtların hepsi telefonda da görünür: bugünün halkası ve ışığı, takvim, gün, hafta ve ay raporları. Telefondan yalnız izin işaretlenir: takvimden ya da o sabah için Bugün'deki "Bugün işte değilim" ile. Süre bilgisayarda sayılır, ayarlar ve kara liste orada değişir.

1. Telefonda [bu sayfayı](https://github.com/TheBurzzz/modelist/blob/main/mobil/apk/Modelist-3.5.0.apk) tarayıcıda aç, sağdaki `⋯` menüsünden **Download**'a bas, inen dosyayı kur. Android, mağaza dışından kurulum için bir kez izin ister. Android 10 ve üstü gerekir.
2. Bilgisayarda Ayarlar'dan "Telefon"a gir, çıkan karekodu uygulamadaki "Karekodu tara" ile okut.

Uygulama açıkken ışık ve süre bilgisayarla birlikte yürür. Bilgisayar kapalıyken en son yolladıkları, yanında saatiyle durur. Günün mezurasında ve haftanın çubuklarında parmak gezdirince altındaki saat ya da gün okunur. Yeni sürüm çıkınca uygulamanın içinden güncellenir. Uygulama kapalıyken dört saatte bir, bilgisayarın son yolladığını almak için kısa bir istek yapar; bildirim göndermez.

İşaretlenen izni bilgisayar açıksa hemen, kapalıysa açılınca öğrenir; öğrenip öğrenmediği telefonda günün altında yazar. İki yerde de aynı gün değiştirildiyse en son yapılan geçerlidir.

## Ne kaydeder

Kayıtlar bilgisayarda, `%LOCALAPPDATA%\Modelist` klasöründe durur; bir önceki hâlleri de yanında saklanır.

- `defter.txt`: günlük süreler, ayarlar, kara liste.
- `goz-2026-12.dat` (her aya bir dosya): öndeki programın adı ya da sitenin alan adı, kaç saniye kalındığı ve günün dakika şeridi. Sıkıştırılmıştır, Not Defteri'nde okunmaz; şifreli değildir.

Sayfanın tam adresi, başlığı, yazılanlar ve ekran görüntüsü kaydedilmez. "Günü sıfırla" o günün süresini ve göz kaydını siler.

Telefon bağlanmadıkça hiçbir kayıt bilgisayardan çıkmaz; program internete yalnız yeni sürüm var mı diye bakmak için bağlanır. Telefon bağlanınca süreler, program ve site adları telefona gider, kara liste ve hatırlatmalar gitmez. İkisi başka ağlarda olduğu için arada [ntfy.sh](https://ntfy.sh) durur: giden her şey bilgisayarda şifrelenir (AES-256, HMAC-SHA256), anahtar yalnız karekodla geçer, ntfy.sh içini göremez ve en çok 12 saat saklar. Yalnız telefonda işaretlenen izin, bilgisayar kapalıysa bulsun diye üç buçuk güne kadar bekler. İstendiği an iki taraftan da "Bağlantıyı kaldır" denebilir; bilgisayar göndermeyi bırakır, telefondan kaldırılırsa oradaki kayıtlar da silinir.

Kaldırmak için: `Modelist.exe /kaldir`

## Neye dayanıyor

| Programda | Dayanak |
|---|---|
| Saatlerin takvimde ve raporda görünmesi, çıktısının alınması | İlerlemeyi izlemek hedefe ulaşmayı artırıyor; kayıt yazılı tutulunca ve başkasıyla paylaşılınca etki büyüyor. [Harkin ve ark. 2016](https://eprints.whiterose.ac.uk/87431), 138 çalışma |
| Hedefin 2 saatten başlaması ve 4 saati geçmemesi | Dikkat isteyen çalışmada 2 saatten sonra kazanç azalıyor, 4 saatten sonrası bir şey katmıyor. [Ericsson, Krampe ve Tesch-Römer 1993](https://doi.org/10.1037/0033-295X.100.3.363), derleme |
| Hedefin tutma oranına göre artıp inmesi | Kişinin kendi gidişine göre artıp azalan günlük hedef, sabit hedeften iyi sonuç verdi. [Adams ve ark. 2017](https://pmc.ncbi.nlm.nih.gov/articles/PMC5372290) (adım sayısıyla, 4 aylık deney) |
| "alışkanlık 23/66" ve bir kaçan günün sayıyı bozmaması | Yeni bir davranışın kendiliğinden yapılır hâle gelmesi ortalama 66 gün sürdü (18 ile 254 arası); tek bir gün kaçırmak süreci bozmadı. [Lally ve ark. 2010](https://doi.org/10.1002/ejsp.674), 96 kişi |
| Bir kaçan günün zinciri koparmaması | Kırılan seri isteği düşürüyor, onarma imkânı bunu yumuşatıyor. [Silverman ve Barasch 2023](https://www.colorado.edu/business/faculty-research/2023/04/19/or-track-how-broken-streaks-affect-consumer-decisions), yedi çalışma |
| Puan ve ödül olmaması, yerine bilgi veren geri bildirim | Beklenen ödüller işe olan ilgiyi azaltıyor, olumlu geri bildirim artırıyor. [Deci, Koestner ve Ryan 1999](https://pubmed.ncbi.nlm.nih.gov/10589297/), 128 çalışma |
| Göz çıkınca önüne gelen "Kalıba dön" | Dalınan uygulama açılırken araya girip vazgeçmeyi öneren ekran, açma denemelerinin üçte birinden fazlasını geri çevirdi ve denemeleri azalttı. [Grüning ve ark. 2023](https://pmc.ncbi.nlm.nih.gov/articles/PMC9974409) (telefonda yapıldı) |
| Pencerenin inmesi ya da sekmenin kapanması, kara listede tarayıcının kapanması | Oyalayan siteler engellenince çalışanlar odaklarını ve verimlerini daha yüksek buldu; en çok sosyal medyaya dalanlar yararlandı. [Mark, Czerwinski ve Iqbal 2018](https://www.microsoft.com/en-us/research/publication/effects-individual-differences-blocking-workplace-distractions/), 32 çalışan |
| Bir saatte bir mola | 10 dakikaya kadar molalar dinçliği biraz artırıyor, yorgunluğu biraz azaltıyor; verimde genel bir kazanç görülmedi. [Albulescu ve ark. 2022](https://journals.plos.org/plosone/article?id=10.1371/journal.pone.0272460), 22 örneklem |
| "Telefon dinlendirmiyor" | Molasını telefonda geçirenler sonraki işte daha yavaş ve daha az başarılıydı. [Kang ve Kurtzberg 2019](https://pmc.ncbi.nlm.nih.gov/articles/PMC7044622), 414 kişi |

Bu tür programların etkisi gerçek ama mucize değil: 2023'teki toplu değerlendirme küçük ile orta arası buluyor ([Monge Roffarello ve De Russis](https://iris.polito.it/handle/11583/2972709)).

## Derleme

```
dotnet build Modelist.csproj -c Release
dotnet run --project test                 # zincir, sayaç, göz, kara liste, rapor, PDF, uyarı ve telefon paketi testleri

cd mobil && ./gradlew :cekirdek:test :app:assembleDebug
```

`src/Saf` pencereye bağlı olmayan mantık, `src/Arayuz` ekranlar, `src/Kurulum.cs` kurulum ve güncelleme, `eklenti` Chrome eklentisi, `src/Eklenti.cs` onunla konuşan kısım. `src/Telefon.cs` telefona gönderen, `mobil` telefon uygulaması: `cekirdek` kayıtlar ve hesaplar (Android'siz), `app` ekranlar. Zincir, izin ve rapor hesapları iki dilde de vardır; `dotnet run --project test -- altin mobil/cekirdek/src/test/resources` bilgisayarın sonuçlarını yazar, telefonun testi aynı sonuçları arar. Simge `araclar/simge.py` ile çizilir. Ekranları örnek kayıtlarla PNG'ye çizmek için `-p:DefineConstants=ONIZLEME` ile derleyip `Modelist.exe /onizleme <klasör>` çalıştır.

Created by Şamil Yeşil
