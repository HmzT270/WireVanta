# WireVanta 1.0.0 — Onaylı Phase 00 Master Plan

Kullanıcı 29 Kasım 2026 tarihinde revize planı kabul etti ve Phase 01 VM denemesini atladı. Bu belge, roadmap, faz planları ve ADR'lerle birlikte uygulamanın bağlayıcı teknik şartnamesidir. Faz sonu ayrıntılı Türkçe commit, HmzT270/WireVanta deposuna push ve sıradaki geliştirme fazına geçiş ek onay olmadan yapılır. Ayrıcalıklı sistem işlemleri için açık izin gerekir.

## Ürün ve erişim

Windows 11 x64, ilk sürüm 0.1.0-alpha, hedef 1.0.0. Teknik alt sınır build 26100. Sürüm matrisi Windows 11 25H2, 26H2 ve destek kapsamındaki 24H2 Enterprise. WireVanta yerel çalışır. Bulut, ürün hesabı, telemetri SDK, reklam veya dış LLM gerektirmez. Harici ölçüm yalnız açıkça izinli hedeflere gider. Paket içerikleri, parola, credential ve HTTP body toplanmaz. Microsoft Evergreen güncellemesi ayrı bir runtime mekanizmasıdır.

Makine genelindeki ağ verisi yönetici tarafından seçilen WireVanta Readers grubuna açıktır. Servis LocalService olarak, servis SID'sine özel dosya erişimiyle çalışır. Kurulum yönetici kimliğini otomatik Reader yapmaz. Firewall için her işlemde UAC, aynı Desktop EXE'nin WebView2 açmayan native modu. Kurulu ürünün iki EXE'si WireVanta.Desktop.exe ve WireVanta.Service.exe. Marka tescili, ürün lisansı, imzalama kimliği ve dış yayın ayrı kullanıcı kararlarıdır. Phase 12'de logo için ayrıca onay alınır. Phase 01 için WiX 7.0.1 OSMF EULA v1.1 kabulü ve proje bazlı restore/build yetkisi kullanıcıdan alındı. Sistem genelinde yazılım kurma, Windows Service kaydı, yükseltilmiş işlem ve sistem ayarı değişikliği için ayrı açık izin gerekir.

## Mimari ve proje grafiği

~~~mermaid
flowchart LR
  R[React statik UI] --> B[WebView2 JSON bridge]
  B --> D[WPF Desktop]
  D --> C[IPC Client]
  C --> N[Named Pipe HTTP/2 gRPC]
  N --> I[IPC Server]
  I --> M[Service ve 14 modül]
  M --> P[Persistence tek SQLite sahibi]
  M --> W[Platform.Windows]
  D -. İşlem başına UAC .-> H[Aynı Desktop EXE native mod]
  H --> C
  H --> A[Sabit Windows API adaptörleri]
~~~

Modular Monolith, Clean Architecture, pragmatik DDD/CQRS, feature yapısı, client/service ve event-driven çalışma. MVVM yalnız native lifecycle ve host görevlerinde. Bağımlılıklar Desktop → IPC.Client → Contracts, Desktop → Platform.Windows, Service → IPC.Server/Modules/Platform.Windows/Persistence, IPC.Server → Contracts ve Modules, Modules/Platform/Persistence → Abstractions ve SharedKernel, Abstractions → SharedKernel. Domain EF, Windows, gRPC ve UI tiplerinden bağımsızdır. SharedKernel kimlik/zaman/ölçüm değerleri, Abstractions ihtiyaç duyulan portlar, Contracts ortak protobuf çıktısı. Service tek composition root. Modül içi erişimler yasak. Domain kurallı modüllerde Domain/Application/Contracts, okuma ağırlıklı modüllerde Application/Contracts, olay işleme için gerektiğinde Infrastructure. Windows, EF ve gRPC adaptörleri kendi projelerinde. Genel repository veya mediator eklenmez.

