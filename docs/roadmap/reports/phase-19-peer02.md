# Phase 19 · Peer-02 ölçümleri

13 Aralık 2026. [Ana rapor](phase-19-report.md) ve [kabul matrisi](../phases/phase-15.md). Kaynak `27309dbfacc9f60ff403e5be18ae699f63cc620e`, MSI SHA-256 `B5C3009C8B26EFAF1CA6895D808B48EDBC1623659F1DDDBC8B1EEEC18D467E37`. Windows 11 Pro, Test 8 GiB / 4 vCPU, Peer-02 4 GiB / 2 vCPU. Test üzerindeki LocalService ölçüldü. Oklar Test'e göre gönderim (→) ve alımı (←) gösterir. İki konuk yalnız iç ağ üzerinden haberleşti.

## 300 saniyelik koşular

Sıra korunur. Ham durum otomatik değerlendiriciden gelir. Karar sütunu yalnız ilgili trafik penceresini değerlendirir. TCP sütunu iki sistemin yeniden iletim sayaç farkını gönderici/alıcı sırasıyla verir. Bu sayaçlar sürece özgü değildir. Tek uyarı yeniden iletim olduğunda süre, hız, iki bağımsız bayt makbuzu, atıf, adaptör, kuyruk ve kayıp koşulları ayrıca kontrol edildi. UDP sütunu eksik/tekrar/sıra dışı datagram sayısıdır. Çizgi ölçümün bulunmadığını veya uygulanmadığını gösterir.

| No | Profil ve hedef MiB/s | sn | MiB/s | Gönderilen / alınan bayt | TCP | UDP | Ham | Karar |
|---:|---|---:|---:|---|---|---|---|---|
| 1 | TCP6 → 1 | 300,006 | 1 | 314572800 / 314572800 | 0/0 | — | PASS | BLOCKED |
| 2 | TCP4 ← 1 | 300,001 | 1 | 314572800 / 314572800 | 0/0 | — | PASS | PASS |
| 3 | TCP4 → 10 | 300,005 | 10 | 3145662464 / 3145662464 | 1/0 | — | BLOCKED | PASS |
| 4 | TCP6 ← 1 | 300,003 | 1 | 314572800 / 314572800 | 3/0 | — | BLOCKED | PASS |
| 5 | TCP6 → 10 | 300,001 | 10 | 3145728000 / 3145728000 | 15/0 | — | BLOCKED | PASS |
| 6 | TCP4 ← 10 | 300,004 | 10 | 3145662464 / 3145662464 | 507/0 | — | BLOCKED | PASS |
| 7 | TCP6 ← 10 | — | — | — | — | — | BLOCKED | BLOCKED |
| 8 | UDP4 → 1 | 300,011 | 1 | 314572800 / 314572800 | — | 0/0/0 | PASS | PASS |
| 9 | UDP4 ← 1 | — | — | — | — | — | BLOCKED | BLOCKED |
| 10 | TCP6 → 1 | 300,014 | 1 | 314572800 / 314572800 | 1/0 | — | FAIL | FAIL |
| 11 | UDP6 → 1 | 300,004 | 1 | 314572800 / 314572800 | — | 0/0/0 | PASS | PASS |
| 12 | UDP6 ← 1 | 300,011 | 1 | 314572800 / 314572800 | — | 0/0/0 | BLOCKED | BLOCKED |
| 13 | TCP6 ← 10 | 300,002 | 10 | 3145728000 / 3145728000 | 9/0 | — | BLOCKED | PASS |
| 14 | UDP4 ← 1 | 300,003 | 1 | 314572800 / 314572800 | — | 0/0/0 | PASS | PASS |
| 15 | UDP4 → 10 | 300 | 9,001 | 2831422800 / 2831062800 | — | 300/0/0 | FAIL | FAIL |
| 16 | TCP6 → 25 | 300,002 | 21,865 | 6878134272 / 6878134272 | 15/0 | — | BLOCKED | BLOCKED |
| 17 | TCP4 ← 25 | 300,009 | 24,999 | 7864188928 / 7864188928 | 8062/0 | — | BLOCKED | PASS |
| 18 | TCP6 ← 25 | 300,001 | 21,847 | 6872367104 / 6872367104 | 10/4 | — | BLOCKED | BLOCKED |
| 19 | UDP6 ← 1 | 300,025 | 1 | 314585600 / 314585600 | — | 0/0/0 | PASS | PASS |
| 20 | UDP4 ← 10 | 300 | 8,036 | 2527855400 / 2527855400 | — | 0/0/0 | BLOCKED | BLOCKED |
| 21 | UDP6 → 10 | 300 | 9,999 | 3145572352 / 3145572352 | — | 0/0/0 | FAIL | FAIL |
| 22 | UDP6 ← 10 | 300 | 10 | 3145736192 / 3145736192 | — | 0/0/0 | FAIL | FAIL |
| 23 | UDP4 ← 10 | 300,009 | 10 | 3145728000 / 3145728000 | — | 0/0/0 | FAIL | FAIL |
| 24 | UDP4 → 10 | 300,003 | 10 | 3145728000 / 3145474048 | — | 31/0/0 | FAIL | FAIL |
| 25 | UDP4 ← 10 | 300 | 10 | 3145662464 / 3145662464 | — | 0/0/0 | PASS | PASS |
| 26 | UDP6 ← 10 | 300,004 | 9,999 | 3145596928 / 3145596928 | — | 0/0/0 | BLOCKED | BLOCKED |
| 27 | UDP6 → 10 | 300,007 | 10 | 3145728000 / 3145728000 | — | 0/0/0 | PASS | PASS |

