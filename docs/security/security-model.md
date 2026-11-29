# Güvenlik modeli

Tehditler yerel yetkisiz süreç, pipe/bridge sahteciliği, yetki yükseltme, dosya erişimi, yanlış firewall kuralı ve installer tedarik zinciri. Girişler Windows ACL ve token ile sınırlandırılır. Production named pipe yalnız yerel, SCM ile servis kimliği, çağrı bazlı yetkilendirme. WebView2 yerel origin ve mesaj doğrulaması, host object ve harici navigasyon kapalı. Desktop ve Reader DB dizinine doğrudan erişemez.

Yükseltilmiş native işlem requester ve approver SID, aynı Windows oturumu, değişmez izinli parametre, tek kullanımlık token, kısa süre, replay/iptal kontrolü ve bağımsız sonuç doğrulaması gerektirir. Raw token ve kimlik bilgisi loglanmaz. Üretim ve fixture davranışı ayrı test edilir. Dış kullanıcı verisi gönderilmez. [Ayrıntılı model](../roadmap/master-plan.md#host-ipc-bridge-ve-ayrıcalık).

Firewall işlemi giden uygulama engeliyle sınırlıdır. Servis gözlemlenmiş süreçten Windows image yolunu çözer. UAC, Program Files altındaki aynı Desktop EXE'sine yalnız opak işlem kimliğini verir. Native mod WebView2 açmadan kuralı değiştirir. Var olan kurallar için SQLite sahiplik kanıtı, tam kural işareti, uygulama yolu, profil ve beklenen önceki durum gereklidir. COM işleminden önce audit açılır. Servis aynı Windows kuralını bağımsız okuyup sonucu günceller.
