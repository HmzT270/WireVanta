# Phase 05 — Network Monitoring Engine

[Bağlayıcı master plan](../master-plan.md) proje sınırlarını, sözleşmeleri ve ortak kalite politikasını tanımlar.

Bağımlılık: Phase 04 teslimi ve master plandaki teknik bağımlılıklar.

- **WV-P05-T01** · Windows Platform, ETW, adapter, Applications/Traffic/Connections, PID reuse, unknown/event loss/VPN/sleep.
- **WV-P05-T02** · Aggregation, bounded stream, batch, ölçüm migration’ı ve kaynak belgeleri.
- **WV-P05-T03** · Kritik ETW/TraceEvent fizibilitesi ve gerçek adaptör/IP Helper erişimi. Üretim LocalService TCP/UDP v4/v6 kabulü, adapter ≤%2, ETW ≤%10, unknown ≤%5, sıfır normal loss, burst ve performans DEFERRED → Phase 13.

## Kabul

P01 spike çıktıları ve gerçek yerel ölçüm girdi. Mimariyi etkileyen ETW engeli aktif fazda çözülür ve alternatif kullanıcıya sunulur.

İlgili teknik belgeleri güncelle. Türkçe faz raporu, ayrıntılı commit ve push sonrasında sıradaki faza geç.
