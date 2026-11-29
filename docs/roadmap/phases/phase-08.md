# Phase 08 — Firewall & Security

[Bağlayıcı master plan](../master-plan.md) proje sınırlarını, sözleşmeleri ve ortak kalite politikasını tanımlar.

Bağımlılık: Phase 07 teslimi ve master plandaki teknik bağımlılıklar.

- **WV-P08-T01** · Firewall/Security, native UAC/COM, immutable ownership, audit ve bağımsız verification/rollback.
- **WV-P08-T02** · Firewall/Security ve application durumu, yeni uygulama ve cihaz event’leri.
- **WV-P08-T03** · Replay/expiry, iptal, iki kimlik, ownership ve readback için aktif fazda kritik güvenlik kontrolleri. Farklı admin UAC, GPO, kesinti ve owned rule VM kabulü DEFERRED → Phase 13.

## Kabul

P03 yetki protokolü ve fail-closed testleri. Yalnız sahip olunan kural değişir. Gerçek firewall readback ve kural rollback kabulü Phase 13'tedir.

İlgili teknik belgeleri güncelle. Türkçe faz raporu, ayrıntılı commit ve push sonrasında sıradaki faza geç.
