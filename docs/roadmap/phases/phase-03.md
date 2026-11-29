# Phase 03 — Desktop Host & Secure IPC

[Bağlayıcı master plan](../master-plan.md) proje sınırlarını, sözleşmeleri ve ortak kalite politikasını tanımlar.

Bağımlılık: Phase 02 teslimi ve master plandaki teknik bağımlılıklar.

- **WV-P03-T01** · Desktop, Client/Server, Contracts. Açık Kestrel Named Pipe HTTP/2, ACL, SCM PID ve health.
- **WV-P03-T02** · WPF WebView2, bridge, origin/schema, correlation, reconnect ve single instance.
- **WV-P03-T03** · Gerçek kullanıcı, dev/prod ACL ve no-TCP testleri.
- **WV-P03-T04** · İki SID, immutable operation, nonce, replay, expiry ve farklı admin UAC protokolünü fixture ile doğrula.
- **WV-P03-T05** · Onaylı VM’de gerçek test MSI/Burn: LocalService kayıt/start/remove, offline Evergreen, üç locale/transform, kontrollü upgrade rollback ve imza.

## Kabul

P01-T04/T05, P02 lifecycle. Auth, pipe ve erken installer VM kanıtı.

İlgili architecture, contract, migration, UI ve test belgelerini aynı görevde güncelle. Türkçe faz raporu ve ayrıntılı commiti push ettikten sonra sıradaki faza geç.
