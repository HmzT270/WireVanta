# WireVanta proje kapanış raporu

20 Aralık 2026. [WireVanta 1.1.0](https://github.com/HmzT270/WireVanta/releases/tag/v1.1.0) yayımlandı, 00–19 fazlarının tümü kapandı. Yeni faz veya sürüm planlanmıyor.

Kapanışta bir ölçüm kararı açık kaldı: 900 saniyelik gönderim yükünde (1.193 MiB/s) TCP yeniden iletimlerinin kaynağı ayrıştırılamadı. Bu madde BLOCKED olarak durur ve kullanıcı onaylı istisna değildir.

## Yayımlanan sürüm ve test edilen adaylar

Yayımlanan paket, mühürlü `ac03bec` adayının yeniden derlenmemiş kopyasıdır. `v1.1.0` etiketi `ac03becdd0074cd0a06b4dedc658d7ee090ed57b` kaynağını gösterir. GitHub'daki altı dosya geri indirildi ve mühürlü paketle bayt düzeyinde aynı çıktı.

| Dosya | SHA-256 |
|---|---|
| `WireVanta-Setup-1.1.0-win-x64.exe` | `1A013355CE375AFE950B6B7C4493D0C2D4A41071D048C844CAA62B11E7C6E677` |
| `WireVanta-1.1.0-win-x64.msi` | `17AE726542A3850EBAC86824A334D5E4147F26535A7E2B0520225A7F4FCEC259` |

Bütün kabuller bu pakette ölçülmedi. Bir bölümü önceki iki adayda ölçüldü ve etki analiziyle taşındı.

| Aday | Bu adayda ölçülenler | `ac03bec` için neden geçerli |
|---|---|---|
| `ac03bec` (yayımlanan) | Ana Windows kurulumu, Idle, Dashboard ve tablo süreleri, dört UDP hücresi, trafik çeşitleri, native 2560×1440, Runtime'sız çevrimdışı kurulum, kurulum yaşam döngüsü, hizmet kurtarma | Doğrudan ölçüm |
| `6e4f60e` | Yalnız klavye, Narrator, Windows teması, gerçek indirme ve SmartScreen | Arayüz dosyaları bayt düzeyinde aynı, ürün kaynağında yalnız `Package.wxs` değişti |
| `1cc46b4` | 20 trafik hücresi, Normal 1.800 sn, 3.600 sn soak, 900 sn yüksek yük, gerçek S3 uyku, WireGuard, GPO, kullanıcı yalıtımı | Hizmet ikilileri yalnız derleme kimliğinde farklı |
| `1cc46b4` | Sanal 3840×2160 ve %200 DPI | Arayüz sonradan değişti. Destekleyici kanıttır. `ac03bec` kurulu Desktop'ta 3840×2160 ve %200 ölçek WebView2 öykünmesiyle 17/17 sayfada temiz |

## Fazların nihai durumu

| Faz | Konu | Nihai durum | Sınır veya not |
|---|---|---|---|
| 00 | Master planning | ACCEPTED | Kullanıcı onayı |
| 01 | Proje temeli | ACCEPTED | T04 sanal makine ölçümü kullanıcı kararıyla SKIPPED |
| 02 | Backend ve SQLite | COMPLETED | |
| 03 | Desktop ve güvenli IPC | COMPLETED | |
| 04 | Arayüz temeli, üç dil, üç tema | COMPLETED | |
| 05 | Ağ ölçüm motoru | COMPLETED | |
| 06 | Dashboard, trafik, uygulamalar | COMPLETED | |
| 07 | Cihazlar ve bağlantı kalitesi | COMPLETED | |
| 08 | Güvenlik duvarı ve güvenlik | COMPLETED | Kurumsal VPN istemcileri denenmedi |
| 09 | Geçmiş, analiz, kota | COMPLETED | |
| 10 | Tanılama, rapor, bildirim | COMPLETED | Rapor dosyası yazımı geliştirme koşusunda geçti, kurulu 1.1.0'da ayrıca denenmedi |
| 11 | Yerel sapma analizi | COMPLETED | 28 günlük model 1.1.0 kapsamı dışında |
| 12 | Masaüstü deneyimi ve marka | COMPLETED | Native 4K onaylı istisna, NOT RUN |
| 13 | Kalite, güvenlik, performans | COMPLETED | Ertelenen üç kabul Phase 19'da kapandı |
| 14 | Windows installer | COMPLETED | 1.0.0 yayımlanmadı, yerini 1.1.0 aldı |
| 15 | Ölçüm doğruluğu | COMPLETED | 24/24 hücre PASS. Yüksek yükte gönderim yönü BLOCKED |
| 16 | Arayüz yenilemesi | COMPLETED | İki küçük görsel kusur biliniyor |
| 17 | İşlevsel iyileştirmeler | COMPLETED | |
| 18 | Kurulum deneyimi | COMPLETED | Paketler onaylı istisnayla imzasız |
| 19 | Son regresyon ve v1.1.0 | COMPLETED | Aşağıdaki listeler |

## Kesin durumlar

| Konu | Durum | Kanıt |
|---|---|---|
| 24 hücreli trafik matrisi | **PASS · 24/24** | 20 hücre `1cc46b4` ve Hyper-V eşi, dört UDP eş → ana bilgisayar hücresi `ac03bec` ve VirtualBox eşi. Son koşuların tümünde kayıp ve Unknown 0. Hyper-V'deki dört UDP sıra FAIL'i tarihsel kayıttır, sırayı Hyper-V alım yolu bozuyordu |
| 25 MiB/s hedefi | **PASS · 8/8 hücre** | TCP ve UDP, IPv4 ve IPv6, iki yön: 24,999–25 MiB/s. UDP'nin eş → ana bilgisayar yönünde eşte jumbo çerçeve kullanıldı, standart çerçeveyle sanal yol 10,3 MiB/s'de doyuyordu |
| FIFO olay kaybı | **PASS · kayıp 0** | 3.600 sn soak, iki 900 sn koşu, 24 hücre ve trafik çeşitleri. Önceki adaylardaki 490, 2.293, 3.596, 6.816 ve 17.767 olaylık kayıpların kesin tetikleyicisi bulunamadı |
| 900 sn çift yönlü yüksek yük | **Alım PASS, gönderim BLOCKED** | Alım 468 MiB/s, 441.657.589.760 bayt, gönderen eşte yeniden iletim 0. Gönderim 1.193 MiB/s, 1.125.843.271.680 bayt iki uçta eşit, ancak ana bilgisayardaki 36.156 yeniden iletim test akışından ayrılamadı. Yönler ayrı koşularda ölçüldü. İkisinde de kayıp ve atıf farkı 0 |
| WebView2 Runtime olmadan çevrimdışı kurulum | **PASS** | `ac03bec` ve `6e4f60e`, Windows 11 26300, ağ kapalı. Server 2022'deki BLOCKED kaydı tarihseldir |
| SmartScreen | **PASS · gözlem** | `6e4f60e`, gerçek GitHub indirmesi. Edge ve Windows uyarıları çıktı, yayımcı bilinmiyor. İmza testi geçilmedi |
| Kurulum yaşam döngüsü | **PASS · 20/20** | `ac03bec`: onarım, veri korumalı kaldırma, yeniden kurulum, tam temizlik, 1.0.0 yükseltmesi, sürüm düşürme engeli |
| Hizmet kurtarma | **PASS** | `ac03bec`: çökmeden 7 sn ve 31 sn sonra yeniden çalıştı. `6e4f60e` FAIL'i bu adayda düzeltildi |
| Soak | **PASS · 3.600 sn** | `cf3cc76c`, `1cc46b4`: hizmet CPU %0,2805, hizmet 75.489.280 B, Desktop 156.172.288 B, 120/120 yük döngüsü |
| 24 saatlik soak | **Tamamlanmadı, gerekmiyor** | Tek denemesi `163b53c` ile 13.910 sn'de ölçüm aracı nedeniyle BLOCKED oldu. Süre proje sahibinin kararıyla 3.600 sn'ye indirildi |
| 2 saatlik ek koşu | **FAIL** | `28622de7`, `1cc46b4`: 6.500,9 sn'de durdu, 215/240 döngü. Ana bilgisayarın boş belleği başka uygulamalar yüzünden 42 MiB'a indi. Ürün çökmedi, karar FAIL kalır |
| Bağdaştırıcı seçim kutusu | **Bilinen kusur, düzeltilmedi** | Genel bakış ve Raporlar'da "Ağ bağdaştırıcısı seç" yazısının sonu kesiliyor |
| Analiz sapma puanı | **Bilinen kusur, düzeltilmedi** | Çok büyük puanlar iki satıra bölünüyor |

Ölçümlerin ayrıntısı [Phase 19 raporunda](phase-19-report.md), kapı bazında önceki kayıtlar [tamamlama matrisinde](../completion-matrix.md).

## Tamamlanan

- 00–19 fazlarının geliştirme ve teslim işleri.
- 24 hücreli matris, 25 MiB/s hedefi, trafik çeşitleri ve 900 sn alım yükü.
- Idle 600 sn, Normal 1.800 sn, 3.600 sn soak, Dashboard ve tablo süreleri.
- Gerçek S3 uyku/devam, WireGuard üzerinde IPv4, güvenlik duvarı GPO kısıtlaması, kullanıcı yalıtımı.
- Çevrimdışı kurulum, kurulum yaşam döngüsü, hizmet kurtarma, SmartScreen gözlemi.
- Yalnız klavye, Narrator, Windows teması ve native 2560×1440. %200 DPI sanal görüntü ve öykünmeyle.
- v1.1.0 etiketi ve GitHub yayını.

## Başarısız

- 2 saatlik ek koşu (`28622de7`). Zorunlu kabul değildi.

Önceki adaylarda görülüp sonra düzeltilen veya nedeni ölçüm ortamında bulunan FAIL kayıtları Phase 19 raporunda değiştirilmeden durur.

## Engellenen veya sonuçlanmayan

- 900 sn gönderim yükünün TCP kararı (1.193 MiB/s). Phase 15 planı TCP yeniden iletimini ürün kabulünden bağımsız ölçü sayar. Yayının bu nedenle durdurulmaması Phase 19 raporundaki teknik değerlendirmeye dayanır, ayrı bir kullanıcı onayına değil.
- Tarihsel FIFO kayıplarının kesin tetikleyicisi.
- `ac03bec` ile sanal 4K tekrarı. Konuk dondu, sonra görüntü 1024×768'e düştü. Eldeki 4K kanıtı `1cc46b4` sanal görüntüsü ve `ac03bec` öykünmesidir.

## Kapsam dışı ve doğrulanmamış

- Kurumsal VPN istemcileri ve IPv6 VPN tüneli.
- Bir saatten uzun kesintisiz çalışma.
- Kurulu 1.1.0'da Raporlar sayfasından dosyaya yazma ve uzun dönemde 100 MiB günlük bütçesi. Kullanıcı onaylı istisna değildir. Otomatik testler ve Phase 10 geliştirme koşusu geçti.
- 28 günlük sapma modeli (`WV-FUT-AN01`), onaylı planda sonraki kapsam.
- 1.0.0'ın kendi üretim kabulü. Sürüm yayımlanmadı.

## Kullanıcı onaylı istisna ve kararlar

| Karar | Tarih | Sonuç |
|---|---|---|
| İmzasız dağıtım, sertifika alınmaması | 18 Aralık 2026 | Authenticode istisna, PASS sayılmaz |
| İkinci fiziksel bilgisayar kullanılmaması | 18 Aralık 2026 | Ölçümler sanal eşlerle yapıldı. Bağımsız fiziksel eşle doğruluk **doğrulanmadı** |
| Soak süresinin 24 saatten 1 saate inmesi | 19 Aralık 2026, yazılı doğrulama 20 Aralık 2026 | 3.600 sn PASS yeterli kabul kanıtıdır |
| Native 4K monitör testinin çıkarılması | 20 Aralık 2026 | NOT RUN, PASS sayılmaz |
| Phase 01 T04 sanal makine ölçümünün atlanması | 29 Kasım 2026 | SKIPPED. Gerçek LocalService ve ETW ölçümü sonraki fazlarda yapıldı |

**Soak kararının kaynağı.** Proje sahibi süreyi 19 Aralık 2026'daki çalışma oturumunda onayladı, karar `d0ce1de` ile plana işlendi. 20 Aralık 2026'da şöyle doğruladı: "24 saatlik dayanıklılık testinin 1 saate düşürülmesini bizzat ben onayladım. Bu karar geçerlidir. 3.600 saniyelik başarılı dayanıklılık testi, v1.1.0 için yeterli kabul kanıtıdır. 24 saatlik test artık yayın veya proje kapanışı için engel değildir." CPU, bellek, örnekleme, kesintisizlik, atıf ve kayıp eşikleri değişmedi.

## Kurulu uygulamanın son denetimi

20 Aralık 2026, ana Windows, yalnız okuma:

- 928 kurulu dosyanın tümü mühürlü `ac03bec` paketiyle aynı.
- Hizmet LocalService ile çalışıyor, otomatik başlıyor, 5/30/60 sn kurtarma ayarı yerinde, TCP dinleyici 0.
- IPC `ready` 1.12, ölçülen yanıt 0,56 ms. Bağdaştırıcı ve atıf `ready`.
- Çalışan hizmet oturumunda 19,2 milyon ağ olayı işlendi. ETW, kuyruk ve kalıcılık kaybı 0.

## Test ortamının temizliği

| Kaynak | Sonuç |
|---|---|
| WireVanta-Offline-11 klonu | Silindi. Diskleri yalnız klona aitti |
| WireVanta-HV-Peer01 "WireVanta UDP pre-start" denetim noktası | Silindi, disk birleştirildi. 464 dosyanın tümü canlı diskte aynı özetle vardı |
| Güvenlik duvarı kuralları | Ana bilgisayarda iki, eşte beş geçici kural kaldırıldı |
| IPv6 adresleri | `fd77` adresleri iki uçta da kaldırıldı |
| SSH anahtarları | Ana bilgisayardaki anahtar dosyaları ve eşteki yetki kaydı silindi, eşte `sshd` kapatıldı |
| VPN yapılandırmaları | Ana bilgisayarda ve Hyper-V eşinde WireGuard yok |
| Zamanlanmış görevler ve test süreçleri | 10 bitmiş görev kaldırıldı, çalışan test süreci yok |

WireVanta-Test, WireVanta-Peer, WireVanta-Peer-02 ve Windows Server Lab değişmedi. Diskleri, kayıtlı oturumları ve anlık görüntüleri silme işleminden önce ve sonra karşılaştırıldı.

Bilerek bırakılanlar: korunan Hyper-V eşinin yalıtılmış sanal anahtarı ve `10.77.0.1` adresi, korunan sanal makinelerin şifreli giriş kayıtları, kullanıcı verisi içeren yedekler ve Git dışındaki ham kanıt.

### Temizlikte kaybedilen günlükler

Kapanış denetimi klonun `ac03bec` dalındaki 11 dosya ana bilgisayara kopyalanmadan başka bir anlık görüntüye geçti ve bu dal geri alınamaz biçimde silindi. Bu bir işlem hatasıdır.

- **Kaybolan.** Kurulum ve yaşam döngüsü koşularının sekiz ayrıntılı MSI alt günlüğü ve sanal ağ hazırlığının üç küçük çıktı dosyası. Adları, boyutları ve SHA-256 değerleri envanterde duruyor.
- **Korunan.** Yaşam döngüsünün 20 denetimlik sonuç kaydı, yedi ana kurulum günlüğü, çevrimdışı kurulumun Burn günlüğü ve sağlık kayıtları. PASS kararları bu dosyalara dayanır ve değişmez.
- **Sonrası.** Diğer iki dalın eksik dosyaları silmeden önce kopyalandı ve SHA-256 ile doğrulandı.

WireVanta-Test'in 14 Aralık tarihli kayıtlı oturumunun 20 Aralık'ta kaybedilmesi ayrı bir işlem hatasıdır ve [Phase 19 raporundaki](phase-19-report.md#20-aralık-2026--ac03bec-ana-windows-kabulleri-udp-sırası-ve-native-4k-kararı) kaydı geçerlidir.

## Yayın bütünlüğü

Kapanışta etiket ve yayımlanan dosyalar değiştirilmedi. Paketteki `release-notes.md` mühürden önce yazıldığı için başlığında "1.1.0 adayı" geçer ve kabul durumu için depo belgelerine yönlendirir. Güncel durum bu rapordadır.
