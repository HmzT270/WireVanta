# Phase 05 — Network Monitoring Engine

[Bağlayıcı master plan](../master-plan.md) proje sınırlarını, sözleşmeleri ve ortak kalite politikasını tanımlar.

Bağımlılık: Phase 04 teslimi ve master plandaki teknik bağımlılıklar.

- **WV-P05-T01** · Windows Platform, ETW, adapter, Applications/Traffic/Connections, PID reuse, unknown/event loss/VPN/sleep.
- **WV-P05-T02** · Aggregation, bounded stream, batch, ölçüm migration’ı ve kaynak belgeleri.
- **WV-P05-T03** · LocalService altında TCP/UDP v4/v6 doğruluğu. Adapter ≤%2, ETW ≤%10, unknown ≤%5, normal loss sıfır; burst ve performans.

## Kabul

P01 spike girdi. Başarısız ETW’de P06 durur, alternatif onaya sunulur.

İlgili architecture, contract, migration, UI ve test belgelerini aynı görevde güncelle. Türkçe faz raporu ve ayrıntılı commiti push ettikten sonra sıradaki faza geç.
