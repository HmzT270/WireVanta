# Phase 13 — Quality, Security & Performance Hardening

[Bağlayıcı master plan](../master-plan.md) proje sınırlarını, sözleşmeleri ve ortak kalite politikasını tanımlar.

Bağımlılık: Phase 12 teslimi ve master plandaki teknik bağımlılıklar.

- **WV-P13-T01** · Tam test, threat model ve dependency/secret/CodeQL. Onaylı Windows 11 x64 VM’de SCM/LocalService, iki hesaplı IPC ACL, farklı yöneticiyle UAC, replay/iptal, GPO, WireVanta firewall ownership/readback ve sistem entegrasyonu kabulü.
- **WV-P13-T02** · Gerçek LocalService TCP/UDP IPv4/IPv6 atfı ve byte eşikleri, burst ve kayıp, uzun grafik/bellek, CPU/DB, VPN, sleep/resume, yeniden bağlantı, düzeltme ve yeniden test.
- **WV-P13-T03** · RC kanıtı ve Phase 14'e geçiş kaydı.
- **WV-P13-T04** · RC MSI/Burn derlemesi, offline payload version/hash/signature, locale ve unsigned/signing prova. Installer yaşam döngüsü VM kabulü DEFERRED → Phase 14.

## Kabul

Kritik fail/blocker çözülür ve Windows sistem entegrasyonu kayda alınır. RC dosyaları nihai release yerine geçmez.

İlgili teknik belgeleri güncelle. Türkçe faz raporu, ayrıntılı commit ve push sonrasında sıradaki faza geç.
