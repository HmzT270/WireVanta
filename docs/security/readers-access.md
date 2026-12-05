# Readers erişim isteği tehdit modeli

## Güven sınırları

Kurulu WPF uygulaması, mevcut etkileşimli Windows hesabı için isteği başlatır. WebView2 köprüsü boş parametreyle yalnız durum okur veya onay ekranı açar. Kullanıcı, SID, grup, yol, komut ve işlem kimliği WebView2'dan gelmez. WPF ilk onayı aldıktan sonra yalnız sabit Program Files imajını `runas` ile başlatır. CLI 128 bit işlem kimliğini taşır.

İşleme özel Named Pipe tek örnek ve yerel erişim kullanır. ACL yalnız başlatan SID ve yükseltilmiş yöneticiler içindir. İstemci PID'si başlatılan yardımcıyla eşleşir ve token aynı oturumda yükseltilmiş yönetici olmalıdır. Yardımcı, sunucu PID'sini Windows'tan alır, süreç tanıtıcısı, oluşturulma zamanı, kurulu imaj yolu, standart etkileşimli token ve oturumu doğrular. Farklı yönetici hesabı, doğrulanmış hedef hesabın adını native onayda görür. Yerel pipe aktarımı olmadan işlem başlatılamaz.

Yardımcı, işletim sisteminden alınan requester, approver, oturum, PID, süreç oluşturulma zamanı ve yükleyiciye ait grup SID'sini onaya bağlar. 120 saniye istek süresi, 30 saniye claim süresi vardır. 256 bit token yalnız işlem pipe'ında taşınır, sabit zamanda karşılaştırılır ve ilk denemede tüketilir. Grup adı, sahiplik açıklaması ve HKLM'deki SID bağımsız olarak karşılaştırılır. Grup değişikliği yalnız Windows'tan okunan kullanıcı SID'si içindir. Değişiklik öncesinde olay günlüğü açılır. Sonuç, aynı grupta üyeliğin Windows'tan yeniden okunmasıyla doğrulanır. Bu okuma veya audit başarısız olursa sonuç belirsiz kalır.

Hizmet, kurulum sahipliği doğrulanan Readers SID'sini dar üretim pipe ACL'sine verir. Önceden açık Windows oturumuna eklenen üyelik, o token'a otomatik yansımaz. Uygulama kullanıcıya oturumu yenilemesini söyler. Yardımcı oturum kapatmaz. Kurulum dili HKLM'ye MSI tarafından yazılır. Standart WPF süreci var olan profil tercihinin ardından bu dili okur ve WebView2'ye iletir. Yükseltilmiş okuyucu yardımcısı profil veya WebView2 başlatmaz.

## Kabul vakaları

- **Yerel regresyon.** Farklı requester, approver, grup SID'si, oturum, PID veya oluşturulma zamanı claim'i geçersiz kılar. Değiştirilmiş veya süresi dolmuş claim tüketilir. İptal ve aynı token ile ikinci deneme üyelik eylemine ulaşmaz. Aynı claim için eşzamanlı geçerli denemelerden yalnız biri kabul edilir.
- **Yerel tarayıcı regresyonu.** React boş payload gönderir. Başarılı üyelik cevabı oturumu yenilemeyi açıklar ve tekrar onay düğmesini kaldırır. Yeni kullanıcı tercihinin başlangıç dili, mevcut kayıtlı tercihi değiştirmez. Bu test Windows grup üyeliğini değiştirmez.
- **Konuk Windows kabulü.** WireVanta-Test'te gerçek standart kullanıcı ve farklı yönetici hesabıyla UAC. UAC iptali, native onay reddi, isteği başlatan sürecin kapanması, yanlış oturum, yetkisiz token, değiştirilmiş çağrı ve aynı adlı farklı SID'li Readers grubu. Her vakada ayrı Windows üyelik ve audit okuması gerekir.
- **Konuk Windows kabulü.** Mevcut üyenin korunması, kabul sonrası eski token ile erişimin açılmaması, yeniden oturum açıldıktan sonra Reader izni ve NonReader reddi. Bildirilen kullanıcı, yönetici SID'si, SCM ve pipe sahipliği ayrı doğrulanır. Başka yöneticinin profilinde kayıt oluşmadığı kontrol edilir.
- **Konuk Windows kabulü.** Üç kurulum dili, varsayılan ve mevcut tercihler, gerçek v1.0.0 yükseltme ve rollback sonrası grup SID'si ve üyeliği. Aynı grubun ayrı bir yetkili yönetici tarafından eşzamanlı yeniden adlandırılması veya değiştirilmesi güvenlik yönetimi sınırındadır. Akış Windows'a yazmadan önce ve sonra sahipliği tekrar okur. Uyuşmazlıkta başarı göstermez veya yabancı kaynak temizlemez.

[Microsoft yerel grup işlemleri](https://learn.microsoft.com/en-us/windows/win32/netmgmt/local-group-functions) · [Microsoft Named Pipe sunucu PID doğrulaması](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-getnamedpipeserverprocessid) · [Microsoft MSI ProductLanguage](https://learn.microsoft.com/en-us/windows/win32/msi/productlanguage)