| Modül | Sorumluluk ve public kullanım | Veri kaynağı |
|---|---|---|
| Traffic | Ölçüm kalitesi, batch, snapshot. GetSnapshot, WatchTraffic | Network, Applications |
| Applications | Süreç ve executable kimliği, ilk görülme ve Unknown. ListApplications, GetApplication, GetProcess, ApplicationObserved | Windows process portu |
| Connections | TCP/UDP endpoint ve gözlem. ListConnections, GetConnection, ListConnectionHistory | IP Helper, Applications ve ETW |
| Network | Adaptör, adres, link, gateway/DNS, kalite ve kesinti. ListAdapters, GetAdapter, GetQuality, WatchQuality | Windows adaptör ve ölçüm portları |
| Devices | Yetkili yerel komşu görünümü, etiket ve görülme. ListDevices, RefreshDevices, UpdateDeviceLabel, DeviceObserved | Network, IP Helper |
| Firewall | Sahiplik, plan, audit ve rollback. ListRules, PreviewChange, native privileged operation | Applications, Windows Firewall |
| Security | İlk uygulama/cihaz, firewall ve sapma olayı. ListSecurityEvents, GetSecuritySummary | Applications, Devices, Firewall, Analytics |
| Diagnostics | Yerel ağ ve izinli hedef kontrolleri. RunDiagnostics, ListDiagnosticRuns, GetDiagnosticRun | Network ve Settings |
| History | Aralık, rollup ve retention. QueryUsage, CompareUsage | Traffic |
| Analytics | Zirve, dağılım, trend ve anomaly. GetUsageAnalytics, ListAnomalies, SetAnomalyFeedback | History ve kalite |
| Quotas | Dönem, eşik, tahmin. ListQuotas, SaveQuota, GetQuotaProgress | History ve adaptör |
| Reports | Rapor ve kontrollü export. PreviewReport, StreamExport | History, Analytics, Network |
| Notifications | Geçmiş, tercih ve okundu. ListNotifications, MarkRead, WatchNotifications | Security, Quotas, Network, Settings |
| Settings | Kullanıcı ve makine politikası. GetSettings, UpdateUserSettings, native UpdateMachineSettings | Depolama ve rol |

~~~mermaid
flowchart LR
  Network --> Traffic --> History
  Network --> Devices --> Security --> Notifications
  Network --> Diagnostics
  Network --> Notifications
  Network --> Reports
  Applications --> Traffic
  Applications --> Connections
  Applications --> Firewall --> Security
  Applications --> Security
  History --> Analytics --> Security
  History --> Reports
  Analytics --> Reports
  History --> Quotas --> Notifications
  Settings --> Notifications
~~~

Kalıcı olay ilgili SQLite işlemiyle atomik. Canlı snapshot bellekte sınırlı. Bir ekran için çift yönlü okuma gerekiyorsa IPC sorgu bileşimi, internal dosya veya EF entity import'u değil.

## Host, IPC, bridge ve ayrıcalık

Phase 02 Sdk.Web projesi, çıplak Generic Host ve console/SCM yaşam döngüsü. Sağlık servis durumu ve yerel startup kaydıyla doğrulanır. Phase 03 CreateEmptyBuilder ve açık Kestrel, yalnız tek Named Pipe HTTP/2 endpoint. Pipe readiness Starting/Ready/Degraded, DB ready olana kadar domain istekleri kapalı. Development kullanıcı/workspace pipe, production WireVanta.Service.v1. Vite yalnız P04'ten itibaren açık debug loopback geliştirme sunucusudur. applicationUrl, URL/port env/CLI, IIS ve Kestrel:Endpoints bind kaynağı değildir. Hatalı adres veya pipe başlangıcı fail closed. Dev/prod, varsayılan/hatalı ayar, shutdown ve restart testlerinde backend inbound TCP listener sıfır.

