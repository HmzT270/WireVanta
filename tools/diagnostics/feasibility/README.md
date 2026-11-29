# Phase 01 izole doğrulamalar

Bu projeler ürün solution, publish ve release paketine bağlanmaz. Kullanıcı veya gerçek ağ verisi gerektirmez. Derleme ve restore için tam sürümlü yerel araçlar kullanılabilir.

- **DotNetCompatibility** : EF Core ve gerçek SQLite in-memory, FluentValidation, JSON schema ve Serilog runtime. `--webview` kurulu sistem WebView2 runtime ile yerel HTML yükler. Varsa geçici profil probe build dizininde kalır.
- **FrontendCompatibility** : `npm ci`, `npm run typecheck`, `npm run build`, `npm run test:coverage`. Bu statik fixture üretim frontend'i değildir.
- **NamedPipeProbe** : parametresiz apphost üç gerçek HTTP/2 gRPC health isteği, IPv4/IPv6 TCP socket kontrolü ve shutdown sonrası pipe kapanışı. Onaylı VM için SCM LocalService modu ve ayrı istemci modu vardır.
- **EtwProbe** : `--fixture` sentetik atıf/loss testi, `--workload-only` yalnız loopback TCP/UDP taşıma, parametresiz gerçek kernel ETW denemesi. Kernel erişimi reddedilirse exit 2. ETW/protokol ölçüm katmanı farkı varsayımla normalleştirilmez. Onaylı VM için LocalService modu vardır.
- **InstallerProbe** : kullanıcı lisans onayı bu WiX 7.0.1 build fixture'ını kapsar. Bundle projesi MSI ve Burn EXE üretir. Ana işletim sisteminde ikisi de çalıştırılmaz.

[Windows Test VM](../../../docs/development/windows-test-vm.md) · [Gerçek sonuçlar](../../../docs/roadmap/reports/phase-01-report.md)
