# Phase 08 — Firewall & Security

**Durum** DELIVERED · Windows UAC ve firewall sistem kabulü DEFERRED → Phase 13

- **WV-P08-T01** Ayrıcalıklı akış, Windows token'ından SID/elevation/oturum alır. Requester ve farklı bir yönetici aynı etkileşimli oturumda yerel onay verir. İşlem 128-bit rastgele kimlik, iki 256-bit tek kullanımlık token ve değişmez hedef taşır. Handoff 120 saniye, execution token en çok 30 saniye. SQLite audit kaydı COM değişikliğinden önce yazılır. Yerel policy, hedef sahipliği ve eski durum denetlenir. Native sonuç servis tarafından Windows'tan bağımsız okunur. Kesilmiş işlemler doğrulama bekler.
- **WV-P08-T02** Firewall sayfası gözlenen sürece giden trafik engeli ve WireVanta kurallarını gösterir. Geliştirme modunda okuma mümkündür ve değişiklik düğmeleri kapalıdır. Güvenlik sayfası eldeki veriden son 24 saatlik yeni uygulama, cihaz ve çağıranın firewall olaylarını okur. İngilizce, Almanca ve Türkçe etiketler eklendi.
- **WV-P08-T03** Normal kullanıcıyla gerçek Firewall COM okuması ve Named Pipe çağrısı, sahte operation ID reddi, requester/approver kimliği, süre dolumu, replay, iptal, path allowlist, audit sahipliği ve tek sonuç yazımı testleri geçti. Repo derlemesinin yükseltilmiş native mod komutu exit 2 verdi. GPO, farklı kullanıcıyla gerçek Windows UAC, kural değişikliği ve geri alma sistem kabulü DEFERRED → Phase 13.

Kilitli restore ve sıfır hatalı Release derlemesi, .NET format, 33 xUnit, TypeScript, ESLint, Prettier, 5 Vitest ve 4 Edge senaryosu geçti. Firewall arayüzü Edge'de salt okunur fixture ile sınandı. Kurulu native helper için `Program Files\WireVanta\Desktop\WireVanta.Desktop.exe` yolu kullanıldı. Ana Windows üzerinde kural, servis veya yönetici değişikliği uygulanmadı.

İlgili yüzeyler `FirewallPolicy.cs`, `FirewallEndpoint.cs`, `LocalCaller.cs`, `FirewallElevation.cs`, FirewallAudit migration ve `frontend/src/features/firewall` altında.
