# Phase 07 — Network Devices & Connection Quality

**Durum** DELIVERED · Kapsamlı Windows sistem entegrasyonu DEFERRED → Phase 13

- **WV-P07-T01** Ağ Bağdaştırıcıları ekranı Windows adres, ağ geçidi ve DNS yapılandırmasını gösterir. Cihazlar ekranı kullanıcı aktif Ethernet veya Wi‑Fi bağdaştırıcısını seçip yenilediğinde Windows ARP/NDP önbelleğini okur. İlk ve son görülme SQLite'ta tutulur. Etiketler kullanıcı profilinde kalır. IP/MAC ham değerleri geçmiş tablosuna yazılmaz. Windows komşu tablosu hostname sağlamadığı için bu alanda tahmin gösterilmez.
- **WV-P07-T02** Yerel ağ geçidi 30 saniyede bir, iki saniye timeout ile ölçülür. Son 20 denemeden RTT, ardışık RTT farkı ve zaman aşımı oranı hesaplanır. Kesinti üç timeout ile açılır, iki başarı ile kapanır. Uyku/rota değişiminde ölçüm başlangıcı yenilenir. Kalite, kesinti ve cihaz gözlemleri için yeni EF migration eklendi.
- **WV-P07-T03** Gerçek Windows adaptör/komşu tabloları, Named Pipe yetkisiz arayüz reddi, SQLite kayıtları ve kesinti eşikleri doğrulandı. Standart kullanıcı konsolunda ağ geçidi bir ICMP yanıtı verdi ve SQLite'a bir ölçüm yazıldı. WebView2 üretim paketi gerçek adaptör hızı aldı. Backend TCP dinleyicisi açmadı. Kapsamlı VPN ve uyku/uyanma testleri DEFERRED → Phase 13.

Kilitli restore, Release ve WPF derlemesi, .NET format kontrolü, 24 xUnit, TypeScript, ESLint, Prettier, 5 Vitest ve 3 Edge Playwright testi geçti. Cihaz etiketleme ve seçili adaptör davranışı Edge'de kontrollü fixture ile doğrulandı. Vite başlangıç paketi boyut uyarısı açık.

Yeni kaynaklar `NetworkDetails.cs`, `NetworkWorker.cs`, `NetworkEndpoint.cs`, `GatewayQuality.cs` ve `frontend/src/features/network` altında. Otomatik faz commit/push ve geçiş yetkisi, Phase 13 sistem ve Phase 14 installer kabul ayrımı ana plan ve ilgili fazlara işlendi.
