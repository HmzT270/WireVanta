# Phase 05 — Network Monitoring Engine

**Durum** DELIVERED · Kapsamlı üretim ETW kabulü DEFERRED → Phase 13

- **WV-P05-T01** Adaptör sayaçları ve Windows IP Helper TCP/UDP v4/v6 tabloları için gerçek kaynaklar, LocalService modunda izole ETW oturumu, süreç zaman eşleştirmesi ve atıfsız veri için Unknown eklendi. Canlı tablo anlık örneği 200 satırla sınırlı ve dört protokol/aile tablosuna kota ayrılıyor.
- **WV-P05-T02** Monotonik adaptör hızları, sayaç sıfırlanma ve büyük örnek boşluğunda yeni başlangıç, 16.384 olaylık kuyruk, ayrı ETW/kuyruk kaybı, son anlık ölçüm yayını ve SQLite dakika agregasyonu eklendi. Migration mevcut yedekleme hattını kullanıyor. IPC, Named Pipe ve WebView2 sözleşmesi genişletildi.
- **WV-P05-T03** Standart kullanıcıda gerçek adaptör ve IP Helper okuması, gRPC ölçümü ve SQLite birikimi PASS. LocalService TCP/UDP v4/v6 ölçüm doğruluğu, adaptör ±%2, ETW ±%10, Unknown ≤%5, sıfır normal kayıp, burst, VPN/uyku ve üretim maliyeti kabulü DEFERRED → Phase 13. Bu kabul, çalışan üretim servisi ve kontrollü trafik gerektirir.

Kilitli NuGet restore, Release derlemesi ve 17 xUnit testi geçti. Bu sayıya yönetici veya VM doğrulaması dahil değil. Phase 01 LocalService fizibilitesi kullanıcı kararıyla atlandı. Üretim oturumu doğrulanana kadar uygulama verisi kabul riski açık kalır.

Ölçüm kodu `backend/src/Platform/WireVanta.Platform.Windows`, hız hesapları `backend/src/Modules/Traffic`, entegrasyon testleri `tests/backend/Integration/WireVanta.Service.Tests` altındadır.
