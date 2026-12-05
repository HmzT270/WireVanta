# Phase 16 — Design System & Complete UI Redesign

- **WV-P16-T01** · Tailwind, Radix ve mevcut Tooltip/DataTable üzerinden ortak kontrol, durum, select/combobox, dialog/drawer, tarih seçici, grafik/legend, tablo ve odak sözleşmesi. W, koyu `#181B19/#292F2B/#E6AA45`, açık `#F5F1E8/#E4DED0/#A63D19`, Windows System, Inter/IBM Plex Mono korunur. Vite ilk yük JS boyutu ve sürelerini ölç, eşik yükseltme yerine gerekirse rota bazında ayır.
- **WV-P16-T02** · `AppShell` sidebar, topbar, sağlık, odak/scroll. WPF yerel pencere/tepsi/PerMonitorV2 korunur. Geniş ≥1280 DIP, orta 960–1279 DIP, dar tek akış ve drawer. Bütün sayfalarda durum metin/simge, skeleton, boş/filtre boş, eski/hata; UI eylemleri klavye ve Narrator erişimli.
- **WV-P16-T03** · Aşağıdaki 17 yerleşim bütün rotalara uygulanır. Başlık ve filtre üstte, durum etkilenen panelde, ayrıntı genişte sağda darda drawer veya aşağıda. Phase 17 yeteneği yoksa mevcut kaynak kapsamı açıkça gösterilir.
- **WV-P16-T04** · Light/Dark/System ve EN/TR/DE, 1280×720, 1920×1080, 2560×1440, 3840×2160, %100/125/150/200 ve 640×420 DIP. Yerel Playwright/görsel baseline, izinli VM'de gerçek WebView2/Narrator/DPI; VM temsil edemezse ayrı fiziksel ekran. Phase 17'de etkilenen tüm rotalarda tekrar. Görseller ve ham kanıt Git dışında.

4 Aralık 2026 revizyonunda kontrol, yüzey, durum ve grafik sistemi yerel teslimde yenilenir. WPF bağlantı adresi görünümünün kaynağı doğrulanarak WebView2 durum çubuğu kapatılır. Canlı grafik önceliği, tek nokta, eksik ölçüm, dar eksen ve renk eşliği doğrulanır. 17 ekranın gerçek backend verisiyle nihai görsel incelemesi Phase 17 sonrasında yapılır. Kalan gerçek WebView2, yüksek DPI/çözünürlük, erişilebilirlik ve kaynak bütçesi kabulü Phase 19'a bağlıdır.

## Onaylanan ekran yerleşimleri

1. **Overview** · Adaptör ve tanılama → indirme/yükleme ve geniş canlı grafik | servis/ETW, kota ve kalite → uygulamalar, bağlantı, kural ve olaylar. Darda sağlık öne. P17 doğrulanmış özetler.
2. **Traffic** · Adaptör, zaman ve canlıya dön → çift yönlü grafik ve legend | kaynak/son örnek → aralık tablosu/Geçmiş. Boşluk ve baseline grafikte. P17 rota kapsamı.
3. **Applications** · Arama, tip, sıra → indirme/yükleme/Unknown → uygulama tablosu ve açılır PID | canlı/geçmiş/Firewall. P16 ilk 100 süreci etiketler, P17 kimlik/ikon/sorgu.
4. **Connections** · Arama, protokol/aile/dinleyici → gözlenen/eşleşen → iki uç ve PID tablosu | sahiplik. P16 mevcut kotalar, P17 doğrulanmış sahip ve sunucu kapsamı.
5. **Devices** · Pasif kapsam, adaptör ve yenile → gözlenen cihaz tablosu | ilk/son görülme. P17 ortak uygun katalog. Boş durumda pasif keşif açıklaması.
6. **Adapters** · Rota, yenile, gelişmiş → fiziksel/VPN-sanal/etkin olmayan gruplar | IP/DNS/gateway/hız. Trafik/Cihaz/Kota geçişi. P15 sınıflandırma, P17 ortak kullanım.
7. **Quality** · Yerel ağ geçidi/aralık → RTT/jitter/timeout ve grafik | örnek açıklaması → kesinti listesi/Tanılama. P17 tarihçe. Yetersiz örnek ve gerçek timeout ayrılır.
8. **Firewall** · Engelle/yenile → politika ve etkin kural → kurallar ve aramalı adaylar | hedef, etki, onay/UAC/readback. Darda aday drawer. P17 kesin hedef politikası.
9. **Security** · Tür/zaman → gözlem ve işlem zaman çizelgesi | ilk gözlem/işlem ayrıntısı. P17 kapsam ve ilk gözlem açıklaması.
10. **History** · Kaynak/seri/tarih → byte ve ölçülen dakika → grafik | açık/kısmi bucket → bucket tablosu/Analiz/Rapor. P15 semantik, P17 seri araması.
11. **Analytics** · Kaynak/seri/dönem → kıyas kapsamı ve tepe → dönem grafiği | ölçülen/eksik → sapma listesi | yöntem/reference. P17 sağlam dönem ve 60 dk açıklaması.
12. **Quotas** · Kota ayarla → kullanım/kalan/dönem → progress | form/zaman dilimi/sonraki sıfırlama. P17 ortak tek adaptör kapsamı, düşük kapsamada tahmin yok.
13. **Reports** · Kaynak/aralık/CSV-JSON/önizle/export → kapsam ve maske → önizleme | gizlilik ve native kaydetme. P17 aynı sorgu ve export.
14. **Diagnostics** · Yerel kontrol/izinli DNS → servis/IPC/ETW/kuyruk/kalıcılık → geçmiş | hata nedeni. P17 ayrışan hata kategorileri.
15. **Notifications** · Tür/okundu/yenile → görünen/okunmamış → liste | olay ve ilgili ekran. P17 kategori/SID durumu.
16. **Settings** · Görünüm/masaüstü/bildirim/erişim → tema, dil ve yoğunluk | etki → başlangıç/tepsi ve pencere. P17 durum, P18 onboarding.
17. **About** · Ürün sürümü, IPC, derleme → Yerel veri/gizlilik/lisans | tanı bilgisi. P15 sürüm, P17 kapsam; offline yerel sürüm görünür.
