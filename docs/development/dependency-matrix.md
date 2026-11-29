# Phase 01 sürüm ve uyumluluk matrisi

Phase 00'da resmi sürüm kayıtları ve ilişkili peer/TFM verileri okunarak pin'ler seçildi. Phase 01 üretim manifesti yalnız SharedKernel temelini ve test paketlerini içerir. Diğer paketler izole fizibilite manifestinde gerçek restore gördü ve uygulamaya ait fazları gelene kadar solution dışında kalır.

| Araç | Makine | Hedef | Phase 01 edinme ve sonuç |
|---|---|---|---|
| .NET SDK | 10.0.402 | 10.0.404, .NET/ASP.NET Core/Windows Desktop 10.0.15 | Resmi Windows x64 ZIP ve SHA-512 doğrulandı, .tools/dotnet altında. Solution ve pin'li probe build |
| Node.js | 24.19.0 | 24.22.3 | Resmi Windows x64 ZIP ve SHASUMS256 doğrulandı, .tools/node altında. TypeScript/Vite build |
| npm | 11.17.0 | 11.19.1 | Hedef Node arşivinde hazır. CI ve audit aynı sürüm |
| WebView2 | Evergreen 158.0.4370.45 | İlk runtime 158.0.4370.45, SDK 1.0.4370.26 | WPF probe build. Native runtime sonucu [Phase 01 raporunda](../roadmap/reports/phase-01-report.md). Offline Microsoft payload'ı çalıştırılmadan doğrulandı |
| Windows SDK | 10.0.26100.0 | 10.0.26100.0 | Mevcut SDK ve x64 SignTool. Yeni Windows SDK kurulmadı |
| WiX | Global CLI yok | SDK, Bal ve Util 7.0.1 | Proje bazlı NuGet SDK ve uzantılar. Kullanıcı OSMF EULA v1.1 koşullarını bu kullanım için kabul etti. MSI ve Burn build fixture |

## .NET ve yerel araçlar

| Grup | Tam pin |
|---|---|
| Host/SQLite | Microsoft.Extensions.Hosting.WindowsServices, Microsoft.EntityFrameworkCore.Sqlite, Microsoft.EntityFrameworkCore.Design, dotnet-ef 10.0.15. SQLitePCLRaw.bundle_e_sqlite3 2.1.13, native SQLite 3.53.3 |
| IPC ve Windows | Grpc.AspNetCore, Grpc.Net.Client, Grpc.Tools 2.85.0. Google.Protobuf 3.36.2, JsonSchema.Net 9.7.0, Microsoft.Diagnostics.Tracing.TraceEvent 4.0.2, Microsoft.Web.WebView2 1.0.4370.26 |
| Doğrulama/log | FluentValidation 12.2.0, Serilog.AspNetCore 10.0.0, Serilog.Sinks.File 7.0.0, Serilog.Sinks.Console 6.1.1 |
| Test | xunit 2.9.3, xunit.runner.visualstudio 4.0.1, Microsoft.NET.Test.Sdk 18.12.0, coverlet.collector 10.1.1, NetArchTest.Rules 1.3.2, BenchmarkDotNet 0.15.8 |
| Dağıtım | WixToolset.Sdk, WixToolset.Bal.wixext, WixToolset.Util.wixext 7.0.1. Gitleaks 8.30.1, Microsoft.Sbom.DotNetTool 4.1.5 |
| Actions | checkout 7.0.1, setup-dotnet 6.1.0, setup-node 7.1.0, upload-artifact 7.0.2, codeql-action 4.39.5. Kullanılan referanslar tam commit SHA ile |

C# 14, .NET 10 LTS ve ASP.NET Core 10. Kestrel Named Pipes shared framework bileşeni. WPF ve Windows API platform üzerinden. VS 2022 MSBuild, net10.0 için desteklenen IDE yolu değildir. Referans build yolu dotnet CLI. [SDK release metadata](https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json) · [Node pin](https://nodejs.org/en/blog/release/v24.22.3) · [WiX sürüm notları](https://docs.firegiant.com/wix/whatsnew/releasenotes/)

## Frontend

| Grup | Tam pin |
|---|---|
| Temel | TypeScript 6.0.3, react/react-dom 19.3.1, @types/react 19.3.3, @types/react-dom 19.3.0, @types/node 24.19.4, vite 8.4.0, @vitejs/plugin-react 6.3.0 |
| UI | tailwindcss ve @tailwindcss/vite 4.3.5, shadcn 4.23.1, radix-ui 1.8.1, class-variance-authority 0.7.1, clsx 2.1.1, tailwind-merge 3.7.1, tw-animate-css 1.4.0 |
| Özellik | zustand 5.1.0, @tanstack/react-query 5.108.4, @tanstack/react-table 9.3.1, echarts 6.1.0, react-router 8.5.3, motion 14.14.0, lucide-react 1.84.0, react-hook-form 7.92.0, @hookform/resolvers 7.0.9, zod 4.6.7, ajv 8.20.0 |
| i18n ve font | i18next 27.2.10, react-i18next 18.0.3, date-fns 4.4.0, @fontsource-variable/inter ve @fontsource/ibm-plex-mono 5.3.0 |
| Test | vitest ve @vitest/coverage-v8 5.1.2, @testing-library/react 16.3.3, @testing-library/dom 10.4.2, @testing-library/jest-dom 8.0.0, @testing-library/user-event 14.6.13, jsdom 31.0.1, @playwright/test 1.65.1 |
| Kalite | eslint 10.16.0, @eslint/js 10.0.1, typescript-eslint 8.74.0, eslint-plugin-react-hooks 7.1.1, eslint-plugin-react-refresh 0.5.8, eslint-config-prettier 10.1.9, prettier 3.10.1 |

Doğrudan pin'ler [npm manifestinde](../../tools/diagnostics/feasibility/FrontendCompatibility/package.json), kesin geçişli çözüm aynı dizindeki package-lock.json dosyasında. .NET için root ve izole Directory.Packages.props ile proje kilit dosyaları. Bir paket ilk kullanılacağı fazda solution veya ürün frontend manifestine girer.
