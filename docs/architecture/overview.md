# WireVanta mimarisi

Windows 11 x64, iki executable, yerel Modular Monolith. Service Windows ile SQLite'ın, Desktop pencere/WPF ile WebView2'nin sahibidir. React statik asset olarak paketlenir. Narrator bir denetimi UI Automation ile etkinleştirdiğinde Windows klavye odağını WebView2'nin tuş işlemeyen erişilebilirlik penceresine (`Chrome_RenderWidgetHostHWND`) taşır. Desktop yalnız kendi penceresindeki bu durumu bir odak olayı kancasıyla izler ve odağı tuşları işleyen üst pencereye geri verir. Kanca tuş vuruşu okumaz. gRPC HTTP/2 trafiği Windows Named Pipe üzerindedir.

[Mimari diyagram, proje ve public modül grafikleri](../roadmap/master-plan.md) ile [klasör yapısı](folder-structure.md). Phase 02 Generic Host, Phase 03 açık Named Pipe, Phase 05 üretim kolektörleri. Phase 01 araç ve spike çıktıları bu uygulama bileşenlerinden bağımsızdır.
