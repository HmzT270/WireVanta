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

## WireVanta-Test üzerinde Phase 13

1. `artifacts/phase13-vm/WireVanta-Phase13-VM-r8-win-x64.iso` dosyasını **WireVanta-Test** optik sürücüsüne tak. Paket .NET runtime içerir.
2. Windows masaüstüne **standart yerel hesapla** oturum aç. Aynı masaüstünde Windows PowerShell’i **Yönetici olarak çalıştır** seçeneğiyle aç ve UAC’de `WireVantaAdmin` kimliğini kullan. Betik istediğinde standart hesabın parolasını Windows kimlik bilgisi penceresine gir.

```powershell
$disc = (Get-Volume -FileSystemLabel 'WV_PHASE13_R8').DriveLetter
$standard = Read-Host 'VM icindeki standart yerel hesap adi'
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File "${disc}:\Run-Phase13Vm.ps1" -ConfirmVm 'WireVanta-Test' -StandardUser $standard
```

3. Betiğin son satırında yazdığı, `Package=Phase13-r8` ile başlayan `Run.txt` dosyasını paylaş. Betik geçici hizmeti, ETW oturumunu, Readers grubunu ve geçici ürün dizinlerini temizler. Başarısız koşunun raporu da kabul kaydına eklenir.

Varsayılan koşu LocalService kimliği, NonReader/Reader erişimi, sıfır backend TCP dinleyicisi, ETW aboneliği ile Windows sağlayıcı okuması ve dört çift yönlü loopback vakasını doğrular. Ardından 12 göndericili burst 10 kez çalışır. `Run.txt` kayıtlı Windows manifestini, gerçek olay biçimi toplamlarını, her turun PID düzeyinde Winsock/ETW baytlarını ve test PID’leri için ret veya doğrulanmış geç atıf ayrıntılarını içerir. Geç TCP atfı IPv4 ve IPv6 için ayrı kabul sonucudur. Firewall, iki hesaplı UAC ve tray restart için r5 kanıtı geçerlidir. Bu adımların yeniden çalıştırılması gerekirse komuta `-RepeatInteractiveChecks` eklenir. Loopback dışı trafik, GPO, VPN/uyku ve 16 GB referans performans ile soak ayrı koşulardır. Installer yaşam döngüsü Phase 14’tedir.

### r8 kapanış kontrolleri

