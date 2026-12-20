# WireVanta 1.1.1

1.1.1 bir düzeltme sürümüdür. Yeni özellik içermez. Ölçüm verisi, kotalar, etiketler ve ayarlar 1.1.0'dan yükseltmede korunur. Veritabanı şeması ve IPC 1.12 değişmedi.

## Düzeltilenler

- **Bağdaştırıcı seçim kutuları.** Genel bakış, Raporlar ve Kotalar sayfalarında uzun bağdaştırıcı adları ve "Ağ bağdaştırıcısı seç" yazısı artık kesilmez. Yer darsa seçim kutusu etiketin altına iner.
- **Analiz tablosu.** Çok büyük sapma puanları tek satırda kalır. Dar sütunlarda tarih ve saat rakamların ortasından bölünmez.
- **Bağlantılar tablosu.** İki satıra taşan IPv6 uç noktaları ortalanmak yerine sütun başına hizalanır.
- **Bağlantı kalitesi.** Zaman aşımı oranı seçili dilin yüzde biçimiyle yazılır, örneğin Türkçede %12,5.
- **CSV raporu.** Dosya UTF-8 işaretiyle kaydedilir. Excel, Türkçe ve Almanca harfleri doğru açar. CSV okuyan betikler ilk üç baytta UTF-8 işareti görür.
- **Rapor kaydetme süresi.** Kaydetme penceresi iki dakikadan uzun açık kaldığında rapor kaybolmaz. Süre sınırı 15 dakikadır.
- **Rapor kaydetme penceresi.** Pencere açıkken uygulama artık yanlışlıkla "Bağlantı yok" göstermez. Pencere ilk kullanımda yazılamayan program klasörü yerine Belgeler klasöründe açılır.
- **Hizmet günlükleri.** Hizmet her yerel istek için dört bilgi satırı yazmaz. Uyarılar ve hatalar günlükte daha uzun süre kalır. On günlük dosyasının toplamı 100 MiB sınırını aşmaz.

## Bilinen sınırlar

- Paketler Authenticode ile imzalı değildir. Windows SmartScreen indirilen kurulum dosyası için uyarı gösterebilir. Dosyayı çalıştırmadan önce SHA-256 değerini `SHA256SUMS.txt` ile karşılaştırın.
- Kabul sonuçları ve doğrulanmamış maddeler depodaki proje kapanış raporundadır. Bu dosya mühürlü paketin parçasıdır ve mühürden sonra değişmez.

1.1.0 ile gelen yenilikler: [1.1.0 sürüm notları](https://github.com/HmzT270/WireVanta/blob/main/docs/release/release-notes-1.1.0.md).
