# WireVanta proje tamamlama matrisi

13 Aralık 2026 başlangıç denetimi, `131c97f3ceae0ce9b8a1505b71c739cb57fcd746`. Kapsam ve eşikler [master plan](master-plan.md), [v1.1.0 planı](v1.1.0-plan.md) ve [üretim kabul kayıtlarından](../release/production-acceptance.md) gelir. 13 Aralık tarihli ürün baytları `27309dbfacc9f60ff403e5be18ae699f63cc620e` adayına bağlı. **Üretim BLOCKED**. GitHub açık issue listesi başlangıç sorgusunda boştu. Depodaki açık kabul maddeleri aşağıda takip edilir.

## Fazların teslim ve kabul durumu

| Faz | Geliştirme ve mevcut sonuç | Açık bağımlılık ve doğrulama | Kanıt |
|---|---|---|---|
| 00 | ACCEPTED · kapsam, kaynak ve yetki sınırları | Değişen yetkileri güncel kabul kayıtlarına işle | [Rapor](reports/phase-00-report.md) |
| 01 | ACCEPTED · araç, restore ve temel doğrulamalar | İlk VM çalışmasının SKIPPED kaydı tarihsel. Sonraki gerçek Windows kanıtları 13 ve 19'da | [Rapor](reports/phase-01-report.md) |
| 02 | COMPLETED · servis hostu, migration ve SQLite WAL | Güncel adayda kurulum, geri dönüş ve bütünlük 18/19 kabulüne bağlı | [Rapor](reports/phase-02-report.md) |
| 03 | DELIVERED · WPF/WebView2 ve Named Pipe | Güncel aday Reader, ACL ve IPC 1.12 geçti. Kalan native UI kapsamı 16/19'da | [Rapor](reports/phase-03-report.md) |
| 04 | COMPLETED · React, üç dil ve üç tema | Gerçek Windows sistem teması takibi ve DPI 16/19'da açık | [Rapor](reports/phase-04-report.md) |
| 05 | DELIVERED · adaptör ve bağlantı ölçümü | Geniş canlı veri ve Windows/IPC adaptör kıyası 15/19'da | [Rapor](reports/phase-05-report.md) |
| 06 | DELIVERED · canlı trafik ve uygulamalar | Tam hız/yön, süreç nesli, yük ve veri doğruluğu 15/19'da | [Rapor](reports/phase-06-report.md) |
| 07 | DELIVERED · adaptör, pasif cihaz ve ağ geçidi RTT | Tam ölçüm matrisi 15/19'da. Harici ölçüm varsayılan kapalı | [Rapor](reports/phase-07-report.md) |
| 08 | DELIVERED · firewall ve kimlik | İki ayrı Windows hesabıyla gerçek kural ve hizmet yeniden bağlantısı güncel adayda PASS. Kalan GPO/VPN kapsamı 19'da | [Rapor](reports/phase-08-report.md) |
| 09 | COMPLETED · SQLite geçmiş, rollup ve kota | Nihai DB+WAL kaynak bütçesi ve bütünlük 24 saatlik soak ile ölçülür | [Rapor](reports/phase-09-report.md) |
| 10 | DELIVERED · tanılama, rapor ve bildirim | Güncel kurulu Desktop üzerinden gerçek dosya ve günlük bütçesi 19'da | [Rapor](reports/phase-10-report.md) |
| 11 | DELIVERED · yerel sapma ve açıklama | 28 günlük model `WV-FUT-AN01` onaylı sonra teslim kapsamı. v1.1.0 için 60 dk yaklaşımı geçerli | [Rapor](reports/phase-11-report.md) |
| 12 | DELIVERED · WPF tek örnek, ölçek ve marka | Windows yüksek çözünürlük, %200 DPI ve kabuk görünümü 16/19'da | [Rapor](reports/phase-12-report.md) |
| 13 | DELIVERED · tarihsel Windows işlevselliği, idle ve p95 | Tarihsel VM normal yük FAIL korunur. Güncel fiziksel normal yük PASS. Gerçek uyku/devam ve soak açık | [Rapor](reports/phase-13-report.md) |
| 14 | DELIVERED · 1.0.0 adayları ve installer yaşam döngüsü | Tarihsel imza, SmartScreen ve WebView2 olmayan Windows kanıtı açık. Güncel paket 18/19'da | [Rapor](reports/phase-14-report.md) |
| 15 | DELIVERED · işçi, kuyruk ve adaptör kodu. PARTIAL · 24 profilin 20’sinde 300 sn kayıt var, kabul kısmi | Kararlı eş, tam ölçüm matrisi ve fiziksel yük. Kayıp nedenleri için ilişkilendirilmiş ölçüm | [Faz ve profil matrisi](phases/phase-15.md) |
| 16 | DELIVERED · 17 rota, tema/dil ve başlangıç paketi. PARTIAL · gerçek Windows | Ek DPI, native çözünürlük, erişilebilirlik ve sistem tema takibi 19'da | [Rapor](reports/phase-16-report.md) |
| 17 | DELIVERED · IPC 1.12, süreç kimliği ve sorgu kapsamı. PARTIAL · Windows uçtan uca | Geniş gerçek ölçüm, canlı kullanıcı akışları ve son Desktop kapsamı 19'da | [Rapor](reports/phase-17-report.md) |
| 18 | DELIVERED · Readers ve kurulum kaynakları. PARTIAL · tam dağıtım | Runtime bulunmayan çevrimdışı kurulum, SmartScreen ve imza durumu | [Rapor](reports/phase-18-report.md) |
| 19 | PARTIAL · mühürlü adayda kurulum ve 600/1.800 sn, Dashboard p95 PASS. Üretim BLOCKED | Aşağıdaki gerçek ortam, performans ve dağıtım kapıları açık | [Rapor](reports/phase-19-report.md) |

