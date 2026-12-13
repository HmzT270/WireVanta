# Phase 19 · UDP teslim ve ölçüm kaybının ayrıştırılması

14 Aralık 2026. Bu inceleme [Peer-02 koşularının](phase-19-peer02.md) ve [ürünsüz kararlılık kontrollerinin](phase-19-report.md) yerel makbuzlarını kullanır. Kurulu testlerde aday `27309db` idi. Yeni kabul koşusu yapılmadı, önceki kararlar değişmedi.

## Test → Peer-02 teslimi

**15 ve 24 numaralı UDP4 koşularında gönderim atfı tam, uçlar arası teslim eksik.** Bu iki denemedeki eksik veri sırasıyla 360.000 ve 253.952 bayt. WireVanta'nın ölçtüğü gönderim 2.831.422.872 ve 3.145.728.072 bayt. İkisi de bağımsız gönderici verisi ve üç adet 24 baytlık bitiş datagramının toplamıyla eşleşiyor. İki pencerede ETW, FIFO, yaşam döngüsü ve kalıcılık kaybı artmadı. Bu gözlem kısa yükler arasındaki 6.816 FIFO reddini açıklamıyor.

Tabloda veri ve eksik sütunları uygulama datagramı sayısıdır. Son dört sütun iki konukta başlangıç ve bitiş arasında ölçülen sayaç artışlarıdır. UDP sayaçları ilgili IP ailesindeki diğer trafiği, NIC sayaçları kartın tüm tek hedefli paketlerini de sayabilir. Her uç kendi penceresini kullanır. Kontrol datagramları sayaçlara dahildir. Büyük bir datagram birden çok IP parçasına ayrılabilir.

| Koşu | Veri | Eksik | Gönderici UDP çıkışı | Gönderici NIC çıkışı | Alıcı NIC girişi | Alıcı UDP girişi |
|---|---:|---:|---:|---:|---:|---:|
| Ürünsüz UDP6 soğuk, 5 sn | 43.615 | 15 | 43.618 | 43.604 | 43.604 | 43.603 |
| Ürünsüz UDP6 hazır, 5 sn | 43.680 | 0 | 43.683 | 43.683 | 43.683 | 43.683 |
| 15 · UDP4, 1.200 bayt | 2.359.519 | 300 | 2.359.528 | 2.359.534 | 2.359.234 | 2.359.225 |
| 24 · UDP4, 8.192 bayt | 384.000 | 31 | 384.007 | 2.304.011 | 2.303.830 | 383.980 |
| 27 · UDP6, 8.192 bayt | 384.000 | 0 | 384.003 | 2.304.015 | 2.304.015 | 384.003 |
| UDP6 kısa, 8.192 bayt | 15.392 | 48 | 15.395 | 92.355 | 92.070 | 15.347 |
| UDP6 kısa, 1.400 bayt | 71.815 | 305 | 71.818 | 71.819 | 71.514 | 71.513 |

- **Soğuk başlangıç.** İlk 15 sıra numarası (0–14) eksik. İki komşu kaydı da yoktan Reachable durumuna geçti. NIC çıkışı ve girişi aynı. Gönderici UDP çıkışı, NIC çıkışından 14 fazla. Hazır tekrarda dört sayaç eşit. Bu desen NDP sırasında gönderici tarafında bekleyen paketlerle uyumlu. NS/NA zamanları ve paket kayıtları bulunmadığından NDP kesin neden sayılamaz. Bu kısa deney 300 sn düşük hız kabulünü kapatmaz.
- **Çalışan akış.** 15 numarada ilk 32 eksik sıra 1.712.196–1.712.227. Göndericinin monoton 210–220 sn aralığına denk geliyor. Kaydedilen NIC farkı 300. Kısa UDP6 1.400 bayt deneyinde ilk eksik sıra 7.854 ve NIC farkı 305. İki denemede de fark teslim kaybı adediyle aynı. Sayaçlar kaybın iki sanal kart arasında araştırılmasını destekliyor. Tek başına alıcı uygulamasının yavaş okuması NIC farkını açıklamıyor.
- **Büyük yük.** 24 numarada eksik 31 sıra tek blok (347.361–347.391), göndericide 270,053–280,053 sn aralığında. NIC farkı 181. Kısa UDP6 8.192 bayt denemesinde ilk eksik sıra 1.820 ve NIC farkı 285. Tam teslimli 27 numarada iki NIC de veri datagramı başına yaklaşık altı paket saydı. Tek bir parçanın eksikliği tüm datagramın teslimini engelleyebilir. Bu nedenle NIC farkı doğrudan datagram sayısına çevrilemez.
- **Zamanlama ve tamponlar.** 24 numaranın kayıp aralığını çevreleyen gönderici UTC işaretleri 19:32:16,322–19:32:26,030 iken alıcıda karşılık gelen bayt aralığı 19:31:59,956–19:32:09,959. İki UTC eksenini birleştirerek milisaniye düzeyinde nedensellik kurulamaz. 15 ve 24 numaralarda eşin en uzun canlılık aralıkları 458 ve 466 ms. Yedi satırda iki uçtaki UDP hata ve ıskarta ile NIC hata ve ıskarta sayaçları artmadı. Ölçüm kodu 4 MiB alım tamponu istiyor. Fiilî tampon doluluğu, yeniden birleştirme kaybı ve sanal anahtarın paket bazlı sayaçları kaydedilmedi. Bir tampon taşması veya VirtualBox zamanlayıcı gecikmesi kanıtlanmış değil.

