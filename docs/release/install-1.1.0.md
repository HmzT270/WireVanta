# WireVanta 1.1.0 kurulum ve kaldırma

## Paketler

| Dosya | Ne zaman kullanılır |
|---|---|
| `WireVanta-Setup-1.1.0-win-x64.exe` | Önerilen kurulum. Windows 11 x64. WebView2 Runtime'ı çevrimdışı içerir. |
| `WireVanta-1.1.0-win-x64.msi` | WebView2 Runtime zaten kurulu olan sistemler ve yönetilen dağıtım. |
| `SHA256SUMS.txt` | Her dosyanın SHA-256 değeri. |
| `wirevanta.cdx.json` | CycloneDX SBOM. |
| `THIRD-PARTY-NOTICES.md` | Üçüncü taraf lisans bildirimleri. |

## İmzasız dağıtım ve SmartScreen

WireVanta 1.1.0 paketleri ve uygulama dosyaları **Authenticode ile imzalanmamıştır**. Kod imzalama sertifikası kullanılmadı.

Bunun sonuçları:

- İnternetten indirilen dosyada Windows SmartScreen "Windows bilgisayarınızı korudu" uyarısı gösterebilir. Yayımcı "Bilinmeyen yayımcı" görünür.
- UAC penceresinde yayımcı adı yerine "Bilinmeyen yayımcı" yazar.
- Dosyanın kaynağını doğrulamanın tek yolu aşağıdaki hash kontrolüdür. Hash eşleşmiyorsa dosyayı çalıştırmayın.

Kurmadan önce PowerShell'de hash'i kontrol edin:

```powershell
Get-FileHash .\WireVanta-Setup-1.1.0-win-x64.exe -Algorithm SHA256
```

Çıkan değer `SHA256SUMS.txt` içindeki satırla birebir aynı olmalıdır. Aynıysa SmartScreen uyarısında "Ek bilgi" ve ardından "Yine de çalıştır" seçilebilir.

## Kurulum

1. Hash'i doğrulayın.
2. `WireVanta-Setup-1.1.0-win-x64.exe` dosyasını çalıştırın ve yönetici UAC onayı verin.
3. Kurulum, `WireVanta` Windows hizmetini LocalService hesabıyla başlatır ve Başlat menüsüne WireVanta kısayolunu ekler.
4. Ölçüm verisini görmek için Windows hesabınızın `WireVanta Readers` grubunda olması gerekir. Uygulama standart kullanıcı için erişim isteği sunar, ayrı bir yönetici UAC ile onaylar.
5. Gruba yeni eklendiyseniz Windows oturumunu kapatıp yeniden açın. Oturum yenilenmeden Desktop hizmete bağlanamaz.

MSI ile sessiz kurulum: `msiexec /i WireVanta-1.1.0-win-x64.msi /qn`

## Yükseltme

- **1.0.0'dan 1.1.0'a:** Burn EXE veya MSI'ı çalıştırın. Ölçüm verisi ve ayarlar korunur. Yükseltmeden önce veri klasörünü yedeklemeniz önerilir.
- **1.1.0'ın farklı bir derlemesinden:** Aynı sürüm numarasında yerinde yeniden kurulum dosyaları güncellemez. Önce veriyi koruyarak kaldırın, sonra yeni paketi kurun. Kaldırma `WireVanta Readers` grubunu siler, kurulum grubu yeniden oluşturur. Üyeleri yeniden ekleyin, sonra oturumu yeniden açın.

## Kaldırma

- **Veri korunur (varsayılan):** Ayarlar > Uygulamalar > Yüklü uygulamalar > WireVanta > Kaldır. Komut satırından: `WireVanta-Setup-1.1.0-win-x64.exe /uninstall`
- **Veri de silinir:** `WireVanta-Setup-1.1.0-win-x64.exe /uninstall WVPURGE=1` veya `msiexec /x WireVanta-1.1.0-win-x64.msi WVPURGE=1`. Bu yalnız sahipliği doğrulanan WireVanta verilerini, kurallarını ve grubunu kaldırır. Paylaşılan WebView2 Runtime kalır.

## Doğrulanmamış maddeler

Aşağıdaki kabuller bu sürüm için tamamlanmadı. Bu maddeler test edilmiş sayılmaz:

- Gerçek Windows uyku/devam sonrası ölçüm sürekliliği doğrulanmadı.
- Hyper-V sanal ağında UDP sıra sayaçları sapma gösterdi. Gerçek ağ kartında UDP sırası, fiziksel ağ kartı doğruluğu ve bağımsız eş bilgisayarla ölçüm yapılmadı.
- VPN bağlantısıyla ölçüm bu aday için yeniden test edilmedi. Güvenlik duvarı GPO kısıtlaması ve Readers dışı kullanıcı yalıtımı bu adayda test edildi.
- WebView2 Runtime bulunmayan temiz Windows'ta çevrimdışı kurulum, %200 DPI, gerçek 4K ekran ve ekran okuyucu erişilebilirliği doğrulanmadı.
- Paketler imzasızdır, SmartScreen uyarısı beklenir.

Ayrıntılı ölçümler ve durumlar: [Phase 19 raporu](../roadmap/reports/phase-19-report.md), [Tamamlama matrisi](../roadmap/completion-matrix.md).