Yerel dışı pipe bağlantıları OS düzeyinde engellenir. Servis SID oluşturma, Reader ve gereken yönetici/SYSTEM bağlantı hakkı. İstemci ConnectCallback ve NamedPipeClientStream kullanır, production pipe PID'si beklenen SCM PID'siyle doğrulanır. Server Windows token'dan SID, etkin grup, elevation ve oturumu alır. Fail closed. Identity ve rol gRPC çağrısı başına uygulanır. Protobuf wirevanta.<module>.v1. Health/capability önce, eklemede capability ve minor, major uyuşmazlık kontrollü hata. Silinen alan numaraları rezerve. UTC yarı açık zaman aralığı, cursor ve en fazla 200 liste sonucu, int64 byte ve bridge ondalık string. Hata aileleri INVALID_ARGUMENT, PERMISSION_REQUIRED, UNAVAILABLE, UNSUPPORTED, DEADLINE_EXCEEDED, VERSION_MISMATCH, CONFLICT, INTERNAL.

Bridge JSON Schema 2020-12 sözleşmesi version/type/requestId/operation/timestampUtcMs/payload, response status/error.code/messageKey/params. Türler request, response, cancel, subscribe, event, unsubscribe. Stream subscriptionId/epoch/sequence ve snapshot/delta/reset/end. Kayıp veya reconnect yeni snapshot alır. JSON 256 KiB, gRPC unary 1 MiB, istemci başına 32 unary ve 4 abonelik, normal deadline 5 sn, 0,5–15 sn jitter'lı reconnect. Export 64 KiB parça ile native Save dialog'a yazılır. C# JsonSchema.Net, build-time Ajv ve ortak fixture, Zod form. Production WebView2 https://app.wirevanta.local, salt okunur local mapping ve exact origin/ana frame. Uygun CSP, kapalı DevTools ve host objects. Harici kaynak, navigation, frame, yeni pencere, download ve izin varsayılan reddedilir. Bridge allowlist sınırlı typed işlemler. Katalogda sahip, rol, çağıran, şema, hata, timeout, streaming ve test durumu.

Native yetkili işlem, en az 128 bit CSPRNG operation ID ve 256 bit tek kullanımlık requester token. Service requester SID/oturum, izinli tür, hedef, beklenen sürüm ve doğrulanmış immutable parametrelere bağlar. Token yalnız özet olarak kalıcı kayda girer. Aynı requester native onayı handoff'u bir kez yetkilendirir. Program Files altındaki aynı EXE runas ile sabit mod/opaque ID alır, WebView2 yüklemez. Windows token'dan approver SID, etkin Administrators, elevation ve aynı etkileşimli oturum doğrulanır. Farklı yönetici SID'si desteklenir. Native yönetici onayından sonra tek kullanımlık execution token, claim atomik. Handoff en çok 120 sn, execution token en çok 30 sn. İki ayrı SID, dondurulmuş parametre, kısa süre, replay önleme, claim öncesi cancellation, güvenli idempotency ve post-claim gerçek sonuç. Kesinti NeedsReconciliation. Firewall yalnız WireVanta kuralı, sürüm/GPO/readback ve onaylı rollback. Makine tercihleri, bakım, Reader üyeliği ayrı typed handler. SCM yalnız WireVanta Start/Stop/Restart, beklenen image doğrulaması. Servis yokken kimlikli geçici native pipe, bağımsız SCM okuması ve Windows Event Log audit. Başarı bağımsız OS/depoda readback ile doğrulanır. Audit ID, requester/approver SID, tür, hedef, parametre özeti, zaman, karar, OS sonucu ve readback taşır. Arbitrary komut, executable, shell veya dosya hedefi yok.

## Ölçüm ve veri

