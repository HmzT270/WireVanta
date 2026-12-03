# Phase 01 installer ön kontrolü

Kullanıcı WiX 7.0.1 OSMF EULA v1.1 koşullarını kişisel, ticari olmayan WireVanta projesinde proje bazlı restore ve MSI/Burn build için kabul etti. WixToolset.Sdk, Bal ve Util 7.0.1 kullanıldı. Küçük MSI sentetik metin içerir. Burn bu MSI'ı zincirler. Bunlar yalnız build kanıtı. Nihai app/servis, ProgramData ve WebView2 zinciri izole kuruluma ait sonraki kapılarda eklenir.

| Konu | Phase 01 sonucu | Sonraki kanıt |
|---|---|---|
| WiX | Proje bazlı lisans ve gerçek x64 MSI/Burn build | P13 RC derleme, P14 final VM |
| Offline WebView2 | Microsoft x64 Evergreen Standalone resmi dağıtım kaynağı, SHA-256 ve Authenticode kontrolü | P13 gerçek payload sabitleme, P14 ağsız temiz VM |
| Windows Service | MSI ServiceInstall/ServiceControl ve LocalService/servis SID tasarımı | P13 sistem entegrasyonu, P14 installer üzerinden SCM yaşam döngüsü |
| Upgrade rollback | MajorUpgrade v1/v2, SQLite pre-upgrade backup, health ve geri alma sırası | P14 temiz VM ve gerçek SQLite ile hata sonrası geri yükleme |
| MSI locale | en temel MSI, gömülü DE/TR transform. WixStdBA aktif dilini MSI’a geçir | P03 prototip, P12 marka/DPI, P14 final |
| Authenticode | Windows SDK SignTool doğrulama yolu ve gerçek imza durumu | P13/14 imzalama kimliği varsa app/service, MSI ve Burn sırası. Yoksa unsigned kaydı |

Microsoft Standalone yükleyicisi [resmi x64 bağlantısından](https://go.microsoft.com/fwlink/?linkid=2124701) alındı. İncelenen dış EXE dosyası 294.302.984 byte. Installer EXE FileVersion **1.3.319.41** ve SHA-256 `45769D66809A9652050F8A91AB5329881B65CC4123FE7C733841DEEFBEF91BF6`. Authenticode durumu Valid, yayıncı Microsoft Corporation. Bu sürüm installer taşıyıcısına ait. İlk teslimde kullanılacak runtime sürümü P13’te VM kanıtı ve exact paketle sabitlenecek.

[WiX OSMF](https://docs.firegiant.com/wix/osmf/) · [Burn](https://docs.firegiant.com/wix/tools/burn/) · [WebView2 dağıtımı](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/distribution) · [MSI service](https://learn.microsoft.com/en-us/windows/win32/msi/serviceinstall-table) · [Rollback](https://learn.microsoft.com/en-us/windows/win32/msi/rollback-custom-actions) · [Embedded transforms](https://learn.microsoft.com/en-us/windows/win32/msi/embedded-transforms) · [SignTool](https://learn.microsoft.com/en-us/windows/win32/seccrypto/signtool)

## Phase 13 RC derlemesi

`scripts/build/build-phase13-vm.ps1` ürün ve tanılama dosyalarını x64 self-contained yayımlar. Çıktıdaki payload dizinini `scripts/build/build-phase13-rc.ps1 -PayloadRoot <dizin>` ile kullan. RC dosyaları `artifacts/releases/1.0.0-rc.1` altında. MSI ve Burn iç sürümü `0.99.1`, böylece Windows Installer `1.0.0` sürümünü yükseltme olarak karşılaştırabilir.

RC, üç ayrı dil MSI’sı ve İngilizce MSI’ı zincirleyen çevrimdışı Burn EXE’si üretir. WiX 7.0.1 proje bazında kullanılır. Çalıştırma, gömülü de-DE/tr-TR transform, çok dilli Burn, upgrade, rollback, repair ve uninstall Phase 14 kabulünde doğrulanır.

Phase 14 kurulum doğrulaması ile Phase 13’ten ertelenen süreli performans ve gerçek Windows uyku/devam sonuçları [üretim kabul matrisinde](../release/production-acceptance.md) izlenir. Nihai yayın için ikisi de tamamlanır.
