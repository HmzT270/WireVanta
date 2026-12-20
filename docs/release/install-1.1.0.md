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

- Edge indirme sonunda "yaygın olarak indirilen bir dosya değil" uyarısı gösterir. Dosyayı tutmak için "Sakla", ardından "Yine de sakla" seçilir.
- Windows SmartScreen dosya açılırken "Windows kişisel bilgisayarınızı korudu" penceresini gösterebilir. Yayımcı "Bilinmeyen yayıncı" görünür. Edge'de "Yine de sakla" seçildiyse bu ikinci pencere çıkmayabilir.
- UAC penceresinde yayıncı "Bilinmiyor" görünür.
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

## Doğrulanmamış maddeler ve bilinen kusurlar

Bu maddeler test edilmiş sayılmaz:

- **Native 4K monitör.** Gerçek 4K ekranda denenmedi, proje sahibinin kararıyla 1.1.0 kabulünün dışında. Sanal 3840×2160 görüntü ve %200 ölçek denendi.
- **İkinci fiziksel bilgisayar.** Ağ ölçümleri fiziksel Windows ile sanal eşler arasında yapıldı.
- **VPN kapsamı.** WireGuard üzerinde IPv4 trafiği doğrulandı. Kurumsal VPN istemcileri denenmedi.
- **Rapor dosyası.** Raporlar sayfasından dosyaya yazma kurulu 1.1.0'da ayrıca denenmedi.
- **24 saatlik kesintisiz çalışma.** En uzun geçerli koşu 3.600 sn. Proje sahibinin kararıyla 1.1.0 için bu süre yeterlidir.
- **1.193 MiB/s gönderimde TCP kararı.** 900 sn koşuda WireVanta bütün baytları doğru saydı, ancak ağdaki TCP yeniden iletimlerinin kaynağı ayrıştırılamadı.
- **Kod imzası.** Paketler imzasızdır, SmartScreen uyarısı beklenir.

Bilinen görsel kusurlar, işlevi etkilemez:

- Genel bakış ve Raporlar sayfalarında bağdaştırıcı seçim kutusu "Ağ bağdaştırıcısı seç" yazısının sonunu kesiyor.
- Analiz tablosunda çok büyük sapma puanları iki satıra bölünüyor.

## Doğrulananlar

- WebView2 Runtime bulunmayan Windows 11'de ağsız kurulum, yükseltme, onarım ve kaldırma.
- Yalnız klavyeyle ve Narrator ile gezinme, Windows temasının canlı takibi, 2560×1440 monitörde 17 sayfa.
- 2.243 bağlantılık tabloda arama sonucu p95 7,7 ms'de, canlı güncelleme p95 7,5 ms'de görüntülendi.
- TCP ve UDP, IPv4 ve IPv6 ölçüm doğruluğu. UDP sırası Hyper-V sanal ağında sapma gösterdi. Nedeni bu ağın alım yolu, aynı test VirtualBox ağında sapmasız geçti.
- 3.600 sn kesintisiz koşu, 900 sn yüksek yük, uyku/devam, WireGuard VPN, güvenlik duvarı GPO kısıtlaması ve kullanıcı yalıtımı. Bu altı sonuç önceki adayda ölçüldü, hizmet kodu değişmediği için geçerlidir.

Ayrıntılı ölçümler ve durumlar: [Phase 19 raporu](../roadmap/reports/phase-19-report.md), [Tamamlama matrisi](../roadmap/completion-matrix.md).
