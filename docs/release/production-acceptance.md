# WireVanta 1.0.0 üretim kabulü

**Üretim durumu** BLOCKED. Phase 13 geliştirme teslimi tamamlandı. Phase 14 derleme ve kurulum geliştirmesi yürütülebilir. Yayın için aşağıdaki zorunlu kontrollerin her biri PASS olmalıdır. [Master plan](../roadmap/master-plan.md)

## Kabul matrisi

| Kontrol | Mevcut kanıt | Yayın durumu |
|---|---|---|
| LocalService, sıfır TCP listener, Reader ACL, iki hesapla UAC, firewall ve GPO, tepsi SCM | PASS · gerçek Windows | Phase 13 kanıtı |
| TCP/UDP IPv4/IPv6, kontrollü burst, bağımsız peer, iki VPN çevrimi ve IPC toparlanması | PASS · gerçek Windows | Phase 13 kanıtı |
| Resmi 10 dakika idle, Dashboard p95 ve kısa örnekleme ön doğrulaması | PASS · gerçek Windows | Phase 13 kanıtı |
| Yerel kalite kontrolleri ve C# CodeQL | PASS · Phase 13 | Nihai değişiklikler için ilgili kontrolleri yeniden çalıştır |
| Resmi 30 dakika normal yük | FAIL · son koşuda 58/60 çevrim ve 36,776 sn VirtualBox heartbeat kesintisi | DEFERRED → Phase 14 yayın öncesi nihai kabul |
| Resmi 24 saat kesintisiz soak | NOT RUN · normal yük koşusu tamamlanmadı | DEFERRED → Phase 14 yayın öncesi nihai kabul |
| Gerçek Windows uyku/devam | BLOCKED · ortamın firmware'i Windows uyku durumlarını sunmuyor | DEFERRED → Phase 14 yayın öncesi nihai kabul |
| Temiz Windows MSI ve Burn yaşam döngüsü | DEFERRED → Phase 14 | Phase 14 VM kanıtı gerekli |

Geçmiş FAIL, NOT RUN ve BLOCKED sonuçları ile PASS ölçümleri [Phase 13 raporunda](../roadmap/reports/phase-13-report.md) korunur. Yeni uzun koşular mevcut VirtualBox ortamında başlatılmaz.

## Yayın kontrol listesi

- [ ] Windows 11 x64 4+ vCPU, 16 GB ve SSD referans ortamında Release ile resmi 30 dakika normal yük. Servis ortalama CPU ≤%3, servis private working set <150 MB, Desktop/WebView2 <350 MB. Gerçek 10 saniyelik örnekleme hedefi ve 15 saniyelik kesintisizlik sınırı geçerli. Trafik atfı, IPC, ETW ve kuyruk kanıtını kaydet.
- [ ] Aynı referans kriterleriyle resmi 24 saat kesintisiz soak. Mevcut araçtaki süre ve eşikleri uygula. Kaynak, trafik, IPC, ETW ve kuyruk ölçümlerini ve kapanışı doğrula.
- [ ] Gerçek Windows uyku ve devam olaylarını, sayaç baseline yenilenmesini, IPC yeniden bağlanmasını ve sürdürülen trafik ölçümünü doğrula. Hypervisor pause ve kayıtlı durum bu kontrol için geçersizdir.
- [ ] Clean Windows offline, standart hesap/UAC, üç dil, runtime yok/mevcut, MSI ve EXE, repair, upgrade ve rollback, keep/purge ve kurulum sonrası service, pipe, SQLite ve gerçek trafik smoke sonuçlarını ekle.
- [ ] Final x64 MSI ve Burn EXE, iki uygulama EXE’si, SHA256SUMS, release notes, üçüncü taraf bildirimleri ve SBOM doğrulansın. Nihai baytlardan hash üret. Authenticode ve SmartScreen durumunu kaydet.
- [ ] Bütün zorunlu sonuçları, ortamı ve doğrulanmış kanıt referanslarını Phase 14 raporuna işle. Dış yayın ve tag yetkisini kullanıcıda bırak.
