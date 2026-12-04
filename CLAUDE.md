# WireVanta Claude Code yönergeleri

@AGENTS.md

Oturum başında `docs/roadmap/progress.md` ve onaylı `docs/roadmap/v1.1.0-plan.md` üzerinden aktif fazı doğrula. Faz raporu sonrası ayrıntılı Türkçe commit oluştur, `origin/main` dalına push et, GitHub CI ve CodeQL sonucunu doğrula ve sıradaki faza geç. Attribution ekleme. Dış yayın ve tag ayrı yetki ister.

Yerelde `scripts/setup/restore-dependencies.ps1 -Locked`, `scripts/build/build-backend.ps1`, `scripts/test/run-backend-tests.ps1` ve frontend paketindeki kalite komutlarını kullan. Win32/LocalService ve installer mutasyonlarını yalnız onaylı VM'lerde çalıştır. v1.0.0 kanıtını koru. Phase 19 kabulünü ve yerel teslimi aynı mühürlü aday baytlarına bağla.
