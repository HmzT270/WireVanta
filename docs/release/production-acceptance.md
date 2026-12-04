# WireVanta 1.0.0 üretim kabulü

**Üretim durumu** BLOCKED. Phase 13 ve Phase 14 geliştirme teslimi tamamlandı. Yayın için aşağıdaki zorunlu kontrollerin her biri PASS olmalıdır. [Master plan](../roadmap/master-plan.md)

## Kabul matrisi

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
| Nihai imza ve SmartScreen | Authenticode `NotSigned` · SmartScreen NOT RUN | Gerçek Windows gözlemi açık |

Geçmiş FAIL, NOT RUN ve BLOCKED sonuçları ile PASS ölçümleri [Phase 13 raporunda](../roadmap/reports/phase-13-report.md) korunur. Yeni uzun koşular mevcut VirtualBox ortamında başlatılmaz.

## Yayın kontrol listesi

- [ ] Windows 11 x64 4+ vCPU, 16 GB ve SSD referans ortamında Release ile resmi 30 dakika normal yük. Servis ortalama CPU ≤%3, servis private working set <150 MB, Desktop/WebView2 <350 MB. Gerçek 10 saniyelik örnekleme hedefi ve 15 saniyelik kesintisizlik sınırı geçerli. Trafik atfı, IPC, ETW ve kuyruk kanıtını kaydet.
- [ ] Aynı referans kriterleriyle resmi 24 saat kesintisiz soak. Mevcut araçtaki süre ve eşikleri uygula. Kaynak, trafik, IPC, ETW ve kuyruk ölçümlerini ve kapanışı doğrula.
- [ ] Gerçek Windows uyku ve devam olaylarını, sayaç baseline yenilenmesini, IPC yeniden bağlanmasını ve sürdürülen trafik ölçümünü doğrula. Hypervisor pause ve kayıtlı durum bu kontrol için geçersizdir.
- [ ] Clean Windows offline, standart hesap/UAC, üç dil, runtime yok/mevcut, MSI ve EXE, repair, upgrade ve rollback, keep/purge ve kurulum sonrası service, pipe, SQLite ve gerçek trafik smoke sonuçlarını ekle.
- [ ] Final x64 MSI ve Burn EXE, iki uygulama EXE’si, SHA256SUMS, release notes, üçüncü taraf bildirimleri ve SBOM doğrulansın. Nihai baytlardan hash üret. Authenticode ve SmartScreen durumunu kaydet. Yerel aday doğrulaması [Phase 14 raporunda](../roadmap/reports/phase-14-report.md).
- [ ] Bütün zorunlu sonuçları, ortamı ve doğrulanmış kanıt referanslarını Phase 14 raporuna işle. Dış yayın ve tag yetkisini kullanıcıda bırak.

## WireVanta 1.1.0 aday kabulü

Üretim durumu **BLOCKED**. Aşağıdaki aday sonuçları v1.0.0 tarihsel kanıtını değiştirmez. Kurulum ve performans kanıtı, Phase 19'da tek bir temiz commit'ten üretilmiş adayın dosya hash'leriyle ilişkilendirilir.

| Kontrol | v1.1.0 durumu | Gereken kanıt |
|---|---|---|
| Resmi 30 dakika normal yük | BLOCKED | Kararlı referans Windows ve mühürlü aday |
| Resmi 24 saat kesintisiz soak | NOT RUN | Kararlı referans Windows ve mühürlü aday |
| Gerçek Windows uyku/devam | BLOCKED | Windows uyku durumlarını destekleyen fiziksel ortam |
| Runtime eksikken çevrimdışı kurulum | BLOCKED | Paylaşılan WebView2 Runtime bulunmayan, ayrıca yetkilendirilmiş temiz Windows |
| Authenticode ve SmartScreen | NOT RUN | Nihai paketlerin gerçek imza durumu ve dosya kökeniyle Windows gözlemi |
| LocalService ve kısa ETW doğruluk regresyonu | PASS · Phase 15 ara medya | Dört TCP/UDP IPv4/IPv6 vakası, 10 burst/120 gönderici, geç TCP IPv4/IPv6 ve sıfır ETW/kuyruk kaybı. Mühürlü adaya aktarım ayrıca değerlendirilir. [Phase 15 raporu](../roadmap/reports/phase-15-report.md) |
| Geniş ETW yük matrisi ve kaynak bütçeleri | NOT RUN · ürünle geniş matris. FAIL · bağımsız IPv6 ters yön hedefi ve kritik tüketici kapsamı | 16 GiB ayrı referans ortamı ve mühürlü adayla ölçüm |
| WebView2 ve yeni ekranlar | PASS · Phase 16 kısa smoke. BLOCKED · yüksek native çözünürlük ve %200 | 17 ekran, %100/%125/%150, üç dil/tema örneği, Narrator smoke. Phase 17'den etkilenen ekranlar ve mühürlü aday tekrar değerlendirilir. [Phase 16 raporu](../roadmap/reports/phase-16-report.md) |
| Reader yardımı | NOT RUN | Güncel aday ve iki Windows hesabı ile Phase 18 güvenlik matrisi |
| Gerçek v1.0.0 → v1.1.0 upgrade ve rollback | NOT RUN | Referans v1.0.0 paketlerinden veri, servis SID'si, IPC ve kurulu Desktop readback |

Bağlayıcı süreler, sınırlar ve geçmiş kanıtlar [v1.1.0 planında](../roadmap/v1.1.0-plan.md). Paket kimliği ve ilerleme [Phase 19 planında](../roadmap/phases/phase-19.md) izlenir.
