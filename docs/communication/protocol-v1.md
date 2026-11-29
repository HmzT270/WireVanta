# Yerel IPC v1

- Backend tek HTTP/2 Named Pipe dinler. Geliştirme pipe’ı veri kökünden türetilir ve aynı Windows kullanıcısına açıktır. Üretim `WireVanta.Service.v1`, Windows SCM sunucu kimliği, LocalService, yerel grup ACL’si ve yerel bağlantı zorunluluğu kullanır.
- Protobuf `wirevanta.health.v1` ana sürüm 1. Health Get ve Watch çağrıları hazır olma durumu ve capability listesi verir. İstemci ana sürüm değiştiğinde yanıtı reddeder.
- WebView2 `https://app.wirevanta.local` kökeninde paketli kaynak kullanır. `contracts/bridge/bridge-request.schema.json` v1 istek ve iptali tanımlar. Yanıt `version/type/requestId/operation/timestampUtcMs/status/payload/error` alanlarını taşır. `health.get` yalnız yerel sağlık bilgisi okur.
- Telemetry Get ve Watch son Windows ölçümünü taşır. Watch geride kalırsa sonraki güncel snapshot'ı okur. WebView2 `telemetry.get` için tek snapshot alır. Timestamp ve 64-bit sayaçlar JSON'da ondalık metindir. İlk hız örneği veya sayaç kesintisinde hız alanı atlanır. UDP uzak uç alanları boş kalır.
- Adaptör ve süreç sayaçlarının ölçüm noktaları farklıdır. ETW ve kuyruk kaybı ayrı sayaçlarla iletilir. Durum alanları `starting`, `ready`, `disabled`, `unavailable` ve süreç atfı için `degraded` değerlerini kullanır. Bağlantılar Windows IP Helper tablosundan okunur.
