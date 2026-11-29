# LocalService ve kurulum test VM’i

Phase 01 LocalService ETW ve Named Pipes VM koşusu kullanıcı kararıyla SKIPPED. Phase 13 kapsamlı Windows sistem entegrasyonunu, Phase 14 installer yaşam döngüsünü doğrular. Her ikisi için geri alınabilir ayrı snapshot kullanılır. Ana işletim sisteminde servis kaydı veya yükseltilmiş işlem yapılmaz.

## Donanım ve Windows

- **Windows minimumu:** 2 vCPU, 4 GB RAM, 64 GB disk, x64, UEFI, Secure Boot ve sanal TPM 2.0. Host CPU sanallaştırmayı ve uygun Windows 11 işlemci gereksinimlerini karşılamalı.
- **WireVanta test önerisi:** 4 vCPU, 8 GB RAM ve en az 80 GB dinamik SSD disk. Phase 13 performans ölçümünde 16 GB RAM ve tanımlı referans yük. Snapshot alanına ek disk ayır.
- Microsoft kaynağından lisanslı Windows 11 x64 Pro veya Enterprise 25H2/26H2 kurulum medyası kullan. Temiz kurulum, yeniden başlatma ve snapshot desteği. 24H2 Enterprise daha sonraki release matrisinde.
- VM içinde biri standart, biri yerel yönetici iki ayrı test hesabı. Yönetici izinli geçici hizmeti kurup kaldırır, standart hesap pipe/UI davranışını sınar. GUI konsolu ve artefact/rapor aktarımı gerekir. Parolalar sohbet veya repo içinde paylaşılmaz.
- Faz 01 için x64 self-contained spike veya bilgisayarla aynı proje kapsamlı SDK, build çıktısı ve sentetik test verisi. Runtime/WPF smoke için WebView2. Phase 14 için gerektiğinde runtime olmayan temiz snapshot. Kurulum ve veri koruma senaryolarında snapshot öncesi referans kayıt alınır.

## Hyper-V veya Oracle VirtualBox

- Hyper-V Gen 2 ve Oracle VirtualBox 7.2 serisi uygun seçenekler. VirtualBox’ta x64 guest, EFI ve TPM 2.0 seç. Secure Boot’u etkinleştir ve guest içinde doğrula. Firmware sanallaştırması ana makinede açık olmalı. Hyper-V ile birlikte çalışan VirtualBox’ın eğitim/fizibilite ölçümlerini ayrı etiketle. Kesin performans kabulünde aynı referans hypervisor ve donanımı kullan.
- VM’i oluştur, Windows ve gerekli güncellemeleri kur, iki test hesabını hazırla. Temiz snapshot al. Build çıktısını kontrollü paylaşım veya ISO ile aktar. Sentetik trafik önce loopback ile üretilir. Ölçüm katmanı gerektirirse iki onaylı VM’i aynı host-only/internal ağa al. Offline installer testinde VM ağını ayır.
- Servis işlemi, VM adı, test süresi ve geri alma yöntemi kullanıcı tarafından onaylandıktan sonra çalıştırılır. Etkileşimli GUI, VM içi yönetici erişimi ve standart kullanıcıyla ayrı oturum sağlanmalıdır. Kabul kanıtı Windows build, servis kimliği, IPC/ETW çıktısı ve cleanup durumunu içerir.

## WireVanta-Test üzerinde Phase 01 için hazırlanmış paket

1. VirtualBox’ta çalışmakta olan `WireVanta-Test` penceresinin optik sürücüsüne `artifacts/feasibility/phase01-vm/WireVanta-Phase01-VM-win-x64.iso` dosyasını tak. ISO, self-contained `EtwProbe` ve `NamedPipeProbe` dizinleri ile `Run-Phase01Vm.ps1` testini içerir. Guest Additions, .NET kurulumu ve internet bağlantısı gerekmez.
2. `WireVantaAdmin` ile **guest Windows içinde** yükseltilmiş Windows PowerShell aç. Ayrı bir etkin yerel standart hesap kullan. Böyle bir hesap henüz yoksa VM’nin Windows Ayarları’ndan bir standart test hesabı oluştur. Parolayı yalnız VM’de açılan Windows kimlik bilgisi penceresine gir.

~~~powershell
$disc = (Get-Volume -FileSystemLabel 'WV_PHASE01').DriveLetter
$standardUser = Read-Host 'VM icindeki yerel standart hesap adi'
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File "${disc}:\Run-Phase01Vm.ps1" -ConfirmVm 'WireVanta-Test' -StandardUser $standardUser
~~~

3. Betik yalnız `WireVantaFeasibilityEtw` ve `WireVantaFeasibilityPipe` geçici LocalService kayıtlarını oluşturur ve kapanışta kaldırır. Son satırdaki `Evidence file` yolundan `Run.txt` dosyasını al ve sonucu paylaş. Betik bir hata verirse oluşmuş kanıtı da paylaş. VM snapshot’ını geri yükleyeceksen kanıtı önce al.

[Microsoft Windows 11 VM gereksinimleri](https://learn.microsoft.com/en-us/windows/whats-new/windows-11-requirements) · [Oracle VirtualBox 7.2 User Guide](https://download.virtualbox.org/virtualbox/7.2.20/UserManual.pdf)
