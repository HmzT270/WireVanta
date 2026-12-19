# Güvenlik modeli

Tehditler yerel yetkisiz süreç, pipe/bridge sahteciliği, yetki yükseltme, dosya erişimi, yanlış firewall kuralı ve installer tedarik zinciri. Girişler Windows ACL ve token ile sınırlandırılır. Production named pipe yalnız yerel, SCM ile servis kimliği, çağrı bazlı yetkilendirme. WebView2 yerel origin ve mesaj doğrulaması, host object ve harici navigasyon kapalı. Desktop ve Reader DB dizinine doğrudan erişemez.

Yükseltilmiş native işlem requester ve approver SID, aynı Windows oturumu, değişmez izinli parametre, tek kullanımlık token, kısa süre, replay/iptal kontrolü ve bağımsız sonuç doğrulaması gerektirir. Raw token ve kimlik bilgisi loglanmaz. Üretim ve fixture davranışı ayrı test edilir. Dış kullanıcı verisi gönderilmez. [Ayrıntılı model](../roadmap/master-plan.md#host-ipc-bridge-ve-ayrıcalık).

Firewall işlemi giden uygulama engeliyle sınırlıdır. Servis ETW veya IP Helper ile gözlemlenmiş adayın yürütülebilir yolunu ve oluşturulma zamanını aynı Windows süreç tanıtıcısından okur. Windows erişim reddinde native masaüstü kendi işlem erişimiyle görüntüyü okur ve öneriyi gözlemlenen PID ile bağlar. Pipe erişimi `Identification` düzeyinde kalır. React’ten dosya yolu kabul edilmez. Yükseltilmiş yardımcı, Windows süreç tanıtıcısı üzerinden dondurulmuş PID, oluşturulma zamanı ve yolu onaydan ve kural değişikliğinden önce doğrular. UAC, Program Files altındaki aynı Desktop EXE’sine yalnız opak işlem kimliğini verir. Var olan kurallarda SQLite sahiplik kaydı, tam kural işareti, uygulama yolu, profil ve önceki durum doğrulanır. COM işleminden önce audit açılır. Servis Windows kuralını ayrıca okuyup sonucu günceller.

## Phase 13 dağıtım sınırları

- Uzak istemci ve Reader olmayan yerel hesap pipe ACL’siyle sınırlandırılır. Yerel Reader, makine ağ ölçümlerini okuyabilir. Kota, tanılama, okundu ve sapma geri bildirimleri Windows SID’sine göre ayrılır. Production istemcisi pipe sunucusunun PID’sini SCM ile eşleştirir. İstemciler bağlantıda `ReadWrite` ve `Synchronize` haklarını ister. Pipe sunucu örneği oluşturma hakkı servisle sınırlıdır. [Windows Named Pipes erişim hakları](https://learn.microsoft.com/en-us/windows/win32/ipc/named-pipe-security-and-access-rights)
- WebView2 paketli köken ve izinli şema kullanır. Desktop WebView2 ortamına yalnız V8 bellek bayrağı `--js-flags=--optimize-for-size` verir. Bu bayrak köken, izin, DevTools, ana bilgisayar nesnesi veya ağ davranışını değiştirmez. Güvenlik duvarı ile SCM onayı ve dosya hedefi native arayüzde kalır. CSV formül kaçışı ve varsayılan etiket maskelemesi export sınırında uygulanır.
- SCM relay bir defalık yerel pipe, sabit WireVanta hizmeti, LocalService kimliği, kurulu imaj yolu ve bağımsız Windows readback kullanır. Başlatma, durdurma ve yeniden başlatma dışındaki eylemler reddedilir. UAC onayı ve gerçek audit zinciri VM kanıtı gerektirir.
- ETW süreç ve ağ metadatası ile SQLite/backup dosyaları makine verisidir. Dağıtımın ProgramData ACL’si SYSTEM, yönetici ve ürünün service SID’siyle sınırlandırılır. Kurulu yetkisiz hesap reddi VM’de doğrulanır.
- ETW VM tanılaması mevcut Named Pipe telemetri yetkisini kullanır. İsteğe bağlı yanıt toplu sayaçları, abonelik durumunu, sınırlandırılmış hata kodunu, örnek başına en çok 32 süreç reddi ve 32 süreç sonrası doğrulanmış atıf ile 64 ağ olay biçimi toplamını taşır. PID kanıtı olay türü, byte, süreç nesli ve zaman sınırlarıyla sınırlıdır. TCP adresleri, portlar ve bağlantı kimliği yalnız kısa ömürlü bellek karşılaştırmasında kullanılır. VM raporu kendi gönderici ve alıcı PID’lerinin atıf kanıtını alır.
- Yeni VM koşusu gerçek hizmet, yerel IPC ve dört loopback protokol/aile kombinasyonu için kanıt üretir. Windows politikası matrisi, uzun koşu ve installer kabul koşulları ayrıca izlenir.

## Phase 14 kurulum işlemleri

MSI, sabit Program Files konumundaki Service EXE’sini ayrı bir LocalSystem sürecinde allowlist ile çağırır. Bu giriş ProgramData ACL ve yönlendirme kontrolü, SQLite transaction snapshot’ı, rollback veya SCM ile eşlenen Named Pipe sağlık okuması içindir. Kurulu LocalService çalışma modu, React ve üretim IPC yüzeyi bu işlemleri açmaz. Normal kurulum ve ayrı Windows kimlikleriyle UAC Phase 14 VM kanıtı gerektirir.

## Phase 17 gözlem ve hedef doğrulaması

- Gözlem imleci tahmin edilemeyen 128 bit kimlik ve ofset kullanır. Erişim her çağrıda mevcut pipe kimliğine tabidir. İmleç yalnız aynı SID ve aynı sorgu için 15 saniye boyunca kullanılabilir.
- Uygulama grubu süreç neslinin oluşturulma zamanını canlı Windows imajıyla eşleştirir. Makineye özel HMAC anahtarı servis veri ACL'si altındaki SQLite'ta tutulur. Ham yürütülebilir yolu bridge, rapor veya günlüğe yazılmaz. İkonlar yerel sabit sürücülerden, reparse noktaları elenerek ve 32×32 BMP ile sınırlandırılarak okunur.
- Yeni firewall hedefi için Windows kritik süreçleri ve korumalı imajlar elenir. Bu kural, WireVanta'ya ait olduğu doğrulanmış mevcut kuralları devre dışı bırakma işlemini engellemez. Bağlantı sahibinin ekranda gösterilmesi operasyon yetkisi vermez. Yerel ACL, UAC, iki SID ve bağımsız Windows readback geçerlidir.

## Phase 18 Readers ilk kullanım

Standart kullanıcının erişim isteği ayrı native UAC ve bağımsız Windows üyelik doğrulaması kullanır. Üretim pipe ACL'si yalnız sahipliği doğrulanan Readers SID'sine erişim verir. [Readers tehdit modeli ve kabul vakaları](readers-access.md)