## Açık güncel kabul kapıları

| İş | Durum | Eksik kanıt veya neden | Uygulama ve tamamlanma kanıtı |
|---|---|---|---|
| Ortam ve yeni bağımsız eş | PASS · temel kararlılık | İlk Peer Saved korunuyor. Peer-02 Windows 11 Pro, TPM 2.0, Secure Boot, Guest Additions ve standart GuestControl doğrulandı. Geçici NAT kaldırıldı | İzole IPv4 ve IPv6, 82,344 sn ortak idle, 300,005 sn TCP4, iki uçta 314.572.800 bayt ve kesintisiz örnekler. [Ölçümler](reports/phase-19-report.md) |
| Phase 15 temel profiller | PARTIAL | Çift yön TCP4 1/10/25 MiB/s geçti. TCP6 25 MiB/s iki yönde yetersiz. UDP6 soğuk teslim ve UDP4 10 MiB/s kaybı gözlendi. UDP 25 MiB/s dört yön/ailede kapasiteye takıldı | [Profil kararları](phases/phase-15.md) ve [makbuzlar](reports/phase-19-peer02.md). Fiziksel referans ve eksik doğruluk koşulları açık |
| UDP6 ilk 15 datagram ve önceki tampon hatası | FAIL / kök neden açık | Ürünsüz yeni eşle de soğuk başlangıçta 0–14 kayıp. Hazır tekrarda 43.680/43.680 teslim. Kayıp uygulamadan bağımsız tekrarlanıyor | Gönderici UDP ve NIC toplamları arasındaki farkın katmanını ve önceki tampon hatasını ayır. İlk kaybı hazır koşuyla kapatma. Gerekirse yetkili, izole NS/NA ve NIC delili topla |
| Geniş trafik, yoğunluk ve 900 sn yüksek yük | PARTIAL / BLOCKED | Kısa burst, işlevsel bağımsız çift yığın ve kontrollü fixture PASS. Düzgün referans yükü ve Peer sürekliliği eksik. Önceki fiziksel yüksek yük FAIL | Bağlayıcı hız, olay/s, uygulama ve yön çeşitleri. Fiziksel 900 sn boyunca kapalı kayıp muhasebesi, kaynak, adaptör, gerçek Desktop ve p95 |
| FIFO | PASS · kaynak regresyonu / BLOCKED · gerçek yük ve kesin tarihsel neden | [Tüketici düzeltmesi](reports/phase-19-report.md#fifo-tüketicisi-ve-yeniden-kabul) ve [sınırlı geri basınç](reports/phase-19-report.md#sınırlı-geri-basınç-ve-kaynak-düzeltmesi) kaynakta 80/80 kayıpsız sentetik patlama verdi. `a5f7d92` kaynağındaki kaybolan uyandırma yarışı bulundu ve deterministik testle kapatıldı. `a5f7d92` kalan soğuk başlangıç kaybı nedeniyle kurulmadan yeni kaynakla değiştirildi. Yeni adayda gerçek yük açık. Yeni konukta kısa UDP yükleri arasında 6.816 gönderim olayı kayıp. 15.360 trafik sınırı görüldü. 490 ve 17.767 fiziksel kaybın tetikleyicisi tekrarlanamadı. Tarihsel 3.596 ve 2.293 kayıtları da saklanır | Zaman ilişkili callback, tüketici, kimlik, kilit, SQLite ve kaynak gözlemi. Kontrollü kaybı gerçek geçmiş neden yerine koymadan kanıt veya risk kaydı |
| Fiziksel 24 saat soak | NOT RUN · yeniden yetkili | 24 saat kesintisiz referans penceresi, kararlı eş, mühürlü aday sağlık ve kaynak kapıları açık | En az 4 çekirdek/16 GiB/SSD, 86.400 sn, bağlayıcı 10 sn örnekleme hedefi ve 15 sn süreklilik. Kaynak, ETW, IPC, doğru trafik, veri ve kapanış makbuzları |
| Gerçek uyku/devam ve kurtarma | BLOCKED | Mevcut VM Windows uyku durumlarıyla kabul kanıtı üretemiyor | Fiziksel gerçek güç geçişi, Windows olay günlüğü, sayaç baseline yenileme, IPC ve devam eden doğru trafik. Yetkili test penceresi |
| Windows güvenlik kapsamı | PARTIAL | LocalService, dar ACL, yeni Reader, NonReader reddi, iki hesaplı firewall/UAC ve tepsi yeniden bağlantısı var. Adaya özgü kalan GPO/VPN ve kullanıcı izolasyon senaryoları açık | Kurulu adayla gerçek farklı Windows oturumları, etkin politika ve izole VPN. Önceki kanıtla kapsanan vakaları tekrar etme |
| Kurulu Desktop ve erişilebilirlik | PARTIAL | 17 tarayıcı rotası ve dokuz dil/tema kombinasyonu var. Kurulu programda 96 DPI, dil ve tema seçimi kısmen doğrulandı | Gerçek Windows Sistem teması canlı takibi, ek DPI/%200, 2560×1440 ve 4K native, klavye/ekran okuyucu, kabuk ve gerçek dosya. 1.000 satır p95 ≤200 ms, 1 Hz güncelleme p95 ≤100 ms |
| Runtime olmayan Windows'ta offline kurulum | BLOCKED | Mevcut referans konukta paylaşılan Runtime var | Runtime bulunmadığı bağımsız doğrulanan temiz Windows, ağsız Burn, Runtime kurulum kanıtı ve ilk Desktop/LocalService/IPC smoke |
| Installer yaşam döngüsü | PARTIAL | Güncel metadata, diller, LocalService kimliği, keep/purge komutları ve gömülü MSI hash PASS. Önceki kurulum yaşam döngüsü kanıtları aday kimliğine bağlı | Mühürlü gerçek Burn/MSI ile açık reboot, recovery ve eksik yaşam döngüsü kanıtlarını aday bazında tamamla |
| Authenticode ve SmartScreen | NOT RUN · gözlem, NotSigned · aday | Mühürlü MSI/Burn ve EXE'lerde ürün imzası yok. Sertifika tahsis edilmedi | Gerçek köken ve güvenlik politikasıyla SmartScreen gözlemi. İmzalama gerekirse yetkili sertifika ve aynı nihai imzalı baytların yeniden mühürlenmesi ve kabulü |
| Nihai dağıtım | BLOCKED | Açık zorunlu kabuller ve 24 saat soak | Başarılı kabul edilen aynı byte'lar, temiz commit, CI/CodeQL, manifest, SBOM, kurulum/kaldırma yönergesi ve bundan sonra üretim aktarımı, tag ve release |

## Bu denetimde tamamlanan doğrulamalar

- 17 Aralık 2026. FIFO kaynağından yeni aday `9123c31988d4204db3217e10454101d76441d16c` mühürlendi. Mühür SHA-256 `F1D4B8FD5A1F0592F1792CB7C7BB51CEE1910E580549F7BC6B410E5B7EF9510C`, MSI `96ADD6F3AE915850AAE0308625B0AB9BB150FDEB229666A01604BE18A1CA457B`, Burn `51BFD7911234C78FC14131A9E778DFE1124DC7631EEFCAD8161C3987AAEE2027`. Paket denetimleri PASS, ikililer `NotSigned`. Kurulu kabuller bu adayda NOT RUN. Aşağıdaki iki madde önceki `27309db` adayına aittir.
- Aday sekiz dosyada boyut ve SHA-256 eşliği verdi. MSI veritabanı, üç kültür, LocalService, Start simgesi ve release metadata denetimi geçti. SBOM 158 bileşen. Burn içinden çıkarılmış MSI'ın hash'i bağımsız MSI ile aynı.
- Mühürlü Burn EXE 452.545.417 bayt, SHA-256 `1931EA207F933F72CC5A609E44750435CE0B7DD50BD4CF7C420D404517E29EAB`. MSI 163.905.536 bayt, SHA-256 `B5C3009C8B26EFAF1CA6895D808B48EDBC1623659F1DDDBC8B1EEEC18D467E37`. Yerel aday paket yolu `artifacts/candidates/1.1.0/27309dbfacc9f60ff403e5be18ae699f63cc620e/package`.
- npm kilit dosyasının üretim bağımlılıkları ve 15 çözüm projesinin doğrudan/geçişli NuGet açık denetiminde bildirilen güvenlik açığı 0. Paket kontrolünde imzalar `NotSigned`. Başlangıç HEAD ve gerçek origin SHA eşleşti. Başlangıç CI ve C#/JavaScript CodeQL geçti.
- Yerel Windows 11 Pro x64 kurulum imajı `26300.9457` VirtualBox tarafından tanındı. Yerel ISO SHA-256 `6BE8412702B2C56099A98FD8FD058FFB869DC54035FC54A3BDFCE99ABB631FAF`. Bu yerel bütünlük kaydıdır. VirtualBox otomatik kurulum şablonunda Windows 11 donanım denetimlerini atlatan komutlar bulundu. Yeni konuk için TPM 2.0 ve Secure Boot ile normal Windows kurulum yolu kullanılır.
