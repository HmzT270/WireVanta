# Phase 02 — Backend Core & Persistence

29 Kasım 2026. Generic Host, SQLite ve yaşam döngüsü uygulandı. Windows Service kaydı yerel makinede uygulanmadı.

- **WV-P02-T01** · `Sdk.Web` projesi Generic Host olarak başlar. Shell ve SCM yaşam döngüleri ayrıdır. Konsolda `--data-dir <dizin>` ve `--check` desteklenir. Varsayılan veri kökü geliştirmede LocalAppData, SCM’de ProgramData. `WIREVANTA_READY` SQLite hazır olunca yazılır. Kestrel bu fazda kaydedilmez. Serilog logları boyut ve dosya sayısıyla sınırlı.
- **WV-P02-T02** · EF Core migration, `MachineSettings`, `UserSettings`, `MaintenanceState` tablosu ve tek yazıcı kilidi. SQLite WAL ve 5 saniyelik lock timeout. Revision çakışması eski yazmayı reddeder. İlk şema geçişinden önce eski DB, SQLite online backup API ile kopyalanır. Sağlamlık denetimi ve üç yedek sınırı uygulanır.
- **WV-P02-T03** · Locked restore, Release build 0 hata/uyarı, format kontrolü ve 12 xUnit test geçti. Eskiden kalma veri, bozuk DB, yedekten okuma, eşzamanlı yazıcı sınırı ve graceful stop sınandı. Canlı konsol sürecinde TCP socket gözlenmedi. Process-scope `ASPNETCORE_URLS` exit 2 ile reddedildi.

**NOT RUN:** SCM altında kurulu hizmetin gerçek yaşam döngüsü. Bu doğrulama izole kurulum kapsamına taşındı. Üretim IPC ve WebView2 Phase 03’e ait.