NetworkInterface ve IP Helper yaklaşık 1 sn 64-bit sayaç, monotonic zaman, reset/uyku/değişimde yeni baseline. ETW/TraceEvent TCP/UDP ve süreçte boot + PID + başlangıç zamanı. Atanamayan Unknown, ETW ve kuyruk kaybı ayrı. Ürün yalnız sahipliği kanıtlanan trace session'ı kapatır. IP Helper TCP durumu ve yerel UDP endpoint; UDP uzak uç olay gözlemlenirse. Pasif IPv4/IPv6 neighbor keşfi izinli aktif interface, gözlenen MAC/hostname, ilk/son zaman, label ve manuel yenileme. UI offline/stale/permission/unavailable/unsupported farklarını gösterir. Router entegrasyonu olmadan diğer cihazların toplam interneti ölçülemez. Adaptör byte sayısı ISP faturası değildir. VPN, virtual ve loopback işaretlenir, adaptör ve ETW toplamları birleşmez, kota tek seçili adaptör.

Pipeline collector → bounded channel → attribution → aggregation → snapshot/SQLite batch → IPC. Başlangıç kapasitesi ETW 16.384, snapshot kuyruk 2, her UI serisi 900. Collector callback hafif. Kalite 30 sn örnekleme, 2 sn timeout, son 20 deneme, ardışık RTT farklarının mutlak ortalaması ve gerçekleşen denemelerde timeout oranı. Kesinti üç başarısızlıkta açılır, iki başarıda kapanır. Uyku, değişim veya kapalı hedef kayıp sayılmaz.

SQLite + EF Core tek servis DB. ProgramData/WireVanta Data/Logs/Config/Backups/Diagnostics ACL servis SID, SYSTEM ve bakım yöneticileri. LocalAppData/WireVanta tercihler ve WebView2 profili. Production payload salt okunur Program Files. IP/MAC/hostname, kesin uzak uç ve tam executable yolu için saklama ve export gizlilik seçenekleri. Varsayılan CSV/JSON hassas alanları dışarıda bırakır, formül yorumuna karşı metni kaçışlar. Log ve error redakte. Kişisel veri test fixture olmaz.

