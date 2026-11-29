# Phase 03 — Desktop Host & Secure IPC

[Bağlayıcı master plan](../master-plan.md) proje sınırlarını, sözleşmeleri ve ortak kalite politikasını tanımlar.

Bağımlılık: Phase 02 teslimi ve master plandaki teknik bağımlılıklar.

- **WV-P03-T01** · Desktop, Client/Server, Contracts. Açık Kestrel Named Pipe HTTP/2, ACL, SCM PID ve health.
- **WV-P03-T02** · WPF WebView2, bridge, origin/schema, correlation, reconnect ve single instance.
- **WV-P03-T03** · Yerel gerçek kullanıcı pipe/no-TCP testi ve üretim ACL ile SCM kimlik doğrulamasının kritik kontrolleri. Kapsamlı iki hesaplı ACL ve SCM kabulü DEFERRED → Phase 13.
- **WV-P03-T04** · İki SID, immutable operation, nonce, replay, expiry ve farklı admin UAC protokolünü fixture ile doğrula.
- **WV-P03-T05** · Phase 01 gerçek MSI/Burn build kanıtı ve paket tasarımı değerlendirilir. Runtime paket ve RC doğrulaması Phase 13. Offline installer, locale, yükseltme, geri alma ve kaldırma kabulü DEFERRED → Phase 14.

## Kabul

P01-T04/T05, P02 lifecycle. Yerel auth ve pipe kanıtı, fail-closed sözleşmesi ve paket fizibilitesi.

İlgili teknik belgeleri güncelle. Türkçe faz raporu, ayrıntılı commit ve push sonrasında sıradaki faza geç.