## Ölçüm doğruluğu ve kanıt

Atıf ve adaptör mutlak farkları yüzde, p95 değerleri ms cinsindendir. Kuyruk değeri histogramın üst sınırıdır. Kayıp sütunları pencere içindeki ETW/FIFO/yaşam döngüsü/kalıcılık artışıdır. Sıfır artış, önceki kayıplarla bozulmuş hizmeti sağlıklı yapmaz. Her satırda yerel kanıt manifestinin ve içerdiği dosyaların SHA-256 değerleri denetlendi. Ham kayıtlar depoya eklenmedi.

| No | Atıf % | Adaptör % | Kuyruk p95 | IPC p95 | Kayıp | Durum | Manifest SHA-256 |
|---:|---:|---:|---:|---:|---|---|---|
| 1 | 0 | 0 | 20 | 3,859 | 0/0/0/0 | ready | 1DDAA2A11F013B1A6A2A88D2CA7BA0D5925E65204BDD0EF3EAF9A3006D0546AA |
| 2 | 0 | 0 | 20 | 2,694 | 0/0/0/0 | ready | 717188F3114AB545B94C92761C7A734869AC25425E0D35041B7CF168B352D0E4 |
| 3 | 0 | 0 | 20 | 3,035 | 0/0/0/0 | ready | 251A300D3F31D3B14841B1DACDC2F79F60B9390D6B84CFAAE360E7B4D799FB25 |
| 4 | 0 | 0 | 20 | 2,701 | 0/0/0/0 | ready | 2C09D64880CB796B5306FF1A53A84326418255BF2694E2EDDBBED3CAB89E531A |
| 5 | 0 | 0 | 20 | 3,702 | 0/0/0/0 | ready | C4E33ACDE93096ADE0CEA751052BCF424EAAA9A168D0783F80DAC3E94A9B9DA3 |
| 6 | 0 | 0 | 20 | 2,979 | 0/0/0/0 | ready | 6326502849D1CF1ED9479B08DCD7B13E1A5C31905ECA2B17C7119CB79D42063D |
| 7 | — | — | — | — | — |  | 4BACD3C51A1D237AEBAA3EE25A08FF021AECFEA22D0FE042BC0E01A8DD3AC4D6 |
| 8 | 0,000023 | 0 | 20 | 2,89 | 0/0/0/0 | ready | E7DEDB8D96224215388643BC619CFBC34C0CDE34D164B6634C4EBE8EED54600B |
| 9 | — | — | — | — | — |  | BF60D5C301538B7A4A68CBD2AF3E2E44D2283DDD8EDF02CDF1E85037F078713B |
| 10 | 0 | 0 | 20 | 2,937 | 0/0/0/0 | ready | 65C3AEEAA47AB8B8BD075EBE750951858BA77661313112212D46BAFF85277FC2 |
| 11 | 0,000023 | 0 | 20 | 3,082 | 0/0/0/0 | ready | 24C9C0BC748E5D6666CBBFD95D83FAA728CEFA037C0D2298BD082E53B8914F02 |
| 12 | 0,000023 | 0 | 20 | 2,59 | 0/0/0/0 | ready | F7674F09F2CA9C0D74A3B7E14777123DD23AF479E207B7D2D56672F8BC41FC15 |
| 13 | 0 | 0 | 20 | 3,182 | 0/0/0/0 | ready | 7A61DE5D07BF91F8DF50F080EFAE01B80357CE1269E98EA0C353A636A3BD58DE |
| 14 | 0,000023 | 0 | 20 | 2,642 | 0/0/0/0 | ready | 136F93567EB164373D273172F7A7848F5186CF1DD00A056D8DD7A86CEDAAF186 |
| 15 | 0,000003 | 0 | 20 | 3,122 | 0/0/0/0 | ready | 2386B143D4E3B43D742815C3CA899B741C773ACED61DF7615B5879DA4F4E74AC |
| 16 | 0 | 0 | 20 | 4,096 | 0/0/0/0 | ready | 28C506FBB4AC7EA73AA03320372E755DEADA4E168879B0414D627463402B7C23 |
| 17 | 0 | 0 | 20 | 2,918 | 0/0/0/0 | ready | FF6E749AF68635EC3B4F6DB487AE446D849977DF57C2D4568D83070309D34E56 |
| 18 | 0 | 0 | 20 | 3,716 | 0/0/0/0 | ready | E566F4046769B7197370F568B68B888960B5DF0023789EFF00DF80F27748110D |
| 19 | 0,000023 | 0 | 20 | 2,559 | 0/0/0/0 | ready | F68109678390F5CFE26A0AABB32B4B70F43C8ED03B9B60EDC4E7480DD22CFF4A |
| 20 | 0,000003 | 0 | 20 | 3,116 | 0/0/0/0 | ready | EF24077783C33080F7BB02B94133C6CA136921DC3E564D7EEBFC2ED9BC9EC7E2 |
| 21 | 0,000002 | 0 | 20 | 3,027 | 0/0/0/0 | degraded | 85960B030DE3EC1956477AF1E579DA2677116AA708BF81836D840ACCCC87DC2B |
| 22 | 0,000002 | 0 | 20 | 3,021 | 0/0/0/0 | degraded | FE4C2CDD2F0AE87BA156484BFB6C040358E480EA96CA3035A8AB004AE82867BB |
| 23 | 0,000002 | 0 | 20 | 3,195 | 0/0/0/0 | degraded | E76D1002E7D08767C3EAC851F511179F1C4B7D59D7B6B6CF529BB7F493D35924 |
| 24 | 0,000002 | 0,000008 | 20 | 3,316 | 0/0/0/0 | ready | 6CC3456DEA1FAD21D068B7EEE77037E85EC2FAED996D376D1AFE84E3790CF890 |
| 25 | 0,000002 | 0 | 20 | 3,103 | 0/0/0/0 | ready | EAA381FE63D621721FF4C8EDB2A3176FCC20B66679B4E09277A87123C227D0A4 |
| 26 | 0,000002 | 0 | 20 | 3,116 | 0/0/0/0 | ready | 55CF0C195D6D3603719176E1F7A7308B981D71A111F836EC1B444E4982AB04C3 |
| 27 | 0,000002 | 0 | 20 | 3,075 | 0/0/0/0 | ready | 4EA8DC90D8873BEF837B2E0D3703544522CB8D684B87F718A49C1A79C904ED8E |

