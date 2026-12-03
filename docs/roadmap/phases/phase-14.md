# Phase 14 — Windows Installer & Production Release

[Bağlayıcı master plan](../master-plan.md) proje sınırlarını, sözleşmeleri ve ortak kalite politikasını tanımlar.

Phase 13 geliştirme teslimi ve master plandaki teknik bağımlılıklar geçerlidir. Üretim kabulü, Phase 13’ten taşınan üç zorunlu sonuca da bağlıdır.

- **WV-P14-T01** · Windows x64 self-contained Desktop/Service, React bundle ve native runtime, WiX projeleri, ACL ve SCM.
- **WV-P14-T02** · Per-machine MSI/major upgrade, de/tr transform, WixStdBA ve çevrimdışı Evergreen EXE.
- **WV-P14-T03** · Repair/upgrade/rollback, data keep/purge, sahip olunan kaynak temizliği.
- **WV-P14-T04** · Gerçek final MSI/EXE build ve temiz Windows standard user, offline, runtime eksik, 3 locale, repair, upgrade/rollback/uninstall ve gerçek service/pipe/traffic smoke. Varsa Authenticode. Önceki fazlardan ertelenen installer kabulü burada kapanır. Yayın öncesinde resmi 30 dakika normal yük, resmi 24 saat soak ve gerçek Windows uyku/devam için [kabul matrisi](../../release/production-acceptance.md) izlenir.
- **WV-P14-T05** · artifacts/releases/1.0.0 altında EXE/MSI, SHA256SUMS, notes, notices, SBOM ve iki kurulu EXE. Rapor ve kurulum belgeleri.

## Kabul

Phase 13 RC, son build ve VM kurulum kabul kanıtı zorunlu. Üç ertelenmiş sonuç ve Phase 14’ün zorunlu kurulum kontrolleri PASS olana kadar nihai üretim yayını **BLOCKED**. Mevcut VirtualBox ortamında yeni uzun koşu başlatılmaz. Ayrıcalıklı işlemler için açık izin gerekir. Dış yayın kullanıcıya ait. Gözlenen Windows sonuçları ve açık senaryolar [Phase 14 raporunda](../reports/phase-14-report.md) izlenir.

İlgili teknik belgeleri güncelle. Türkçe faz raporu, ayrıntılı commit ve push ile geliştirme teslimini kaydet.
