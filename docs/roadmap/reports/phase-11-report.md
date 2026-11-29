# Phase 11 — Intelligent Analytics

**Durum** COMPLETED

- **WV-P11-T01** Yerel adaptör kullanımı için ölçülen dakikayı önceki 60 dakika ile karşılaştıran kayan ortalama ve standart sapma eklendi. En az 30 ölçümlü dakika olmadan sonuç üretilmez. Eksik ölçümler, test ve eğilim hesabında dışarıda kalır. Tek örnek kimliği aynı dakikanın yeniden yazılmasını engeller.
- **WV-P11-T02** Analiz ekranı gerçek kullanım, referans ortalaması, örnek sayısı, sapma puanı ve üç görüntüleme hassasiyeti gösterir. Yanlış alarm ve geri yükleme kullanıcıya özeldir. Normal eşikteki sonuçlar Security ve bildirim geçmişine yansır. `UsageAnomalies` migration'ı eklendi.
- **WV-P11-T03** Normal, yüksek ve eksik geçmiş, dönem sınırı, SQLite tekrar deduplikasyonu, kullanıcı yalıtımı ve Named Pipe açıklama/geri bildirim PASS. Worker en fazla 32 aktif adaptör ve adaptör başına 61 dakika işler. Uzun koşu ve genel CPU/bellek ölçümü DEFERRED → Phase 13.

Locked restore, Release, .NET format, 48 xUnit, TypeScript, ESLint, Prettier, Vite build, 6 Vitest ve 7 Edge senaryosu geçti. Edge geri bildirim testi kontrollü ölçüm fixture'ı kullandı.
