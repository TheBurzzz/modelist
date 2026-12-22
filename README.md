# Modelist

Her sabah kalıp çizme zinciri. Tek küçük pencere: Başlat, çiz, Bitir. Hedef dolunca o günün halkası kapanır ve zincire eklenir.

![Ekranlar](docs/ekranlar.png)

## Ne yapar

- **Kronometre.** Başlat / Bitir / Devam et. Pencere kapalıyken de sayar; çalışan süre görev çubuğunda görünür.
- **Zincir.** Hedefi (ilk ayar 3 saat) dolduran her gün bir halka. Bir iş günü kaçarsa zincir kopmaz, ertesi iş günü kapatınca sürer. İki iş günü üst üste kaçarsa kırılır. Hafta sonu, resmî tatil ve izinli gün sayılmaz.
- **Takvim.** Hangi gün kaç saat çizildiği; aya ve yıla geri bakma, unutulan süreyi ekleme, izinli gün işaretleme.
- **Rapor.** Haftalık ve aylık döküm: günlük ortalama, önceki dönemle karşılaştırma, "İyi durumdasın / İyiye gidiyorsun / Yerinde sayıyorsun / Kötüye gidiyorsun" ve ne kadar daha çizince düzeleceği. A4 yazdırılır.
- **İki kısa not.** "Bugün ne öğrendin?" raporda birikir. "Yarın nereden başlayacaksın?" ertesi sabah "Kaldığın yer" olarak çıkar.
- **Model.** Halkanın içine model adı yazılır; yanındaki yuvarlağa basınca biter ve kaç saat sürdüğü rapora geçer.
- **Hatırlatma.** İş başında, yarım saat sonra, öğlede ve zincir o gün kopacaksa ikindi. Pencere kendisi görünür; ses çıkarmaz, yazılan yerden odağı almaz.
- **Dürüst süre.** 10 dakika klavye ve fareye dokunulmazsa o ara sayılmaz (istenirse "Say" ile eklenir). Yarım saati geçerse kronometre bırakılan saatte durur.

## Kurulum

`Modelist-Kurulum.exe` dosyasını indirip aç. Yönetici izni istemez: kendini `%LOCALAPPDATA%\Modelist` klasörüne koyar, masaüstüne kısayol, Windows açılışına başlatma ekler. .NET Framework 4.8 gerekir (Windows 10 ve 11'de hazır gelir). Yeni sürüm çıkınca Ayarlar'da "Güncelle" görünür.

Kayıtlar yalnız bilgisayarda durur: `%LOCALAPPDATA%\Modelist\defter.txt` (düz yazı) ve bir önceki hâli `defter.yedek.txt`.

Kaldırmak için: `Modelist.exe /kaldir`

## Neye dayanıyor

| Programda | Dayanak |
|---|---|
| Saatlerin takvimde ve raporda görünmesi, çıktısının alınması | İlerlemeyi izlemek hedefe ulaşmayı artırıyor; kayıt yazılı tutulunca ve başkasıyla paylaşılınca etki büyüyor. [Harkin ve ark. 2016](https://eprints.whiterose.ac.uk/87431), 138 çalışma |
| "Yarın nereden başlayacaksın?" ve sabah "Kaldığın yer" | "Ne zaman, nerede, nasıl başlayacağım" planı hedefe ulaşmayı belirgin artırıyor. [Gollwitzer ve Sheeran 2006](https://kops.uni-konstanz.de/entities/publication/2e749bfb-8533-437c-8203-7e788c910c5f), 94 test |
| "Bugün ne öğrendin?" | İş sonunda kısa değerlendirme performansı ortalama yaklaşık %25 artırıyor. [Tannenbaum ve Cerasoli 2013](https://journals.sagepub.com/doi/abs/10.1177/0018720812448394), 46 örneklem |
| Bir kaçan günün zinciri koparmaması | Kırılan seri isteği düşürüyor, onarma imkânı bunu yumuşatıyor. [Silverman ve Barasch 2023](https://www.colorado.edu/business/faculty-research/2023/04/19/or-track-how-broken-streaks-affect-consumer-decisions), yedi çalışma |
| Puan ve ödül olmaması, yerine bilgi veren geri bildirim | Beklenen ödüller işe olan ilgiyi azaltıyor, olumlu geri bildirim artırıyor. [Deci, Koestner ve Ryan 1999](https://pubmed.ncbi.nlm.nih.gov/10589297/), 128 çalışma |
| Biten modeller ve süreleri | Emek ilerleme getirdikçe tutku artıyor. [Gielnik ve ark. 2015](https://bps.org.uk/research-digest/put-more-effort-project-and-youll-become-more-passionate-about-it) (girişimcilerle yapıldı) |

## Derleme

```
dotnet build Modelist.csproj -c Release
dotnet run --project test                 # zincir, kronometre, rapor ve hatırlatma testleri
```

`src/Saf` pencereye bağlı olmayan mantık, `src/Arayuz` ekranlar, `src/Kurulum.cs` kurulum ve güncelleme. Simge `araclar/simge.py` ile çizilir. Ekranları örnek kayıtlarla PNG'ye çizmek için `-p:DefineConstants=ONIZLEME` ile derleyip `Modelist.exe /onizleme <klasör>` çalıştır.

Created by Şamil Yeşil
