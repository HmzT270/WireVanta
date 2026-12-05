# Phase 17 — User Experience & Functional Improvements

- **WV-P17-T01** · PID+oluşturulma zamanı ve doğrulanmış imaj/paket kimliği. Opak makine kimliği, SQLite'da korumalı anahtar; ham yol UI ve rapor dışında. Aynı ad farklı imaj birleşmez. Eski seriler ayrı. ETW'den bağımsız en çok iki metadata işçi, 256 bekleyen, 2.048 kayıt, 8 MiB/256 ikon. TanStack tabloya gerçek backend sayfası. 50 varsayılan/100 max, 15 sn snapshot, endpoint başına 2, toplam 8 MiB; 4.096 uygulama, 16.384 bağlantı, 2.048 aday sahip tavanı. SID/sorgu/sıraya bağlı cursor, scope/total/matched/timestamp ve tavan/OS kısmi hata bildirimi. Kararlı seçim ve sayfalama. İlk 100/50/200 sınırı ötesinde fixture.
- **WV-P17-T02** · Ortak adaptör kataloğu, pasif cihaz, 30 sn geçit ölçümü ve gerçek kapsam, Overview kaynak özetleri ve kullanıcıya ait tek adaptör kota. Farklı katmanlar toplanmaz.
- **WV-P17-T03** · Firewall ve Security. Kritik Windows/korunan, WireVanta, doğrulanamayan/kapanan nesil yeni hedef olamaz. Sahipliği doğrulanan mevcut kural korunur ve güvenli disable mümkün. Native ve servis aynı politikayı kullanır. İki kimlik/UAC, replay, GPO, yanlış PID ve bağımsız readback.
- **WV-P17-T04** · Geçmiş/Analiz/Reports/Diagnostics/Notifications/Settings/About kapsamı ve dil, 60 dakika ve 30 ölçümlü örnek açıklaması, `WV-FUT-AN01` açık. Sürüm ve veri bilgisi. CSV/JSON maske/atomik export, 1.10↔1.11/1.12 ve eski veri. Phase 16 görsel kabulü etkilenen rotalarda tekrarlanır.

4 Aralık 2026 görsel revizyon bağımlılıkları.

- T01 uygulama adı, kimlik, ikon, PID ayrıntısı ve sunucu sayfasını Uygulamalar ve Bağlantılar görünümüne bağlar. Boş, Unknown, ölçüm kapalı ve eksik veriyi ayırır. Dinleyici ve uzun IPv6 uç noktası dar ekranda okunur. 100/200 örnek satırından daha geniş arama, filtre ve sıra kabulü kanıtlanır.
- T02 Overview'da canlı trafik, bağlantı, yerel ağ geçidi, uygulama, ETW, kuyruk, kalıcılık, kota, firewall ve güvenlik olaylarını kendi ölçüm kapsamlarıyla sunar. Trafik grafiğinde canlı hız ve adaptör toplamı ayrı kalır. Pasif Cihazlar, adaptör ayrıntısı ve yerel kopyalama ile gerçek yerel kalite kapsamı geliştirilir. Harici istek eklenmez.
- T03 güvenli işlem hiyerarşisi, aday uygunluğu, onay, iptal, GPO ve doğrulanmış sonucu kapsar. Güvenlik sayfası ilk görülme olayını tehdit olarak sunmaz.
- T04 History ve Reports için aynı seri/aralık/UTC/açık bucket regresyonu oluşturur. Kota zaman dilimi işletim sistemi ve saklanan kota yapılandırmasından okunur. Analiz, tanılama, bildirim, ayarlar ve sürüm bilgisi gerçek kaynaklarıyla değerlendirilir. Bütün 17 ekran yüklü/boş/kısmi hata örnekleriyle tekrar incelenir. Yerel fixture görseli ve gerçek Windows kanıtı ayrı kaydedilir.

Yerel sorgu, migration, iki kimlik/işlem testleri ve E2E. Test VM'de LocalService, GPO-Allowed/Restricted, Firewall UAC, tray SCM/reconnect, izole VPN ve gerçek WebView2. Fiziksel ortam yalnız temsil edilemeyen cihaz için.
