# Phase 01 — Project Foundation & Governance

[Bağlayıcı master plan](../master-plan.md) proje sınırlarını, sözleşmeleri ve ortak kalite politikasını tanımlar.

Bağımlılık: Phase 00 teslimi ve master plandaki teknik bağımlılıklar.

- **WV-P01-T01** · Önce master plan, roadmap, progress, 15 faz planı ve Phase 00 raporunu kaydet. AGENTS/CLAUDE, kök belgeler ve ADR’leri hazırla.
- **WV-P01-T02** · Tek solution, SharedKernel, minimal xUnit, Git ve merkezi build/paket politikaları, CI ve Unicode uyumlu scriptler.
- **WV-P01-T03** · Altı aracın mevcut/hedef sürümü ve proje bazlı edinme koşulu. Gerçek NuGet/npm restore, .NET/WPF compile, protobuf, SQLite, typecheck, Vite, test ve araç smoke. WiX lisanslı kısmı T05.
- **WV-P01-T04** · İzole ETW ve Named Pipes spike. İki süreç, üç tekrar, TCP/UDP, lifecycle/PID, aynı katman referansı, ≤%10 byte farkı, normal ETW loss sıfır ve session temizliği. Standart kullanıcı ve ayrı onaylı gerçek LocalService VM. Pipe health, TCP yok.
- **WV-P01-T05** · WiX 7.0.1 OSMF kabulü, resmi offline WebView2, SCM, rollback, MSI localization ve Authenticode teknik ön kontrolü. Küçük gerçek MSI/Burn build. VM kurulum P03.

## Kabul

Gerçek target restore/build/test ve T05 doğrulandı. T04 LocalService VM çalıştırması kullanıcı kararıyla SKIPPED.

İlgili architecture, contract, migration, UI ve test belgelerini aynı görevde güncelle. Türkçe faz raporu ve ayrıntılı commiti push ettikten sonra sıradaki faza geç.
