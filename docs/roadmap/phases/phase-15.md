# Phase 15 — Real-World Bug Fixes & Measurement Accuracy

- **WV-P15-T01** · Mevcut 16.384 olay kuyruğu, yaklaşık saniyelik drain ve aynı döngüdeki IP Helper/SQLite beklemeleri için A/B baseline. ETW callback yazıcı sayısı, üretilen/kabul edilen/işlenen/reddedilen olay/s, kuyruk derinliği, p50/p95/p99 bekleme, GC, PID/trace kilidi ve kalıcılık süresi. Kullanıcıda görülen 3.596 kaybın nedeni ölçülmeden kesinleşmez.
- **WV-P15-T02** · Tek tüketici, FIFO, lifecycle için 1.024 öğe rezervi, trafik kabul sınırı 15.360. En çok 512 öğelik batch, ilk olayda uyanma (eski adayda 2 ms toplama), geç kanıt için 2 sn ve 2.048 adet. Ayrı nesil/bağlantı tabloları en çok 16.384 kayıt, kapanmış nesil 10 sn. Snapshot 2, UI 900 nokta, aktif 500 bucket ve en çok 4 × 500 bekleyen bucket. ETW, kuyruk, atıf ve kalıcılık kaybı ayrı. Belirsiz nesil yeniden doğrulanana kadar Unknown, ölçülmemiş bayt uydurulmaz. Tavanlar yalnız ölçüm gerekçesiyle ve kabul değişmeden ayarlanır.
- **WV-P15-T03** · `MIB_IF_ROW2` ve ortak Windows adaptör kataloğu. GUID tarih/kota, LUID/index canlı eşleme. Filtreler seçim dışında, anlamlı VPN/sanal/loopback gelişmiş görünümde. IPv4/IPv6 rota ve baseline değişimi. Fiziksel ve tünel sayaçları ayrıdır.
- **WV-P15-T04** · UTC yarı açık aralık, tamamlanmamış bucket, sıfır/eksik/tek nokta, DST, reset ve rollup sınırı. Kota ve rapor aynı aralık ve bayt anlamı. Önceki ölçüm ve migration kanıtı korunur.
- **WV-P15-T05** · Tek `Version.props`, ürün sürümü `1.1.0`, additive IPC `1.11`. EXE/MSI/Burn/Vite/Hakkında eşliği. Ayrı v1.0.0 arşivi. Onaylı doğruluk matrisi aşağıda.

Yerel kapanışta TrafficWorker yaşam döngüsü ve eşzamanlılığı ölçülür. Kritik backend ölçüm ve IPC bileşenlerinde ≥%85 satır ve ≥%75 dal aranır. Birden çok etkin /0 rota sahibi varken uygulama kullanıcıdan ölçüm kaynağı seçmesini ister. Elle seçilen kimlik geçici olarak listede kaybolduğunda korunur. Ağ geçidi, hedefe özel ayrı Windows arayüz sorgusuyla doğrulanır.

## Ölçüm kabulü

- Önce bağımsız peer ile üç 60 sn kapasite ölçümü, en düşük kararlı hız. Düşük 1, orta 10, sürekli 25 MiB/s. Dört TCP/UDP IPv4/IPv6 için yön başına 5 dk. Küçük paket/çok olay, büyük paket/hız, çift yön, yoğun bağlantı aç/kapa, kısa ömür, çok uygulama ve olay/s karşılaştırması. 25 üzeri için desteklenen %60 ve %85 kapasite, 5 sn burst ve fiziksel referansta 15 dk kararlı yük. Yetersiz VM kapasitesi BLOCKED ve fiziksel ortam gerektirir.
- Gerçek LocalService altında r8 tekrarları, dört protokol/aile, 10 burst, 120 ayrı gönderici, gerçek geç TCP4/TCP6. ETW başlığı/payload zamanı, geç start/stop, PID reuse, sıfır/eksik connid, tam yönlü dörtlü, Connect/Send/Disconnect ve kesin zaman sınırı. Abonelik tek başına ready değildir. İki saniye bekleme ve on saniye saklama eski geç atfı bozmaz.
- İzole fault fixture SQLite gecikme 250 ms/2 sn/5 sn ve tüketici gecikme 100 ms/500 ms/taşma. Eksiklik en geç sonraki snapshot. Temiz testte ETW/kuyruk kaybı 0, yanlış atıf 0, fixture'da açıklanamayan Unknown 0, geniş kontrollü ölçümde önceki ≤%5 Unknown. Adaptör aynı GUID/dönem/yön ve sayaç katmanında ±%2, ETW aynı PID nesli/yön/protokol/aile ve socket payload ile ±%10, p95 kuyruk bekleme ≤250 ms. UDP sıra/teslim kaybı ve TCP yeniden iletim bağımsız. Zorlanmış kayıp ayrı sonuç.
- Yerel replay, zaman, gerçek SQLite ve ürün sözleşmeleri. Kısa LocalService ve 25 MiB/s uygun olduğunda Test/Peer VM. Yüksek ve kararlı koşu için ayrı fiziksel Windows gerektiğinde BLOCKED tutulur. [Ortak kaynak ve güvenlik eşikleri](../v1.1.0-plan.md)
- Kullanıcının 4 Aralık 2026 revizyonuyla geniş ürün ETW yük/olay-s matrisi, sürekli 25 MiB/s ve üzeri, IPv6 ters yön, ±%2 aynı kapsam adaptör kıyası ve birleşik CPU/RAM kabulü **DEFERRED → Phase 19**. Önceki kısa LocalService kanıtı, bağımsız ağ ölçümü ve IPv6 FAIL sonuçları tarihsel kayıtta korunur.

