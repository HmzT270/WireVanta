# Phase 19 aday ve kabul raporu

5 Aralık 2026. **Yerel aday mühürlü. Üretim ve nihai aday dizinine aktarım BLOCKED.** Windows kurulum ve referans kabul koşuları açık. Ana Windows üzerindeki mevcut v1.0.0 kurulumu ve veriler korundu. Yayın veya tag oluşturulmadı.

## Faz sonuçları

- **Phase 15.** Sınırlı ETW FIFO, lifecycle rezervi, bağımsız tüketim ve kalıcılık, ayrı kayıp muhasebesi ve rota anlamı. Tarihsel kısa LocalService koşusunda TCP/UDP IPv4/IPv6, 10 burst ve 120 gerçek göndericide sıfır ETW/kuyruk kaybı ve %0 Winsock bayt farkı doğrulandı. Geç TCP atfı doğrulandı. Bu kanıt yeni mühürlü adayın API, ürün hızı veya kaynak kabulü sayılmaz. Gerçek kullanımda gözlenen 3.596 kuyruk olayının kesin nedeni belirlenemedi. [Phase 15](phase-15-report.md)
- **Phase 16.** 17 ekranın ortak tasarımı, grafikler, tema/dil, klavye ve kontrast revizyonu. Önceki 51 gerçek WebView2 ekranı ve Ekran Okuyucusu smoke kanıtı korundu. Kurulu son adayda %200 DPI, 1440p/4K ve kalan erişilebilirlik açık. [Phase 16](phase-16-report.md)
- **Phase 17.** IPC 1.12, uygulama nesli ve doğrulanmış imaj grupları, filtrelenen sınırlı bağlantı ve uygulama sorguları, ayrı geçmiş serileri, ortak UTC aralığı ve Overview kaynak özetleri. Saklanan kota saat dilimi dil tercihinden bağımsız. [Phase 17](phase-17-report.md)
- **Phase 18.** Üç dilli MSI/Burn, W markası, ayrı kimlikle Readers yardımcısı, sahiplik denetimi ve makine kurulum dili. Gerçek v1.0.0 MSI/Burn referansları bağımsız hash ile doğrulandı. Son ürünün gerçek iki hesaplı UAC, Windows üyeliği ve yükseltme/rollback kanıtı açık. [Phase 18](phase-18-report.md)

## Phase 19 yerel sonuçları

- **WV-P19-T01 · PASS.** Locked restore ve NuGet audit all, tam Release build 0 uyarı/0 hata, .NET format, ESLint, TypeScript, Prettier, 197 .NET, 15 Vitest, 21 Playwright. EN/DE/TR ve tüm 17 rota, dokuz dil/tema birleşiminde çalıştı. Üretim npm audit 0. Gitleaks v1.1.0 kaynak aralığı 0 bulgu. Test raporları ve ham görseller Git dışında kalır.
- **Kapsam.** .NET uygulama satır kapsamı %85,43 (3.359/3.932). TrafficWorker %100/%91,66, ApplicationAttribution %96,87/%91,89, ApplicationMeter %99,07/%95,16, ObservationQueries %99,32/%79,87, ApplicationMetadataWorker %100/%77,77, WindowsExecutableIcon %100/%76,92 ve ReadersClaim %100/%100 satır/dal. Native InstallerReaders %5,68/%9,00. Konuk Windows eylem zinciri kapsam ve güvenlik kabulü açıktır. Kapsam raporu SHA-256 `424B210B3DE823DE31914461AA0D4D3FE83F7F20EAC5CF36A950C5AE68EF63F4`.
- **PASS · Yerel görsel regresyon.** 17 ekran için 51 tarayıcı fixture görüntüsü. Manifest SHA-256 `9F913112980B40382411EBC1B39315C867C283BEF2F8FF73F4D7D3934859B2A7`. Başlangıç JS 475,58 kB, gzip 147,39 kB. Geç yüklenen grafik 503,24 kB. Yalıtılmış Windows 11 WPF/WebView2 geliştirme koşusunda adaptör hızları gerçek Named Pipe üzerinden geldi. Smoke 2.548 ms, kanıt SHA-256 `8C4DB17EE242125F5C8A01159DE35D825DD06134E21715D4F2EFDF42C9D29BE5`. Tarayıcı ve geliştirme koşularının frontend giriş dosyası SHA-256 `58C744049456FED9A51B0D97AD0B3E24436A63140ACA42F83CB5983C3D5ECD8B`. Resmi Dashboard p95 ve kurulu WebView2 kabulü açık.
- **WV-P19-T02 · NOT RUN.** Güncel adayda resmi 10 dakika idle, 30 dakika normal yük ve 24 saat soak başlatılmadı. 25 MiB/s ve üzeri, olay/s, IPv6 ters yön, aynı kapsamda %2 adaptör doğruluğu, birleşik CPU/RAM ve 1.000 satır/1 Hz p95 aday kabulü açık. Geçmiş ölçüm ve FAIL kayıtları korunur.
- **WV-P19-T03 · BLOCKED / NOT RUN.** Gerçek uyku/devam için uygun fiziksel Windows, çevrimdışı runtime yok senaryosu için ayrıca yetkili temiz imaj ve SmartScreen için gerçek kökenli Windows gözlemi gerekir. Son kaynak ölçümü 16,65 GiB kullanılabilir host RAM, 20,81/69,06 GiB commit, 253,25 GiB C: boşluk. WireVanta-Test 16 GiB ve WireVanta-Peer 4 GiB olarak kapalı. Kullanıcı VM kabulünün yeni onayla başlatılmasını istedi. Buna bağlı kurulum, iki hesaplı UAC, Readers, GPO/VPN, yükseltme, rollback, repair, keep/purge ve LocalService/ETW sonuçları açık.

