# Phase 10 — Diagnostics, Reports & Notifications

**Durum** DELIVERED

- **WV-P10-T01** Yerel rota ve ağ geçidi kontrolü ile seçime bağlı, süre sınırlı DNS sorgusu eklendi. Tanılama sonucu kullanıcı SID'sine bağlı 30 günlük geçmişe yazılıyor. Hostname veya ağ adresi geçmişe yazılmıyor. Standart kullanıcıyla gerçek Named Pipe yerel tanılama ve izinsiz DNS isteği reddi PASS. Harici DNS uçtan uca NOT RUN.
- **WV-P10-T02** Kullanım önizlemesi, CSV/JSON, varsayılan ad maskelemesi, CSV formül kaçışı ve 64 KiB parça sınırı eklendi. Native Save dialog kullanıcıdan hedefi alır. Gerçek SQLite verisi Named Pipe üzerinden JSON olarak aktarıldı. İptal ve disk hatasında önceki dosya korundu. Windows Save dialog uçtan uca kabulü DEFERRED → Phase 13.
- **WV-P10-T03** Kota, ağ geçidi kesintisi ve firewall olayları için yerel bildirim geçmişi ve kullanıcıya özel okundu kaydı eklendi. Windows bildirimleri varsayılan kapalı, tercih mevcut kullanıcı profilinde kalıyor. Edge'de varsayılan tercih ve okundu durumu doğrulandı. Windows bildirim görünümü DEFERRED → Phase 13.

`DiagnosticsAndNotifications` EF migration'ı, `OperationsEndpoint`, `NetworkDiagnostics`, `DesktopExport`, `NotificationTray` ve `frontend/src/features/operations` güncellendi.

Kilitli NuGet restore, Release derlemesi, 44 xUnit, TypeScript, ESLint, Prettier, Vite build, 6 Vitest ve 6 Edge Playwright senaryosu PASS. Vite başlangıç paketi boyut uyarısı açık.
