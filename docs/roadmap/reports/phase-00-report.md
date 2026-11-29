# Phase 00 — Master Planning

**Durum: ACCEPTED.** Kullanıcı revize planı açıkça kabul etti ve Phase 01 kapsamını yetkilendirdi.

- **Kapsam ve görevler:** WV-P00-T01 ortam, şartname ve referans; T02 mimari, güvenlik, veritabanı, tasarım, i18n ve test; T03 kapsam, faz sırası, fizibilite ve risk.
- **Çıktılar:** [Onaylı master plan](../master-plan.md), [roadmap](../roadmap.md), [progress](../progress.md) ve 15 faz planı. Bunlar yetki alındıktan sonra WV-P01-T01 kapsamında repoya kaydedildi. Phase 00 sırasında uygulama kaynakları veya projeler oluşturulmadı.
- **Ortam:** Windows 11 Pro x64 26H2 build 26300.9974. .NET SDK 10.0.402, Node 24.19.0, npm 11.17.0, WebView2 158.0.4370.45, Windows SDK 10.0.26100.0. VS 2022 17.14.27, Git 2.52.0.windows.1, GitHub CLI 2.101.0. WiX global yok. İlk repo durumu yalnız boş .qodo klasörleri ve Git deposu yoktu.
- **Kararlar:** LocalService, seçili yerel Reader grubu, işlem başına UAC ve iki SID, sıfır varsayılan backend TCP listener, SQLite, Vite statik bundle, üç dil/tema. Erken izole fizibilite, P05 üretim kanıtı ve erken dağıtım kapıları.
- **Gerçek kontroller:** PASS salt okunur klasör/SDK/tool envanteri, NuGet/npm ve SDK sürüm metadatası, Microsoft/FireGiant teknik belge ve LTZ AGENTS/CLAUDE incelemesi. Git rev-parse ilk klasörde depo bulunmadığını bildirdi.
- **NOT RUN:** Restore, build, test, ETW, Win32/SCM, WPF/pipe, firewall ve installer. Performans ölçümü yapılmadı. Restofy erişimi doğrulanamadı. CodeQL repo yetkisi ve imza kimliği doğrulanmadı.
- **Kabul ve sonraki faz:** Plan ve riskler kullanıcı tarafından kabul edildi. Phase 01 açıkça onaylandı. Ayrıcalıklı işlem ve sistem değişiklikleri ayrı onaya bağlı. Phase 00 için commit önerisi yok, çalışma ağacı değişmemişti.
