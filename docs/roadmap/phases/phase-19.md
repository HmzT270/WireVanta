# Phase 19 — Final Regression, Quality Assurance & v1.1.0

- **WV-P19-T01** · Yerel/CI kilitli build, kapsam, toplam kalite ve tam C#/JS CodeQL. VM'de ETW, ACL, UAC, LocalService, GPO, VPN, migration, 17 ekran ve gerçek WebView2; değişmiş kanıt tekrar koşulur.
- **WV-P19-T02** · Fiziksel Windows 11 x64 4+ çekirdek/16 GB/SSD, yeni Phase 15 doğruluğu, resmi 10 dk idle, 30 dk normal, 24 saat soak. Kaynak eşikleri değişmez. 1.000 satır eşleşme→görüntü p95 ≤200 ms, 1 Hz güncelleme p95 ≤100 ms.
- **WV-P19-T03** · Tarihsel 30 dk FAIL, 24 saat NOT RUN, uyku/devam BLOCKED, runtime eksik offline BLOCKED, SmartScreen NOT RUN. Gerçek fiziksel uyku ve toparlanma. Runtime yok ayrı yetkili temiz imaj, SmartScreen gerçek dosya kökeni ve güvenlik politikası. Mevcut VirtualBox'ta uzun süre veya pause/saved-state yok. Sonuç olmadan üretim BLOCKED.
- **WV-P19-T04** · Temiz commit → imza varsa imza → mühürlü aday → gerçek kurulum/performance kabulleri → hash değişmeden `artifacts/releases/1.1.0`. SHA, boyut, commit, kilitler, IPC ve imza. Burn içi MSI ve kurulu binary hash'i doğrulanır. Fixture türevi Git/paket dışında. Bayt değişirse yeni aday ve etkilenen kabul açık. v1.0.0 korunur.

Çıktılar `WireVanta-Setup-1.1.0-win-x64.exe`, `WireVanta-1.1.0-win-x64.msi`, `WireVanta.Desktop.exe`, `WireVanta.Service.exe`, `SHA256SUMS.txt`, `release-notes.md`, `THIRD-PARTY-NOTICES.md` ve `sbom/wirevanta.cdx.json`. Nihai rapor aday hash'leri, güvenli kurulum/kaldırma, görevler, geçmiş/yeni kabul ve GitHub kanıtını kapsar. Dış yayın yok.
