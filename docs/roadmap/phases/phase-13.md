# Phase 13 — Quality, Security & Performance Hardening

[Bağlayıcı master plan](../master-plan.md) proje sınırlarını, sözleşmeleri ve ortak kalite politikasını tanımlar.

Bağımlılık: Phase 12 teslimi ve master plandaki teknik bağımlılıklar.

- **WV-P13-T01** · Tam test, threat model ve dependency/secret/CodeQL.
- **WV-P13-T02** · Soak, CPU/bellek/DB, reconnect/sleep/rollback, fix ve tekrar test.
- **WV-P13-T03** · RC kanıtı ve P14 için ayrı kullanıcı onayı.
- **WV-P13-T04** · RC MSI/Burn, offline payload version/hash/signature, locale, rollback ve unsigned/signing prova.

## Kabul

Kritik fail/blocker çözülür. RC dosyaları nihai release yerine geçmez.

İlgili architecture, contract, migration, UI ve test belgelerini aynı görevde güncelle. Türkçe faz raporu ve ayrıntılı commiti push ettikten sonra sıradaki faza geç.
