# WireVanta 1.1.0 adayı

## Ölçüm ve doğruluk

- ETW tüketimi, snapshot yayını ve SQLite yazımı ayrı çalışır. Trafik ve süreç yaşam döngüsü için sınırlı FIFO, ayrı kabul sınırları ve ayrı ETW, kuyruk ve kalıcılık sayaçları kullanılır. Yakalama yeniden açıldığında adaptör hızının ilk örneği yeniden alınır.
- Süreç atfı PID ile Windows oluşturulma zamanını birlikte kullanır. Gecikmiş TCP atfı yalnız doğrulanabilir süreç nesli ve bağlantı kanıtıyla yapılır. Belirsiz trafik Unknown kalır. PID tekrar kullanımında farklı nesiller ayrı kalır.
- Hizmet açılışında ve kimlik kaybettiren ETW veya kuyruk kaybından sonra Windows'tan çalışan süreçlerin listesini (rundown) ister. Hizmetten önce başlamış kullanıcı uygulamalarının trafiği artık Unknown yerine kendi uygulamasına atfedilir.
- Kapanan bir sürecin TCP soketine kapanıştan hemen sonra gelen veri, aynı bağlantının o süreç ömründe açıldığı ve henüz kopmadığı kanıtlanırsa o sürece yazılır. Kanıt yoksa veri Unknown kalır.
- Desktop, WebView2 JavaScript motorunu bellek boyutunu öne alan ayarla çalıştırır. Uzun süre açık kalan pencere büyük bellekli bilgisayarlarda da Desktop bellek bütçesinde kalır.
- Canlı hız grafiğinin zaman ekseni en yeni örneğe göre göreli etiketler gösterir ("şimdi", "15 sn. önce", "1 dk. önce"). İpucu mutlak saati göstermeye devam eder. Her saniye yeni saat etiketi üretmek Desktop belleğini saatler içinde büyütüyordu. Grafik açık kaldığında bellek artık sabit kalır.
- Ağ olaylarını Windows'tan yalnız kullandığı olay kimlikleriyle ister. Yüksek hızlı indirmede kullanılmayan kayıtlar artık hizmet belleğinde ETW tamponu biriktirmez.
- Birden fazla IPv4/IPv6 varsayılan rota kaydı gösterilir. Kaynak seçimi gerektiğinde kullanıcı adaptörü belirler, seçimi geçici kesintide korunur. Windows'un belirli bir hedef için seçtiği rota ayrı bilgidir.

## Masaüstü ve veriler

- 17 ekran için ortak gezinme, grafik, form, tablo ve kaynak durumları yenilendi. Türkçe, İngilizce ve Almanca ile Açık, Koyu ve Sistem temaları korunur. Grafik renkleri, çizgi biçimleri, eksen yoğunluğu ve tek örnek davranışı tutarlıdır. WebView2 bağlantı durum çubuğu yerel uygulama görünümünde gizlenir.
- IPC 1.12 ile Uygulamalar ve Bağlantılar sunucuda filtrelenir, sıralanır ve sayfalanır. Arama, eski ilk 100/200 satır sınırının ötesindeki gözlemleri kapsar. Gözlem zamanı, eşleşen kayıt ve kırpılma durumu görünür. Eski IPC istemcileri mevcut alanları okuyabilir.
- Kimliği doğrulanan uygulama grupları, süreç ayrıntıları ve varsa yerel ikon gösterir. İmaj yolu dışarı verilmez. Bağlantı sahipliği Windows üzerinden doğrulandığında isim gösterilir. Geçmiş eski uygulama adı kayıtlarını korur ve yeni doğrulanmış imaj serilerini ayrı gösterir.
- Genel bakış adaptör hızı, bağlantı, ağ geçidi, uygulama, kota, ölçüm sağlığı ve açılır güvenlik özeti gösterir. Geçmiş ile Raporlar aynı kayıtlı UTC aralığını kullanır. Kota, kayıtlı zaman dilimine bağlıdır. Analiz mevcut 60 dakikalık yöntemini açıklar. 28 günlük sapma `WV-FUT-AN01` olarak açık.
- Analiz tablosu referans ortalamasını ve eylemleri dar pencerede klavyeyle kaydırılabilir alanda tutar. Trafik görünümü gerçek örnek aralığını, kota görünümü kalan kullanımı ve UTC dönem sınırlarını gösterir. Cihaz etiketlerinde kaydetme ve iptal ayrıdır.
- Genel bakış hizmet bağlantısı ile ölçüm durumunu ayrı gösterir. Aynı görünen uygulama adları örnekte PID ile ayırt edilir. Sayısal tablo başlıkları değerleriyle hizalanır. Geçmiş ölçüm olmayan aralıkları boş bırakır ve ölçülmüş sıfırı korur. Rapor sonucu kaydın başlatıldığı seçime bağlıdır. Firewall, bağdaştırıcı, tanılama ve bildirim durumlarının metinleri eylemlerden ayrılır.

## Kurulum ve erişim

- MSI ve çevrimdışı WebView2 içeren Burn, Windows 11 x64 içindir. MSI, kullanılabilir WebView2 Runtime bulunan sistemler için ayrı paket olarak sunulur. W işareti kurulum arayüzünde görünür. Kurulum dili, mevcut kullanıcı tercihinin ardından yeni profil için başlangıç dilidir.
- Standart kullanıcı kendi Windows hesabı için yerel ölçüm erişimi isteyebilir. Ayrı yönetici UAC ve native onay verir. Üyelik bağımsız olarak doğrulanır. Yeni üyelik için kullanıcı Windows oturumunu yeniler.
- Yerel bağlantı görünümü doğrulanmış hizmet durumunu gösterir. Yeni Readers üyeliğinde hizmeti başlatma talimatı yerine Windows oturum yenileme adımı görünür.
- Normal kaldırma veri dizinini korur. Açık `WVPURGE=1` seçeneği sahipliği doğrulanan WireVanta verilerini kaldırır. Paylaşılan WebView2 Runtime korunur.

## Aday kabul durumu

Mühürlü aday `1cc46b42ffa859a077b2543f3691353ec9faf163`. v1.0.0 tarihsel kanıtları ayrı korunur.

- **PASS:** veri korumalı kurulum ve yükseltme, resmî Idle 600 sn ve Normal 1.800 sn, 3.600 sn soak (proje sahibinin 19 Aralık 2026 kararıyla v1.1.0 soak kapısı), iki 900 sn yüksek yükte kayıp ve atıf 0, gerçek S3 uyku/devam, iki turlu gerçek WireGuard VPN, güvenlik duvarı GPO kısıtlaması, Readers dışı kullanıcı reddi, LocalService ve sıfır TCP dinleyici, ağsız Burn kurulumu, %200 DPI ve 17 sayfada UI Automation adlandırması.
- **FAIL (ortam):** Hyper-V eşli matriste 4 UDP sıra hücresi. Bağımsız fiziksel eşle ölçülmedi.
- **BLOCKED:** WebView2 Runtime bulunmayan Windows'ta çevrimdışı kurulum. Yüksek yükte TCP kararları host geneli yeniden iletim sayacı nedeniyle ortam BLOCKED, ürün metrikleri geçti.
- **NOT RUN:** gerçek indirme kökeninden SmartScreen gözlemi.
- **Onaylı kapsam istisnası:** Paketler Authenticode imzasız dağıtılır. İmza testi PASS sayılmaz.
- **Bilinen görsel kusur:** trafik sıfırken canlı hız grafiği ekseninde tekrarlanan etiket.

Ayrıntılar proje üretim kabul belgesinde ve Phase 19 raporunda izlenir.