~~~mermaid
erDiagram
  APPLICATION ||--o{ PROCESS_INSTANCE : runs
  PROCESS_INSTANCE o|--o{ CONNECTION_OBSERVATION : owns
  APPLICATION o|--o{ USAGE_SERIES : attributes
  ADAPTER o|--o{ USAGE_SERIES : measures
  USAGE_SERIES ||--o{ USAGE_BUCKET : aggregates
  ADAPTER ||--o{ DEVICE : observes
  DEVICE ||--o{ DEVICE_SIGHTING : seen
  ADAPTER ||--o{ QUALITY_SAMPLE : samples
  ADAPTER ||--o{ OUTAGE : records
  ADAPTER ||--o{ QUOTA_POLICY : meters
  QUOTA_POLICY ||--o{ QUOTA_PERIOD : calculates
  APPLICATION ||--o{ FIREWALL_RULE : manages
  FIREWALL_RULE ||--o{ FIREWALL_AUDIT : journals
  PRIVILEGED_OPERATION ||--o{ PRIVILEGED_AUDIT : records
  USAGE_SERIES ||--o{ ANOMALY : evaluates
  EVENT_RECORD ||--o{ NOTIFICATION_STATE : acknowledged
  DIAGNOSTIC_RUN ||--o{ DIAGNOSTIC_RESULT : contains
~~~

P02 MachineSettings, UserSettings, MaintenanceState. P05 application/process/adapter/usage/connection. P07 device/sighting/quality/outage. P08 firewall/security/PrivilegedOperations/PrivilegedAudit. P09 kota policy/period/threshold/rollup. P10 diagnostic run/result, notification state. P11 anomaly/feedback. P03 yetki protokolünü test store ile doğrular. Raporlar mevcut veriden. Süreç unique bootId/PID/startTimeUtc, bucket unique series/grain/startUTC, tarama grain/startUTC, gözlem identity/time, operation ID ve audit UTC, quota threshold/dönem unique. Cursor time/ID. Byte/zaman SQLite INTEGER, UTC ve monotonic süre. Sıfır ile gap farklı.

1 dk bucket 30 gün, 15 dk özet 400 gün. Bağlantı ve kalite 7 gün, cihaz/tanılama/bildirim 30 gün, firewall/security 90 gün. Kota haftası pazartesi, kısa ayda fatura günü ay sonu, aktif dönemde saat dilimi sabit. Veri bütçesi DB+WAL 1 GiB, log 100 MiB, en fazla 3 otomatik yedek. Tek yazıcı, 1 sn/500 bucket, busy timeout 5 sn, WAL checkpoint. Bütçede sorun ayrıntıyı durdurur ve health bildirir. EF migration tek kaynağı backend/src/Persistence/WireVanta.Persistence/Migrations. Uygulanmış migration değişmez. Startup backup API, tek bakım kilidi, migration, integrity check. Hata recovery ve pre-upgrade DB rollback.

Akıllı analitik 28 gün, aynı saat ve iş günü/hafta sonu, en az 6 uygun emsal, %90 coverage. Medyan ve MAD, trend rolling average. Sensitivity 5/4/3 ve max(5 MiB, medyanın %25'i) alt eşiği. Referans, fark, kalite, örnek sayısı ve neden. Eksik geçmişte sonuç yok. Yerel feedback/suppression ve anomaly geçmişi. ML.NET ancak veri ve doğrulama sonrası değerlendirilir.

## UI, masaüstü ve i18n

Industrial Minimalism. Dark #181B19/#292F2B/#E6AA45. Light #F5F1E8/#E4DED0/#A63D19. System OS temasını izler. Dark varsayılan. Token, 70/25/5 rehberi, 4 px spacing, 4–6 px radius, yerel Inter ve IBM Plex Mono, 120–220 ms motion ve reduced motion. Durum metin/ikon/şekil, grafik desen/etiket/çizgi. Vurgu kontrastı Dark 8,43:1 ve 6,64:1, Light 5,64:1 ve 4,74:1. Bileşen AA testi, 1920×1080, 1366×768, 1280×720, 640×420 DIP ve %100/%125/%150 DPI. Wordmark logo onayına kadar.

AppShell native başlık, sidebar collapse, topbar, PageContainer, status, notifications. Paylaşılan Button, SearchField, Select, MultiSelect, DataTable, FilterBar, PageHeader, StatusIndicator, EmptyState, ErrorState, LoadingState, ConfirmationDialog, Tooltip, ChartContainer, PageContainer. Feature'lar pages/components/hooks/services/schemas/types/stores/tests ve public index. Page → Hook → Feature Service → Typed Bridge. Query async cache, Zustand kullanıcı durumu ve bounded seriler, ECharts, TanStack Table. Native tray, tek instance, pencere restore, isteğe bağlı startup, DPI/klavye, Service status ve safe shutdown. Vite production statik React bundle, Node kullanıcıya gerekmez.

Overview Dashboard/Traffic/Applications P06. Network Connections P06, Devices/Network Adapters/Connection Quality P07. Protection Firewall ve Security P08. Insights History/Analytics/Quotas P09, Reports P10, anomaly P11. System Settings/About P04, Diagnostics/Notifications P10, native polish P12. Henüz aktif olmayan özellik üretim menüsüne eklenmez.

Varsayılan ve fallback en, de/tr tam parity. i18n config/hooks/utilities/types/locales. Her dil common, navigation, dashboard, traffic, applications, connections, devices, adapters, network-quality, firewall, security, analytics, quotas, history, reports, notifications, diagnostics, settings, validation, errors, about. Locale-aware tarih/sayı/byte/hız/süre, plural/interpolation, dil anlık ve kalıcı. WPF Resources.resx, Resources.de.resx, Resources.tr.resx. Installer .wxl ve MSI transform. Almanca taşma, Türkçe karakter, screen reader, keyboard ve offline yerel varlık testi. Font/çeviri CDN yok.

## Kalite, release ve onay

P01 bootstrap baseline. Kritik domain/security/IPC/ölçüm ≥%85 line / ≥%75 branch, frontend bridge/iş kuralları ≥%80 line / ≥%70 branch, P13 toplam ≥%80 line. Generated protobuf, salt giriş ve migration scaffold istisnası belgelenir. Unit, integration, gerçek SQLite, Win32, GUI, privileged, installer VM, migration ve archive testleri. Test doubles yalnız test veya açık dev preview. Headless CI gerçek native testin yerine geçmez. Windows runner, locked restore/build, xUnit/architecture, format, npm ci/lint/typecheck/test/format/build, en-de-tr parity ve contract, Desktop smoke, CodeQL, Gitleaks ve dependency audit. Yüksek ayrıcalık ayrı onaylı test kategorisi.

Hedef backend idle CPU ≤%1, normal ≤%3, private working set backend <150 MB, Desktop/WebView2 <350 MB, Dashboard yaklaşık 1 s ve p95 ≤1,5 sn. Windows 11 x64 4+ vCPU/16 GB/SSD Release, 10 dk idle, 30 dk normal, kontrollü burst ve soak. v1.0.0 için soak 24 saattir. Proje sahibinin 19 Aralık 2026 kararıyla v1.1.0 soak kabul süresi 86.400 sn'den 3.600 sn'ye indirildi. Proje sahibi bu kararı 20 Aralık 2026'da yazılı olarak doğruladı. CPU, bellek, örnekleme, kesintisizlik, atıf ve kayıp eşikleri değişmedi. Daha önceki 24 saatlik soak kayıtları tarihsel kanıt olarak korunur.

Phase 13 bağımsız ağ, Windows politika ve referans ölçümü kanıtları korunur. Konak otomasyonu yalnız iki yetkilendirilmiş VM’yi kullanır ve ham dosyaları Git dışındaki erişim kısıtlı yerel dizinde toplar. Kullanıcının 3 Aralık 2026 kararıyla Phase 13 geliştirme kapanışı, üç zorunlu yayın kabulü ertelenerek yapılır. Resmi 30 dakika normal yük, 24 saat kesintisiz soak ve gerçek Windows uyku/devam **DEFERRED → Phase 14 yayın öncesi nihai kabul**. Mevcut VirtualBox ortamında yeni uzun koşu başlatılmaz. Süreler, kaynak eşikleri, 10 saniyelik örnekleme hedefi ve 15 saniyelik kesintisizlik sınırı korunur. Önceki FAIL, NOT RUN ve BLOCKED sonuçları geçmiş kanıt olarak korunur. Gerçek uyku/devam için işletim sistemi düzeyinde geçiş ve toparlanma kaydı gerekir. Üç kontrolün her biri PASS ve Phase 14 kurulum kabulü tamamlanana kadar nihai üretim yayını **BLOCKED**. [Kabul matrisi ve yayın kontrolü](../release/production-acceptance.md)

Dağıtım P01-T05 ve P03-T05 proje kapsamlı lisans/build fizibilitesi, P12-T04 locale/marka, P13-T04 RC paketleme ve P14 gerçek 1.0.0 build ile temiz Windows kabulü. Installer, upgrade, rollback ve uninstall VM kabulü Phase 14'te yürütülür. WiX per-machine MSI sabit UpgradeCode, sürüme özel ProductCode, major upgrade, downgrade guard, English temel/de-tr gömülü transform. Burn WixStdBA üç dil, aynı MSI ve imzalı offline Evergreen Standalone x64, runtime yoksa MSI bundle'a yönlendirir. Repair veri/erişim korur. Upgrade SQLite pre-upgrade yedeği, service stop, dosya/migration/health, ardından commit. Hata önceki binary ve uyumlu DB/servis geri yükleme. Uninstall sahip olunan servis, kural, grup ve payload'ı kaldırır. Varsayılan veri koruma, açık purge, mevcut profil reset ayrı. Evergreen paylaşılır. İmza varsa app/service, MSI ve Burn sırasıyla imza ve doğrulama. Yoksa unsigned dürüst rapor. SmartScreen gözlem.

P14 artifacts/releases/1.0.0 altında WireVanta-Setup-1.0.0-win-x64.exe, WireVanta-1.0.0-win-x64.msi, SHA256SUMS.txt, release-notes.md, THIRD-PARTY-NOTICES.md, sbom/. Kurulumda iki WireVanta EXE. Nihai hash son byte'lardan. Clean Windows offline, standard user/UAC, üç dil, runtime yok/mevcut, MSI ve EXE, repair, upgrade/rollback, uninstall keep/purge, pipe/gerçek trafik/SQLite, üç tema ve UI kapanınca service. Faz başına ayrıntılı Türkçe commit ve push yapılır. Attribution eklenmez. Tag, dış release ve geçmişi değiştirme ayrı yetki gerektirir.

Phase 14 yaşam döngüsü kabulü yalnız yetkilendirilmiş WireVanta-Test ortamında uygulanır. Kaldırma varsayılan olarak ölçüm verilerini korur. `WVPURGE=1` açıkça seçildiğinde bilinen yollar, korumalı ACL ve servis dosya sahipliği aranır. SCM kaydı imaj ve hizmet kimliğiyle, Readers grubu kurulumda kaydedilen SID ile, firewall kuralı doğrulanmış oluşturma kaydı ve Windows kural özellikleriyle eşleştirilir. Gerçek sonuçlar [Phase 14 raporuna](reports/phase-14-report.md) işlenir.

Faz planı ve progress kaydı zorunlu. Faz raporu, ayrıntılı commit ve push sonrasında sıradaki geliştirme fazı başlar. Her fazda ilgili unit ve integration testleri, build, lint, typecheck ve kalite kontrolleri çalıştırılır. Mimariyi etkileyen fizibilite ve kritik güvenlik engelleri geliştirme fazında çözülür. Kapsamlı Windows VM, UAC, LocalService, firewall ve sistem entegrasyonu kabulü Phase 13'tedir. Installer, upgrade, rollback ve uninstall kabulü Phase 14'tedir.

Doğrulama durumları PASS, FAIL, BLOCKED, SKIPPED, NOT RUN ve DEFERRED. DEFERRED hedef fazıyla birlikte kaydedilir. Eksik zorunlu kanıt BLOCKED, kullanıcı tarafından atlanan kontrol SKIPPED olarak kaydedilir. Kapsam, test/build, güvenlik, localization, performans, kabul ve açık riskler Türkçe raporlanır. Dev start sırası console service → readiness → (P03 pipe/P04 Vite) → WPF. Unicode/boşluklu repo yolu, gerçek exit code, yalnız kendi süreçlerini durdurma.

## Bağlayıcı ekler

- Kullanıcı, 4 Aralık 2026 tarihinde [WireVanta v1.1.0 Phase 15–19 planını](v1.1.0-plan.md), Phase 13–14 regresyon güvencelerini ve iki VM ile sınırlı test yetkisini onayladı. Phase 00–14 arşiv ve kabul kayıtları korunur. v1.1.0 yürütmesinde bu ek, yeni kapsam ve faz sırası için bağlayıcıdır.
- 4 Aralık 2026 görsel ve teknik revizyon onayı, Phase 15–16 yerel açıklarının giderilmesini ve ardından Phase 17–19'un otomatik yürütülmesini kapsar. Yerel kalite eşikleri korunur. Açık sistem, görsel ve performans kabulleri [Phase 19 aday kapılarında](phases/phase-19.md) izlenir.
- Phase 17, IPC 1.12 gözlem sorgularını, doğrulanmış uygulama kimliklerini ve Geçmiş ile Raporlar için ortak açık aralık semantiğini teslim eder. Yerel ve konuk Windows kanıtları ayrı tutulur. 28 günlük model `WV-FUT-AN01` olarak açıktır. [Phase 17 raporu](reports/phase-17-report.md)
- Phase 18, dar Readers erişim akışı, makine kurulum dili ve yerel MSI/Burn doğrulamasını teslim eder. Gerçek iki hesaplı UAC, kullanıcı profili, v1.0.0 yükseltme ve geri alma kabulleri açık. [Phase 18 raporu](reports/phase-18-report.md)
- Phase 19'un yerel v1.1.0 adayı temiz Git kaynağından mühürlendi. Üretim ve nihai aday dizinine aktarım zorunlu Windows kabulleri bekler. [Phase 19 raporu ve aday kimliği](reports/phase-19-report.md)
- 6 Aralık 2026. Görsel ve işlevsel düzeltmelerden sonraki `9e73a01` adayı ayrı mühürlendi. Önceki aday, test sonuçları ve eşikler korunur. Güncel kısa Windows ve referans koşuları ile üretim aktarımı açık. [Üretim kabul matrisi](../release/production-acceptance.md)
- Phase 19 hibrit kabulünde ana Windows öncelikle salt okunur envanter sağlar. Yetkili yükseltme sonrasında gerçek donanım kanıtı toplanabilir. Yıkıcı ve ayrıcalıklı sistem senaryoları onaylı VM'lerde kalır. Kişisel kullanım ve üretim ayrı kabul kapılarıdır. [Phase 19 güvenli yükseltme adımları](phases/phase-19.md#hibrit-windows-kabulü-ve-güvenli-yükseltme)

- [Faz sırası](roadmap.md) ve [ilerleme](progress.md)
- [Sürüm matrisi](../development/dependency-matrix.md) ve [Windows test VM](../development/windows-test-vm.md)
- [Klasör yapısı](../architecture/folder-structure.md) ve [kod standardı](../engineering/coding-standards.md)
- [Microsoft ETW](https://learn.microsoft.com/windows/win32/etw/controlling-event-tracing-sessions), [gRPC Named Pipes](https://learn.microsoft.com/aspnet/core/grpc/interprocess-namedpipes?view=aspnetcore-10.0), [WebView2 dağıtımı](https://learn.microsoft.com/microsoft-edge/webview2/concepts/distribution), [WiX OSMF](https://docs.firegiant.com/wix/osmf/)

## Risk ve kabul kapıları

| Risk | Kanıt ve sorumlu görev |
|---|---|
| Kurulu ve hedef araç farkı, uyumsuz peer/TFM | P01-T03 gerçek hedef restore/build/test |
| LocalService ETW, atıf, loss ve byte semantiği | P01/P05 kritik fizibilite, P13-T02 kapsamlı üretim doğruluğu |
| TCP fallback ve yanlış endpoint config | P02-T03 ve P03-T03 PID/socket kontrolü |
| Başka admin UAC, replay, belirsiz sonuç | P03-T04, P08-T03 ve P12-T01 iki SID ve OS readback |
| WiX lisansı ve offline Evergreen | P01-T05 onay/build, P13-T04 RC payload ve P14-T04 offline VM kurulumu |
| MSI i18n, rollback ve paylaşılan runtime | P03-T05, P12-T04, P13-T04, P14-T04 |
| İmzalama ve bağımlılık zinciri | Kaynak/imza/hash, P13-T04 RC, P14 son artifact ve SBOM |
| SQLite kaybı, WAL, disk ve migration | P02 backup, P09 retention, P13 stres, P14 installer rollback |
| Referans Windows sürekliliği ve uyku desteği | P13-T02 tarihsel kanıtı, P14-T04 kapanmadan önce 30 dk normal, 24 saat soak ve gerçek uyku/devam |
| UDP/cihaz kapsamı ve çift sayım | Kaynak ve quality ayrı, P05/P07/P09 gerçek örnek, kota tek adaptör |
| VM ve GitHub CodeQL yetkisi | P01 envanteri. Yetki yoksa BLOCKED, çalıştırılmamış kontrol PASS sayılmaz |