## Güncel üretim kabul matrisi

20 Aralık 2026 **nihai sonuç: 24/24 hücre PASS.** 20 hücre `1cc46b4` ile Hyper-V eşinde, dört UDP eş → ana bilgisayar hücresi `ac03bec` ile VirtualBox eşinde geçti. Aşağıdaki tablolar önceki adayların tarihsel sonuçlarıdır. [Kesin durumlar](../reports/project-closure-report.md#kesin-durumlar)

18 Aralık 2026. Mühürlü `9123c31` adayı Test konuğunda kurulu LocalService ve Peer-02 ile 300 saniyelik yön başına koşuldu. Son karar 7 PASS, 7 FAIL ve 10 BLOCKED. Tamamlanan 23 kayıtta ETW, FIFO, yaşam döngüsü ve kalıcılık kaybı 0. UDP FAIL'leri iç ağda kaybolan datagramlardır, ürün sayaçları ve atıf eşleşti. BLOCKED'lar TCP yeniden iletimi, heartbeat boşluğu ve Test konuğu duraklamalarıdır. Önceki FAIL ve BLOCKED denemeleri korunur. [Profil kanıtı ve nedenler](../reports/phase-19-report.md#18-aralık-2026--9123c31-kurulu-hizmet-ve-24-hücre)

| Protokol (`9123c31`) | Test → Peer 1 / 10 / 25 MiB/s | Peer → Test 1 / 10 / 25 MiB/s |
|---|---|---|
| TCP IPv4 | BLOCKED (soğuk FAIL korunur) / PASS / BLOCKED | PASS / BLOCKED / FAIL |
| TCP IPv6 | PASS / BLOCKED / BLOCKED | PASS / BLOCKED / BLOCKED |
| UDP IPv4 | BLOCKED / PASS / FAIL | PASS / BLOCKED / FAIL |
| UDP IPv6 | FAIL / FAIL / FAIL | FAIL / BLOCKED / PASS |

Kök neden analizi: UDP kayıpları iki sanal NIC arasında, soket tamponunda değil. TCP4 Peer → Test 25 FAIL'i değerlendiricinin konuk saatindeki 331 sn geri adımda örnekleri duvar saatine göre sıralamasından doğdu. Monoton sırayla aynı kanıtta adaptör farkı %0, karar BLOCKED. Tablodaki özgün karar korunur. Kalan hücreler bağımsız fiziksel eşle yeniden koşulur. [Analiz](../reports/phase-19-report.md#18-aralık-2026--9123c31-kurulu-hizmet-ve-24-hücre)

18 Aralık 2026. İkinci fiziksel bilgisayar kullanılmayacağı için matris fiziksel host ve izole Hyper-V eşiyle (`physical-host+hyperv-peer`) yeniden başlatıldı. İlk hücre TCP4 Test → Peer 1 MiB/s `Unexplained Unknown bytes` ile **FAIL**. Fixture atfı tamdı, ancak hizmetten önce başlamış kullanıcı süreçlerinin trafiği Unknown kaldı. Neden, hizmetin süreç rundown istememesiydi. Kaynakta düzeltildi. Matris yeni mühürlü adayla baştan koşulur. Hyper-V eşi bağımsız fiziksel eş sayılmaz. [Bulgu ve düzeltme](../reports/phase-19-report.md#18-aralık-2026--fiziksel-host-hyper-v-eşi-ve-süreç-rundown-kusuru)

Aşağıdaki tablo önceki `27309db` adayının tarihsel sonucudur ve yeni adaya taşınmaz.

Mühürlü `27309db` için bu bölüm 300 saniyelik yön başına süreyi izler. Konuk matrisi bağımsız Test ve Peer ağına aittir. Kısa işlevsel kanıt ve fiziksel 1.800 sn normal yük ayrı kabullerdir. [Phase 19 ölçüm raporu](../reports/phase-19-report.md)

| Protokol | Test → Peer 1 / 10 / 25 MiB/s | Peer → Test 1 / 10 / 25 MiB/s |
|---|---|---|
| TCP IPv4 | PASS / PASS / PASS | PASS / PASS / PASS |
| TCP IPv6 | BLOCKED / PASS / BLOCKED | PASS / PASS / BLOCKED |
| UDP IPv4 | PASS / FAIL / BLOCKED | PASS / PASS / BLOCKED |
| UDP IPv6 | FAIL soğuk, PASS hazır / PASS / BLOCKED | PASS / BLOCKED / BLOCKED |

13 Aralık güncellemesi. İlk Peer ile TCP4 gönderim 1 ve 25 MiB/s sonuçları korundu. Yeni [Peer-02 koşularında](../reports/phase-19-peer02.md) 1 MiB/s TCP6 gönderiminde gözlem sürekliliği, 10 MiB/s UDP6 alımında kaynak izleme uyarısı açık. TCP6 25 MiB/s iki yönde hedefin altında. UDP 25 MiB/s dört hücrede kısa kapasite yetersiz, tam süre NOT RUN. 10 MiB/s UDP4 gönderiminde iki ayrı koşuda 300 ve 31 datagram eksik. Hazır UDP6 tekrarı soğuk kaybı kapatmaz. 24 hücrenin 14'ü PASS, birinde soğuk FAIL ve hazır PASS birlikte, biri FAIL, sekizi BLOCKED.

5 sn burst, kısa çift yönlü trafik, eşzamanlı göndericiler, PID yaşam döngüsü ve geç TCP4/TCP6 için önceki PASS kanıtı korunur. Sürekli küçük paket/yoğun olay, büyük paket/hız, bağlantı döngüsü, eşzamanlı uygulama ve iki yönlü kademelerin tam matrisi **NOT RUN**. Üçer bağımsız 60 sn konuk ve fiziksel TCP4 kapasite kıyası **PASS**. Fiziksel kısa %60 ve %85 **PASS**, genişletilmiş konuk %60/%85 **NOT RUN**. Kısa adaptör eşliği **PASS**, bütün süre ve yön matrisi açık. 900 sn fiziksel yüksek yükün önceki TCP yazma zaman aşımı **FAIL**. Birleşik Desktop/WebView2 kaynakları ve bu yük altındaki Dashboard yanıtı **NOT RUN**. Tarihsel 490 ve 17.767 FIFO kaybı için kök neden **BLOCKED**. 20 Aralık 2026 güncellemesi: sürekli küçük paket, çift yön, bağlantı döngüsü ve eşzamanlı uygulama çeşitleri kurulu `ac03bec` ile 300 sn **PASS**. 24 temel hücrenin tamamı kapandı. [Sonuçlar](../reports/phase-19-report.md#20-aralık-2026--ac03bec-ana-windows-kabulleri-udp-sırası-ve-native-4k-kararı)

11 Aralık Peer ön kontrolü. 61,026 sn boşta heartbeat ve 20,010 sn TCP4 socket eşliği **PASS**. Peer CPU kısa yükte %100'e ulaştı. UDP6 aynı 5 sn hedefinde A/B/B/A sırasıyla 43.628/43.613 **FAIL**, 43.608/43.608, 43.335/43.335 ve 40.235/40.235 kısa **PASS**. Son tekrar 9,209 MiB/s ile hedefin altında kaldı. Konuklarda üretim LocalService olmadığından bu sonuçlarda ETW/IPC, atıf, tam adaptör katman eşliği ve ürün kaynak kullanımı **NOT RUN**. 300 sn tablosunda hiçbir yeni profil kapanmadı. Fiziksel yüksek yük ön koşulu **BLOCKED**, yeni 900 sn **NOT RUN**. [İki uçlu sayaçlar ve ortam kanıtı](../reports/phase-19-report.md#peer-kararlılığı-ve-udp6-teslim-ayrımı)

11 Aralık sonraki LocalService koşusunda bir 300 sn profil **PASS**, bir profil teslim kaybıyla **FAIL**, bir profil konuk kapanışı nedeniyle **BLOCKED**. Diğer 13 düşük ve orta hız profili **NOT RUN**. [Kurulu hizmet ölçümleri ve kesinti kanıtı](../reports/phase-19-report.md#kurulu-localservice-ile-300-saniyelik-düşük-yük-matrisi)

18 Aralık 2026. `3ce24b5` adayıyla `physical-host+hyperv-peer` matrisinde ilk geçiş 8 PASS, 4 FAIL, 12 BLOCKED. TCP BLOCKED'ları host genelindeki yeniden iletim sayacındandı. Eş NIC'inde sınırlı `pktmon` yakalaması ve uç nokta kuralıyla yeniden koşuldu, 42 baytlık süreç ömrü dışı Unknown FAIL'i ve host kaynaklı 46 yeniden iletimli BLOCKED tekrarla PASS oldu. Son karar 20 PASS ve 4 FAIL. FAIL'ler UDP Peer → Test 10/25, eksik 0 ama 55–656 sıra dışı datagram. Eşin NIC çıkışı sıralı, bozulma Hyper-V anahtarı ve host alım yolunda. Bütün hücrelerde ürün kaybı 0. Yüksek yükte 468 MiB/s alımda hizmet özel çalışma kümesi 187–189 MB ile FAIL. Neden okunmayan ağ olay kimliklerinin ETW tamponları, kaynakta çekirdek kimlik süzgeciyle düzeltildi. Yeni aday gerekir. Hyper-V eşi bağımsız fiziksel eş sayılmaz. [Ayrıntı](../reports/phase-19-report.md#18-aralık-2026--3ce24b5-hyper-v-matrisi-yüksek-yük-ve-etw-tampon-kusuru)