## Bulgular ve denetim sınırları

- İlk iki TCP4 → 10 denemesi tablo öncesindedir. İlkinde 300,010 sn ve iki uçta 3.145.728.000 bayt eşleşti. Başlangıçta hizmet henüz hazır değildi, sonuç FAIL. Manifest `BC7FF2C195B7BDD605B1E91A4A907850A9C0D8EB77C545AA3CA0CA34AAE87B2E`. İkinci denemede Test konuğunun VirtualBox canlılık kaydı 250,079 sn kesildi. Son kısmi ölçüm 160,932 sn ve 1.686.700.032 bayt. Nihai makbuz bulunmadığı için BLOCKED. Kesinti manifesti `578E6AAB77E71F79035642D91437D15A1B54385C4C7ACA3ABD5D7A2F6434BF3B`.
- 1 numaralı koşuda trafik doğrulandı ancak kaynak örneklerinin UTC aralığı 15,345 sn ile 15 sn sınırını aştı. 10 numarada 60 Unknown bayt 17:58:05,761 UTC'de görüldü. Test süreci 17:58:07,164'te başladı, ilk atıf 17:58:12,764'te geldi. Bu baytlar test sürecine yüklenemez. Başlangıçtaki 9,048 sn kaynak sorgusu nedeniyle ham FAIL kabul kanıtına çevrilmedi. 12 numarada UTC aralığı 15,068 sn idi. Tekrarlarda 5 sn hedefli ek örnekler alındı. Değerlendiricide büyük sayaçlar için 64 bit işlem kullanıldı, kabul sınırları korunmuştur.
- 7 ve 9 numarada Test konuk kesintileri görüldü. Yeniden başlatma sonrası yeni LocalService süreci otomatik çalıştı. 13 ve 14 numaralar ayrı tamamlanmış koşulardır. 16 ve 18 numaralarda TCP6 hedefi tutmadı. 17 numarada yaklaşık 25 MiB/s elde edildi, 8.062 sistem yeniden iletimi ayrı bir bulgudur.
- 11 ve 19 numaralarda hazır UDP6 bağlantısı geçti. Önceki soğuk başlangıçta ilk 15 datagramın kaybı FAIL olarak kalır. 15 numarada 300 datagram kayboldu. 20 numarada teslim tam olsa da 10 MiB/s hedefi tutmadı ve kaynak gözleminde gecikme oldu.
- 21–23 numaralarda 8.192 baytlık yükle teslim tamdı. Hizmet önceki FIFO kaybından dolayı `degraded` kaldı. 23 numarada ayrıca 411 Unknown bayt ve kaynak gözlemi uyarısı vardı. Otomatik durdurma sonrası yalnız Test konuğu yeniden başlatıldı. LocalService süreç kimliği 3572'den 3556'ya geçti. Ön kontrolde iki uçta 5.242.880 bayt eşleşti.

