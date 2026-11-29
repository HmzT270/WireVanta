# Klasör yapısı

| Yol | Sorumluluk |
|---|---|
| .github/workflows, .github/ISSUE_TEMPLATE, .vscode | CI, repository şablonları ve geliştirici ayarları |
| assets/branding/{logos,icons,palettes,typography,guidelines}, assets/{screenshots,marketing} | Marka kaynakları ve onaylı görseller |
| backend/src/Hosts/WireVanta.Service | Bootstrap, config, DI, workers, lifecycle ve health |
| backend/src/BuildingBlocks | SharedKernel ve Abstractions |
| backend/src/Modules | 14 modül. Domain/Application/Contracts ve gerektiğinde Infrastructure |
| backend/src/{Platform,Persistence,Communication} | Win32/ETW, EF/SQLite ve gRPC server adaptörleri |
| desktop/src/{WireVanta.Desktop,WireVanta.IPC.Client} | WPF, WebView2, lifecycle, tray, resources, i18n ve gRPC client |
| frontend/src/{app,features,shared,core,stores,config,theme,styles,i18n,assets} | React statik uygulaması ve feature sınırları |
| contracts/{WireVanta.Contracts,proto,bridge} | Protobuf, JSON schema ve örnekler |
| database/{schemas,scripts,fixtures} | Şema belgeleri ve test girdileri. Migration tek kaynağı Persistence |
| installer/{msi,bundle,resources,localization,scripts} | Nihai WiX, en/de/tr kurulum ve release scriptleri |
| config/{development,production,logging,defaults,quality} | Örnek işletim ayarları ve kalite politikası |
| scripts/{setup,development,build,test,validation,security,release,maintenance} | PowerShell otomasyonları |
| tests/{backend,desktop,frontend,localization,contracts,system,installer,fixtures} | Ayrı unit, integration, architecture, GUI ve installer testleri |
| benchmarks/{TrafficCollection,DatabaseWrites,IPC,ResourceUsage} | Belgelenmiş ölçüm |
| tools/{generators,diagnostics,development}, samples | Yardımcı araçlar, izole fizibilite ve örnekler |
| docs/{architecture,development,engineering,requirements,modules,communication,database,security,privacy,design,localization,testing,performance,installation,troubleshooting,release,roadmap} | Türkçe proje dokümantasyonu |
| artifacts, .tools | Git dışında build/test/coverage/release çıktısı ve yerel araçlar |

Her klasör ilk kullanımda açılır. tools/diagnostics/feasibility içeriği üretim solution, publish ve installer dışında. Modül ve feature iç yapısı [master planda](../roadmap/master-plan.md).
