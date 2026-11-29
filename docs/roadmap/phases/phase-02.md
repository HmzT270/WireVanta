# Phase 02 — Backend Core & Persistence

[Bağlayıcı master plan](../master-plan.md) proje sınırlarını, sözleşmeleri ve ortak kalite politikasını tanımlar.

Bağımlılık: Phase 01 teslimi ve master plandaki teknik bağımlılıklar.

- **WV-P02-T01** · Service, Abstractions ve Persistence. Sdk.Web Generic Host, console/SCM ve yerel readiness. Web server/listener dev ve prod yok.
- **WV-P02-T02** · İlk SQLite migration, WAL, yazı, backup, maintenance ve retention. Gerçek engine/migration ve hata testleri.
- **WV-P02-T03** · Startup, hatalı URL ve shutdown sırasında sıfır socket. Architecture ve bağımsız console testleri.

## Kabul

Konsol servisi kayıt olmadan çalışır. Kalıcılık ve graceful shutdown doğrulanır. Kapsamlı SCM/LocalService VM kabulü DEFERRED → Phase 13.

İlgili teknik belgeleri güncelle. Türkçe faz raporu, ayrıntılı commit ve push sonrasında sıradaki faza geç.
