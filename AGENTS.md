# WireVanta çalışma kuralları

Her oturumda bu dosyayı, revize master planı, progress kaydını, aktif faz planını, önceki faz raporunu, mimari görünümü, klasör yapısını, kod standartlarını, güvenlik modelini ve ilgili modül belgelerini sırayla oku. Claude Code kullanıyorsan önce CLAUDE.md dosyasını da yükle. Frontend için tasarım ve i18n, backend için DB/IPC, gerektiğinde migration veya installer belgelerini oku. Eksik ya da çelişkili bilgiyi açıkça kaydet.

- Bağlayıcı şartname docs/roadmap/master-plan.md. Aktif fazı tamamla, raporla, ayrıntılı commit ve push et. Sıradaki geliştirme fazına ek onay beklemeden başla.
- Her faz için kapsam, teknik kararlar ve gerçek test sonuçlarıyla ayrıntılı Türkçe commit yaz. Co-Authored-By, Generated with, AI attribution ve ajan imzası ekleme. Tag, dış yayın, force-push ve geçmişi değiştirme ayrı yetki gerektirir.
- Faz dosyalarının staging işlemi, HmzT270/WireVanta origin bağlantısı ve main dalına push yetkilidir. Kullanıcı dosyalarını koru. İlgisiz Git değişiklikleri ayrı yetki gerektirir.
- Yönetici yetkisi, Windows Service kaydı, global kurulum ve sistem ayarı ayrı açık izin gerektirir. WiX EULA kabulü kullanıcıya ait. Phase 01 için kabul edilmiş kapsam proje bazlı WiX 7.0.1 restore/build.
- Üretim backend TCP listener açmaz. Desktop, SQLite'a doğrudan bağlanmaz. API, role/capability ve kaynak bilgisi taşır. Harici ölçüm varsayılan kapalı. Payload, credential ve hassas bağlantı bilgisi loglanmaz.
- Native ayrıcalıklı iş yalnız allowlist ve iki Windows kimliği, immutable parametre, one-time token ve bağımsız doğrulama ile. Rastgele shell veya executable bridge yok.
- Yeni migration ayrı dosya. IPC, bridge, risk ve modül belgelerini aynı değişiklikte güncelle. Kod/sembol/dosya adları İngilizce, dokümantasyon ve faz raporları Türkçe.
- Her fazda ilgili unit ve integration testleri, build, lint, typecheck ve kalite kontrollerini çalıştır. Mimariyi etkileyen fizibiliteyi ve kritik güvenlik engellerini aktif fazda ele al.
- PASS, FAIL, BLOCKED, SKIPPED, NOT RUN ve DEFERRED durumlarını gerçek kanıta göre kullan. Windows VM sistem entegrasyonu Phase 13, installer yaşam döngüsü Phase 14. Her DEFERRED kaydına hedef fazı yaz.
