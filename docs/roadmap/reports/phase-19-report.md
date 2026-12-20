# Phase 19 aday ve kabul raporu

20 Aralık 2026. **v1.1.0 yayımlandı, kaynak `ac03bec`.** İmzasız dağıtım ve native 4K monitör onaylı kapsam istisnasıdır, PASS sayılmaz. 1.193 MiB/s gönderim koşusunun TCP kararı BLOCKED kaldı. [Proje kapanışı ve kesin durumlar](project-closure-report.md) [Son kabul sonuçları](#20-aralık-2026--ac03bec-ana-windows-kabulleri-udp-sırası-ve-native-4k-kararı)

Aşağıdaki özet 6 Aralık 2026 tarihlidir ve tarihsel kayıt olarak korunur. **Hibrit kabul adayı `e64ae70` mühürlü. Kişisel kullanım READY, üretim kabulü BLOCKED.** Ana Windows'ta veri korumalı v1.1.0 yükseltmesi ve yeni hizmet neslinde fiziksel kısa doğrulama tamamlandı. Eski hizmet neslinin 2.293 kuyruk kaybı kanıtı korunur. [Yeni hizmet nesli ve kişisel kabul](#yeni-fiziksel-hizmet-nesli-ve-kişisel-kabul)

## Faz sonuçları

- **Phase 15.** Sınırlı ETW FIFO, lifecycle rezervi, bağımsız tüketim ve kalıcılık, ayrı kayıp muhasebesi ve rota anlamı. Tarihsel kısa LocalService koşusunda TCP/UDP IPv4/IPv6, 10 burst ve 120 gerçek göndericide sıfır ETW/kuyruk kaybı ve %0 Winsock bayt farkı doğrulandı. Geç TCP atfı doğrulandı. Bu kanıt yeni mühürlü adayın API, ürün hızı veya kaynak kabulü sayılmaz. Gerçek kullanımda gözlenen 3.596 kuyruk olayının kesin nedeni belirlenemedi. [Phase 15](phase-15-report.md)
- **Phase 16.** 17 ekranın ortak tasarımı, grafikler, tema/dil, klavye ve kontrast revizyonu. Önceki 51 gerçek WebView2 ekranı ve Ekran Okuyucusu smoke kanıtı korundu. Kurulu son adayda %200 DPI, 1440p/4K ve kalan erişilebilirlik açık. [Phase 16](phase-16-report.md)
- **Phase 17.** IPC 1.12, uygulama nesli ve doğrulanmış imaj grupları, filtrelenen sınırlı bağlantı ve uygulama sorguları, ayrı geçmiş serileri, ortak UTC aralığı ve Overview kaynak özetleri. Saklanan kota saat dilimi dil tercihinden bağımsız. [Phase 17](phase-17-report.md)
- **Phase 18.** Üç dilli MSI/Burn, W markası, ayrı kimlikle Readers yardımcısı, sahiplik denetimi ve makine kurulum dili. Gerçek v1.0.0 MSI/Burn referansları bağımsız hash ile doğrulandı. Mühürlü adayın konuk kanıtı aşağıda kayıtlıdır. [Phase 18](phase-18-report.md)

## Phase 19 yerel sonuçları

- **WV-P19-T01 · PASS.** Locked restore ve NuGet audit all, tam Release build 0 uyarı/0 hata, .NET format, ESLint, TypeScript, Prettier, 197 .NET, 15 Vitest, 21 Playwright. EN/DE/TR ve tüm 17 rota, dokuz dil/tema birleşiminde çalıştı. Üretim npm audit 0. Gitleaks v1.1.0 kaynak aralığı 0 bulgu. Test raporları ve ham görseller Git dışında kalır.
- **GitHub · PASS.** Mühür kaydını içeren `8b149a6` üzerinde CI #35 ve C#/JavaScript/TypeScript CodeQL #13 tamamlandı. [CI](https://github.com/HmzT270/WireVanta/actions/runs/47509520242) · [CodeQL](https://github.com/HmzT270/WireVanta/actions/runs/47509520202)
- **Kapsam.** .NET uygulama satır kapsamı %85,43 (3.359/3.932). TrafficWorker %100/%91,66, ApplicationAttribution %96,87/%91,89, ApplicationMeter %99,07/%95,16, ObservationQueries %99,32/%79,87, ApplicationMetadataWorker %100/%77,77, WindowsExecutableIcon %100/%76,92 ve ReadersClaim %100/%100 satır/dal. Native InstallerReaders %5,68/%9,00. Konuk Windows eylem zinciri kapsam ve güvenlik kabulü açıktır. Kapsam raporu SHA-256 `424B210B3DE823DE31914461AA0D4D3FE83F7F20EAC5CF36A950C5AE68EF63F4`.
- **PASS · Yerel görsel regresyon.** 17 ekran için 51 tarayıcı fixture görüntüsü. Manifest SHA-256 `9F913112980B40382411EBC1B39315C867C283BEF2F8FF73F4D7D3934859B2A7`. Başlangıç JS 475,58 kB, gzip 147,39 kB. Geç yüklenen grafik 503,24 kB. Yalıtılmış Windows 11 WPF/WebView2 geliştirme koşusunda adaptör hızları gerçek Named Pipe üzerinden geldi. Smoke 2.548 ms, kanıt SHA-256 `8C4DB17EE242125F5C8A01159DE35D825DD06134E21715D4F2EFDF42C9D29BE5`. Tarayıcı ve geliştirme koşularının frontend giriş dosyası SHA-256 `58C744049456FED9A51B0D97AD0B3E24436A63140ACA42F83CB5983C3D5ECD8B`. Resmi Dashboard p95 ve kurulu WebView2 kabulü açık.
- **WV-P19-T02 · NOT RUN.** Güncel adayda resmi 10 dakika idle, 30 dakika normal yük ve 24 saat soak başlatılmadı. 25 MiB/s ve üzeri, olay/s, IPv6 ters yön, aynı kapsamda %2 adaptör doğruluğu, birleşik CPU/RAM ve 1.000 satır/1 Hz p95 aday kabulü açık. Geçmiş ölçüm ve FAIL kayıtları korunur.
- **WV-P19-T03 · BLOCKED / NOT RUN.** Gerçek uyku/devam için uygun fiziksel Windows, çevrimdışı runtime yok senaryosu için ayrıca yetkili temiz imaj ve SmartScreen için gerçek kökenli Windows gözlemi gerekir. Mühürlü adayın GPO, VPN ve firewall yeniden kabulleri açık.

## WV-P19-T04 önceki aday kimliği

Aday temiz `b6f933b4b15fd5db0c5ae9ef479c72a9e6b76c77` kaynak commit'inden üretildi. Doğrulama aracı `ea8357da253c59215b80032ac2858cabecbdbae6`. IPC 1.12, Release win-x64 self-contained. İlk doğrulamada Burn çıkarımı container dosyalarının özgün adlarını vermedi. Doğrulayıcı bootstrapper üstverisini de çıkardı ve aynı paket baytlarıyla tekrar çalıştı. Paketler yeniden derlenmedi.

`artifacts/candidates/1.1.0/b6f933b4b15fd5db0c5ae9ef479c72a9e6b76c77/package` altında sekiz çıktı doğrulandı. Mühür SHA-256 `F4D648A5C4D7DE4F5BC0D64E2A8D1E740BF6B3F7D0413D402C4B8CEFA4261B27`. Mühür 26 kilit girdisini, dosya boyutları ve imzaları, gömülü MSI hash'ini, beklenen kurulu yürütülebilir hash'lerini ve WebView2 1.3.319.41 imzasını doğrular. Kurulu Desktop ve Service EXE hash'leri Almanca yükseltme ve onarım sonrasında mühürle eşleşti.

- `WireVanta-1.1.0-win-x64.msi`, 163.721.216 bayt, `4F53853012F14DA9C437398578BFE0830A748CC056C56D09B8115ACEBC36087E`, `NotSigned`.
- `WireVanta-Setup-1.1.0-win-x64.exe`, 452.474.663 bayt, `418A7E7AFE5192C332E381C55630B601892E0891FF3331F706DBA4E2D239B89A`, `NotSigned`.
- `WireVanta.Desktop.exe`, 172.544 bayt, `B91FCFBB9392114EEEBF78661D5CB2E498BE61F91CB2B61A3EE39628143FA9F6`, `NotSigned`.
- `WireVanta.Service.exe`, 162.304 bayt, `DF53D09946313133B1BE591912F85CAF74CA2060325BDD5FC650290114790D30`, `NotSigned`.
- `SHA256SUMS.txt`, sürüm notları, üçüncü taraf bildirimleri ve CycloneDX SBOM. SBOM 158 bileşen. Burn içindeki MSI ve MSI içindeki Desktop/Service baytları bağımsız dosyalarla eşleşti. İmzalı WebView2 yükü ve üç dil doğrulandı. Dağıtım assembly'sinde smoke ve kabul araçları yok. Ayrı rollback türevi SHA-256 `DCE94D6395B9C517BDCBD807635670ADFBC7318603B9BB731C52FD003760AC15`. Türev ürün paketinde bulunmaz.

## Önceki mühürlü adayın kısa Windows VM kabulü

WireVanta-Test, Windows 11 Pro x64 build 26300, 16 GiB RAM ve 4 vCPU. WireVanta-Peer kapalı kaldı. Başlangıçta host 31,06 GiB fiziksel RAM, 21,54 GiB kullanılabilir RAM, 14,48/69,06 GiB commit ve C: üzerinde 253,26 GiB boş alan gösterdi. Geri dönüş snapshot'ı alındı. Konuk paketi yeniden hash'ledi. Koşu `5d49b0fcb71f45a58f55a0a6cb6d0640`, konuk medya manifesti SHA-256 `D9C13B61E113D35AA2A97D7778706FF7000F11D41E6E0248B04C464C09EBAF68`.

- **PASS · v1.0.0 MSI referansı ve kontrollü rollback.** Teslim edilmiş v1.0.0 MSI hash'i doğrulandı. Ayrı rollback türevi beklenen 1603 ile durdu. Windows Installer kaydı, önceki kurulu Service ve Desktop EXE hash'leri, Readers SID'si, LocalService ve `UNRESTRICTED` servis SID'si, SQLite dosyası ve üretim Named Pipe sağlığı geri okundu. Referans Burn üzerinden yükseltme, SQLite satır değerleri, kullanıcı tercihleri ve mevcut üyelikleri olan yükseltme kapsamları açık.
- **PASS · Almanca v1.1.0 MSI yükseltmesi, downgrade engeli ve onarım.** Windows 1031 kurulum dilini kaydetti. Önceki MSI kaydı kaldırıldı, Readers SID'si korundu. Masaüstü ve servis EXE'leri mühürle eşleşti. IPC 1.12 hazır, servis hesabı LocalService, servis SID'si `UNRESTRICTED` ve backend TCP dinleyici sayısı sıfır. SQLite dosyası mevcuttu. Önceki MSI sürüm korumasıyla reddedildi.
- **PASS · Readers üyeliği öncesi gerçek Named Pipe ACL reddi.** Windows standart hesabı üretim pipe'ına almadı. Kanıt SHA-256 `CA349F2E8FC77F8A0ABF1FCB41F73AF9027651F2AB2908AA8796827DFF6ADD6D`.
- **PASS · Gerçek iki hesaplı Readers üyeliği.** Kurulu uygulama standart oturumda WebView2 ile açıldı. Windows yerel üyeliği ve ayrı requester/approver kimlikleriyle tek doğrulanmış denetim kaydı bulundu. Kurulu kullanıcı arayüzü oturumu kapatıp yeniden açma mesajını gösterdi. Mevcut standart belirteçle pipe erişimi reddedildi. Yeni etkileşimli oturumdaki Reader erişimi **NOT RUN**. VM'de Uzak Masaüstü kapalıydı ve GuestControl mevcut oturumdan bağımsız yeni bir Windows masaüstü oturumu açmadı.
- **NOT RUN · İlk kısa ETW koşusunun kalan vakaları.** TCP/UDP IPv4/IPv6 ve ilk yedi burst turunda Winsock–ETW bayt farkı %0, ETW ve kuyruk kaybı sıfırdı. Kayıt sonuç kodu olmadan kesildi. Konuk daha sonra 14.47 UTC'de yeniden açıldı. Yeniden açılmanın nedeni doğrulanmadı. Kalan burst ve gerçek geç TCP kanıtı bu koşu için oluşmadı. İlk kanıt SHA-256 `ABA66142C1C3FB350186AD506E910152F6521CD06F5CC57C92E596D9039F9052`.
- **FAIL · İlk devam denemesinin test koordinasyonu.** Aynı koşu için iki yükseltilmiş görev çakıştı. Sonuç dosyası kilitlendi ve bir görev sahipliği doğrulanmış kurulumu temizlerken diğer görev IPC ve ETW ölçümü yapıyordu. Named Pipe `DeadlineExceeded` ve eksik bayt kayıtları test koşusunu geçersiz kıldı. Bu deneme ürün doğruluğuna kanıt olarak kullanılmaz. Temizlikte özgün boş Readers grubu aynı SID ile geri geldi. Trafik kanıtı SHA-256 `36D39A67BFA6814B53AF337B231CE23E719728C49F7063B98B1514C697089B20`. Ayrı koşu ve tek Windows mutex'i kullanıldı.
- **PASS · Temiz İngilizce MSI, varsayılan kaldırma ve açık purge.** Tek işçi koşusu `16bf73b91825442a949c30c1ac7c62fb` aynı mühürlü baytlarla çalıştı. İngilizce kurulum dili 1033, LocalService, IPC 1.12 ve kurulu EXE hash'leri doğrulandı. Varsayılan kaldırma SQLite dosyasını korudu. Yeniden kurulumdan sonra `WVPURGE=1` dosyayı kaldırdı. Her iki kaldırma servisi, ürün dizinini ve kurulumun oluşturduğu Readers grubunu temizledi. Önceden var olan yabancı dosya kendi SHA-256 değerini korudu.
- **PASS · Türkçe offline Burn kurulumu ve kısa ETW regresyonu.** Konuk ağ bağdaştırıcısı kapalı ve paylaşılan WebView2 Runtime mevcutken Burn kuruldu. Makine kurulum dili 1055, kurulu EXE hash'leri, LocalService, SQLite dosyası, IPC 1.12 ve sıfır backend TCP dinleyicisi doğrulandı. Gerçek TCP/UDP IPv4/IPv6, 10 burst turunda 120 gönderici ve IPv4/IPv6 geç TCP atfı PASS. Ölçülen Winsock–ETW bayt farkı %0, ETW ve kuyruk kaybı sıfır. Trafik kanıtı SHA-256 `52F5B4A4069084590A9331C945427A4E8FC2871018B34C23C116028793673068`.
- **PASS · Burn purge ve konuk temizliği.** Açık purge ürün servisini, dosyalarını, sahipliği doğrulanmış Readers grubunu ve test veritabanını kaldırdı. Paylaşılan WebView2 Runtime `158.0.4370.61` korundu. Konuk ağ bağdaştırıcısı ve özgün Readers SID'si geri geldi. Her iki koşunun geçici VM paylaşımları ve test medyaları kaldırıldı. Son sonuç dosyası SHA-256 `8FD21A7DE80187C1D4B4100EF943766443555F5C04C31D1C74D77DC802D44E7C`.

## Son görsel ve işlevsel düzeltmeler

- Yerel Release, kilitli restore/NuGet audit all ve .NET format doğrulandı. **203 .NET**, **15 Vitest** ve **25 Playwright** testi başarılı. Playwright, 17 ekranı dokuz dil/tema birleşiminde ve Sistem tercihini tarayıcıda değiştirerek doğruladı. Bu sonucun kapsamı tarayıcı regresyonudur. Gerçek Windows tema geçişi ve 17 kurulu ekranın kabulü açık.
- Analytics referans sütunu, uzun Almanca içerik ve klavyeyle yatay kaydırma doğrulandı. Bağlantı uçları, canlı örnek aralığı, olay zamanı başlıkları, kota kullanımı ve kalan, cihaz etiketi kaydetme/iptal ve bildirim okundu durumu düzeltildi. Ölçülmeyen trafik veya kota kullanımı için sıfır değer üretilmedi. Gerçek kurulu veri eşliği ayrıca kabul edilecek.
- Reader görünümü, doğrulanmış SCM durumu ve eski oturum yönlendirmesini aynı bağlantı bölümünde gösterir. Başka bir hesap, IPC kimliği veya ACL davranışı değiştirilmedi. Yerel testte hata sonrasında yanlış hizmet başlatma önerisi gösterilmedi. InstallerReaders kapsamı **%5,68 satır / %10,00 dal**. TrafficWorker **%100 / %91,66**. Konuk Windows SAM/registry, grup üyesi readback, üç kurulum dili, ayrı yönetici profili ve yeni masaüstü oturumunda veri erişimi açık. Cobertura SHA-256 `D7EAB1789449388B3ACF697905695ED4BBB46CE63602DC0B6E4D039037597A8A`.
- Yerel fault fixture'ında SQLite yazımı 250 ms/2 sn/5 sn gecikmeye, tüketici 100 ms/500 ms gecikmeye ve mevcut taşma testine tabi tutuldu. Canlı snapshot ve ayrı kayıp muhasebesi test edildi. Kabul aracının dört protokol/aile socket vakası ve 10 × 12 loopback göndericisi başarılı. Araç sekiz ayrı Windows ETW geç TCP atfı için iki adres ailesini, PID/oluşturulma zamanını ve olay zaman sırasını doğrular. Yeni gerçek Windows koşusu ve referans yük matrisi açık.
- Vite başlangıç JS **476,41 kB** ve gzip **147,60 kB**. Geç yüklenen grafik **503,24 kB**. Büyük grafik parçası için mevcut uyarı korunur. npm üretim denetimi bulgusuz. Yerel kalite sonuçları mevcut mühürlü adayın Windows kanıtı olarak kullanılmaz.
- Son görsel kontrolde çok satırlı İngilizce/Almanca/Türkçe Analytics başlıkları için altı metrik ortak satır ölçüsüne alındı. Nadir veya eksik önceki dönem için karşılaştırma yok durumu, gerçek %0 sonucundan ayrıldı. Geçmiş grafiğinde UTC etiketi görünür, Hakkında ekranında mevcut W işareti ve yerel saklama bilgisi yer alır. 25 Playwright ve 15 Vitest yeniden geçti. Başlangıç JS **476,59 kB** / gzip **147,61 kB**, gecikmeli grafik **503,24 kB**. İlk düzeltme commit'i `eeda9b2` için CI #37 ve C#/JS/TS CodeQL #15 başarılı. [CI](https://github.com/HmzT270/WireVanta/actions/runs/47544729592) · [CodeQL](https://github.com/HmzT270/WireVanta/actions/runs/47544729553)

- Tam npm denetiminde yalnız geliştirme araçlarının kullandığı `minimatch` 11.0.9 için düşük önem dereceli bir bulgu saptandı. Geçişli paket kilidi 11.0.10'a güncellendi. Kilitli `npm ci` ve tam `npm audit` 0 bulgu verdi. ESLint, TypeScript, Prettier, Vite, 15 Vitest ve 25 Playwright yeniden başarılı. [GHSA-3924-r96c-gp9w](https://github.com/advisories/GHSA-3924-r96c-gp9w)

## Önceki mühür ve doğrulama (`9e73a01`)

- **PASS · Kaynak ve yerel kalite.** `9e73a0110163fb8107ba9ad09c2432973c86d039`, temiz `main` ve doğrulanmış `origin/main` üzerinden mühürlendi. CI #39 ve C#/JavaScript/TypeScript CodeQL #17 başarılı. Locked restore/NuGet audit all, Release build (0 uyarı/0 hata), .NET format, 203 .NET, 15 Vitest ve 25 Playwright başarılı. `npm audit` ve staged Gitleaks 0 bulgu. [CI](https://github.com/HmzT270/WireVanta/actions/runs/47581467338) · [CodeQL](https://github.com/HmzT270/WireVanta/actions/runs/47581467186)
- **Kapsam.** Raporlanan .NET assembly'lerinde üretilen protobuf ve migration scaffolding hariç satır kapsamı %85,17 (3.361/3.946). TrafficWorker %100 satır / %91,66 dal, ReadersClaim %100 / %100, InstallerReaders **%5,68 / %10,00**. Native Windows entegrasyonu ve kapsamı açıktır. Ham Cobertura SHA-256 `5F420308594B7C3507F6C3B9F2DB8A57881D6BBD84595196A0E81D8E5CE7041D`. Vitest'in ölçtüğü kaynaklar %86,66 / %78,64, köprü %100 / %91,30, telemetri %95,12 / %86,20, gözlem sorgusu %100 / %100 ve geçmiş modülü %54,28 / %25,00. Kapsam JSON SHA-256 `656002ED8906EB3FE5A2D71765494869A19E3CEA15A292189BD6CBE6E071E7BB`.
- **PASS · Yerel WebView2 smoke.** Güncel kaynakla ayrı WPF geliştirme profili ve ayrı gRPC Named Pipe üzerinden gerçek Windows adaptör oranları okundu. Rapor içeriği SHA-256 `8C4DB17EE242125F5C8A01159DE35D825DD06134E21715D4F2EFDF42C9D29BE5`. Yerel smoke, kurulu adayın üretim pipe'ı veya Windows tema kabulünden bağımsızdır.
- **PASS · Paket ve galeri bütünlüğü.** Üç dilli MSI ve Burn Release build 0 uyarı/0 hata. IPC 1.12, Release win-x64 self-contained, 26 kilit girdisi, sekiz dosya ve 158 SBOM bileşeni. Kurulum yapılmadan Burn içindeki MSI'ın bağımsız MSI ile ve MSI içindeki Desktop/Service EXE'lerinin dağıtılan EXE'lerle eşleştiği doğrulandı. Gömülü WebView2 yükü Microsoft imzalı ve `Valid`. Paket denetimi test dosyalarının ve rollback enjeksiyon eylemlerinin dağıtım dışında kaldığını doğruladı. Önceki adayın mühür, MSI ve Burn hash'leri değişmedi.
- **PASS · Önce/sonra galerisi.** 17 ekran ve üç temsili dil/tema birleşiminde her aday için 51 tarayıcı PNG'si ve önceki adaydan bir gerçek WebView2 görüntüsü. Yeni 51 PNG 1920×1080 ve 1× ölçekte. Yeni galeri derlemesinin 37 frontend dosyasının tamamı aday MSI içeriğiyle eşleşti. Frontend giriş SHA-256 `CC94EB1A979D78320D6F18509960F4BECB5F1FEA7D1335A3CEBDF43A8E42DF66`. Masaüstü kopyasındaki 103 PNG yeniden hash'lendi. Galeri manifest SHA-256 `9D9FACC3234EB37B930907CF9043987F10CB58C20CB06D791BCDA2304214B5DD`. PNG ve ham kanıt Git dışında tutulur.

Mühür SHA-256 `46B6666A32459C28357EA5AD278E027EE7627B158045CD4E48034DA5977CD881`. Yerel çıktı dizini `artifacts/candidates/1.1.0/9e73a0110163fb8107ba9ad09c2432973c86d039/package`.

| Dosya | Bayt | SHA-256 | Authenticode |
|---|---:|---|---|
| `WireVanta-1.1.0-win-x64.msi` | 163.721.216 | `726F68D1A82A03F0626EA798D90AE9B17A4AC488C4DE3CA3AA32026EDD2FE286` | NotSigned |
| `WireVanta-Setup-1.1.0-win-x64.exe` | 452.480.423 | `E9790B79770F2CA029C455F92E182CA49D85638B67A19CCD578E5736F082CA3F` | NotSigned |
| `WireVanta.Desktop.exe` | 172.544 | `DD630B35F0B0E6D7350B50C6536FF3439608F3023D1DBF75AF76812B484F837A` | NotSigned |
| `WireVanta.Service.exe` | 162.304 | `01ED6887EFBD571F371CD4CF1479A0A5BB7FA2D27E044A0AFC9A28C8672D398E` | NotSigned |

MSI içindeki Desktop DLL SHA-256 `7D4F47D13C6BB9EA6E26D6054E4A8B5C6F72BFC7A51DBE94360F82A7B9223898`, Service DLL SHA-256 `C679B91A9C17C03E560C65A8862304FFE62EC6B151AA5B61EDAF43034CF5F473`. Kurulu EXE ve DLL geri okuması yeni adayda **NOT RUN**.

### Önceki adayın bekleyen Windows kabulleri

- **BLOCKED · Kısa VM ön kontrolü.** Paketleme sonrası ana Windows'ta 11,06 GiB kullanılabilir fiziksel RAM, 31,63/69,06 GiB commit ve C: üzerinde 233,09 GiB boş alan ölçüldü. 16 GiB WireVanta-Test ve 4 GiB WireVanta-Peer kapalı kaldı. Geçerli adayda gerçek LocalService ve ETW, 10 burst/120 gönderici ve sekiz ayrı geç TCP4/TCP6 atfı, kurulu WebView2, gerçek Windows Sistem teması, Readers ve yeni etkileşimli oturum, üç dilde profil/tercih, upgrade/rollback, GPO, VPN ve firewall koşulmadı. Önceki aday kanıtı ve başarısızlıkları korunur.
- **BLOCKED / NOT RUN · Referans ortam.** Phase 15 bağımsız peer kapasitesi, tam olay/s ve yük matrisi, aynı katman ±%2 adaptör doğruluğu, 15 dk yüksek yük, resmi idle, normal yük, soak ve p95 kabulleri açık. Gerçek uyku/devam için fiziksel Windows, runtime yokken offline için temiz yetkili imaj gerekir. SmartScreen **NOT RUN**. Authenticode, WireVanta dosyalarında **NotSigned**. Üretim **BLOCKED**.

## Hibrit kabul adayının sonuçları

- **PASS · Görsel ve işlevsel düzeltme (`296fcef`).** `App.tsx`, `DashboardActivity.tsx`, `QuotaSummary.tsx` ve ortak `theme.css` ile canlı trafik, bağlantı ve ölçüm sağlığı ayrıldı. Aynı görünen adlarda ayrı PID gösterilir. `DataTable.tsx`, `TrafficPages.tsx`, `AnomalyPanel.tsx` ve `HistoryPages.tsx` sayısal başlıkları sağa hizalar ve Analiz bağdaştırıcı adını kelimenin ortasından kesmez. `history.ts` boş aralığı gerçek sıfırdan ayırır. `FirewallPages.tsx`, `NetworkPages.tsx`, `OperationsPages.tsx` ve EN/DE/TR sözlükleri olay ayrıntılarını, kural/rota/etiket/tanılama durumlarını ve bildirim eylemlerini netleştirir. Rapor kaydetme sonucu seçilen kaynak, zaman aralığı ve dosya biçimine bağlanır. Yerel renk hesaplarında yeni durum metinleri ve birincil düğme ≥4,70:1.
- **PASS · Kalite ve regresyon (`e64ae70`).** Kilitli restore ve NuGet audit all, Release build (0 uyarı/0 hata), .NET format, **205 .NET**, **15 Vitest**, **26 Playwright**, ESLint, TypeScript ve Prettier geçti. npm audit ve staged Gitleaks 0 bulgu. 17 ekran dokuz tema/dil birleşiminde açıldı. Analiz için dar alanda klavye kaydırması, UTC geçmiş aralığı, rapor kaydetme/iptal/dosya hatası ve Readers hizmet durumları kapsandı. CI #41'de Başlatılıyor metnini iki kez bulan zamanlama hatası giderildi. Aynı iki worker düzeninde 26 test geçti. [İlk CI sonucu](https://github.com/HmzT270/WireVanta/actions/runs/47639785911) · [Son CI](https://github.com/HmzT270/WireVanta/actions/runs/47640162222) · [C#/JS/TS CodeQL](https://github.com/HmzT270/WireVanta/actions/runs/47640162093)
- **Kapsam.** Belirtilen .NET kapsam sınırında %85,17 satır (3.361/3.946). TrafficWorker %100 satır / %91,66 dal. ReadersClaim %100/%100. InstallerReaders **%5,68/%10,00**. Yeni testler farklı grup sahipliğinde yazmanın atlandığını ve bağımsız Windows geri okuma hatası temsilinde üyeliğin doğrulanmadığını sınar. Gerçek SAM/registry sonucu açıktır. Cobertura SHA-256 `58C824239CFEB4A66C48A9E7011DE13F6C50617093D3D16D1A38E0E08E35C90D`. Vitest'in ölçtüğü kaynaklarda %88,97 satır / %81,73 dal. Ön yüz rapor SHA-256 `1F67318B7E0EB670DEBF07E77DAF8A8AFD0D0BA9A976A50627EBC35FC815FDEF`.
- **PASS · Yalıtılmış gerçek WebView2.** Geliştirme WPF'ye kopyalanan `index.html`, galeri derlemesinin giriş dosyasıyla eşleşti. Galerinin 37 frontend dosyası da MSI içeriğiyle birebir doğrulandı. Ayrı profil ve Named Pipe üzerinden gerçek Windows adaptör oranları okundu. Frontend giriş SHA-256 `C4DB2B90ED0748389EE907B6E330380B20A3F45D11540E860E3A1A57A6D89CE2`. Başlangıç JS 476,77 kB / gzip 147,65 kB. Geç yüklenen grafik 503,24 kB ve mevcut Vite boyut uyarısı açık.
- **PASS · Galeri.** `%USERPROFILE%\OneDrive\Masaüstü\WireVanta-v1.1.0-Final-Screenshots\Candidate-e64ae70` dizininde 17 ekran için 51 güncel 1920×1080 tarayıcı PNG'si. Türkçe Sistem, İngilizce Koyu, Almanca Açık. Ayrı Historical dizininde önceki mühürlü adayın bir kurulu WebView2 görüntüsü var. 52 PNG masaüstüne kopyalandıktan sonra yeniden doğrulandı. Galeri manifest SHA-256 `62327D70D94DED9C6FC0C50D2EB11BF69487DABDD75E5A1B7EC45D9D754F13E8`.

### Aday bütünlüğü ve kimliği

Temiz kaynak `e64ae705d15b365089e266874ac1d29d3e12528a`, IPC 1.12, Release self-contained win-x64. Mühür SHA-256 `560E288459F4D50BD0387E5DDB19AE1511772E4BFEC620B2B702EB264A2344DB`. Depo içindeki dizin `artifacts/candidates/1.1.0/e64ae705d15b365089e266874ac1d29d3e12528a/package`. Süreç sekiz aday dosyasını, 158 bileşenli SBOM'u, üç MSI dilini, gömülü MSI eşliğini, Microsoft imzalı WebView2 yükünü ve test içeriğinin paket dışında kaldığını doğruladı. Teslim edilmiş v1.0.0 MSI ve Burn hash'i ile `b6f933b` ve `9e73a01` adaylarının sekizer dosyası yeniden doğrulandı.

| Dosya | Bayt | SHA-256 | Authenticode |
|---|---:|---|---|
| `WireVanta-1.1.0-win-x64.msi` | 163.729.408 | `5905D41D3112A816B5588C77C46A88CC0C6CFDBF84C54E6D1C8822317E08AA1C` | NotSigned |
| `WireVanta-Setup-1.1.0-win-x64.exe` | 452.480.743 | `613D1530E9AC71C3F034C2A22A0E6E11ADCA19CBB465221745C36474275D5B40` | NotSigned |
| `WireVanta.Desktop.exe` | 172.544 | `4BD1047C8C6237131A40D4E8B08F79AB3785883BB4246312B41019CBD62131B7` | NotSigned |
| `WireVanta.Service.exe` | 162.304 | `4E6F1AAEC8F1B41635FA2189B8CB8887FC2A9301FE91D0041EF6E996E91F20D3` | NotSigned |

MSI içindeki Desktop DLL SHA-256 `B23D2C31B422303999FF734F1CC579C03399D0E8F73970696F61618C881DFF11`, Service DLL SHA-256 `6D75059688142C75C8FBE29CB6EC75107DBE998C4C81EB8C5789D81529F9CE4D`. Ayrı test türevi SHA-256 `D653EF75CB50709A1EEE3846DA270A15A61E2DCF360FF3E0FADB3E24E58EEED5`. Kurulu aday EXE/DLL geri okuması **NOT RUN**.

### Yükseltme öncesi Ana Windows ve VM sonuçları

- **PASS · Salt okunur ön kontrol.** Windows 11 Pro x64 build 26300, Ryzen 7 9800X3D (8 çekirdek/16 iş parçacığı), 31,06 GiB fiziksel RAM ve NVMe sistem diski. Windows S3 ve hazırda bekletmeyi listeliyor. Sorgu sırasında CBS ve Windows Update yeniden başlatma anahtarları kapalıydı. Ana Windows'ta 1.0.0 Desktop ve Service kayıtlı, hizmet `NT AUTHORITY\LocalService` ile `Running`. ProgramData ve yerel profil kökleri mevcut. Kurulu dosyalara veya hizmete müdahale edilmedi.
- **BLOCKED · Gerçek VM.** Son ön kontrolde 14,19 GiB kullanılabilir RAM, 23,70/67,06 GiB commit ve C: üzerinde 223,86 GiB boşluk ölçüldü. WireVanta-Test 16 GiB ve WireVanta-Peer 4 GiB ile kapalı. Yeni adayda kurulum, upgrade/rollback, Readers/UAC ve yeni etkileşimli oturum, ETW/peer, firewall, GPO, VPN, gerçek WebView2 ve native ekran görüntüleri koşulmadı. Kapalı VM'lerde heartbeat ve konuk oturumu doğrulaması başlamadı.
- **BLOCKED / NOT RUN · Fiziksel aday kabulü.** Ana Windows yükseltmesi yedekleme ve açık yetki bekliyor. Gerçek üretim pipe/ETW, verinin ve tercihlerin korunduğu yükseltme, kurulu ekranlar, rapor dosyasına yazma ve S3 uyku/devam bekliyor. Resmî 10/30 dakika ve 24 saat performansı, p95, 1.000 satır/1 Hz, 25 MiB/s ve ±%2 doğruluk ölçülmedi. 3.596 gerçek kuyruk olay kaybının nedeni önceki kayıtta belirsiz. Runtime eksik offline **BLOCKED**, SmartScreen **NOT RUN**. Eşikler korunur.
- **BLOCKED · Kişisel kullanım ve üretim.** Güncel adayın temel hizmet ve veri koruma kanıtı açık. Kişisel kurulum için masaüstü EXE kopyası ve resmî release aktarımı bekliyor. Önceki adayların gerçek Windows başarıları ve başarısızlıkları geçmişte korunur. [Hibrit güvenli yükseltme adımları](../phases/phase-19.md#hibrit-windows-kabulü-ve-güvenli-yükseltme)

## Son kabul konuk Windows

6 Aralık 2026. Aday `e64ae70`, mühür `560E288459F4D50BD0387E5DDB19AE1511772E4BFEC620B2B702EB264A2344DB`. Sekiz paket üyesi yeniden doğrulandı. WireVanta-Test kapalıyken yapılandırma saklandı, RAM geçici 8 GiB'a alındı, diğer alanlar ve snapshot eşleşti. Peer 4 GiB ve kapalı. Başlangıçta host 15,30 GiB kullanılabilir RAM ve 223,78 GiB disk boşluğu gösterdi. Guest Additions hazırlandı ve bekleyen Windows yeniden başlatması yoktu.

- **FAIL · İlk otomasyon koşusu.** Windows PowerShell, `Add-LocalGroupMember` için doğrudan `SecurityIdentifier` argümanını kabul etmedi. v1.0.0 kurulum ve sağlık adımları geçmişti. Ürün ve eski grup kontrollü biçimde temizlendi. İlk rapor SHA-256 `C93C3E65348D357F6A244099B4D4139128B7FBEA01FAD2F95A6AC7543C4D1FA1`. Test aracı doğrulanmış Windows hesap adını kullanarak düzeltildi, ürün ve mühür değişmedi.
- **PASS · MSI, rollback, upgrade ve repair.** Konuk medya manifesti SHA-256 `3FF7726B620FA12EAA9B367110E6F0F38A93C6B63D8928EA7F5F94753AE35409`. Gerçek 1.0.0 MSI kurulumu ve zorlanan 1603 sonrasında geri yükleme geçti. Gerçek 1.1.0 Almanca MSI yükseltmesi, yeni migration, sürüm düşürme reddi ve onarım geçti. SQLite `quick_check` ile test satırlarının kesin bayt/değer karşılaştırmasında geçmiş, kota, kullanıcı ayarları ve firewall sahiplik verileri korundu. Readers SID ve var olan üye korundu. Standart kullanıcının mevcut `Desktop.json` hash'i yükseltme öncesi ve sonrasında aynıydı. LocalService, UNRESTRICTED servis SID, sıfır TCP dinleyici, kurulu EXE hash'leri ve IPC 1.12 doğrulandı.
- **PASS · Kısa ETW ve gerçek WebView2.** TCP/UDP IPv4/IPv6 ve 10 burst turunda 120 gönderici için ETW ile Winsock baytları eşleşti. ETW ve kuyruk kaybı her vakada sıfır. Altı IPv4 ve iki IPv6 geç TCP olayı doğrulandı. Trafik kanıtı SHA-256 `3696628CF3985DC6B397C090ED30921BF45D3B52BB02CE6DB809EEDC4BD46156`. Kısa sentetik yük sonuçları resmî süreli performans veya 3.596 tarihsel olay kaybının kök nedeni için kanıt sayılmaz. Kurulu WebView2 Genel Bakış ekranı yenilenen oturumda canlı adaptör trafiği ve 100 MiB kotayı gösterdi. Uygulamalar, Bağlantılar ve Geçmiş açıldı. Konuk ekran görüntüleri yerelde tutulur. Yenilenen Genel Bakış SHA-256 `7733DBCCBBC37D8166334092B2038B804F8B65FBE2BACF81278EFCF10210CB5D`.
- **PASS · Gerçek Reader.** Üyelik öncesi NonReader ve Windows üyelik onayından sonraki eski etkileşimli token Named Pipe ACL'sinde reddedildi. Bağımsız Windows grup ve audit okuması tek doğrulanmış iki kimlikli kayıt gösterdi. Kullanıcı oturumu yeniledi, yeni etkileşimli oturumda aynı üretim bağlantısı IPC 1.12 `ready` verdi. Kanıt SHA-256 `0EEAD2F967EC16761EA3D0C4D04865E24E3FA5913FD5560CEB54B2F8664C08C7`.
- **PASS · Temiz MSI ve çevrimdışı Burn.** Varsayılan kaldırma test veritabanını korudu. Açık purge yalnız koşunun ürün verisini kaldırdı. İngilizce temiz MSI ve mevcut Runtime ile Türkçe offline Burn kuruldu. Burn'da LocalService, depolama, kurulu EXE hash'leri ve IPC 1.12 doğrulandı. Paylaşılan WebView2 sürümü ve konuk ağ durumu korundu. Kanıtlar hash ile alındı, geçici paylaşım ve konuk medya kaldırıldı. Tamamlanan rapor SHA-256 `70427038A48CD87F1261B236880745CFB5BDEF104A66719E6D059A8A6103DD27`.
- **PASS · Yedek aracı ön doğrulaması.** Sentetik açık WAL'daki commit edilmiş SQLite satırı, çevrimiçi yedek ve ayrı test geri yüklemesinde doğrulandı. Fiziksel 1.0.0 veritabanı yedeği ve yükseltme kritik konuk kabulünün kalan işlemlerine bağlıdır.

### Konuk Burn yükseltmesi ve ortam kapanışı

- **PASS · Gerçek Burn → Burn yükseltme.** Teslim edilmiş hash doğrulamalı v1.0.0 Burn ile başlatılan ayrı koşuda güncel v1.1.0 Burn kuruldu. Test verisi, mevcut Readers SID ve üyelik, LocalService/UNRESTRICTED, sıfır backend TCP dinleyicisi ve IPC 1.12 doğrulandı. Yabancı Readers grubu durumu değişiklik yapılmadan reddedildi. Maskelenmiş sonuçlar için yerel rapor SHA-256 `725CB8D292B270C1DC36E1903BAC4A24F77FD960B856E245C8FF8E5DB0A8713F`.
- **PASS · Ortamın geri yüklenmesi.** WireVanta-Test güvenli biçimde kapatıldı ve RAM 8 GiB'tan 16 GiB'a döndü. Peer 4 GiB ve kapalı kaldı. CPU, ağ, snapshot ve VDI kimlikleri başlangıçla eşleşti. Geçici paylaşım ve test medyası kaldırıldı. Ara repo kontrol noktası `67fc35c` için [CI](https://github.com/HmzT270/WireVanta/actions/runs/47645315247) ve [C#/JS/TS CodeQL](https://github.com/HmzT270/WireVanta/actions/runs/47645315250) başarılı.

## Son kabul fiziksel Windows

- **PASS · Geri yüklenebilir yedek.** WireVanta 1.0.0 çalışırken Windows SQLite backup API'siyle tutarlı kopya alındı. Bağımsız geri yükleme kopyasında bütünlük ve kayıt karşılaştırması geçti. Makine ve profil kanıtları yerelde erişim denetimli tutulur. Yedek makbuzu SHA-256 `9F27ACAC96D140303F97BCEF6816AFDCDB89BC4D6CFFE35C0C183B9C3DEDDE25`.
- **PASS · Fiziksel v1.0.0 → v1.1.0 yükseltme.** Mühürlü Burn çıkış kodu 0. Kurulu Desktop ve Service EXE/DLL dosyaları mühürlü MSI içeriğinin hash'leriyle eşleşti. Windows Service `LocalService`, SID türü `UNRESTRICTED`, backend TCP dinleyicisi 0. Mevcut kullanıcı üretim Named Pipe'ından `ready`, IPC 1.12 yanıtını aldı. [Aday dosya kimliği](#aday-bütünlüğü-ve-kimliği)
- **PASS · Gerçekte mevcut veriler.** SQLite bütünlüğü, ApplicationIdentityKey migration'ının tek kaydı ve **95.991 kapanmış geçmiş kaydının** tam karşılaştırması geçti. Sekiz profil dosyası, başlatma tercihi ve bir Readers üyeliği korundu. Ana Windows başlangıç verisinde kota, veritabanı ayarı, firewall audit, rollup ve yönetilen firewall kuralı için dolu örnek yoktu. Dolu kayıtların yükseltme karşılaştırması konuk testinde yapıldı. Yükseltme sonrası açık WAL varken alınan çevrimiçi yedek ve bağımsız kopya aynı SHA-256 değerini verdi (`A085FA28798D100A71C8B19CC8FA6D185699C12DAE44790FB548BE90A2992947`), bütünlük sorguları geçti.
- **PASS · Kurulu WebView2 ekran kapsamı.** Üretim verisiyle 17 rotanın gerçek WPF/WebView2 PNG'leri alındı. Türkçe/Koyu, istemci alanı 1278×1408, 96 DPI. Tüm PNG boyutları ve hash'leri yeniden okundu. Galeri ve manifest eşitlenmeyen `%LOCALAPPDATA%\WireVanta-v1.1.0-Installed-Screenshots` dizininde erişim denetimli tutulur. Masaüstünde yalnız yerel HTML galeri kısayolu bulunur. Manifest SHA-256 `E1121C03F163DC84CA3C1F3D3650BADF72584BEB52371512CF7B67FB0D925970`. Kurulu uygulamanın dil/tema matrisi, Sistem temasının Windows ile değişimi, diğer DPI değerleri ve gerçek rapor dosyası yazımı açık.
- **FAIL · Fiziksel trafik ölçümü.** Üretim IPC'si yanıt verdi ve ETW aboneliği kayıtlıydı. Uygulama atfı `degraded`, ETW kaybı 0 ve birikimli kuyruk kaybı **2.293 olay**. Kuyruk tepe derinliği **15.360** ile trafik kabul sınırına eşit. Yaşam döngüsü ve kapanış kaynaklı kuyruk düşümü 0. Üretim tanılaması trafik giriş eşiğinde reddi doğruluyor. En yüksek ölçülen kabul edilmiş olay gecikmesi 32 ms. Birikimli sayaçlar kaybın zamanını, hangi olay akışının yığılmayı başlattığını veya tüketici gecikmesinin nedenini vermiyor. Geçmiş v1.0.0'daki 3.596 olay ile aynı kök neden doğrulanamadı. Yerel tanılama SHA-256 `17F93C51B9528F42F864E229A8D1E895B0D4F5F420E089CC6222C2200875F14C`.
- **PASS · Kısa salt okunur IPC gözlemi.** 60 saniye, 10 saniye aralık ve 7 geçerli örnekte adaptör durumu `ready`, atıf `degraded`, ETW kaybı 0 ve kuyruk kaybı 2.293 olarak kaldı. Gözlem yeni kayıp göstermedi. Süreli performans kabulü ve kayıp vakasının nedenini yeniden üretme açık. Yerel gözlem SHA-256 `1D7A7CB8F893FE354D0F839997E8171FCCE1DD2523F925C99FF1C12394F6CD3E`.
- **BLOCKED · Kişisel kurulum paketi ve üretim aktarımı.** Ana Windows kurulu v1.1.0 ve yedek yerinde. Ölçüm hatası nedeniyle kişisel masaüstü Burn kopyası ve performans kabulü başlatılmadı. Yetkili kısa konuk doğruluğu korunur. Fiziksel 10 dk idle, 30 dk normal yük, 24 saat soak, p95 ve referans peer matrisi **NOT RUN**. Gerçek S3 uyku/devam ve temiz Runtime'sız offline kurulum **BLOCKED**. SmartScreen **NOT RUN**, paketler **NotSigned**. [Üretim kabul matrisi](../../release/production-acceptance.md)

## Otomasyon kesintisi ve fiziksel trafik kaybının incelenmesi

6 Aralık 2026. Aday `e64ae70`, IPC 1.12. Tarihsel fiziksel **FAIL** korunur. İlk inceleme kullanım sınırının zamanını, gözlemcinin faaliyetini ve uygulama kaybını ayrı olgular olarak ele alır.

| TSİ | Doğrulanabilen olay | Kaynak |
|---|---|---|
| 14:36–14:42 | Kısa trafik kabulünün konuk kanıtı bu aralıkta kayda alındı. 10 burst ve 120 gönderici Windows konuğunda test edildi. Dosya zamanları, konuk aktarımının kesin başlangıç ve bitiş zamanlarını vermiyor. | Konuk trafik kanıtı ve alındığı yerel dosyanın zamanları |
| 14:48:21–14:48:51 | Ana Windows Burn başladı ve başarılı bitti. Windows Installer uygulama aralığı 14:48:35–14:48:50. | Burn ve `MsiInstaller` 1040/1042/11707 |
| 14:48:46 | Bugünkü fiziksel ölçümlerle aynı WireVanta Service işlem nesli başladı. | Windows süreç oluşturulma zamanı ve SCM geri okuması |
| 14:50:42 | İlk kayıtlı standart kullanıcı sağlık okuması `ready`, IPC 1.12. | Yerel üretim Named Pipe makbuzu |
| 14:52:45–18:38:23 | Aynı oturumdaki son ve sonraki çalışma kaydı arasında yaklaşık 3 saat 46 dakika boşluk. Kullanıcı kullanım limiti olduğunu bildirdi. Erişilebilir kayıtlar, limitin kesin tetiklenme anını ve aralıktaki komut ömrünü göstermiyor. | Yerel oturum olay metaverisi ve kullanıcı bildirimi |
| 18:38:31–18:38:51 | İlk kayıtlı fiziksel telemetri gözlemi. İlk örnek `degraded`, ETW kaybı 0, kuyruk kaybı 2.293. | 20 saniyelik üretim pipe gözlemi |

Hizmetin aynı işlem nesli kesintinin iki tarafında doğrulandı. Arada hizmetin aktif trafik ölçümünü kesintisiz sürdürüp sürdürmediğini gösteren örnek yok. Yarım kalmış bir trafik üreticisi veya paralel test işçisinin o aralıkta çalıştığını gösteren kayıt bulunamadı. Ana Windows'ta ilk belgelenen trafik işlemi 18:38'deki salt okunur örnekleyici. Güncel ön kontrolde WireVanta adı taşıyan zamanlanmış görev ve ayrı fiziksel test işçisi sayısı 0, gerçek WireVanta ETW oturumu sayısı 1 ve WireVanta test oturumu sayısı 0. Task Scheduler işlem geçmişi kapalı, Security işlem geçmişi mevcut kullanıcıya erişilebilir değil. İncelenen aralıkta yeniden başlatma, uyku, kaynak tükenmesi veya WireVanta ETW yönetim hatası olayı bulunamadı. Kaydedilmeyen anlık kaynak baskısı açık.

Güncel ön kontrol kurulu dört EXE/DLL hash'ini, LocalService hesabını, sıfır backend TCP dinleyicisini ve `ready` IPC 1.12'yi doğruladı. Hizmet private working set 80.785.408 bayt ve Windows iş parçacığı sayısı 19, host kullanılabilir RAM 15.125 MiB, commit 29.700.055.040 / 72.000.851.968 bayt, C: boşluğu 213,46 GiB. Süreç iş parçacığı sayısı .NET ThreadPool iş kuyruğu veya açlık kanıtı sağlamıyor. Aynı adayın okunan süreç nesli ve yüksek su seviyesi, 2.293 olayın trafik girişinde düşürüldüğünü gösteren önceki tanılamayla tutarlı. Bu düşüşün otomasyon kesintisiyle zaman veya neden bağı doğrulanamadı.

Fiziksel gözlem tek dosya kilidi, benzersiz koşu kimliği ve bağımsız PowerShell süreciyle yürütüldü. Her 10 saniyede UTC ve monotonik zaman, SCM süreç nesli, standart kullanıcı pipe tanılaması ve kaynak örneği kalıcı olarak yazıldı. Kesintisiz gözlem doğrulaması başlangıç ve bitiş kaydı, beklenen örnek sayısı ve 15 saniye boşluk sınırını kullanır. Örnekleme aracı 7 saniyede yalnız kendi başlattığı probe'u sonlandırabilir. Ham kanıt ve araç kopyaları Git dışında tutulur. Geçerli bitiş kaydı olmayan bir dizin tamamlanan koşu sayılmaz.

### Temiz fiziksel tanılama sonuçları

6 Aralık 2026, 19:19–19:44 TSİ. Aday, kullanıcı oturumu ve 14:48:46'da başlayan hizmet nesli aynı kaldı. Tek masaüstü süreci iki pencerede de açıktı. Eşik üstü örnekleme boşluğu 0. Düşük yük ve olağan kullanım pencerelerinin ortak sınır örneği iki satırda yer alır. Kümülatif ETW ve kuyruk kaybı sırasıyla 0 ve 2.293 olarak kaldı.

| Gözlem | Durum | ETW/kuyruk yeni kayıp | Kuyruk örneklenen derinlik ilk → son / tepe | Hizmet ort. CPU / tepe private working set |
|---|---|---|---|---|
| 10 dk düşük yük, 61 örnek | PASS · Tanılama | 0 / 0 | 72 → 0 / 72 | %0,2686 / 82.190.336 bayt |
| 15 dk olağan kullanım, 91 örnek | PASS · Tanılama | 0 / 0 | 0 → 0 / 11 | %0,2594 / 78.925.824 bayt |
| Kısa TCP4 loopback, dört gönderici | PASS · Socket ve kayıp tanılaması | 0 / 0 | 0 → 0 / ara derinlik örneklenmedi | %0,2151 / iki uç örneğinde en yüksek 73.973.760 bayt |
| Hizmet başlangıcı ve ilk trafik | BLOCKED | — | — | Yeni nesli ölçmek için kontrollü yeniden başlatma onayı bekleniyor |
| Desktop kapalı karşılaştırması | BLOCKED | — | — | Kurulu uygulamayı normal biçimde kapatıp yeniden açma onayı bekleniyor |

Düşük yük ve olağan kullanım pencerelerinde ETW'nin bildirdiği toplam ortalama trafik sırasıyla 0,0102 ve 0,0099 MiB/s idi. Bu fiziksel ortamın o anki yüküdür. Kuyruk kümülatif tepe derinliği 15.360 olarak kaldı. İki pencere genelinde en büyük örnek aralığı UTC ve monotonik saatte 10.022 ms idi. Host en az 14.032 MiB kullanılabilir RAM ve 213,45 GiB boş disk gösterdi. Commit tepe değeri 31.093.551.104 / 72.000.851.968 bayt. Hizmetin iş parçacığı sayısı 17–22 arasında kaldı. 151 örnek içeren yerel koşu kanıtı SHA-256 `A10084C24C22DF62280F7D95D0B30B7A444B2730F50A15A4339A9D40333FB9B6`.

19:44:35–19:44:39 TSİ arasında yalnız IPv4 loopback üzerinden dört süreçten toplam 1.048.576 bayt gönderildi. Bağımsız socket alıcısı dört aktarımı da tam saydı. ETW toplamları aynı anda var olan diğer Windows trafiğini de içerir. Fikstür için bağımsız socket sayımı ve kayıp deltasının ötesinde süreç başına kesin bayt atfı değerlendirilmedi. Yerel burst kanıtı SHA-256 `32EF12D6CC631DB0712C5F33F70D961418D8C0750631B05E16726D955334F141`. Son okumada IPC 1.12 `ready`, backend TCP dinleyicisi 0, gerçek WireVanta ETW oturumu bir ve kalan test süreci 0.

**Karar.** Mevcut düşük gözlem yükü ve sınırlı burst kaybı yeniden üretmedi. Tarihsel 2.293 olayın tetikleyicisi doğrulanamadı. Kurulu adayın `degraded` durumu birikimli kayıpla birlikte kaldı. Ürün değişikliğini gerekçelendiren doğrulanmış neden yok. Mevcut aday ve kurulu dosyalar korunur. Kişisel kabul **BLOCKED** ve üretim kabulü **BLOCKED**. Bu tanılama, resmî performans sürelerinin, referans trafik matrisinin, fiziksel uyku/devamın, Runtime'sız offline kurulumun veya SmartScreen gözleminin yerine geçmez.

## Yeni fiziksel hizmet nesli ve kişisel kabul

6 Aralık 2026. Kaynak ve paket `e64ae70`. `32c46af` eski hizmet nesli kanıtını korur. Kullanıcı yalnız normal Desktop kapanış/açılışı ve tek, kontrollü WireVanta Service yeniden başlatmasına izin verdi.

- **PASS · Yeniden başlatma öncesi kanıt.** Eski nesil PID 36940, başlangıç 14:48:46 TSİ. Üretim IPC 1.12 `ready`, ETW aboneliği aktif. Atıf `degraded`, ETW kaybı 0, kuyruk kaybı 2.293. Kuyruk derinliği 0, kümülatif tepe 15.360. Salt okunur eski nesil ETW makbuzu SHA-256 `86BC0214B353035114D6AC11E3FAEAC7C25E44852F166BD04820D95588BDEA76`.
- **PASS · Geri yükleme kaynakları ve Desktop geçişi.** Korunan yedek makbuzunun SHA-256 değeri, ana yedek ve bağımsız geri yükleme kopyasının dosya hash'leri, iki kopyanın ve canlı SQLite'ın `integrity_check` sonucu doğrulandı. Desktop normal pencere kapama isteğinden sonra yaklaşık 100 ms içinde kapandı. Kapalıyken 20 saniyelik üç örnekte aynı hizmet nesli güncel adaptör ölçümleri yayımladı, yeni ETW ve kuyruk kaybı 0. Desktop açıldığında kurulu pencere ve standart kullanıcı üretim IPC 1.12 `ready` doğrulandı. Kapalı pencere kanıtı SHA-256 `18AC251D421DF5D4E6FE7AE7552BB5552F234991177D5CBFEC9D56155CF3036E`.
- **FAIL · İlk yardımcı girişimi.** Windows PowerShell, `ServiceController` türünü yükleyemedi. Korunan günlükte durdurma isteği yok, eski PID ve başlangıç zamanı değişmedi. Yerel yardımcı ilgili Windows .NET assembly'sini açıkça yükleyecek biçimde düzeltildi. Ürün ve mühür değişmedi.
- **PASS · Tek kontrollü SCM yeniden başlatması ve SQLite kalıcılığı.** SCM 20:04:55 TSİ'de `Stopped` bildirdi. Eski süreç kapandı. Yeni süreç PID 55092, başlangıç 20:04:55, yine LocalService ve UNRESTRICTED. Üretim Named Pipe IPC 1.12 `ready`, backend TCP dinleyicisi 0, tek WireVanta ETW oturumu ve 7023/7031/7034 hata kaydı 0. Canlı SQLite önce ve sonra `integrity_check` geçti. Aynı kapanış sınırındaki 103.664 geçmiş kaydının ve kotayı, ayarları, audit ile rollup'ları kapsayan tabloların satır parmak izleri eşleşti. Restart makbuzu SHA-256 `D064C26F8A30D2DE4B4CB17DB79174F789CF9298EA16E3242DE9D74F2A0922A9`.
- **PASS · İlk ETW gözlemi.** Yeni oturum `starting` ve abone, ilk örnekte kabul edilen olay 0, ETW/kuyruk kaybı 0, kuyruk derinlik/tepe 0. İlk kabul edilmiş 25 olay 20:05:01'de örneklendi. İlk yaklaşık 15 saniyede 328 olay ve en fazla 62 kuyruk yüksekliği ölçüldü. Atıf `ready` durumuna ilk kez 20:08:31 örneğinde ulaştı. Kurulu Desktop bağlantı etiketini gösterdi ve Reader erişim istemi çıkmadı. Desktop ve altı WebView2 sürecinin toplam anlık özel çalışma kümesi 281.350.144 bayt ölçüldü.

### Yeni nesil fiziksel ölçüm

20:05–20:30 TSİ. Aynı PID 55092 için 151 benzersiz örnek var. Düşük yük ve olağan kullanım pencereleri sınırda bir örnek paylaşır. Her iki pencerede ETW ve kuyruk kayıp sayaçları 0 → 0. Kuyruk derinliği başlangıçta ve bitişte 0. Ölçülen en uzun örnek aralığı monotonik saatte 10.017 ms, UTC'de 10.018 ms. Eşik üstü boşluk 0.

| Fiziksel tanılama | Süre / örnek | Kuyruk anlık örnek tepe / kayıtlı tepe | Hizmet ort. CPU / tepe özel çalışma kümesi | ETW ort. trafik |
|---|---|---|---|---|
| Düşük yük | 600,001 sn / 61 | 0 / 128 | %0,3040 / 96.235.520 bayt | 0,0071 MiB/s |
| Olağan kullanım | 900,006 sn / 91 | 36 / 3.086 | %0,2706 / 86.982.656 bayt | 0,0604 MiB/s |

Olağan kullanım boyunca atıf `ready` olarak kaldı. Host en az 12.948 MiB kullanılabilir RAM ve 213,42 GiB disk boşluğu gösterdi. En yüksek commit 32.701.722.624 / 72.000.851.968 bayt. Yerel 151 örnekli gözlem SHA-256 `06D1F1B4D6611ECA7012C534B7D6AC8209ED58C8DA112D1B3807B98313F66FB5`. Bu iki düşük hacimli pencere kısa fiziksel tanılamadır. Resmî süreli performans kabulleri ayrı izlenir.

20:30:15–20:31:46 TSİ. Pasif gözlem tamamlandıktan sonra PID 55092 üzerinde yalnız IPv4/IPv6 loopback açıldı. Fixture'ın gönderen PID'leri ve alıcı PID'si üretim Named Pipe'dan okunan gerçek süreç atfıyla ayrı karşılaştırıldı.

| Kısa fiziksel vaka | Bağımsız socket / ETW gönderilen / ETW alınan | Sonuç |
|---|---|---|
| TCP IPv4 | 262.144 / 262.144 / 262.144 bayt | PASS |
| UDP IPv4 | 32.768 / 32.768 / 32.768 bayt | PASS |
| TCP IPv6 | 262.144 / 262.144 / 262.144 bayt | PASS |
| UDP IPv6 | 32.768 / 32.768 / 32.768 bayt | PASS |
| 10 burst, 120 gerçek gönderen süreç | 17.694.720 / 17.694.720 / 17.694.720 bayt | PASS · 120/120 gönderici birebir eşleşti |
| Fiziksel TCP IPv4/IPv6 süreç kapanışı sonrası geç teslim | 0 / 8 doğrulanmış olay | BLOCKED · Gerekli gerçek olay sırası oluşmadı |

14 temel ve burst vakanın tamamında sapma %0, beklenmeyen süreç adı satırı 0, ETW ve kuyruk kaybı 0, atıf `ready`. Kuyruk derinliği önce ve sonra 0, kümülatif tepe 3.086. Kaynak örneklerinin ortalama hizmet CPU'su %0,3275, en yüksek özel çalışma kümesi 87.441.408 bayt. Kısa fixture genel çıkış kodu 1, çünkü ayrıca çalıştırdığı geç TCP kanıtı 0/8 kaldı. Daha önce aynı adayla gerçek Windows konuğunda doğrulanan altı IPv4 ve iki IPv6 geç TCP vakası kendi tarihsel sonuçlarıyla korunur. Fiziksel geç TCP kabulü açık. Trafik kanıtı SHA-256 `0974332A6C51FEDA82D397DA53B2CD4B3CBF415F36BE87C808985C3E14ABC131`, kaynak kanıtı `9537458E8BD54D7CDAF27E992DD658E803F1F242E3DE05DF9FBF4449065745B3`.

**Kişisel kullanım READY.** Aynı mühür ve gerçek kurulu Windows üzerinde verinin yeniden başlatma boyunca korunması, LocalService ve IPC sağlığı, gerçek Desktop/Reader bağlantısı, kayıpsız yeni nesil gözlemi ve birebir TCP/UDP/burst süreç atfı doğrulandı. Önceki 2.293 kuyruk kaybı **FAIL** olarak geçmişte kalır ve tetikleyicisi belirsizdir. Masaüstündeki `WireVanta-v1.1.0` dizinine 452.480.743 baytlık `WireVanta-Setup-1.1.0-win-x64.exe` ve 639 baytlık `SHA256SUMS.txt` aynı mühürlü kaynaklardan kopyalandı. Hedef hash'leri sırasıyla `613D1530E9AC71C3F034C2A22A0E6E11ADCA19CBB465221745C36474275D5B40` ve `8E8FDAD3BC2A32183C3A4CE0EA2005AFA7AE9450CED8131522D0CE18C7F7E14E`. Hedef Burn `NotSigned`. Kurulu aday test sonrasında çalışıyor.

**Üretim kabulü BLOCKED.** Fiziksel geç TCP, referans peer/yük ve süreli performans kabulleri, gerçek uyku/devam, Runtime bulunmayan temiz Windows'ta offline kurulum ve SmartScreen gözlemi açık. Diğer açık Windows kapsamı için üretim kabul matrisi geçerli. [Güncel matris](../../release/production-acceptance.md)

## Başlat menüsü simgesi ve resmî süreli kabul

6 Aralık 2026. Ana Windows'ta yalnız mevcut `e64ae70` kurulu. Ortak `WireVanta.lnk` tek kayıt, kullanıcı Başlat klasöründe ikinci bir WireVanta kısayolu bulunmadı. `MsiGetShortcutTarget` başarılı, `MsiGetComponentPath` `LOCAL` ve doğru kurulu masaüstü EXE'sini verdi. Kısayolun `IconLocation` değeri `,0`. Teslim edilmiş v1.0.0 ve `e64ae70` MSI'larında aynı tanıtımlı `StartWireVanta` satırının `Icon_` ve `IconIndex` alanları boş. MSI `ARPPRODUCTICON` ayrı var, kurulu Desktop EXE ve Burn EXE'de birer PE simge grubu var. Mevcut ICO'da 16, 24, 32, 48, 64 ve 256 piksel kare varyantlar bulunuyor. WPF pencere ve sistem tepsisi simgelerini kendi kaynaklarından yükler. Eksik kısayol simgesi kaynak düzeyinde doğrulandı. Windows önbelleği yalnız başına bulguyu açıklamıyor. [Windows Installer Icon tablosu](https://learn.microsoft.com/en-us/windows/win32/msi/icon-table)

**Düzeltme.** Başlat kısayolu, indeks 0 ile mevcut Desktop EXE'nin `WireVantaStart.exe` adlı MSI simge satırını kullanır. Tanıtımlı kısayol, hedef, bileşen ve ürün kimliği korunur. Böylece Windows Installer simgeyi tanıtım sırasında önbelleğe alabilir. Uygulama logoları ve pencere, tepsi, Burn ve Yüklü Uygulamalar kaynakları aynı. Ön MSI derlemesinde EN, DE ve TR geçti, her dilde aynı Start kaydı ve 172.544 bayt PE kaynağı gözlendi. Yeni MSI regresyonu, önceki mühürlü paketi beklenen eksik simge hatasıyla reddetti. Temiz kurulum ve yükseltmenin Windows kabuk görüntüleri ayrı kabul ister.

**Mühürlü düzeltme adayı.** `27309dbfacc9f60ff403e5be18ae699f63cc620e`, IPC 1.12, Release win-x64 self-contained. Paket konumu `artifacts/candidates/1.1.0/27309dbfacc9f60ff403e5be18ae699f63cc620e/package`. Mühür SHA-256 `F19526FCD1914582FA525690C230CBB4262EC6C7BFA38D37EC80566A15EC9A5B`. Sekiz dosyanın boyutları ve hash'leri tekrar doğrulandı. MSI içindeki `Icon/WireVantaStart.exe` akışı ile kurulan Desktop EXE yükü `0BCD0DC4068583747E9C22C35E43D021CF13FF988869F560DA9BC4754F4A4186` SHA-256 değerinde eşleşti. Burn içindeki MSI ile bağımsız MSI aynı baytları taşıyor. EN/DE/TR dönüştürmeleri, SBOM, paket içeriği ve Microsoft imzalı WebView2 yükü doğrulandı. [Kaynak CI](https://github.com/HmzT270/WireVanta/actions/runs/47682640956) · [Kaynak CodeQL](https://github.com/HmzT270/WireVanta/actions/runs/47682640950)

| Dosya | Bayt | SHA-256 | Authenticode |
|---|---:|---|---|
| `WireVanta-1.1.0-win-x64.msi` | 163.905.536 | `B5C3009C8B26EFAF1CA6895D808B48EDBC1623659F1DDDBC8B1EEEC18D467E37` | NotSigned |
| `WireVanta-Setup-1.1.0-win-x64.exe` | 452.545.417 | `1931EA207F933F72CC5A609E44750435CE0B7DD50BD4CF7C420D404517E29EAB` | NotSigned |
| `SHA256SUMS.txt` | 639 | `BAADB673DF2BB1C1053FF054191AFB1674A0C6BB408CD1C5540859E6A9255530` | — |

**Gerçek Windows görüntüsü.** Düzeltme öncesi kurulu `e64ae70`, Windows Uygulamalar kabuk görünümünde beyaz dosya simgesi gösterdi. JPEG, erişimi sınırlandırılmış `%LOCALAPPDATA%/WireVanta-Phase19-StartIcon-Evidence/before-windows-applications.jpg` altında yerel tutulur. SHA-256 `F7D504B39075D80D58F7C909EAA83686C04BAA56473EE732E0A705C652550CE4`. Yeni aday için temiz kurulum ve v1.0.0 yükseltmesi, Başlat/arama/son eklenenler, görev çubuğu ve sabitlenmiş öğe, pencere, tepsi ve Yüklü Uygulamalar görsel sonuçları **BLOCKED**. Yeni Desktop ve Burn PE kaynaklarının 16, 24, 32, 48, 64 ve 256 piksel simge kareleri mevcut ICO ile bayt düzeyinde eşleşti. Kurulum sonrasının ekran görüntüsü açık.

**Referans ön kontrolü.** Ana Windows 11 Pro x64 build 26300, 16 mantıksal CPU, 31,06 GiB görünür fiziksel RAM ve SSD. Host 14.697 MiB kullanılabilir RAM, 28,85/67,06 GiB commit ve 212,31 GiB boş disk gösterdi. WireVanta-Test 16 GiB/4 vCPU, WireVanta-Peer 4 GiB/2 vCPU, ikisi de kapalı. Bu bellek değerinde yalnız referans VM'nin ataması dahi kullanılabilir RAM'i aşıyor. Peer yalnız VM'lerin iç ağına bağlı. Fiziksel host için mevcut yetki altında erişilebilir bir bağımsız eş doğrulanamadı. Önceki 36,776 saniyelik heartbeat kesintisi ve 58/60 çevrim kaydı korunur. Eski VM yürütücüsü normal yükte loopback ve özel Desktop fixture yolunu kullanır. Bazı referans modları başarı halinde kendiliğinden soak başlatır. Güncel koşu için bu modlar seçilmedi.

Son ön kontrolde 14.187 MiB kullanılabilir RAM, yaklaşık 29,53/67,06 GiB commit ve 207,45 GiB boş disk vardı. Her iki VM kapalı, ayarları 16/4 GiB. Monotonik/UTC boşlukları, sabit örnekleme dilimi, süreç ağacı ve IPC alt süreç durumları için 13 sentetik regresyon **PASS**. Bu denetim Windows referans koşusunu başlatmadı. Ölçüm süreci olmadığı için Codex kesintisinin güncel kabul örneklerine etkisi ölçülemedi. Ana Windows SCM mevcut hizmeti `Running` gösterdi ve kişisel Burn ile manifest `e64ae70` hash'lerini korudu. Yeni aday ana Windows'a kurulmadı.

**BLOCKED · Resmî 10 dk idle ve 30 dk normal.** Son aday kurulumu ve kesintisiz referans ortamı açık. İkinci test ilk testin PASS sonucuna ve bağımsız eşe bağlı. CPU/RAM/p95, doğruluk ve kayıp için yeni resmî veri yok. **NOT RUN · 24 saat soak.** Ayrı kullanıcı talimatı bekler.

## Başlat simgesi adayının Windows kabulü

6–7 Aralık 2026 TSİ. `27309dbfacc9f60ff403e5be18ae699f63cc620e`, IPC 1.12. Windows 11 Pro x64 build 26300, WireVanta-Test, 4 vCPU ve geçici 8 GiB RAM. WireVanta-Peer kapalı kaldı. Konuk mühürlü MSI'ı ve v1.0.0 referans MSI'ını kurulumdan önce yeniden hash'ledi. Çalışma kısa Windows işlevsel kabulüdür.

- **PASS · Temiz EN MSI.** `87b54340da144973959798036fe9b098` koşusu 6 Aralık 23.55 TSİ'de Windows Installer kodu 0 ile kuruldu. LocalService ve `UNRESTRICTED` servis SID'si, SQLite, gRPC Named Pipe 1.12 sağlık yanıtı, kurulu EXE kimliği ve sıfır backend TCP dinleyicisi geri okundu. Ortak Başlat kısayolunun MSI hedefi ve bileşeni doğruydu. Önbellekteki `WireVantaStart.exe` SHA-256 `0BCD0DC4068583747E9C22C35E43D021CF13FF988869F560DA9BC4754F4A4186`, kurulu Desktop EXE ile eşleşti.
- **FAIL · İlk yükseltme denemesinin doğrulayıcısı.** Gerçek v1.0.0 kuruldu. Doğrulayıcı, `PRAGMA busy_timeout` geri dönüşünü veri satırına kattığı için yükseltme başlamadan durdu. Yalnız bu ek üstveri satırı ayrıştırıldı. SQLite satır değerleri ve üyelik kıyasları aynen korundu. Test kurulumu temizlendi ve ilk kanıt saklandı.
- **PASS · Gerçek v1.0.0 → v1.1.0 DE MSI.** `cb72ae402cf24e43a348be862af70a15` koşusunda, v1.0.0 MSI SHA-256 `C9D89F4B0E8EB37BE36A78DCC001F12D86027A87F6EB39C6BB6677A761A583C0` ve yeni mühürlü MSI ile 7 Aralık 00.03 TSİ'de Windows Installer kodu 0. Eski ürün kaydı kaldırıldı. SQLite bütünlüğü, tam ölçüm geçmişi ve tercih fixture satırları, aynı Readers grup SID'si ve iki mevcut üye korundu. LocalService, `UNRESTRICTED`, kurulu EXE hash'leri, IPC 1.12, sıfır TCP dinleyicisi ve önbellekteki Başlat simgesi doğrulandı.
- **PASS · Gerçek kabuk görüntüleri.** Temiz kurulumda Başlat/En Son Eklenenler, pencere ve çalışır görev çubuğu düğmesi, yükseltmede Başlat/En Son Eklenenler, Windows Arama'daki uygulama sonucu, pencere, görev çubuğu ve gizli simgeler alanındaki tepsi simgesi altın W gösterdi. Yükseltme Başlat, Arama ve tepsi PNG SHA-256 değerleri sırasıyla `25CE3697CA30177E4548EC93B504819436B75AF0F9CF0D9483931F4A7B030810`, `5AA1D2D9F7D03CAB6AA2D3AE3A7FEF35263C0ED95455A59AA14F83710913175B` ve `F33FEB29E87C21A9CD66C6E96B42957C0A131F84350B586ABA57A6CB283B60E0`. Ham PNG ve konuk günlükleri Git dışında tutuldu.
- **PASS · Temel trafik.** Mevcut Readers üyeliği olan konuk yönetici hesabı üretim Named Pipe'ı üzerinden gerçek LocalService ETW örneklerini okudu. Dört TCP/UDP IPv4/IPv6 loopback vakasında socket ve ETW alım toplamı aynı 589.824 bayt, gönderenler eşleşti, sekiz ölçüm çerçevesinde ETW ve kuyruk kaybı 0. Araç `RESULT=0` verdi. Kanıt SHA-256 `D67D3FE756B545BFF02A90BBBD63786CD7FF1DCBFBEC68034C6B2635B9FC5DBC`. Bu sonuç kısa, yerel trafik doğrulamasıdır.
- **BLOCKED · Standart kullanıcının yeni Windows oturumu.** Mevcut oturum ve GuestControl standart bağlantısı `0x80070005` ile reddedildi. Kurulu WebView2, Windows üyeliği doğrulanmış hesabın oturumu kapatıp yeniden açması gerektiğini gösterdi. Bu çalışma yeni etkileşimli Windows oturumunda Reader erişimi veya veri okuması kanıtı üretmedi.
- **PASS · Test kurulumunun temizliği ve VM ayarlarının geri okunması.** Son kurulum Windows Installer kodu 0 ile kaldırıldı ve özgün boş Readers grubu geri getirildi. Ürün hizmetinin yokluğu bağımsız sorguyla doğrulandı. İki geçici paylaşım kaldırıldı. Konuk normal kapatıldı, Test 16 GiB ve Peer 4 GiB olarak kapalı. CPU, NIC ve takılı VDI kimlikleri ile mevcut snapshot listesi başlangıçla eşleşti. Son konuk sonuç belgesinin SHA-256 değeri `A3C2440C32283F53D0FFFF3226F4BB20682F0E8FC4F6A4162773037EE7DA4B1C`. Koşu kanıt dizinleri saklandı.

### Resmî 600 ve 1.800 saniye koşularının ortamı

**BLOCKED · 600 sn idle.** Hostta 13.651 MiB kullanılabilir fiziksel RAM, 29,75/67,06 GiB commit ve C: üzerinde 207,44 GiB boş disk ölçüldü. Kapatılabilecek aktif bir WireVanta derleme işçisi veya test izleyicisi görülmedi. Referans Test VM tek başına 16 GiB atama ve host için ek çalışma alanı gerektiriyor. Fiziksel Windows belleği kriteri karşılıyor, üzerinde `e64ae70` kurulu ve `27309db` kurulumu için ayrı onay gerekiyor. Uygun fiziksel ortamda aynı mühürlü kurulum ve çalışan Desktop ile 600 sn boyunca bağımsız örnekleyici çalışmalı. Hedef örnekleme 10 sn, izin verilen en büyük boşluk 15 sn. Bu adayda resmî CPU, servis ve WebView2 belleği, Dashboard p95, IPC, ETW, kuyruk ve atıf verisi oluşmadı.

**BLOCKED · 1.800 sn normal.** Önce 600 sn idle PASS gerekli. Peer yalnız VM iç ağına bağlı. Fiziksel host ile Peer arasında onaylı ve erişilebilir bağımsız yol doğrulanamadı. İki VM'nin 20 GiB konuk ataması tek başına kullanılabilir fiziksel RAM'i aşıyor. Önceki koordinatörün mevcut `--reference-load` modu loopback kullanıyor. Bazı koordinatör modları kendiliğinden soak başlatıyor. Bunlar çalıştırılmadı. Bağımsız izole eşe erişim sağlandığında, gerçek socket baytları ve süreç başına ETW'yi karşılaştıran, tek işçili, disk üzerinde kalıcı zaman damgalı kanıt yazan ve 1.800 saniyede biten yürütücü kullanılmalı. **NOT RUN · 24 saat soak.**

### Ana Windows için veri korumalı geçiş hazırlığı

Ana Windows `e64ae70` ile kişisel **READY**. `27309db` ve `e64ae70` aynı MSI ProductCode ve 1.1.0 ProductVersion'a, aynı 1.1.0.1 dosya sürümlerine ve farklı PackageCode'a sahip. Yukarıdaki v1.0.0 yükseltmesi ayrı bir Windows Installer yoludur. Mevcut kişisel kurulum için önce yalıtılmış VM'de `e64ae70` Burn → `27309db` aynı sürüm geçişi ve geri dönüşü denenmeli. MSI önbelleği, kısayol simgesi ve kurulu dosya hash'leri ayrıca geri okunmalı. [Windows Installer küçük güncelleştirme davranışı](https://learn.microsoft.com/en-us/windows/win32/msi/applying-small-updates-by-reinstalling-the-product) · [REINSTALLMODE](https://learn.microsoft.com/en-us/windows/win32/msi/reinstallmode)

Ana makinede ayrı kurulum ve kesinti onayından sonra canlı SQLite yedeği bütünlük ve bağımsız geri yükleme ile doğrulanmalı. Mevcut paket/manifest, ayarlar, Readers ve sahipliği doğrulanmış kuralların referansı saklanmalı. VM'de doğrulanmış geçiş Windows Installer üzerinden uygulanmalı. Kurulu hash, LocalService ve servis SID'si, Reader IPC, veri ve kullanıcı tercihleri, Başlat önbelleği ve sıfır TCP dinleyicisi doğrulandıktan sonra teslim değerlendirilir. Uyuşmazlıkta yedekten geri dönüş uygulanır. Bu çalışmada ana Windows'ta kurulum, hizmet veya uygulama kesintisi yapılmadı. Tarihsel 2.293 kuyruk kaybı **FAIL** ve üretim kabulü **BLOCKED** kalır.

### Aynı sürüm Burn geçişi ve kontrollü geri dönüş

7 Aralık 2026 TSİ. `e64ae70` ve `27309db` mühürlü Burn/MSI baytları ile konuk Windows Installer durumu ayrı karşılaştırıldı. Test VM kısa kontrol için 8 GiB ile açıldı. İki paketin ProductCode, ProductVersion ve dört kurulu dosya sürümü ortak, PackageCode ve Burn kayıt kimliği farklı. Küçük güncelleştirmede eşit sürümdeki dosyaları yeniden yüklemek için `e`, güncel MSI'ı önbelleğe almak için `v`, kısayol ve simgeleri yeniden oluşturmak için `s` kullanılır. [Windows Installer küçük güncelleştirme](https://learn.microsoft.com/en-us/windows/win32/msi/applying-small-updates-by-reinstalling-the-product) · [REINSTALLMODE](https://learn.microsoft.com/en-us/windows/win32/msi/reinstallmode)

- **FAIL · Tek adımlı Burn geçişi.** `27309db` Burn kod 0 döndürdü ve yeni Burn kaydını oluşturdu. Burn planı kurulu MSI için `Present/execute: None` seçti. Windows Installer önbellek PackageCode'u, dört kurulu EXE/DLL hash'i ve `,0` Başlat simgesi `e64ae70` olarak kaldı. SQLite, Readers, firewall fixture, LocalService ve IPC kontrolü geçti. Kurulu Burn önbelleğindeki dosya, tam dağıtım EXE'sinin yerine ayrılmış Burn motorudur. Her iki motor WiX ile mühürlü EXE'den çıkarıldı ve konuk hash'leriyle eşleşti.
- **FAIL · Yeniden adlandırılmış MSI kaynağı.** `REINSTALL=ALL REINSTALLMODE=vemus` ile ilk denemede Windows Installer kod 1603 döndürdü. SecureRepair, `new.msi` dosyasıyla açılan kaynak dizininde ürünün özgün `WireVanta-1.1.0-win-x64.msi` adını aradı ve 1316 kaydetti. Güvenlik ayarları korunarak deneme durduruldu. Varsayılan konuk kaldırması kod 0 ile tamamlandı, test SQLite dosyası ve ham kanıt saklandı. Bu başarısız işlem ana Windows için geçerli bir kurulum yolu değildir.
- **PASS · İki adımlı aynı sürüm geçişi.** Tekrar koşusu `154be6b9ff434350bedc5d43e73ba461`. Yeni Burn önce yeni kayıt kimliğini ve kendi doğruladığı özgün adlı MSI yükünü önbelleğe aldı. Önbellekteki özgün adlı MSI'ın SHA-256 değeri mühürlü MSI ile eşleştirildi. Bu kaynaktan `REINSTALL=ALL REINSTALLMODE=vemus` kod 0 verdi. Dört EXE/DLL hash'i, yeni PackageCode, ayrılmış yeni Burn motoru, Başlat `WireVantaStart.exe` önbelleği, SQLite `integrity_check`, geçmiş ve tercih satırları, Readers SID ve iki mevcut üyelik, bağımsız Windows Firewall fixture kaydı, LocalService ve `UNRESTRICTED` SID, IPC 1.12 ve sıfır TCP dinleyicisi doğrulandı.
- **PASS · Ayrı geri dönüş.** Eski Burn tek başına yine MSI dosyalarını değiştirmedi. Eski Burn kaydı ve özgün adlı eski MSI yükü doğrulanınca aynı `vemus` işlemi kod 0 ile tamamlandı. Eski dört EXE/DLL hash'i, eski PackageCode ve Burn kaydı, önceki kısayol simgesi durumu `,0`, aynı SQLite satırları, Readers ve firewall fixture kaydı ve IPC 1.12 geri okundu. Geri dönüş, yeni MSI'ın gerçekten kurulduğu nesilden başlatıldı.
- **PASS · Konuk kapanışı.** Test ürünü varsayılan veri korumalı yolla kaldırıldı. Geçici firewall kuralı ve konuk paylaşımları kaldırıldı, özgün Readers grubu geri getirildi. Test 16 GiB ve Peer 4 GiB ile kapalı. Disk, snapshot, CPU ve ağ kimlikleri eşleşti. Son konuk koşusu SHA-256 `3404AC299FA3EFB12D647BAFE5E6F12216F5B0AA8D471C2DF6454F7426C133AD`.
- **PASS · Fiziksel salt okunur ön kontrol.** Kurulu `e64ae70` dört EXE/DLL hash'i eşleşti. LocalService, servis SID'si, sıfır backend TCP dinleyicisi, Readers sahipliği ve bir mevcut üye doğrulandı. Yerel Desktop tercih dosyası okundu. Canlı SQLite ve önceki v1.1.0 yedeği ile bağımsız geri yükleme dosyası `integrity_check` geçti. İlk standart okuma denemesi veri dizini ACL'si tarafından reddedildi. Yükseltilmiş salt okunur denetim geçti.
- **PASS · Onaylı fiziksel kurulum ve veri koruma.** Kullanıcı ana Windows üzerinde `27309db` kurulumu ve kısa WireVanta hizmet kesintisini ayrıca onayladı. 7 Aralık 00.40–00.41 TSİ. Güncel çevrimiçi SQLite yedeği ve ayrı geri yükleme dosyası `integrity_check` geçti. Burn ve özgün önbellek MSI'ının `vemus` adımı kod 0 verdi. Dört kurulu EXE/DLL hash'i, MSI PackageCode, Burn kaydı, yeni Başlat kısayolu simge kaynağı, canlı SQLite bütünlüğü ve sabit aralıktaki geçmiş parmak izleri, kota ve ayar kayıtları, Desktop tercih dosyası, Readers ve firewall sahiplik verisi, LocalService ve `UNRESTRICTED` servis SID'si, IPC 1.12 ve sıfır TCP dinleyicisi doğrulandı. Mühürlü paketler üzerinde işlem yapılmadı.

### Fiziksel 600 saniye idle ve Dashboard p95

**PASS · Resmî idle.** `3457c2509296442abc18d19b1f386abc`, kurulu `27309db` üzerinde 7 Aralık 14.01.59–14.11.59 TSİ. Codex oturumundan bağımsız tek işçiyle 600,011 saniyede 61 örnek alındı. Servis ortalama CPU %0,2044, özel çalışma kümesi tepesi 85.581.824 bayt, Windows süreç ağacı üzerinden Desktop/WebView2 tepesi 305.938.432 bayt. Sınırlar sırasıyla %1, 150.000.000 ve 350.000.000 bayt. En uzun monotonik/UTC örnek aralığı 10.016/10.015 ms, 15 sn üstü boşluk 0. Üretim IPC telemetrisi ve atıf her örnekte `ready`, ETW ve kuyruk kaybı artışı 0, örneklerdeki kuyruk tepe derinliği 0. Arka plan Windows trafiğinde 24 gönderilen ve 120 alınan bayt `Unknown` olarak ölçüldü. Ham gözlem SHA-256 `4F1196C51AC8DC52C75DD8F7040725CA5B428A3ECFB5D49E950D93F27EF78C15`.

**PASS · Kurulu Dashboard p95.** Kullanıcının kurulu Türkçe WPF/WebView2 penceresinde iki ısınma ve 20 sıcak gezinme. Gezinmeden sonra görünür gerçek hız grafiği, `Bağlı` hizmet durumu ve DWM çerçeve eşitlemesi doğrulandı. p95 86,922 ms ve en yüksek 93,958 ms. Eşik 1.500 ms. Kanıt SHA-256 `ECB8B609CF8E4D0CFD834B07F4958DACADC9FB521FD89720CFEBD11D48152954`.

İlk örnekleyici başlatması yürütücü yolu nedeniyle başlamadı. İkinci başlatıcıda modül yolu eksikti. Sonraki deneme WMI süreç sayacı zaman aşımıyla ilk örnekte durdu. Başarılı koşu, zaman penceresinden önce süreç sağlayıcısını kontrol etti ve servis ile WebView2 ölçümünde aynı süreç sayaç örneğini kullandı. Başarısız kayıtlar saklandı. Dashboard aracındaki Windows PowerShell değişken adı ve Türkçe dosya kodlama hataları ölçüm başlamadan ortaya çıktı. Düzeltilmiş araç tam 20 örnek üretti.

### Fiziksel Windows için bağımsız trafik eşi

Mevcut `WireVanta-Peer` konuk iç ağındadır. VirtualBox internal networking hosta bir ağ ucu sunmaz. Phase 19 için uygulanabilir aday, mevcut iç ağ bağdaştırıcısını koruyup yalnız Peer'e ayrı bir host-only bağlantı eklemektir. Bu yol ayrı bir sanal ağ ve host arayüzü gerektirir. Köprü, NAT, varsayılan ağ geçidi, yönlendirme ve ICS kullanılmamalı. IPv4 ve IPv6 uçları özel test ağına atanmalı, konuk test dinleyicileri yalnız bu arayüze bağlanmalı ve güvenlik duvarı izni yalnız karşı uç adresleri ve test portlarıyla sınırlandırılmalı. Bu değişiklikler uygulanmadı. [Oracle VirtualBox host-only ağ belgeleri](https://download.virtualbox.org/virtualbox/7.2.10/UserManual.pdf#page=155)

Onaylı ayrı fiziksel eş de kullanılabilir. Her iki durumda referans fiziksel Windows'tan dört TCP/UDP IPv4/IPv6 vakasının iki yönlü çalıştığı, trafiğin ayrı makine/konuk ağ ucuna ulaştığı ve seçilen yolların döngüsel yerel trafik olmadığı kısa doğrulamayla gösterilmeli. Ardından bağımsız socket baytları ile süreç başına ETW ve aynı ölçüm katmanındaki adaptör sayaçları karşılaştırılmalı. 1.800 sn koşusu geçerli idle sonucuna bağlıdır ve çalıştırıcı 24 saatlik soak başlatmamalıdır.

**BLOCKED · Resmî 1.800 sn normal.** Idle PASS sonrasında kullanıcı mevcut host-only arayüzünde sınırlı çift yığın testini onayladı. Host-only arayüzünde IPv4 vardı, kullanılabilir link-local dışı IPv6 ve varsayılan rota yoktu. Peer 4 GiB ile açıldı ve yeni NIC yalnız test için bağlandı. Peer klonunun Windows bilgisayar adı WireVanta-Test çıktığı için ilk işçi güvenlik ön koşulunda durdu. VirtualBox ve konuk donanım UUID'leri karşılaştırılarak Peer bağımsız doğrulandı ve işçinin kimlik kontrolü bu eşleşmeye alındı. Yeniden istenen konuk Windows UAC ve ana Windows IPv6 adresi için UAC iptal edildi. Geçici host IPv6 adresi, konuk firewall kuralları veya test dinleyicileri oluşturulmadı. Gönderim ve 1.800 sn süre başlatılmadı. Test paylaşımı kaldırıldı ve ikinci NIC'in kablosu ayrıldı. Kullanıcının konuk oturumu açık kaldı. Kalıcı ikinci NIC ayarı Peer'in normal kapanışından sonra özgün durumuna döndürülebilir. Özgün iç ağ bağlantısı aktif. Soak **NOT RUN**.

7 Aralık 2026 devam ön kontrolünde Peer oturumu doğrulandı. Yeniden UAC isteği başlatıldıktan sonra konukta Component Based Servicing `RebootPending` saptandı. Windows Update `RebootRequired` işareti yoktu. Test işçisi başlamadan geçici paylaşım kaldırıldı ve ikinci NIC tekrar ayrıldı. Konuk hazırlığına ve UAC isteğine bekleyen yeniden başlatma ön koşulu eklendi. Peer yeniden başlatma onayı bekliyor. Ana Windows'a geçici IPv6 adresi eklenmedi. Normal yük, soak veya konuk trafik dinleyicisi başlamadı.

### Fiziksel 1.800 saniye normal yükün başlatılması

7 Aralık 2026 TSİ. Açık kullanıcı onayıyla yalnız WireVanta-Peer normal ACPI kapanışından sonra açıldı. Özgün iç ağ, RAM, CPU, disk ve snapshot zinciri korundu. CBS ve Windows Update yeniden başlatma işaretleri temizdi. GuestControl kısa komutu geçici olarak zaman aşımına uğrayınca hash doğrulamalı salt okunur VM başlatıcısı kullanıldı. Geçici çift yığın konuk adresleri ve sadece iki test ucu ile ilgili portu kapsayan inbound firewall kuralları yetkili konukta uygulandı. Ana Windows'ta geçici IPv6 adresi mevcut host-only arayüzüne ActiveStore ile eklendi. NAT veya köprü açılmadı.

İlk bağımsız ön kontrolde dört TCP/UDP IPv4/IPv6 aktarımının host ETW ve socket sonucu başarılıydı. Peer'in iki ham dinleyici çıktısında her ailede TCP 262.144 ve UDP 32.768 bayt iki yönde doğrulandı. Peer sarmalayıcısı genel çevrim sonucunu FAIL kaydetti ve tek bir kurtarma adresi bıraktı. Resmî koşu durdurulmuş ön kontrolün sonucuyla başlatılmadı. Adres, yalnız doğrulanmış fixture arayüzünden kaldırıldı ve ayrı test çıktıları saklandı. Düzeltilmiş işçi gerçek dinleyici çıkış kodunu ayrı dosyada okuyarak ham socket sayaçlarıyla doğruladı. Yeni kısa ön kontrolde her yönde 589.824 bayt, dört protokol ve iki uç PASS.

**FAIL · Resmî 1.800 sn koşusu.** `012f5060cbbb4c7a8efd54a8ab00dfb1`, 15.22.52–15.36.37 TSİ. İlk 27 çevrim dört protokolle her yönde 589.824 bayt doğruladı. 28. çevrimde Peer IPv4 ve IPv6 için toplam 589.824 baytı iki yönde yeniden doğruladı. Host aracının IPv4 TCP penceresinde ETW 0 bayt çıktı. Sonraki IPv4 UDP penceresinde beklenen 32.768 bayt yerine TCP ve UDP toplamı olan 294.912 bayt her iki yönde görüldü. IPv6 TCP/UDP eşleşti. Çevrim sonucu 1, resmî trafik işçisi 824,437 saniye sonunda durdu. Bağımsız Peer makbuzu bir ön kontrol ve 28 tamamlanmış socket çevrimi içerir. Tüm 1.800 saniye tamamlanmadan koşu FAIL kaldı.

Host kabul aracı iki IPv4 protokolünü aynı PID üzerinden çalıştırıyor ve her protokol için ayrı sabit telemetri penceresi kullanıyor. Gözlenen eksik ve fazla değerlerin ikisi de 262.144 bayt, birleşik IPv4 toplamları eşleşiyor. Bulgular pencere sınırında ölçümün diğer protokole yazıldığını destekliyor. TCP olayının ETW teslimi ile IPC toplama zamanlamasının etkisi bu koşuda ayrıştırılamadı. Ürün kaynakları ve kabul eşikleri değiştirilmedi. Sonraki ön doğrulamada protokol başına ayrı gönderen süreç nesli ile socket bitişi, ETW örnek zamanı ve IPC çerçevesi birlikte kaydedilmeli. [Kabul aracının protokol döngüsü](../../../tools/diagnostics/system-acceptance/RemainingEvidence.cs)

Trafik penceresindeki 83 örnekte servis ortalama CPU %0,2299, servis özel çalışma kümesi tepesi 78.475.264 bayt, Desktop/WebView2 tepesi 310.120.448 bayt. En uzun UTC ve monotonik örnek aralığı 10.012 ms. ETW ve kuyruk kaybı artışı sıfır, tüm kaynak örneklerinde atıf `ready`. Trafik arızası sonrasında yalnız koşuya ait kaynak işçisi 88'inci örnekten sonra durduruldu. Adayın kurulu Dashboard p95 ve önceki fiziksel idle PASS sonuçları korunur.

**PASS · Aynı arayüzde bağımsız adaptör karşılaştırması ve SQLite.** Koşu içindeki 282 saniyelik aralıkta Windows ve üretim IPC host-only adaptör alım/gönderim sayaçları her iki uç ölçümünde birebir eşleşti. Farklar 5.016.535 alınan ve 5.112.192 gönderilen bayt, sapma %0. İki IPC çerçevesinde kalıcılık kaybı sıfır. Aynı servis sürecinde salt okunur SQLite `integrity_check` geçti, DB+WAL 22.155.264 bayt ve 1 GiB sınırı içinde. Geniş Phase 15 adaptör ve hız matrisi ayrı açık kalır.

**PASS · Ortam geri dönüşü.** Konuk firewall kuralları ve geçici IP'lerin yokluğu geri okundu. Testin sonlandırılmasından sonra iki sona ermemiş fixture dinleyicisi normal Peer kapanışıyla kapandı. İki geçici paylaşım kaldırıldı. Peer 4 GiB ile kapalı, özgün NIC, CPU, VDI ve snapshot kimlikleri aynı. Ana Windows host-only IPv6 test adresi kaldırıldı. Soak **NOT RUN**.

Yerel SHA-256 referansları. Trafik `E5EEFD09974973A28A6D6E673346F7ADB088CBAE0EE017437A146AFE282E3FB3`, kaynak `221FB5CF526DF1DDCD2A8BA7ADFF3B6C8093062DE3A89FA80FA1519C9965168D`, Peer `05DB2DCD63E6AD5DCF52EC89530273AD7F203C0789C67506814D18D81E001243`, başarısız IPv4/IPv6 çevrimi `75DCC907A88E6AF0F926DEBA9A86636F8C73516BA79B5CB2DDC8B50F66B9F655`. SQLite makbuzu `EB331F2BE221ED96B7DF3893F22062F7285D639914C52CBC9AAFF48314814F06`. Ham kişisel Windows ve konuk verileri Git dışında kaldı.

### IPv4 TCP ölçüm penceresi incelemesi

`012f5060cbbb4c7a8efd54a8ab00dfb1` koşusunun host çevrimleri, kaynak gözlemleri, başarısız istemci çıktısı ve Peer makbuzu rapordaki dört SHA-256 referansıyla yeniden doğrulandı. Çevrim indeksi 27, başlangıç 810.010 ms ve bitiş 824.429 ms. Peer TCP için her yönde 262.144, UDP için 32.768 bayt doğruladı. Host TCP kontrolü 0/0, ardından UDP kontrolü 294.912/294.912 yazdı. IPv6 iki protokolde eşleşti. ETW ve kuyruk kaybı sıfırdı. Eski **FAIL** kaydı korunur.

Eski araç TCP ve UDP'yi aynı PID ile çalıştırıp o PID'nin bayt toplamını her transferden sonra ayrı 3,5 saniyelik aralıkta okudu. IPC 1.12 uygulama satırında PID ve yön başına bayt taşır. Satırda ağ protokolü veya her kabul edilen olayın kimliği yoktur. Bu nedenle 262.144 baytın sonraki kontrol aralığında belirmesi pencere kaymasıyla uyumludur. Tarihsel çıktı socket bitişini, ETW olay oluşturma ve teslim zamanlarını veya ilgili IPC çerçevelerini tek tek saklamadığı için kaymanın hangi aşamada oluştuğu belirlenemedi. Ürünün TCP olayını UDP olarak işlediğine dair kanıt oluşmadı. Doğrulanan kusur kabul aracının yöntemindedir.

Yeni araç her protokol ve adres ailesi için bir gönderen süreç nesli kullanır. Süreçler doğrulama bitene kadar PID'lerini korur. Ortak IPC okuması aynı zaman damgasındaki çerçeveyi bir kez sayar. Yön başına mevcut %10 eşik ve sıfır ETW/kuyruk kaybı şartı korunur. Önceki 3,5 saniyelik aralığın ardından bir adet 1 saniyelik üretim yayın çevrimi gözlenir. Bu sınırdan sonraki pozitif baytlar, eksik/çift sayım, süreç uyuşmazlığı, hizmet nesli değişimi ve en az bir yayın çevrimi kadar IPC okuma boşluğu başarısızlıktır. Kabul kaydına socket başlangıç/bitiş UTC zamanı, PID/oluşturulma zamanı, IPC yayın ve okuma zamanları, yerel sıra numarası ve varsa ETW kurtarma kaydı yazılır. Tüm kabul edilen olaylar için ETW teslim/işleme zamanları üretim IPC'sinde bulunmaz.

**PASS · Yerel regresyon.** Kilitli restore, Release derleme 0 uyarı/0 hata ve .NET format doğrulandı. 17 deterministik denetim, yerel çift yığın socket aktarımı, dört loopback protokol/aile vakası ve 10 × 12 loopback burst göndereni geçti. Bu denemeler üretim ETW'si veya bağımsız Peer kabulü sayılmaz. Salt okunur fiziksel denetimde Reader altında doğrudan servis süreç tutamacı erişim hatası verdi. Windows CIM aynı canlı servis PID'si ve oluşturulma zamanını döndürdü. Kabul aracı hizmet neslini bu kanaldan ölçüm öncesi ve sonrası doğrular.

Önceki denemenin ağ temizliği başlangıçta salt okunur doğrulandı. WireVanta-Peer kapalıydı, ikinci NIC ve geçici paylaşım yoktu ve host-only IPv6 test adresi bulunmadı. Test VM kapalı ve bellek yapılandırmaları 16/4 GiB idi. Yeni fiziksel ön doğrulama ve resmî tekrar için aynı izole ağ ve gerçek Windows UAC gerekir. Bu yerel kontrol noktasında fiziksel ön doğrulama ve resmî tekrar **NOT RUN**, önceki resmî sonuç **FAIL**, soak **NOT RUN / DEFERRED**. Fiziksel 600 sn idle ve Dashboard p95 PASS korunur. Kurulu `27309db` ve mühürlü paketler değişmedi. Üretim **BLOCKED**.

### Ayrı süreçli fiziksel ön kontrol ve 1.800 saniyelik tekrar

**PASS · Fiziksel ön kontrol.** `46f8354378c045d69e24a6c00b65df90`, 7 Aralık 2026, 16.11.52–16.12.09 TSİ, kurulu `27309db` ve WireVanta-Peer. Dört ayrı gönderen neslinin TCP/UDP IPv4/IPv6 socket ve ETW sayaçları her yönde 589.824 baytta birebir eşleşti. Peer iki aileyi çıkış kodu 0 ve ham socket baytlarıyla doğruladı. ETW ve kuyruk kaybı sıfır. Socket bitişinden ilk PID'nin bulunduğu IPC snapshot'ına 1.352–2.013 ms, ilk okumaya 1.384–2.144 ms. Bu süreler ETW olay teslim gecikmesini tek başına ölçmez. Host makbuzu SHA-256 `25DB75F8A8B748DF49ECB12B95A74C67AA096C3DBEC685176BBE4E2FBC8CA572`.

**FAIL · Resmî 1.800 sn tekrar.** `f465a2ba342e47bbb345092370f5dd02`, 16.12.55–16.19.42 TSİ. Host 13 tam çevrimi geçti, 14. çevrimde 406,990 saniyede durdu. Peer ön kontrol dâhil 15 çift yığın socket çevrimini doğruladı. Başarısız çevrimin dört gönderen PID'sinde her iki yönde ETW–socket farkı %0 ve hizmet nesli sabitti. İlk kayıtlı snapshot, bu çevrimdeki ilk TCP socket başlangıcından 978 ms önce 490 kümülatif kuyruk kaybı taşıyordu. ETW kaybı ve lifecycle kaybı 0. Bu çevrimde daha önceki TCP→UDP pencere kayması tekrarlanmadı. Kabul aracı üretim telemetrisi **degraded** olduğu ve gerçek kayıp bildirdiği için koşuyu doğru biçimde reddetti.

Kayıp ilk kez 380. ve 390. saniye örnekleri arasında göründü. Kuyruk tepe derinliği 8.720'den tam 15.360'a ulaştı. `ApplicationAttribution` toplam kapasitesi 16.384 ve 1.024 lifecycle rezerviyle trafik kabul sınırı 15.360. Aynı 10 saniyede kabul edilen ve işlenen olay sayısı 78.983 arttı, sonraki örnekte kuyruk derinliği tekrar sıfırdı. Bu kanıt, üretim trafik kuyruğunun kabul sınırına ulaştığını gösterir. Ani olay girişinin mi yoksa ETW tüketicisinin kısa süreli gecikmesinin mi baskın olduğu doğrulanmadı. Kuyruk ölçümleri olayların hangi süreç ya da ağ arayüzünden geldiğini göstermediği için kaybın kaynağı bir uygulamaya bağlanmadı. Konuk VirtualBox günlüğünde bir heartbeat kesintisi yalnız VM açılışı sırasında gözlendi, resmî pencere içinde yeni kesinti kaydedilmedi.

41 süre içi kaynak örneğinde ortalama servis CPU %0,2390, servis özel çalışma kümesi tepesi 78.139.392 bayt, Desktop/WebView2 tepesi 316.817.408 bayt. En uzun UTC ve monotonik örnek aralığı 10.013 ms, 15 saniye üstü boşluk 0. Bu değerler 1.800 saniyelik tamamlanmış ölçüm sayılmaz. Ayrı kaynak işçisi trafik başarısızlığından sonra kimliği doğrulanarak durduruldu. 475,999 saniyelik adaptör örnek aralığı, koşu sonrası temizlik öncesindeki örneği de içerir. Aynı host-only arayüzünde Windows ve üretim IPC alım/gönderim farkları sırasıyla 7.522.141 ve 7.667.921 baytta birebir eşleşti. İki uçta kalıcılık kaybı 0. Aynı hizmet neslinde canlı SQLite `integrity_check` geçti ve DB+WAL 22.245.376 bayttı.

**PASS · Ağ ve VM geri dönüşü.** Konuk adresleri, dar firewall kuralları ve geçici paylaşım kaldırıldı. Peer normal kapatıldı ve ikinci NIC kaldırıldı. Bellek 4 GiB, özgün iç ağ, CPU, VDI ve snapshot listesi başlangıçla eşleşti. Fiziksel host-only IPv6 test adresinin yokluğu geri okundu. Servis, Desktop ve mühürlü paketler değiştirilmedi. Eski 824,437 sn **FAIL**, resmî idle ve Dashboard **PASS**, soak **NOT RUN / DEFERRED**. `e64ae70` kişisel **READY** tarihsel kararı korunur. Kurulu `27309db` için yeni kişisel **READY** kararı verilmedi. Üretim **BLOCKED**.

Yerel SHA-256 referansları. Çevrimler `324EC113FDDE67CC0CE3194E74C9BFFEB7E9E6F77C2C0175783ACBA5188B6556`, başarısız çevrim `B1595718D7F2601E0DD457657FE374E306ECBA935FA8FF7741428F8EFB3FED50`, kaynak `C457D1879AE99781B538416467F7972B36BEF818C7EB39BEAD1D35CFFCDA39F6`, Peer `DDB4864141B036F1E5FE2B264B0C9FE6041C15857BDA2E7A423504DBF5D5246A`, SQLite `5E2CD1F7004B7A8E0BFE5310DBBA5629303D3C0A53C6E8CA6702F57F0C84D473`. Adaptör başlangıç ve bitiş `E2C596C09B9150FA9D5A3F22D168F4DF32437366BD67B1FEA4630A4CD5694CDA` ve `9DCD982A5072CC42AABF5CDB6745E38112CA1BBF369EDE272B15D5B2253ED3E5`. Ham kayıtlar Git dışında. Araç commit'i `e22992e`, yerel Gitleaks ve GitHub backend/frontend CI ile C#/JavaScript/TypeScript CodeQL **PASS**. [CI](https://github.com/HmzT270/WireVanta/actions/runs/47827545965) · [CodeQL](https://github.com/HmzT270/WireVanta/actions/runs/47827546191)

Sonraki teknik doğrulama, ayrı test neslinde kısa kontrollü yükle ETW callback giriş hızı, tüketici çevrim aralığı ve başvuru sınırındaki kuyruk derinliğini aynı monotonik eksende ölçmelidir. Baseline, küçük paket burst ve kontrollü tüketici gecikmesi ayrı çalışılmalı. Fiziksel kurulu hizmeti yeniden başlatmak, aday değiştirmek veya kişisel trafiğe müdahale etmek için bu koşunun geçici ağ yetkisi kullanılmadı.

### 490 olaylık kuyruk kaybının neden analizi

İkinci resmî koşu `f465a2ba342e47bbb345092370f5dd02` için kaynak gözlemi ve başarısız çevrim önceki SHA-256 değerleriyle yeniden doğrulandı. 380–390. saniyelerde 78.983 olay kabul edildi ve işlendi. 490 ret eklendi. Pencere ortalaması yaklaşık 7.947 kuyruk başvurusu/sn. Başta ve sonda ölçülen kuyruk derinliği sıfırdı, fakat kümülatif tepe 8.720'den 15.360'a çıktı. ETW ve lifecycle kaybı sıfır kaldı. İlk kayıplı IPC snapshot'ı 390. saniye civarında, sonraki IPv4 TCP socket başlangıcından 978 ms önceydi. Retlerin kesin zaman damgaları bulunmuyor.

`ApplicationAttribution` kuyruk beklemesini kabul edilen kaydın monotonik zamanıyla dequeue arasındaki süre olarak ölçer. Kümülatif üst sınır 380., 390. ve 400. saniye kayıtlarının tamamında **32 ms**. 15.360 tepesinde kuyrukta bulunan ve sonra işlenen yaklaşık 15 bin kayıt bu süre içinde kabul edilmiş olmalı. Tek üretici ve tüketici sayaç güncellemelerinin sınırdaki küçük farkı dışında, bu gözlem kuyruk girişinde onlarca milisaniyeye sıkışan bir olay kümesini gerektiriyor. 10 saniyelik ortalama bu yoğunluğu göstermiyor. 32 ms kabul edilen olayları kapsar. Reddedilen kayıtların zaman dağılımını veya tek başına tüketici duraklamasının süresini ölçmez.

**Kanıtlanan mekanizma.** Üretim ETW callback'leri 16.384 kapasiteli FIFO'ya tek üreticiden girer. Trafik sınırı 15.360 ve lifecycle rezervi 1.024. Tepe bu sınıra ulaştığında trafik girişi reddedildi ve servis `degraded` yayınladı. Kayıp fixture PID'lerine veya bir ağ bağdaştırıcısına bağlanamadı. ETW teslimindeki kümelenme, ağdaki gerçek paket patlaması ve kabul anındaki tüketici gecikmesinin ayrı katkıları açıktır.

**Tüketici ve SQLite.** Native ETW okuması ayrı uzun süreli görevde. Atıf tüketicisi ThreadPool görevinde, 512 olaylık turlarla çalışır. Boş kuyrukta yeni olay sonrası 2 ms biriktirme ya da bekleyen kanıt varsa 20 ms yeniden deneme gecikmesi var. Atıf turu süreç kimliği çözümlemesi ve yayın kilidi içeriyor. TrafficWorker bir saniyelik snapshot döngüsünde ayrı çalışır. SQLite batch yazısı dört batch kapasiteli ayrı writer kanalında. Canlı atıf tüketicisi SQLite işlemini beklemiyor. Eldeki CPU %0,2727–%0,3040 ve sabit 22 süreç thread'i, ThreadPool kuyruğunu, kısa zamanlama aralığını, GC'yi, kilit beklemesini, callback süresini veya SQLite işlem süresini ölçmez. SQLite bütünlüğü ve kayıpsız kalıcılık göstergesi korunur. Bu bulgular SQLite ya da ThreadPool'u taşmanın tetikleyicisi olarak belirlemeye yetmez.

**PASS · Yerel deterministik kuyruk deneyi.** Aynı 15.850 sentetik 64 B olay gerçek kuyruk ve 512 olaylık tüketim işleviyle sınandı. A'da 10 adet 1 ms dilimin tepesi 1.585 ve kayıp 0. B'de toplam iki dilime sıkışınca tepe 13.802 ve kayıp 0. Tek dilime sıkışınca tepe 15.360 ve ret 490, ilk ret 0. ms. Dilim sayaç okumaları kapatıldığında aynı sonuç çıktı. C'de A ile aynı giriş korunup tüketici 10 ms bekletilince tepe 15.360, ret 490 ve ilk ret 9. ms. Tüm koşullarda kabul edilen olaylar işlendi. Sentetik ret yönü ve baytları doğru sayıldı, lifecycle ve ETW kaybı sıfır kaldı. Bu kontrol deterministik ölçümün sonucu değiştirmediğini gösterir. Native callback, Windows zamanlaması ve gerçek tanılama maliyeti bu testin kapsamı dışındadır.

**Sonraki kısa gerçek deney.** Yalnız izole test neslinde tek üreticiyle A/B/C uygulanacak. Ortak monotonik saatle 1 ms bölmeli, sabit boyutlu ve süre sınırlı toplama kullanılacak. Callback giriş/kabul/ret adetleri ve ilk ret, dequeue sayısı ve tepe derinliği, callback ve tüketici turu süreleri, en uzun tur aralığı, ThreadPool bekleme ve GC işaretleri, SQLite batch başlangıcı/bitişi ayrı ölçülecek. Olay ayrıntısı, kişi verisi veya ağ uç noktası tutulmayacak. Aynı kısa yükte ölçüm açık ve kapalı A/B karşılaştırmasıyla tanılamanın kayıp, tepe ve kaynak etkisi denetlenecek. Ürün kaynakları, FIFO, kapasite, IPC ve paketler korunuyor. Gerçek ortam ölçümü bu çalışmada **NOT RUN**.

**Yerel doğrulama.** Hedefli atıf, trafik işçisi ve SQLite testlerinde 79 PASS. Son sürümde kilitli çözüm restore, biçim doğrulaması ve Release çözüm testleri geçti. Toplam 210 PASS, 0 FAIL ve 0 SKIPPED.

**Kabul kapısı.** `27309db` için resmî 600 saniye idle ve Dashboard p95 PASS kaydı korunur. Eski 3.596, 2.293 ve yeni 490 olayın ortak tetikleyicisi doğrulanmadı. Körlemesine düzeltme veya yeni aday yok. Kısa gerçek deney tetikleyiciyi ayırır ve gerekliyse regresyonlarla doğrulanmış düzeltme ayrı mühürlenir. Sonrasında yetkili bağımsız çift yığın Peer, kaynak/IPC/atıf ve kayıp eşikleri, adaptör sayaçları ve 1.800 saniye kesintisizlik şartlarıyla yeni resmî koşu planlanır. Bu çalışmada 30 dakika ve soak başlatılmadı. Peer kapalı, ikinci NIC ve önceki geçici host IPv6 adresi yok. Tarihsel `e64ae70` kişisel READY, kurulu `27309db` için yeni kişisel READY kararı açık, üretim **BLOCKED**.

### İzole Windows ETW A/B/C deneyi

8 Aralık 2026 TSİ. Windows 11 x64 build 26300, WireVanta-Peer VirtualBox konuğu, 4 GiB ve 2 vCPU. İç Windows adı klondan kalmış olsa da donanım UUID'si Peer ile doğrulandı. Konukta kurulu WireVanta hizmeti ve bekleyen Windows yeniden başlatması yoktu. Deney, yükseltilmiş ayrı konsol sürecinde, yeni GUID'li ETW oturumlarında, tek UDP IPv4 loopback üreticisiyle yapıldı. WireVanta-Test kapalı kaldı. Yeni Windows hizmeti, Named Pipe ya da Readers grubu oluşturulmadı. Her vaka geçici ayrı SQLite dizinini kullandı. Ağ veya firewall ayarı değiştirilmedi.

`tools/diagnostics/etw-queue-lab` üretim `ApplicationAttribution` kodunu değiştirmeden bağlar, gerçek Windows ağ sağlayıcısının fixture PID'sine ait UDP gönderim kayıtlarını bu kuyruğa verir ve en fazla 512 olaylık turlarla tüketir. Bu deneyin dar callback filtresi ve tüketici zamanlayıcısı üretim ApplicationMeter ve LocalService işçisinden farklıdır. Callback giriş/admission ölçümleri, tüketim ve retler 12.000 sabit 1 ms dilimde aynı Stopwatch saatine bağlandı. Callback'te disk yazısı, kişisel IP, bağlantı bilgisi veya paket içeriği kaydı yok. Ayrı ölçümler dört gerçek geçici SQLite batch'i, ThreadPool sonda gecikmesi ve bekleyen iş örnekleri, GC duraklama/yeniden başlama işaretleri ile süreç CPU ve tepe working set değerleridir.

**İki kısa koşuda toplam 12 vaka.** İlk `bd31e57e06bb4b8ea09d86a042363233` altı sayısal satır ve sıfır açık ETW oturumu üretti. Windows PowerShell çıkış kodu alanı boş kaldı, bu nedenle tam koşu PASS sayılmadı. Süreç tanıtıcısı açık tutularak doğrulanan `2494972bc33740409d8bd9cb1d4a17e2` altı satır, `EXIT=0` ve `ETW_SESSION_COUNT=0` döndürdü. Her 12 vakada 16.000 Winsock gönderimi, 16.000 gerçek ETW UDP gönderim callback'i ve 16.000 kuyruk kabul/dequeue doğrulandı. ETW kaybı ve kuyruk reddi 0, ilk ret yok.

İkinci koşunun A/B/C sonuçları. Tepe derinliği değerlerinde sıra tanılama kapalı/açık. Milisaniye dilimi, giriş/tüketim tepesinin ayrı gözlemlerini gösterir.

- **A · Zamana yayılmış gönderim.** 2.084/1.998 ms, kuyruk tepesi 2.197/2.211. Tanılama açıkken tepe **2.130 callback/ms ve 2.130 dequeue/ms**. Callback'in kuyruk kabul bölümünde en uzun 380,2 µs ve en uzun aktif tüketim turunda 4,430 ms. Windows alıcı iki vakada 16.000 datagram aldı.
- **B · Aynı hacimde kısa burst.** 471/218 ms, tepe 8.243/3.212. Tanılama açıkken **2.534 callback/ms ve 2.188 dequeue/ms**. Callback kabul bölümü en çok 86,0 µs, aktif tur 0,693 ms. Alıcı 6.212/14.018 datagram aldı. Gönderim ETW sayaçları bu iki vakada da 16.000'e ulaştı. Bu alıcı farkı kuyruk veya ETW kaybından ayrı kaydedilir. İlk kısa koşuda Burst alıcıları 16.000/16.000, kuyruk tepesi 5.620/4.019 idi.
- **C · Sınırlı tüketici gecikmesi.** A ile aynı 16.000 olay hacmi. İstenen 10 ms bekleme, Windows'ta 15,068/15,030 ms olarak ölçüldü. Kuyruk tepesi 2.038/2.318. Tanılama açıkken **2.318 callback/ms ve 2.048 dequeue/ms**. Callback kabul bölümü en çok 1.390,4 µs, duraklamayı içeren aktif tur 15,107 ms. Alıcı 16.000/16.000 datagram aldı.

İkinci koşuda örneklenen ThreadPool bekleme kuyruğu en çok 2 iş, en uzun sonda gecikmesi A/B/C için sırasıyla 0,118/0,016/0,019 ms. Bu sonda tüketicinin tüm ThreadPool beklemelerini ölçmez. Aktif turlar arasındaki en uzun boşluklar yaklaşık 1 saniye ve boş kuyruk aralıklarını da kapsıyor. GC işaretleri tanılama açık A ve B'de 0, C'de iki duraklama ve iki yeniden başlama. En uzun gerçek SQLite batch'i A 78,410/15,453 ms, B 53,656/16,793 ms, C 14,973/14,065 ms. A/B/C süreç CPU süreleri 1.390,6/531,3, 921,9/406,3, 750,0/468,8 ms. Süreç genelindeki birikimli tepe working set son vakada 136.589.312 bayt. Kapalı ve açık sıralı çalıştığı için CPU, zamanlama ve bellek farklarına ısınma/sıra etkisi karışır. Tanılama her iki tekrarda kabul, dequeue ve kayıp sonucunu değiştirmedi. Özellikle değişken burst tepe ve alıcı değerleri nedeniyle kesin bir gözlem maliyeti çıkarılamadı.

**Karar.** Gerçek Windows ETW callback kümelenmesi ve kontrollü tüketici duraklaması ayrı ayrı gözlendi. İzole kısa yük 15.360 sınırına ulaşmadı. 490 fiziksel kaybın hangi mekanizmayla tetiklendiğini bu deney ayıramadı. Geçmiş 3.596, 2.293 ve 490 sonuçları korunur. Üretim kodu ve paket aynı, yeni aday yok. Sonraki doğrulama gerçek LocalService tüketici yolunu izole ortamda, bağımsız çift yığın Peer ve karşı dengelenmiş tanılama sırasıyla ölçmeli. Kuyruk tepesine yakın kontrollü kısa vaka, kaynak ve adaptör eşleşmesi, sıfır ETW/kuyruk kaybı ve geçerli IPC/atıf kanıtı sağlandıktan sonra 1.800 saniye resmî koşu ayrı başlatılabilir. Bu çalışmada resmî normal yük ve 24 saat soak başlatılmadı. Kurulu `27309db` kişisel READY kararı açık, `e64ae70` tarihsel kişisel READY, üretim **BLOCKED**.

Ham çıktı SHA-256 ilk `995BA0BD27C1BD288D2D93C3FD07D7A070450F8BDD6160AD2135268BD266FAF4`, ikinci `32CFD154A4425DE7329EA47FED946306B34C9827C7DEEAB0109ED1CE50823234`. Tanılama DLL `357179BA5BBD5A8755979B0C63FBA9C970373089AC19B68A939E5BB07E4D9595`, VM medya manifesti `8B6C430449121EC03BE21CCA00DEBA47F79DDEE4FCB00BAA2293F194E13FFFE1`. Geçici paylaşım kaldırıldı ve Peer normal kapatıldı. RAM, CPU, NIC, VDI ve snapshot listesi öncesiyle eşleşti. Ana Windows'a önceki geçici IPv6 adresi yeniden eklenmedi. Kilitli tanılama derlemesi ve biçim denetimi, fiziksel Windows başlatma reddi ve 79 hedefli atıf, trafik ve SQLite regresyonu geçti.

### Gerçek LocalService yolu ve çift konuk ön kontrolü

8 Aralık 2026 TSİ. Mühürlü `27309db` MSI yeniden hash'lendi ve önceki aday kimliğiyle eşleşti. Üretim backend, installer ve IPC sözleşmesinde bu adaydan sonra değişiklik görünmüyor. Önceki A/B/C laboratuvarı gerçek Windows UDP4 gönderim olaylarını kullanıyor. Üretimle ortak parça, 16.384 FIFO, 1.024 lifecycle rezervi, 15.360 trafik sınırı ve 512 olaylık sürekli drain. Aşağıdaki farklar aynı test hacminde dahi kuyruk tüketim aralığını değiştirebilir.

- **Abonelik ve callback.** Üretim `ApplicationMeter`, Native TraceEvent okuyucusunu ayrı uzun süreli işte çalıştırır. Ağ ve süreç manifest sağlayıcılarını açar. TCP/UDP IPv4/IPv6 giriş/çıkışı, TCP bağlantı sınırları ve süreç yaşam döngüsü aynı callback yoluna gelir. Laboratuvar yalnız sabit fixture PID'sinin UDP4 gönderim callback'ini kuyruğa alır. Bu filtre üretimdeki olay karışımını ve iş miktarını azaltır.
- **Tüketim ve süreç kimliği.** Üretim `Task.Run` ile ThreadPool'da çalışır. Boş kuyrukta bekleyen kimlik kanıtına göre 20 ms yeniden deneme veya kanal uyandıktan sonra 2 ms biriktirme kullanır. Bu beklemeler sırasında yeni callback'ler kabul edilebilir ve zamanlayıcı süresi Windows planlamasıyla uzayabilir. Laboratuvar 1 ms yoklama ve C'de tek kontrollü bekleme kullanır. Tek fixture kimliğini verir. Üretim PID nesli, TCP kanıtı, gecikmiş kayıtlar ve gerekirse Windows süreç tanıtıcısı sorgusunu işler.
- **Yayın ve SQLite.** Üretim tüketicisi turdan sonra `frames` kilidi altında kimlik toplamını birleştirir. `TrafficWorker` aynı kilitten bir saniyelik snapshot alır. Adaptör, bağlantı ve süreç metadata işlerini de yürütür. Kalıcılık ayrı dört batch kapasiteli kanalda işlenir. Canlı atıf döngüsü SQLite commit'ini beklemez. Laboratuvar yayın kilidini ve konak arka plan işlerini çalıştırmaz. Dört SQLite batch'ini doğrudan fixture gönderim döngüsünden bekler. Bu nedenle laboratuvarın SQLite süreleri üretim hattındaki nedenselliği göstermez.
- **Hizmet kimliği ve izolasyon.** `ServiceHost`, SCM altında üretim pipe adını, `%ProgramData%\WireVanta` veri kökünü ve sahipliği denetlenen Readers SID'sini kullanır. `ServiceArguments` hizmet komut satırı seçeneklerini reddeder. Konsol modunda farklı veri kökü mümkündür, fakat `TrafficWorker` native ETW'yi yalnız Windows hizmet modunda başlatır. Aynı ikiliyle güvenli izolasyon, mevcut kurulumu olmayan bağımsız Windows konuğunda mühürlü MSI'ın normal LocalService/servis SID/pipe ACL kurulumudur. Ana Windows yanında ikinci SCM kaydı açmak bu kaynakları ayırmaz.

**BLOCKED · Yeni çift konuk koşusu.** Salt okunur ön kontrolde WireVanta-Test 16 GiB/4 vCPU ve WireVanta-Peer 4 GiB/2 vCPU ile kapalıydı. Her ikisinde `WireVanta-Lab` iç ağı mevcut. VDI ve snapshot kimlikleri okundu, Peer'de ikinci NIC veya geçici paylaşım görünmedi. Host kullanılabilir fiziksel bellek 13,92 GiB, commit 30,72/67,06 GiB ve C: boş 159,18 GiB. Birlikte 20 GiB konuk RAM ataması, sanallaştırma ek yükünden önce fiziksel kullanılabilirliği 6,08 GiB aşıyor. Kapasite eksikliği nedeniyle hizmet kurulumu, bağımsız TCP/UDP IPv4/IPv6 pencere ve tanılama açık/kapalı karşılaştırması **NOT RUN**. Ana Windows hizmeti, ağı ve konuk ayarları korunuyor. Bu ön kontrol yeni kuyruk, ret, callback süresi, ThreadPool, GC, kilit veya SQLite sayısı üretmedi.

**Kısa koşunun ölçüm sınırı.** Mevcut `--external-traffic` tek çevrimde dört ayrı gönderici nesliyle TCP'de aile başına 262.144 ve UDP'de aile başına 32.768 baytı her yönde ölçer. Önceki normal koşuda aynı çevrimler 30 saniye aralığıyla başlatıldı. Bellek uygun olduğunda önce temiz konukta LocalService, servis SID ve Readers ACL'si, IPC 1.12, zero TCP listener, ayrı SQLite ve GUID'li ETW oturumu doğrulanmalı. Ardından tek ön çevrim ve aynı profilin kısa, sabit sayıda çevrimi mevcut iç ağda kullanılmalı. Profilin soket hacmi veya zaman aralığı değiştirilmemeli.

Mühürlü adayın IPC tanılaması kabul, işleme, kayıp, derinlik/tepe ve kuyruk bekleme sayaçlarını yayınlar. Artımlardan yalnız snapshot aralığına ait giriş/dequeue hızı çıkar. Callback zamanı, ThreadPool zamanlaması, süreç sorgusu, yayın kilidi ve SQLite batch süresi IPC'de ayrı gözlem olarak yok. Ayrıntılı tanılama gereken izole ölçümde Windows zamanlama ve .NET GC/ThreadPool gözlemi aynı monotonik eksende ilişkilendirilmeli. Kuyruk ve yayın adımlarının iç zamanları için yalnız izole koşuya ait sınırlı bir ölçüm derlemesi gerekir. IPC alanını istemekteki açık/kapalı karşılaştırma yalnız IPC okuma yükünü ölçer. Karşı dengelenmiş tekrarların yeni kanıtı aday hash'iyle ayrılmalı.

**Karar.** Üretim ve laboratuvar yollarının farkları kaynakta doğrulandı. 79 hedefli atıf, trafik işçisi ve SQLite regresyonu PASS. Önceki Windows A/B/C makbuzu SHA-256 ile eşleşti. Son host denetiminde 12,89 GiB fiziksel kullanılabilir bellek vardı. Fiziksel 490 olayda hangi etkenin baskın olduğu açık. Ürün düzeltmesi veya yeni mühürlü aday yok. 600 sn idle ve Dashboard p95 PASS kayıtları yalnız `27309db` ile geçerli. Kısa gerçek LocalService çift yığın ön çevrimi, kaynak/IPC/atıf/adaptör ve sıfır ETW/kuyruk kaybı kontrolleri yeterli kanıt üretmeden yeni 1.800 sn kabul başlatılmamalı. Bu çalışmada resmî 30 dakika ve 24 saat soak başlatılmadı. Tarihsel üç kayıp kaydı, `e64ae70` kişisel READY, `27309db` kişisel kararının açık olması ve üretim **BLOCKED** korunur.

### Kalan işlevsel kabuller ve fiziksel performans kapısı

8 Aralık 2026 TSİ. Kullanıcı host belleği açtıktan sonra 31,06 GiB görünür RAM'in 19,91 GiB'ı kullanılabilirdi. Commit 14,44/67,06 GiB, C: boşluğu 159,32 GiB. İki konuğun değişmeyen tahsisi 20 GiB olduğundan sanallaştırma maliyeti öncesinde bile 0,09 GiB eksikti. Tek 16 GiB WireVanta-Test başlatıldı. Stabil ön kontrolde kullanılabilir RAM 4,57–4,70 GiB ve örneklenen paging girişi 0/s idi. Ana VirtualBoxVM işlemi 16.752,73 MiB private commit gösterdi. 16.384 MiB konuk tahsisinden 368,73 MiB fazla olan bu değer fiziksel working set maliyetini tek başına ölçmez. İkinci 4 GiB konuk açılırsa, onun ek maliyeti ve trafik öncesi yalnız 0,57–0,70 GiB fiziksel RAM kalacaktı. İkinci konuğu başlatmadım. Yaklaşık 2 GiB ek kullanılabilir host RAM, gözlenen koşullarda Peer için operasyonel pay sağlar. Bu pay resmî ürün eşiği değildir.

**BLOCKED · Temiz LocalService kurulumu.** WireVanta-Test Windows 11 build 26300, donanım UUID'si ve ayrı standart oturumla doğrulandı. Yeniden başlatma beklenmiyordu. Mühürlü `27309db` medyası `58CBA1FA251DC4A344FFA565A249DB5A5690BFDFE150A8E148A6A2CBDDB3DFCA` SHA-256 manifestiyle hazırlandı. Yükseltilmiş temiz kurulum ön kontrolü eski ve yeni MSI ürün kaydı, WireVanta hizmeti ve Program Files ikilileri olmadığını, ancak eski SQLite dosyasının bulunduğunu doğruladı. Kurulum başlamadı. Var olan veri dosyasına dokunulmadı. Temiz bir hizmet nesli için bu konuğun veri dizinini güvenli biçimde geçici olarak ayırıp geri koyma adımı ayrı kullanıcı yetkisi bekliyor.

**NOT RUN · Yeni gerçek Windows vakaları.** Kurulum başlamadığı için yeni LocalService, dört bağımsız protokol/aile, eşzamanlı ve çift yönlü trafik, burst, PID/uygulama nesli ve geç/geçmiş süreç olayları, kuyruk/ETW kayıp kontrolü ve socket karşılaştırması koşulmadı. Tanılama açık/kapalı, işlem süresi, ThreadPool, snapshot kilidi ve SQLite batch zamanlamaları için yeni ölçüm yok. Standart kullanıcı ve yönetici pipe erişimi, Readers, yetkisiz ret, ürün UAC ve firewall, backend TCP dinleyicisi, kurulu WebView2/DPI, kabuk simgeleri ve hizmet yeniden bağlantısı da bu çalışmada koşulmadı. Kurulum ön kontrolünün Windows UAC onayı ürünün firewall UAC kabulü sayılmaz. Önceki aday bazlı kanıtlar ve fiziksel 490 kayıp kaydı korunur. Kök neden, ürün kodu ve paket kimliği değişmedi.

**PASS · Bağımsız yerel regresyon.** 210 .NET Release testi, 15 Vitest ve 26 Playwright testi geçti. Tarayıcıda 17 rota Türkçe, İngilizce ve Almanca ile üç tema birleşiminde gezildi. Görünüm genişliği 640–3.840 px aralığında değişti. Fixture kapsamında grafikler, ölçülen hız, protokol ve adres ailesi filtreleri, sunucu sayfalaması, geçmiş, ayar ve bağlantı kesilme durumu doğrulandı. Tarayıcı görünüm genişliği fiziksel Windows DPI ölçümü değildir. Yeni kurulu Windows kullanıcı arayüzü, görev çubuğu ve tepsi, gerçek hizmet yeniden bağlantısı ve firewall/UAC kabulü açık kalır.

**PASS · Ortam geri dönüşü.** Ön kontrolün maskelenmiş makbuzu SHA-256 `CF1DD7FC806E89023373F1022A54C58491AB6F70E10B4F7FFE0A1C4B50475A7C`. Geçici salt okunur paylaşım kaldırıldı. WireVanta-Test ACPI ile normal kapandı ve Peer kapalı kaldı. RAM, vCPU, NIC, VDI ve snapshot listeleri başlangıçla eşleşti. Fiziksel Windows WireVanta hizmetine müdahale edilmedi.

Son salt okunur denetimde 22,36 GiB kullanılabilir fiziksel RAM görüldü. Bu ölçüm 20 GiB konuk tahsisinin üzerindedir ve yeniden başlatma öncesi tekrar kontrol edilmelidir. Kalan engel, Test konuğundaki korunacak veritabanının temiz hizmet neslinden ayrılmasıdır. Fiziksel kurulumun dört Desktop/Service EXE/DLL hash'i mühürlü `27309db` ile eşleşti.

**Resmî 1.800 sn · Önceki FAIL, yeni koşu BLOCKED.** WV-P19-T02, fiziksel Windows 11 x64, en az dört çekirdek, 16 GB ve SSD referansı belirler. 16 GB salt VM tahsis kuralı değildir. Önceki iki fiziksel koşunun aday, trafik profili ve kaynak/süreklilik eşikleri geçerli. Kayıpsız kısa çift konuk geçidi sağlanmadığından fiziksel 1.800 sn tekrar başlatılmadı. `27309db` idle ve Dashboard p95 PASS korunur. Soak **DEFERRED / NOT RUN**. `e64ae70` tarihsel kişisel READY, `27309db` kişisel kararının açık olması ve üretim **BLOCKED** geçerli.

### Onaylı konuk veri koruması ve kısa LocalService koşusu

8 Aralık 2026 TSİ. Bu koşuda ana Windows'ta kullanılabilir RAM önce 17,30–17,42 GiB, disk sayfa girişi 653–904/s olarak ölçüldü. Son koşu öncesi 19,45 GiB görüldü. Tek WireVanta-Test özgün 16 GiB ile açıldı. Ardından 3,78 GiB kullanılabilir fiziksel bellek, 32,45 GiB commit, 15/s disk sayfa girişi ve sıfır sayfa çıkışı ölçüldü. Peer'in 4 GiB tahsisi için ek yükten önce 0,22 GiB eksikti. Peer başlatılmadı. İlk Elevated başlatıcı eylem parametresini reddetti ve dosyaya ulaşmadan durdu. Düzeltilen başlatıcı ayrı koşu `964092c066e64118b8b776a016734312` için kullanıldı.

**PASS · Eski konuk verisinin korunması ve geri yüklenmesi.** Yükseltilmiş işçi yalnız onaylanan WireVanta-Test donanım UUID'sinde çalıştı. WireVanta SCM kaydı, Service ve Desktop süreçlerinin yokluğu denetlendi. Her dosya salt okunur ve paylaşımsız açılarak boyut ve SHA-256 kaydedildi. Envanter mevcut SQLite yan dosyaları dâhil tüm dizini kapsadı. Dizin aynı disk üzerinde benzersiz bir ada taşındı. Taşıma öncesi, ayırma sonrası ve özgün konuma geri dönüşte 16 envanter kalemi eşleşti. Envanter SHA-256 `7F195A33901A0FB66E7B5071FDAFC18F06B687582F215997680808A6BA5C685D`. Eski dosyalara yazılmadı ve silinmedi. Yapay yerel prova kilitli SQLite dosyasının reddini, WAL/SHM taramasını, aynı boyutta içerik farkının hash ile saptanmasını ve host koruma kapısını geçti.

**PASS · Temiz mühürlü kurulum ve güvenlik ön kontrolü.** `27309db` MSI kod 0. LocalService, UNRESTRICTED servis SID, SQLite varlığı, IPC 1.12 sağlık yanıtı, sıfır backend TCP dinleyicisi ve kurulu Başlat kısayolunun simge ikilisi doğrulandı. Readers üyesi olmayan standart kullanıcı için Windows Named Pipe ACL reddi ve sonrasında test kullanıcısının Readers üyeliğinin bağımsız geri okuması geçti.

**FAIL · Üyelik sonrası kısa standart kullanıcı trafiği.** Aynı konukta standart GuestControl işleminden ilk gRPC çağrısı `Internal`, iç `UnauthorizedAccessException` ve `0x80070005` ile kesildi. Bu sonuç gerçek üyelik geri okumasıyla ayrı kaydedilir. Bu oturumun belirtecinin yeni üyeliği taşıyıp taşımadığı ölçülmedi. Fixture trafik, ETW atfı, çift yığın, tanılama açık/kapalı karşılaştırması, ürün firewall/UAC, kurulu WebView2/DPI ve gerçek yeniden bağlantı **NOT RUN**. İlk gerçek test hatasında yeni vakalar durduruldu. 490 olaylık önceki fiziksel kaybın nedeni açık ve önceki iki resmî FAIL korunuyor.

**PASS · Test temizliği.** Yalnız koşunun MSI kurulumu kaldırıldı. Bu koşunun ürettiği veri ayrı bir koşu dizinine taşınıp korundu. Eski veri dizini özgün konumuna geri geldi. Test paylaşımı kaldırıldı. Test ACPI ile kapatıldı, Peer kapalı kaldı. RAM, vCPU, NIC, disk ve snapshot UUID'leri eşleşti. Ham yerel kanıt SHA-256 değerleri. Kurulum ve geri yükleme `BB5A2C7C97AE7820719AFA2FCFA1A00ADCE51041D37628E91B72435B80619AAC`, yetkisiz ret `4C47E134D23A2E88430B18FB2D7D1619105F40B430A44E5BD5A1957CE15C8ECE`, kısa hata `06069F48AD57702F92D5A128EC987F2FE010117659436A223667016614FE3500`, kapatma öncesi geri yükleme durumu `4B38787B1E1B7271BA2C1001730F500D46CD081A1995D50823952015794319B0`.

Yeni resmî 1.800 saniye koşusu **BLOCKED**. Üyeliği taşıdığı doğrulanmış yeni standart kullanıcı oturumunda IPC sağlık ve trafik doğrulaması, ardından kayıpsız iki konuk çift yığın koşusu gerekir. 24 saat soak başlatılmadı. Fiziksel Windows hizmeti ve mühürlü `27309db` aynı kaldı. Önceki idle/p95 PASS geçerli. `e64ae70` tarihsel kişisel READY, `27309db` kişisel kararı açık, üretim **BLOCKED**.

### Readers üyeliği sonrası eski etkileşimli belirteç

8 Aralık 2026 TSİ, koşu `ea3379f547204613909ba0594e17b8a7`. Her iki VM kapalıyken 19,497 GiB fiziksel RAM ve 16,454/67,056 GiB commit ölçüldü. Yalnız 16 GiB WireVanta-Test açıldı. Kalan fiziksel bellek 3,528 GiB olduğundan 4 GiB Peer başlatılmadı. Onaylı veri koruması, mühürlü `27309db` kurulumu ve hazır LocalService/IPC 1.12 ön koşulu geçti.

**PASS · Eski belirteç ve beklenen ret.** Windows yerel Readers üyeliğini geri okudu. Aynı Windows masaüstünde standart kullanıcıyla çalışan etkileşimli işçi, gerçek kullanıcı SID'sini ve installer Readers SID'sini karşılaştırdı. Oturum 1'in logon SID'si kaydedildi. Grup eski belirteçte bulunmadı ve etkin rol sorgusu false döndü. Aynı belirteçle Windows üretim Named Pipe erişimini reddetti. Ham SID kayıtları Git dışında, SHA-256 `8BAE62CC2F68CAB761B08C276728FD82B184AA80C9295BB2E84BA32633844342`. Bu kanıt eski oturumdaki reddi açıklar. `d775ffb` GuestControl hatasının kendi belirteci ölçülmediği için tarihsel FAIL korunur ve ürün kusuru olarak sınıflandırılmaz.

**BLOCKED · Yeni etkileşimli oturum.** Kullanıcıdan yalnız WireVanta-Test içinde WireVantaUser oturumunu kapatıp yeniden açması istendi. Koşu kapanana kadar farklı logon SID'si, etkin Readers belirteci veya onunla IPC sağlık/trafik kanıtı oluşmadı. Bu vakalar ve bunlara bağlı yeni konuk Windows UI, firewall/UAC, yeniden bağlantı, çift yığın ve 1.800 saniye normal yük **NOT RUN**. 490 olaylık kaybın kök nedeni açık. Soak başlatılmadı. Aday, güvenlik ayarları ve üretim kodu değişmedi.

**PASS · Temizlik ve geri yükleme.** Koşunun etkileşimli görevi ve kurulumu kaldırıldı. Test verisi ayrı tutuldu. Eski dizin özgün konumuna 16 kalemin boyut/SHA-256 eşliğiyle döndü. Envanter `7F195A33901A0FB66E7B5071FDAFC18F06B687582F215997680808A6BA5C685D`, sonuç `F03D096CDE0CBF108C61235C1AE711E672ADF340FE81F5D64C0FFE01E602847D`, son konuk kanıtı `CDC7CA79D87B835EA90AB82F9CE77B9C62D4075677CA8100892D49F5492ECF00`. Geçici paylaşım kaldırıldı, iki VM özgün ayarlarıyla kapalı. Fiziksel kurulum, önceki idle/p95 PASS ve normal yük FAIL kanıtları korunur. `27309db` kişisel kabul kararı açık, üretim **BLOCKED**.

### Yeni etkileşimli Readers oturumunda IPC

9 Aralık 2026 TSİ, koşu `056de911e51b455b963ce5c0bdd2894b`. Mühürlü `27309db` yalnız WireVanta-Test'te kuruldu. Eski veri dizini 16 kalem ve önceki SHA-256 envanteriyle ayrıldı. Windows Readers üyeliğini doğruladı. Kullanıcı VirtualBox konsolunda oturumu kapatıp aynı hesapla yeniden açtı. Gerçek kullanıcı SID'si aynı, logon SID'si farklı ve yeni belirteçte aynı Readers grup SID'si mevcut ve etkin. Oturum 1'den 2'ye geçti. Aynı etkileşimli belirteçle IPC 1.12 sağlık `ready` ve çıkış 0. Bu doğrulama, önceki GuestControl `0x80070005` FAIL kaydını değiştirmez. Ham SID ve trafik makbuzu Git dışında, SHA-256 `50E3FBC9FB037017269195622C44A86251EE50451831A9EF74A2FFA8954610F7`.

**PASS · Standart belirteçle temel trafik.** Dört TCP/UDP IPv4/IPv6 loopback vakası, 10 burst ve 120 gönderen geçti. Fixture Winsock/ETW farkı %0, ETW ve kuyruk kaybı 0. **BLOCKED · Geç TCP birleşik kabulü.** İlk koşuda IPv4 için iki ve IPv6 için beş bağımsız geç olay doğrulandı. Birleşik sonuç 7/8, araç çıkışı 1. Standart kullanıcı yetkilendirmesi ve bu birleşik trafik eşiği ayrı değerlendirilir.

**PASS · Hedefli trafik tekrarı.** Aynı gerçek etkileşimli belirteç Windows üzerinden yeniden doğrulandı. Dört loopback vakası, 10 burst ve 120 gönderen yeniden geçti. Birleşik geç TCP sonucu 10/8, araç çıkışı 0. Fixture Winsock/ETW farkı %0, ETW ve kuyruk kaybı 0. Ham tekrar kanıtı Git dışında, SHA-256 `359FF129BA4D7591588CDAF9CD254E39BBE6B21BDCA59CC293A9D00D93CED4BB`. İlk 7/8 sonucu ve fiziksel 490 olaylık kayıp kaydı korunur. Bağımsız Peer ve 1.800 saniyelik yeni koşu **NOT RUN**. Soak ertelenmiş durumda.

**PASS · Kurulu WebView2 ve dar firewall doğrulaması.** Standart Windows oturumunda üretim masaüstünün erişilebilir navigasyonu okundu. Ayarlar ekranında Açık, Sistem ve Koyu radyo durumları ile Almanca, Türkçe ve İngilizce içerik doğrulandı. Pencere 96 DPI'da ölçüldü. Önceki UIA denemeleri tema öğesini ve anlık seçim durumunu okuyamadı. Son deneme gerçek radyo öğesini ve güncellenmiş seçimi doğruladı. Firewall testi, koşuya ait çalışan sürecin yürütülebilir imajını doğruladı ve hazırlanmış isteği UAC öncesi iptal etti. Kanıt SHA-256 `932BCCE7560C1E4DC7856388BD2957B23BFF00D7964CCDEA4EE650568D7140AF`. Sistem temasının Windows tercihiyle canlı eşleşmesi, diğer DPI değerleri, iki hesaplı gerçek firewall uygulaması ve tepsi üzerinden hizmet yeniden bağlantısı ayrı kabul vakalarıdır.

**PASS · Canlı firewall hedefi ve iki hesaplı UAC.** Yeni, yalnız konuk loopback kullanan fixture aynı süreçte gönderen ve alıcı socket ile 305 datagram ve yön başına 156.160 bayt doğruladı. Kurulu hizmet PID'yi ve yürütülebilir imajı doğruladı, aynı seçim gerçek kurulu WebView2 listesinde görüldü. Kullanıcı WireVantaAdmin ile UAC onayı verdi. Windows firewall COM geri okuması tam fixture yolunu, WireVanta sahiplik grubunu, giden yönü ve Block eylemini doğruladı. Aynı kural önce etkin, sonra devre dışı okundu. Devre dışı durum kanıtı SHA-256 `76F2AC14F681090EF13A014F0417F214EEBED64240381267AC539104F9288F43`. Yükseltilmemiş SQLite sorgusu `0x80004005` ile durdu. Yükseltilmiş salt okunur sorgu, aynı fixture için etkinleştirme ve devre dışı bırakma kayıtlarını, tam istemci ve yönetici SID eşliğini ve iki `verified` sonucunu doğruladı. Denetim kanıtı SHA-256 `32AB6FD80E081EA268A5E6BFEF06D986DAA8FC89DD894915CBA240805BE61F05`.

**PASS · Tepsiden yeniden başlatma ve IPC yeniden bağlantısı.** SCM önceki süreçten farklı, çalışan bir LocalService nesli bildirdi. Windows Application olayının ham alanları iki ayrı SID ve `verified` sonucu içerdi. Aynı etkileşimli Readers oturumunda IPC 1.12 sağlık `ready`, çıkış 0 ve kurulu masaüstü yeniden `Connected`. SCM ve olay kanıtı SHA-256 `5F058720EF716223211AF054810C16B9E6B8E9B85A0138A57021AF6C8E2CCA33`, IPC kanıtı `84F81B8B7776FF1D6270A67A8FC51D8ADB4E2D76CD93F82511673059F2D7CBB2`.

**PASS · Konuk geri yükleme.** Etkileşimli oturum değişiminden sonra temizlik sinyali ilk işçiyle tamamlanmadı. Aynı hash doğrulamalı temizleme ve geri yükleme yordamı, konuk yönetici belirteciyle yeniden başlatıldı. Test süreci, MSI hizmeti ve yalnız koşuya ait firewall kuralı artık yok. Test verisi ayrı konumda tutuldu. Eski dizinin 16 kalemi özgün konuma boyut ve SHA-256 eşliğiyle döndü. Envanter `7F195A33901A0FB66E7B5071FDAFC18F06B687582F215997680808A6BA5C685D`, son sonuç `6F9CC570F899757E0AB9A2DFDEBF0E1CA97B89EB372C981777BD68BA6BB63707`. Geçici paylaşım kaldırıldı. Test normal kapatıldı, Peer kapalı kaldı. 16/4 GiB tahsisleri, bağlı disk kimlikleri ve Test snapshot kimliği kayıtlı değerlerle eşleşti. Fiziksel kurulum ve mühürlü aday korundu. ISO/ham kanıt ve ekran görüntüleri Git dışında. Üretim **BLOCKED**.

### 8 GiB Test ve 4 GiB Peer ile bağımsız çift yığın

9 Aralık 2026 TSİ, mühürlü aday `27309db`, MSI SHA-256 `B5C3009C8B26EFAF1CA6895D808B48EDBC1623659F1DDDBC8B1EEEC18D467E37`. İki konuk kapalıyken 20,71 GiB kullanılabilir fiziksel RAM, 13,13/67,06 GiB commit ve 114,83 GiB boş disk vardı. Açılış sonrası 7,78 GiB kullanılabilir RAM ve sıfır sayfa çıkışı ölçüldü. Her iki konukta bekleyen yeniden başlatma görülmedi. Test VM 8 GiB/4 vCPU ve Peer 4 GiB/2 vCPU ile mevcut iç ağda çalıştı. Mühürlü MSI gerçek LocalService ve IPC 1.12 ile kuruldu. Önceki Readers, firewall ve tepsi kabulleri bu çalışmada tekrar edilmedi.

**FAIL · İlk test başlatıcısı.** İlk bağımsız TCP isteği zaman aşımına uğradı. Peer işçisinin stdout kullanımı sırasında `System.Runtime.InteropServices` yükleme hatası nedeniyle iki echo işlemi başlamadan kapandı. Windows socket API'leriyle iki açık iç ağ adresine bağlanan, göndereni doğrulayan yerel test alıcısı kullanıldı. Mevcut dar konuk firewall kuralları yeniden kullanıldı. Ağ, ürün ve paket ayarları değişmedi.

**PASS · Bağımsız çift yönlü trafik.** TCP4 ve TCP6 için yön başına 262.144, UDP4 ve UDP6 için yön başına 32.768 bayt bağımsız socket ve üretim ETW/IPC arasında birebir eşleşti. Ayrı PID nesilleriyle 12 eşzamanlı göndericili burst'te yön başına 1.769.472 bayt ve %0 sapma ölçüldü. Burst için aynı aralıkta Windows ve IPC adaptör farkları alımda 1.873.964, gönderimde 1.837.522 bayt olarak birebir eşleşti. Adaptör ve socket ölçümleri kendi katmanlarında karşılaştırıldı. İlk başarılı çevrim SHA-256 `74BDA0F7CC61C89F82C0C5C33604128AC0BE393333A17B85A55A4727812F3FC7`, burst ham çerçeveleri `FE956EE73B6DE19419B624AEC0842E70685CFEAED0B5CC282224D7EA3CA03469`.

**PASS · Bağımsız geç TCP.** Kısa ömürlü 12 göndericinin her biri 262.144 bayt gönderdi. Peer, toplam 3.145.728 baytın tamamını bağımsız socket makbuzlarıyla doğruladı. Üretim ETW aynı baytları doğru gönderici PID'lerine bağladı. Altı IPv4 ve altı IPv6 olayında, süreç oluşturulma kimliği ve ETW açılış, kapanış ve gönderim sınırları kapanış sonrası atfı doğruladı. Geç TCP hedefi en az sekiz ve her iki IP ailesidir. ETW, FIFO, lifecycle ve kalıcılık kaybı sıfır. Ham çerçeveler SHA-256 `A8339D8690E6066E483FDB47943E98608D05C65A39A96768A6E45106C06E6C10`, bağımsız Peer makbuzu `5B35CCE1734366A5C1BFBDD27FBD2ED689DA2A137C0E36ADEC2FFF3D012A1D54`.

**PASS · Aynı LocalService neslinde IPC tanılama karşılaştırması.** Açık–kapalı–kapalı–açık sırasıyla dört çevrimde 636 IPC okuması ve çevrim başına 17 benzersiz snapshot alındı. Socket ve ETW her çevrimde eşleşti. Windows ve IPC adaptör farkları dört çevrimde de birebir eşleşti. ETW, FIFO ve kalıcılık kaybı sıfır. Lifecycle sayacı tanılamalı çerçevelerde sıfır kaldı. Kuyruk tepesi çevrimlerde 267, burst'te 752. En yüksek bekleme ilk çevrimde 62 ms idi ve son çevrim başlamadan 721 ms'ye çıktı. Bu sayaç süreç ömrü boyunca birikimli. Artış zaman aralığı kapalı çevrimleri ve aralarındaki boşlukları içerdiği için tek bir nedene bağlanamadı. Bu deney IPC tanılama alanlarını istemenin farkını ölçtü. Üretim callback, retry ve yayın davranışları sabit kaldı. Karşılaştırma özeti SHA-256 `ADE149C982EC10D85F54DB4F6BD60B865638164D65ADE0B24B72C2178ADD9534`.

**BLOCKED · Fiziksel 490 olayın nedeni ve yeni resmî normal yük.** Kuyruk, bu koşuda 15.360 trafik admission sınırına ulaşmadı. Önceki fiziksel FAIL korunur. Artımlı sayaçlar ve 721 ms gözlemi callback kümelenmesi, tüketici planlaması/batch, 2 ms biriktirme, 20 ms kimlik kanıtı yeniden denemesi, süreç kimliği, snapshot kilidi ve CPU/bellek baskısı arasında nedensel ayrım sağlamaz. Yeni ürün değişikliği veya aday üretilmedi. Fiziksel Windows 11 ve SSD ön koşulu mevcut. Peer yalnız VirtualBox iç ağına bağlı, host-only adaptörüne bağlı bir trafik eşi yok. Yeni koşu için fiziksel Windows'un doğrudan erişebildiği onaylı bağımsız çift yığın eş gerekir. 8 GiB işlevsel VM sonuçları resmî 1.800 sn yerine kullanılmaz. Önceki fiziksel 600 sn idle ve p95 PASS saklandı.

**NOT RUN / BLOCKED / DEFERRED · Diğer kabuller.** Tam Phase 15 süreli kapasite ve yük matrisi, sistem temasının canlı takibi, ek DPI/çözünürlük, erişilebilirlik regresyonu, GPO ve VPN bu koşuda çalıştırılmadı. SmartScreen gerçek dosya kökeninde gözlemlenmedi. Authenticode okuması MSI ve Burn için `NotSigned`. Gerçek uyku/devam uygun fiziksel etkileşim bekliyor. Runtime bulunmayan çevrimdışı kurulum ayrı yetkili temiz Windows bekliyor. Soak **DEFERRED**, yeni koşu yok. Üretim **BLOCKED**.

**PASS · Veri ve ortam temizliği.** Test kurulumu kaldırıldı, özgün dizin 16 kalem boyut ve SHA-256 eşliğiyle geri yüklendi. Geri yükleme kanıtı `BEB43573E4A61AD1F31A555BD1E5AC428FC01CB746C4341234609D599979932A`. Koşuya ait Peer fixture'ları ve iki geçici paylaşım kaldırıldı. İki konuk normal kapandı, Test 8 GiB ve Peer 4 GiB kaldı. VDI ve snapshot kimlikleri değişmedi. Ham kayıtlar Git dışında. Kilitli yerel tanılama derlemesi, 17 harness regresyonu ve 47 ilgili hizmet testi geçti.

### Fiziksel host-only ağ hazırlığı ve hizmet sağlık kapısı

9 Aralık 2026 TSİ, `10714a0` sonrasındaki çalışma. Fiziksel Windows 11 Pro build 26300, 8 fiziksel çekirdek ve sağlıklı SSD. Ön kontrolde 18,08 GiB kullanılabilir RAM, 18,08/67,06 GiB commit, 115,91 GiB boş disk ve sıfır sayfa çıkışı. Mühürlü `27309db` ile eşleşen kurulu hizmet ve masaüstü hash'leri okundu. SCM hizmeti LocalService altında çalışıyordu ve hizmet PID'sinde TCP listener yoktu. Önceki 8/4 GiB çift konuk işlevsel kabulü tekrar edilmedi.

**PASS · Sınırlı host-only hazırlığı.** Önceki başarılı fiziksel yöntemin adaptör kimliği, mevcut IPv4, rota çakışması olmaması, iki test adres ailesi ve TCP/UDP 47192 kapsamı salt okunur doğrulandı. Açık kullanıcı onayından sonra mevcut host-only adaptörüne yalnız ActiveStore IPv6 adresi eklendi. Peer'in geçici ikinci NIC'inde iki tercih edilen test adresi ve tam program, port, arayüz ve iki ağ ucuyla sınırlı iki konuk firewall kuralı okundu. İç ağ ve ana Windows firewall'u korundu. Bu adım bir trafik kabulü değildir.

**FAIL · Fiziksel hizmet sağlık kapısı.** Trafik üretilmeden aynı LocalService neslinden iki üretim IPC okuması `degraded`, ETW aboneliği etkin, ETW ve lifecycle kaybı sıfır, FIFO kaybı 17.767 döndürdü. İki örnek arasında kayıp sayacı değişmedi. İlk örnekte aktif derinlik 0, birikimli tepe 15.360 ve en uzun kuyruk beklemesi 33 ms. Bu sayaçlar hizmet neslinin geçmişini kapsar. Yeni 490 olay veya bu hazırlığın neden olduğu kayıp ölçülmedi. Kayıpların zamanı ve callback/tüketici ilişkisi bu iki örnekten çıkarılamaz. İlkin SHA-256 değeri `1DC8220774F3B4D8D245872FFB002BA20E573692A229DBD6F209B6411A720B27`, ikincinin `F2C39A1DEEA46F5F070053F3777A7DECEA4DB0E6ED965F6F8769A8CED8626E71`. Önceki iki fiziksel FAIL ve 490 olaylık bulgu korunur.

**BLOCKED / NOT RUN · Kısa fiziksel trafik ve resmî normal yük.** Sağlık kapısı başarısız olduğundan bağımsız kısa TCP/UDP, socket/ETW/IPC adaptör karşılaştırması ve 1.800 saniyelik koşu başlatılmadı. Yeni deneme için aynı adayda sağlıklı üretim IPC/ETW, sıfır ETW/FIFO kayıplı uygun hizmet nesli ve kısa host-only ön kontrol gerekir. Hizmet yeniden başlatılmadı. Soak **DEFERRED**, ürün kodu, eşikler ve mühür değişmedi. Üretim **BLOCKED**.

**PASS · Geçici ağın geri alınması.** Konuktaki iki kural ve iki adresin kaldırıldığı bağımsız okundu. Başlatıcının kapatabildiği alt süreçler dışında test portunda bağlı kalmış iki echo süreci normal konuk kapanışıyla sonlandı. Geçici paylaşım kaldırıldı, Peer özgün 4 GiB ve ikinci NIC devre dışı olarak kapalı. CPU, iç ağ, bağlı disk ve snapshot kimlikleri başlangıçla eşleşti. Test kapalı kaldı. Ana Windows geçici IPv6 adresi kaldırıldı ve yokluğu geri okundu. Ham kanıtlar Git dışında korundu.

### Kontrollü hizmet nesli ve resmî fiziksel normal yük

9 Aralık 2026 TSİ, `52ba012` sonrasındaki fiziksel Windows 11 Pro koşusu. Mühürlü aday `27309dbfacc9f60ff403e5be18ae699f63cc620e`, kurulu dört Desktop/Service EXE/DLL hash'i adayla eşleşti. Eski LocalService PID 5740, başlangıç 14.08.00 TSİ. IPC sunucu sağlığı `ready`, protokol 1.12, sıfır TCP listener. ETW atfı `degraded`, ETW/lifecycle kaybı 0, birikimli FIFO kaybı 17.767, kuyruk tepesi 15.360. Bu kayıplar eski hizmet nesline aittir. Yeni test ağıyla ilişkilendirilmedi. Sayaç kanıtı SHA-256 `18675898E93F91C27AF16BD55B13FAC8E9B1C82A59D07F5924EB767F30629C69`.

**PASS · Veri ve tek kontrollü SCM yeniden başlatması.** Mevcut yedek ve bağımsız geri yükleme kopyası, boş WAL, `integrity_check` ve makbuzla eşleşen `36B993EBFEBDE66A22A59343087725FE3E6F42A050370A67B1CE77933F332577` SHA-256 değeriyle doğrulandı. Canlı SQLite salt okunur bütünlük kontrolü önce ve sonra geçti. Ayrı açık onayla yalnız WireVanta hizmeti SCM üzerinden bir kez yeniden başlatıldı. Yeni LocalService PID 19904, başlangıç 19.20.47 TSİ. IPC 1.12 sağlığı `ready`. 60 saniye pasif gözlemde yedi örnek alındı. İlk dört ETW `starting`, son üçü `ready` ve bütün örneklerde ETW/FIFO kaybı sıfır. Pasif kanıt SHA-256 `870BABFB8B8BD32DAA7A4815E713CF769129499C2276DB3ED059DCA982B95BAC`.

**PASS · İki kısa fiziksel bağımsız ön kontrol.** Ayrı açık ağ onayıyla önceki izole host-only yol yeniden kuruldu. Koşular `566aae0d8eda4df6ac0b1e658098f04b` ve `1aa19b630b474b1e900be8132047824a`. Her çevrimde dört TCP/UDP IPv4/IPv6 vakası, yön başına 589.824 socket ve ETW baytı ve sıfır ETW/FIFO/lifecycle kaybı. İkinci kontrolde IPC/Windows adaptör farkları 626.308 alım ve 638.706 gönderim baytında birebir eşleşti. İkinci kontrol özeti SHA-256 `A27DA7E99B6813B4A9542492C2DAC2DDF064851EC0E951FE6B454AB3198A5736`.

**FAIL · İlk resmî başlatıcı, süre NOT RUN.** `a7671dc0bcbe4534bbfe19df0d50e1eb` için kaynak örnekleyicisi önceki probe dizinini aradı. Başlatma kapısı açılmadı ve resmî trafik başlamadı. Doğrulanmış probe ve beklenti yolları yeni çalışma dizinine bağlandı. İlk Peer makbuzunun kopyalama sırasında son satırlarını tutabilen eski yerel dosya ayrıldı. Yeni Peer işçisi ve ön kontrol ayrı kimliklerle doğrulandı. Ürün ve ölçüm eşikleri değişmedi.

**PASS · Resmî 1.800 saniye fiziksel normal yük.** `1836eb4c67be40f8a4513f638c204848`, 19.30.04–20.00.04 TSİ, monotonik süre 1.800,001 sn. Fiziksel trafik işçisi 60/60 çevrimi, Peer kısa ön kontrol dâhil 61 bağımsız çevrimi doğruladı. Dört protokol ailesi için 240 host makbuzunda yön başına toplam 35.389.440 bayt, en yüksek socket/ETW farkı %0. Aynı LocalService neslinde 181 örnek, IPC/atıf `ready`, ETW/FIFO/lifecycle kaybı 0, en uzun UTC ve monotonik örnek aralığı 10.012 ms. Hizmet CPU ortalaması %0,3714, hizmet özel çalışma kümesi tepesi 85.917.696 bayt, Desktop/WebView2 tepesi 317.898.752 bayt. Kuyruk tepesi 13.101, birikimli en uzun kuyruk beklemesi 35 ms. Fiziksel 490 kayıp bu koşuda tekrarlanmadı. Önceki iki resmî FAIL, 490 ve 17.767 kayıtları korunur. Kabulün geçmesi, önceki taşmaların nedenini belirlemez. Trafik SHA-256 `F6E450DA6835ED2464C02F6E78146F46EFB9861043402E7007F2E194E2A1E0F0`, kaynak `6EB58E11107BEAF5E56E199CE87C454D262239D5801E49E70C751859A2D88866`, Peer `39969D67A80FD42082D0856309D1759DD2CBC677587DF8E21FC5B44351A2E344`.

**PASS · Adaptör, SQLite ve geri dönüş.** Tam test aralığını kapsayan adaptör örnek penceresinde IPC ve Windows alım/gönderim farkları 37.587.506 / 38.336.260 baytta birebir eşleşti. Kalıcılık kaybı 0. Test sonu aynı nesilde canlı SQLite `integrity_check` geçti, DB+WAL 26.234.880 bayt. SQLite makbuzu SHA-256 `EE4B4E7CF5E8001A98C0258E9A7229BDC797234F365D64E0EC3DE9DF4A46991F`. Ham 61 Peer çift yığın makbuzu, 60 gönderen dosyası ve kaynak/izleyici kayıtları Git dışında saklandı. Geçici konuk kuralları, adresler ve soketler yok, paylaşım ve host IPv6 kaldırıldı. Peer kapalı, ikinci NIC devre dışı, özgün disk ve iç ağ doğrulandı. Test kapalı kaldı. Kapanıştan sonra fiziksel hizmet PID 19904, atıf `ready`, ETW/FIFO sıfır. 47 yerel hizmet regresyonu geçti. Soak **DEFERRED**. Üretim diğer zorunlu kabuller nedeniyle **BLOCKED**.

### Phase 15 yük matrisi ve FIFO takip koşusu

10 Aralık 2026 TSİ, kaynak `b92b6dd`, mühürlü ürün `27309dbfacc9f60ff403e5be18ae699f63cc620e`. Bağımsız trafik eşleri Test/Peer (8/4 GiB) ve fiziksel Windows/Peer olarak ayrı ölçüldü. 8 GiB Test konuğundaki ölçümler işlevsel Phase 15 kanıtıdır. Önceki resmî 600 sn idle, Dashboard p95, 1.800 sn normal yük, kısa çift yığın, geç TCP ve güvenlik PASS kayıtları korundu. Resmî normal yük tekrarlanmadı ve soak başlatılmadı.

**PASS · Üç bağımsız 60 sn kapasite ölçümü.** İki konuk TCP4 soket ölçümünde alıcı ve gönderici baytları eşleşti. Hızlar 151,969 / 155,951 / 155,375 MiB/s. En düşük ölçüm 151,969 MiB/s, bundan türetilen %60 ve %85 hedefleri yaklaşık 91,18 ve 129,17 MiB/s. Ölçüm SHA-256 değerleri sırasıyla `C95639B5564F4976A69736EF7B96FDD883903AC13FC152BF7A8A0BDFD8124187`, `DF982CD9056B6B284172DDE804456F26E59DAA589A90D1E36D0481C132B75441` ve `55B16FD3C1EF127FBD5D0B88C00E30E50BBB437C5EA4DBAC6449B885AFA5949D`. Fiziksel host/Peer TCP4 kapasitesi ayrı ölçüldü. 106,734 / 105,199 / 106,995 MiB/s, makbuzlar her üçünde soket baytlarını birebir doğruladı. En düşük fiziksel ölçüm 105,199 MiB/s. İlk ve üçüncü çevrimde ETW ve Windows/IPC adaptör eşliği ile sıfır ETW, FIFO, lifecycle ve kalıcılık kaybı doğrulandı. İkinci çevrimin Peer makbuzu yürütücünün tek seferlik kontrolünden sonra geldi. 6.618.611.712 bayt ayrı doğrulandı, o çevrim için tam IPC/adaptör kapanış kanıtı oluşmadı.

**PASS · Konuk LocalService TCP4, 25 MiB/s hedefi.** Test → Peer 5 sn burst 24,932 MiB/s ölçtü. Her iki socket ve ETW 130.940.928 bayt, kayıp sıfır. 300 sn tekrarında 24,999 MiB/s ve her üç ölçümde 7.864.057.856 bayt. 121.770 kabul ve tüketim, FIFO tepesi 745, birikimli en uzun bekleme 39 ms, kuyruk p95 üst kovası 20 ms. 325 farklı frame, 1.297 IPC okuması, IPC p95 4,234 ms. Yedi kısmi kaynak örneğinde hizmet CPU ortalaması %0,2721, özel çalışma kümesi tepesi 73.744.384 bayt. ETW, FIFO, lifecycle ve kalıcılık kaybı sıfır. 300 sn ham kanıt SHA-256 `676A94A951D83664B4DAC8C94A7DB153B565C50542327B3994A49491A1A2C205`. Bu sonuç yalnız TCP4 gönderim yönündeki 25 MiB/s hedef profilini kapsar.

**FAIL · Önceki konuk TCP4 denemesi ve kısa UDP6.** İlk 300 sn TCP4 koşusunu Winsock bağlantı kesintisi sonlandırdı. Bağımsız son socket makbuzu oluşmadı. Gözlemde 4,94 sn VirtualBox heartbeat ve 4,07 sn IPC örnek aralığı görüldü. İncelenen örneklerde kayıp sıfır, bağlantı kesintisinin nedeni doğrulanmadı. SHA-256 `92E7A4D528C65769AFACA9AA8FD80630EE51CC8C039C210405F891E33E35884F`. UDP6 kısa tekrarında Windows socket tampon/kuyruk hatası nedeniyle son Peer makbuzu oluşmadı. 62 kısmi IPC örneğinde `ready` ve sıfır ETW, FIFO ve kalıcılık kaybı gözlendi. Bu hata için ürün nedeni doğrulanmadı.

**PASS · Kısa UDP4 orta yükü.** 5 sn, 9,970 MiB/s, 43.559 adet 1.200 bayt datagram, 52.270.800 socket payload baytı. Alıcıda eksik, yinelenen veya sırası değişen datagram yok. ETW 52.270.872 bayt. 72 bayttan oluşan test bitiş kontrolü ayrıca doğrulandı. Kuyruk tepesi 3.941 ve bütün kayıp sayaçları sıfır. SHA-256 `1514B5DA5905087B262CE510990906CE244870D2CDF9520EA9559CB4DFDDCDFB`.

**PASS · Fiziksel kısa TCP4 yükü.** 5 sn 25,000 ve 5,002 sn 62,988 MiB/s. Socket ve ETW sırasıyla 131.072.000 ve 330.366.976 baytta birebir eşleşti. Windows ve IPC adaptör artışları aynı arayüz ve aynı yön için Windows başlangıç/bitiş sayaçlarıyla sınırlandı. Socket payload ile kablo katmanı toplamı doğrudan kıyaslanmadı. Her iki koşuda IPC p95 ≤1,062 ms ve kayıp sıfır. Kısa %85 denemesinin ilk yürütücüsü, Peer bind kaydını son tarihe kadar okuyamadı. Doğrudan konuk geri okuması bind işleminin gerçekleştiğini ve istemci başlamadığı için dinleyicinin zaman aşımına uğradığını gösterdi. Bu başlatıcı FAIL kaydı saklandı. Yeni denemede yalnız sonuç dosyası her okumada yeni geçici kopyadan alınır.

**PASS · Fiziksel %85 kısa ön kontrolü.** 5,001 sn, 89 MiB/s tam sayı hedefinde 88,995 MiB/s. Socket ve ETW 466.681.856 bayt, IPC p95 0,987 ms. Yön bazında Windows/IPC sayaç aralığı, sıfır ETW/FIFO/lifecycle ve kalıcılık kaybı doğrulandı. Makbuz `fa86938474e34449b731cdabdddcbbf6`, gözlem SHA-256 `3873F1BB1A251C86F9B2008B37118919A6177A518975169CD1C979D436F6E83E`. İlk yürütücü hatasından sonra bu ön kontrol, her okumada yeni Peer makbuzu üzerinden gerçekleştirildi.

**FAIL · Fiziksel 900 sn kararlı yüksek yük.** `effc5a72e0c14b58946c060a7eeb51b0`, host-only TCP4, 89 MiB/s hedefi. Gönderici 12.37.17 TSİ'de çalışmaya başladı, yaklaşık beş dakika sonra `NetworkStream.Write` socket zaman aşımıyla sonlandı. Peer ilk bind kaydını verdi, bağımsız son bayt makbuzu ve adaptör kapanış örneği oluşmadı. Platform günlüğünde koşu penceresinde yeni Peer heartbeat kesintisi, Windows Sistem günlüğünde incelenen ağ ve kaynak sağlayıcılarında eşleşen olay görülmedi. Soket kesintisinin kesin nedeni açık. 900 sn tamamlanmadı ve tam trafik doğruluğu, adaptör ve birleşik kaynak kabulü bu koşuyla kapanmadı.

Kısmi 304,675 sn ürün gözleminde PID 5952, `ready`, 1.220 IPC okuması, IPC p95 0,8251 ms, en büyük monotonik ara 253 ms ve sıfır ETW/FIFO/lifecycle/kalıcılık kaybı. 574.786 olay kabul edildi ve işlendi. Kuyruk p95 üst kovası 5 ms. Birikimli kuyruk tepesi 12.716 ve en uzun bekleme 31 ms, başlangıçtan değişmedi. Aynı 10 sn dilimlerine düşen iki kaynak okuyucusunun ham örnekleri korundu. 62 satırdan 31 dolu zaman dilimi değerlendirildi. En uzun UTC arası 10.132 ms, hizmet CPU ortalaması %0,1544, özel çalışma kümesi en fazla 77.377.536 bayt. Desktop/WebView2 süreçleri bu koşuda açık değildi. Kaynak baskısı örneklerinde sayfa çıkışı 0, en az 14.067 MiB boş fiziksel bellek ve yaklaşık 113,06 GiB boş disk. Gözlem SHA-256 `29609782B21C506C40DDAA111A49717DF9FB5B2F3B03A8ACD1FFE4EB8B60BB95`, kaynak SHA-256 `C7A0C572E156DD4721912D3C5076F04DE569BE2C79D98633732717AE42AA5592`.

**PASS · SQLite ve ortam geri dönüşü.** Fiziksel hizmet aynı LocalService neslinde, 10 Aralık 12.01.02 TSİ'den beri PID 5952. Yalnız salt okunur SQLite denetimi `integrity_check` sonucunu ve 26.984.448 bayt DB+WAL boyutunu doğruladı. SHA-256 `5A579E32D2651803A44699FD288B4CCAC0CA11C629DFF7D1559C74ECDD3839A9`. Test konuğunun kurulum sonrası veri koruması, 16 özgün dosyanın boyut ve SHA-256 eşliğiyle doğrulandı. Envanter `7F195A33901A0FB66E7B5071FDAFC18F06B687582F215997680808A6BA5C685D`, geri yükleme makbuzu `0E5A4CCA37C5AF1877ED2CAFBC192591DAA9EBCF3502FDCFBB2144C745F55776`. Peer test adresleri, firewall kuralı, port süreçleri, geçici paylaşım ve host IPv6 kaldırıldı. İki konuk normal kapandı. Peer'in geçici ikinci NIC'i tekrar kapalı, özgün disk, snapshot ve iç ağ bilgileri ile 8/4 GiB yapılandırması eşleşti. Temizlik SHA-256 `B6C6B4A63CF061D463D103E43C6A7614BBF84B46BE602E91714048126357AA00`. Fiziksel kurulum ve hizmet yaşam döngüsü bu çalışma sırasında değiştirilmedi. Ham dosyalar Git dışında.

**PASS · Yerel yük regresyonları.** 49 hedefli .NET atıf, trafik ve kalıcılık testi geçti. Deterministik gerçek kuyruk fixture'ında 100 ms ve 500 ms tüketici beklemesi, sıfır erken tüketim ve ölçülen en uzun beklemeyle doğrulandı. 15.850 girdinin 15.360'ı işlendi, 490 kontrollü ret doğru sayıldı. Bu, tasarlanmış taşma vakasıdır. Gerçek SQLite yazıcısıyla 250 ms, 2 sn ve 5 sn gecikme vakaları geçti. Üretim kaynak ve paket baytları değiştirilmedi.

**BLOCKED · Tarihsel FIFO kök nedenleri.** Önceki fiziksel koşudaki 490 olay için 15.360 admission tepesine ulaşıldığı ve 380–390. saniye arasında 78.983 olayın kabul edilip tüketildiği biliniyor. Saniye altı tetikleyici kanıtı bulunmuyor. 17.767 sayaç değeri eski PID 5740 neslinde birikmişti ve hangi trafik aralığında oluştuğu bilinmiyor. Yeni gözlemlerdeki zaman ilişkileri eski kayıpları ETW callback kümelenmesine, Windows tüketici planlamasına, 512'lik batch işlemine, 2 ms coalescing, 20 ms kimlik retry, PID çözümleme, snapshot kilidi veya SQLite gecikmesine kesin olarak bağlamıyor. Fixture sonucu bu boşluğu kapatmaz. Eşik ve kapasite değişmedi.

**Açık kalan kapsam.** Dört protokol ve adres ailesi için 1/10/25 MiB/s, her yön için beş dakika, tüm paket/olay profilleri, %60 ve %85 genişletilmiş konuk vakaları, birleşik uzun UI yanıtı ve üretim yolunun zaman ilişkili native callback/tüketici ayrıştırması tamamlanmadı. Mevcut kısa çift yön, burst ve geç TCP kanıtı kendi kapsamıyla korunur. Gerçek uyku/devam ve runtime bulunmayan offline Windows ayrı **BLOCKED**, SmartScreen **NOT RUN**, 24 saat soak **DEFERRED**. Üretim **BLOCKED**.

### TCP ve UDP6 kesintilerinin iki uçlu tanılaması

11 Aralık 2026 TSİ, kaynak `f1c0b52`, mühürlü aday `27309dbfacc9f60ff403e5be18ae699f63cc620e`. Ürün ve paket baytları değişmedi. Deneylerde var olan timeout ve tampon değerleri korundu. Socket fixture'ı her iki uçta monotonik süreyi, UTC'yi, tamamlanan byte/işlem sayılarını, etkin socket çağrısı ve beklemesini, native hata kodlarını, işlem CPU ve belleğini ve arayüz sayaçlarını kaydetti. TCP'de ayrıca Windows socket başına pencere, uçuş hâlindeki byte, RTT ve retransmission bilgisi kaydedildi. Ham kayıtlar ve çalıştırılan tanılama fixture'ları Git dışında.

**FAIL · Kısa UDP6 tanılamasında teslim farkı.** Test → Peer, 5,000 sn, 10 MiB/s hedefinde 9,984 MiB/s. Gönderici 43.621 datagramı kabul etti, alıcı 43.606 farklı datagram gördü. 15 eksik, kopya ve sıra bozulması 0. Göndericide 65.536 bayt send buffer, alıcıda 4.194.304 bayt receive buffer. Göndericinin en uzun ölçülen tamamlanmış çağrısı 2,048 ms, alıcınınki 206,745 ms. İki adaptör de `Up`, gözlenen NIC discard ve error sayaçları sıfırdı. Bu veriler socket API'sinin başarılı dönüşüyle alıcı teslimi arasında kayıp olduğunu gösterir. Hangi ağ katmanında gerçekleştiği ve önceki tampon hatasıyla ilişkisi açık. İki uçlu SHA-256 değerleri `03EEC4625363D2BD65CFBBDD448EDA7A5170A2D5D23510A9FC6D72CEFB4B88DB` ve `BFA805F1D502503BE097F3C140912E170F94C43C921F97ECF2189C811D974668`.

**PASS · Kısa UDP6 socket kontrolü.** Aynı 10 MiB/s hedefi ve aynı tamponlarla tanılama kapalı koşuda 5,003 sn boyunca 9,974 MiB/s, 43.600/43.600 datagram ve 52.320.000 bayt birebir eşleşti. Önceki socket tampon hatası iki yeni koşuda da yeniden oluşmadı. Bu karşılaştırma yalnız 8/4 GiB iki konuk arasındaki socket yolunu kapsar. Konuk üretim hizmeti kurulmadığından burada güncel ETW/FIFO ve birleşik ürün kabulü **NOT RUN**. Alıcı makbuzu SHA-256 `F0B15149EB5E5EC6C39376A074FA1BE99435F50C4F898CA4C9DDCE7A734266EE`.

**PASS · Fiziksel TCP ön kontrolü.** `6449ac13279b4b989bf6273bde7b063d`, 5,001 sn ve 88,994 MiB/s. Host socket, Peer socket ve ETW 466.681.856 baytta eşleşti. Aynı arayüz ve yön için Windows/IPC adaptör aralığı eşleşti. IPC p95 1,0626 ms, ETW/FIFO/lifecycle/kalıcılık kaybı 0. Gözlem SHA-256 `F27A0297040746FB802F7684B5A5E9C00FEA02E7C249771C175277FB5F5B6E22`.

**FAIL · Fiziksel 325 sn TCP tanılaması.** `c431140bf57c4034a22a8421858291e4`, 89 MiB/s hedefi. Host yazıcısı 175,602 sn'de Winsock `10060` ile sonlandı. Son tamamlanmış yazım sayacı 16.094.003.200 bayt, Peer'in son tamamlanmış okuması 16.085.549.056 bayt. Bu iki sayı kısmi ilerlemedir ve kapanış makbuzu oluşmadı. Göndericinin son yazımı 3.006 ms boyunca ilerlemedi. Son örnekte 1.852.912 bayt ACK bekliyor, gönderim penceresi 2.096.896 bayt olarak açık, retransmission toplamı 26.041.317 bayt ve iki timeout epizodu. Host örneklemesi en fazla 254 ms aralıkla sürdü. Peer okuma ilerlemesi ve socket örnekleri aynı bağlantı yaşı civarında durdu. Host ve Peer UTC etiketleri tek başına karşılaştırılmadı. GuestControl ölçümü saatler arasında saniyeler düzeyinde fark gösterdi. İki uç socket monotonik süreleri ve host VirtualBox günlüğü kullanıldı. Host/Peer socket günlükleri SHA-256 `CCD4664C55ABC14CE68EBC4E4311FE2DA45E3C3337E3547A50A96DB5EF22E15A` / `D13C80F424A518A2BBA7779C347812ABCFF66AA536AE30A46C8F052B69453F80`.

**Doğrulanan TCP kesinti koşulu.** 11 Aralık VirtualBox günlüğü Peer'de 71,738 sn sanal zaman geriliği ve 73,129 sn heartbeat kesintisi bildiriyor. Host log saati ile hesaplanan pencere 16.57.56,834–16.59.09,963 TSİ. Gönderici yazımı yaklaşık 16.57.58,201'de beklemeye girdi ve 16.58.01,207'de timeout oldu. Peer heartbeat boşluğu, açık alım penceresine rağmen ACK ve alıcı ilerlemesinin durduğu süreyi kapsıyor. 10 Aralık'taki önceki 900 sn denemesinin döndürülmüş VirtualBox kaydı da 12.42.18,093–12.42.24,707 TSİ arasında 6,614 sn Peer heartbeat boşluğu gösteriyor. Önceki FAIL makbuzu 12.42.21,686'da yazıldı. Önceki raporda yeni kesinti görülmediği kaydı dar log filtresine dayanıyordu. Arşivdeki gerçek `vmmDevHeartbeatFlatlinedTimer` kaydı burada doğrulandı. Bu iki deneydeki doğrudan koşul Peer konuk yürütmesinin ve alıcı ilerlemesinin kesintiye uğramasıdır. VM yürütme gecikmesini başlatan host, hipervizör veya konuk etkeni henüz ayrıştırılmadı. VirtualBox kayıtları SHA-256 `AE3B2CD2BBA3D2EEE211CB5C57C15BF779041E5CF5347D4AB7277309E61AA9D3` / `CDE1D302190C2FCDDD060C9FC68F8EE05D1281E6786D035C9696A58607271661`. Önceki UDP6 koşusunun zaman penceresinde aynı örüntüyü doğrulayan konuk heartbeat kaydı bulunmadı.

**PASS · Kesintiye kadarki ürün ölçümleri.** 176,678 sn pencere, 708 IPC okuması, p95 0,7687 ms ve en uzun monotonik ara 251 ms. PID 6104, atıf `ready`, 248.835 kabul ve aynı sayıda tüketim, ETW/FIFO/lifecycle/kalıcılık kaybı 0. Birikimli tepe 12.380 ve en uzun kuyruk beklemesi 32 ms değişmedi, fark histogramında p95 üst kovası 5 ms. Kısmi aralıkta Windows/IPC adaptör sayaç farkları 28.714.658 RX ve 16.866.063.817 TX bayt için eşleşti. Hizmet ortalama CPU %0,1407, tepe çalışma kümesi 81.846.272 bayt ve host sayfa çıkışı 0. Peer kaynak örneklemesi de kesintide durakladı. Desktop/WebView2 açık değildi. Gözlem `61616542C4FA02A99B7034406572AFE398EEB8F24D9CFFD9582AA408E95CD21B`, adaptör kapanışı `07D5BD48D49C1069807843259F4DA2081BC3BBA15C264485C9C0241A93AC3739`.

**BLOCKED · Kalan kabul ve tarihsel kayıplar.** İki TCP denemesindeki VM kesintisi koşulu doğrulandı. Kararlı bağımsız Peer ve eski UDP6 tampon hatası için yeniden üretilebilir neden veya ayırıcı alıcı/sürücü kanıtı gerekiyor. Görülen 15 UDP6 kaybı için NIC ile UDP teslimi arasındaki katman ayrımı açık. 900 sn yeni resmî koşu, 300 sn eksik profiller, birleşik Desktop/WebView2, bu yük altındaki Dashboard ve yeni SQLite bütünlük kapanışı **NOT RUN**. 10 Aralık SQLite ve resmî 600/1.800 sn ile Dashboard PASS kayıtları korunur. 490 ve 17.767 FIFO kaybı yine oluşmadı. Bu çalışmada yalnız mühürlü adayın sunduğu toplu sayaçlar okundu. Callback kümelenmesi, identity retry, coalescing ve kilitlerin geçmişteki saniye altı etkisi ayrıştırılamadı. Ürün, kapasite, timeout ve eşik değişmedi. Soak **DEFERRED** ve üretim **BLOCKED**.

**PASS · Regresyon ve ortam geri dönüşü.** 49 .NET servis, atıf ve kalıcılık testi geçti. Konuk ürün kurulumu, SQLite veya kullanıcı verisine yazma yapılmadı. Fiziksel WireVanta hizmeti ve kurulumuna dokunulmadı. Konuk TCP kuralı, adresler, test dinleyicisi, geçici paylaşım ve host IPv6 kaldırıldı. VirtualBox kapanış kilidi açıldıktan sonra ikinci Peer NIC'i başlangıçtaki kapalı duruma döndü. 8/4 GiB VM'ler normal kapalı, Peer disk ve ağ kimlikleri başlangıçla eş. Makbuz SHA-256 `9DC8DCFA67D5DF783CD215B2B1BDB04696C7641CE7E399A1B18D38D35FCC7D97`.

### Peer kararlılığı ve UDP6 teslim ayrımı

11 Aralık 2026, koşu `3cd07d9dbfaa4827ab7aa7781d986d63`. Mühürlü `27309db` ve sekiz paket dosyası yeniden hash doğrulamasından geçti. Aday manifestinin SHA-256 değeri `F19526FCD1914582FA525690C230CBB4262EC6C7BFA38D37EC80566A15EC9A5B`. Ürün binary'leri ve IPC değişmedi. Ölçüm iki konuğun mevcut izole iç ağında yapıldı. İki konukta da WireVanta hizmeti kurulu değildi. Bu bölümün sonuçları ortam ve socket tanılamasıdır. Önceki resmî idle, Dashboard p95 ve 1.800 sn normal yük PASS kayıtları korunur.

**VirtualBox ve Windows.** VirtualBox `7.2.14r174565`, Windows 11 yapı `26300`, Test 8 GiB/4 vCPU ve Peer 4 GiB/2 vCPU. Fiziksel hostta hypervisor ve VBS çalışıyordu. [Windows bileşen sorgusu](https://learn.microsoft.com/en-us/windows/win32/cimwin32prov/win32-optionalfeature) Hyper-V ve VirtualMachinePlatform etkin, HypervisorPlatform bileşeni devre dışı gösterdi. VirtualBox çalışma günlüğünde ayrı olarak NEM, WHv yetenekleri, `Snail execution mode` ve `VMEmt` halt yöntemi `global1` kaydedildi. Peer'in Intel PRO/1000 MT sanal NIC'i 1 Gbps, sürücüsü `8.4.13.0`. CBS, Windows Update ve bekleyen dosya yeniden adlandırma denetimlerinde yeniden başlatma işareti yoktu. İncelenen olaylarda yeni bir disk/NIC arızası veya yeniden başlatma kaydı görülmedi. Önceki iki TCP zaman aşımı Peer heartbeat boşluklarıyla eşleşmeye devam ediyor. Başka bir arşivde konuk açılışında da 15 saniyelik heartbeat boşluğu var. NEM, VBS, belirli EMT/vCPU gecikmesi veya konuk işlemi için nedensellik kanıtı yok.

**Üründen bağımsız süreklilik.** 61,026 sn host boşta ön kontrolünde Peer 241 heartbeat örneği verdi, en büyük monotonik aralık 275 ms. 20,010 sn TCP4 kontrolünde 0,999 MiB/s ve iki uçta 20.971.520 bayt doğrulandı. Gönderici ve alıcının ilerleme kayıtları arasındaki en büyük aralık 1.065 ve 1.066 ms. Yaklaşık 220 sn gözlem boyunca host 879, Peer 864 heartbeat örneği verdi. Monotonik p95/tepe hostta 251/296 ms, Peer'de 265/846 ms. Yeni VirtualBox heartbeat uyarısı veya sanal zaman geriliği kaydı yok. UTC ve Stopwatch örnekleri iki uçta ayrı tutuldu. Konuk UTC süresi kendi monotonik süresinden yaklaşık 2,963 sn ayrıştı. GuestControl istek/yanıtı host monotonik saatiyle çevrelendi. Bu aralıklar olay pencerelerinin kıyaslanmasını destekler, iki saat arasında milisaniye kesinliği sağlamaz.

**Kaynaklar ve ölçüm etkisi.** Başlangıçta 19.422 MiB host kullanılabilir RAM ve 109.516.091.392 bayt C: boşluğu vardı. Örneklenen en düşük kullanılabilir RAM host/Peer için 8.515/2.515 MiB, tepe commit 31.476.613.120/1.457.246.208 bayt, tepe disk işlem gecikmesi 0,706/0,974 ms, disk kuyruğu 1/0. İki uçta örneklenen page-out sıfır. Host CPU en fazla %51 ve işlemci kuyruğu 1, Peer %100 ve kuyruk 6. TCP sırasında Peer örnekleri %90–95, UDP sırasında iki örnek %100. Seyrek kaynak kontrolünde periyodik CIM kullanmadan, akışlı ve yalnız son çıktı kullanan yaklaşık 40'ar sn gözlemlerde konuk CPU ortalaması sırasıyla %69,68 ve %76,72 oldu. Standart hesapla CPU süresi okunabilen işlemler içinde VBoxService 15,203 ve 14,438 CPU saniyesi ile baştaydı. Son çıktılı heartbeat'in en büyük aralığı 411 ms. Bu iki örnek, canlı çıktı aktarımının tek başına yüksek kullanımın açıklaması olduğunu desteklemiyor. İki gözlemde de GuestControl etkin kaldı. Önceki 6,614 ve 73,129 sn kesintilerin tetikleyicisi açık.

**UDP6 A/B/B/A.** Aynı hedef 10 MiB/s, aynı beş saniye, aynı socket varsayılanları ve alıcı 4 MiB tamponu / 1.000 ms okuma zaman aşımı ile çalışıldı. A yalnız başlangıç/bitiş Windows UDP ve NIC sayaçlarını kaydetti. B ek olarak 250 ms periyodik socket ve adaptör gözlemi yaptı. Uygulama sıraları ve bağımsız son makbuzlar karşılaştırıldı.

| Koşu | Gönderim / benzersiz teslim | Hız | Socket kararı |
|---|---:|---:|---|
| A1 | 43.628 / 43.613 | 9,986 MiB/s | FAIL · İlk 15 sıra, 0–14, eksik |
| B1 | 43.608 / 43.608 | 9,981 MiB/s | PASS · Kısa teslim |
| B2 | 43.335 / 43.335 | 9,917 MiB/s | PASS · Kısa teslim |
| A2 | 40.235 / 40.235 | 9,209 MiB/s | PASS · Kısa teslim. Hedef hız sürdürülemedi |

A1'de gönderici Windows UDP çıkışı 43.631 artarak tüm başarılı veri gönderimleri ve üç kapanış datagramıyla eşleşti. Alıcı UDP girişi 43.616 arttı ve alınan verilerle üç kapanış datagramına birebir eşleşti. Gönderici NIC unicast çıkışı ve alıcı NIC unicast girişi ikisi de 43.617 arttı. UDP hata/port yok ve NIC discard/error farkları iki uçta sıfır. Eksikler alıcı uygulamasının öncesindeydi. Sayaçlar UDP çıkışı ile ölçülen sanal NIC teslimi arasını işaret ediyor. A1 soğuk başlangıçtaki ilk aktarım olduğundan ilk sıraların kaybı [IPv6 komşu çözümleme kuyruğuyla](https://www.rfc-editor.org/rfc/rfc4861.html#section-7.2.2) uyumlu. Komşu durum geçişi ve paket düzeyi delil alınmadığından kesin neden açık. B1/B2'de örneklenen `Socket.Available` tepe değerleri 22.800/21.600 bayt. Bu socket'in bildirdiği örneklenmiş anlık bayttır. Kuyruğun mutlak maksimumunu, taşıma katmanındaki kesin kayıp yerini veya geçmiş tampon hatasının sebebini kanıtlamaz. Önceki 43.621/43.606 FAIL ve 43.600/43.600 kısa PASS korunur. Yeni örnekler tanılama ek yükünü tek başına açıklayıcı göstermiyor ve genel UDP6 kabulü sağlamıyor.

**Kabul kararı.** Kısa TCP socket ve heartbeat kontrolü geçti. Güvenilir yüksek yük ön kabulü Peer CPU baskısı, UDP6 başlangıç kaybı ve geçmiş çalışma kesintisinin açık kalması nedeniyle **BLOCKED**. Yeni fiziksel 900 sn, birleşik Desktop/WebView2 kaynakları ve bu yük altındaki Dashboard **NOT RUN**. Eksik 300 sn profilleri için konukta üretim LocalService kurulumu, doğrulanmış temiz veri ve geri yükleme ile konuk yönetici onayı gerekiyor. Socket-only sonuçlarla [Phase 15 matrisi](../phases/phase-15.md#güncel-üretim-kabul-matrisi) kapatılmadı. 490 ve 17.767 FIFO olayının kök nedeni **BLOCKED**. Bu koşuda üretim ETW/FIFO ve kalıcılık ölçümü yapılmadı. Uygun sonraki adım, ayrı ve kararlı bağımsız eş ya da aynı eşte GuestControl dışında önceden doğrulanmış düşük etkili konuk gözlemiyle zamanlama ve IPv6 komşuluk kanıtı almak. 24 saat soak **DEFERRED**. Üretim **BLOCKED**.

**Kanıt ve kapanış.** 36 yerel ham dosya hash doğrulaması, manifest SHA-256 `D804B4B80366B3D4CA8112F25A0DEF4E767FA7B91FFA5CE9EE7A3B63403128EF`. Ham kanıt Git dışında. Yerel Release trafik, atıf ve kalıcılık regresyonları 49/49 **PASS**. Bu koşunun SHA-256 ile belirlenen geçici konuk trafik dosyaları kaldırıldı. Her iki konukta test TCP/UDP dinleyicisi kalmadığı doğrulandı. İki konuk Windows üzerinden normal kapatıldı. 8/4 GiB RAM, vCPU, ağ, disk ve snapshot kimlikleri başlangıçla eşleşti. Host hizmeti, güvenlik ayarları, veri ve ağ yapılandırması değiştirilmedi.

### Kurulu LocalService ile 300 saniyelik düşük yük matrisi

11 Aralık 2026, kurulum koşusu `235e86c80d544742b10a694a66b55b18`. Mühürlü `27309db` MSI SHA-256 `B5C3009C8B26EFAF1CA6895D808B48EDBC1623659F1DDDBC8B1EEEC18D467E37`. WireVanta-Test 8 GiB, WireVanta-Peer 4 GiB ve önceden var olan izole iç ağ kullanıldı. Ana Windows'taki hizmet ve kullanıcı verilerine müdahale edilmedi. Onaylı işlem öncesi envanter 16 kalemde önceki boyut ve SHA-256 kaydıyla birebir eşleşti. Özgün ağaç aynı diskte benzersiz dizine alındı ve yerinde yeniden doğrulandı. Envanter SHA-256 `7F195A33901A0FB66E7B5071FDAFC18F06B687582F215997680808A6BA5C685D`.

MSI çıkışı 0, LocalService hesabı ve UNRESTRICTED hizmet SID'si doğrulandı. Backend TCP dinleyicisi 0. Üretim IPC 1.12 sağlık sorgusu, üyelik öncesinde standart kullanıcının ACL reddi ve üyelik sonrasında yeni etkileşimli Reader belirteci geçti. İlk ölçüm öncesinde `ready` atıf ve sıfır ETW/FIFO/lifecycle/kalıcılık kaybı doğrulandı. İlk fixture başlatma denemesi Unicode yol aktarımında trafik oluşmadan kesildi. Dosya aktarımı düzeltildikten sonra 5 saniyelik TCP socket makbuzları 5.242.880 baytta eşleşti.

| Profil | Socket gönderim / teslim | ETW atfı | CPU / RSS özel | IPC p95 / kuyruk p95 üst sınırı | Sonuç |
|---|---:|---:|---:|---:|---|
| TCP4 Test → Peer, 1 MiB/s, 300,002 sn | 314.572.800 / 314.572.800 B | 314.572.800 B | %0,360 / 79.171.584 B | 2,610 / 20 ms | PASS |
| UDP6 Test → Peer, 1 MiB/s, 300,011 sn | 314.572.800 / 314.554.800 B | 314.572.872 B | %0,380 / 74.039.296 B | 3,655 / 20 ms | FAIL · 15 datagram eksik |

Her iki koşuda dört kayıp sayacı sıfır, Windows/IPC adaptör sayaçları eş ve ETW atfı `ready`. TCP4 adaptör çıkışı 315.097.346, UDP6 aynı gözlem aralığı ve adaptör GUID'sinde 330.808.862 bayt. UDP6 ETW çıkışına 72 bayt bitiş denetimi dahil. Servis örnek arası tepeleri 10.278 ve 10.251 ms. Peer monotonik gözlem arası tepeleri 302 ve 2.506 ms. PID 0 yön baytları 70.266 / 20.813. Ölçülen fixture işleminin yön baytları, TCP gönderiminin tamamını ve UDP gönderimiyle bitiş denetimini ayrı olarak karşılıyor.

UDP6'nın iki ucunda IPv6 komşu kaydı başlangıçta yoktu. Bitişte göndericide `Reachable`, Peer'de `Stale` görüldü. 262.144 veri datagramının 262.129'u teslim edildi. İlk 15 sıra (0–14) eksikti, yinelenen ve sırası bozulan datagram yok. Gönderici UDP çıkışı 262.147, alıcı UDP girişi 262.132 arttı. Bunlar başarılı veri gönderimi/teslimi ve üç bitiş datagramıyla eşleşiyor. İki NIC unicast aralığı 262.152 ve hata/discard artışı sıfır. Kayıp, daha önceki soğuk UDP6 koşusuyla aynı sırada yeniden görüldü. Bulgular komşu keşfi sırasında gönderici tarafındaki bekleme aralığıyla uyumlu. İlk paketlerin ağ katmanı kaydı alınmadığından kesin kayıp noktası açık.

TCP4 ve UDP6 ham kanıt manifesti SHA-256 sırasıyla `83EB73A2D010642C663CBFF4B794026DF7B892E0AB362DBC1299CD5E8C279A26` ve `0A6FF14B314DF6070B760B08E2AFF731630E311B691C01AD2ACFE9CDB9A32CE5`. İlk TCP4 koşusunda host çalıştırıcısı alt süreç çıkış kodlarını tutamadı. Bağımsız iki son socket makbuzu, IPC tamamlanma kaydı ve 300,002 sn gönderen süresi korundu. Sonraki UDP6 koşusunda üç alt süreç çıkış kodu da sıfırdı. Teslim farkı nedeniyle UDP6 ürün profili FAIL. Ham veriler Git dışında.

TCP4 Peer → Test, 1 MiB/s **BLOCKED**. Son kısmi gönderici/alıcı ilerlemesi 124,013/124,058 sn ve 130.088.960/130.154.496 bayt. Bunlar farklı anların ara sayaçları. Son makbuz oluşmadı. VirtualBox Test günlüğü ACPI kapatma sinyali ve 19.23.03 TSİ'de kapanışı gösteriyor. Aynı Test oturumunda 67,355 sn heartbeat boşluğu ve 67,331 sn sanal zaman geriliği de kayıtlı. Konuk kapanışı seri çalıştırıcıyı kesti. Peer daha sonra `Saved` durumundaydı. Peer'in döngü dışındaki logunda ek heartbeat boşlukları ve sanal zaman geriliği bulundu. Diğer 13 adet 1/10 MiB/s profil **NOT RUN**. Tarihsel 490 ve 17.767 FIFO olayının nedeni açık. 900 sn fiziksel yüksek yük ön koşulu **BLOCKED**. Resmî 600 sn idle, Dashboard p95 ve 1.800 sn normal yük **PASS**. 24 saat soak **DEFERRED**.

12 Aralık kapanışı. Test yeniden açıldığında önceki ayırma makbuzu ve geçici kurulum doğrulandı. Konuk UAC sonrasında MSI kaldırımı çıkış kodu 0 verdi, test verisi ayrı dizine alındı ve geçici Readers durumu geri çevrildi. Özgün dizinin 16 kalemi boyut ve SHA-256 eşliğiyle geri geldi. Geri yükleme makbuzu SHA-256 `53032E73B22142173147233ED090FE04A52CC9E06EE45094358781220CE1A5D8`. Test hizmeti ve dinleyicisi kapanmış, test paylaşımı ayrılmış ve Test konuğu özgün 8 GiB yapılandırmasıyla normal kapatılmış olarak doğrulandı.

Kesilen ters TCP4 koşusunun kısmi kanıt manifesti SHA-256 `3C817175470CF70397DDA3A76CDF9F0846E711F0DFE65C7F07E9CA15E16A3CB3`. Trafik, atıf ve kalıcılık odaklı yerel Release regresyonları 49/49 **PASS**. Sonraki kabul koşusu için iki konukta kesintisiz çalışma ve yeniden doğrulanmış üretim hizmeti/Reader oturumu gerekiyor. Önce düşük yükte açık profiller ve iki uçlu UDP6 komşuluk kanıtı ele alınır.

Test'te SHA-256 ile tanımlı dört geçici aktarım dosyası kaldırıldı ve test portunda dinleyici kalmadı. Peer'in kayıtlı oturumu yalnız temizlik için sürdürülmeye çalışıldı. Guest Additions oturumu başlatamadı ve konuk ACPI kapatma isteğine yanıt vermedi. Peer özgün 4 GiB ve NIC ayarlarıyla yeniden `Saved` durumuna alındı. Peer'deki geçici fixture dosyalarının temizliği doğrulanamadı. Koşu için host veya konuk ağ ve firewall ayarı eklenmedi.

### Test ortamı kararlılığı ve UDP6 başlangıç kaybı

12 Aralık 2026, salt okunur inceleme `9eb9792d7ca948ad85bc34f566246f17`, başlangıç `b96a4b3597d1d6b5814dfdd9613eb1eb0d134a65`. Yerel HEAD, izleme dalı ve gerçek origin aynı. Mühürlü `27309db` adayının sekiz paket dosyası boyut ve SHA-256 eşliğinde. VirtualBox `7.2.14r174565`, Guest Additions kayıtları iki konukta `7.2.14`. Test kapalı, Peer `Saved`. Mevcut 8/4 GiB RAM, 4/2 vCPU, sistem diskleri, Test'in aktif snapshot'ı ve NIC alanları önceki kayıtla eşleşti. Test NAT ve izole iç ağa, Peer yalnız izole iç ağa bağlı. İki sistem diski 80 GiB kapasiteli fark VDI'ları. Test ve Peer etkin fark dosyaları sırasıyla 27.752 ve 28.412 MiB. Peer'in kayıtlı bellek durum dosyası 1.914.704.612 bayt. Test'in 16 kalemlik geri yükleme makbuzu önceki koşuda doğrulandı.

Fiziksel hostta 20.311 MiB kullanılabilir RAM, 20.246.880.256/76.295.819.264 bayt commit, %2 anlık CPU, saniyede sıfır page-in/page-out ve 211.733.667.840 bayt C: boşluğu ölçüldü. Hostta hypervisor ve VBS çalışıyor. Hyper-V ve VirtualMachinePlatform etkin, HypervisorPlatform isteğe bağlı bileşeni devre dışı. VirtualBox günlükleri NEM ve WHv yeteneklerini ayrıca gösteriyor. Yalnız hostta doğrulanan çıktı tamponlu örnekleyicide 60,132 sn süre, 268 ms en uzun monotonik aralık ve uç örneklerde sıfır page-out kaydedildi.

| Ayrı zaman çizelgesi | Gözlem | Kanıt sınırı |
|---|---|---|
| Peer, 10 Aralık 12.42 TSİ | 6,614 sn heartbeat boşluğu, tarihsel fiziksel yüksek yük yazma zaman aşımı aynı pencere içinde | Hangi kaynak ya da planlama gecikmesinin başlattığı açık |
| Peer, 11 Aralık 16.57–16.59 TSİ | 73,129 sn heartbeat boşluğu ve 71,738 sn sanal zaman geriliği. Socket ACK ve alıcı ilerlemesi kesildi | İki ölçü farklı sayaçlardan geliyor. NEM/VBS, host veya konuk planlaması, Guest Additions ve disk baskısı arasında ayrım yapılamadı |
| Test, 11 Aralık yaklaşık 19.00.13 TSİ | 67,355 sn heartbeat boşluğu ve 67,331 sn sanal zaman geriliği | Yaklaşık 23 dakika sonraki ACPI kapanışıyla nedensel bağ kurulamadı |
| Test, 11 Aralık yaklaşık 19.22.54–19.23.03 TSİ | Önce duraklatma ve devam. VirtualBox GUI günlüğünde `Request for close-action to shut down VM`, hemen ardından `Sending ACPI shutdown signal`. GuestControl oturumlarının sonlanması sinyalden sonra | ACPI yolunun VirtualBox GUI olduğu doğrulandı. GUI isteğini kimin veya hangi sürecin başlattığı **UNKNOWN** |

Ters TCP4 çalıştırıcısının 390 saniyelik bekleme sınırı ve `finally` yolu mevcut kaynakta alt süreç bekleme, günlük ve hash toplama içeriyor. Seri koşucu profil ve karar dosyalarını yönetiyor. Ayrı elevated worker MSI/Readers ve dizin geri yükleme dallarına sahip. İncelenen koşu yollarında ACPI çağrısı yok. Windows içinde `shutdown.exe` çağıran ayrı kapanış aracı mevcut. Bu aracın kesinti anında çalıştığını gösteren kayıt yok. Erişilebilen host Sistem/Uygulama olaylarında ilgili pencerelerde bir güç, disk veya çökme olayı bulunmadı. Host PowerShell olayları ve iki komut geçmişinde bu kapanışa bağlanan ACPI komutu bulunmadı. Security 4688 kaydına mevcut kimlikle erişilemedi. Döndürülmüş VBoxSVC kaydı bir çağıran göstermedi. Konuklar çevrimdışı olduğu için canlı konuk Sistem/Uygulama olayları toplanmadı. Ürün veya izlenen test otomasyonu dosyalarında bir düzeltme yapılmadı.

Önceki kaynak kayıtlarında Peer CPU tepesi %100, disk kuyruğu sıfır, tepe disk işlem gecikmesi 0,974 ms ve örneklenen page-out sıfır. Seyrek akışlı ve son çıktılı gözlemlerde VBoxService 15,203 ve 14,438 CPU saniyesi kullandı. Yük ve I/O gözlemleri ilgili kesintilerin tamamını kapsamıyor. Mevcut host kapasitesi, kesinti anındaki planlama veya kaynak baskısını ölçmüyor. 490 ve 17.767 FIFO olayının nedeni açık.

Peer'in Saved durumunu olduğu gibi saklamak mevcut oturum belleğini korur. Olağan konsol sürdürmesi aynı bellek/disk oturumunu yeniden açabilir ve Windows yanıt verirse normal kapanışa izin verir. Önceki sürdürmede GuestControl ve konuk kapanışı doğrulanamadı. Zorla güç kesme ve Saved durumunu atma oturum belleğini kaybettirir. Snapshot geri dönüşü konuk disk görünümünü değiştirebilir. Olağan sürdürme ve yalnız bilinen geçici fixture yollarında SHA-256 eşliğinde temizlik için ayrı kullanıcı onayı istendi. Konukta dosyaların güncel varlığı **NOT RUN**. Önceki host fixture aktarım listesinde iki SHA-256 kimliği var.

İki konuk 60 sn boşta ve bağımsız TCP4 1 MiB/s 300 sn kontrolleri **NOT RUN**. Yeni UDP6 soğuk/hazırlıklı karşılaştırma **NOT RUN**. Önceki 43.621/43.606, A1 43.628/43.613 ve 300 sn 262.144/262.129 teslim kayıtları korunuyor. A1 ve 300 sn koşularında 0–14 eksik. Son koşuda komşuluk başlangıçta yok ve ürün kayıp sayaçları sıfır. Sayaçlar kaybı başarılı gönderici UDP çağrısı/UDP sayaç artışı ile ölçülen NIC teslimi arasına daraltıyor. Komşu çözümlemesi olası. İki uçta NS/NA zamanlaması ve ilk datagramların ağ katmanı gözlemi olmadan kesin nokta açık. Önceki socket tampon hatasının nedeni de açık.

Bu kapılar açık olduğundan yeni LocalService matrisi **BLOCKED**. Alternatif bağımsız eş, en az mevcut Peer'in 2 vCPU/4 GiB kapasitesine denk, izole çift yığın bağlantılı, konuk/işletim sistemi logları ve bağımsız socket makbuzları alınabilen bir Windows ortamı olabilir. 900 sn fiziksel yükün ayrı referans gereksinimleri geçerli. Phase 15 durumları 2 PASS, 1 FAIL, 1 BLOCKED, 20 NOT RUN. Resmî 600 sn idle, Dashboard ve 1.800 sn normal yük PASS. Üretim **BLOCKED**, 24 saat soak **DEFERRED**.

Ham kanıt yerel 21 dosyalık SHA-256 manifestinde. Manifest SHA-256 `19765765EF16AC8C4768E771713CA4CE0B5F5B5338D18EE3057AFF553E0413A8`. [Oracle VirtualBox konuk durumları ve ACPI kılavuzu](https://docs.oracle.com/en/virtualization/virtualbox/7.2/user/working-with-vms.html)

### Onaylı Peer Saved oturumu kurtarma denemesi

12 Aralık 2026, koşu `f38b8c5508274f23ab817d0b2c743128`, başlangıç `47ed53fa64b34fb7283041c5691b9d8b258361e5`. Host ön kontrolü 19.442 MiB kullanılabilir RAM ve sıfır page-out gösterdi. Peer, kullanıcının onayıyla mevcut Saved oturumundan VirtualBox'ın olağan GUI yöntemiyle bir kez sürdürüldü. VirtualBox durumu Running ve Guest Additions sürüm alanı 7.2.14 olarak okundu. Guest Additions sürüm alanı son kaydı gösterir. Güncel konuk yanıtını doğrulamak için konsol ve GuestControl ayrıca denetlendi.

Konsol penceresi açıktı ancak Windows görüntüsü yoktu. VirtualBox ekranı 0×0 olarak raporladı ve konsolda makine uyarıları görüldü. Windows masaüstü veya oturum açma ekranı gözlenemedi. GuestControl, tek süre sınırlı denemede `starting` durumundan çıkamadı. Bu bulgular görsel ve komut kanallarında kurtarmanın doğrulanamadığını gösteriyor. Windows işletim sisteminin tamamının donduğu sonucuna varmak için konuk içi kanıt yok.

VirtualBox, Saved durumunu yüklerken `vmmdevLoadState: Guest has flatlined` ve son heartbeat'in kaydetmeden 5.999,756 sn önce olduğunu bildirdi. Bu süre kayıtlı durum içindeki geçmiş ölçüm. Sürdürme günlüğünde 140,110 sn ek sanal zaman geriliği ve 460,559 sn birikimli değer kaydedildi. Ayrıca konuk özellik servisi bir isteği `VERR_HGCM_SERVICE_NOT_FOUND` ile reddetti. Yeni bir konuk heartbeat dönüşü doğrulanmadı. Bu üç gözlem sürdürülen oturumun kullanılabilir hâle gelmediğini destekliyor. Önceki yürütme kesintilerinin kök nedenini, Windows çekirdeğinin durumunu ve ACPI isteğini başlatan kişi veya süreci belirlemiyor.

Peer oturumu VirtualBox ile yeniden Saved duruma alındı. Zorla durdurma, disk veya snapshot müdahalesi yapılmadı. Başlangıç ve kapanış VM kimlikleri, 8/4 GiB RAM, 4/2 vCPU, disk, snapshot ve NIC alanları eşleşti. Test kapalı kaldı. Test'in önceki 16 kalemlik özgün veri geri yükleme kanıtı geçerli. Peer içindeki eski fixture yolları ve hash'leri tekrar okunamadığı için fixture temizliği **BLOCKED** ve temizlik makbuzu yok. Bu denemede konuğa yeni fixture aktarılmadı.

İki konuklu 60 sn idle, bağımsız 300 sn TCP4 ve yeni UDP6 soğuk/hazırlıklı koşular **NOT RUN**. Peer kurtarma ön koşulu **BLOCKED**, sonraki LocalService kabulü **BLOCKED**. Önceki UDP6 teslim kaybı, bağımsız ve kararlı bir eş bulunduğunda diğer protokollerin testine tek başına engel oluşturmuyor. UDP6 ilk 15 datagramın kesin kayıp noktası ve tarihsel 490/17.767 FIFO olaylarının nedeni açık.

En düşük riskli sonraki seçenek, mevcut Peer oturumunu koruyarak ayrı bir Windows test eşi kullanmak. Mevcut Peer ölçüsünde en az 2 vCPU, 4 GiB RAM, çalışan konsol ve komut erişimi, mevcut izole test ağına yetkili IPv4/IPv6 bağlantısı ve iki uçtan bağımsız socket makbuzu gerekir. Yeni eş ve ağ bağlantısı ayrı kullanıcı onayına tabidir. Mevcut Peer'de Saved durumu atıp temiz açılış yapmak bellek oturumunu ve kaydedilmemiş konuk işini kaybettirir. Bu işlem ayrı açık yetki gerektirir. Ürün matrisinde 2 PASS, 1 FAIL, 1 BLOCKED ve 20 NOT RUN korunuyor. Üretim **BLOCKED**, soak **DEFERRED**.

Yerel ham kanıt manifesti SHA-256 `F0807C17A1DFED0938143E069CE85E10366B7D1F3D3F4D218128B761B3669AA5`. Ürün ve izlenen test otomasyonu değişmediğinden geniş regresyon paketi tekrarlanmadı. [Oracle VirtualBox kayıtlı durum ve kapanış seçenekleri](https://docs.oracle.com/en/virtualization/virtualbox/7.2/user/working-with-vms.html)

### Uçtan uca tamamlama denetimi ve Peer-02 kurulumu

13 Aralık 2026. 00–19 fazları ile tarihsel ve güncel kabul bağımlılıkları [merkezi tamamlama matrisine](../completion-matrix.md) işlendi. Başlangıçta `131c97f` yerel HEAD ve uzak main eşleşti, GitHub açık issue listesi boştu. 24 saat soak yeniden yetkili ve **NOT RUN**. Önceki resmî süreli PASS kayıtları ve Phase 15 profilleri korunuyor.

Mühürlü `27309db` için paket metadata, yedi manifest girdisi, sekiz mühür dosyası, 158 bileşenli SBOM, gömülü MSI eşliği ve MSI başlangıç kısayolu doğrulandı. Burn, MSI, Desktop ve Service `NotSigned`. npm üretim bağımlılıkları ve çözümdeki 15 projeyi kapsayan doğrudan/geçişli NuGet açık taraması sıfır bulgu bildirdi. Bu denetim kurulu sistem, SmartScreen ve gerçek offline kurulum kanıtı sağlamaz.

İlk kalıcı VM oluşturma komutu otomatik izin incelemesinde açık yapılandırma onayı gerekçesiyle reddedildi. Kullanıcı doğrudan yetkiyi verdikten sonra sadece `WireVanta-Peer-02` oluşturuldu. 4 GiB, 2 vCPU, 80 GiB dinamik VDI, UEFI, TPM 2.0 ve yalnız `WireVanta-Lab` iç ağı ayarlandı. Oracle platform anahtarı ve Microsoft imzaları yüklendi, Secure Boot komutu başarılı. Çalışan VM'de NVRAM okuma komutu kilit nedeniyle sonuç vermedi. İşletim sistemi içinden son doğrulama kurulum sonrasına açık. Yerel Windows 11 x64 ISO'su 26300.9457 olarak tanındı. Yerleşik otomatik şablondaki Windows denetimlerini atlayan ayarlar kullanılmadan standart Setup'ta Pro seçildi ve lisans koşulları ekranına ulaşıldı. Bu ayrı konuk için Windows kullanım hakkı ve koşul onayı açık. Test kapalı, ilk Peer Saved ve diğer VM ayarları korunuyor.

Yerel donanım ve kurulum kanıt manifesti SHA-256 `4513C4E8389C7DE17DA2C692F7127744AFC64FD478D747F104A5B7E61EFF9D17`. Peer-02 işletim sistemi, Guest Additions, çift yığın ve 60/300 sn bağımsız doğrulamalar henüz tamamlanmadı. Üretim **BLOCKED**.

### 13 Aralık 2026 — Peer-02 ilk oturum hazırlığı

Kullanıcı, Peer-02 için Windows kullanım hakkını ve lisans koşullarını doğruladı. Önceki lisans bekleme kaydı kapandı. ISO SHA-256 değeri merkezi matrisle eşleşti. Konuk ve disk kimlikleri doğrulandı. Standart Windows 11 Pro kurulumu Türkiye ve Türkçe Q seçimlerinden sonra internet gerektirdi. Kullanıcının yalnız kurulum için onayladığı geçici NAT ile güncelleme ve konuk yeniden başlatması gerçekleşti. Windows oturum açma seçenekleri ekranına ulaşıldı. Harici hesap oluşturulmadı. Konsol kanıtı SHA-256 `305F7C524AAD3BCEBD84B8ED0148C5717073B6C0AD47C7C8C9E3F51E1737C399`.

**PASS** — İlk oturum için geçici NAT kaldırıldı. Tek etkin kartın WireVanta-Lab iç ağına bağlı olduğu doğrulandı. Yerel hesapla Windows 11 Pro masaüstü açıldı. Konum, cihaz bulma, isteğe bağlı tanılama, yazma verisi ve kişiselleştirilmiş teklifler kapatıldı. İlk masaüstü kanıtı SHA-256 `3D048AA2AA35C5149F97F1393E602B29F038A87C522ECB42A9B4F03B11F540FB`. Oracle imzalı Guest Additions 7.2.14 kuruldu ve Windows üzerinden yeniden başlatıldı.

**PASS** — Mühürlü adayın SHA256SUMS.txt dosyasındaki yedi içerik ve dokuz yerel test betiği kayıtlı özetlerle eşleşti. Yerel ağ ön kontrolünün altı örneğinde geçerli yapı kabul edildi, NAT, ikinci etkin kart, Saved durumu, yanlış UUID ve farklı iç ağ reddedildi. Bunlar örnek girdilerle yapılan ön kontrol testleridir. Önceki iki TRX kaydında 208 ve 4 başarılı test doğrulandı. Başlangıç commit'i `4b00a6d` için GitHub CI ve CodeQL başarılı.

### 13 Aralık 2026 — İzole Peer-02 ile bağımsız kararlılık

**PASS** — Konuk UAC onayıyla Secure Boot ve TPM 2.0 hazır olarak doğrulandı. GuestControl, yönetici olmayan standart kullanıcıyla çalıştı. Peer-02 tek iç kart üzerinde varsayılan rotasız IPv4/IPv6 adresleri aldı. İki gelen trafik kuralı yalnız Test eşinden kabul betiğine ve ölçüm portuna açıldı. Test'in mevcut NAT kartının sanal kablosu koşu boyunca çıkarıldı. Test 8 GiB, Peer-02 4 GiB. Önceki Peer Saved oturumuna dokunulmadı. Yeni konukta WebView2 Runtime vardı.

**PASS** — İlk 60 saniyelik kayıtta işçilerin başlama farkı ortak süreyi kısalttı. İkinci koşuda üç sistemde 90 saniyelik kayıt alındı. Ortak pencere 82,344 sn. En uzun monoton örnek aralığı ana sistemde 256 ms, Test'te 279 ms, Peer-02'de 271 ms. Kanıt manifesti SHA-256 `77057F99ABE35917EF43F75CC05F09B2805FD0BEE6EC8E400B5ABBFE667B0A20`.

**PASS** — Ürün kurulu değilken iki uç bağımsız TCP4 makbuzunda 300,005 sn ve 1,000 MiB/s hedefinde 314.572.800 bayt eşleşti. Ortak izleme 355,603 sn. En uzun monoton aralıklar sırasıyla 255, 295 ve 305 ms. Son kullanılabilir bellek 5.449, 6.305 ve 1.768 MiB. Beş işçi çıkışı 0. Kanıt manifesti SHA-256 `E3AAC09E23B8096FE03CEC671FF64EF3169269B2C059C739B62952FC2D3EF6E7`.

**FAIL / PASS** — Ürün kurulu değilken 10 MiB/s kısa UDP6 tanısında iki komşu kaydı da başlangıçta yoktu. 43.615 veri datagramının ilk 15'i kayboldu. Göndericide UDP çıkışı 43.618, tekil hedefe NIC çıkışı 43.604 arttı. Alıcı NIC girişi de 43.604, UDP girişi 43.603 arttı. Üç kontrol datagramı bu sayaçlara dahildir. Hazır tekrarda gönderici komşusu Reachable, alıcı komşusu Stale idi. 43.680 veri datagramının tümü sıralı ve tekil ulaştı. İki sayaç katmanının toplu farkı, paket düzeyinde kesin nedeni kanıtlamaz. Hazır tekrar önceki 300 sn başarısızlığı kapatmaz. Soğuk ve hazır manifestler sırasıyla `3892B360FD4BA2C16F16FB2706F597E15B757622C08A3234A316D0661860E206` ve `0589B2F2BB59C38E17469DD8353FC94081CA9C9B0116E2FAC3873A88C4099087`.

**PASS** — Salt okunur paylaşım konuk oturumunda okunamadı ve kaldırıldı. GuestControl ile taşınan yerel medya tek tek doğrulandı. Özgün 16 kalem `7F195A33901A0FB66E7B5071FDAFC18F06B687582F215997680808A6BA5C685D` envanteriyle eşleşip ayrı dizine alındı. Mühürlü `27309db` MSI temiz kurulum kodu 0. LocalService, servis SID, TCP dinleyicisi bulunmaması, SQLite, IPC sağlık kontrolü, yayınlanan Başlat kısayolu, simge ve standart Readers üyeliği doğrulandı.

### 13 Aralık 2026 — Peer-02 ile 300 saniyelik kabul ve kapanış

[27 koşunun kararları, sayaçları ve SHA-256 kanıtları](phase-19-peer02.md) ile [güncel 24 hücre](../phases/phase-15.md) önceki tarihli durum özetlerini günceller. TCP4 üç hızda iki yönde geçti. UDP4 gönderim kaybı ve soğuk UDP6 kaybı açık. Kısa UDP yükleri arasında 6.816 FIFO reddi görüldü. Kontrollü muhasebe regresyonları 8/8 geçti. Kesin tetikleyici açık. Test konuğunda özgün 16 kalem doğrulandı, geçici erişimler kaldırıldı. 24 saat soak NOT RUN, üretim BLOCKED.

## FIFO tüketicisi ve yeniden kabul

14 Aralık 2026. **Önceki aday** `27309db` ve 13 Aralık sonuçları tarihsel olarak korunur. [UDP sayaç karşılaştırması](phase-19-udp-analysis.md) 15 ve 24 numaralı gönderimlerde tam atıf ile uçlardaki teslim kaybını ayırır. Yeni kaynakta ağ teslimi düzelmiş sayılmaz.

**Darboğaz.** Sürekli okuyucu ilk olay için havuz iş parçacığını ve ardından 2 ms zamanlayıcıyı bekliyordu. Geç kimlik kanıtı varken yeni olaylar 20 ms beklemeyi kesemiyordu. ETW oturumu açmadan gerçek `ObserveNetwork` ve tüketici koduna aynı süreç için 22.176 × 1.400 bayt UDP girişi verildi. Tüketici elle durdurulmadı. Başlangıçtaki süreç kaydı işlendikten sonra sekiz bağımsız denemede gönderim 1,612–4,927 ms sürdü. Gönderim bittiğinde tüketici sekizinde de sıfır trafik olayı okumuştu. Her defasında 15.360 tepe ve 6.816 ret görüldü. Bu koşulda SQLite yazımı, IPC istemcisi ve sanal ağ yok. Gerçek ETW teslim zamanlaması ve geçmiş kayıpların nedeni bu deneyden çıkarılamaz.

**Düzeltme.** Tek uzun ömürlü okuyucu ilk bildirimde uyanır. Gecikmiş kanıt beklerken yeni veri ve kapanış da uyandırır. Kanal tekrar kontrol edilir. Boşta etkin döngü yok. Süreç geçmişinde tek nesil için ikinci arama kaldırıldı. FIFO kapasitesi 16.384, yaşam döngüsü rezervi 1.024, okuma üst sınırı 512 ve geç kanıt penceresi 2 sn kaldı. TrafficWorker saniyelik kareyi kısa kilitle devralıyor, SQLite yazıcısı ayrı. 3 sn kapanış sınırı ve işlenmeyen kayıtların kayıp muhasebesi korundu.

**Ölçüm.** Düzeltme sonrası hedefli Release testinde aynı sekiz sınırsız girişin ilk ikisinde 1.659 ve 1.667 ret oldu. Son altı denemede 4,719–6,465 ms gönderim sonunda 13.225–17.648 olay okunmuştu, tepe 4.616–8.951 ve ret sıfırdı. Ayrı kapsam ölçümlü koşuda ilk denemede 1.696 ret, diğer yedisinde sıfır. Bu aşırı yükte sıfır kayıp garantisi yok. Test her çalıştırmada kabul, ret ve bayt eşitliğini denetler. Ayrı aralıklı 12 × 2.048 olayda tüm baytlar tek PID'ye yazıldı ve ret olmadı. Havuzdan bağımsız tek okuyucu, uyandırma, tüketim, boşaltma ve ilk taşma sayacı doğrulandı. Yerel biçim denetimi, Release derleme (0 uyarı), 212 servis ve 4 çekirdek testi PASS.

**Kabul.** Yeni aday için önceki kurulu hash, hizmet, yük, kaynak, Dashboard, güvenlik, paket ve yükseltme sonuçları taşınmaz. İlk taşma bilgisi gelecek koşularda zaman eşleştirmeyi destekler. 490 ve 17.767 tarihsel ret, yeni 6.816 ret ve fiziksel 900 sn açık. 24 saat NOT RUN, üretim BLOCKED.

## Sınırlı geri basınç ve kaynak düzeltmesi

17 Aralık 2026. `a5f7d92` adayı Test konuğunda kurulmadan önce kaynakta kalan kayıp yeniden ölçüldü. Bu aday da gerçek trafik kabulü almadı ve yeni kaynakla değiştirilir.

**Kanıt.** `a5f7d92` ikilileriyle aynı 8 × 22.176 olaylık sentetik UDP girişinde bir koşuda üç deneme kayıplıydı: 3.646, 1.666 ve 5.661 ret. Tepe her birinde 15.360 oldu. Yerel üretici 22.176 olayı 3–29 ms içinde yazıyor. Isınmış okuyucu aynı sürede 7.000–13.000 olay işliyor. Kayıp, okuyucunun ilk JIT turu veya kısa planlayıcı gecikmesi gibi birkaç milisaniyelik duraklamalarında görüldü. Dolu kanalda olayın hemen düşürülmesi, ETW'nin toplu tampon teslimiyle birleşince bu kısa duraklamaları kalıcı kayba çeviriyordu.

**Düzeltme.** Kapasite 16.384, yaşam döngüsü rezervi 1.024, okuma üst sınırı 512 ve geç kanıt penceresi 2 sn değişmedi. Ayrık okuyucu çalışırken ETW geri çağırması dolu kanalda en çok 1 sn yer bekler. Bu sürede yeni olaylar oturumun 8 MiB çekirdek tamponunda kalır, oranın taşması `EventsLost` ile ayrı sayılır. Okuyucu her okuma turunda bekleyen üreticiyi işlemeden önce uyandırır. 1 sn aşılırsa üretici aşırı yük kipine geçer ve kuyruk trafik bütçesinin yarısına inene kadar olayları önceki gibi bayt muhasebesiyle düşürür. Okuyucu biterse, kapanışta veya başlangıç hatasında bekleme kapanır. Sürekli okuyucusu olmayan kip eski anında düşürme davranışını korur. Tanılamaya `backpressureWaits`, `backpressureTimeouts`, `backpressureWaitUs` ve `backpressureMaxWaitUs` eklendi. FIFO sırası, PID nesli, atıf ve kayıp muhasebesi değişmedi.

**Ölçüm.** Yeni kaynakta aynı test artık her denemede sıfır kayıp ve 15.360 altı tepe şartı arar. Ardışık 10 koşuda 80/80 deneme kayıpsız geçti. En uzun üretici beklemesi 8.928 µs, sınır aşımı 0. Üç yeni test bekleyen üreticinin okuyucu tarafından serbest bırakıldığını, duran okuyucuda beklemenin yaklaşık 1 sn ile sınırlandığını ve ardından 100 olayın 500 ms içinde bayt muhasebesiyle düştüğünü doğrular. Aynı testler yaşam döngüsü rezervinin, kapanışta bekleyen üreticinin serbest kalmasının ve okuyucusuz kipte anında düşürmenin korunduğunu da sınar. `dotnet format --verify-no-changes`, Release derleme (0 uyarı), 215 servis ve 4 çekirdek testi PASS.

**Kaybolan uyandırma.** `a496837` GitHub CI'da aynı testte bir denemede 5.766 olay düşürdü. Üretici 1.013 ms bekledi, okuyucu bu sürede hiç ilerlemedi. Yerelde başka süreçlerle CPU 2–3 kat aşırı abone edildiğinde durum tekrarlandı. Sayaçlı ölçüm, okuyucunun `Monitor.Wait` içinde olduğunu, son parkı için uyandırma gönderilmediğini ve yayımlama bayrağının sıfır kaldığını gösterdi (`parks = pulses + 1`). Neden `a5f7d92` ile gelen el sıkışmadaki yarıştı. Yazar bayrağı bir bekleme turunda okuyup sonraki turda temizleyebiliyordu. Bu eski uyandırma, okuyucuyu zaten boşaltılmış bir olay için uyandırıyordu. Okuyucu bayrağı yeniden yayımlamadan süresiz beklediği için sonraki bütün yazmalar uyandırmayı atlıyordu. Düzeltmede okuyucu her yeniden kontrolden önce bayrağı tam bariyerle yayımlıyor. Boştaki bekleme ek güvence olarak 100 ms'de bir kuyruğu yeniden kontrol ediyor. Üretici zaman aşımı, okuyucunun ilerlemediği en az 100 dilim ve 1 sn ile sınırlandı. Böylece süreç çapındaki GC duraklaması tek dilim sayılıyor. Deterministik test, park etmiş okuyucuya boş kuyrukla eski uyandırma verip bayrağın yeniden yayımlandığını ve sonraki olayın işlendiğini sınıyor. Bu test eski kodda 3/3 başarısız, yeni kodda 5/5 geçti. Ayrıca kapsama ölçümü ve CPU'nun iki katı kadar dış meşgul süreç altında 240/240 patlama kayıpsız geçti, en uzun üretici beklemesi 219 ms. Ölçüm sırasında bir dosya geri yüklemesinin eski zaman damgası nedeniyle MSBuild eski ikilileri yeniden kullandı. O koşuların sonuçları değerlendirmeden çıkarıldı. `dotnet format --verify-no-changes`, Release derleme (0 uyarı), kapsamalı 216 servis ve 4 çekirdek testi üç ardışık koşuda PASS.

**Kabul.** Sentetik giriş gerçek ETW teslim zamanlamasını kanıtlamaz. 490, 17.767 ve 6.816 tarihsel ret bu bulguyla kesin neden olarak eşlenmez. Kaybolan uyandırma yalnız `a5f7d92` kaynağında vardı. Kurulu `27309db` ve önceki adaylarda bu el sıkışma yoktu. Yeni kaynaktan ayrı aday mühürlenir. Kurulu hizmet, gerçek UDP/TCP yükü, kaynak, Dashboard, güvenlik ve paket kabulleri yeni adayda yeniden koşulur. 24 saat NOT RUN, üretim BLOCKED.

### 17 Aralık 2026 — `9123c31` adayı

Kaynak `9123c31988d4204db3217e10454101d76441d16c` GitHub CI ve CodeQL'den geçtikten sonra temiz ağaçta mühürlendi. `candidate.json` SHA-256 `F1D4B8FD5A1F0592F1792CB7C7BB51CEE1910E580549F7BC6B410E5B7EF9510C`, mühür zamanı 16:09:46 UTC. Burn EXE 452.553.655 bayt, SHA-256 `51BFD7911234C78FC14131A9E778DFE1124DC7631EEFCAD8161C3987AAEE2027`. MSI 163.913.728 bayt, SHA-256 `96ADD6F3AE915850AAE0308625B0AB9BB150FDEB229666A01604BE18A1CA457B`. Desktop EXE `A3084D88AC9459F1CF80A3FDBA72D9D9F05710FB0CD6CD1D9F213411B772AB1D`, Service EXE `3E6466C5FB152BD13A726CF954234FFBBEA8DE3EA85CF0F5B4F784197F9CE262`. Paket metadata, 158 bileşenli SBOM, gömülü MSI eşliği, MSI içi Desktop/Service eşliği ve Başlat simgesi denetimi PASS. Dört ikili de `NotSigned`. Yerel paket yolu `artifacts/candidates/1.1.0/9123c31988d4204db3217e10454101d76441d16c/package`.

**Reddedilen ilk mühür.** Aynı commit için ilk deneme, mühürleme betiğinin MSI içi yük denetiminde durdu: MSI'daki Desktop EXE bağımsız EXE ile eşleşmedi. Neden, daha önce yarıda kesilen bir mühür denemesinden kalan `installer/WireVanta.Msi` ara çıktısıydı. WiX bağlama izi eski yük dizinini gösterdiği için `-t:Rebuild` MSI'ı yeniden üretmedi. Eksik aday dizini ve yalnız bu oturumda üretilen WiX `obj/bin` çıktıları silindi, mühür temiz durumdan tekrarlandı. Bağımsız Desktop EXE hash'i iki denemede aynı kaldı. Kabul edilmiş bir aday etkilenmedi. Denetim tasarlandığı gibi çalıştı.

**Durum.** Aday henüz kurulmadı. WireVanta-Test `aborted`, Peer ve Peer-02 `saved` durumda. Host'ta 6,9 GiB boş fiziksel RAM var. Test (8 GiB) ve Peer-02 (4 GiB) birlikte açılamaz. Kullanıcı uygulamaları ve VM bellek ayarları onaysız değiştirilmez. Kurulu hizmet, 24 hücre, fiziksel 900 sn, kaynak, Dashboard, güvenlik ve installer yaşam döngüsü bu adayda NOT RUN. 24 saat NOT RUN, üretim BLOCKED.

### 18 Aralık 2026 — `9123c31` kurulu hizmet ve 24 hücre

**Ortam.** Kullanıcı onayıyla host belleği yeniden denetlendi, 19,5 GiB boş bellekle Test (8 GiB, 4 vCPU) ve Peer-02 (4 GiB, 2 vCPU) birlikte açıldı. Peer Saved oturumuna, VM bellek ayarlarına ve Hyper-V yapılandırmasına dokunulmadı. VirtualBox 7.2.14 bu hostta Hyper-V/NEM üzerinden çalışıyor. Konuk medyası `a5f7d92` şablonundan yalnız koşu kimliği, park adı ve aday EXE özetleri değiştirilerek üretildi. 241 dosya tek tek SHA-256 ile doğrulandı. Kayıt kimliği `2aea0f3095544724a57522fb682dd590`.

**PASS · Kurulum.** Özgün 16 kalem `7F195A33901A0FB66E7B5071FDAFC18F06B687582F215997680808A6BA5C685D` envanteriyle ayrı dizine alındı. Mühürlü MSI temiz kurulum kodu 0. LocalService/Unrestricted, TCP dinleyicisi yokluğu, SQLite, IPC sağlık kontrolü, yayınlanan Başlat kısayolu, simge dizini 0, önbellekteki PE özeti ve standart Readers üyeliği bağımsız doğrulandı. Kurulu Desktop ve Service EXE özetleri adayla aynı. UAC onayı konuk ekranında kullanıcı onay akışıyla verildi, atlatılmadı.

**Ön koşul düzeltmeleri.** İlk TCP4 gönderim koşusunda Test konuğu 331 sn dondu. VBox.log `AHCI#0: Port 0 reset`, `VD#0: Cancelling all active requests` ve `Guest seems to be unresponsive` kaydetti. Bu koşu BLOCKED. İkinci koşuda Peer-02 gelen kuralları yoktu, soket zaman aşımları oluştu. Bu da BLOCKED. Peer-02'ye yalnız ölçüm betiği, 47170 portu ve Test adresleriyle sınırlı iki geçici gelen kural eklendi. Koşular sonunda kaldırıldı ve kalan kural sayısı 0 doğrulandı.

**Sonuç.** 24 hücrede son karar 7 PASS, 7 FAIL ve 10 BLOCKED. 27 sonuç kaydının tamamlanan 23'ünde ETW, FIFO, yaşam döngüsü ve kalıcılık kaybı **0**. Hizmet CPU ortalaması %0,17–1,72, çoğu koşuda %0,2–0,45. Tepe özel çalışma kümesi 72,9–83,7 MB. Kuyruk p95 üst sınırı en çok 5 ms. IPC p95 çoğunlukla 2,5–4,4 ms, Test duraklamalı iki UDP koşusunda 17,9 ve 96,3 ms. `results.ndjson` SHA-256 `4BA080AEC75B9D9D2E414A57EE0DBBF72F4D7D528845D68AA2F578D5C032647B`, `batch.log` `8A84AEDD86EE25378B0A6A55C153C7CE2AF001D12CEE200084E90886FCD68C56`. Ham kanıt Git dışında.

| Profil | Karar | Neden ve ölçüm |
|---|---|---|
| TCP4 Test → Peer 1 | BLOCKED (son) · FAIL (önceki) · 2 × BLOCKED | Soğuk ilk koşu (`e8b986c8`) ilk ~7 sn `starting`, sonra `ready`. 314.572.800 bayt iki uçta eşit, atıf hatası 0. Değerlendirici `ready` dışındaki her durumu FAIL sayar, eşik gevşetilmedi. Isınmış tekrar (`6727a4bd`) baştan sona `ready`, atıf ve adaptör farkı 0, ama iki uçta TCP yeniden iletimi ve 5,7 sn Peer heartbeat boşluğu nedeniyle BLOCKED. İlk iki deneme yukarıdaki VM donması ve firewall nedeniyle BLOCKED |
| TCP4 Test → Peer 10 | PASS | |
| TCP4 Test → Peer 25 | BLOCKED | Gönderici TCP yeniden iletimi, 24,999 MiB/s, atıf 0 |
| TCP4 Peer → Test 1 | PASS | |
| TCP4 Peer → Test 10 | BLOCKED | Gönderici TCP yeniden iletimi, atıf 0 |
| TCP4 Peer → Test 25 | FAIL | Windows/IPC adaptör farkı ±%2 dışında ve kuyruk p95 örneği eksik. Adaptör ilk/son çerçeveleri IPC çerçeveleriyle eşleşmediği için değerlendirici soket/IPC zaman pencerelerine düştü ve negatif pencere farkları üretti (−27.326.546 bayt, −699 örnek). IPC örneklerindeki birikimli sayaçlar monoton, son örnekte kabul = işlenen = 415.695. Ürün sayaç sıfırlanması görülmedi. Önceki 331 sn duraklama sonrası konuk saat düzeltmesi olası neden, FAIL korunur. 7.864.188.928 bayt iki uçta eşit, atıf %0,98 |
| TCP6 Test → Peer 1 | PASS | |
| TCP6 Test → Peer 10 | BLOCKED | Gönderici TCP yeniden iletimi |
| TCP6 Test → Peer 25 | BLOCKED | Gönderici TCP yeniden iletimi, 21,529 MiB/s, atıf %0,19 |
| TCP6 Peer → Test 1 | PASS | |
| TCP6 Peer → Test 10 | BLOCKED · NO-RESULT (önceki) | İlk denemede trafik tamamlandı (3.145.662.464 bayt iki uçta), Test 125 sn duraklayınca kaynak kanıtı zaman aşımına düştü ve sonuç yazılmadı. Tekrar gönderici TCP yeniden iletimi ve Peer heartbeat boşluğuyla BLOCKED |
| TCP6 Peer → Test 25 | BLOCKED | Gönderici TCP yeniden iletimi, 22,078 MiB/s, atıf 0 |
| UDP4 Test → Peer 1 | BLOCKED | 38.400/38.400 datagram, Peer heartbeat boşluğu 5,5 sn |
| UDP4 Test → Peer 10 | PASS | 384.000/384.000 |
| UDP4 Test → Peer 25 | FAIL | 580.884 beklenen, 173 eksik, 1 sıra dışı. 15,127 MiB/s, hedef altında |
| UDP4 Peer → Test 1 | PASS | 38.400/38.400 |
| UDP4 Peer → Test 10 | BLOCKED | 383.995/383.995, Peer heartbeat boşluğu 6,1 sn |
| UDP4 Peer → Test 25 | FAIL | 367.147 beklenen, 1.318 eksik, 252 sıra dışı. 9,56 MiB/s, atıf %0,36, IPC p95 17,9 ms |
| UDP6 Test → Peer 1 | FAIL | 38.400 beklenen, 22 eksik. Test kaynak örneğinde heartbeat boşluğu, IPC p95 96,3 ms |
| UDP6 Test → Peer 10 | FAIL | 383.984 beklenen, 154 eksik |
| UDP6 Test → Peer 25 | FAIL | 610.785 beklenen, 18 eksik, 15,906 MiB/s |
| UDP6 Peer → Test 1 | FAIL | 38.400 beklenen, 1 eksik. Hizmet örnekleyicisinde 101 sn boşluk, Test konuğu yeniden duraksadı |
| UDP6 Peer → Test 10 | BLOCKED | Uç veya ürün gözlemi tamamlanmadı |
| UDP6 Peer → Test 25 | PASS | 453.984/453.984, 11,822 MiB/s |

**Değerlendirme.** UDP FAIL'lerinin yedisinde de eksik datagramlar uygulama soketleri arasında, sanal iç ağ üzerinde kayboldu. Ürün kayıp sayaçları 0 ve atıf, gönderen sürecin soket baytlarıyla %0,36'nın altında eşleşti. Bu sonuç ürünün paketleri düşürdüğünü göstermez. UDP yeniden iletim yapmadığından konuk duraklamaları ve 2 vCPU'lu Peer-02'nin yüksek CPU'su kayba doğrudan yansıyor. Yine de teslim eşliği kabul şartıdır, FAIL kayıtları değiştirilmedi. TCP BLOCKED'larının tamamı yeniden iletim veya heartbeat boşluğu gibi ortam bulgularıdır. Test koşular boyunca dört kez duraksadı (331, 48, 125 ve yaklaşık 101 sn). Bu, 11 Aralık'taki 71–73 sn Peer duraklamalarıyla aynı sınıfta ve VirtualBox/NEM ortamına ait. Hyper-V ayarları kapsam dışı.

**FIFO.** Sınırlı geri basınç ve kaybolan uyandırma düzeltmeli kurulu hizmet, 25 MiB/s TCP ve UDP dahil 23 tamamlanmış koşuda tek bir FIFO, ETW, yaşam döngüsü veya kalıcılık kaybı vermedi. Önceki adayda kısa UDP yükleri arasında görülen 6.816 ret bu adayda tekrarlanmadı. Gerçek ETW yükünde bu adayda FIFO kaybı görülmedi. Bu bulgu tarihsel 490 ve 17.767 fiziksel kaybın nedenini kanıtlamaz.

**Kök neden: UDP teslim kaybının katmanı.** Fixture her uçta UDP ve NIC unicast sayaçlarını koşu başında ve sonunda kaydeder. 8.192 baytlık datagram 1.500 MTU'da altı IP parçasına bölünür. Yedi FAIL'in altısında göndericinin NIC çıkışı alıcının NIC girişinden büyük: UDP4 Test → Peer 25'te 3.485.316 / 3.484.283 (1.033 parça ≈ 173 × 6), UDP4 Peer → Test 25'te 2.202.895 / 2.196.141, UDP6 Test → Peer 1'de 230.422 / 230.296, 10'da 2.303.928 / 2.303.019, 25'te 3.664.734 / 3.664.633. Alıcıda `IncomingDatagramsWithErrors`, `IncomingDatagramsDiscarded` ve NIC atma sayaçları her koşuda 0. Kayıp soket tamponunda değil, iki sanal NIC arasında, VirtualBox iç ağında. UDP6 Peer → Test 1'de NIC sayıları eşit (230.415), tek datagram IP yeniden birleştirmede kayboldu. Bu koşuda Test 101 sn duraksamıştı. Kayıp, ürünün kurulu olmadığı Peer-02'nin aldığı yönde de görüldü. Ürün kodu değişmedi, fixture ve eşik de değişmedi. UDP hücreleri fiziksel eşle yeniden koşulur.

**Kök neden: TCP4 Peer → Test 25 pencere FAIL'i.** IPC örneklerinin 424. sırasında Test konuğunun saati 331.008 ms geri atladı. Bu, önceki 331 sn duraklamadan sonra yapılan saat düzeltmesidir. Değerlendirici örnekleri duvar saatine göre sıraladığı için ilk ve son çerçeve yer değiştirdi, adaptör ve kuyruk farkları negatife döndü. Düzeltilmiş değerlendirici örnekleri gözlemcinin monoton sayacına göre sıralar. Aynı ürün çerçevesinin ardışık okumalarını birleştirir. 1 sn'den büyük geri saat adımını `Guest clock stepped backward` ortam bulgusu olarak işaretler. Eşikler değişmedi. Aynı ham kanıtın yeniden değerlendirmesinde bu koşuda adaptör farkı %0, kuyruk p95 1 ms. Karar, saat adımı ve TCP yeniden iletimi nedeniyle BLOCKED. Diğer 27 kanıt dizininin kararı değişmedi. Özgün FAIL kaydı `results.ndjson` içinde korunur. Yeniden değerlendirme `reeval.json` Git dışında.

**Soğuk başlangıç.** TCP4 Test → Peer 1 soğuk koşusunda fixture trafiği 06:28:35,68 UTC'de başladı, ilk atıflı ürün çerçevesi 06:28:37,41'de geldi ve durum aynı çerçevede `ready` oldu. Atıf gecikmesi 1 sn çerçeve tasarımıyla uyumlu. `starting` örneklerinin çoğu trafik öncesine ait. `starting`, protokolde "henüz atıflı trafik ölçülmedi" anlamına gelir ve hata değildir. Fiziksel koşularda ölçüm penceresi, hizmetin `ready` bildirmesinden sonra açılır. Pencere boyunca `ready` şartı korunur.

**Sonuç.** `9123c31` için ürün kusuru bulunmadı. FIFO kaybı 0, UDP kaybı sanal ağda, pencere hatası değerlendiricide. Nihai aday, fiziksel kabul yeni bir ürün kusuru göstermezse `9123c31` olarak kalır.

**Kapanış.** Test'te `Restore` aşaması `RESTORE=VERIFIED`, 16 kalem ve kurulum öncesiyle aynı envanter özetini verdi. Hizmet ve program dizini kaldı, konuk medyası özet doğrulamasıyla silindi. Peer-02 geçici kuralları ve betikleri kaldırıldı. Fiziksel 900 sn, 24 saat soak, uyku/devam, GPO/VPN, DPI/erişilebilirlik, Runtime'sız temiz Windows ve Authenticode bu adayda NOT RUN veya BLOCKED. Üretim BLOCKED.

### 18 Aralık 2026 — Fiziksel host, Hyper-V eşi ve süreç rundown kusuru

**Topoloji kararı.** Kullanıcı ikinci fiziksel bilgisayar kullanılmamasına karar verdi. Kabul, fiziksel masaüstü host (Ryzen 7 9800X3D, 16 mantıksal çekirdek, 31 GB RAM, SSD, Windows 11 Pro 26300) ve aynı host üzerinde çalışan izole Hyper-V eşiyle yapılır. Bu topoloji kayıtlarda `physical-host+hyperv-peer` olarak geçer. Hyper-V eşiyle alınan sonuçlar bağımsız fiziksel eş kanıtı sayılmaz.

**Ortam.** Yalnız `WireVanta-Lab` adlı Internal Hyper-V anahtarı kullanıldı. Ev ağına köprü, NAT veya varsayılan rota yok. Host vNIC `10.77.0.1/24` ve `fd77:77::1/64`. Eş `WireVanta-HV-Peer01`: Gen2, Secure Boot, 4 vCPU, 4 GB statik bellek. Konuk sistemi Windows Server 2022 Standard Evaluation 20348. Etkinleştirilmedi, değerlendirme süresi içinde ve internetsiz. Eşte varsayılan rota 0. Erişim yalnız anahtarlı SSH ile yapıldı. Sunucu anahtarı sabitlendi, parola kullanılmadı. Güvenlik duvarı kuralları yalnız ölçüm betiği, gerekli portlar ve karşı uç adresleriyle sınırlı. VirtualBox makineleri, diskleri ve Saved oturumları değiştirilmedi.

**PASS · Ortam yeterliliği (üründen bağımsız).** ICMP IPv4 739/739, IPv6 738/738 yanıt, p50/p99/en büyük gecikme 1 ms altında. TCP ve UDP, IPv4 ve IPv6, iki yönde 25 MiB/s ve 60 sn sekiz koşuda TCP alındı baytları iki uçta eşit (~1,57 GB), UDP eksik datagram 0. Host gönderiminde host genelindeki TCP yeniden iletim sayacı 9, eş gönderiminde 0. Sınırsız TCP4 kapasitesi 3 × 60 sn: Test → Peer 1.494,1 / 1.403,3 / 1.450,5 MiB/s, Peer → Test 550,9 / 565,0 / 612,9 MiB/s. Her koşuda iki uçta bayt eşit. En düşük kararlı kapasiteye göre yüksek yük hedefleri: Test → Peer %60 842, %85 1.193 MiB/s. Peer → Test %60 330, %85 468 MiB/s. Host gönderiminde yüksek hızda yeniden iletim gerçek ve sıfırdan büyük (1.458–4.194). Bu sayaç host geneli olduğundan değerlendirici bunu ortam bulgusu olarak işaretler. Kural gevşetilmedi.

**PASS · Host yükseltmesi.** Host'taki WireVanta aynı sürüm yeniden kurulumla `9123c31` adayına yükseltildi, veri korundu. Kurulu Desktop ve Service ikililerinin SHA-256 değerleri mühürlü aday manifestiyle eşleşti. UAC normal onay akışıyla verildi.

**FAIL · TCP4 Test → Peer 1 MiB/s (`hv9123b`).** İlk hücrede ürün ve ETW kayıpları 0, atıf farkı %0, adaptör farkı %0,0014, kuyruk p95 1 ms, hizmet CPU %0,39. Fixture'ın 314.572.800 baytı doğru süreçe atfedildi. Değerlendirici yine de `Unexplained Unknown bytes` kararı verdi. Aynı pencerede host genelindeki Unknown indirme 290,6 MB, laboratuvar adaptörünün toplam alımı 0,69 MB. Unknown baytlar laboratuvar trafiğinden değil, host'ta önceden açık olan kullanıcı uygulamalarından geldi. Tanılama sayaçlarında `noIdentityBytes` yaklaşık 291 MB arttı, `processRundowns` 0 kaldı. Matris durduruldu. İlk denemede (`hv9123`) korelasyonlu gözlemci eski laboratuvar adresini sabit kullandığı için başlamadı. Bu araç hatası adres ortam değişkenine taşınarak düzeltildi, ürün kararı yok.

**Kök neden.** Hizmet `Microsoft-Windows-Kernel-Process` sağlayıcısını açıyor ve ayrıştırıcı rundown (olay 15) kayıtlarını işliyordu. Ancak hizmet hiçbir zaman rundown istemiyordu. ETW oturumu açılmadan önce başlamış süreçler için başlangıç olayı gelmez. LocalService başka kullanıcının sürecini açıp oluşturulma zamanını okuyamaz. Bu yüzden hizmet yeniden başladığında zaten çalışan tarayıcı, mesajlaşma ve benzeri kullanıcı süreçlerinin bütün trafiği Unknown kalıyordu. Sanal konuk matrislerinde süreçlerin çoğu ölçümden sonra başlatıldığı için kusur görünmedi. Hizmetin her açılışta kullanıcı oturumundan önce başladığı gerçek kullanımda bu kusur, oturumda çalışan bütün süreçleri etkiler. Phase 15 geniş ölçümünde Unknown ≤%5 şartı bu durumda karşılanamaz. Bu bir ürün kusurudur.

**Bağımsız fizibilite.** Hyper-V eşinde aynı sağlayıcıya `CaptureState` ile süreç anahtar kelimesi (0x10) gönderen ayrı bir araç 75 canlı süreç için 75 rundown kaydı aldı. Kayıtlar sürüm 1, opcode 0 ve ürün ayrıştırıcısının beklediği yerleşimdeydi. Eşteki yamasız Server 2022, .NET 10'un CET uyumlu ikililerini çalıştırmadığı için araç yalnız bu deneyde `CETCompat=false` ile derlendi. Ürün ikilileri değişmedi.

**Düzeltme.** `ApplicationMeter`, oturumu başlattıktan hemen sonra süreç sağlayıcısından rundown ister. Rundown kayıtları mevcut yaşam döngüsü FIFO'su, oluşturulma FILETIME alt sınırı ve PID nesli kurallarıyla işlenir. Atıf kuralları değişmedi. ETW veya kuyruk kaybı bilinen bütün süreç nesillerini sildiğinde atıf bileşeni bir sıfırlama sayacı artırır. İşlemci bu sayacı gördüğünde yeni bir rundown ister. Böylece kayıptan önce açık olan süreçler de yeniden tanınır. Kayıp penceresindeki baytlar eskisi gibi Unknown kalır. Rundown isteği başarısız olursa ölçüm durmaz. Hata `processRundownFailure` alanında aşama ve Windows koduyla görünür. İstek sayısı `processRundownRequests` alanında tutulur. IPC sözleşmesi, şema ve eşikler değişmedi.

**PASS · Kaynak doğrulama.** Üç yeni test eklendi: oturum açılışında rundown isteğinin önceki süreci atfetmesi ve PID 0 kaydının reddi, başarısız isteğin ölçümü durdurmadan raporlanması, kayıp sonrası yeni rundown istenmesi. Backend derlemesi 0 uyarı, 0 hata. Backend testleri 219 + 4 PASS.

**Etki.** `9123c31` kurulu hizmet kabulü ve Hyper-V matrisinin tek hücre sonucu yeni adaya taşınmaz. Düzeltme yeni mühürlü aday gerektirir. 24 hücre, yüksek yük, Idle/Normal/Soak ve uyku/devam bu yeni adayla koşulur. `hv9123b` FAIL kaydı korunur.

**Bağımsız fiziksel eş gerektiren maddeler.** Aşağıdakiler Hyper-V eşiyle kapatılamaz ve ayrıca izlenir:

- Fiziksel NIC sürücüsü üzerinden adaptör doğruluğu. Hyper-V yolu sanal vEthernet adaptöründen geçer.
- Eşin kaynak bağımsızlığı. Hyper-V eşi host ile CPU, bellek ve saati paylaşır.
- Host uyurken çalışmaya devam eden dış eşle uyku/devam trafiği. Hyper-V eşi host ile birlikte askıya alınır.

### 18 Aralık 2026 — `3ce24b5` Hyper-V matrisi, yüksek yük ve ETW tampon kusuru

**Aday.** Rundown düzeltmesi `3ce24b51a84f193f1b97acc14cc0b497126fc455` olarak mühürlendi. Mühür SHA-256 `142D3A287088E5A43D30297B462B927D2690E5297E7BB720424A15150061426F`, MSI `FC698B050F961CFBEF55863D5D5EE6D759EA5F0D71715D2FD18F0E1FA93D2CEE`, Burn `19FBD550BA9239D5B7F9389983E32B740B3CA0BDB870E0280471EEB766B2CB7F`. İkililer `NotSigned`. CI ve CodeQL başarılı. Kurulu dosya manifesti MSI yönetici açılımından 928 dosya olarak üretildi. Yöntem `9123c31` manifestiyle 0 farkla doğrulandı.

**Host yükseltmesi.** Host aynı sürüm yeniden kurulumla `3ce24b5` adayına yükseltildi. UAC normal onay akışıyla verildi. Desktop ve Service ikilileri aday manifestiyle eşleşti. Readers üyeliği, güvenlik duvarı, simge ve hizmet sağlığı değişmedi. Yükseltme betiği yine de `Physical state changed: profile` ile **FAIL** verdi. Desktop'un normal kapanışı `Desktop.json` dosyasını yedekten 23 ms sonra ve Burn başlamadan önce yazdı. Bu, Desktop'u ilk envanterden önce kapatmayan betiğin sıra hatası. Betik düzeltildi, ürün kararı yok. Veritabanı içerik karşılaştırması yönetici yetkisi ister. İlk UAC isteği iptal edildi, bu karşılaştırma **NOT RUN** ve sonraki yönetici adımıyla birlikte koşulur.

**PASS · Rundown üretimde.** Yeni hizmet açılışında 1 rundown isteği ve 369 rundown kaydı. İstek hatası yok. Hizmetten önce açık olan kullanıcı uygulamaları kendi adlarıyla atfedildi. İlk 689,9 MB trafikte Unknown alım, Unknown gönderim ve kimliksiz bayt 0.

**24 hücre (`hv3ce24b5`).** İlk geçiş 8 PASS, 4 FAIL, 12 BLOCKED. Bütün hücrelerde ETW, FIFO, yaşam döngüsü ve kalıcılık kaybı 0. Hizmet CPU %0,26–0,31. Tepe özel çalışma kümesi 80,9–96,0 MB. Kuyruk p95 1 ms. IPC p95 0,78–0,90 ms. Atıf farkı en çok %0,00002, adaptör farkı en çok %0,0014. `results-hv3ce24b5.ndjson` SHA-256 `71CA2045D20D1E725A7BFB8D7A7D4053105FF599C189837E032E98151AC787A3`.

- **TCP, 12 hücre BLOCKED.** Host genelindeki TCP yeniden iletim sayacı her koşuda sıfırdan büyüktü. Bu sayaç host'taki bütün bağlantıları kapsar ve fixture bağlantısını ayırmaz.
- **UDP, 8 hücre PASS.** Test → Peer altı hücre ve Peer → Test 1 MiB/s iki aile. 38.400–960.000 datagram eksiksiz, yinelenmesiz ve sırasında.
- **UDP, 4 hücre FAIL.** UDP4 Peer → Test 10 ve 25: 220 ve 554 sıra dışı. UDP6 Peer → Test 10 ve 25: 55 ve 656 sıra dışı. Dördünde de eksik ve yinelenen 0.

**Kök neden: UDP sırası.** Eşin NIC çıkışında `pktmon` ile 76.800 datagram sırası alındı, sıra dışı 0. Aynı koşuda host soketi 20 sıra dışı aldı. Sıra, eşin vNIC'inden sonra, Hyper-V sanal anahtarı ve host alım yolunda bozuluyor. WireVanta pasif ETW gözlemcisidir ve soket teslim sırasını değiştiremez. 25 MiB/s yakalamalı tanı koşusu yakalamanın kendisi nedeniyle bozuldu (110.576 eksik), bu yüzden karar 10 MiB/s temiz koşuya dayanır. FAIL kayıtları korunur. Teslim sırası kabul şartıdır ve bağımsız fiziksel eşle yeniden koşulur.

**TCP bağlantı yakalaması.** Değerlendirici değiştirilmedi. Ek kanıt olarak eşin NIC'inde yalnız laboratuvar adresleri ve 47170 portuyla sınırlı, 128 bayt kesik `pktmon` yakalaması eklendi. Ayrıştırıcı akış başına yeniden iletilen ve sıra dışı segmentleri, kapsanan baytı ve SYN/FIN/RST sayar. Host genelindeki sayaç sıfırdan büyükse uç nokta yalnız iki koşulla kabul edilir. Yakalama eksiksiz olmalı: kesilme 0, iki akışta SYN var ve kapsanan bayt soket baytını içeriyor. Host'tan çıkan akışta yeniden iletim 0 olmalı. Aksi halde BLOCKED kalır. Eşten çıkan akıştaki yeniden iletim host uç noktasına yazılmaz. Önceki değerlendirici `Evaluate-Profile.v1-connection-total.ps1` olarak saklandı.

- **Yakalamalı geçiş (`hv3ce24b5-cap`).** Bağlantı toplamıyla 8 PASS, 3 BLOCKED, 1 FAIL. Uç nokta kuralıyla 10 PASS, 1 BLOCKED, 1 FAIL. TCP6 Test → Peer 25'te host'tan çıkan akışta 46 gerçek yeniden iletim görüldü, BLOCKED.
- **FAIL · TCP4 Peer → Test 25.** 42 bayt Unknown. Tanılamada `outsideLifetimeBytes` fixture bittikten yaklaşık 20 sn sonra 42 arttı. Pencerede tarayıcı ve mesajlaşma uygulamaları açıktı. Ürün süreç ömrü dışındaki baytı tasarım gereği zaman toleransı uygulamadan Unknown sayar.
- **Tekrar (`hv3ce24b5-cap2`).** TCP6 Test → Peer 25 ve TCP4 Peer → Test 25 PASS.
- **Son karar.** 24 hücrede 20 PASS ve 4 UDP FAIL. Bütün özgün kararlar ham sonuç dosyalarında korunur.

**Yüksek yük (`hl3ce24b5`).** TCP4, kapasitenin %60 ve %85'i. Her koşuda iki uçta soket baytı eşit, atıf farkı 0, adaptör farkı ≤%0,0000030, kuyruk p95 1 ms, IPC p95 <0,9 ms, ürün kaybı 0. Desktop + WebView2 tepe özel çalışma kümesi 178,5–185,4 MB ile 350 MB sınırının altında.

| Yön ve hız | Süre | Karar | Ölçülen | Hizmet CPU | Hizmet tepe özel WS |
|---|---|---|---|---|---|
| Test → Peer 842 MiB/s | 300 sn | BLOCKED · TCP yeniden iletimi | 841,968 MiB/s | %0,32 | ~81 MB |
| Test → Peer 1.193 MiB/s | 300 sn | BLOCKED · TCP yeniden iletimi | 1.192,962 MiB/s | %0,34 | ~81 MB |
| Peer → Test 330 MiB/s | 300 sn | BLOCKED · TCP yeniden iletimi | 329,991 MiB/s | %0,52 | 148.144.128 B |
| Peer → Test 468 MiB/s | 300 sn | **FAIL** · özel WS sınır üstü | 467,989 MiB/s | %0,64 | 188.928.000 B |
| Test → Peer 1.193 MiB/s | 900 sn | BLOCKED · TCP yeniden iletimi | 1.192,99 MiB/s | %0,33 | 82.022.400 B |
| Peer → Test 468 MiB/s | 900 sn | **FAIL** · özel WS sınır üstü, 42 B Unknown | 468 MiB/s | %0,67 | 186.994.688 B |

900 sn koşularındaki Dashboard p95 ölçümü `Expected real chart and connected service state did not converge within 5 seconds` ile BLOCKED. Ölçüm aracı ayrıca incelenir. 900 sn alımdaki 42 bayt Unknown, yine tek bir `outsideLifetimeBytes` artışıdır (19:48:10 UTC).

**Kök neden: ETW gerçek zamanlı tamponları.** Hizmet belleği yük bitince 77 MB'a döndü, sızıntı yok. Alım yönünde ham ağ olayı saniyede yaklaşık 321 bin, bunların yaklaşık 311 bini ürünün okumadığı olay kimlikleri. Gönderim yönünde ham olay saniyede yaklaşık 18 bin. Dört deney şunları gösterdi:

1. Ürün kodu okunmayan kimliklerde olay başına 0 bayt, TCP alım olayında 22 bayt ayırıyor.
2. Eşte kaydedilen gerçek 1,9 milyon olaylık Kernel-Network ETL'i TraceEvent 4.0.2 ile oynatıldı. Kararlı durumda olay başına ayırma 0,0 bayt.
3. Eşte ürünün oturum ayarlarıyla çalışan gerçek zamanlı tüketicide GC yığını sabit kaldı (gen0 toplaması 0). Özel bellek ise yük altında 20 MB'tan 90–190 MB'a çıktı ve yük bitince geri döndü. Artış, tüketicinin geride kaldığı saniyelerle aynı anda oluştu.
4. Aynı tüketicide `EventIDsToEnable` filtresiyle okunmayan kimlikler (TCP copy ve accept) çekirdekte düştü. Gelen olaylar yalnız istenen kimliklerdi.

Gerçek zamanlı ETW tamponları tüketici sürecin belleğine teslim edilir. Ürün `0x30` anahtar kelimesiyle bütün TCP/IP olaylarını istiyor, okumadıklarını ancak tüketicide atıyordu. Yüksek hızlı alımda bu olayların tamponu hizmetin özel çalışma kümesini 150 MB sınırının üstüne taşıdı. Bu bir ürün kusurudur.

**Düzeltme.** Ağ sağlayıcısı aynı anahtar kelime ve seviyeyle, ek olarak yalnız ürünün okuduğu 12 olay kimliğiyle açılır: 10, 11, 12, 13, 26, 27, 28, 29, 42, 43, 58, 59. Okunmayan kayıtlar artık tampona girmez. Tüketicideki kimlik, opcode, sürüm ve yük uzunluğu doğrulaması aynen kalır. Windows filtreyi reddederse hizmet ölçümü durdurmaz. Filtresiz anahtar kelimeyle devam eder ve nedeni `networkEventFilter=unfiltered:<aşama:tür:kod>` olarak raporlar. Başarılı durumda alan `kernel-event-id` değerini alır. Process sağlayıcısı değişmedi. Atıf kuralları, IPC sözleşmesi, şema ve eşikler değişmedi.

**PASS · Kaynak doğrulama.** Başlatma testi ağ sağlayıcısının tam kimlik listesiyle ve süreç sağlayıcısının filtresiz açıldığını doğrular. Yeni test, reddedilen filtrede filtresiz devam edildiğini, aboneliğin sürdüğünü ve tüketicinin okunmayan kimliği yine reddettiğini doğrular. Backend derlemesi 0 uyarı, 0 hata. Backend testleri 220 + 4 PASS.

**Etki.** Düzeltme yeni mühürlü aday gerektirir. Host yeni adaya yükseltilir. Yüksek yük ve ağ olay hacmine bağlı hücreler yeni adayla yeniden koşulur. `hl3ce24b5` FAIL kayıtları korunur.

### 18–19 Aralık 2026 — `484e23f` adayı ve yüksek yük yeniden kabulü

**Aday.** Süzgeç düzeltmesi `484e23f29b3ba02c6ce95fdacdd8a81b5c161a62` olarak mühürlendi. Mühür SHA-256 `9C5941BE5EAB8D2D7611DD85944F93F891206F2B383EEE21D352FEC6F3A6630F`, MSI `0EEEAE6A7662720B4ED16123C323C738738976BAED8C25C1C0B5657A9ECE5634`, Burn `96EBF582C97FA90CA251FDC4E1B0C2C24F769B96409DCEC61C23D6A67960401E`. Desktop EXE `C4FE71C7D69AC1B737540180EF9E261758F0DE9E49A215989CE376C5ACBFB0C4`, Service EXE `448A1D5BFD9E13EAE91FD5FE20476DBD04C052BD000114B1D5C30A072604E344`. İkililer `NotSigned`. CI başarılı. CodeQL C# işi ilk denemede GitHub runner'ının github.com'a bağlanamaması nedeniyle checkout adımında düştü. Yalnız başarısız iş yeniden çalıştırıldı ve başarılı oldu. Kurulu dosya manifesti 928 dosya. Yöntem `3ce24b5` manifestiyle 0 farkla doğrulandı. `3ce24b5`'e göre yalnız 19 kendi derlememiz değişti.

**PASS · Veri koruma ve yükseltme.** Tek UAC onayıyla iki iş yapıldı. Önce `3ce24b5` yükseltmesinden bekleyen salt okunur veri karşılaştırması koşuldu. Yükseltme öncesi çevrimiçi yedekle canlı veritabanı, yedekten 10 dk önceki kesimde aynı çıktı: 216.003 kullanım kovası, ayar, kota ve güvenlik duvarı tabloları birebir eşleşti, iki tarafta bütünlük `ok`. Ardından `3ce24b5 → 484e23f` aynı sürüm yükseltmesi yapıldı. Eski paket envanteri, çevrimiçi SQLite yedeği ve bağımsız geri yükleme bütünlüğü, Burn ve MSI çıkış kodu 0. Yeni pakette 928 dosya, yeni PackageCode ve Burn kaydı, Başlat simgesi, SQLite verisi, tercihler, Readers, güvenlik duvarı, LocalService ve IPC 1.12 PASS. Önceki koşudaki profil sırası hatası bu betikte görülmedi.

**PASS · Üretimde süzgeç.** Yeni hizmet `networkEventFilter=kernel-event-id` bildirdi. `unsupportedId` 0 kaldı, önceki adayda saniyede yüz binlerce artıyordu. Rundown 354 kayıt, istek hatası yok, Unknown alım/gönderim ve kimliksiz bayt 0.

**Yüksek yük (`hl484e23f`).** Aynı topoloji ve hızlarla altı koşu. Her koşuda soket baytı iki uçta eşit, atıf farkı 0, adaptör farkı ≤%0,0000030, kuyruk p95 1 ms, ürün kaybı 0, Unknown 0. Bellek aşımı giderildi.

| Yön ve hız | Süre | Karar | Hizmet CPU | Hizmet tepe özel WS | `3ce24b5` tepe |
|---|---|---|---|---|---|
| Peer → Test 468 MiB/s | 300 sn | BLOCKED · TCP yeniden iletimi | %0,30 | 93.868.032 B | 188.928.000 B |
| Peer → Test 330 MiB/s | 300 sn | BLOCKED · TCP yeniden iletimi | %0,30 | 98.549.760 B | 148.144.128 B |
| Test → Peer 842 MiB/s | 300 sn | BLOCKED · TCP yeniden iletimi | %0,32 | 86.753.280 B | ~81 MB |
| Test → Peer 1.193 MiB/s | 300 sn | BLOCKED · TCP yeniden iletimi | %0,31 | 87.285.760 B | ~81 MB |
| Peer → Test 468 MiB/s | 900 sn | BLOCKED · TCP yeniden iletimi | %0,31 | 90.079.232 B | 186.994.688 B |
| Test → Peer 1.193 MiB/s | 900 sn | BLOCKED · TCP yeniden iletimi | %0,34 | 83.922.944 B | 82.022.400 B |

Alım yönünde hizmet CPU'su da %0,64'ten %0,30'a indi. Okunmayan olaylar artık tüketiciye ulaşmıyor. TCP kararları, host genelindeki yeniden iletim sayacı nedeniyle ortam BLOCKED'ıdır. Bu hızlarda eş NIC yakalaması saniyede yüz binlerce paket üretir ve ölçümü bozar. Bu yüzden yüksek yükte yakalama kullanılmadı, BLOCKED kararı korunur.

**Dashboard ölçüm ön koşulu.** İlk iki 900 sn koşusunda Dashboard p95 BLOCKED kaldı. Nedenleri ürün kusuru değil, ölçümün iki ön koşuluydu. `3ce24b5` koşularında pencere simge durumundaydı, grafik ekranda olmadığı için ölçüm başlamadı. `484e23f` koşularında Genel bakış grafik yerine `Birden fazla bağdaştırıcıda varsayılan rota kaydı var` uyarısını gösterdi. Host'ta fiziksel Ethernet'in yanında LogMeIn Hamachi bağdaştırıcısında da IPv4 ve IPv6 varsayılan rota var. Ürün bu durumda bağdaştırıcıyı tahmin etmez, kullanıcıdan açık seçim ister. Bu davranış `telemetry.test.ts` içinde test edilir. Genel bakıştaki bağdaştırıcı listesinden UI otomasyonuyla Ethernet seçildi ve grafik göründü.

**PASS · Dashboard p95.** Ölçüm, kurulu WPF/WebView2 penceresinde Genel bakış bağlantısının çağrılmasından grafiğin görünmesine, hizmetin `Bağlı` olmasına ve DWM karesine kadar geçen süredir. 22 geçiş yapılır, ilk 2'si ısınma sayılır. Sınır 1.500 ms.

- Yüksüz: p95 72,1 ms, en kötü 213,2 ms.
- Peer → Test 468 MiB/s, 900 sn koşunun ortasında: p95 156,4 ms, en kötü 244,3 ms. Desktop + WebView2 tepe 263.360.512 B, PASS.
- Test → Peer 1.193 MiB/s, 900 sn koşunun ortasında: p95 222,2 ms, en kötü 222,9 ms. Desktop + WebView2 tepe 281.907.200 B, PASS.

Grafik görünürken Desktop belleği, grafiksiz koşulara (≤208 MB) göre yükseldi, ama 350 MB sınırının altında kaldı. Hizmet tepe özel WS bu iki koşuda 88.825.856 ve 79.032.320 B.

### 19 Aralık 2026 — `484e23f` matrisi, Idle FAIL ve iki kök neden

**`484e23f` Hyper-V eşli 24 hücre: 18 PASS, 6 FAIL.** Topoloji fiziksel host ve aynı host üzerindeki Hyper-V eşi. Bu sonuç bağımsız fiziksel eş kanıtı sayılmaz. Bütün hücrelerde ETW, FIFO, yaşam döngüsü ve kalıcılık kaybı 0. Hizmet CPU ortalaması %0,27–0,46, hizmet tepe özel WS yaklaşık 72 MB, kuyruk p95 1 ms, IPC p95 ≤1,04 ms. TCP hücreleri eş NIC yakalamasıyla koşuldu.

| Grup | Sonuç |
|---|---|
| TCP IPv4, iki yön, 1/10/25 MiB/s | 6/6 PASS |
| TCP IPv6, iki yön, 1/10/25 MiB/s | 5 PASS, 1 FAIL · `TCP-IPv6-Peer-10` 26 B Unknown |
| UDP Test → Peer, iki aile | 6/6 PASS, sıra kusuru 0 |
| UDP Peer → Test 1 MiB/s, iki aile | 2/2 PASS |
| UDP Peer → Test 10/25 MiB/s, iki aile | 4 FAIL · Missing ve Duplicate 0, Reordered 114, 1.242, 12 ve 106. `UDP-IPv4-Peer-10` ayrıca 42 B Unknown |

Dört UDP sıra FAIL'i `3ce24b5` matrisindeki hücrelerle aynı. Kusur yalnız Hyper-V eşinden host'a teslim yönünde ortaya çıkıyor, eş NIC gönderim sırası temiz. Bu kabul bağımsız fiziksel eş gerektirir; sanal ortamda PASS sayılmadı. İki Unknown hücresi aynı aday ve aynı ayarlarla yeniden koşuldu. `TCP-IPv6-Peer-10` PASS, Unknown 0. `UDP-IPv4-Peer-10` Unknown 0, yalnız 114 sırasız datagram nedeniyle FAIL. İlk koşuların FAIL kayıtları korunur.

**Unknown kök nedeni: alım olayında bağlantı kimliği okunmuyordu.** Ürünün her çerçevede yayınladığı ret kayıtları için matrisle birlikte salt okunur bir tanılama kaydedicisi çalıştı. Kaydedici şu olayı yakaladı: 3,4 sn yaşayan bir süreç, ETW stop başlığından 41 ms sonra 42 B TCP alımı (olay 11) aldı. Neden `after-stop`, tanık `not-tcp-send`. Kapanış sonrası atıf yalnız TCP gönderiminde (10/26) bağlantı kanıtı arıyordu. Alım olayları için yalnız PID ve boyut kopyalanıyordu, bağlantı kimliği hiç okunmuyordu. Aynı soketin uç nokta sırası Hyper-V eşinde gerçek ETW ile doğrulandı. IPv4 ve IPv6 bağlantı (12/28), gönderim (10/26), alım (11/27) ve kopma (13/29) olayları aynı daddr, saddr, dport, sport dörtlüsünü taşıdı. Windows manifestine göre alım ve kopma olayları aynı şablonu kullanır; connid IPv4'te 24, IPv6'da 48. bayttadır.

**Düzeltme.** Alım olaylarında da bağlantı kimliği okunur. Kapanış sonrası alım, gönderimle aynı kurallarla eski sürece bağlanır:

- aynı bağlantı süreç neslinin içinde açılmış olmalı,
- alım kopmadan önce gelmiş olmalı,
- bağlantı kimliği ve süreç nesli çakışmamalı.

Kanıt yoksa bayt Unknown kalır. Zaman toleransı eklenmedi. UDP için bağlantı tanığı yoktur, ret nedeni `not-tcp-data` olarak raporlanır. Tanılamaya `tcpReceivesWithIdentity` sayacı eklendi.

**FAIL · Resmî Idle 600 sn (`484e23f`).** 60 örnek, örnekleme boşluğu 0, hizmet CPU %0,2678, hizmet tepe özel WS 76.845.056 B, telemetri kesintisiz, uyku olayı 0. Desktop + WebView2 tepe özel WS 365.948.928 B, sınır 350.000.000 B. Pencere açıktı ve Genel bakış grafiği görünüyordu.

**Desktop bellek kök nedeni: V8 heap politikası.** Salt okunur 2 dakikalık izde Desktop özel WS 72 MB ve GPU süreci 130–145 MB sabit kaldı. Renderer dakikada yaklaşık 1,5 MB büyüdü, 275 MB'ta 216 MB'a düştü, sonra yeniden büyüdü. Toplam 304–363 MiB arasında salındı. Kurulu arayüz dosyaları sentetik telemetriyle Chromium'da 20–30 dk koşuldu:

| Koşu | GC sonrası canlı JS | V8 heap toplamı | Renderer özel bellek |
|---|---|---|---|
| Genel bakış, zorlanmış GC | 8,2 → 9,9 MB, sabit | 11 MB | — |
| Genel bakış, doğal GC | — | 70 MB | 137 MB, artıyor |
| Grafiksiz Raporlar, doğal GC | — | 71 MB | 143 MB, artıyor |
| Genel bakış, boş uygulama ve bağlantı listesi | — | 70 MB | 138,5 MB, artıyor |
| Genel bakış, `--js-flags=--optimize-for-size` | — | 20 MB | 74 MB, yavaş artış (10. dk 68 MB) |

Değerler 20. dakikadandır. Sayfada sızıntı yok. DOM düğümü ve dinleyici sayısı sabit. Büyüme grafikten veya veri miktarından da gelmiyor. Etken, saniyelik sorguların ürettiği kısa ömürlü nesneler ve V8'in heap'i fiziksel belleğe göre büyütüp büyük toplamayı ertelemesi. Bu yüzden 16 GiB VM'de 168–198 MB olan değer, 31 GB fiziksel host'ta saatler içinde sınırı aştı. Desktop artık WebView2'ye yalnız `--js-flags=--optimize-for-size` bayrağını verir. Web özelliği, köken, izin veya güvenlik ayarı değişmedi.

**Yerel doğrulama.** ApplicationMeter testleri 77/77 PASS. Alım kurtarması IPv4/IPv6, connid'li ve connid'siz olarak test edildi. Kopma sonrası, açılışsız, farklı soket ve süreç ömrü dışında açılış durumları Unknown kalır. Ölçüm kanıtı ve tanılama araçları Git dışında. Yeni aday mühürlenip kurulunca matris, yüksek yük, Dashboard, Idle, Normal ve 24 saat soak bu adayla yeniden koşulur. `484e23f` Idle FAIL kaydı korunur.

**Aday `163b53c`.** İki düzeltme `163b53ce3769b19b5197e0a245c32144256f03c4` olarak mühürlendi. Mühür SHA-256 `6A7EB8388ED5ADA6E43E35A31E7D79D0175C9AE97356CF6A81CA0F4D61DDCF73`, MSI `CBF9410BE6C2D8BE4624B9830A4DCF1C3663BE8829387C07E40E34D2F9648A70`, Burn `8B36F7E243370F032079E269FFC94C5C9D8E57A3582C9B278AFD60A4ADFF659B`, Desktop EXE `D493C19C6A6D83CDA2AFBD4ED5105FF2310A3F277E2BAEF2849FF0595F557B7D`, Service EXE `9F91835AA361D043468F2A15873FFC5BFB5682CE26513452CE904B48E937BEF1`. Paket ve EXE'ler imzasız (onaylı kapsam istisnası). CI ve CodeQL başarılı. Yönetici kurulum görüntüsüyle çıkarılan 928 dosyalık envanterde 484e23f'e göre yalnız 19 WireVanta derlemesi değişti, arayüz dosyaları aynı. Envanter yöntemi 484e23f'te mevcut manifestle 0 farkla doğrulandı. Host yükseltmesi UAC onayı bekliyor. İlk onay penceresi yanıtsız kapandı, host'ta değişiklik olmadı.

### 19 Aralık 2026 — `163b53c` yükseltmesi, Idle, Normal, matris ve yüksek yük

**PASS · Veri koruma ve yükseltme.** İkinci UAC onayıyla tek yönetici oturumunda iki iş yapıldı. Önce `484e23f` yükseltmesinden bekleyen salt okunur veri karşılaştırması koşuldu. Canlı veritabanı ile yükseltme öncesi çevrimiçi yedek aynı kesimde birebir eşleşti: 220.469 kullanım kovası, ayar, kota ve güvenlik duvarı tabloları, iki tarafta bütünlük `ok`. Ardından `484e23f → 163b53c` aynı sürüm yükseltmesi yapıldı. Eski paket envanteri, çevrimiçi SQLite yedeği ve bağımsız geri yükleme bütünlüğü, Burn ve MSI çıkış kodu 0. Kurulu 928 dosya mühürlü envanterle eşleşti. Yeni PackageCode ve Burn kaydı, Başlat simgesi, SQLite verisi, tercihler, Readers, güvenlik duvarı, LocalService ve IPC 1.12 PASS. Kurulu Desktop WebView2'yi `--js-flags=--optimize-for-size` ile başlattı.

**BLOCKED · İlk Idle 600 sn (`2131cffc`).** 60 örnek, hizmet CPU %0,2953, hizmet tepe özel WS 95.739.904 B, Desktop + WebView2 tepe 232.783.872 B, telemetri kesintisiz, uyku olayı 0. İlk örnekte host WMI sorgusu soğuk başlangıçta 5 sn zaman aşımına uğradı ve bir örnekleme hatası kaydedildi. Ölçüm düzeneği hatalı örnekli koşuyu kabul etmez. Ürün kusuru değil. Düzenek pencere açılmadan önce iki WMI sınıfını bir kez sorgulayarak ısınacak şekilde düzeltildi. Eşik ve örnek aralığı değişmedi. Kayıt korunur.

**PASS · Resmî Idle 600 sn (`c0f95c3d`).** 60 örnek, örnekleme boşluğu ve hatası 0, hizmet CPU %0,2921 (sınır %1), hizmet tepe özel WS 84.148.224 B, Desktop + WebView2 tepe 237.002.752 B, telemetri 61 çerçeve kesintisiz, uyku olayı 0. `484e23f`'te 365.948.928 B olan Desktop tepesi sınırın altına indi.

**PASS · Normal yük 1.800 sn (`bd39d241`).** 180 örnek, örnekleme hatası 0, hizmet CPU %0,3116 (sınır %3), hizmet tepe özel WS 84.443.136 B, Desktop + WebView2 tepe 239.722.496 B, 60/60 yük döngüsü ve 60/60 eş makbuzu, telemetri kesintisiz, uyku olayı 0.

**`163b53c` Hyper-V eşli 24 hücre: 20 PASS, 4 FAIL.** Bu sonuç bağımsız fiziksel eş kanıtı sayılmaz. TCP hücreleri eş NIC yakalamasıyla koşuldu. Bütün hücrelerde ETW, FIFO, yaşam döngüsü ve kalıcılık kaybı 0, Unknown 0. Hizmet CPU ortalaması %0,28–0,38, hizmet tepe özel WS 72,3–83,0 MB, kuyruk p95 1 ms, IPC p95 0,71–0,88 ms. Atıf farkı en çok %0,000023, adaptör farkı en çok %0,0014.

| Grup | Sonuç |
|---|---|
| TCP IPv4 ve IPv6, iki yön, 1/10/25 MiB/s | 12/12 PASS, Unknown 0 |
| UDP Test → Peer, iki aile | 6/6 PASS, sıra kusuru 0 |
| UDP Peer → Test 1 MiB/s, iki aile | 2/2 PASS |
| UDP Peer → Test 10/25 MiB/s, iki aile | 4 FAIL · Missing ve Duplicate 0, Reordered IPv4 142 ve 337, IPv6 51 ve 792 |

`484e23f`'te Unknown veren `TCP-IPv6-Peer-10` ve `UDP-IPv4-Peer-10` hücreleri ilk koşuda Unknown 0 verdi. Salt okunur ret kaydedicisi `163b53c` kurulumundan sonra hiç ret kaydetmedi. Aynı sürede kapanış sonrası iki 42 B TCP alımı (olay 11), stop başlığından 40–45 ms sonra, `endpoint-tuple` tanığıyla eski sürece bağlandı. Bu, `484e23f` matrisinde Unknown kalan olay tipiyle aynı. Yükseltmeden önceki yedi ret (olay 11/27, 24–42 B, tanık `not-tcp-send`) eski adaya aittir. Dört UDP FAIL'i önceki iki adaydaki hücrelerle aynı: yalnız Hyper-V eşinden host'a teslim yönünde sıra bozulması. Bu kabul bağımsız fiziksel eş gerektirir; sanal ortamda PASS sayılmadı ve FAIL kayıtları korunur.

**Yüksek yük (`hl163b53c`).** TCP4, kapasitenin %60 ve %85'i, `484e23f` ile aynı topoloji ve hızlarda altı koşu. Yüksek yükte eş NIC yakalaması kullanılmadı. Her koşuda ETW, FIFO, yaşam döngüsü ve kalıcılık kaybı 0, Unknown 0, atıf farkı 0, adaptör farkı ≤%0,0000030, kuyruk p95 1 ms, IPC p95 ≤0,99 ms. Desktop + WebView2 tepe özel WS her koşuda 350 MB sınırının altında.

| Yön ve hız | Süre | Karar | Hizmet CPU | Hizmet tepe özel WS | Desktop + WebView2 tepe | Dashboard p95 / en kötü |
|---|---|---|---|---|---|---|
| Peer → Test 468 MiB/s | 300 sn | BLOCKED · TCP yeniden iletimi | %0,39 | 79.187.968 B | 227.250.176 B | — |
| Peer → Test 330 MiB/s | 300 sn | BLOCKED · TCP yeniden iletimi | %0,35 | 78.589.952 B | 226.684.928 B | — |
| Test → Peer 842 MiB/s | 300 sn | BLOCKED · TCP yeniden iletimi | %0,39 | 79.257.600 B | 230.260.736 B | — |
| Test → Peer 1.193 MiB/s | 300 sn | BLOCKED · TCP yeniden iletimi | %0,43 | 84.549.632 B | 231.006.208 B | — |
| Peer → Test 468 MiB/s | 900 sn | BLOCKED · TCP yeniden iletimi | %0,31 | 84.766.720 B | 256.942.080 B | **PASS** · 223,1 / 243,5 ms |
| Test → Peer 1.193 MiB/s | 900 sn | BLOCKED · TCP yeniden iletimi | %0,36 | 84.844.544 B | 242.331.648 B | **PASS** · 196,8 / 200,9 ms |

Yük kararları `484e23f`'teki gibi host genelindeki TCP yeniden iletim sayacı nedeniyle ortam BLOCKED'ıdır. Değerlendirici bu sayacı kural gereği ortam bulgusu olarak işaretler, kural gevşetilmedi. Dashboard ölçümü yükün ortasında, pencere açık ve Genel bakışta Ethernet seçiliyken yapıldı. 900 sn koşularda grafik görünürken Desktop tepesi `484e23f`'teki 263,4 ve 281,9 MB'tan 256,9 ve 242,3 MB'a indi. Koşu satırlarının toplu günlük dosyasına yazımı, aynı dosyayı izleyen bir okuyucunun kilidi nedeniyle başarısız oldu. Kararlar her koşunun hash'li `summary.json` kanıtından okundu.

### 19 Aralık 2026 — `163b53c` soak BLOCKED ve canlı grafik bellek kusuru

**BLOCKED · 86.400 sn soak (`5ecd00c7`).** Koşu 10.19.25Z'de başladı, 13.910 sn sonra 14.11.15Z'de yük döngüsü kayıt dosyasına yazamayınca durdu. `Add-Content` dosyanın başka bir süreç tarafından kullanıldığını bildirdi. Dosyayı 30 sn'de bir okuyan izleme aracımın (Git Bash `wc`/`sed`) okuma tanıtıcısı, PowerShell `Add-Content`'in paylaşım kipiyle çakışıyor. Bu çakışma ayrı bir denemede doğrulandı: Git Bash okuyucusu açıkken `Add-Content` IOException verdi, paylaşımlı açılışla ekleme başarılı oldu. Yüksek yük toplu günlüğünün yazılamaması da aynı nedendendi. Durana kadar 1.392 örnek, örnekleme boşluğu 0, hizmet CPU %0,3104, hizmet tepe özel WS 83.181.568 B, Desktop + WebView2 tepe 294.756.352 B, yük döngüsü 463 PASS ve 0 FAIL, eş 464 PASS, uyku olayı 0. Ürün kusuru değil, ölçüm aracı hatası. BLOCKED kaydı korunur. Düzenek artık satırları paylaşımlı açılış ve kısa yeniden denemeyle ekler, kayıt içeriği ve eşikler aynıdır. İzleme araçları düzeneğin yazdığı dosyaları kilitleyecek biçimde okumaz.

**Kusur · Desktop renderer belleği canlı grafikle sürekli büyüyor.** Soak sırasında Desktop + WebView2 toplamı 232 MB'tan 294,8 MB'a saatte yaklaşık 12 MB arttı. Süreç bazında Desktop .NET süreci 75,5 MB, WebView2 ana süreci 18,7 MB ve GPU süreci 20–23 MB sabit kaldı, büyüyen tek süreç renderer'dı (143,5 → 162,5 MB, 90 dk). Bu hızla 350 MB sınırı soak'ın yaklaşık 9. saatinde aşılacaktı. Kurulu arayüz dosyalarıyla Chromium'da dakikada bir zorlanmış GC'li koşuda da renderer saatte yaklaşık 13 MB büyüdü. Aynı sürede GC sonrası canlı JS heap 9,5 → 10,2 MB ve DOM düğüm sayısı sabit kaldı. Büyüme JS heap dışındaydı.

**Kök neden.** Etken, canlı hız grafiğinin her saniye ürettiği benzersiz zaman ekseni etiketleri. ECharts her eksen etiketi metnini canvas `measureText` ile ölçer, renderer her farklı metin için yerel önbellek tutar. Saat etiketleri (`ss:dd:sn`) ve zaman ekseninin uç değerleri her saniye yeni metin üretir. Hızlandırılmış sondalarda (aynı seçenek yapısı, aksi yazılmadıkça saniyede 100 güncelleme, 30 sn'de bir zorlanmış GC) renderer belleği şöyle davrandı:

| Varyant | Renderer, 7–9 dk |
|---|---|
| Uygulamadaki seçenekler, SVG | 38 → 157 MB, tabanı yükselen testere dişi |
| Uygulamadaki seçenekler, SVG ve canvas, saniyede 20 | 37 → 87 ve 36 → 73 MB, büyüyor |
| Yalnız veri güncellemesi | uygulamadakiyle aynı |
| Uç etiketleri gizli | uygulamadakiyle aynı |
| 10 sn'ye hizalı pencere | yarı hızda büyüyor |
| y ekseni sabit metin | uygulamadakiyle aynı |
| x ekseni sabit metin | ~50 MB, düz |
| x ekseni Intl ile ama 60 farklı metin | ~52 MB, düz |
| x ekseni Intl olmadan benzersiz metin | büyüyor |
| x ekseni göreli etiket | ~50 MB, düz |

Intl biçimlendiricilerinin her saniye yeniden oluşturulması etken değil (saniyede 200 oluşturmada 7 dk'da +1,1 MB). Her saniye değişen DOM metni de büyümüyor. 484e23f raporundaki "büyüme grafikten gelmiyor" yargısı, V8 heap ertelemesinin baskın olduğu kısa sondaya dayanıyordu. Bayraklı uzun ölçümde geriye kalan büyüme grafiğin etiketlerinden geliyor.

**Düzeltme.** Canlı hız grafiğinin x ekseni artık en yeni örneğe göre göreli bir değer eksenidir. Tikler sabit adımlarla (5, 10, 15, 30, 60, 120, 180 veya 300 sn) sıfıra hizalanır. Etiketler kullanıcı dilinde `Intl.RelativeTimeFormat` ile yazılır, örneğin "şimdi", "15 sn. önce", "1 dk. önce". Gün boyu güncellemede üç dilde üretilen farklı etiket sayısı 400'ün altında kalır. İpucu, üzerine gelinen örneğin mutlak saatini göstermeye devam eder. Geçmiş, Raporlar ve gecikme grafikleri değişmedi. Hizmet, IPC, güvenlik ve WebView2 ayarı değişmedi.

**Yerel doğrulama.** Kurulu `163b53c` arayüzü ile düzeltilmiş build, Chromium'da sahte saatle hızlandırılmış 1 Hz telemetriyle karşılaştırıldı (`--optimize-for-size`, 10 simüle dakikada bir zorlanmış GC). Eski arayüzde renderer 340 simüle dakikada 85,6 → 172,0 MB doğrusal büyüdü, düzeltilmiş arayüzde 67–78 MB'ta kaldı. DOM düğüm sayısı ikisinde de sabit. Frontend tip denetimi, lint, biçim ve 18 birim testi PASS. Etiket kümesinin sınırlı kaldığını yeni birim testi doğrular. Düzeltme yeni mühürlü aday gerektirir. Yükseltme, Idle, Normal, matris, yüksek yük ve 24 saat soak yeni adayla yeniden koşulur.

### 19 Aralık 2026 — `1cc46b4` adayı, kurulum ve soak durumu

**Aday.** `1cc46b42ffa859a077b2543f3691353ec9faf163` temiz ağaçtan mühürlendi. Mühür manifesti `B56A0614…EB9BA`, MSI `C0FBDE7D…E0219` (PackageCode `{2BCD11F6-60D7-4C9A-8FA0-5C809F40CEF3}`), Burn `A8BB4716…C736E`. Metadata PASS, 7 dosya, 158 SBOM bileşeni. Tüm ikili dosyalar imzasız (NotSigned), onaylı kapsam istisnası. `msiexec /a` ile çıkarılan 928 dosyanın 34'ü `163b53c`'ten farklı: sürüm damgalı 19 derleme ve hash'li adları değişen 15 arayüz dosyası. Hizmet kaynak kodu `163b53c` ile aynı.

**FAIL · aynı sürümde yeniden kurulumla yükseltme (`9e7f1a36`).** `REINSTALL=ALL REINSTALLMODE=vemus` ile Burn ve MSI 0 çıkış kodu verdi, ancak özellik "Advertise" durumunda kaldı ve 34 dosya eski haliyle durdu. Aynı ProductCode ve sürümde yeniden kurulum bileşen ekleyip kaldıramaz. Vite dosya adları değişince yeni bileşenler kurulmadı. Düzenek kurulu dosyaları manifestle karşılaştırıp kusuru yakaladı ve `163b53c`'e geri döndü. Geri dönüş PASS, veri parmak izi değişmedi. FAIL kaydı korunur.

**PASS · veri korumalı kaldırma ve temiz kurulum (`3fd00a07`).** Sıra: eski envanter, çevrimiçi SQLite yedeği ve geri yükleme denetimi, önbellekteki Burn ile `/uninstall /quiet` (veri korunur), ürün, kayıt, hizmet ve program dosyalarının gittiğinin ve veri parmak izinin değişmediğinin doğrulanması, yeni Burn ile temiz `/install`, önbellek MSI hash'i, Readers üyelerinin SID ile yeniden eklenmesi, yeni envanter ve karşılaştırma. Sonuç PASS: 928 dosya manifestle eşleşti, yeni PackageCode ve Burn kaydı, Başlat simgesi, SQLite verisi, tercihler, Readers üyeleri, güvenlik duvarı kuralları, LocalService ve IPC 1.12 korundu. Kaldırma, kurulumun sahip olduğu `WireVanta Readers` grubunu da kaldırır, temiz kurulum grubu yeni SID ile yeniden oluşturur. Üyelerin yeni grubu belirteçlerinde görmesi için Windows oturumunu yeniden açmaları gerekir. Bu davranış kurulum belgesine eklendi.

**Soak kabul süresi.** Proje sahibi 19 Aralık 2026'da v1.1.0 soak kabul süresini 86.400 sn'den 3.600 sn'ye indirdi. Plan belgeleri aynı değişiklikte güncellendi. Kaynak, örnekleme, kesintisizlik, atıf ve kayıp eşikleri değişmedi. `1cc46b4` için 86.400 sn koşulmadı. `163b53c` soak kaydı 3,86. saatte BLOCKED olarak kalır. Bu adayda Desktop bellek düzeltmesinin kanıtı Idle ve Normal koşularındaki Desktop + WebView2 ölçümüdür. Bir saatten uzun süreli kaynak kararlılığı ölçümle doğrulanmadı. Proje sahibi bu kararı 20 Aralık 2026'da yazılı olarak doğruladı. 3.600 sn koşusu v1.1.0 için yeterli kabul kanıtıdır, 24 saatlik koşu yayın veya kapanış engeli değildir.

### 19 Aralık 2026 — `1cc46b4` Idle, Normal, 2 saatlik süreli koşu ve matris

Koşular host'ta kurulu `1cc46b4` ile, Readers üyeliği için Windows oturumu yenilendikten sonra, Desktop açık ve Genel bakışta Ethernet seçiliyken yapıldı. Eşikler ve düzenek önceki adaylarla aynı. Kullanıcı koşular sırasında Discord ve Steam indirmesi gibi kendi işlerini kullandı.

| Koşu | Sonuç | Hizmet CPU | Hizmet tepe özel WS | Desktop + WebView2 tepe | Diğer |
|---|---|---|---|---|---|
| Idle 600 sn (`ab2ba0d2`) | PASS | %0,2569 | 89.313.280 B | 232.402.944 B | Örnekleme boşluğu 0 |
| Normal 1.800 sn (`1dac851a`) | PASS | %0,2622 | 77.766.656 B | 230.719.488 B | Yük döngüsü 60 PASS / 0 FAIL, örnekleme boşluğu 0 |

Desktop + WebView2 tepesi `163b53c`'teki 237,0 MB Idle değerinin altında kaldı.

**FAIL · 7.200 sn süreli koşu (`28622de7`).** Düzenek kararı FAIL: 1 telemetri çerçevesi hazır değil veya bayat, 1 Named Pipe hatası, 6 yük döngüsü atıf veya bayt hatası. Ortam bulguları örnekleme ve telemetri sürekliliği, 2 örnekleme hatası, 240 döngünün 215'i. Koşu 6.500,9 sn'de gözlemci ve yük süreçlerinin hata çıkışıyla durdu. Kayıt FAIL olarak korunur, eşik veya karar değiştirilmedi.

Kanıtın zaman çizelgesi: ilk 93 dakikada (16.48–18.21Z) 186 yük döngüsü ve tüm örnekler hatasız, host'ta kullanılabilir bellek 10,3–14,0 GB. 18.15Z'den itibaren kullanıcının açtığı geliştirme araçları (VS Code, NetBeans, Java, 3 GB'lık bir Node süreci ve tarayıcı) ile kullanılabilir bellek 18.18Z'de 6,7 GB'a, 18.22Z'de 4,0 GB'a, 18.35Z'de 42 MiB'a düştü. Altı başarısız döngünün tamamı 18.22–18.36Z arasında ve hepsinde soket baytı 0, yani yük istemcisi trafik üretemeden süre doldu. İki örnekleme hatası aynı aralıkta okuma zaman aşımı. Named Pipe hatası 18.37.12Z'de gözlemci istemcisinin gRPC çağrısının "The request was aborted" ile kesilmesi. Bu süre boyunca Windows çalışma kümelerini kırptı: hizmet 69 → 45 MB, Desktop 141 → 112 MB. Hizmet süreci yeniden başlamadı (aynı PID), uyku olayı yok, eş döngüleri 212 PASS ve 0 FAIL. Tüm koşu boyunca hizmet CPU ortalaması %0,2863, hizmet tepe özel WS 76.845.056 B, Desktop + WebView2 tepe 166.092.800 B, örnekleme boşluğu 0.

Yorum: Başarısızlıklar yalnız host belleğinin tükendiği 15 dakikalık pencerede oluştu. Ürün süreçleri bu sırada çökmedi ve bellek bütçelerini aşmadı. Yine de 7.200 sn koşu tamamlanmadığı için bu koşu PASS sayılmaz.

**Hyper-V eşli 24 hücre (`hv1cc46b4`, her hücre 300 sn, eş yakalamalı).** İlk turda 16 PASS, 4 UDP sıra FAIL, 3 BLOCKED, 1 FAIL. Tekrar edilen dört hücre aynı ayarlarla PASS verdi. Son karar 20 PASS ve 4 UDP sıra FAIL. 24 hücrenin hepsinde ETW, kuyruk, yaşam döngüsü ve kalıcılık kaybı 0. Hizmet CPU ortalaması %0,27–0,33 arası. Atıf ve adaptör farkı tüm hücrelerde sınırların çok altında.

| Hücre | İlk tur | Neden | Tekrar |
|---|---|---|---|
| TCP-IPv4-Test-1 | BLOCKED | Hücre çalışırken operatör (Claude) zamanı yanlış okuyup ölçüm süreçlerini durdurdu. Ürünle ilgisi yok | PASS |
| TCP-IPv4-Peer-1 | FAIL | 18.56.06Z'de host genelinde 24 B alım ve 24 B gönderim Unknown kaldı. Test akışının atıf farkı 0. Aynı anda git, başka Claude oturumları, Steam ve Discord çalışıyordu. Kimliği kanıtlanamayan kısa ömürlü bir süreç trafiği tasarım gereği Unknown kalır | PASS, Unknown 0 |
| TCP-IPv4-Test-25 | BLOCKED | Host kaynaklı yakalamada 1 TCP yeniden iletimi, ortam kuralı | PASS |
| TCP-IPv6-Test-25 | BLOCKED | Host kaynaklı yakalamada 46 TCP yeniden iletimi, ortam kuralı | PASS |
| UDP-IPv4-Peer-10 | FAIL | 384.000 datagram, Missing 0, Duplicate 0, Reordered 221 | Tekrar edilmedi |
| UDP-IPv4-Peer-25 | FAIL | 960.000 datagram, Missing 0, Duplicate 0, Reordered 487 | Tekrar edilmedi |
| UDP-IPv6-Peer-10 | FAIL | 384.000 datagram, Missing 0, Duplicate 0, Reordered 50 | Tekrar edilmedi |
| UDP-IPv6-Peer-25 | FAIL | 960.000 datagram, Missing 0, Duplicate 0, Reordered 435 | Tekrar edilmedi |

Geri kalan 16 hücre ilk turda PASS. UDP sıra FAIL'leri `163b53c` ve `484e23f` matrisleriyle aynı yerde: eşten host'a UDP alımında Hyper-V sanal anahtarının alım yolu. Datagramların hepsi bir kez ulaştı, yalnız sıra değişti. Gerçek ağ kartında doğrulama bağımsız fiziksel eş gerektirir, aynı Hyper-V yolunda tekrar sonucu değiştirmez. Kural gevşetilmedi, dört hücre FAIL olarak kalır.

### 19 Aralık 2026 — `1cc46b4` 3.600 sn soak

**PASS · Soak 3.600 sn (`cf3cc76c`).** Proje sahibinin 19 Aralık 2026 kararıyla v1.1.0 soak kabul süresi 3.600 sn. Eşikler değişmedi. Koşu matris tekrarlarından hemen sonra, kurulu `1cc46b4` hizmetinde ve aynı hizmet neslinde (PID 46132, nesil 15.46.30Z) 21.20.28Z ile 22.20.43Z arasında yapıldı. Hyper-V eşi yankı döngülerini bağımsız soket makbuzuyla doğruladı. Desktop açıktı, Genel bakışta Ethernet seçiliydi.

| Ölçüm | Sonuç | Sınır |
|---|---|---|
| Süre | 3.600,010 sn, 360 örnek, 361 telemetri çerçevesi | 3.600 sn |
| Örnekleme | Boşluk 0, kaçan yuva 0, örnek hatası 0, son aralık 9.485 ms | 10 sn hedef, 15 sn kesintisizlik |
| Hizmet CPU ortalaması | %0,2805 | ≤%3 |
| Hizmet tepe özel WS | 75.489.280 B | <150 MB |
| Desktop + WebView2 tepe özel WS | 156.172.288 B | <350 MB |
| Yük döngüsü | 120/120, eş makbuzu 120/120, hata 0 | 120 |
| Telemetri | Kesintisiz, bozuk çerçeve 0, pipe hatası 0, uyku olayı 0 | — |

Bu koşu v1.1.0 soak kapısını `1cc46b4` için kapatır. Aynı adayın 7.200 sn FAIL kaydı ve `163b53c` 86.400 sn BLOCKED kaydı tarihsel olarak korunur. 86.400 sn soak bu aday için koşulmadı.

### 19 Aralık 2026 — `1cc46b4` yüksek yük ve Runtime bulunmayan çevrimdışı kurulum

**Yüksek yük (`hl1cc46b4`).** TCP4, 900 sn, Dashboard ölçümlü iki koşu. `163b53c` ile aynı topoloji ve hızlar. Eş NIC yakalaması kullanılmadı.

| Koşu | Ölçülen MiB/s | Kayıp ETW/FIFO/yaşam döngüsü/kalıcılık | Atıf farkı | Adaptör farkı | Kuyruk p95 | Hizmet CPU | Desktop + WebView2 tepe | Dashboard p95 | Karar |
|---|---:|---|---:|---:|---:|---:|---:|---:|---|
| Eş → host 468 MiB/s | 467,997 | 0/0/0/0 | 0 | %0,000069 | 1 ms | %0,324 | 171.888.640 B PASS | 127,254 ms PASS | BLOCKED · alıcıda TCP yeniden iletimi |
| Host → eş 1.193 MiB/s | 1.192,984 | 0/0/0/0 | 0 | %0,000039 | 1 ms | %0,359 | 184.295.424 B PASS | 194,375 ms PASS | BLOCKED · göndericide TCP yeniden iletimi |

Ürün ölçütlerinin hepsi sınırlar içinde. Karar, `484e23f` ve `163b53c`'deki gibi host genelindeki TCP yeniden iletim sayacı nedeniyle ortam BLOCKED'ıdır. Kural gevşetilmedi. Desktop tepesi canlı grafik düzeltmesinden sonra `163b53c`'deki 256,9 ve 242,3 MB'tan 171,9 ve 184,3 MB'a indi.

**BLOCKED · Runtime bulunmayan çevrimdışı kurulum (Hyper-V eşi).** WebView2 Runtime bulunmayan ve internet erişimi olmayan eşte (Windows Server 2022 Standard Evaluation, build 20348.587, 3 güncelleme) mühürlü Burn `/quiet` ile kuruldu. Ön kontrol: Burn SHA-256 eşleşti, WebView2 yok, 443 erişimi yok, DNS yanıtı yok.

- PASS · Burn gömülü çevrimdışı WebView2 Runtime'ı ağsız kurdu, çıkış 0, sürüm 158.0.4370.45.
- FAIL (ortam) · WireVanta MSI `CheckServiceStorage` özel eyleminde 1722/1603 ile durdu. Hizmet ikilisi .NET 10 çalışma zamanının iç hatasıyla (0x80131506, .NET Runtime olayı 1023) kapandı. Aynı eşte ürünle ilgisiz .NET 10 kabul aracı da aynı kodla kapandı. Yamasız Server 2022 .NET 10 ikililerini çalıştırmıyor, bu eşte yankı aracı da bu yüzden .NET Framework ile yazılmıştı.
- PASS · Geri alma temiz: hizmet, program dizini, veri dizini, Readers grubu ve ürün kaydı yok. Kalıcı WebView2 Runtime yerinde kaldı.

Ürün hedefi Windows 11 x64. Windows 11 WebView2 Runtime'ı işletim sistemiyle getirir ve desteklenen bir kaldırma yolu yoktur. Runtime bulunmayan, güncel ve hedef sürümde bir Windows imajı ayrı izin gerektirir. Uçtan uca Runtime yok senaryosu bu nedenle BLOCKED kalır. Burn'ün çevrimdışı Runtime zinciri ve başarısız kurulumda temiz geri alma kanıtlandı.

### 19 Aralık 2026 — `1cc46b4` fiziksel uyku/devam

**PASS · Gerçek S3 uyku/devam (`82a62e03`).** Kullanıcı önceden bilgilendirildi. Ana Windows'ta kurulu `1cc46b4` hizmeti açıkken `SetSuspendState` ile gerçek S3 uykusu istendi. Uyandırma `WakeToRun` zamanlanmış göreviyle yapıldı. Güç ayarı değiştirilmedi.

| Kontrol | Sonuç |
|---|---|
| Uykudan önce eş trafiği (TCP/UDP × IPv4/IPv6, 589.824 B) | 4/4 PASS, socket ile ETW eşleşti, kayıp 0 |
| Windows güç geçişi | Kernel-Power 42 (uyku, Application API) → 107 (sürdürme). Power-Troubleshooter 1: uyku 23.06.56,51Z, uyanma 23.08.11,51Z, gerçek süre 75,0 sn, kaynak WireVanta uyandırma zamanlayıcısı |
| Oran tabanı | Uykudan önce Ready > 0 çerçeve, devamdan sonraki ilk çerçevede Ready = 0 ve Total > 0, ardından 214 hazır çerçeve (adaptör `ready`). Toplam 379 çerçeve |
| Kayıp sayaçları | ETW ve kuyruk kaybı uyku boyunca değişmedi |
| Devamdan sonra eş trafiği | 4/4 PASS |
| Bağımsız eş makbuzu | 2/2 döngü, 589.824 B gönderildi ve alındı |

Kernel-Power 107 olayının zaman damgası sistem saati eşitlenmeden önce yazıldı. Windows 23.08.08Z'de saati 59,4 sn ileri aldı (Kernel-General 1). Değerlendiricinin olay damgalarından hesapladığı 5.047 ms bu nedenle kısa görünür. Gerçek uyku süresi Power-Troubleshooter kaydındaki 75,0 sn'dir.

Ölçüm aracı düzeltmeleri, ürün değil: `Test-Sleep.ps1` eşteki eski .NET 10 kabul aracını arıyordu ve yankı betiğine artık bulunmayan bir parametre veriyordu. Bu nedenle 23.05.10Z denemesi uykudan önce BLOCKED oldu. İkinci deneme 23.05.55Z'de, sonuç dosyası oluşmadan yapılan okumada eş komutu hata kodu döndürdüğü için BLOCKED oldu. Yankı başlatma ve hazır olma denetimi soak aracındaki yöntemle aynı yapıldı. Ölçütler ve eşikler değişmedi. İki BLOCKED deneme kanıt dizinlerinde korunur.

### 19 Aralık 2026 — `1cc46b4` temiz Windows 11 konuğunda kurulum, GPO ve kullanıcı yalıtımı

Kayıtlı oturumdaki WireVanta-Test (Windows 11 Pro 26300, VirtualBox) önce anlık görüntüyle korundu, test bitince aynı kayıtlı oturuma geri döndürüldü ve anlık görüntü silindi. Konuğun NAT bağlantısı kapalıydı, yalnız izole iç ağ bağdaştırıcısı açıktı; 1.1.1.1:443 erişimi yoktu. Paylaşılan WebView2 Runtime 159.0.4402.55 konukta kuruluydu, bu yüzden bu koşu "Runtime yokken çevrimdışı kurulum" kabulünü karşılamaz. Yönetici adımları konuktaki Windows UAC penceresinin konsoldan onaylanmasıyla yükseltilmiş bir süreçte çalıştı. Ham kanıt Git dışında `artifacts/phase19-physical/guest-1cc46b4`.

| Kontrol | Sonuç |
|---|---|
| Aynı adlı yabancı `WireVanta Readers` grubu varken kurulum | PASS (negatif). Konukta önceki testlerden kalan, kurulumla ilişkilendirilemeyen grup vardı. `readers-new` grubu sahiplenmedi, MSI 1603 ile durdu ve geri aldı. Geri dönüş sonrası hizmet, ürün kaydı ve program klasörü yoktu, yabancı grup aynı SID ile korundu |
| Ağsız Burn kurulumu | PASS. Yabancı grup kaldırıldıktan sonra Burn `/quiet` 64 sn'de 0 ile bitti. Burn hash'i mühürle aynı. Kurulu `WireVanta.Service.exe` ve `WireVanta.Desktop.exe` hash'leri mühürle aynı |
| Hizmet kimliği ve dinleyici | PASS. `NT AUTHORITY\LocalService`, otomatik başlangıç, çalışıyor. Hizmet sürecinin TCP dinleyicisi 0. Readers grubu kurulumca oluşturuldu |
| Üretim pipe sağlığı | PASS. Yükseltilmiş yönetici `ready`, IPC 1.12 |
| Güvenlik duvarı GPO kısıtlaması | PASS. Yerel GPO ile üç profilde `AllowLocalPolicyMerge=0`, `gpupdate` sonrası etkin durum kısıtlı. Hizmet `policy-restricted`, `canModify=False` bildirdi ve kural hazırlığını reddetti, bilet üretilmedi. Politika eski değerlerine (`-1,-1,-1`) döndü, kalıcı kural farkı 0, hizmet yeniden `ready` ve `canModify=True` |
| Readers dışındaki standart kullanıcı | PASS. `WireVantaUser` üretim pipe'ına bağlanamadı, Windows ACL reddetti |
| Readers üyesi standart kullanıcı | PASS. Üyelikten sonraki yeni oturumda grup belirteçte, sağlık `ready`, IPC 1.12 |
| Desktop açılışı | PASS. Kurulu Desktop konukta WebView2 ile açıldı ve 17 rotalı gezinmeyi gösterdi. Readers üyesi olmayan, yükseltilmemiş yönetici oturumunda "Bağlantı yok" görünür, bu beklenen erişim durumudur |

VPN regresyonu bu adayla koşulmadı (NOT RUN). Eski WireVanta-Peer kayıtlı oturumu korunmak için açılmadı. Runtime bulunmayan Windows'ta çevrimdışı kurulum NOT RUN: Windows Server Lab konuğunda oturum açılamadı, parola kabul edilmedi. Bu konuk da anlık görüntüden aynı durumuna geri döndürüldü. VPN regresyonu daha sonra Peer-02 ile koşuldu, sonucu aşağıdadır.

### 19–20 Aralık 2026 — `1cc46b4` gerçek WireGuard VPN regresyonu

**PASS · İki bağlanma/ayrılma turu.** WireVanta-Test (kurulu `1cc46b4`, hizmet PID 9520) ile WireVanta-Peer-02 (Windows 11, izole iç ağ 192.168.77.0/24) arasında depodaki `Invoke-Phase13WireGuard.ps1` akışıyla gerçek WireGuard tüneli kuruldu. Anahtar değişimi yalnız açık anahtarlarla yapıldı. Yönetici adımları her iki konukta Windows UAC penceresinin konsoldan onaylanmasıyla yükseltildi. Ham kanıt Git dışında `artifacts/phase19-physical/vpn-1cc46b4`.

| Kontrol (her iki tur) | Sonuç |
|---|---|
| El sıkışma | Bağlanmadan sonra 4 sn içinde taze el sıkışma (`wg show latest-handshakes` ≤30 sn) |
| Rota | Tünel arabirimi 22 üzerinden `10.77.0.1/32` ve `10.77.0.2/32`, uç nokta rotası tünelde |
| Tünel içi trafik (IPv4) | TCP 262.144 B ve UDP 32.768 B. ETW gönderilen = alınan = socket baytları, fark %0,00, kayıp 0. Tur 2'de adaptör sayaçları rx 281 / tx 285 paket |
| Bağımsız eş makbuzu | Peer-02 `--peer-server` iki turda da alınan baytları doğruladı (`peer-verified` PASS) |
| Hizmet sağlığı | Bağlıyken ve ayrıldıktan sonra üretim pipe `ready`, IPC 1.12 |
| Hizmet sürekliliği | Hizmet PID 9520 ve oluşturma zamanı iki turda değişmedi |
| Temizlik | İki uçta WireGuard kaldırıldı, koşuya ait kural 0, tünel adaptörü 0 |

IPv6 tünel adresi tanımlanmadığı için ölçüm aracı IPv6 satırını "onaylı eş adresi yok" diye BLOCKED yazdı. VPN kabulü IPv4 tünel trafiğini kapsar. IPv6 doğruluğu matris ve yüksek yük koşularında ayrıca ölçüldü.

Son geçişten önce beş deneme ürün dışı nedenlerle tamamlanmadı, kayıtları kanıt dizininde korunur:

| Konuk saati (UTC) | Durum | Kök neden ve düzeltme |
|---|---|---|
| 23.13 | BLOCKED | Peer-02 sistem yürütme ilkesi `Restricted`; VPN betiği yüklenemedi. Çalışan, yalnız kendi süreci için `Bypass` kullanacak şekilde değiştirildi. Sistem ilkesi değiştirilmedi |
| 23.18 | FAIL (ölçüm ortamı) | Tur 1 PASS. Tur 2'de eş aktarımı zaman aşımına uğradı. Ardından Test tarafındaki temizlik, anlık görüntüde kalmış eski Phase 13 durum dizinlerinin IP adresini beklediği için zaman aşımına düştü. Ön temizlik yalnız canlı tünel hizmeti olan dizinlerle sınırlandı |
| 23.25, 23.30, 23.36 | FAIL (ölçüm ortamı) | Paketler eşe ulaşıyordu (rx 2–6), fakat eşte bağlantı kurulmadı. Kök neden: eşteki dinleyici ilk çalıştığında Windows güvenlik duvarı "Query User" istemi yanıtlanmadan Public profil için ölçüm aracına özel TCP/UDP **Block** kuralları oluşturmuştu. Block, Allow'u geçersiz kılar. Eş çalışanı yalnız bu ölçüm aracının tam yoluna ait Query User kurallarını kaldırıp koşuya ait, adresle sınırlı program izin kuralı ekleyecek şekilde düzeltildi; koşu sonunda bu kurallar silinir |
| 23.40 | PASS | İki tur da yukarıdaki gibi geçti |

Ürün kodu, kabul ölçütleri ve eşikler değişmedi. Peer-02'ye özel kopya betikte eş kural süzgecinde arabirim adı yerine adres kullanıldı ve tanılama satırları eklendi. Depodaki betik değişmedi.

**Ortam kaydı.** VPN koşusu için WireVanta-Test kayıtlı oturumundan sürdürüldü, öncesinde geçici anlık görüntü alınmadı. Koşu sonunda konuk "WireVanta Phase 19 pre-acceptance 20261205-133514" anlık görüntüsüne döndürüldü ve kapalı durumda. 14 Aralık 2026 tarihli önceki kayıtlı oturum geri getirilemez. İlgili `.sav` dosyası artık hiçbir duruma bağlı değil ve diski sıfırlandı, dosya silinmedi. Peer-02'nin anlık görüntüsü yok. Ölçüm dosyaları ve zamanlanmış görev kaldırıldı, WireGuard ve kural kalıntısı olmadığı doğrulandı, ardından kayıtlı duruma alındı. Eski WireVanta-Peer kayıtlı oturumu açılmadı.

### 20 Aralık 2026 — `1cc46b4` %200 DPI, 4K ve erişilebilirlik

**PASS · Kurulu Desktop'ta %200 ölçek ve UI Automation adlandırması.** WireVanta-Test'te `WireVantaAdmin` Readers grubuna eklendi, kullanıcı ölçeği %200 (LogPixels 192) yapıldı, oturum kapatılıp yeniden açıldı. VirtualBox görüntü modu 3840×2160 olarak ayarlandı. Bu sanal bir 4K çıkış, fiziksel 4K monitör değil. Ham kanıt ve ekran görüntüleri Git dışında `artifacts/phase19-physical/ui-1cc46b4`.

| Kontrol | Sonuç |
|---|---|
| Pencere DPI | `GetDpiForWindow` = 192 (%200). Büyütülmüş pencere 3866×2090 fiziksel piksel, metin ve simgeler keskin, taşma yok |
| Erişim | Readers üyesi, yükseltilmemiş oturumda Desktop "Bağlı" ve "Ölçüm etkin" gösterdi |
| UI Automation, ilk sayfa | 96 öğe, görünür 31 etkileşimli denetim, adsız 0 |
| 17 gezinme sayfası | Genel bakış'tan Hakkında'ya kadar 17 girişin her biri UIA ile çağrıldı. Her sayfada görünür etkileşimli denetimlerin (19–31) adsız sayısı 0 |
| Ekran okuyucu | Narrator Desktop ön plandayken başladı. Desktop yanıt vermeyi sürdürdü. Narrator kendi kısayoluyla kapatıldı. Sesli çıktı gözlenmedi |

Bilinen görsel kusur: trafik sıfırken canlı hız grafiğinin dikey ekseni "1 B/s" etiketini üç, "0 B/s" etiketini iki kez gösteriyor. ECharts tüm değerler sıfırken ekseni 0–1 aralığına 0,25 adımla bölüyor. `formatBytes` bayt değerlerini ondalıksız yazdığı için etiketler yuvarlanıp tekrarlanıyor. Veri ve ölçüm doğru, trafik geldiğinde etiketler normal. Düzeltme (`minInterval: 1`) ürün kodu değişikliği olduğundan yeni aday ve yeniden kabul gerektirir. `1cc46b4`'te bilinen kusur olarak kayıtlıdır.

Doğrulanmayanlar: fiziksel 4K ve 2560×1440 monitör, Narrator'ın sesli okuması, yalnız klavyeyle tam gezinme ve Windows Sistem temasının canlı takibi.

### 20 Aralık 2026 — `e164c85` ara adayı ve grafik ekseni düzeltmesi

Ara aday. Kaynak `e164c85b2a3b86e3a13632ccf1965be227bc416b`, CI ve CodeQL başarılı, mühür SHA-256 `39F9D7E559D7AD00568E0D3ED3624283CACC8918A4F4842375690A2BAD9B55AF`. Yerini önce `c983ad3`, sonra `6e4f60e` aldı.

**Düzeltilen kusur.** Trafik sıfırken veya saniyede birkaç baytken hız grafiğinin dikey ekseni "1 B/s" ve "0 B/s" etiketlerini tekrarlıyordu. Eksen artık 1 B/s'den küçük adım kullanmıyor (gecikme grafiğinde 0,1 ms). Testler etiketleri gerçek ECharts çiziminden okur: sıfır, 1–2 B/s, B'den TiB'a birim geçişleri, 120/260/900 piksel yükseklik, Türkçe/İngilizce/Almanca ve milisaniye altı gecikme. Düzeltme geri alındığında yeni dört testin dördü de başarısız olur. `c59d698` üzerindeki CI, eski bir günlük eksen testi 5 sn sınırını 5,35 sn ile aştığı için FAIL verdi. Test aynı 86.400 saniyeyi denetlemeyi sürdürerek hızlandırıldı, `e164c85` CI başarılı.

### 20 Aralık 2026 — `c983ad3` ve `6e4f60e` adayları: klavye ve ekran okuyucu kusurları

`e164c85` adayı Windows 11 konuğunda yalnız klavyeyle ve gerçek Narrator ile denetlendi. Bulunan kusurlar iki adımda düzeltildi. `c983ad3` ara adaydır, yerini `6e4f60e` aldı.

| Kusur | Neden | Düzeltme |
|---|---|---|
| Bağlantılar sayfasında canlı yenileme odağı düşürüyordu | Tablo hücreleri her yenilemede yeni bileşen türü sayılıp yeniden kuruluyordu, satır kimliği sıra numarasıydı | `c983ad3`: hücre şablonu doğrudan çağrılır, satır kimliği bağlantıya bağlıdır |
| Yenile ve kaydet düğmeleri meşgulken odağı bırakıyordu | Düğme `disabled` oluyordu | `c983ad3`: `aria-disabled` ve işleyicide koruma |
| Sayfa açılınca Narrator sayfa adını söylemiyordu | Odaklanan ana bölge adsızdı | `c983ad3`: ana bölge sayfa adını taşır |
| Narrator bir bağlantıyı etkinleştirince sonraki Sekme basışları yutuluyordu | Win32 klavye odağı `Chrome_WidgetWin_1` penceresinden tuş işlemeyen `Chrome_RenderWidgetHostHWND` penceresine kayıyordu. Aynı sayfa Edge'de sorunsuz, kusur WebView2 barındırmasında | `6e4f60e`: Desktop odağı tuşları işleyen üst pencereye geri verir. Kanca tuş vuruşu okumaz |
| Gezinme adları iki kez okunuyordu | Bağlantının `title` özniteliği. `c983ad3`'teki `aria-hidden` denemesi kusuru gidermedi | `6e4f60e`: fare ipucu ekran okuyucudan gizli ayrı öğede |
| İlk açılışta önce eski sayfanın adı okunuyor, sayfa içi bağlantılar odağı boşa düşürüyordu | Odak, sayfa değişmeden önce taşınıyordu | `6e4f60e`: odak yeni sayfa açıldıktan sonra taşınır |

WebView2 odak kusuru için Microsoft'un yayımladığı bir kayıt bulunamadı. Neden, UI Automation odağı ile Win32 odağı birlikte kaydedilerek ölçüldü: eski derlemede izlenen Enter sonrası odak tuş almayan pencerede kaldı, düzeltmeden sonra geri geldi.

**Aday `6e4f60e`.** Kaynak `6e4f60e238e7d98dafe3af3067c62c3d38095684`, CI ve CodeQL başarılı. Mühür SHA-256 `671DE7E06606F2AD7E6EFD64D0531407021599B6B0EC542151A93FFB72C4F7F9`.

| Dosya | SHA-256 |
|---|---|
| `WireVanta-Setup-1.1.0-win-x64.exe` | `AEB52BEF3B16E1A1CE0750453C8E0A2E874F01C787AACCB04F420D05FB2FF8A5` |
| `WireVanta-1.1.0-win-x64.msi` | `B0FF43552CEE6A8BC2A7AD1A46957631204EBEBA6B2DC326B72AF0287D6A40A9` |
| `WireVanta.Desktop.exe` | `74B77AA3B6A49B62DF84FFACB4AB463848B622EEFAE289568F712E5995431D22` |
| `WireVanta.Service.exe` | `E0D964E0680E7D0CA41231DB6F3DFEC410CAD0665D9050797049B14AA214E994` |

**Etki analizi (`1cc46b4` → `6e4f60e`).** İki mühürlü MSI içeriğinin 506 dosyası karşılaştırıldı.

| Bileşen | Fark | Sonuç |
|---|---|---|
| Hizmet, ETW, kalıcılık, IPC, platform (11 ikili) | Boyutlar aynı. Commit kimliği maskelendiğinde yalnız PE derleme damgası (4 bayt) ve modül kimliği (16 bayt) farklı. `WireVanta.Service.exe` içinde başka fark yok | Hizmet ölçümleri `1cc46b4` kimliğiyle geçerli kalır |
| `WireVanta.Desktop.dll` | 117.760 → 119.808 bayt, odak kancası | Desktop yeniden doğrulanır |
| Arayüz | Grafik ekseni, tablo, gezinme ve meşgul denetimler | Klavye, Narrator, grafik ve Desktop süreleri yeniden ölçülür |
| Üçüncü taraf dosyalar, kurulum kaynağı, kilitler | Fark yok | Önceki kanıt geçerli |

`1cc46b4` üzerindeki soak, uyku/devam, 24 hücreli matris, yüksek yük, VPN, GPO ve kullanıcı yalıtımı sonuçları `1cc46b4` kimliğiyle korunur ve etki analiziyle taşınır. Yeni adayda ölçülmüş gibi gösterilmez.

### 20 Aralık 2026 — `6e4f60e` WebView2 Runtime bulunmayan Windows 11'de çevrimdışı kurulum

**PASS.** Desteklenen Windows 11 Pro 26H2 (26300.9974) üzerinde, açık ağ bağdaştırıcısı ve WebView2 Evergreen Runtime yokken mühürlü Burn paketi kuruldu. Üç aday aynı başlangıç anlık görüntüsünden kuruldu ve üçü de geçti. Ham kanıt Git dışında `artifacts/phase19-physical/offline-6e4f60e`, `offline-c983ad3` ve `offline-e164c85`.

Ortam, WireVanta-Test anlık görüntüsünden üretilen tek kullanımlık bağlı klondur. Özgün VM'ler açılmadı. Windows 11 Pro 26300.9457 kurulum imajı incelendi: temiz imaj da Runtime'ı kayıtlı (`152.0.4191.66`) ve kaldırılamaz işaretli (`NoRemove=1`) getirir. Microsoft'un kendi kaldırıcısı bu yüzden 93 koduyla reddetti ve kilit kurcalanmadı. Runtime, kapalı Windows imajından Windows'un kendi aracıyla çıkarıldı: `dism /Image:C:\ /Remove-EdgeWebView`. Komut aracın yerleşik yardımında yer alır, Microsoft Learn'de ayrı bir belge sayfası bulunamadı. Windows'un `System32\Microsoft-Edge-WebView` altındaki işletim sistemi bileşeni yerinde kaldı; bu kopya kurulumun aradığı Evergreen kaydı değildir.

| Kontrol | `e164c85` | `c983ad3` | `6e4f60e` |
|---|---|---|---|
| Önce: Runtime kaydı, açık bağdaştırıcı, 1.1.1.1:443 | yok, 0, yok | yok, 0, yok | yok, 0, yok |
| Burn `/quiet` | 118 sn, çıkış 0 | 217 sn, çıkış 0 | 136 sn, çıkış 0 |
| Runtime 158.0.4370.45, Microsoft imzası | geçerli | geçerli | geçerli |
| Kurulu iki EXE mühürle aynı | evet | evet | evet |
| LocalService, TCP dinleyici | çalışıyor, 0 | çalışıyor, 0 | çalışıyor, 0 |
| IPC | `ready`, 1.12 | `ready`, 1.12 | `ready`, 1.12 |
| Desktop yeni Runtime ile "Bağlı" | evet | evet | evet |

`6e4f60e` koşusunda kurulum sonrası denetim betiği ikinci dosya satırında durdu. Neden, kendi izleme komutumun sonuç dosyasını kilitlemesiydi. Kurulum yinelenmedi, kalan denetimler sonucu tek seferde yazan ayrı bir betikle tamamlandı.

**Ortam kaydı.** Klon dört sanal işlemciyle iki kez, iki işlemciyle bir kez yanıt vermeyi bıraktı (Hyper-V üzerinden çalışan VirtualBox). Yalnız klonun süreçleri durduruldu. Üçüncü donmadan sonra VirtualBox hizmeti de, başka VM çalışmadığı doğrulanarak yeniden başlatıldı. Özgün üç VM'nin yapılandırması ve durumu değişmedi. 14 Aralık tarihli Test kayıtlı oturumunun kaybı önceki bölümde kayıtlıdır ve bu kayıt korunur.

### 20 Aralık 2026 — `6e4f60e` klavye, Narrator ve Windows teması

**PASS.** Mühürlü paketten kurulu Desktop, Windows 11 26300 konuğunda donanım tarama kodlarıyla denetlendi. Ham kanıt Git dışında `artifacts/phase19-physical/ui-6e4f60e`.

| Kontrol | Sonuç |
|---|---|
| Yalnız klavye, 17 sayfa ve "İçeriğe geç" bağlantısı | 18/18. Sekme döngüsü başa döner, Shift+Sekme tam ters sıradadır. Ölçülen her durakta odak göstergesi görünür, adsız durak 0, ekran dışı durak 0 |
| Narrator açıkken Enter ile sayfa açma | 17/17. Odak, sayfa adını taşıyan ana bölgeye geçer. Sonraki Sekme içerikteki denetimlere ilerler |
| Okunan ad | Konuşma özetinde her gezinme öğesi bir kez okunur: "bağlantı, Genel bakış", ardından "Genel bakış, ana yer işareti" |
| Windows teması canlı takibi | 4/4 açık/koyu geçişi Desktop yeniden başlatılmadan izlendi |

Klavye denetimi, klonun donması nedeniyle iki koşuda tamamlandı: ilk koşu "İçeriğe geç" ve 15 sayfa, ikinci koşu Ayarlar ve Hakkında. Genel bakış sayfasının ilk Narrator kaydı, pencere yeni açılırken alındığı için sonuçsuzdu. Sayfa bir kez yinelendi ve geçti. Narrator sonuçları konuşma özeti metninden ve UI Automation odak kaydından okundu, ses kaydı alınmadı.

### 20 Aralık 2026 — `6e4f60e` gerçek indirme, Mark of the Web ve SmartScreen

**PASS · gözlem tamamlandı.** Paket, nihai olmayan `v1.1.0-rc.3` test ön sürümünden Edge ile indirildi. Hiçbir koruma kapatılmadı, politika tanımlı değildi ve Defender gerçek zamanlı koruması açıktı. Konuk yalnız bu test için NAT ağına bağlandı. Özel ağ aralıkları güvenlik duvarıyla kapalı tutuldu, test bitince bağlantı kesildi. Ham kanıt Git dışında `artifacts/phase19-physical/smartscreen-6e4f60e`.

| Adım | Gözlem |
|---|---|
| İndirme | 452.551.997 bayt, SHA-256 mühürlü Burn ile aynı |
| Mark of the Web | `ZoneId=3`, `HostUrl` GitHub sürüm deposu |
| Edge | "yaygın olarak indirilen bir dosya değil" uyarısı. Dosya ancak "Sakla" ve "Yine de sakla" ile tutulur. Yayımcı "Bilinmiyor" |
| Windows penceresi | "Windows kişisel bilgisayarınızı korudu". "Ek bilgi" altında yayımcı "Bilinmeyen yayıncı" ve "Yine de çalıştır" |
| UAC | "Bilinmeyen bir yayıncıya ait bu uygulamanın…", yayıncı "Bilinmiyor" |
| İndirilen dosyadan onarım | Arayüzden başlatıldı, sonuç 0x0, kurulu iki EXE mühürle aynı, hizmet çalışıyor |

Edge'de "Yine de sakla" seçilen dosya Edge'in `SmartScreen` işaretini taşır ve Windows aynı uyarıyı ikinci kez göstermez. Windows penceresini görmek için ikinci bir gerçek indirmede yalnız bu işaret kaldırıldı, Mark of the Web yerinde bırakıldı. Bu adım denetimi azaltmaz, ek denetimi geri getirir. Paketler imzasızdır. Bu gözlem imza testinin geçtiği anlamına gelmez, imza onaylı kapsam istisnasıdır.

### 20 Aralık 2026 — `ac03bec` güncel aday, hizmet kurtarma ve kurulum yaşam döngüsü

**Bulunan kusur.** `6e4f60e` yaşam döngüsü koşusunda hizmet zorla sonlandırıldı ve 120 sn içinde geri gelmedi (**FAIL**). Windows hizmet kaydında kurtarma eylemi yoktu. Çöken hizmet, Windows yeniden başlatılana veya elle başlatılana kadar ölçüm yapmıyordu. Koşunun diğer denetimleri geçti.

**Düzeltme.** MSI, hizmeti başlatmadan önce kurtarma eylemlerini yazar: 5, 30 ve 60 sn sonra yeniden başlatma, 86.400 sn'de sayaç sıfırlama. Paket denetimi bu eylemi zorunlu tutar ve düzeltmesiz `6e4f60e` paketinde başarısız olur.

**Güncel aday.** Kaynak `ac03becdd0074cd0a06b4dedc658d7ee090ed57b`, CI ve CodeQL başarılı. Mühür SHA-256 `6F572B73A74C168E9C93A94492613535C645D62AE2C80A72B379761ACB0F36F6`.

| Dosya | SHA-256 |
|---|---|
| `WireVanta-Setup-1.1.0-win-x64.exe` | `1A013355CE375AFE950B6B7C4493D0C2D4A41071D048C844CAA62B11E7C6E677` |
| `WireVanta-1.1.0-win-x64.msi` | `17AE726542A3850EBAC86824A334D5E4147F26535A7E2B0520225A7F4FCEC259` |
| `WireVanta.Desktop.exe` | `4A555A4F85A1929B8A4D15CA0C9834967CE94DBB74C6BE0945BCE7BAF20AFCA2` |
| `WireVanta.Service.exe` | `87895C3E7D42341085AFF3567D303F13DDC27B772F3FF19C29C91850789D8989` |

**Etki analizi (`6e4f60e` → `ac03bec`).** Ürün kaynağında yalnız `Package.wxs` değişti. Arayüz dosyalarının tümü bayt düzeyinde aynı. `WireVanta.Desktop.dll` aynı boyutta ve commit kimliği maskelendiğinde 20 bayt farklı (derleme damgası ve modül kimliği). `6e4f60e` klavye, Narrator, tema ve SmartScreen sonuçları bu nedenle geçerli kalır. Kurulum paketini ilgilendiren iki kabul yeniden koşuldu.

**PASS · Runtime ve ağ olmadan kurulum.** Önce: Runtime kaydı yok, açık bağdaştırıcı 0, internet yok. Burn 196 sn, çıkış 0. Runtime 158.0.4370.45, Microsoft imzası geçerli. Kurulu iki EXE mühürle aynı, LocalService çalışıyor, TCP dinleyici 0, IPC `ready` 1.12.

**PASS · Yaşam döngüsü, 20/20 denetim.** Ham kanıt Git dışında `artifacts/phase19-physical/lifecycle-ac03bec`, önceki FAIL `lifecycle-6e4f60e`, kurulum `offline-ac03bec`.

| Adım | Sonuç |
|---|---|
| Windows yeniden başlatması | Hizmet LocalService ile kendiliğinden çalışıyor |
| Çökme sonrası kurtarma | İlk çökmede 7 sn, ikincide 31 sn sonra çalışıyor. Olağan durdurmada 40 sn sonra hâlâ durmuş |
| Onarım | Silinen `WireVanta.Desktop.dll` geri geldi, çıkış 0 |
| Veri korumalı kaldırma | Veritabanı bayt düzeyinde aynı, hizmet ve grup kaldırıldı, ortak Runtime korundu |
| Yeniden kurulum | 19 tabloda satır kaybı yok, `integrity_check` ok |
| `WVPURGE=1` ile kaldırma | Veritabanı, hizmet ve grup silindi. `C:\ProgramData\WireVanta` kök klasörü duruyor, içinde başka dosya kalıp kalmadığı ayrıca listelenmedi |
| 1.0.0 → 1.1.0 yükseltmesi | Satır ve tablo kaybı yok, Readers SID'si ve üyesi aynı, kurtarma ayarı yazıldı |
| 1.0.0'a düşürme | 1603 ile engellendi, 1.1.0 çalışmayı sürdürdü |
| Son durum | IPC `ready` 1.12, TCP dinleyici 0 |

**Ön deneme · 1.000 satır ve 1 Hz.** `6e4f60e` paketinden çıkarılan Desktop, kurulu `1cc46b4` hizmetine bağlanarak ölçüldü. 1.409 bağlantı arasında eşleşmeden görüntüye p95 31,1 ms (sınır 200), tuştan görüntüye p95 158,1 ms, 1 Hz güncelleme p95 32,5 ms (sınır 100). Ölçüm aracının denemesidir, kurulu adayın kabulü yerine geçmez.

### 20 Aralık 2026 — `ac03bec` ana Windows kabulleri, UDP sırası ve native 4K kararı

**Sonuç.** Güncel aday ana Windows'ta kuruldu ve kalan zorunlu ölçümler tamamlandı. Native 4K, proje sahibinin kararıyla kabul dışı bırakıldı ve PASS sayılmadı. Ham kanıt Git dışında `artifacts/phase19-physical` altında.

**PASS · Ana Windows'ta `1cc46b4` → `ac03bec` geçişi.** 45 sn. Önce yedek alındı ve geri okunarak doğrulandı. Kurulu 928 dosya mühürlü paketle aynı. Ölçüm verisi, tercihler, güvenlik duvarı kuralları ve Readers üyeleri değişmedi. Hizmet LocalService ile çalışıyor, IPC `ready` 1.12, kurtarma ayarı 5/30/60 sn.

| Ölçüm | Sonuç | Sınır | Durum |
|---|---|---|---|
| Idle 600 sn, hizmet CPU | %0,198 | ≤%1 | PASS |
| Idle, hizmet özel bellek tepesi | 87.498.752 B | <150.000.000 B | PASS |
| Idle, Desktop + WebView2 özel bellek tepesi | 201.101.312 B | <350.000.000 B | PASS |
| Idle, örnekleme | 60 örnek, boşluk 0, hata 0 | 10 sn aralık, ≤15 sn boşluk | PASS |
| Dashboard yanıtı p95 | 48,8 ms | ≤1.500 ms | PASS |
| 2.243 bağlantıda eşleşme → görüntü p95 | 7,7 ms | ≤200 ms | PASS |
| 1 Hz güncelleme p95 | 7,5 ms | ≤100 ms | PASS |

Tuştan görüntüye p95 137,5 ms. Bu süre arama kutusunun bekleme aralığını içerir ve ayrı bir eşiği yoktur. İlk iki arayüz denemesi BLOCKED oldu: ölçüm aracı, açık kalan ipucu penceresini ana pencere sandı ve grafiğin çizilmesi için gereken bağdaştırıcı seçimini yapmadı. Araç düzeltildi, eşikler değişmedi.

**UDP sırası: kök neden.** Aynı UDP fixture'ı, 25 MiB/s ve 60 sn ile eşten ana Windows'a gönderildi. Tablo sıra dışı gelen datagram sayısını gösterir.

| Yol ve ayar | Sıra dışı datagram |
|---|---:|
| Hyper-V, ana bilgisayarda RSS kapalı | 16 |
| Hyper-V, iki uçta RSS kapalı | 152 |
| Hyper-V, gönderici tek çekirdeğe bağlı | 372 |
| Hyper-V, jumbo çerçeve, IPv4 / IPv6 | 6 / 17 |
| Hyper-V, jumbo çerçeve ve tek kanal, üç koşu | 36 / 4 / 5 |
| VirtualBox host-only, aynı fixture, bütün koşular | 0 |

Eşin ağ kartından çıkan akış her koşuda sıralıydı. Sırayı Hyper-V alım yolu bozuyor, WireVanta veya fixture değil. Hyper-V jumbo IPv6 koşusunda eksik 15 datagram, akışın komşu çözümlemesinden önce gönderilen ilk 15 datagramıydı. Geçici RSS, jumbo ve güvenlik duvarı ayarlarının tümü geri alındı.

**PASS · Dört UDP sıra hücresi, 300 sn, fiziksel ana Windows ve VirtualBox host-only eşi.** Değerlendirici ve eşikler bayt düzeyinde değişmedi.

| Hücre | Hız | Datagram | Eksik / yinelenen / sıra dışı | Önceki denemeler |
|---|---:|---:|---|---|
| UDP IPv4, eş → ana bilgisayar 10 | 10 MiB/s | 383.997 | 0 / 0 / 0 | FAIL · Unknown 48 B |
| UDP IPv6, eş → ana bilgisayar 10 | 10 MiB/s | 384.000 | 0 / 0 / 0 | yok |
| UDP IPv4, eş → ana bilgisayar 25 | 25 MiB/s | 959.996 | 0 / 0 / 0 | FAIL · Unknown 90 B, hız 22,05 MiB/s |
| UDP IPv6, eş → ana bilgisayar 25 | 25 MiB/s | 959.987 | 0 / 0 / 0 | FAIL · Unknown 24 B |

Dört koşuda ETW, kuyruk, yaşam döngüsü ve kalıcılık kaybı 0, adaptör farkı en çok %0,00002, kuyruk p95 1 ms, hizmet CPU %0,26–0,30, hizmet belleği en çok 84 MB. 25 MiB/s hücrelerinde eşte jumbo çerçeve kullanıldı. Standart çerçeveyle bu sanal yol 10,3 MiB/s'de doyuyordu. İlk turdaki üç FAIL'de de teslim ve sıra kusursuzdu. Unknown baytları, ana bilgisayarda kapanan başka uygulamaların son paketleriydi. O uygulamalar kapatılınca tekrarlar geçti. Hyper-V'deki eski sıra FAIL'leri ve bu üç FAIL kayıtta kalır.

24 hücrenin 20'si `1cc46b4` ile Hyper-V eşinde, 4'ü `ac03bec` ile VirtualBox eşinde geçti. Hizmet ikilileri iki adayda yalnız derleme kimliğinde farklıdır.

**PASS · Trafik çeşitleri, 300 sn.** Phase 15'te istenen küçük paket, çift yön, bağlantı aç/kapa, kısa ömür ve çok uygulama koşulları kurulu `ac03bec` hizmetiyle ölçüldü. Her süreç kendi soket baytını yazdı. Ürünün aynı süreç kimliği, program adı ve ömür için bildirdiği bayt bununla karşılaştırıldı.

| Çeşit | Süreç | Soket gönderim / alım (bayt) | Farklı çıkan süreç | Unknown (bayt) | Kayıp ETW/kuyruk/yaşam döngüsü/kalıcılık | Kuyruk p95 | ETW olayı | Adaptör farkı | Hizmet CPU | Hizmet belleği | Durum |
|---|---:|---|---:|---:|---|---|---:|---:|---:|---:|---|
| Küçük paket, yoğun olay | 4 | 268.800.160 / 268.800.128 | 0 | 0 | 0/0/0/0 | 1 ms | 8.434.808 | %0 | %0,344 | 87,9 MB | PASS |
| Çift yön, büyük yazma | 4 | 15.728.640.064 / 15.728.640.016 | 0 | 0 | 0/0/0/0 | 1 ms | 355.553 | %0,000037 | %0,32 | 81,8 MB | PASS |
| Bağlantı aç/kapa | 2 | 37.156.128 / 36.868.096 | 0 | 0 | 0/0/0/0 | 1 ms | 105.579 | %0,002419 | %0,341 | 84,4 MB | PASS |
| Çok uygulama, kısa ömür | 928 | 364.963.840 / 364.904.448 | 0 | 0 | 0/0/0/0 | 1 ms | 541.588 | %0,000035 | %0,289 | 83,2 MB | PASS |

- Küçük paket, yoğun olay: 64 bayt. UDP IPv4 ve IPv6 5.000 datagram/sn, TCP IPv4 ve IPv6 2.000 mesaj/sn, hepsi yankılı.
- Çift yön, büyük yazma: TCP IPv4 ve IPv6, her yönde 2 × 25 MiB/s aynı anda.
- Bağlantı aç/kapa: Ailede saniyede 30 bağlantı: aç, 2 KiB gönder, 2 KiB al, kapat.
- Çok uygulama, kısa ömür: 16 ayrı uygulama adı, sürekli yeniden başlayan süreçler, TCP ve UDP, iki aile.

Çok uygulama koşusunun ilk kararı **FAIL** idi: bir süreç kimliğinde fazladan 300 bayt göründü. Windows bu kimliği koşu içinde yeniden kullanmıştı. Baytlar, test süreci başlamadan 79 sn önce aynı kimliği taşıyan başka bir programa aitti ve ürün onları doğru adla ayrı bildirmişti. Değerlendirici yalnız süreç kimliğine bakıyordu. Kimlik, program adı ve ömrü, kare sınırı için birkaç saniyelik payla birlikte karşılaştıracak biçimde düzeltildi ve dört koşunun aynı ham kanıtı yeniden değerlendirildi. Yanlış sürece yazılan bayt 0. Eşikler değişmedi, özgün FAIL kaydı saklanır.

**900 sn yüksek yük kararının incelemesi.** `1cc46b4` koşularında bütün ürün ölçütleri sınırlar içindeydi, değerlendirici ise TCP yeniden iletim sayacı nedeniyle "incele" notuyla BLOCKED verdi. Ham makbuzlar incelendi.

- **PASS · Eş → ana bilgisayar, 468 MiB/s.** 441.657.589.760 baytı gönderen izole eşin sistem genelindeki sayacı 0. Test akışında yeniden iletim yok. Ana bilgisayardaki 77, veri göndermeyen alıcı uçtaki başka bağlantılara ait.
- **BLOCKED kalır · Ana bilgisayar → eş, 1.193 MiB/s.** Gönderen ana bilgisayarda sayaç 36.156. Bir bölümü test akışına ait olabilir, ayrıştırılamadı. 1.125.843.271.680 bayt iki uçta eşit, ürün kaybı 0 ve atıf farkı 0.

Phase 15 TCP yeniden iletimini ürün kabulünden bağımsız ölçü sayar. Zorunlu 900 sn koşusunun alım yönündeki PASS ile karşılandığı bu raporun değerlendirmesidir, kullanıcı onaylı bir istisna değildir. Gönderim yönündeki karar BLOCKED kalır. Değerlendirici değiştirilmedi.

**PASS · Native 2560×1440 (Philips, %100 ölçek).** Kurulu Desktop'ta 17 sayfa, açık ve koyu tema: taşma 0, kesik metin 0, adsız denetim 0, odak halkası eksik denetim 0, ekran dışında kalan odak 0, klavye sırası kapanıyor. Analiz sayfasının ters sekme sırası son turda koşulmadı, ilk turda 115 durak doğruydu. Sekme tuşu WebView2 hata ayıklama arayüzünden gönderildi. Gerçek tuşlarla gezinme kanıtı `6e4f60e` kaydıdır (18/18) ve arayüz dosyaları aynıdır.

**Onaylı kapsam istisnası · Native 4K monitör.** Proje sahibinin 4K monitörü yok. 20 Aralık 2026'da gerçek native 4K testini 1.1.0'ın zorunlu kabullerinden çıkardı. Test koşulmadı, PASS sayılmaz. Destekleyici kanıt:

- `1cc46b4` sanal 3840×2160 ve %200 DPI sonucu geçerliliğini korur.
- `ac03bec` kurulu Desktop'ı 2560×1440 monitörde, WebView2 ölçü öykünmesiyle 3840×2160 ve %200 ölçekte çizdi. 17 sayfada aynı denetimler temiz. Bu gerçek 4K ekran değildir.
- Sanal makinedeki `ac03bec` 4K tekrarı tamamlanmadı. İlk turda 17 sayfanın 7'si taranınca konuk dondu. İkinci turda görüntü 1024×768'e düştü ve 9 sayfa tarandı. İki tur da PASS sayılmadı.

**Bilinen küçük görsel kusurlar.** İşlevi etkilemez, 1.1.0'da düzeltilmedi.

- Genel bakış ve Raporlar sayfalarında bağdaştırıcı seçim kutusu "Ağ bağdaştırıcısı seç" yazısının sonunu kesiyor.
- Analiz tablosunda çok büyük sapma puanları (örneğin 35.891,8) iki satıra bölünüyor.

**Sanal makineler.** WireVanta-Test kapalı, WireVanta-Peer ve Peer-02 kayıtlı oturumları yerinde, yapılandırmaları koşudan önceki kopyalarla karşılaştırıldı. Tek fark, WireVanta-Test disk kaydında klona ait bağlı disklerin görünmesi. 14 Aralık tarihli WireVanta-Test oturumunun 20 Aralık'ta kaybedildiği kayıt geçerliliğini korur. Bu koşularda yalnız tek kullanımlık klon ve anlık görüntüsü alınmış Hyper-V eşi çalıştırıldı.

### 20 Aralık 2026 — v1.1.0 yayını

**PASS.** [WireVanta 1.1.0](https://github.com/HmzT270/WireVanta/releases/tag/v1.1.0) yayımlandı. `v1.1.0` etiketi mühürlü adayın kaynağı `ac03becdd0074cd0a06b4dedc658d7ee090ed57b` üzerindedir. Bu kaynakta ve kabul belgesi `030aeed` üzerinde CI ve CodeQL başarılı, açık kod tarama uyarısı 0.

Paket yeniden derlenmeden `artifacts/releases/1.1.0` klasörüne kopyalandı ve paket denetimini geçti. Kurulum EXE, MSI, `SHA256SUMS.txt`, SBOM, sürüm notları ve üçüncü taraf bildirimleri yüklendi. Altı dosya GitHub'dan geri indirildi ve mühürlü paketle bayt düzeyinde aynı çıktı. `SHA256SUMS.txt` mühürlü paketin tamamını listeler. Tek başına çalışmayan `WireVanta.Desktop.exe` ve `WireVanta.Service.exe` ayrıca yüklenmedi. RC1, RC2 ve RC3 geçersiz olarak işaretlidir.

### 20 Aralık 2026 — proje kapanışı

Proje sahibi 3.600 sn soak kararını yazılı olarak doğruladı ve kapanışı istedi. Kesin durumlar, bütün fazların nihai durumu, temizlik sonucu ve kullanıcı kararları [proje kapanış raporunda](project-closure-report.md).

**Kanıt kaybı.** Kapanış denetimi sırasında `lifecycle-ac03bec` ve `offline-ac03bec` koşularının sekiz ayrıntılı MSI alt günlüğü ile üç küçük ağ çıktısı, klonun dalıyla birlikte silindi (1.1.1 çalışmasında tümü kurtarıldı). Ana günlükler ve sonuç kayıtları duruyor, PASS kararları bunlara dayanır. [Ayrıntı](project-closure-report.md#temizlikte-kaybedilen-günlükler)

### 20 Aralık 2026 — v1.1.1 düzeltme sürümü

**PASS · yayın.** [WireVanta 1.1.1](https://github.com/HmzT270/WireVanta/releases/tag/v1.1.1), kaynak `12d5715f71f0bda295cd75d65644c9f572bbadac`. 1.1.0'da bilinen iki görsel kusur ile rapor, günlük ve tablo kusurları düzeltildi. Rapor dosyası, 100 MiB günlük sınırı, erişilebilirlik ve kurulum yaşam döngüsü kurulu uygulamada doğrulandı.

**BLOCKED · 900 sn gönderim, 1.193 MiB/s.** Test bağlantısının yeniden iletimi artık sistem genelinden ayrı ölçülüyor: 21.720 bayt, eşik sıfır. Ürün ölçütleri sınırlar içinde. Yukarıdaki `1cc46b4` kaydı değişmedi.

Düzeltmeler, ölçümler, kuyruk kaybı analizi ve kanıt kayıtları [kapanış raporunun 1.1.1 bölümünde](project-closure-report.md#111-düzeltme-sürümü).

### 21 Aralık 2026 — kalan doğrulamalar

**FAIL · 900 sn alım, 468 MiB/s, değerlendirici kuralı.** Ürün kaybı, atıf ve adaptör farkı 0. 96 bayt Unknown, kaynağı olan süreç kanıtlanamadı. Eş test bağlantısında 38.037.643 bayt yeniden gönderdi. Eşin sistem sayacı bunu 0 gösterdi, bu yüzden yukarıdaki `1cc46b4` alım PASS kaydı sıfır yeniden iletimi kanıtlamaz.

**PASS · 900 sn alım, temiz ortamda tekrar.** Chrome, Docker ve Spotify kapalıyken Unknown 0, kayıp 0, atıf farkı 0. Eş 18.219.520 bayt yeniden gönderdi, istisna kapsamında. İlk koşunun FAIL kaydı yukarıda korunur.

**Onaylı kapsam istisnası · sıfır yeniden iletim şartı.** Proje sahibinin 21 Aralık kararı, yalnız sanal laboratuvar. PASS sayılmaz.

**PASS · Narrator `12d5715` ve adsız denetim taraması %150/%200 görünüm alanında 17/17.** [Ayrıntı](project-closure-report.md#kabul-sonuçları)

## Kurulum ve kaldırma

Kişisel kullanım için masaüstündeki aynı mühürlü Burn EXE çevrimdışı WebView2 zincirini içerir. Bağımsız MSI önceden mevcut WebView2 Runtime gerektirir. Kurulumdan önce paket SHA-256 değerini manifestle karşılaştır. Windows güvenlik uyarısında paketin gerçek imza ve köken durumunu kontrol et. Normal kaldırmada Windows'un Yüklü Uygulamalar sayfasından WireVanta'yı kaldır. Varsayılan işlem veriyi korur. Testte açık veri silme senaryosu yalnız yedek ve sahiplik doğrulamasıyla çalıştırılır.

Üretim aktarımı için aday baytları tekrar derlenmeden kullanılır. Kurulum ve diğer zorunlu kabul sonuçları aynı SHA-256 kimliğine bağlandıktan sonra `artifacts/releases/1.1.0` hedefi doğrulanır. [Üretim kabul matrisi](../../release/production-acceptance.md)