- 24 numarada yeni hizmet hazırdı ve yeni FIFO kaybı yoktu. 384.000 datagramdan 31'i eksik kaldı. Gönderici ilk 10 saniyelik iki monoton işaret arasında yaklaşık 5 sn UTC ilerledi. Saat düzeltmesinin teslim kaybıyla nedensel ilişkisi bilinmiyor. 25 numarada ters UDP4 ve 27 numarada UDP6 gönderim koşulları geçti. 26 numarada 383.984 datagram eksiksiz ulaştı ancak kaynak izleyicisi 5.193 ms gecikme bildirdi. Hizmet örnek aralığı en çok 10.017 ms olsa da izleyici uyarısı açık kaldı.

## Kısa UDP kapasite denemeleri ve FIFO

25 MiB/s hedefli beş saniyelik denemeler. Her hücre ölçülen MiB/s ve eksik datagram sayısını içerir. Sürekli 25 MiB/s için dört UDP hücresi de kapasite nedeniyle BLOCKED, 300 sn koşuları NOT RUN.

| Veri boyutu | IPv4 → | IPv4 ← | IPv6 → | IPv6 ← |
|---|---|---|---|---|
| 1.400 bayt | 19,229 / 0 | 8,760 / 0 | 19,176 / 305 | 8,651 / 0 |
| 8.192 bayt | 24,070 / 0 | 13,719 / 0 | 24,049 / 48 | 13,962 / 0 |

Manifestler sırasıyla `46C770671158D36D4DABF817657F763C8C56E26F2EAF92638D5A5459579C894D` ve `0BFA8AED9813E054A182CA3D958D80BC55277B6551F2F3D3F56561E799436EB4`.

**FAIL** — 19:03:40,956 ile 19:07:05,606 UTC arasında FIFO kaybı 0'dan 6.816'ya, tepe derinlik 6.344'ten 15.360'a çıktı. Kayıp gönderim 9.542.400 bayt, tam olarak 6.816 × 1.400. Alım, yaşam döngüsü ve ETW kayıpları sıfır. Azami bekleme 346 ms olarak kaldı. Arada izlenen yeni bir VirtualBox kesintisi yok. Test üzerindeki 1.400 baytlık göndericiler 19:04:32 ve 19:04:58'de başladı. Ara IPC örneği olmadığından hangi göndericinin ne kadar kayba uğradığı ve tüketicinin neden yetişemediği belirlenemiyor.

`ApplicationAttribution.Post` 16.384 yerin 1.024'ünü yaşam döngüsü için ayırır. `RecordDrop` trafik kaybında yönün bayt sayacını ve toplam ret sayısını artırır. Ölçüm bu sınıra uyuyor. Yeni kontrollü test, tüketici okumadan 22.176 gönderim olayı vererek 6.816 reddi, yönü, bayt toplamını ve 1.024 yaşam döngüsü olayının işlenmesini doğruladı. .NET SDK 10.0.404 Release ile `AttributionQueueTimingTests` 8/8 PASS. Kontrollü giriş zamanlaması gerçek gecikmenin veya tarihsel 490 ve 17.767 kaybın nedenini kanıtlamaz. Ürün sınırları ve mühürlü aday değişmedi.

## Kapanış

Windows Installer kaldırma kodu 0. Readers geri alındı, hizmet kaldırıldı, test verisi ayrı dizinde korundu. Özgün 16 kalem için geri yükleme SHA-256 `7F195A33901A0FB66E7B5071FDAFC18F06B687582F215997680808A6BA5C685D` ilk kayıtla eşleşti. Test medyası ve geçici kısayollar özet denetimi sonrasında kaldırıldı. Peer-02'de iki geçici güvenlik duvarı kuralı kaldırıldı, kalan kural sayısı sıfır. Konuklar normal kapandı. Test'in özgün kablo ayarı geri yüklendi, Peer-02 yalnız iç ağda ve Guest Additions medyası çıkarıldı. İlk Peer kayıtlı oturum durumunda kaldı.

Fiziksel 900 sn yüksek yük için önceki FAIL açık. Kesintisiz 24 saat koşusunun sağlık ve referans önkoşulları karşılanmadı, NOT RUN. [Kalan kabul kapıları](../completion-matrix.md) nedeniyle üretim BLOCKED.
