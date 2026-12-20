# WireVanta üretim kabulü

Güncel sürüm **1.1.1**, 20 Aralık 2026'da yayımlandı. [1.1.1 kabulü](#wirevanta-111-kabulü) · [1.1.0 kabulü](#wirevanta-110-kabulü) · [Proje kapanış raporu](../roadmap/reports/project-closure-report.md)

## WireVanta 1.1.1 kabulü

Üretim durumu **ACCEPTED · [v1.1.1 yayımlandı](https://github.com/HmzT270/WireVanta/releases/tag/v1.1.1)**. Onaylı istisnalar imzasız dağıtım, native 4K ve sanal laboratuvarda sıfır yeniden iletim şartıdır. 1.1.1 alım koşusu temiz ortamda PASS (Unknown 0). İlk koşunun 96 bayt Unknown FAIL kaydı korunur. Kaynak `12d5715f71f0bda295cd75d65644c9f572bbadac`, mühür `E288DA52112F5F13F296A909978B14E462BF881D95750F889D0FE3548003B5EE`. Burn `B3D78B46BB0CCC674A61B178F5446F5E485393640D49C6428A0A9594132571E5`, MSI `E35849E40401D10CA4EDC3CE697259BD667EFEC7ECF3FCE91ECE9C06DE22F61F`, `WireVanta.Desktop.exe` `625AD14D0D88E34538565BA88AAAE7C9FE1E1441A32E13DC653CEBC2A723D8B5`, `WireVanta.Service.exe` `19D7E00D0D8135DF8874D9ADBE3824817AAE8FBA72B00A809700F97D298B4BFF`. Tüm dosyalar `NotSigned`.

1.1.1 ölçüm kodunu değiştirmedi. Trafik matrisi, Normal yük, 3.600 sn soak, uyku/devam, VPN, GPO ve çevrimdışı kurulum için 1.1.0 kanıtı geçerlidir. Aşağıdakiler 1.1.1 ile yeniden ölçüldü. [Düzeltilen kusurlar ve ayrıntılar](../roadmap/reports/project-closure-report.md#111-düzeltme-sürümü)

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
| 900 sn gönderim yükü (1.193 MiB/s) | Onaylı kapsam istisnası | Ürün kaybı ve atıf farkı 0. Test bağlantısı 21.720 bayt yeniden gönderdi (15 Tail Loss Probe), eşik sıfır. 21 Aralık 2026 kullanıcı kararı: sanal laboratuvarda test bağlantısının sıfır yeniden iletim şartı onaylı kapsam istisnasıdır, PASS sayılmaz. [Ayrıntı](../roadmap/reports/project-closure-report.md#900-sn-gönderim-yükü) |
| 900 sn alım yükü (468 MiB/s) | PASS · ürün ölçütleri, sıfır yeniden iletim onaylı istisna | 21 Aralık, temiz ortam (Chrome, Docker, Spotify kapalı): iki uçta 441.660.211.200 bayt, Unknown 0, atıf farkı 0, adaptör farkı %0,0000003, ETW, kuyruk, yaşam döngüsü ve kalıcılık kaybı 0, kuyruk p95 1 ms, hizmet CPU %0,26, hizmet belleği 80,7 MB, Desktop tepe 201 MB. Eş 18.219.520 bayt yeniden gönderdi, alıcının fazla aldığı bayt bununla aynı. İlk koşu FAIL kaldı: 21 Aralık. Ürün kaybı, atıf ve adaptör farkı 0, kuyruk p95 1 ms, hizmet CPU %0,31, Desktop tepe 134 MB. 96 bayt Unknown sayıldı: tamamı ürünün süreç ömrü dışı sayacına düştü, test ve SSH süreçleri koşu boyunca yaşıyordu ve kullanıcı uygulamaları açıktı. Kaynağı olan süreç kanıtlanamadı. Eş test bağlantısında 38.037.643 bayt yeniden gönderdi (onaylı istisna kapsamında). [Ayrıntı](../roadmap/reports/project-closure-report.md#900-sn-gönderim-yükü) |
| Authenticode | Onaylı kapsam istisnası | İmzasız dağıtım, 18 Aralık 2026 kullanıcı kararı. PASS sayılmaz |
| Native 4K monitör | Onaylı kapsam istisnası · NOT RUN | 20 Aralık 2026 kullanıcı kararı. PASS sayılmaz |

## WireVanta 1.0.0 (tarihsel)

1.0.0 yayımlanmadı, yerini 1.1.0 aldı. Bu bölüm 1.0.0'ın son durumunu değiştirmeden korur.

**1.0.0 üretim durumu** BLOCKED. Phase 13 ve Phase 14 geliştirme teslimi tamamlandı. Yayın için aşağıdaki zorunlu kontrollerin her biri PASS olmalıdır. [Master plan](../roadmap/master-plan.md)

### 1.0.0 kabul matrisi

| Kontrol | Mevcut kanıt | Yayın durumu |
|---|---|---|
| LocalService, sıfır TCP listener, Reader ACL, iki hesapla UAC, firewall ve GPO, tepsi SCM | PASS · gerçek Windows | Phase 13 kanıtı |
| TCP/UDP IPv4/IPv6, kontrollü burst, bağımsız peer, iki VPN çevrimi ve IPC toparlanması | PASS · gerçek Windows | Phase 13 kanıtı |
| Resmi 10 dakika idle, Dashboard p95 ve kısa örnekleme ön doğrulaması | PASS · gerçek Windows | Phase 13 kanıtı |
| Yerel kalite ve güvenlik kontrolleri | PASS · Phase 14, 157 .NET, 9 Vitest, 9 Playwright. C# ve JS/TS CodeQL bulgusuz | [Phase 14 raporu](../roadmap/reports/phase-14-report.md) |
| Resmi 30 dakika normal yük | FAIL · son koşuda 58/60 çevrim ve 36,776 sn VirtualBox heartbeat kesintisi | DEFERRED → Phase 14 yayın öncesi nihai kabul |
| Resmi 24 saat kesintisiz soak | NOT RUN · normal yük koşusu tamamlanmadı | DEFERRED → Phase 14 yayın öncesi nihai kabul |
| Gerçek Windows uyku/devam | BLOCKED · ortamın firmware'i Windows uyku durumlarını sunmuyor | DEFERRED → Phase 14 yayın öncesi nihai kabul |
| Windows MSI ve Burn yaşam döngüsü | PASS · İngilizce ve Almanca MSI, Türkçe offline Burn, repair, keep/purge, yükseltme, downgrade engeli, kontrollü rollback, sahiplik kontrollü firewall temizliği, LocalService, IPC, SQLite ve gerçek trafik | Runtime eksik senaryosu ve diğer yayın kontrolleri ayrı izlenir. [Phase 14 raporu](../roadmap/reports/phase-14-report.md) |
| Kurulu Desktop | PASS · standart kullanıcı, WebView2, üç dil, Açık/Sistem/Koyu seçimi ve Desktop kapandıktan sonra servis sağlığı | [Phase 14 raporu](../roadmap/reports/phase-14-report.md) |
| Runtime eksikken çevrimdışı kurulum | BLOCKED · WireVanta-Test üzerinde Windows ile gelen ortak WebView2 Runtime kurulu | Runtime bulunmayan referans Windows ortamı gerekli |
| Nihai imza ve SmartScreen | Authenticode `NotSigned` · Onaylı kapsam istisnası (18 Aralık 2026, kullanıcı kararı: imzasız dağıtım, sertifika satın alınmaz) · SmartScreen NOT RUN | İmza PASS sayılmaz. SmartScreen gerçek indirme kökeniyle gözlemlenir, sonuç ve imzasız dağıtım uyarısı kurulum belgesinde açıkça yazılır |

Geçmiş FAIL, NOT RUN ve BLOCKED sonuçları ile PASS ölçümleri [Phase 13 raporunda](../roadmap/reports/phase-13-report.md) korunur. Yeni uzun koşular mevcut VirtualBox ortamında başlatılmaz.

### 1.0.0 yayın kontrol listesi

İşaretlenmemiş maddeler 1.0.0 için tamamlanmadı. Karşılıkları 1.1.0 kabulünde ele alındı.

- [ ] Windows 11 x64 4+ vCPU, 16 GB ve SSD referans ortamında Release ile resmi 30 dakika normal yük. Servis ortalama CPU ≤%3, servis private working set <150 MB, Desktop/WebView2 <350 MB. Gerçek 10 saniyelik örnekleme hedefi ve 15 saniyelik kesintisizlik sınırı geçerli. Trafik atfı, IPC, ETW ve kuyruk kanıtını kaydet.
- [ ] Aynı referans kriterleriyle resmi 24 saat kesintisiz soak. Mevcut araçtaki süre ve eşikleri uygula. Kaynak, trafik, IPC, ETW ve kuyruk ölçümlerini ve kapanışı doğrula.
- [ ] Gerçek Windows uyku ve devam olaylarını, sayaç baseline yenilenmesini, IPC yeniden bağlanmasını ve sürdürülen trafik ölçümünü doğrula. Hypervisor pause ve kayıtlı durum bu kontrol için geçersizdir.
- [ ] Clean Windows offline, standart hesap/UAC, üç dil, runtime yok/mevcut, MSI ve EXE, repair, upgrade ve rollback, keep/purge ve kurulum sonrası service, pipe, SQLite ve gerçek trafik smoke sonuçlarını ekle.
- [ ] Final x64 MSI ve Burn EXE, iki uygulama EXE’si, SHA256SUMS, release notes, üçüncü taraf bildirimleri ve SBOM doğrulansın. Nihai baytlardan hash üret. Authenticode ve SmartScreen durumunu kaydet. Yerel aday doğrulaması [Phase 14 raporunda](../roadmap/reports/phase-14-report.md).
- [ ] Bütün zorunlu sonuçları, ortamı ve doğrulanmış kanıt referanslarını Phase 14 raporuna işle. Dış yayın ve tag yetkisini kullanıcıda bırak.

## WireVanta 1.1.0 kabulü

Üretim durumu **ACCEPTED · [v1.1.0 yayımlandı](https://github.com/HmzT270/WireVanta/releases/tag/v1.1.0)**. Onaylı istisnalar imzasız dağıtım ve native 4K monitördür. Soak kabul süresi proje sahibinin kararıyla 3.600 sn'dir. Açık kalan tek karar, 1.193 MiB/s gönderim koşusunun TCP yeniden iletim incelemesidir (BLOCKED, onaylı istisna değildir). 1.1.1 ile yeniden ölçüldü ve BLOCKED kaldı. [Bütün kesin durumlar](../roadmap/reports/project-closure-report.md#kesin-durumlar). Güncel aday `ac03bec` aşağıdaki ilk alt bölümdedir. `6e4f60e` ve `1cc46b4` önceki adaylardır. İlk tablo `b6f933b4b15fd5db0c5ae9ef479c72a9e6b76c77` adayının tarihsel sonuçlarını korur. `9e73a01` ve `e64ae70` ayrı tarihsel mühür kayıtlarıdır. v1.0.0 tarihsel kayıtları yukarıdadır.

| Kontrol | v1.1.0 durumu | Gereken kanıt |
|---|---|---|
| Resmi 10 dakika idle | DEFERRED → Phase 19 | 16 GiB referans Windows ve mühürlü aday. v1.0.0 tarihsel PASS korunur |
| Resmi 30 dakika normal yük | DEFERRED → Phase 19 · BLOCKED | Kararlı referans Windows ve mühürlü aday |
| Resmi 24 saat kesintisiz soak | DEFERRED → Phase 19 · NOT RUN | Kararlı referans Windows ve mühürlü aday |
| Gerçek Windows uyku/devam | DEFERRED → Phase 19 · BLOCKED | Windows uyku durumlarını destekleyen fiziksel ortam |
| Runtime eksikken çevrimdışı kurulum | DEFERRED → Phase 19 · BLOCKED | Paylaşılan WebView2 Runtime bulunmayan, ayrıca yetkilendirilmiş temiz Windows |
| Authenticode ve SmartScreen | Mühürlü aday MSI, Burn ve uygulama EXE'leri `NotSigned`. SmartScreen NOT RUN | Gerçek dosya kökeniyle Windows gözlemi. [Phase 19 raporu](../roadmap/reports/phase-19-report.md) |
| LocalService ve kısa ETW doğruluk regresyonu | PASS · Mühürlü adayın Burn kurulumunda dört TCP/UDP IPv4/IPv6 vakası, 10 burst/120 gönderici ve gerçek geç TCP IPv4/IPv6 | Kısa döngüsel trafik ölçümünde Winsock–ETW bayt farkı %0, ETW ve kuyruk kaybı sıfır. Kesilmiş önceki koşu korunur. [Phase 19 raporu](../roadmap/reports/phase-19-report.md) |
| Geniş ETW yük matrisi, adaptör ±%2 ve birleşik kaynak bütçesi | DEFERRED → Phase 19. Önceki ürün matrisi NOT RUN ve bağımsız IPv6 ters yön FAIL korunur | 16 GiB referans Windows, mühürlü adayla sürekli 25 MiB/s ve üzeri, olay/s ve IPv6 yön kanıtı |
| WebView2 ve yeni ekranlar | Phase 17 yerel WebView2 sağlık/adaptör smoke ve 17 ekran tarayıcı regresyonu PASS. Kurulu yeni ekranlar ve gerçek veri kabulü BLOCKED. %200, 2560×1440, 4K ve kalan erişilebilirlik DEFERRED → Phase 19 | Kurulu Windows adayıyla veri ve etkileşim doğrulaması. [Phase 17 raporu](../roadmap/reports/phase-17-report.md) |
| IPC 1.12 gözlem sorguları ve hedef koruması | Mühürlü adayda üretim pipe sağlığı, LocalService ve NonReader ACL reddi PASS | Güncel kurulumda Reader oturum yenilemesi, firewall, SCM, GPO ve VPN regresyonu açık. [Phase 19 raporu](../roadmap/reports/phase-19-report.md) |
| Reader yardımı | Mühürlü adayda iki hesaplı UAC, Windows üyeliği, bağımsız denetim kaydı ve oturum yenileme bildirimi PASS | Yeni etkileşimli Windows oturumu, üretim pipe readback ve kalan negatif vakalar açık. [Phase 19 raporu](../roadmap/reports/phase-19-report.md) |
| Gerçek v1.0.0 → v1.1.0 upgrade ve rollback | Teslim edilmiş v1.0.0 MSI'dan yükseltme ve kontrollü rollback PASS. Kurulu EXE'ler, LocalService/servis SID'si, Readers SID'si, SQLite dosyası ve Named Pipe sağlığı doğrulandı. | Referans Burn yükseltmesi, SQLite satır içeriği, ayarlar, grup üyeleri ve firewall verisinin korunması açık. [Phase 19 raporu](../roadmap/reports/phase-19-report.md) |
| MSI ve Burn yaşam döngüsü | Mühürlü adayda temiz İngilizce MSI, Almanca MSI yükseltmesi, downgrade engeli, onarım, varsayılan keep, açık MSI ve Burn purge ve runtime mevcutken Türkçe offline Burn kurulumu PASS | Runtime eksikken offline senaryosu açık. [Phase 19 raporu](../roadmap/reports/phase-19-report.md) |

Bağlayıcı süreler, sınırlar ve geçmiş kanıtlar [v1.1.0 planında](../roadmap/v1.1.0-plan.md). Paket kimliği ve ilerleme [Phase 19 planında](../roadmap/phases/phase-19.md) izlenir.

Mühürlü yerel aday `b6f933b4b15fd5db0c5ae9ef479c72a9e6b76c77` kaynaklarından üretilmiştir. Paket dosya zinciri ile yükseltme ve onarım sonrasında kurulu EXE baytları doğrulanmıştır. Zorunlu açık kabuller ve `artifacts/releases/1.1.0` aktarımı bekliyor. [Phase 19 sonuçları ve hash'ler](../roadmap/reports/phase-19-report.md)

### Güncel mühürlü aday (`ac03bec`)

Kaynak `ac03becdd0074cd0a06b4dedc658d7ee090ed57b`, mühür SHA-256 `6F572B73A74C168E9C93A94492613535C645D62AE2C80A72B379761ACB0F36F6`. Burn `1A013355CE375AFE950B6B7C4493D0C2D4A41071D048C844CAA62B11E7C6E677`, MSI `17AE726542A3850EBAC86824A334D5E4147F26535A7E2B0520225A7F4FCEC259`, `WireVanta.Desktop.exe` `4A555A4F85A1929B8A4D15CA0C9834967CE94DBB74C6BE0945BCE7BAF20AFCA2`, `WireVanta.Service.exe` `87895C3E7D42341085AFF3567D303F13DDC27B772F3FF19C29C91850789D8989`. Tüm dosyalar `NotSigned`.

| Kabul | Durum | Kanıt veya engel |
|---|---|---|
| Normal, soak 3.600 sn, uyku/devam, VPN, GPO, kullanıcı yalıtımı ve 900 sn alım yükü (468 MiB/s) | PASS · `1cc46b4` kanıtı geçerli | Hizmet ikilileri yalnız derleme kimliğinde farklı. [Etki analizi](../roadmap/reports/phase-19-report.md#20-aralık-2026--c983ad3-ve-6e4f60e-adayları-klavye-ve-ekran-okuyucu-kusurları) |
| 900 sn gönderim yükü (1.193 MiB/s) | BLOCKED · TCP kararı | Ürün ölçütleri sınırlar içinde, 36.156 yeniden iletim test akışından ayrılamadı. Onaylı istisna değildir. [İnceleme](../roadmap/reports/phase-19-report.md#20-aralık-2026--ac03bec-ana-windows-kabulleri-udp-sırası-ve-native-4k-kararı) |
| 24 hücreli trafik matrisi | PASS · 24/24 | 20 hücre `1cc46b4` ve Hyper-V eşi, 4 hücre `ac03bec` ve VirtualBox eşi |
| Runtime bulunmayan Windows 11'de çevrimdışı kurulum | PASS | [Ayrıntı](../roadmap/reports/phase-19-report.md#20-aralık-2026--ac03bec-güncel-aday-hizmet-kurtarma-ve-kurulum-yaşam-döngüsü) |
| Yalnız klavye, Narrator, Windows teması | PASS · `6e4f60e` kanıtı geçerli | 18/18, 17/17 ve 4/4. Arayüz dosyaları iki adayda bayt düzeyinde aynı. [Ayrıntı](../roadmap/reports/phase-19-report.md#20-aralık-2026--6e4f60e-klavye-narrator-ve-windows-teması) |
| Gerçek indirme, Mark of the Web, SmartScreen | PASS · gözlem, `6e4f60e` | Edge ve Windows uyarıları çıktı, yayımcı bilinmiyor. [Ayrıntı](../roadmap/reports/phase-19-report.md#20-aralık-2026--6e4f60e-gerçek-indirme-mark-of-the-web-ve-smartscreen) |
| Kurulum yaşam döngüsü | PASS | [Ayrıntı](../roadmap/reports/phase-19-report.md#20-aralık-2026--ac03bec-güncel-aday-hizmet-kurtarma-ve-kurulum-yaşam-döngüsü) |
| Authenticode | Onaylı kapsam istisnası | İmzasız dağıtım, 18 Aralık 2026 kullanıcı kararı. PASS sayılmaz |
| Ana Windows kurulumu, Desktop kaynak ve süre ölçümleri | PASS | Idle hizmet CPU %0,198, Desktop tepe 201 MB, Dashboard p95 48,8 ms. [Ayrıntı](../roadmap/reports/phase-19-report.md#20-aralık-2026--ac03bec-ana-windows-kabulleri-udp-sırası-ve-native-4k-kararı) |
| 1.000 satır p95 ≤200 ms, 1 Hz güncelleme p95 ≤100 ms | PASS | 2.243 satırda 7,7 ms ve 7,5 ms. [Ayrıntı](../roadmap/reports/phase-19-report.md#20-aralık-2026--ac03bec-ana-windows-kabulleri-udp-sırası-ve-native-4k-kararı) |
| Native 2560×1440 monitör | PASS | 17/17 sayfa, iki tema. [Ayrıntı](../roadmap/reports/phase-19-report.md#20-aralık-2026--ac03bec-ana-windows-kabulleri-udp-sırası-ve-native-4k-kararı) |
| Native 4K monitör | Onaylı kapsam istisnası · NOT RUN | 20 Aralık 2026 kullanıcı kararı. PASS sayılmaz. Sanal 4K ve %200 DPI kanıtı korunur |
| 4 UDP sıra hücresi | PASS · VirtualBox host-only eşi / FAIL (tarihsel) · Hyper-V alım yolu | Eksik, yinelenen ve sıra dışı datagram 0. [Ayrıntı](../roadmap/reports/phase-19-report.md#20-aralık-2026--ac03bec-ana-windows-kabulleri-udp-sırası-ve-native-4k-kararı) |
| Küçük paket, çift yön, bağlantı aç/kapa, çok uygulama | PASS | 300 sn, kayıp 0. [Ayrıntı](../roadmap/reports/phase-19-report.md#20-aralık-2026--ac03bec-ana-windows-kabulleri-udp-sırası-ve-native-4k-kararı) |
| `artifacts/releases/1.1.0` aktarımı, tag ve GitHub Release | PASS | [v1.1.0](https://github.com/HmzT270/WireVanta/releases/tag/v1.1.0), 20 Aralık 2026. Geri indirilen altı dosya mühürle aynı |

### Önceki mühürlü aday (`1cc46b4`)

Tablo bu adayın kendi sonuçlarını korur. PARTIAL, BLOCKED ve NOT RUN satırları `6e4f60e` ve `ac03bec` ile ele alındı. Yalnız yüksek yükün gönderim yönündeki TCP kararı BLOCKED kaldı.

Kaynak `1cc46b42ffa859a077b2543f3691353ec9faf163`, mühür SHA-256 `B56A061460F68BF2D2181D7CFD8443A3C5025AFCE82CBBABD976076B1C4EB9BA`. Burn `A8BB4716D55485A9EF2D52D62112EC7D760FAD6DDA5977DAAAFDBFCF521C736E`, MSI `C0FBDE7D75803BC288B57F6AFAAFF1F784FEEDC8B3CDE8D22BA63DDC6A0E0219`, `WireVanta.Desktop.exe` `1D6E0CF6A5BF39784A43AC2F5BED0A811A68421AE921FC06ED6B6728EC910F8A`, `WireVanta.Service.exe` `F62193007F3BE7AE618959E98B36DE4BDAFC265DE7EE38D6B1EF8AE5DE8D3048`. Tüm dosyalar `NotSigned`.

| Kabul | Durum | Kanıt veya engel |
|---|---|---|
| Ana Windows veri korumalı kurulum | PASS | Keep kaldırma ve temiz kurulum, kurulu hash'ler mühürle aynı |
| Resmî Idle 600 sn ve Normal 1.800 sn | PASS | [Phase 19 raporu](../roadmap/reports/phase-19-report.md#19-aralık-2026--1cc46b4-idle-normal-2-saatlik-süreli-koşu-ve-matris) |
| Soak 3.600 sn (v1.1.0 kapısı, proje sahibi kararı 19 Aralık 2026) | PASS | `cf3cc76c`, CPU %0,2805, hizmet tepe 75,5 MB, Desktop tepe 156,2 MB. 7.200 sn ek koşu FAIL (host belleği) korunur |
| 24 hücreli matris | PARTIAL | 20 PASS, 4 UDP sıra FAIL (Hyper-V alım yolu). Bağımsız fiziksel eşle ölçülmedi |
| 2 × 900 sn yüksek yük | PASS · ürün metrikleri / BLOCKED · TCP kararı | Kayıp 0, atıf 0, Dashboard p95 127/194 ms. Host geneli TCP yeniden iletim sayacı ortam BLOCKED |
| Gerçek S3 uyku/devam | PASS | `82a62e03`, 75,0 sn uyku, eş trafiği önce ve sonra 4/4 |
| Temiz Windows 11 konuğu: ağsız Burn, LocalService, 0 dinleyici, GPO, Readers yalıtımı | PASS | Yabancı aynı adlı grupla negatif kurulum 1603 ve temiz geri alma PASS |
| Gerçek WireGuard VPN | PASS | İki tur, ETW fark %0,00, kayıp 0, eş makbuzu, IPC 1.12 ready |
| %200 DPI, sanal 4K, UI Automation | PASS / PARTIAL | 17 sayfada adsız etkileşimli denetim 0. Fiziksel 4K, sesli ekran okuyucu ve yalnız klavye doğrulanmadı. Grafik ekseninde görsel etiket tekrarı bilinen kusur |
| Runtime bulunmayan Windows'ta çevrimdışı kurulum | BLOCKED | Gömülü WebView2 Runtime ağsız kuruldu. Yamasız Server 2022 eşi .NET 10 çalıştıramadı, MSI 1603 ve temiz geri alma |
| Authenticode | Onaylı kapsam istisnası | İmzasız dağıtım, 18 Aralık 2026 kullanıcı kararı. PASS sayılmaz |
| SmartScreen | NOT RUN | Gerçek indirme kökeni gerekir |
| `artifacts/releases/1.1.0` aktarımı, tag ve GitHub Release | BLOCKED | Proje sahibinin açık maddeleri bilerek onaylaması gerekir |

### Önceki mühürlü aday (`9e73a01`)

Kaynak `9e73a0110163fb8107ba9ad09c2432973c86d039`, mühür SHA-256 `46B6666A32459C28357EA5AD278E027EE7627B158045CD4E48034DA5977CD881`. Önceki adayın paketleri ve Windows sonuçları kendi kimliğini korur. [Önceki paket dosyaları ve hash'ler](../roadmap/reports/phase-19-report.md)

| Güncel kontrol | Durum | Kanıt veya engel |
|---|---|---|
| Yerel kalite, CI ve CodeQL, paket içeriği, yalıtılmış galeri | PASS | Sekiz aday dosyası, gömülü MSI, 37 frontend dosyası, 17 ekran × dokuz dil/tema tarayıcı regresyonu |
| Gerçek LocalService, ACL, dört protokol/aile, 10 burst/120 gönderici, sekiz ayrı geç TCP | BLOCKED | 16 GiB VM için yetersiz ana makine belleği. Yeni adayda koşulmadı |
| Gerçek kurulu WebView2, Windows Sistem teması, UI/DPI/erişilebilirlik | BLOCKED | Aynı kısa VM ön koşulu. Yalıtılmış geliştirme smoke'u PASS |
| Readers, üç kurulum dili, gerçek yeni oturum, profil, kurulum, upgrade ve rollback | BLOCKED | Aynı kısa VM ön koşulu. Kurulu binary geri okuması NOT RUN |
| Gerçek firewall/SCM, GPO ve VPN | BLOCKED | Aynı kısa VM ön koşulu |
| Phase 15 tam ölçüm matrisi, birleştirilmiş kaynak ve p95 | NOT RUN | Uygun referans Windows ve bağımsız peer gerekir |
| Resmi 10 dk idle, 30 dk normal, 24 saat soak | NOT RUN | Kararlı 16 GiB referans Windows ve aynı mühürlü paket gerekir. Tarihsel normal yük FAIL ve soak NOT RUN korunur |
| Gerçek Windows uyku/devam | BLOCKED | Fiziksel Windows uyku durumu gerekir |
| Runtime yokken offline kurulum | BLOCKED | Ayrıca yetkilendirilmiş temiz Windows imajı gerekir |
| SmartScreen ve imza | NOT RUN · NotSigned | SmartScreen gerçek dosya kökeni ve mevcut güvenlik politikasıyla gözlemlenecek. WireVanta MSI, Burn ve uygulama EXE'leri imzasız |
| `artifacts/releases/1.1.0` aktarımı | BLOCKED | Zorunlu üretim kabulleri açık |

### Önceki mühürlü aday (`e64ae70`)

Kaynak `e64ae705d15b365089e266874ac1d29d3e12528a`, mühür SHA-256 `560E288459F4D50BD0387E5DDB19AE1511772E4BFEC620B2B702EB264A2344DB`. [Aday dosyaları ve hash'ler](../roadmap/reports/phase-19-report.md#aday-bütünlüğü-ve-kimliği)

| Kabul | Durum | Kanıt veya engel |
|---|---|---|
| Yerel kalite, CI, CodeQL, üç dilli MSI/Burn içeriği ve 51 güncel görsel | PASS | 205 .NET, 15 Vitest, 26 Playwright. 37 frontend dosyası MSI ile eşleşti |
| Ana Windows salt okunur başlangıç envanteri | PASS | 1.0.0 LocalService çalışıyor. 31,06 GiB fiziksel bellek, NVMe ve S3 desteği doğrulandı |
| V1.0.0 yükseltme, gerçek rollback, veri koruma, üç dil, repair/downgrade/keep/purge | PASS · Kısa konuk ve fiziksel yükseltme | Konuk MSI ve Burn yükseltmeleri, gerçek rollback ve test verisi karşılaştırması geçti. Ana Windows'ta geri yüklenebilir yedek, gerçek Burn yükseltmesi ve 95.991 geçmiş kaydının korunması doğrulandı |
| LocalService, üretim pipe, erişim reddi, Readers/UAC ve yeni oturum | PASS · Kısa konuk ve fiziksel sağlık | Konukta iki kimlik ve audit, NonReader ve eski token reddi, yeni oturum IPC 1.12. Ana Windows'ta LocalService/UNRESTRICTED, sıfır backend TCP, mevcut Readers üyeliği ve IPC 1.12. Geniş GPO, firewall/SCM ve VPN kabulleri açık |
| Dört protokol/aile, 10 burst/120 gönderici ve sekiz geç TCP atfı | PASS · Kısa konuk | ETW ve Winsock baytları eşleşti. ETW/kuyruk kaybı 0. Resmî referans yük koşuları açık |
| Fiziksel canlı ETW ve trafik doğruluğu | FAIL · Kuyruk kaybı | ETW aboneliği açık, ETW kaybı 0, kuyruk kaybı 2.293. Tepe derinliği 15.360 ile trafik giriş sınırına ulaştı. 60 saniyelik gözlemde sayaç artmadı. Fiziksel atıf `degraded` |
| Kesinti sonrası fiziksel tanılama | PASS · Yeni kayıp yok | Aynı hizmet neslinde 10 dk düşük yük, 15 dk olağan kullanım ve dört göndericili 1 MiB TCP4 loopback. ETW ve kuyruk kaybı artmadı. Önceki 2.293 kayıp ile oturum boşluğu ilişkilendirilemedi. Tarihsel FAIL açık |
| Fiziksel yeni hizmet nesli ve Desktop kapalı karşılaştırması | PASS · Kısa fiziksel | Normal Desktop çıkışı ve açılışı, üretim Reader IPC 1.12, tek kontrollü hizmet yeniden başlatması, 103.664 SQLite geçmiş kaydının korunması ve 25 dk yeni nesil gözleminde ETW/kuyruk kaybı 0 |
| Fiziksel yeni nesil TCP/UDP IPv4/IPv6 ve burst | PASS · Kısa fiziksel | 4 temel vaka ve 10 burst, 120 gerçek gönderici, socket ve ETW baytları birebir, atıf `ready`, ETW/kuyruk kaybı 0 |
| Fiziksel yeni nesil gerçek geç TCP IPv4/IPv6 | BLOCKED | Fiziksel fixture gerekli kapanış sonrası olay sırasını üretmedi, 0/8. Kısa konukta aynı adayla doğrulanan 8 geç TCP olayı kendi kanıtında korunur |
| Gerçek kurulu WebView2 ekranları | PASS · 17 fiziksel ekran | Türkçe/Koyu, 1278×1408 istemci alanı, 96 DPI. 17 PNG ve SHA-256 manifest yerelde doğrulandı |
| Kurulu dil/tema matrisi, Sistem teması, ek DPI, tepsi ve gerçek rapor dosyası | NOT RUN · Tam matris | Görüntü kanıtı tek fiziksel tema/dil bileşimiyle sınırlı. Mevcut başlatma tercihi yükseltmede korundu |
| Phase 15 peer, 25 MiB/s, adaptör ±%2, birleştirilmiş kaynak ve p95 | NOT RUN | İzole peer ve referans pencere, aynı mühürlü paketle ölçüm gerekir |
| 10 dk idle, 30 dk normal, 24 saat soak | NOT RUN | Güncel adayda resmî süreli koşu yok. Tarihsel 30 dk FAIL ve soak NOT RUN kayıtları korunur |
| Fiziksel uyku/devam | BLOCKED | S3 kullanılabilir. Kurulu adayın ölçüm hatası giderildikten sonra kullanıcıyla zamanlanan fiziksel geçiş gerekir |
| WebView2 Runtime eksik offline | BLOCKED | Ayrı yetkili temiz Windows gerektirir |
| SmartScreen ve Authenticode | NOT RUN · NotSigned | WireVanta paketleri ve uygulama EXE'leri imzasız. Gömülü Microsoft Runtime imzası geçerli |
| Kişisel kullanım ve masaüstü Burn kopyası | READY | Yeni neslin kurulu doğruluğu, hizmet, Reader ve veri koruması doğrulandı. `WireVanta-v1.1.0` masaüstü kopyası ve manifest mühürle aynı. Burn `NotSigned` |
| Üretim ve `artifacts/releases/1.1.0` aktarımı | BLOCKED | Üretim kabulleri tamamlanmadı |

6 Aralık 2026 kısa Windows koşusunda `e64ae70` için dört protokol/aile vakası, 10 burst ve 120 gönderici, altı IPv4 ve iki IPv6 geç TCP atfı doğrulandı. Konuk ETW ve kuyruk kaybı sıfırdı. Fiziksel koşu ayrı kayıt altında tutulur. [Kısa konuk sonuçları](../roadmap/reports/phase-19-report.md#son-kabul-konuk-windows) · [Fiziksel Windows sonuçları](../roadmap/reports/phase-19-report.md#son-kabul-fiziksel-windows)

Kesinti sonrası tanılama, kurulu adayda aynı işlem neslini ve başarılı standart kullanıcı IPC'sini doğruladı. Geçmiş kayıp sayacı korunur. Bu çalışma resmî performans veya ürün atıf doğruluğu kabulünü kapatmıyor. [Zaman çizelgesi ve tanılama kanıtı](../roadmap/reports/phase-19-report.md#otomasyon-kesintisi-ve-fiziksel-trafik-kaybının-incelenmesi)

Yeni hizmet neslinde kısa gerçek fiziksel doğruluk ve veri koruma kanıtı kişisel kullanım için yeterli bulundu. Resmî üretim kapıları ve eski 2.293 olaylık fiziksel FAIL korunur. [Yeni nesil ve mühürlü kişisel kopya](../roadmap/reports/phase-19-report.md#yeni-fiziksel-hizmet-nesli-ve-kişisel-kabul)

### Başlat simgesi düzeltmesi ve referans ön koşulları

| Kabul | Durum | Kanıt veya engel |
|---|---|---|
| `e64ae70` tanıtımlı Başlat kısayolu simgesi | FAIL | Kurulu `.lnk` için `IconLocation` boş. Aynı legacy MSI satırında simge tanımı yok. Ürün hedefi ve kurulu EXE simgesi doğrulandı |
| `27309db` MSI simge kaynağı, Burn zinciri ve paket bütünlüğü | PASS · Yerel ve kaynak CI | MSI simge akışı Desktop EXE ile birebir. Burn içi ve bağımsız MSI aynı. Sekiz dosya yeniden doğrulandı, MSI ve Burn `NotSigned` |
| `27309db` temiz kurulum, gerçek yükseltme ve Windows kabuk simgeleri | PASS · Kısa konuk | Temiz EN MSI ve gerçek v1.0.0 → DE MSI kurulumu. SQLite, geçmiş, tercihler, Readers SID ve iki üye korundu. Başlat, Windows Arama, görev çubuğu ve tepsi PNG kanıtı alındı |
| `27309db` LocalService, IPC ve kısa trafik | PASS · Kısa konuk | LocalService, `UNRESTRICTED`, IPC 1.12 ve sıfır TCP dinleyicisi. Yetkili konuk hesabıyla dört loopback vakasında 589.824 ETW ve socket baytı eşleşti, kayıp 0 |
| `27309db` standart etkileşimli Reader oturum yenilemesi | BLOCKED | Eski standart belirteçte Windows erişimi reddetti. Yeni etkileşimli oturumun Named Pipe ve veri okuması açık |
| `e64ae70` ⇄ `27309db` aynı sürüm geçişi ve geri dönüş | PASS · Kısa konuk | Burn tek adımda MSI'ı yürütmedi. Her yönde doğru Burn ve mühür hash'i eşleşen özgün adlı önbellek MSI'ı ile `REINSTALL=ALL REINSTALLMODE=vemus` doğrulandı. SQLite, Readers, firewall fixture, servis ve IPC korundu |
| `e64ae70` → `27309db` fiziksel kişisel geçiş | PASS · Windows Installer ve veri | Açık kullanıcı onayı, güncel geri yüklenebilir SQLite yedeği, eşleşen mühürlü EXE/DLL, geçmiş, ayar, Readers, firewall, LocalService ve IPC 1.12. Görüntülenen Başlat/Arama simgesi ve kişisel teslim kararı ayrıca doğrulanır |
| Resmî 600 sn idle ve Dashboard p95 | PASS · Fiziksel | `27309db`, 600,011 sn ve 61 örnek. Servis CPU %0,2044, özel çalışma kümeleri 85.581.824 / 305.938.432 bayt. Kaybın artışı 0, p95 86,922 ms. [Ölçüm ve kanıt](../roadmap/reports/phase-19-report.md#fiziksel-600-saniye-idle-ve-dashboard-p95) |
| Ayrı süreçli kısa fiziksel trafik | PASS · `27309db` | Dört TCP/UDP IPv4/IPv6 vakasında Peer socket ile üretim ETW her yönde 589.824 baytta eşleşti. ETW/kuyruk kaybı sıfır |
| Resmî 1.800 sn normal | FAIL · İki fiziksel koşu | Önceki 824,437 sn ve 27/60 çevrimlik pencere kayması kaydı korunur. Ayrı süreçli tekrar 406,990 sn ve 13/60 çevrimden sonra üretimde 490 kuyruk olayı kaybıyla durdu. Dört test PID'sinin baytları eşleşti. ETW ve lifecycle kaybı 0. [Fiziksel kanıt](../roadmap/reports/phase-19-report.md#ayrı-süreçli-fiziksel-ön-kontrol-ve-1800-saniyelik-tekrar) |
| Kuyruk taşması ayırıcı tanılama | PASS · Deterministik ve kısa Windows deneyi / AÇIK · Fiziksel neden | İzole WireVanta-Peer'de gerçek UDP ETW kümelenmesi ve kontrollü tüketici gecikmesi gözlendi. Her vakada 16.000 callback, sıfır ETW ve kuyruk kaybı. 490 olaylık fiziksel tetikleyici ayrışmadı. [Deney](../roadmap/reports/phase-19-report.md#izole-windows-etw-abc-deneyi) |
| Gerçek LocalService çift yığın kısa karşılaştırma | BLOCKED · İki konuğun bellek ön koşulu | Konuk ataması 20 GiB, host fiziksel kullanılabilir 12,89–13,92 GiB. Yeni hizmet, bağımsız trafik ve tanılama açık/kapalı sonuçları NOT RUN. [Üretim yolu karşılaştırması](../roadmap/reports/phase-19-report.md#gerçek-localservice-yolu-ve-çift-konuk-ön-kontrolü) |
| Kalan LocalService/ETW ve Windows güvenlik kabulleri | BLOCKED | Temiz MSI ön kontrolü eski SQLite dosyasını buldu ve veri korundu. Kapanıştan sonra hostta 22,36 GiB kullanılabilir RAM ölçüldü. Yeni çift yığın, Readers/IPC, firewall/UAC ve TCP listener vakaları NOT RUN. [Güncel ön kontrol](../roadmap/reports/phase-19-report.md#kalan-işlevsel-kabuller-ve-fiziksel-performans-kapısı) |
| Kalan arayüz regresyonu | PASS · Tarayıcı / NOT RUN · Yeni kurulu Windows | 15 Vitest ve 26 Playwright. 17 rota, dokuz dil/tema birleşimi. Native DPI, kabuk simgeleri, tepsi ve gerçek hizmet yeniden bağlantısı bu koşuda ölçülmedi. |
| Onaylı konuk veri koruması ve kısa LocalService | PASS · Veri, kurulum, hizmet, yetkisiz ret / FAIL · Üyelik sonrası standart IPC | 16 kalem boyut ve SHA-256 ile özgün konuma döndü. IPC 1.12 sağlık, LocalService ve sıfır TCP listener geçti. Readers üyeliği geri okundu; kısa trafik istemcisi `0x80070005` ile durdu. Çift yığın ve yeni resmî 1.800 sn çalışmadı. [Koşu kanıtı](../roadmap/reports/phase-19-report.md#onaylı-konuk-veri-koruması-ve-kısa-localservice-koşusu) |
| Readers etkileşimli belirteci | PASS · Eski belirteçte beklenen ret / BLOCKED · Yeni oturum | Grup yerel üyelikte var, eski masaüstü belirtecinde yok. Pipe reddi doğrulandı. Yeni logon SID'si ve yeni IPC/trafik sonucu oluşmadı. Tarihsel GuestControl FAIL korunur. [Koşu kanıtı](../roadmap/reports/phase-19-report.md#readers-üyeliği-sonrası-eski-etkileşimli-belirteç) |
| `27309db` Readers yeni etkileşimli oturumu | PASS · IPC 1.12 ve kısa döngü içi trafik | Aynı kullanıcı SID'si, farklı logon SID'si ve etkin Readers SID'si doğrulandı. Standart belirteçle sağlık ve trafik erişimi geçti. İlk geç TCP 7/8, hedefli tekrar 10/8. Tekrarın ETW ve kuyruk kaybı sıfır. Bağımsız Peer ve resmî normal yük ayrı kalır. [Koşu kanıtı](../roadmap/reports/phase-19-report.md#yeni-etkileşimli-readers-oturumunda-ipc) |
| `27309db` yeni oturumda kurulu WebView2 ve firewall ön denetimi | PASS · Ayarlar ve iptal | 96 DPI'da üç dil ve üç tema seçimi erişilebilirlik ağacından doğrulandı. Firewall hedef imajı ve UAC öncesi iptal geçti. Windows Sistem temasının değişimini takip etme, ek ölçekler, gerçek firewall UAC ve hizmet yeniden bağlantısı bu kanıtın dışında. [Koşu kanıtı](../roadmap/reports/phase-19-report.md#yeni-etkileşimli-readers-oturumunda-ipc) |
| `27309db` iki hesaplı Firewall ve tepsi yeniden bağlantısı | PASS · WireVanta-Test | Gerçek kurulu masaüstünde fixture seçildi. Kuralın etkin ve devre dışı durumları Windows COM, iki kimlik SQLite audit ile doğrulandı. Tepsi işlemi yeni LocalService nesli oluşturdu. Windows olayında iki SID ve `verified`, yeni hizmette standart kullanıcı IPC 1.12 sağlığı ve masaüstünde bağlantı doğrulandı. Windows Sistem teması takibi ve ek DPI ölçekleri açık. [Koşu kanıtı](../roadmap/reports/phase-19-report.md#yeni-etkileşimli-readers-oturumunda-ipc) |
| Aynı adayda host-only adaptör ve SQLite | PASS · Ölçülen aralık | 282 sn aralıkta iki Windows/IPC adaptör bayt ölçümü birebir. SQLite `integrity_check` geçti, DB+WAL 22.155.264 bayt. Geniş Phase 15 yük ve adapter matrisi açık |
| `27309db` bağımsız 8/4 GiB çift yığın, burst ve geç TCP | PASS · İşlevsel konuk | Dört protokol/aile ve 12 eşzamanlı gönderici. Socket ile ETW birebir. Geç TCP4/TCP6 6+6, bağımsız alıcı ve doğrulanmış süreç nesli. Windows/IPC adaptör farkları birebir. ETW, FIFO, lifecycle ve kalıcılık kaybı sıfır. İlk echo başlatıcısı FAIL kaydı korunur. [Kanıt](../roadmap/reports/phase-19-report.md#8-gib-test-ve-4-gib-peer-ile-bağımsız-çift-yığın) |
| IPC tanılama karşılaştırması ve fiziksel taşma | PASS · Kısa karşılaştırma / BLOCKED · Fiziksel neden ve yeni 1.800 sn | Açık–kapalı–kapalı–açık çevrimlerinde kayıp yok. Kuyruk tepe 752, birikimli bekleme tepe 721 ms. Fiziksel 490 olay yeniden üretilmedi. Peer iç ağa bağlı. Fiziksel hosttan onaylı bağımsız çift yığın yol halen gerekli. Tarihsel 1.800 sn FAIL kayıtları korunur. [Kanıt](../roadmap/reports/phase-19-report.md#8-gib-test-ve-4-gib-peer-ile-bağımsız-çift-yığın) |
| Fiziksel host-only tekrar ve sağlık kapısı | PASS · Ağ hazırlığı ve geri dönüş / FAIL · Sağlık kapısı / NOT RUN · Trafik | Önceki izole iki uç onayla hazırlandı. Fiziksel LocalService trafik öncesi iki okumada `degraded`, 17.767 birikimli FIFO kaybı ve 15.360 kuyruk tepesi gösterdi. Kısa trafik ve resmî 1.800 sn başlamadı. Geçici IP, konuk kuralları, paylaşım ve NIC geri alındı. Önceki iki resmî FAIL korunur. [Kanıt](../roadmap/reports/phase-19-report.md#fiziksel-host-only-ağ-hazırlığı-ve-hizmet-sağlık-kapısı) |
| Aynı adayda yeni fiziksel hizmet nesli ve 1.800 sn normal yük | PASS · Fiziksel | Onaylı tek SCM yeniden başlatması, canlı SQLite ve pasif sıfır kayıp geçti. Yeni koşu `1836eb4c67be40f8a4513f638c204848`, 1.800,001 sn, 60/60 çevrim, 181 örnek, CPU %0,3714, özel çalışma kümeleri 85.917.696 / 317.898.752 bayt, en uzun örnek aralığı 10.012 ms. Socket–ETW ve Windows–IPC adaptör eşliği, sıfır ETW/FIFO/lifecycle, SQLite bütünlüğü ve geçici ağ temizliği doğrulandı. Önceki iki resmî FAIL ile 490 ve 17.767 kayıtları korunur. [Kanıt](../roadmap/reports/phase-19-report.md#kontrollü-hizmet-nesli-ve-resmî-fiziksel-normal-yük) |
| Phase 15 kapasite ve kısmi hız matrisi | PASS · Ölçülen profiller / NOT RUN · Kalan yön, aile, oran ve yoğunluk profilleri | Üçer 60 sn bağımsız kapasite, en düşük konuk 151,969 ve fiziksel 105,199 MiB/s. Konuk LocalService TCP4 300 sn, 24,999 MiB/s, sıfır kayıp. Kısa UDP4 ve fiziksel 25/63/89 MiB/s hedefleri geçti. İlk konuk TCP4 ve kısa UDP6 başarısızlıkları korunur. [Ölçümler](../roadmap/reports/phase-19-report.md#phase-15-yük-matrisi-ve-fifo-takip-koşusu) |
| Phase 15 fiziksel 900 sn yüksek yük | FAIL · TCP gönderici zaman aşımı | Yaklaşık 300 sn sonra kesildi. 1.220 IPC örneğinde sıfır ETW/FIFO/lifecycle/kalıcılık kaybı. Bağımsız son socket makbuzu ve adaptör kapanışı yok. Hizmet %0,1544 CPU ve 77.377.536 bayt tepe, Desktop/WebView2 açık değildi. Ayrı salt okunur SQLite bütünlüğü PASS. [Ölçümler](../roadmap/reports/phase-19-report.md#phase-15-yük-matrisi-ve-fifo-takip-koşusu) |
| FIFO 490 ve 17.767 neden ayrıştırması | PASS · Kontrollü regresyon / BLOCKED · Tarihsel fiziksel neden | 100/500 ms tüketici gecikmesi ve 250 ms/2 sn/5 sn SQLite regresyonu geçti. 490 kontrollü ret ayrı fixture kanıtı. 490 fiziksel kayıp ve eski hizmetteki 17.767 birikimli kayıp yeniden üretilmedi. [Kanıt](../roadmap/reports/phase-19-report.md#phase-15-yük-matrisi-ve-fifo-takip-koşusu) |
| TCP 900 sn fiziksel kapasite | FAIL · 10 Aralık / FAIL · 11 Aralık 325 sn tanılama / NOT RUN · Yeni 900 sn | Önceki yazma zaman aşımı 6,614 sn Peer heartbeat boşluğunda. Yeni deneme 175,602 sn'de Winsock 10060 ve 73,129 sn heartbeat boşluğuyla kesildi. Kısmi ETW/FIFO/lifecycle/kalıcılık kaybı 0. Kararlı bağımsız Peer gerekiyor. [Tanılama](../roadmap/reports/phase-19-report.md#tcp-ve-udp6-kesintilerinin-iki-uçlu-tanılaması) |
| UDP6 10 MiB/s kısa ve sürekli kapasite | FAIL · Tanılamalı kısa / PASS · Bağımsız kısa socket kontrolü / NOT RUN · 300 sn | 43.621 gönderim ve 43.606 teslim. Tanılama kapalı karşılaştırmada 43.600/43.600. Eski socket tampon hatası yeniden oluşmadı, nedeni açık. [Phase 15 profil matrisi](../roadmap/phases/phase-15.md#güncel-üretim-kabul-matrisi) |
| Peer kararlılığı ve 900 sn ön koşulu | PASS · Kısa heartbeat ve TCP4 socket / BLOCKED · Kararlı yüksek yük ön koşulu / NOT RUN · Yeni 900 sn | 61,026 sn boşta, 20,010 sn TCP4 ve iki uçta 20.971.520 bayt. Yeni VBox heartbeat olayı yok. Peer kısa yükte %100 CPU, işlemci kuyruğu 6. Geçmiş VM yürütme kesintisinin tetikleyicisi ve uzun kabul açık. [Güncel kanıt](../roadmap/reports/phase-19-report.md#peer-kararlılığı-ve-udp6-teslim-ayrımı) |
| UDP6 A/B/B/A teslim ve 300 sn ürün profilleri | FAIL · A1 / PASS · Üç kısa teslim / NOT RUN · Kalan 300 sn profilleri | İlk kısa koşuda sıra 0–14 eksik. UDP çıkışı başarılı gönderimleri saydı, iki sanal NIC unicast sayaçları örtüştü ve alıcı Windows UDP girişi uygulama makbuzunu doğruladı. Komşu çözümlemesi olası, kesin tetikleyici açık. Temiz LocalService olmadan yeni ürün profili geçerli sayılmadı. [Sayaç kıyası](../roadmap/reports/phase-19-report.md#peer-kararlılığı-ve-udp6-teslim-ayrımı) |
| 11 Aralık · Kurulu LocalService 1/10 MiB/s | PASS · TCP4 Test → Peer 1 MiB/s / FAIL · UDP6 Test → Peer 1 MiB/s / BLOCKED · Ters TCP4 / NOT RUN · 13 profil | TCP4 300 sn, 314.572.800 bayt iki socket ve ETW ile eşleşti. Soğuk UDP6'da ilk 15 datagram kayıp. Ürün kayıp sayaçları sıfır. Ters TCP4 yaklaşık 124. saniyede Test konuk kapanışıyla kesildi. 16 kalemlik özgün konuk verisi doğrulanarak geri yüklendi. [Kurulu hizmet kanıtı](../roadmap/reports/phase-19-report.md#kurulu-localservice-ile-300-saniyelik-düşük-yük-matrisi) |
| 13 Aralık · Peer-02 ve LocalService | PARTIAL · 20 hücrede 300 sn kayıt / FAIL · FIFO / BLOCKED · kapasite | TCP4 her iki yönde 1/10/25 MiB/s geçti. TCP6 iki yönde 25 MiB/s altında. UDP 25 MiB/s kısa denemelerde yetersiz. 6.816 olay ve 9.542.400 bayt gönderim kaybı görüldü. [Kararlar](../roadmap/phases/phase-15.md) ve [makbuzlar](../roadmap/reports/phase-19-peer02.md) |
| 17 Aralık · FIFO sınırlı geri basınç | PASS · Kaynak regresyonu / NOT RUN · Yeni aday kurulu yük | `a5f7d92` ikilileri sentetik patlamada 8 denemenin üçünde 1.666–5.661 ret verdi, aday kurulmadı. Yeni kaynak kapasiteyi değiştirmeden 1 sn sınırlı bekleme ekler. 10 koşuda 80/80 deneme kayıpsız, en uzun bekleme 8.928 µs. CI'da görülen 5.766 ret `a5f7d92` okuyucu el sıkışmasındaki kaybolan uyandırmaya bağlandı ve düzeltildi. Dış CPU yükü ve kapsama altında 240/240 deneme kayıpsız. Kapsamalı 216 servis ve 4 çekirdek testi PASS. Gerçek ETW teslimi ve tarihsel retler ayrı. [Rapor](../roadmap/reports/phase-19-report.md#sınırlı-geri-basınç-ve-kaynak-düzeltmesi) |
| 17 Aralık · `9123c31` mühürlü aday | PASS · Paket mühürü / NOT RUN · Kurulu kabul | Mühür SHA-256 `F1D4B8FD5A1F0592F1792CB7C7BB51CEE1910E580549F7BC6B410E5B7EF9510C`. MSI 163.913.728 bayt `96ADD6F3AE915850AAE0308625B0AB9BB150FDEB229666A01604BE18A1CA457B`, Burn 452.553.655 bayt `51BFD7911234C78FC14131A9E778DFE1124DC7631EEFCAD8161C3987AAEE2027`. Metadata, SBOM, gömülü MSI ve MSI içi EXE eşliği PASS, `NotSigned`. İlk deneme eski WiX ara çıktısı nedeniyle mühür denetiminde reddedildi ve temiz tekrarlandı. Host belleği Test ve Peer-02 için yetersiz, aday kurulmadı. [Rapor](../roadmap/reports/phase-19-report.md#17-aralık-2026--9123c31-adayı) |
| 18 Aralık · `9123c31` kurulu 24 hücre | PASS · Kurulum ve ürün kaybı / PARTIAL · 7 PASS, 7 FAIL, 10 BLOCKED | Temiz MSI kodu 0, LocalService, TCP dinleyicisi yok, SQLite, IPC, Başlat simgesi ve Readers PASS. Tamamlanan 23 koşuda ETW/FIFO/yaşam döngüsü/kalıcılık kaybı 0, hizmet CPU çoğunlukla %0,2–0,45, tepe çalışma kümesi en çok 83,7 MB. Yedi UDP/TCP FAIL ve on ortam BLOCKED kaydı korunur. Test özgün veriye `RESTORE=VERIFIED` ile döndü. [Rapor](../roadmap/reports/phase-19-report.md#18-aralık-2026--9123c31-kurulu-hizmet-ve-24-hücre) |
| 24 saat kesintisiz soak | Gerekmiyor · tamamlanmadı | `163b53c` koşusu 13.910 sn'de BLOCKED. v1.1.0 kabul süresi proje sahibinin 19 Aralık 2026 kararıyla 3.600 sn, `1cc46b4` ile PASS. Proje sahibi bu kararı 20 Aralık 2026'da yazılı olarak doğruladı. |

`e64ae70` kişisel READY kararı tarihsel kanıt olarak korunur. Kurulu `27309db` için fiziksel kurulum ve veri doğrulaması geçti. Yeni 490 kuyruk kaybı ve açık fiziksel Başlat/Arama görünüm kaydı ile aday için yeni kişisel READY kararı verilmedi. O tarihte üretim **BLOCKED** idi. [Yeni adayın Windows ve referans kabulleri](../roadmap/reports/phase-19-report.md#başlat-simgesi-adayının-windows-kabulü)
