# Phase 06 — Dashboard, Traffic & Application Management

**Durum** DELIVERED

- **WV-P06-T01** Overview ve Traffic ekranlarına gerçek adaptör hızları, seçilebilir adaptör ve Traffic ekranına alınan/gönderilen toplamları eklendi. Applications ad/PID ve byte değerlerini, Connections protokol/adres ailesi/endpoint filtresini ve Windows TCP durumunu gösterir. TanStack Table, klavye erişimli yatay taşma ve iki ECharts hız serisi kullanılır.
- **WV-P06-T02** React Query, görünüm açıkken saniyede bir iptal edilebilir snapshot alır. Zustand seçili adaptör için 900 örnek saklar. Servis hatası ve eski örnek, kaynak durumu, kapalı ölçüm ve kayıp olaylar gösterilir. Arayüz English, Deutsch ve Türkçe kullanır.
- **WV-P06-T03** WPF üretim arayüzü gerçek Windows adaptör hızını gRPC Named Pipe üzerinden aldı. Konsol backend TCP dinleyici açmadı. IPv4/TCP ve IPv6/UDP filtreleri tarayıcıda kontrollü fixture ile, seri sınırı birim testiyle doğrulandı. LocalService altında canlı ETW uygulama verisi ve uzun süreli bellek kabulü DEFERRED → Phase 13.

ECharts 6.1.0 ve TanStack React Table 8.21.3 kilitlendi. Başlangıç JS paketi yaklaşık 562 kB ve Vite boyut uyarısı açık. Grafik kodu ayrı yüklenir.
