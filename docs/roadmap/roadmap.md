# WireVanta yol haritası

00–14 fazları 1.0.0'ı, 15–19 fazları 1.1.0'ı kapsar. Bütün fazlar kapandı, 1.1.0 ve düzeltme sürümü 1.1.1 yayımlandı. [Nihai durumlar](reports/project-closure-report.md)

Fazlar sırayla yürütülür. Faz raporu, ayrıntılı commit ve push tamamlandığında sonraki geliştirme fazı başlar. Kapsamlı Windows sistem entegrasyonu Phase 13, installer yaşam döngüsü kabulü Phase 14. Faz planları [master plana](master-plan.md) bağlıdır.

| Faz | Plan | Ek kanıt |
|---|---|---|
| 00 | [Master Planning](phases/phase-00.md) | Salt okunur plan ve kullanıcı kabulü |
| 01 | [Project Foundation & Governance](phases/phase-01.md) | Sürüm doğrulaması, gerçek LocalService spike, WiX build |
| 02 | [Backend Core & Persistence](phases/phase-02.md) | Sıfır listener, SQLite ve console health |
| 03 | [Desktop Host & Secure IPC](phases/phase-03.md) | Pipe health, ACL/privilege sözleşmesi ve paket fizibilitesi |
| 04 | [Frontend Foundation, Design System & i18n](phases/phase-04.md) | Offline WebView2, üç tema ve üç dil |
| 05 | [Network Monitoring Engine](phases/phase-05.md) | Windows ölçüm ve ETW fizibilitesi |
| 06 | [Dashboard, Traffic & Application Management](phases/phase-06.md) | Gerçek veriyle dashboard ve filtreler |
| 07 | [Network Devices & Connection Quality](phases/phase-07.md) | Yetkili keşif, quality ve kesinti |
| 08 | [Firewall & Security](phases/phase-08.md) | UAC, ownership, bağımsız readback ve rollback |
| 09 | [History, Analytics & Quotas](phases/phase-09.md) | Kota/DST ve retention |
| 10 | [Diagnostics, Reports & Notifications](phases/phase-10.md) | Gizlilik export ve native bildirim |
| 11 | [Intelligent Analytics](phases/phase-11.md) | Baseline ve açıklanabilir istatistik |
| 12 | [Desktop Experience & Branding](phases/phase-12.md) | Logo onayı, locale ve native GUI |
| 13 | [Quality, Security & Performance Hardening](phases/phase-13.md) | Windows işlevsel ve güvenlik kanıtı, idle, Dashboard ve RC. Geliştirme teslim edildi |
| 14 | [Windows Installer & Production Release](phases/phase-14.md) | MSI/Burn yaşam döngüsü ve kurulu Desktop Windows VM’de doğrulandı. Geliştirme teslim edildi. 1.0.0 yayımlanmadı, yerini 1.1.0 aldı |
| 15 | [Real-World Bug Fixes & Measurement Accuracy](phases/phase-15.md) | ETW, kuyruk, adaptör, geçmiş, sürüm |
| 16 | [Design System & Complete UI Redesign](phases/phase-16.md) | 17 ekran ve gerçek WebView2 |
| 17 | [User Experience & Functional Improvements](phases/phase-17.md) | Kimlik, sorgu ve güvenli işlevler |
| 18 | [Installer, Branding & Installation Experience](phases/phase-18.md) | Reader onboarding, gerçek 1.0.0 upgrade ve rollback |
| 19 | [Final Regression, Quality Assurance & v1.1.0](phases/phase-19.md) | [v1.1.0](https://github.com/HmzT270/WireVanta/releases/tag/v1.1.0) ve [v1.1.1](https://github.com/HmzT270/WireVanta/releases/tag/v1.1.1) yayımlandı. [Phase 19 raporu](reports/phase-19-report.md) |
