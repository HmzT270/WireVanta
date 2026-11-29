# Phase 04 — Frontend Foundation, Design System & i18n

29 Kasım 2026. Üretim React/Vite arayüzü Windows masaüstüne yerel asset olarak bağlandı.

- **WV-P04-T01** · Strict TypeScript, React Router, TanStack Query, Zustand, Tailwind ve Radix. AppShell, Overview, Settings ve About sayfaları. Masaüstü sidebar, kompakt kırılım, klavye gezinmesi, görünür fokus ve durum/izin/sürüm geri bildirimi.
- **WV-P04-T02** · Onaylı koyu ve açık palet ile sistem temasını izleme. Yerel Inter/IBM Plex Mono, İngilizce/Almanca/Türkçe mesajlar ve profil bazlı kalıcı tercihler. Typed WebView2 bridge gerçek servis sağlığını gösterir. Servis yoksa bağlantı bekleme durumu görünür.
- **WV-P04-T03** · Locked npm ci, lint, typecheck, Prettier, 3 Vitest ve Edge Playwright geçti. 1366×768 koyu ve 640×420 açık görünüm incelendi. Tarayıcı testi dil/tema değişimi, yeniden açılışta koruma, üç dil ve sistem temasını kapsadı. Windows WPF, üretim Vite asset’i ve Named Pipe üzerinden gerçek hazır yanıtı ile uçtan uca sınandı.

Frontend yalnız paketli statik asset kullanır. Paketlemeden önce `frontend` dizininde `npm ci` çalıştır, sonra repo kökünde `scripts/build/build-desktop.ps1` ile masaüstünü derle.