Kayıtlı manifesti tek başına doğrulamak için `Test-EtwManifest.ps1` dosyasını VM’ye kopyala ve Windows PowerShell 5.1’de çalıştır. Bu adım için yönetici hesabı, WireVanta hizmeti veya trafik yükü gerekmez.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Test-EtwManifest.ps1
```

Birleşik koşu için mevcut r8 ISO’yu tak ve `artifacts/phase13-vm/WireVanta-Phase13-FollowUp.zip` içeriğini VM’de bir klasöre çıkar. Standart hesabın masaüstünde `WireVantaAdmin` ile yükseltilmiş Windows PowerShell’i aç ve o klasörden çalıştır. Varsayılan `-Gpo Allowed`, Windows’un etkin yerel kural yazım durumu ile ürünün salt okunur RPC görünümünü karşılaştırır. İlave seçenekler hazır vakaları aynı geçici hizmet koşusuna ekler.

```powershell
$disc = (Get-Volume -FileSystemLabel 'WV_PHASE13_R8').DriveLetter
$standard = Read-Host 'VM standard local account'
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Run-Phase13Vm.ps1 -ConfirmVm 'WireVanta-Test' -StandardUser $standard -R8PayloadRoot "${disc}:\"
```

Ek paket, r8 manifestinin SHA-256 özetini ve listedeki orijinal yük dosyalarını doğrular. Servis, Desktop ve .NET runtime aynı r8 dosyalarından kopyalanır. Yalnız test aracının DLL’i ek paketten gelir. r8 loopback ve r5 etkileşimli Firewall/UAC/tepsi kanıtı yeniden kullanılır. Koşu sonunda `Run.txt`, varsa süreç CSV’leri ve `Client` altındaki ölçüm dosyaları birlikte alınır.

- **Loopback dışı IPv4/IPv6.** İzole ağda ayrı onaylı Windows eşinde r8 ISO’ya ve aynı ek pakete erişim sağla. Her mevcut aile için eşte `Start-Phase13Peer.ps1 -R8PayloadRoot <ISO-kökü> -BindAddress <eş-IP> -WireVantaTestAddress <VM-IP>` çalıştır. Koordinatöre `-Peer4 <eş-IPv4>` ve `-Peer6 <eş-IPv6>` ekle. Varsayılan aynı TCP ve UDP portu 47170. Eş yalnız belirtilen VM adresinden gelen sabit boyutlu testlere cevap verir ve her ailede bir TCP/UDP çifti tamamlanınca çıkar. Eş konsolundaki socket byte toplamlarını da kaydet. VM’nin kendi adresi, loopback ve hazır olmayan aile bağımsız kabulü karşılamaz.
- **VPN.** Önceden yapılandırılmış onaylı tünel ve tünel üzerinden erişilen ayrı eş gerekir. `-VpnInterfaceIndex <indeks>` ile aynı eş seçeneklerini ver. Betik bağlantı ve ayrılma sırasında kısa istem gösterir, etkin rotayı doğrular ve peer ile gerçek TCP/UDP ile Named Pipe sağlığını kaydeder.
- **Uyku/devam.** Gerçek Windows uyku desteği varsa `-CheckSleep` ekle. Betik uyku öncesi ve sonrası sayaç örnekleri ile Windows System olay çiftini arar. Start menüsünden uyut ve uyandır. VirtualBox duraklatma uyku kanıtı değildir.
- **GPO.** `-Gpo Restricted` ayrı, önceden yapılandırılmış snapshot’ta çalıştırılır. Windows COM GPO override durumu, etkili profiller, standart kullanıcıya reddedilen hazırlık çağrısı ve aktif/kalıcı kural okuması beraber kaydedilir. Ek paket politika ayarlarını yönetmez.
- **Referans ve soak.** `-Reference` için 4+ vCPU, en az 16 GB RAM ve doğrulanabilir SSD gerekir. Süreler kesintisiz 10 dk idle, 30 dk normal, 24 saat soak. Normal ve soak yükü her 30 saniyede dört socket aktarımıyla 589.824 bayt. Betik hizmet CPU’sunu tüm vCPU’lara göre hesaplar, private working set’i süreç sayaçlarından alır, SQLite/WAL büyüklüğü ile ETW kaybını kaydeder. Ayrı Dashboard koşusu gerçek WebView2’de Traffic’ten Overview’a 20 sıcak gezinmeyi ölçer. Her ölçümde servis hazır ve bağdaştırıcı görünür olmalıdır.

### VirtualBox otomasyonu

v1.1.0 için soak süresi 3.600 sn'dir ve uzun koşular Phase 19'da kapandı. 3 Aralık 2026 kararıyla resmi 30 dakika normal, 24 saat soak ve gerçek Windows uyku/devam [yayın öncesi nihai kabule](../release/production-acceptance.md) taşındı. Aşağıdaki uzun koşu komutları başvuru için korunuyor. Mevcut VirtualBox ortamında yeni uzun koşu başlatılmaz.

[Invoke-Phase13Lab.ps1](../../tools/diagnostics/system-acceptance/Invoke-Phase13Lab.ps1) GuestControl ile iki izinli VM’yi sorgular ve önceki altı Run.txt dosyasını standart hesabın mevcut ACL’siyle alır. Windows yönetici hesabının GuestControl belirteci filtreli olabilir. Test VM’de GuestControl, geçici bir dosyayı oturum açmış standart hesapla çalıştıran tek seferlik Windows görevini başlatır. Dosya, sabit test girişinin SHA-256 özetini doğrular ve Windows’tan etkileşimli UAC ister. İşçi yönetici belirtecini doğrulayınca [konak izleyicisi](../../tools/diagnostics/system-acceptance/Watch-Phase13Lab.ps1) kimliği DPAPI kasasından geçici oturuma alır. Kanıt toplama ayrı bir geçici oturum kullanır. Ham dosyalar ve ilerleme kayıtları `%LOCALAPPDATA%\WireVanta\Phase13` altında erişim kısıtlı tutulur.

Birleşik `AllRemaining` koşusu mevcut r8 ISO ve FollowUp ZIP değerlerini SHA-256 ile doğrular. Host yalnız geçici VirtualBox paylaşımı açar. Yönetici betiği çalıştırmadan önce kopyalanan her dosyanın bütünlüğünü doğrular. VPN önce ayrı ve izole iki VM’de iki bağlantı turu yapar. WireGuard paket, tünel ve kuralları sahipliklerine göre kaldırılır. Ardından Test VM’de yalnız firewall kural birleştirmesini etkileyen yerel GPO vakası ve doğrulanmış baseline üzerinde referans ölçümü çalışır. Yük döngüsü her dört socket aktarımında gönderici PID’lerini ve alıcı ETW baytlarını karşılaştırır. Süre boyunca işlem kimlikleri, handle, bellek, CPU ve SQLite/WAL örnekleri kayda girer.

WireVanta-Test’te `powercfg /a` gerçek uyku durumlarının desteklenmediğini bildirdi. Bu vaka için Windows uyku/devam olaylarını üretebilen ayrı test ortamı gerekir.

Önceki GPO kabulü geçerliyse otomasyonda `-Workload VpnReference` kullanılır. `scripts/build/build-phase13-vm.ps1 -ReferenceUpdate`, doğrulanmış r8 ISO’yu koruyarak `artifacts/phase13-vm/reference-update/` altında güncel Desktop, servis çalışma zamanı yapılandırması ve kabul aracı dosyalarını üretir. Başlatıcı bütün dosyaları SHA-256 ile doğrular. VPN’in iki turu ve her iki VM’nin temizliği sonrası 5 dakika idle ve 2 dakika yük ön doğrulaması çalışır. İkisi geçerse yeni servis koşusunda resmi süreler başlar. `Host-disk.csv` host sürücüsünün boş alanını kaydeder. `Run.txt`, istemci çıktıları, süreç CSV’leri ve mevcut servis ile Windows olay logları son toplamada dosya başına SHA-256 ile korunur.

Ön doğrulama ve VPN kanıtı varsa `-Workload Reference` yalnız Test VM’de resmi referans aşamalarını çalıştırır. `-Workload Dashboard` yalnız gerçek WebView2 p95 ölçümünü çalıştırır. Her iki mod da önceki VPN ve GPO vakalarını korur. Resmi süreli ölçümde 15 saniyeyi aşan UTC veya monotonik örnekleme boşluğu varsa koşu reddedilir. `Host-disk.csv` ayrıca fiziksel RAM, commit ve page-in sayaçlarını içerir. `Host-hypervisor.txt` koşu sırasında VirtualBox günlüğüne eklenen heartbeat ve durum olaylarını kaydeder.

Resmi idle kanıtı mevcutsa `-Workload ReferenceRemaining` sekiz dakika kısa yük doğrulamasından sonra yalnız resmi normal yükü çalıştırır. Soak, normal yük geçtiğinde başlar. Süreç örnekleri monotonik başlangıçtan itibaren sabit 10 saniyelik zaman noktalarına bağlanır. Süreç CSV’si gerçek UTC ve çalışma süresini, zamanlayıcı gecikmesini, toplama ve yazım sürelerini ve örnekleyicinin GC sayaçlarını saklar. Ayrı Named Pipe ve trafik kanıtları da doğrulanır.

VirtualBox günlüğü bir VM sıfırlaması veya kapanışı kaydetmiş ve misafir çıkış işareti üretememişse `-Action CollectRun -AfterVmInterruption` mevcut rapor, CSV ve tanılama dosyalarını toplar. Kesinti sonrası geçici WebView2 profilini arşivlemez. Testin kabulü için eksik süre tamamlanmış sayılmaz. Kalan geçici hizmet ve test yolları, VM’de standart masaüstü oturumu açıldıktan ve Windows yükseltilmiş işçiyi onayladıktan sonra sahiplik kontrolüyle temizlenir.

Sekiz dakikalık ön doğrulama geçmiş ve örnekleyici hash’i aynıysa `-Workload ResumeNormal` doğrudan 30 dakika normal yükü başlatır. Soak yalnız normal yük geçerse çalışır. Konak izleyicisi ölçüm sırasında bir VirtualBox sıfırlaması veya kapanışı kaydederse kesilmiş kanıtı kurtarmayı dener ve başarısız çıkış verir.
