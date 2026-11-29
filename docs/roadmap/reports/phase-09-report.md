# Phase 09 — History, Analytics & Quotas

**Durum** COMPLETED

- **WV-P09-T01** Geçmiş, adaptör veya uygulama serisini yarı açık UTC aralığında sorgular. Analiz yönlere göre toplam, en yüksek ölçüm aralığı, indirme payı ve önceki döneme göre değişim gösterir. SQLite dakika kayıtlarını ayarlanabilir ayrıntı süresinden sonra aynı işlem içinde 15 dakikaya özetler. Özetler 400 gün saklanır. Sıfır trafik ve eksik örnek ayrıdır.
- **WV-P09-T02** Kota, Windows kullanıcısına ve tek seçilen bağdaştırıcıya bağlıdır. Günlük, pazartesi başlayan haftalık, aylık fatura günü ve özel UTC aralığı desteklenir. Etkin dönemin saat dilimi ve UTC sınırları saklanır. %75, %90 ve %100 eşikleri birer kez yazılır. Dönem tahmini en az on dakika ve %80 ölçüm kapsamı olduğunda gösterilir. Dashboard yerel kotayı gösterir.
- **WV-P09-T03** Gerçek SQLite senaryolarında DST gün uzunluğu, kısa ay, yinelenen rollup, eksik ve sıfır örnek ayrımı, kota revision, sabit dönem, eşik tekrarları ve indeks kullanımı sınandı. Yerel Named Pipe, kullanım sorgusunu ve aynı kullanıcının kota kaydını sınar.

Kullanım ve kota EF migration'ı `UsageHistoryAndQuotas`. Kod `Modules/History`, `UsageStore.cs`, `UsageEndpoint.cs`, `UsageMaintenance.cs` ve `frontend/src/features/history` altında.

TypeScript, ESLint, Prettier, Vite build, 6 Vitest ve 5 Edge testi PASS. İlk iki Vitest koşusunda fork worker'ları başlamadan süre doldu. Tek worker ile yeniden çalıştırılan koşu geçti. Edge'deki kota ve geçmiş senaryosu kontrollü veri kullandı. Vite başlangıç boyutu uyarısı açık.

Kilitli NuGet restore, Release derlemesi ve 40 xUnit PASS. Kota kullanımı adaptör bayt sayacına dayanır. Kapsamlı SQLite boyut ve yazma yükü ölçümü Phase 13'te yapılır.
