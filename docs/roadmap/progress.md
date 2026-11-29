# WireVanta ilerleme kaydı

| Faz | Durum | Kanıt |
|---|---|---|
| 00 | ACCEPTED | Revize master plan kullanıcı tarafından açıkça onaylandı. [Phase 00 raporu](reports/phase-00-report.md) |
| 01 | ACCEPTED | T01, T02, T03 ve T05 tamamlandı. T04 gerçek VM ölçümü kullanıcı kararıyla SKIPPED. [Phase 01 raporu](reports/phase-01-report.md) |
| 02 | COMPLETED | Generic Host, SQLite WAL, ilk migration ve 12 yerel test. [Phase 02 raporu](reports/phase-02-report.md) |
| 03 | DELIVERED | WPF WebView2 ve Named Pipe zinciri yerelde geçti. Ayrıcalıklı VM doğrulaması açık. [Phase 03 raporu](reports/phase-03-report.md) |
| 04 | COMPLETED | Yerel React bundle, üç dil/tema ve WPF smoke doğrulandı. [Phase 04 raporu](reports/phase-04-report.md) |
| 05 | DELIVERED | Standart Windows hesabında gerçek adaptör ve bağlantı ölçümü geçti. LocalService ETW kabulü açık. [Phase 05 raporu](reports/phase-05-report.md) |
| 06 | DELIVERED | Canlı trafik, uygulama ve bağlantı ekranları. [Phase 06 raporu](reports/phase-06-report.md) |
| 07–14 | PLANNED | Her faz rapor, ayrıntılı commit ve push sonrası otomatik ilerler |

## Phase 01 yetki kaydı

- Proje kişisel ve ticari değil. Kullanıcı WiX 7.0.1 OSMF EULA v1.1'i kabul etti ve proje kapsamlı restore, MSI ve Burn build onayı verdi.
- Kullanıcı yalnız VirtualBox WireVanta-Test VM’sindeki iki geçici test servisinin oluşturulmasını, çalıştırılmasını ve kaldırılmasını onayladı. Ana işletim sistemindeki servis ve yönetici işlemleri kapsam dışı.
- Kullanıcı tüm geliştirme fazlarını ve HmzT270/WireVanta deposuna ayrıntılı Türkçe faz commitlerini/push işlemlerini onayladı. Attribution eklenmez. Tag ve dış release ayrı yetki gerektirir.
