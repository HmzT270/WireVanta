# Geliştirme önkoşulları

Windows 11 x64 ve PowerShell. Faz planı hedef .NET SDK 10.0.404, Node 24.22.3 ve npm 11.19.1. İlk çalışma makinesinde .NET 10.0.402 ve Node 24.19.0/npm 11.17.0 bulundu. Desteklenen build yolu dotnet CLI. SDK ve Node gerektiğinde .tools altındaki doğrulanmış resmi arşivlerden kullanılır. Repo scripts/setup/check-prerequisites.ps1 yolu ve sürümü doğrular.

Windows SDK 10.0.26100.0 ve x64 SignTool, mevcut Evergreen WebView2 Runtime ile Phase 01 smoke. WiX 7.0.1 proje paketi, global CLI gerekmez. [Sürümler](dependency-matrix.md), [Windows test VM](windows-test-vm.md).
