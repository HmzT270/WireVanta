# WireVanta 1.0.0 Windows x64 yayın adayı

WireVanta gerçek uygulama ve ağ bağdaştırıcısı trafiğini yerel Windows sayaçlarıyla ölçer. Canlı trafik, bağlantı, cihaz, kota, geçmiş ve açıklanabilir sapma ekranları İngilizce, Almanca ve Türkçe kullanılabilir. Uygulamaya özel outbound firewall değişiklikleri Windows onayı ister. Ölçüm geçmişi makinede saklanır.

Çevrimdışı kurulum EXE’si gerekiyorsa Microsoft Edge WebView2 Evergreen x64 Runtime’ı yükler. WebView2 makinede mevcutsa MSI doğrudan çalıştırılabilir. Windows yönetici onayı gerekir. Uygulamayı kullanacak yerel hesabı kurulumdan sonra `WireVanta Readers` grubuna ekleyip yeni bir Windows oturumu açın.

Varsayılan kaldırma ölçüm verilerini korur. Kendi WireVanta ölçüm dosyalarınızı açıkça silmek için kurulum EXE’sini `/uninstall WVPURGE=1` ile veya Windows Installer’ı `/x <MSI> WVPURGE=1` ile çalıştırın. Ortak WebView2 Runtime korunur. Kurulumun sahipliğini doğrulayamadığı grup, kural ve dosyalar korunur.

Dosyaların bütünlüğünü `SHA256SUMS.txt` ile doğrulayın. `WireVanta.Desktop.exe` ve `WireVanta.Service.exe` kurulu kopyaların doğrulama eşleridir. Uygulama kurulumla gelen çalışma zamanı ve diğer dosyalarla çalışır.

**Üretim yayını BLOCKED.** Windows VM’de MSI/Burn kurulumu, repair, yükseltme, rollback ve keep/purge doğrulandı. WebView2 bulunmayan Windows kurulumu, SmartScreen, resmi 30 dakika normal yük, 24 saat kesintisiz soak ve gerçek Windows uyku/devam yayın kabulünde açıktır. Uygulama EXE’leri, MSI ve Burn EXE imzasızdır. Paketli Microsoft WebView2 yükleyicisinin imzası doğrulanmıştır.