## WV-P19-T04 aday kimliği

Aday temiz `b6f933b4b15fd5db0c5ae9ef479c72a9e6b76c77` kaynak commit'inden üretildi. Doğrulama aracı `ea8357da253c59215b80032ac2858cabecbdbae6`. IPC 1.12, Release win-x64 self-contained. İlk doğrulamada Burn çıkarımı container dosyalarının özgün adlarını vermedi. Doğrulayıcı bootstrapper üstverisini de çıkardı ve aynı paket baytlarıyla tekrar çalıştı. Paketler yeniden derlenmedi.

`artifacts/candidates/1.1.0/b6f933b4b15fd5db0c5ae9ef479c72a9e6b76c77/package` altında sekiz çıktı doğrulandı. Mühür SHA-256 `F4D648A5C4D7DE4F5BC0D64E2A8D1E740BF6B3F7D0413D402C4B8CEFA4261B27`. Mühür 26 kilit girdisini, dosya boyutları ve imzaları, gömülü MSI hash'ini, beklenen kurulu yürütülebilir hash'lerini ve WebView2 1.3.319.41 imzasını doğrular. Kurulu EXE ölçümü açık.

- `WireVanta-1.1.0-win-x64.msi`, 163.721.216 bayt, `4F53853012F14DA9C437398578BFE0830A748CC056C56D09B8115ACEBC36087E`, `NotSigned`.
- `WireVanta-Setup-1.1.0-win-x64.exe`, 452.474.663 bayt, `418A7E7AFE5192C332E381C55630B601892E0891FF3331F706DBA4E2D239B89A`, `NotSigned`.
- `WireVanta.Desktop.exe`, 172.544 bayt, `B91FCFBB9392114EEEBF78661D5CB2E498BE61F91CB2B61A3EE39628143FA9F6`, `NotSigned`.
- `WireVanta.Service.exe`, 162.304 bayt, `DF53D09946313133B1BE591912F85CAF74CA2060325BDD5FC650290114790D30`, `NotSigned`.
- `SHA256SUMS.txt`, sürüm notları, üçüncü taraf bildirimleri ve CycloneDX SBOM. SBOM 158 bileşen. Burn içindeki MSI ve MSI içindeki Desktop/Service baytları bağımsız dosyalarla eşleşti. İmzalı WebView2 yükü ve üç dil doğrulandı. Dağıtım assembly'sinde smoke ve kabul araçları yok. Ayrı rollback türevi SHA-256 `DCE94D6395B9C517BDCBD807635670ADFBC7318603B9BB731C52FD003760AC15`. Türev ürün paketinde bulunmaz.

## Kurulum ve kaldırma

Üretim kabulü açıkken aday onaylı test ortamında tutulur. Kabul tamamlandığında çevrimdışı WebView2 zinciri için Burn EXE kullanılır. Bağımsız MSI önceden mevcut WebView2 Runtime gerektirir. Kurulumdan önce paket SHA-256 değerini manifestle karşılaştır. Windows güvenlik uyarısında paketin gerçek imza ve köken durumunu kontrol et. Normal kaldırmada Windows'un Yüklü Uygulamalar sayfasından WireVanta'yı kaldır. Varsayılan işlem veriyi korur. Testte açık veri silme senaryosu yalnız yedek ve sahiplik doğrulamasıyla çalıştırılır.

Üretim aktarımı için aday baytları tekrar derlenmeden kullanılır. Kurulum ve diğer zorunlu kabul sonuçları aynı SHA-256 kimliğine bağlandıktan sonra `artifacts/releases/1.1.0` hedefi doğrulanır. [Üretim kabul matrisi](../../release/production-acceptance.md)
