# WireVanta 1.1.1 kurulum ve kaldırma

## Paketler

| Dosya | Ne zaman kullanılır |
|---|---|
| `WireVanta-Setup-1.1.1-win-x64.exe` | Önerilen kurulum. Windows 11 x64. WebView2 Runtime'ı çevrimdışı içerir. |
| `WireVanta-1.1.1-win-x64.msi` | WebView2 Runtime zaten kurulu olan sistemler ve yönetilen dağıtım. |
| `SHA256SUMS.txt` | Her dosyanın SHA-256 değeri. |
| `wirevanta.cdx.json` | CycloneDX SBOM. |
| `THIRD-PARTY-NOTICES.md` | Üçüncü taraf lisans bildirimleri. |

## İmzasız dağıtım ve SmartScreen

WireVanta 1.1.1 paketleri ve uygulama dosyaları **Authenticode ile imzalanmamıştır**. Kod imzalama sertifikası kullanılmadı.

Bunun sonuçları:

- Edge indirme sonunda "yaygın olarak indirilen bir dosya değil" uyarısı gösterir. Dosyayı tutmak için "Sakla", ardından "Yine de sakla" seçilir.
- Windows SmartScreen dosya açılırken "Windows kişisel bilgisayarınızı korudu" penceresini gösterebilir. Yayımcı "Bilinmeyen yayıncı" görünür. Edge'de "Yine de sakla" seçildiyse bu ikinci pencere çıkmayabilir.
- UAC penceresinde yayıncı "Bilinmiyor" görünür.
- Dosyanın kaynağını doğrulamanın tek yolu aşağıdaki hash kontrolüdür. Hash eşleşmiyorsa dosyayı çalıştırmayın.

Kurmadan önce PowerShell'de hash'i kontrol edin:

```powershell
Get-FileHash .\WireVanta-Setup-1.1.1-win-x64.exe -Algorithm SHA256
```

Çıkan değer `SHA256SUMS.txt` içindeki satırla birebir aynı olmalıdır. Aynıysa SmartScreen uyarısında "Ek bilgi" ve ardından "Yine de çalıştır" seçilebilir.

## Kurulum

1. Hash'i doğrulayın.
2. `WireVanta-Setup-1.1.1-win-x64.exe` dosyasını çalıştırın ve yönetici UAC onayı verin.
3. Kurulum, `WireVanta` Windows hizmetini LocalService hesabıyla başlatır ve Başlat menüsüne WireVanta kısayolunu ekler.
4. Ölçüm verisini görmek için Windows hesabınızın `WireVanta Readers` grubunda olması gerekir. Uygulama standart kullanıcı için erişim isteği sunar, ayrı bir yönetici UAC ile onaylar.
5. Gruba yeni eklendiyseniz Windows oturumunu kapatıp yeniden açın. Oturum yenilenmeden Desktop hizmete bağlanamaz.

MSI ile sessiz kurulum: `msiexec /i WireVanta-1.1.1-win-x64.msi /qn`

## Yükseltme

- **1.1.0 veya 1.0.0'dan 1.1.1'e:** Burn EXE veya MSI'ı çalıştırın. Ölçüm verisi, ayarlar ve `WireVanta Readers` üyeleri korunur. Yükseltmeden önce veri klasörünü yedeklemeniz önerilir.
- **1.1.1'in farklı bir derlemesinden:** Aynı sürüm numarasında yerinde yeniden kurulum dosyaları güncellemez. Önce veriyi koruyarak kaldırın, sonra yeni paketi kurun. Kaldırma `WireVanta Readers` grubunu siler, kurulum grubu yeniden oluşturur. Üyeleri yeniden ekleyin, sonra oturumu yeniden açın.

## Kaldırma

- **Veri korunur (varsayılan):** Ayarlar > Uygulamalar > Yüklü uygulamalar > WireVanta > Kaldır. Komut satırından: `WireVanta-Setup-1.1.1-win-x64.exe /uninstall`
- **Veri de silinir:** `WireVanta-Setup-1.1.1-win-x64.exe /uninstall WVPURGE=1` veya `msiexec /x WireVanta-1.1.1-win-x64.msi WVPURGE=1`. Bu yalnız sahipliği doğrulanan WireVanta verilerini, kurallarını ve grubunu kaldırır. Paylaşılan WebView2 Runtime kalır.

## Rapor ve günlük dosyaları

- Raporlar sayfası CSV veya JSON dosyası kaydeder. CSV, UTF-8 işaretiyle başlar ve Excel'de Türkçe, İngilizce ve Almanca harflerle açılır.
- Seçilen klasöre yazılamıyorsa uygulama bunu bildirir ve yarım dosya bırakmaz.
- Hizmet günlükleri `C:\ProgramData\WireVanta\Logs` klasöründedir. En çok on dosya ve toplam 100 MiB tutulur. Klasörü yalnız yöneticiler ve hizmet hesabı okuyabilir.

## Doğrulanmamış maddeler ve bilinen sınırlar

Bu maddeler test edilmiş sayılmaz:

- **Yüksek yükte TCP yeniden iletimi.** 900 sn koşularda WireVanta bütün baytları doğru saydı ve kayıp vermedi. Kabul kuralı test bağlantısında sıfır yeniden iletim ister. Sanal test ağında gönderimde 21.720 bayt, alımda 38 MB yeniden gönderildi. Proje sahibi bu şartı sanal laboratuvar için kapsam istisnası yaptı, gerçek kabloda doğrulanmadı. Alım koşusunda ayrıca 96 bayt kaynağı bilinmeyen Unknown trafik sayıldı.
- **Native 4K monitör.** Gerçek 4K ekranda denenmedi, proje sahibinin kararıyla kabulün dışında. Sanal 3840×2160 görüntü denendi.
- **İkinci fiziksel bilgisayar.** Ağ ölçümleri fiziksel Windows ile sanal eşler arasında yapıldı.
- **VPN kapsamı.** WireGuard üzerinde IPv4 trafiği doğrulandı. Kurumsal VPN istemcileri denenmedi.
- **Bir saatten uzun kesintisiz çalışma.** En uzun geçerli koşu 3.600 sn. Günlük sınırı hızlandırılmış testle doğrulandı, uzun süreli çalışmayla değil.
- **Kod imzası.** Paketler imzasızdır, SmartScreen uyarısı beklenir.

1.1.1 ile düzeltilen kusurlar: [1.1.1 sürüm notları](release-notes-1.1.1.md). Ayrıntılı ölçümler ve durumlar: [Proje kapanış raporu](../roadmap/reports/project-closure-report.md), [Phase 19 raporu](../roadmap/reports/phase-19-report.md), [Tamamlama matrisi](../roadmap/completion-matrix.md).
