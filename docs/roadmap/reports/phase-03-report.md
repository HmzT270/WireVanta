# Phase 03 — Desktop Host & Secure IPC

29 Kasım 2026. WPF, WebView2 ve Named Pipes üzerinden gRPC ürün katmanlarına bağlandı.

- **WV-P03-T01** · `wirevanta.health.v1` protobuf sözleşmesi, tek HTTP/2 named-pipe endpoint, hazır-olma unary ve stream. Windows Service modu LocalService ve WireVanta Readers ister. Üretim factory uzak pipe istemcisini reddeder. İstemci pipe sunucu PID’sini SCM PID ile karşılaştırır. Health çağrısı Windows token yoksa reddedilir.
- **WV-P03-T02** · WPF single-instance kapsamı kullanıcı ve pipe. WebView2 yalnız paketli HTTPS sanal kaynağına gider. Host object, DevTools, açılır pencere, izin ve harici istek kapalı. JSON Schema tabanlı typed bridge, 256 KiB sınırı, correlate ve cancel, bounded pending çağrılar ve servis reconnect.
- **WV-P03-T03** · Locked restore, Release build ve 14 xUnit test geçti. Gerçek WPF açılışı, yerel HTML ve gRPC ready yanıtı doğrulandı. Canlı backend PID’sinde TCP soketi gözlenmedi. Gerçek kurulu LocalService ve iki Windows hesabıyla ACL doğrulaması NOT RUN.
- **WV-P03-T04** · Ayrı SID, aynı oturum, admin token, immutable hedef ve revision, iki kısa ömürlü tek kullanımlık token ve replay/expiry/cancel fixture’ları geçti. Gerçek UAC ve firewall mutation bu fazda yok.
- **WV-P03-T05** · Temiz VM’de LocalService/MSI/Burn offline kurulum, rollback, imza ve locale doğrulaması NOT RUN. Phase 01 build fixture’ı gerçek kurulum kanıtı olarak kullanılmadı. Bu kontroller paketleme işinde açık kalır.

JSON ve gRPC yüzeyi [IPC sözleşmesinde](../../communication/protocol-v1.md) kayıtlı. Ana sistemde servis kaydı veya yükseltme yapılmadı.