## Yerel doğrulama

Depo kökünde PowerShell ile çalıştırılır. Yalnız yerel dosyaları okur. Ham kanıtlar Git dışında tutulduğu için özgün ölçüm dizini gerekir. Önce raporlardaki SHA-256 değerlerini ve manifestlerin her girdisini denetler. Ardından teslim makbuzunu, sıra kaybı ile bayt farkının tutarlılığını ve sayaç artışlarını kontrol eder. Çıktı tablodaki sütun sırasını izler.

```powershell
$ErrorActionPreference='Stop'
$root='artifacts/phase19-peer02-acceptance'
$report=(Get-Content docs/roadmap/reports/phase-19-peer02.md,docs/roadmap/reports/phase-19-report.md -Raw -Encoding UTF8) -join ' '
function Check-Manifest($dir,$manifest) {
    $hash=(Get-FileHash -LiteralPath "$dir/$manifest").Hash
    if (!$report.Contains($hash)) {throw 'Manifest raporda yok'}
    foreach($row in Get-Content -LiteralPath "$dir/$manifest") {
        $sha,$path=$row -split '  ',2
        if ($path -notmatch '^(IPv[46]-(Test|Peer)/)?[a-zA-Z0-9_-][a-zA-Z0-9._-]*$' -or
            (Get-FileHash -LiteralPath "$dir/$path").Hash -ne $sha) {throw 'Dosya uyuşmuyor'}
    }
}
function Delta($lines,$key) {
    $v=@(foreach($line in $lines) {
        if($line -match "^BOUNDARY (start|end) .*\b$key=(\d+)") {[long]$Matches[2]}
    })
    if($v.Count -ne 2) {throw 'Eksik sayaç'}
    $v[1]-$v[0]
}
function Compare-Delivery($name,$dir,$tx='sender.out',$rx='receiver.out') {
    $s=Get-Content -LiteralPath "$dir/$tx"
    $r=Get-Content -LiteralPath "$dir/$rx"
    if(($s -join ' ') -notmatch 'SocketSent=(\d+) .*?Datagrams=(\d+) ControlBytes=72') {throw 'Eksik gönderim'}
    $sent=[long]$Matches[1]; $count=[long]$Matches[2]
    if(($r -join ' ') -notmatch 'UDP Expected=(\d+) Unique=(\d+) Missing=(\d+) Duplicate=0 Reordered=0') {throw 'Teslim kaydı'}
    $missing=[long]$Matches[3]
    if($count -ne [long]$Matches[1] -or $count-[long]$Matches[2] -ne $missing -or
       ($r -join ' ') -notmatch 'PeerSocketReceived=(\d+)' -or
       ($sent-[long]$Matches[1]) -ne ($sent/$count)*$missing) {throw 'Bayt veya adet farkı'}
    foreach ($key in 'udpNoPort','udpErr','nicRxDiscard','nicRxErr','nicTxDiscard','nicTxErr') {
        if((Delta $s $key) -ne 0 -or (Delta $r $key) -ne 0) {throw "Sayaç değişti $key"}
    }
    "$name | $count | $missing | $(Delta $s udpTx) | $(Delta $s nicUcastTx) | $(Delta $r nicUcastRx) | $(Delta $r udpRx)"
}
foreach($kind in 'Cold','Prepared') {
    $dir=(Get-Item "$root/gate-Udp$kind-*").FullName
    Check-Manifest $dir 'evidence.sha256'
    Compare-Delivery $kind $dir
}
$runs=Get-Content "$root/results.ndjson" -Encoding UTF8 | ForEach-Object {$_ | ConvertFrom-Json}
foreach($n in 15,24,27) {
    $run=$runs[$n-1]
    if($run.id -notmatch '^UDP-IPv[46]-Test-10-[0-9a-f]{32}$'){throw 'Profil'}
    $dir="$root/profiles/evidence/$($run.id)"
    Check-Manifest $dir 'evidence.sha256'
    Compare-Delivery $n $dir
}
foreach($d in Get-Item "$root/udp-burst-*") {
    Check-Manifest $d.FullName 'bursts.sha256'
    Compare-Delivery 'IPv6' "$($d.FullName)/IPv6-Test" 'send.out' 'receive.out'
}
```
