# Phase 14 — Windows Installer & Production Release

[Bağlayıcı master plan](../master-plan.md) proje sınırlarını, sözleşmeleri ve ortak kalite politikasını tanımlar.

Bağımlılık: Phase 13 teslimi ve master plandaki teknik bağımlılıklar.

- **WV-P14-T01** · Windows x64 self-contained Desktop/Service, React bundle ve native runtime, WiX projeleri, ACL ve SCM.
- **WV-P14-T02** · Per-machine MSI/major upgrade, de/tr transform, WixStdBA ve çevrimdışı Evergreen EXE.
- **WV-P14-T03** · Repair/upgrade/rollback, data keep/purge, sahip olunan kaynak temizliği.
- **WV-P14-T04** · Gerçek final MSI/EXE build ve temiz Windows standard user, offline, runtime eksik, 3 locale, repair, upgrade/rollback/uninstall ve gerçek service/pipe/traffic smoke. Varsa Authenticode. Önceki fazlardan ertelenen installer kabulü burada kapanır.
- **WV-P14-T05** · artifacts/releases/1.0.0 altında EXE/MSI, SHA256SUMS, notes, notices, SBOM ve iki kurulu EXE. Rapor ve kurulum belgeleri.

## Kabul

P13 RC. Son build ve VM kabul kanıtı zorunlu. Ayrıcalıklı işlemler için açık izin gerekir. Dış yayın kullanıcıya ait.

İlgili teknik belgeleri güncelle. Türkçe faz raporu, ayrıntılı commit ve push sonrasında sıradaki faza geç.
