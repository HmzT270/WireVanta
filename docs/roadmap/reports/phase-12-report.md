# Phase 12 — Desktop Experience & Branding

**Durum** DELIVERED

- **WV-P12-T01** WPF pencere konumu ve boyutu yerel profilde saklanır. İkinci açılış var olan pencereyi etkinleştirir. Tepsi, isteğe bağlı başlangıç ve WireVanta hizmetine bağlı Başlat/Durdur/Yeniden Başlat eylemleri eklendi. Kurulum dışı ayrıcalıklı mod reddedildi. Gerçek UAC/SCM ve oturum açılışı kabulü DEFERRED → Phase 13.
- **WV-P12-T02** Gerçek WPF penceresinde PerMonitorV2, ikinci açılış ve pencere profili doğrulandı. Edge klavye, dar görünüm, açık/koyu tema ve masaüstü tercihi senaryosu geçti. İlk WinForms analizör uyarısından sonra DPI API denemesi istenen pencere bağlamını sağlamadı. DPI WPF başlangıç manifestine döndürüldü ve yalnız WinForms’a özgü WFO0003 bastırıldı. Son gerçek DPI testi PASS.
- **WV-P12-T03** Kullanıcı bağlantı çizgilerinden W monogramını onayladı. İki tema için SVG ve Windows uygulama/tepsi için çok çözünürlüklü ICO çıktı. Her iki ICO Windows’ta çözülebildi.
- **WV-P12-T04** İngilizce, Almanca ve Türkçe WPF kaynaklarının ve WiX locale anahtarlarının eşliği PASS. Paket derlemesi Phase 13, kurulu locale kabulü DEFERRED → Phase 14.

Kilitli restore, sıfır hata ve uyarılı Release, .NET format, 48 xUnit, TypeScript, ESLint, Prettier, Vite, 6 Vitest ve 8 Edge senaryosu geçti. Vite başlangıç paketi boyut uyarısı açık.
