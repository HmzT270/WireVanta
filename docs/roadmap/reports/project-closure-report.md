# WireVanta proje kapanış raporu

20 Aralık 2026. Güncel sürüm [WireVanta 1.1.1](https://github.com/HmzT270/WireVanta/releases/tag/v1.1.1). 00–19 fazlarının tümü kapandı, yeni faz veya sürüm planlanmıyor.

900 saniyelik yüksek yükte ürün ölçümü iki yönde de kayıpsızdır. Test bağlantısında sıfır yeniden iletim şartı sanal ağda sağlanamadı. Proje sahibi 21 Aralık 2026'da bu şartı yalnız sanal laboratuvar için **onaylı kapsam istisnası** yaptı, PASS sayılmaz. 1.1.1 alım koşusu temiz ortamda tekrarlandı: Unknown 0, bütün ürün ölçütleri sınırlar içinde. İlk koşudaki 96 bayt Unknown tarihsel FAIL olarak korunur. Açık zorunlu kabul maddesi kalmadı. [Ayrıntı](#900-sn-gönderim-yükü)

## 1.1.1 düzeltme sürümü

20 Aralık 2026. [WireVanta 1.1.1](https://github.com/HmzT270/WireVanta/releases/tag/v1.1.1) yeni özellik içermez. `v1.1.1` etiketi `12d5715f71f0bda295cd75d65644c9f572bbadac` kaynağını gösterir, mühür SHA-256 `E288DA52112F5F13F296A909978B14E462BF881D95750F889D0FE3548003B5EE`. 1.1.0 etiketi ve dosyaları değişmedi.

| Dosya | SHA-256 |
|---|---|
| `WireVanta-Setup-1.1.1-win-x64.exe` | `B3D78B46BB0CCC674A61B178F5446F5E485393640D49C6428A0A9594132571E5` |
| `WireVanta-1.1.1-win-x64.msi` | `E35849E40401D10CA4EDC3CE697259BD667EFEC7ECF3FCE91ECE9C06DE22F61F` |

### Düzeltilen kusurlar

| Kusur | Nasıl bulundu | Düzeltme |
|---|---|---|
| Bağdaştırıcı seçim kutusunda kesilen yazı | 1.1.0'da biliniyordu | Genel bakış, Raporlar ve Kotalar. Yer darsa kutu etiketin altına iner |
| Analiz tablosunda iki satıra bölünen sapma puanı | 1.1.0'da biliniyordu | Puan tek satırda kalır |
| Analiz tablosunda rakam ortasından bölünen tarih ve saat | 17 sayfa taraması | Hücre yalnız boşluktan bölünür |
| Bağlantılar tablosunda ortalanan iki satırlık IPv6 uç noktaları | 17 sayfa taraması | Sütun başına hizalandı |
| Zaman aşımı oranında dile uymayan yüzde biçimi | Üç dil taraması | Seçili dilin biçimi kullanılır |
| Excel'de bozuk açılan Türkçe ve Almanca harfler | Kurulu uygulamada rapor testi | CSV, UTF-8 işaretiyle yazılır |
| İki dakikadan uzun açık kalan kaydetme penceresinde kaybolan rapor | Kurulu uygulamada rapor testi | Süre sınırı 15 dakika |
| Kaydetme penceresi açıkken yanlış "Bağlantı yok" ve yazılamayan ilk klasör | Kurulu uygulamada rapor testi | Durum korunur, pencere Belgeler'de açılır |
| Her yerel istek için yazılan dört günlük satırı ve 100 MiB sınırını aşabilen toplam | Kurulu hizmette günlük testi | Bilgi satırları kaldırıldı, dosya sınırı toplam 100 MiB içinde kalacak biçimde küçüldü |
| Aynı süreçte ikinci hizmet örneğinin ilkinin günlüğünü kapatması | Otomatik test | Her örnek kendi günlüğünü yazar |

### Kabul sonuçları

| Kabul | Durum | Ölçüm |
|---|---|---|
| Rapor dosyası, kurulu uygulama | PASS | CSV ve JSON, sayfadaki toplamlarla eşit, Türkçe ve Almanca harfler doğru. Üç dilde bildirim, üzerine yazma, iptal, salt okunur, kilitli, izinsiz, eksik, erişilemeyen ve dolu hedefler, 136 sn açık pencere, hizmet kesintisi. Yarım dosya kalmadı |
| Günlük sınırı, kurulu hizmet | PASS · hızlandırılmış | 119,3 MiB eski günlükle başlatılan hizmet toplamı 59,6 MiB ve on dosyaya indirdi. Dosya dönüşü, yeniden başlatma, kilitli dosya, sekiz eşzamanlı okuyucu ve klasör hakları. Uygulama açıkken 120 sn'de 0 bayt yazıldı. Her dosyaya bir kayıtlık 64 KiB pay bırakılır, toplam sınır tek kayıt 64 KiB'ı aşmadıkça korunur. Haftalar süren gerçek kullanım kanıtı değildir |
| 17 sayfa, üç dil, iki tema | PASS | Kesilen seçim yazısı, bölünen sayı, taşan içerik ve başlıksız sayfa 0 |
| Ekran ölçeği %100, %125, %150, %200 | PASS | 1920×1080 sanal ekran. Her ölçekte 17 sayfa, üç dil ve iki temada kesik veya taşan içerik 0. Adsız denetim taraması %100 ve %125'te 17 sayfayı gezdi. %150'de 13, %200'de 1 sayfada kalmıştı: tarayıcı betiği ekran dışındaki ve dar menüdeki bağlantıları atlıyordu. Düzeltilmiş betik 21 Aralık'ta ana Windows'ta %150 ve %200'ün CSS görünüm alanında (1280×657, 960×485) 17/17 sayfayı gezdi, ekran dışı denetimler dahil bulgu 0. Bu tarama gerçek DPI değil, aynı görünüm alanıdır |
| Sanal 3840×2160, %200 | PASS | 17 sayfa, üç dil ve iki temada kesik veya taşan içerik 0, 17 sayfada adsız denetim 0 |
| Native 2560×1440 monitör | PASS | Ana Windows, 17 sayfa. Beş pencere boyutunda bölünen sayı veya tarih yok |
| Yalnız klavye | PASS · 18/18 | 17 sayfa ve içeriğe geç bağlantısı. Sıra kapanıyor, odak göstergesi eksik, adsız veya ekran dışı durak 0 |
| Narrator | PASS · `12d5715` | Ana Windows'ta kurulu son sürüm, gerçek Narrator, yalnız klavye. Analiz tablosu "6 sütuna 101 satır" ve satır/sütun konumlarıyla, denetimler ad, rol ve durumla, 17 menü bağlantısı adıyla okundu. Analiz ve Ayarlar açıldı. Trafik ve Bağlantılar'a betik kusuru yüzünden ulaşılmadı. Bu iki sayfa `41bc4fc` ile PASS, kodları o günden beri değişmedi |
| Windows temasını izleme | PASS · 4/4 | Açık ve koyu tema geçişleri canlı izlendi |
| 1.1.0'dan yükseltme | PASS | Kayıtlar, ayarlar ve `WireVanta Readers` üyeleri korundu, 928 dosyanın tümü mühürle aynı |
| Kurulum yaşam döngüsü ve hizmet kurtarma | PASS · 20/20 | Çökmeden 8 ve 31 sn sonra yeniden çalışma, onarım, veri korumalı kaldırma, yeniden kurulum, tam temizlik, 1.0.0'dan yükseltme, 1.0.0 ve 1.1.0'a düşürme engeli |
| Ana Windows kurulumu | PASS | Veri, ayar ve üyelik korundu. LocalService, IPC 1.12, 928 dosya mühürle aynı, TCP dinleyici 0 |
| Dashboard süresi | PASS | p95 yüksüz 82 ms, 1.193 MiB/s gönderim altında 93 ms, sınır 1.500 ms |
| Tablo süresi | PASS | 1.658 satırda arama sonucu p95 8,5 ms (sınır 200 ms), canlı güncelleme p95 8,4 ms (sınır 100 ms) |
| Kaynak testleri | PASS | 244 hizmet ve 4 çekirdek .NET testi, 27 Vitest, 43 Playwright. Bağımlılık açığı ve sızan gizli bilgi 0. CI ve CodeQL başarılı |
| 900 sn alım yükü (468 MiB/s) | PASS · ürün ölçütleri, sıfır yeniden iletim onaylı istisna | 21 Aralık, temiz ortam (Chrome, Docker, Spotify kapalı): iki uçta 441.660.211.200 bayt, Unknown 0, atıf farkı 0, adaptör farkı %0,0000003, ETW, kuyruk, yaşam döngüsü ve kalıcılık kaybı 0, kuyruk p95 1 ms, hizmet CPU %0,26, hizmet belleği 80,7 MB, Desktop tepe 201 MB. Eş 18.219.520 bayt yeniden gönderdi, alıcının fazla aldığı bayt bununla aynı. İlk koşu FAIL kaldı: 21 Aralık. Ürün kaybı, atıf ve adaptör farkı 0, kuyruk p95 1 ms, hizmet CPU %0,31, Desktop tepe 134 MB. 96 bayt Unknown sayıldı: tamamı ürünün süreç ömrü dışı sayacına düştü, test ve SSH süreçleri koşu boyunca yaşıyordu ve kullanıcı uygulamaları açıktı. Kaynağı olan süreç kanıtlanamadı. Eş test bağlantısında 38.037.643 bayt yeniden gönderdi (onaylı istisna kapsamında). [Ayrıntı](#900-sn-gönderim-yükü) |
| 900 sn gönderim yükü (1.193 MiB/s) | Onaylı kapsam istisnası | Ürün kaybı ve atıf farkı 0. Test bağlantısı 21.720 bayt yeniden gönderdi. PASS sayılmaz |

### 900 sn gönderim yükü

Karar: **onaylı kapsam istisnası** (21 Aralık 2026, proje sahibi). İstisna yalnız sanal laboratuvarda test bağlantısının sıfır yeniden iletim şartını kapsar ve PASS sayılmaz. Ürünün kayıp, atıf, adaptör, kuyruk, CPU ve bellek eşikleri değişmedi. 20 Aralık'taki BLOCKED kaydı aşağıda korunur.

1.1.0'daki engel, ana bilgisayarın tamamını sayan yeniden iletim sayacıydı. Ölçüm düzeneği artık test bağlantısının kendi çekirdek sayacını (`TCP_INFO`) okuyor ve bunu ağ kartından çıkan baytlarla denetliyor. Sistem geneli ile test akışı böylece ayrıldı.

- **Ürün ölçümü sınırlar içinde.** 900 sn, 1.193 MiB/s, iki uçta 1.125.856.051.200 bayt. Atıf ve adaptör farkı %0, ETW, kuyruk, yaşam döngüsü ve kalıcılık kaybı 0. Hizmet CPU %0,35, hizmet belleği 82,6 MB, Desktop tepe 203 MB.
- **Test bağlantısı 21.720 bayt yeniden gönderdi.** Bu, 1.448 baytlık 15 parçadır ve toplamın %0,000002'sidir. Çekirdek aynı koşuda 15 Tail Loss Probe, 0 hızlı yeniden iletim ve 0 zaman aşımı saydı. Windows bu yoklamaları eşin onayı gecikince gönderir. Hızlı yeniden iletim ve zaman aşımı olmaması kaybı değil gecikmeyi gösterir.
- **Kaynak sanal test ağıdır, ürün değil.** Yeniden iletim WireVanta yoklayıcıları olmadan yapılan koşularda da görüldü. Alım penceresi, onay sıklığı, eşin işlemci sayısı ve gönderim aralığı ayarlandı. En iyi ayarda da yaklaşık dakikada bir yoklama kaldı. Windows istemcisi bu yoklamayı kapatmaya izin vermiyor.
- **Sıfır sonuç bu ortamda elde edilmedi.** İkinci fiziksel bilgisayar kullanılmadığı için gerçek kabloda tekrar yapılmadı. 1.1.0'ın `1cc46b4` BLOCKED kaydı da korunur.

Alım yönü 20 Aralık'ta koşulamadı: ana bilgisayarın güvenlik duvarı gelen test bağlantısına kapalıydı. 21 Aralık'ta koşuldu. Yalnız eşin adresinden ve test portuna açılan geçici kural koşudan sonra kaldırıldı.

- **Ürün ölçümü sınırlar içinde.** 900 sn, 468 MiB/s, iki uçta 441.659.883.520 bayt. Atıf ve adaptör farkı %0, ETW, kuyruk, yaşam döngüsü ve kalıcılık kaybı 0, kuyruk p95 1 ms. Hizmet CPU %0,31, hizmet belleği 75,9 MB, Desktop tepe 134 MB.
- **Değerlendirici kuralıyla FAIL: 96 bayt Unknown.** 203. saniyede 72 bayt alım, 617. saniyede 24 bayt alım ve 24 bayt gönderim. Baytların tamamı ürünün süreç ömrü dışı sayacına (`outsideLifetimeBytes`) düştü. Ürün, ağ olayının süreç kimliğini bilinen bir süreç ömrüne bağlayamayınca trafiği tasarım gereği Unknown sayar. Test ve SSH süreçleri koşu boyunca yaşıyordu ve trafikleri doğru süreçlere atandı. Uygulama listesi bütün arayüzleri kapsar ve koşu sırasında Discord, Chrome, ChatGPT, Codex ve Docker açıktı. Unknown baytların test trafiği olmadığı bu kanıtlara dayanır, kaynağı olan süreç ise kanıtlanamadı. Temiz sonuç, kullanıcı uygulamaları kapalıyken tekrar koşu gerektirir.
- **Temiz ortamda tekrar: ürün ölçütleri PASS.** Chrome, Docker (WSL dahil) ve Spotify kapalıyken, yalnız VS Code, Codex ve Discord açıkken. Eş özgün 4 GB belleğiyle çalıştı. İki uçta 441.660.211.200 bayt, Unknown 0, süreç ömrü dışı bayt 0, atıf farkı 0, kayıp 0, kuyruk p95 1 ms, hizmet CPU %0,26, hizmet belleği 80,7 MB, Desktop tepe 201 MB. Eş 18.219.520 bayt yeniden gönderdi (1.402 hızlı yeniden iletim). Alıcının soket makbuzundan fazla aldığı bayt da tam 18.219.520, yani değerlendiricinin iki uyarısı aynı yeniden iletimdir ve onaylı istisna kapsamındadır. İlk koşudaki 96 bayt, açık kullanıcı uygulamalarının kısa ömürlü süreçlerinden gelmiş olmalıdır. Bu çıkarım koşullar değişince kaybolmasına dayanır, süreç kimliği kanıtlanmadı.
- **Eş, test bağlantısında 38.037.643 bayt yeniden gönderdi.** 8.561 hızlı yeniden iletim ve 464.265 yinelenen onay görüldü. Kaynak, yük altında paket düşüren ana bilgisayar alım yoludur. Onaylı istisna kapsamındadır.
- **Eşin sistem sayacı yetersiz kanıt.** Eşin `SegmentsResent` sistem sayacı bu 38 MB'ı 0 gösterdi. `1cc46b4` alım PASS kaydı yalnız bu sayaca dayanıyordu, bu yüzden sıfır yeniden iletimi kanıtlamaz. O kayıt değiştirilmeden durur. Değerlendirici artık iki uçtaki bağlantı sayacını da okur.
- **Bu koşuda Dashboard süresi ölçülmedi.** Ölçüm betiği menüyü bulamadı. Yük altındaki Dashboard süresi 1.1.1 gönderim koşusunda PASS.

Ana bilgisayarda yalnız 4,1 GB boş bellek olduğu için eşin belleği koşu süresince 4 GB'tan 2 GB'a indirildi, sonra geri alındı. Eş için önce denetim noktası alındı, sonunda kaldırıldı.

### Tarihsel kuyruk kayıpları

490, 2.293, 3.596, 6.816 ve 17.767 olaylık kayıpların mekanizması bulundu. Eski adaylar kuyrukta 15.360 olay birikince yeni trafik olayını atıyordu. `a5f7d92` ve `a496837` bunu bir saniyeye kadar bekleyen sınırlı geri basınçla, `9123c31` ise kaybolan uyandırma yarışını kapatarak düzeltti. Sonraki hiçbir koşuda kayıp görülmedi.

- 3.596 kaybı 1.0.0 dönemi kodunda, 2.293 `e64ae70` adayında, diğer üçü `27309db` adayında oldu.
- 1.1.1 ile eklenen `HistoricalOverflowVolumesSurviveAPausedReader` testi beş hacmin tümünü duraklatılmış okuyucuyla kayıpsız işler.
- Her kayıpta kuyruğu o an dolduran trafik patlamasının kaynağı **kanıtlanamadı**. O anın ham kaydı tutulmamıştı.

### Kurtarılan ve kaybolan kanıt

- **Kurtarıldı.** Önceki kapanışta silinen 11 günlük dosyası, silinen dalın geride kalan disk kopyasından geri alındı. Onbirinin de SHA-256 değeri envanterdeki kayıtla aynı.
- **Kurtarılamadı.** WireVanta-Test'in 14 Aralık tarihli kayıtlı oturumu. Fark diski 20 Aralık 02.55'te sıfırlanmış, en eski Windows gölge kopyası bundan sonra alınmış. Diskler ve diğer oturumlar değiştirilmedi.
- **Yeni kayıp.** 1.1.1 çalışması sırasında native ekran denetimi yanlışlıkla 1.1.0 denetiminin klasörüne yazdı ve `ac03bec` koşusunun 34 ekran görüntüsü ile ölçüm dosyasını ezdi. Gölge kopyada da yoktu. Bu bir işlem hatasıdır. Konsol sonucu ve 18 ek görüntü duruyor, 1.1.0'ın PASS sonucu daha önce Phase 19 raporuna işlenmişti. Yeni görüntüler eskilerin yerine konmadı. Betik artık çıktı klasörü ister ve dolu klasörü reddeder.

### Test ortamının temizliği (1.1.1)

| Kaynak | Sonuç |
|---|---|
| WireVanta-Accept-111 klonu | Silindi. Kanıtlar önce kopyalandı ve SHA-256 ile doğrulandı |
| Hyper-V eşi WireVanta-HV-Peer01 | Ağ ayarları, 4 işlemci ve kapalı durum geri yüklendi. Geçici denetim noktası, üç güvenlik duvarı kuralı ve SSH yetkisi kaldırıldı |
| Ana bilgisayar | Bu tur için güvenlik duvarı kuralı, IPv6 adresi veya zamanlanmış görev kalmadı |
| Laboratuvar SSH anahtarı | Silindi |
| WireVanta-Test, WireVanta-Peer, WireVanta-Peer-02, Windows Server Lab | Değişmedi. Diskler, kayıtlı oturumlar ve anlık görüntüler önceki kayıtla karşılaştırıldı |

Korunanlar: kullanıcı verisi, sürüm yükseltmesinden önceki yedek, sanal makineler ve Git dışındaki ham kanıt.

## 1.1.0: yayımlanan sürüm ve test edilen adaylar

Buradan sonraki bölümler 1.1.0 kapanışının kaydıdır. 1.1.1 ile değişen maddeler yanında belirtilir.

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
| 10 | Tanılama, rapor, bildirim | COMPLETED | Kurulu uygulamada rapor dosyası 1.1.1 ile doğrulandı |
| 11 | Yerel sapma analizi | COMPLETED | 28 günlük model 1.1.0 kapsamı dışında |
| 12 | Masaüstü deneyimi ve marka | COMPLETED | Native 4K onaylı istisna, NOT RUN |
| 13 | Kalite, güvenlik, performans | COMPLETED | Ertelenen üç kabul Phase 19'da kapandı |
| 14 | Windows installer | COMPLETED | 1.0.0 yayımlanmadı, yerini 1.1.0 aldı |
| 15 | Ölçüm doğruluğu | COMPLETED | 24/24 hücre PASS. 900 sn yükte ürün ölçütleri iki yönde PASS, sıfır yeniden iletim şartı onaylı istisna |
| 16 | Arayüz yenilemesi | COMPLETED | 1.1.0'daki iki görsel kusur 1.1.1'de düzeltildi |
| 17 | İşlevsel iyileştirmeler | COMPLETED | |
| 18 | Kurulum deneyimi | COMPLETED | Paketler onaylı istisnayla imzasız |
| 19 | Son regresyon ve v1.1.0 | COMPLETED | Aşağıdaki listeler |

## Kesin durumlar

| Konu | Durum | Kanıt |
|---|---|---|
| 24 hücreli trafik matrisi | **PASS · 24/24** | 20 hücre `1cc46b4` ve Hyper-V eşi, dört UDP eş → ana bilgisayar hücresi `ac03bec` ve VirtualBox eşi. Son koşuların tümünde kayıp ve Unknown 0. Hyper-V'deki dört UDP sıra FAIL'i tarihsel kayıttır, sırayı Hyper-V alım yolu bozuyordu |
| 25 MiB/s hedefi | **PASS · 8/8 hücre** | TCP ve UDP, IPv4 ve IPv6, iki yön: 24,999–25 MiB/s. UDP'nin eş → ana bilgisayar yönünde eşte jumbo çerçeve kullanıldı, standart çerçeveyle sanal yol 10,3 MiB/s'de doyuyordu |
| FIFO olay kaybı | **PASS · kayıp 0** | 3.600 sn soak, iki 900 sn koşu, 24 hücre ve trafik çeşitleri. Önceki adaylardaki 490, 2.293, 3.596, 6.816 ve 17.767 olaylık kayıpların mekanizması [1.1.1 çalışmasında](#tarihsel-kuyruk-kayıpları) bulundu ve bu kodda zaten düzeltilmişti. O anki trafik patlamalarının kaynağı bilinmiyor |
| 900 sn çift yönlü yüksek yük | **Ürün ölçütleri PASS, iki yön. Sıfır yeniden iletim şartı onaylı istisna** | 1.1.1: [ayrıntı](#900-sn-gönderim-yükü). Aşağısı 1.1.0 kaydıdır. `1cc46b4` alım 468 MiB/s, 441.657.589.760 bayt. "Gönderen eşte yeniden iletim 0" sonucu eşin sistem sayacına dayanır, bu sayaç 1.1.1 koşusunda 38 MB yeniden iletimi göremedi. Gönderim 1.193 MiB/s, 1.125.843.271.680 bayt iki uçta eşit, ancak ana bilgisayardaki 36.156 yeniden iletim test akışından ayrılamadı. Yönler ayrı koşularda ölçüldü. İkisinde de kayıp ve atıf farkı 0 |
| WebView2 Runtime olmadan çevrimdışı kurulum | **PASS** | `ac03bec` ve `6e4f60e`, Windows 11 26300, ağ kapalı. Server 2022'deki BLOCKED kaydı tarihseldir |
| SmartScreen | **PASS · gözlem** | `6e4f60e`, gerçek GitHub indirmesi. Edge ve Windows uyarıları çıktı, yayımcı bilinmiyor. İmza testi geçilmedi |
| Kurulum yaşam döngüsü | **PASS · 20/20** | `ac03bec`: onarım, veri korumalı kaldırma, yeniden kurulum, tam temizlik, 1.0.0 yükseltmesi, sürüm düşürme engeli |
| Hizmet kurtarma | **PASS** | `ac03bec`: çökmeden 7 sn ve 31 sn sonra yeniden çalıştı. `6e4f60e` FAIL'i bu adayda düzeltildi |
| Soak | **PASS · 3.600 sn** | `cf3cc76c`, `1cc46b4`: hizmet CPU %0,2805, hizmet 75.489.280 B, Desktop 156.172.288 B, 120/120 yük döngüsü |
| 24 saatlik soak | **Tamamlanmadı, gerekmiyor** | Tek denemesi `163b53c` ile 13.910 sn'de ölçüm aracı nedeniyle BLOCKED oldu. Süre proje sahibinin kararıyla 3.600 sn'ye indirildi |
| 2 saatlik ek koşu | **FAIL** | `28622de7`, `1cc46b4`: 6.500,9 sn'de durdu, 215/240 döngü. Ana bilgisayarın boş belleği başka uygulamalar yüzünden 42 MiB'a indi. Ürün çökmedi, karar FAIL kalır |
| Bağdaştırıcı seçim kutusu | **1.1.0 kusuru, 1.1.1'de düzeltildi** | Genel bakış ve Raporlar'da "Ağ bağdaştırıcısı seç" yazısının sonu kesiliyor |
| Analiz sapma puanı | **1.1.0 kusuru, 1.1.1'de düzeltildi** | Çok büyük puanlar iki satıra bölünüyor |

Ölçümlerin ayrıntısı [Phase 19 raporunda](phase-19-report.md), kapı bazında önceki kayıtlar [tamamlama matrisinde](../completion-matrix.md).

## Tamamlanan

- 00–19 fazlarının geliştirme ve teslim işleri.
- 24 hücreli matris, 25 MiB/s hedefi ve trafik çeşitleri. 900 sn yükte iki yönde ürün ölçütleri, 1.1.1 alım koşusu temiz ortamda Unknown 0.
- Idle 600 sn, Normal 1.800 sn, 3.600 sn soak, Dashboard ve tablo süreleri.
- Gerçek S3 uyku/devam, WireGuard üzerinde IPv4, güvenlik duvarı GPO kısıtlaması, kullanıcı yalıtımı.
- Çevrimdışı kurulum, kurulum yaşam döngüsü, hizmet kurtarma, SmartScreen gözlemi.
- Yalnız klavye, son sürümde Narrator, Windows teması ve native 2560×1440. %150 ve %200 görünüm alanında adsız denetim taraması 17/17.
- v1.1.0 etiketi ve GitHub yayını.

## Başarısız

- 2 saatlik ek koşu (`28622de7`). Zorunlu kabul değildi.
- 1.1.1 900 sn alım ilk koşusu, değerlendirici kuralı: 96 bayt Unknown, kullanıcı uygulamaları açıkken. Temiz ortamdaki tekrar Unknown 0 verdi.

Önceki adaylarda görülüp sonra düzeltilen veya nedeni ölçüm ortamında bulunan FAIL kayıtları Phase 19 raporunda değiştirilmeden durur.

## Engellenen veya sonuçlanmayan

- Tarihsel kuyruk kayıplarını başlatan trafik patlamalarının kaynağı. Kaybın mekanizması bilinir ve düzeltildi.
- `ac03bec` ile sanal 4K tekrarı. Konuk dondu, sonra görüntü 1024×768'e düştü. Eldeki 1.1.0 4K kanıtı `1cc46b4` sanal görüntüsü ve `ac03bec` öykünmesidir. 1.1.1 sonucu yukarıdaki tablodadır.

## Kapsam dışı ve doğrulanmamış

- Kurumsal VPN istemcileri ve IPv6 VPN tüneli.
- Bir saatten uzun kesintisiz çalışma.
- 100 MiB günlük bütçesinin haftalar süren gerçek kullanımda izlenmesi. Sınır 1.1.1'de kurulu hizmetle ve hızlandırılmış testle doğrulandı. Rapor dosyası da kurulu 1.1.1'de doğrulandı.
- 28 günlük sapma modeli (`WV-FUT-AN01`), onaylı planda sonraki kapsam.
- 1.0.0'ın kendi üretim kabulü. Sürüm yayımlanmadı.

## Kullanıcı onaylı istisna ve kararlar

| Karar | Tarih | Sonuç |
|---|---|---|
| İmzasız dağıtım, sertifika alınmaması | 18 Aralık 2026 | Authenticode istisna, PASS sayılmaz |
| İkinci fiziksel bilgisayar kullanılmaması | 18 Aralık 2026 | Ölçümler sanal eşlerle yapıldı. Bağımsız fiziksel eşle doğruluk **doğrulanmadı** |
| Soak süresinin 24 saatten 1 saate inmesi | 19 Aralık 2026, yazılı doğrulama 20 Aralık 2026 | 3.600 sn PASS yeterli kabul kanıtıdır |
| Native 4K monitör testinin çıkarılması | 20 Aralık 2026 | NOT RUN, PASS sayılmaz |
| Sanal laboratuvarda test bağlantısının sıfır yeniden iletim şartı | 21 Aralık 2026 | Onaylı kapsam istisnası, iki yön. PASS sayılmaz. Ürünün kayıp, atıf ve kaynak eşikleri değişmedi |
| Phase 01 T04 sanal makine ölçümünün atlanması | 29 Kasım 2026 | SKIPPED. Gerçek LocalService ve ETW ölçümü sonraki fazlarda yapıldı |

**Soak kararının kaynağı.** Proje sahibi süreyi 19 Aralık 2026'daki çalışma oturumunda onayladı, karar `d0ce1de` ile plana işlendi. 20 Aralık 2026'da şöyle doğruladı: "24 saatlik dayanıklılık testinin 1 saate düşürülmesini bizzat ben onayladım. Bu karar geçerlidir. 3.600 saniyelik başarılı dayanıklılık testi, v1.1.0 için yeterli kabul kanıtıdır. 24 saatlik test artık yayın veya proje kapanışı için engel değildir." CPU, bellek, örnekleme, kesintisizlik, atıf ve kayıp eşikleri değişmedi.

## Kurulu 1.1.0 uygulamasının son denetimi

20 Aralık 2026, ana Windows, yalnız okuma:

- 928 kurulu dosyanın tümü mühürlü `ac03bec` paketiyle aynı.
- Hizmet LocalService ile çalışıyor, otomatik başlıyor, 5/30/60 sn kurtarma ayarı yerinde, TCP dinleyici 0.
- IPC `ready` 1.12, ölçülen yanıt 0,56 ms. Bağdaştırıcı ve atıf `ready`.
- Çalışan hizmet oturumunda 19,2 milyon ağ olayı işlendi. ETW, kuyruk ve kalıcılık kaybı 0.

## Test ortamının temizliği (1.1.0)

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

Kapanış denetimi klonun `ac03bec` dalındaki 11 dosya ana bilgisayara kopyalanmadan başka bir anlık görüntüye geçti ve bu dal silindi. Bu bir işlem hatasıdır. 11 dosyanın tümü [sonradan kurtarıldı](#kurtarılan-ve-kaybolan-kanıt).

- **Kaybolan, 1.1.1 çalışmasında kurtarılan.** Kurulum ve yaşam döngüsü koşularının sekiz ayrıntılı MSI alt günlüğü ve sanal ağ hazırlığının üç küçük çıktı dosyası. Adları, boyutları ve SHA-256 değerleri envanterde duruyor.
- **Korunan.** Yaşam döngüsünün 20 denetimlik sonuç kaydı, yedi ana kurulum günlüğü, çevrimdışı kurulumun Burn günlüğü ve sağlık kayıtları. PASS kararları bu dosyalara dayanır ve değişmez.
- **Sonrası.** Diğer iki dalın eksik dosyaları silmeden önce kopyalandı ve SHA-256 ile doğrulandı.

WireVanta-Test'in 14 Aralık tarihli kayıtlı oturumunun 20 Aralık'ta kaybedilmesi ayrı bir işlem hatasıdır ve [Phase 19 raporundaki](phase-19-report.md#20-aralık-2026--ac03bec-ana-windows-kabulleri-udp-sırası-ve-native-4k-kararı) kaydı geçerlidir.

## Yayın bütünlüğü

Kapanışta etiket ve yayımlanan dosyalar değiştirilmedi. Paketteki `release-notes.md` mühürden önce yazıldığı için başlığında "1.1.0 adayı" geçer ve kabul durumu için depo belgelerine yönlendirir. Güncel durum bu rapordadır.
