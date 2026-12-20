using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Google.Protobuf;
using Grpc.Core;
using Json.Schema;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using WireVanta.Contracts.V1;
using WireVanta.IPC.Client;
using WireVanta.Platform.Windows;

namespace WireVanta.Desktop;

internal sealed class DesktopWindow : Window
{
    internal const string LocalHost = "app.wirevanta.local";

    // The page polls telemetry every second and keeps about 10 MB live after collection. Without this flag V8 sizes
    // its heap from physical memory and postpones major collection: on a 31 GB host the renderer grew to 275 MB
    // before collecting, so Desktop + WebView2 crossed the 350,000,000 byte budget. Size-oriented V8 heuristics keep
    // the same page near its live set; no web feature or security setting changes.
    internal const string RendererArguments = "--js-flags=--optimize-for-size";
    private readonly LocalHealthClient client;
#if WIREVANTA_ACCEPTANCE
    private readonly string? smokeReport;
    private readonly string smokeMode;
    private readonly DesktopAcceptanceEvidence? evidence;
    private bool IsSmoke => smokeReport is not null;
#else
    private const bool IsSmoke = false;
#endif
    private readonly WebView2 browser = new();
    private readonly Dictionary<Guid, CancellationTokenSource> pending = [];
    private readonly JsonSchema schema;
    private readonly NotificationTray notifications = new();
    private readonly DesktopProfile profile;
    private readonly bool installedProfile;
    private static readonly JsonFormatter ProtoJson = new(new JsonFormatter.Settings(formatDefaultValues: true));
    private bool closed;
    private bool exiting;
    private bool changingService;
    private WebViewKeyboardFocus? keyboardFocus;
    private readonly CancellationTokenSource closingScope = new();

    public DesktopWindow(LocalHealthClient client, string? dataRoot, bool autoStart
#if WIREVANTA_ACCEPTANCE
        , string? smokeReport, string smokeMode, DesktopAcceptanceEvidence? evidence
#endif
    )
    {
        this.client = client;
#if WIREVANTA_ACCEPTANCE
        this.smokeReport = smokeReport;
        this.smokeMode = smokeMode;
        this.evidence = evidence;
#endif
        installedProfile = dataRoot is null && FirewallElevation.IsInstalledImage();
        profile = new DesktopProfile(dataRoot);
        using var resource = typeof(DesktopWindow).Assembly.GetManifestResourceStream("WireVanta.BridgeRequest")
            ?? throw new InvalidOperationException("Bridge schema resource is missing.");
        using var reader = new StreamReader(resource);
        schema = JsonSchema.FromText(reader.ReadToEnd());
        Title = "WireVanta";
        Icon = BrandIcons.Application();
        Width = 1120;
        Height = 720;
        MinWidth = 640;
        MinHeight = 420;
        RestorePlacement(profile.Current.Window);
        if (autoStart) WindowState = WindowState.Minimized;
        browser.CreationProperties = new CoreWebView2CreationProperties
        {
            UserDataFolder = dataRoot is null
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WireVanta", "WebView2")
                : Path.Combine(dataRoot, "WebView2"),
            AdditionalBrowserArguments = RendererArguments
        };
        Content = browser;
        Loaded += (_, _) =>
        {
            ApplyTray();
            if (profile.Current.CloseToTray && WindowState == WindowState.Minimized)
            {
                Hide();
            }
        };
        Loaded += InitializeAsync;
        StateChanged += (_, _) =>
        {
            if (!IsSmoke && !exiting && profile.Current.CloseToTray && WindowState == WindowState.Minimized)
            {
                Hide();
            }
        };
        Closing += (_, eventArgs) =>
        {
            RememberPlacement();
            if (!IsSmoke && !exiting && profile.Current.CloseToTray)
            {
                eventArgs.Cancel = true;
                Hide();
            }
        };
        Closed += (_, _) =>
        {
            closed = true;
            closingScope.Cancel();
            closingScope.Dispose();
            foreach (var cancellation in pending.Values)
            {
                cancellation.Cancel();
            }
            keyboardFocus?.Dispose();
            browser.Dispose();
            notifications.Dispose();
        };
    }

    private async void InitializeAsync(object sender, RoutedEventArgs args)
    {
        Loaded -= InitializeAsync;
        try
        {
            await browser.EnsureCoreWebView2Async();
            if (closed)
            {
                return;
            }

            var core = browser.CoreWebView2;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreHostObjectsAllowed = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDefaultScriptDialogsEnabled = false;
            core.Settings.IsWebMessageEnabled = true;
            core.NewWindowRequested += (_, eventArgs) => eventArgs.Handled = true;
            core.NavigationStarting += (_, eventArgs) => eventArgs.Cancel = !IsTrusted(eventArgs.Uri);
            core.FrameNavigationStarting += (_, eventArgs) => eventArgs.Cancel = true;
            core.PermissionRequested += (_, eventArgs) => eventArgs.State = CoreWebView2PermissionState.Deny;
            core.DownloadStarting += (_, eventArgs) => { eventArgs.Cancel = true; eventArgs.Handled = true; };
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += (_, eventArgs) =>
            {
                if (!IsTrusted(eventArgs.Request.Uri))
                {
                    eventArgs.Response = core.Environment.CreateWebResourceResponse(null, 403, "Forbidden", "");
                }
            };
            core.SetVirtualHostNameToFolderMapping(LocalHost, Path.Combine(AppContext.BaseDirectory, "Assets"),
                CoreWebView2HostResourceAccessKind.Deny);
            await core.AddScriptToExecuteOnDocumentCreatedAsync(
                $"Object.defineProperty(window, 'wirevantaInitialLocale', {{ value: {JsonSerializer.Serialize(profile.Current.Locale)} }});");
            if (closed) return;
            core.WebMessageReceived += HandleMessageAsync;
            keyboardFocus = new WebViewKeyboardFocus(this, core.BrowserProcessId);
#if WIREVANTA_ACCEPTANCE
            evidence?.Record("WebViewReady", "initialized=True");
            var route = evidence?.HasFirewallFixture == true || smokeMode == "--smoke-firewall" ? "#/firewall" : "";
            evidence?.Record("InitialRoute", route.Length == 0 ? "overview" : "firewall");
            if (evidence?.DashboardRequested == true)
            {
                core.NavigationCompleted += MeasureDashboard;
            }
            core.Navigate($"https://{LocalHost}/index.html{route}");

            async void MeasureDashboard(object? _, CoreWebView2NavigationCompletedEventArgs navigation)
            {
                core.NavigationCompleted -= MeasureDashboard;
                if (!navigation.IsSuccess || !IsTrusted(core.Source))
                {
                    evidence?.Record("DashboardFailure", $"Navigation: {navigation.WebErrorStatus}");
                    return;
                }

                await evidence!.MeasureDashboardAsync(core, closingScope.Token);
            }
#else
            core.Navigate($"https://{LocalHost}/index.html");
#endif
        }
#if WIREVANTA_ACCEPTANCE
        catch (Exception ex)
#else
        catch (Exception)
#endif
        {
#if WIREVANTA_ACCEPTANCE
            evidence?.Record("WebViewError", $"code=0x{ex.HResult:X8}");
#endif
            if (!closed)
            {
                Content = new TextBlock
                {
                    Text = NativeText.Get("RuntimeRequired", DesktopProfile.Culture(profile.Current.Locale)),
                    Margin = new Thickness(24)
                };
            }
#if WIREVANTA_ACCEPTANCE
            if (smokeReport is not null)
            {
                File.WriteAllText(smokeReport, $"FAIL {ex.GetType().Name}");
                Application.Current.Shutdown(1);
            }
#endif
        }
    }

    private async void HandleMessageAsync(object? sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        if (!IsTrusted(args.Source) || !IsTrusted(browser.CoreWebView2.Source) ||
            System.Text.Encoding.UTF8.GetByteCount(args.WebMessageAsJson) > 256 * 1024)
        {
            return;
        }

        Guid requestId;
        string? type;
        string operation;
        string requestPayload;
        string? adapterId = null;
        FirewallPrepare? firewallRequest = null;
        try
        {
            using var message = JsonDocument.Parse(args.WebMessageAsJson);
            var value = message.RootElement;
            if (!schema.Evaluate(value).IsValid)
            {
                return;
            }
            requestId = value.GetProperty("requestId").GetGuid();
            type = value.GetProperty("type").GetString();
            operation = value.GetProperty("operation").GetString()!;
            requestPayload = value.GetProperty("payload").GetRawText();
            if (operation == "network.neighbors")
            {
                adapterId = value.GetProperty("payload").GetProperty("adapterId").GetString();
            }
            if (operation == "firewall.request")
            {
                var input = value.GetProperty("payload");
                firewallRequest = new FirewallPrepare
                {
                    Enable = input.GetProperty("enable").GetBoolean(),
                    ProcessId = input.TryGetProperty("processId", out var process) ? process.GetInt32() : 0,
                    CreatedFileTime = input.TryGetProperty("createdFileTime", out var created) ? created.GetString()! : "",
                    RuleId = input.TryGetProperty("ruleId", out var rule) ? rule.GetString()! : ""
                };
            }
        }
        catch (JsonException)
        {
            return;
        }

        if (type == "cancel")
        {
            if (pending.TryGetValue(requestId, out var existing))
            {
                existing.Cancel();
            }
            return;
        }

        if (pending.Count >= 32 || pending.ContainsKey(requestId))
        {
            return;
        }

        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(operation switch
        {
            // The limit includes the time the user spends in the save dialog.
            "report.export" => 900,
            "firewall.request" or "desktop.readers.request" => 122,
            _ => 5
        }));
        pending.Add(requestId, cancellation);
        try
        {
            // WebView2 delivers no further messages until this handler returns. Without the yield, a modal dialog
            // would hold back every other request and the page would report a lost connection.
            if (operation is "report.export" or "desktop.readers.request")
                await System.Windows.Threading.Dispatcher.Yield();
            if (operation == "desktop.readers")
            {
                Post(requestId, operation, "ok", new
                {
                    outcome = installedProfile ? ReadersElevation.Status() : "unavailable",
                    serviceState = installedProfile ? WireVantaServiceControl.ReadLocalState() : "unknown"
                });
                return;
            }

            var deadline = DateTime.UtcNow.AddSeconds(5);
            IMessage? result = operation switch
            {
                "telemetry.get" => await client.GetTelemetryAsync(cancellation.Token),
                "telemetry.applications" => await client.QueryApplicationsAsync(JsonParser.Default.Parse<ObservationQuery>(requestPayload), cancellation.Token),
                "telemetry.connections" => await client.QueryConnectionsAsync(JsonParser.Default.Parse<ObservationQuery>(requestPayload), cancellation.Token),
                "network.get" => await client.GetNetworkAsync(cancellation.Token),
                "network.neighbors" => await client.GetNeighborsAsync(adapterId!, cancellation.Token),
                "firewall.get" => await client.FirewallCommands.GetAsync(new FirewallRequest(),
                    deadline: DateTime.UtcNow.AddSeconds(5), cancellationToken: cancellation.Token),
                "security.get" => await client.FirewallCommands.SecurityAsync(new FirewallRequest(),
                    deadline: DateTime.UtcNow.AddSeconds(5), cancellationToken: cancellation.Token),
                "firewall.request" => await FirewallElevation.RequestAsync(client, firewallRequest!, cancellation.Token),
                "history.series" => await client.UsageQueries.ListAsync(JsonParser.Default.Parse<UsageSeriesRequest>(requestPayload),
                    deadline: deadline, cancellationToken: cancellation.Token),
                "history.query" => await client.UsageQueries.QueryAsync(JsonParser.Default.Parse<UsageWindowRequest>(requestPayload),
                    deadline: deadline, cancellationToken: cancellation.Token),
                "quota.get" => await client.UsageQueries.ReadQuotaAsync(new QuotaRequest(), deadline: deadline, cancellationToken: cancellation.Token),
                "quota.save" => await client.UsageQueries.SaveQuotaAsync(JsonParser.Default.Parse<QuotaPolicyInput>(requestPayload),
                    deadline: deadline, cancellationToken: cancellation.Token),
                "diagnostics.get" => await client.OperationCommands.ListDiagnosticsAsync(new OperationsRequest(),
                    deadline: deadline, cancellationToken: cancellation.Token),
                "diagnostics.run" => await client.OperationCommands.RunDiagnosticsAsync(JsonParser.Default.Parse<DiagnosticInput>(requestPayload),
                    deadline: deadline, cancellationToken: cancellation.Token),
                "report.export" => await DesktopExport.SaveAsync(this, client, JsonParser.Default.Parse<ReportInput>(requestPayload), cancellation.Token),
                "notifications.get" => await client.OperationCommands.NotificationsAsync(new OperationsRequest(),
                    deadline: deadline, cancellationToken: cancellation.Token),
                "notifications.read" => await client.OperationCommands.MarkReadAsync(JsonParser.Default.Parse<NoticeRequest>(requestPayload),
                    deadline: deadline, cancellationToken: cancellation.Token),
                "notifications.popup" => await notifications.ShowAsync(client, JsonParser.Default.Parse<NoticeRequest>(requestPayload), cancellation.Token),
                "analytics.anomalies" => await client.AnalyticsQueries.AnomaliesAsync(JsonParser.Default.Parse<AnomalyRequest>(requestPayload),
                    deadline: deadline, cancellationToken: cancellation.Token),
                "analytics.feedback" => await client.AnalyticsQueries.FeedbackAsync(JsonParser.Default.Parse<AnomalyFeedback>(requestPayload),
                    deadline: deadline, cancellationToken: cancellation.Token),
                "desktop.get" => ReadDesktop("ok"),
                "desktop.save" => SaveDesktop(JsonParser.Default.Parse<DesktopOptionsRequest>(requestPayload)),
                "desktop.locale" => SetLocale(JsonParser.Default.Parse<DesktopLocaleRequest>(requestPayload).Locale),
                "desktop.readers.request" => new OperationsResult
                {
                    Outcome = installedProfile
                        ? await ReadersElevation.RequestAsync(DesktopProfile.Culture(profile.Current.Locale), this, cancellation.Token)
                        : "unavailable"
                },
                _ => null
            };
            if (result is not null)
            {
                if (result is FirewallSnapshot firewall)
                {
#if WIREVANTA_ACCEPTANCE
                    if (evidence is not null) evidence.Resolve(firewall);
                    else
#endif
                        FirewallCandidates.Resolve(firewall, FirewallPolicy.ReadRunningImage);
                    firewall.CanModify &= FirewallElevation.IsInstalledImage();
                }
                using var payload = JsonDocument.Parse(ProtoJson.Format(result));
                Post(requestId, operation, "ok", payload.RootElement);
#if WIREVANTA_ACCEPTANCE
                if (result is FirewallSnapshot && evidence is not null)
                    await evidence.ObserveFirewallDomAsync(browser.CoreWebView2, closingScope.Token);
                if (smokeReport is not null && smokeMode == "--smoke-firewall" &&
                    result is FirewallSnapshot { CanModify: false, Status: "ready" or "policy-restricted" } &&
                    await DesktopAcceptanceEvidence.ReadFirewallDomAsync(browser.CoreWebView2, cancellation.Token) is { Enabled: false })
                {
                    File.WriteAllText(smokeReport, "PASS Firewall used actual gRPC Named Pipes and rendered a read-only process selector in WebView2.");
                    Application.Current.Shutdown();
                }
                if (smokeReport is not null && smokeMode == "--smoke-telemetry" &&
                    result is WireVanta.Contracts.V1.TelemetrySnapshot { ObservedUtcMs: > 0 } telemetry &&
                    telemetry.Adapters.Count > 0 && telemetry.Adapters.Any(adapter => adapter.HasDownloadPerSecond))
                {
                    File.WriteAllText(smokeReport, "PASS WebView2 requested and received actual adapter rates over gRPC Named Pipes.");
                    Application.Current.Shutdown();
                }
#endif
                return;
            }

            var health = await client.GetAsync(cancellation.Token);
            Post(requestId, operation, "ok", new
            {
                state = health.State,
                protocolMajor = health.ProtocolMajor,
                protocolMinor = health.ProtocolMinor,
                capabilities = health.Capabilities.ToArray()
            });
#if WIREVANTA_ACCEPTANCE
            if (smokeReport is not null && smokeMode == "--smoke" && health.State == "ready")
            {
                File.WriteAllText(smokeReport, "PASS WebView2 JSON bridge received ready over gRPC Named Pipes.");
                Application.Current.Shutdown();
            }
#endif
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.PermissionDenied)
        {
            Post(requestId, operation, "error", null, new { code = "PERMISSION_REQUIRED", messageKey = "service.permissionRequired" });
        }
        catch (InvalidDataException)
        {
            Post(requestId, operation, "error", null, new { code = "VERSION_MISMATCH", messageKey = "service.versionMismatch" });
        }
        catch (RpcException ex) when (ex.Status is { StatusCode: StatusCode.FailedPrecondition, Detail: "OBSERVATION_EXPIRED" })
        {
            Post(requestId, operation, "error", null, new { code = "OBSERVATION_EXPIRED", messageKey = "observationExpired" });
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.FailedPrecondition)
        {
            Post(requestId, operation, "error", null, new { code = "CONFLICT", messageKey = "firewallConflict" });
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.ResourceExhausted)
        {
            Post(requestId, operation, "error", null, new { code = "DIAGNOSTIC_BUSY", messageKey = "diagnosticBusy" });
        }
        catch (Exception ex) when (ex is InvalidProtocolBufferException or FormatException or OverflowException ||
            ex is RpcException { StatusCode: StatusCode.InvalidArgument })
        {
            Post(requestId, operation, "error", null, new { code = "INVALID_ARGUMENT", messageKey = "invalidInput" });
        }
        catch (Exception ex) when (ex is RpcException or IOException or OperationCanceledException or System.ComponentModel.Win32Exception)
        {
            Post(requestId, operation, "error", null, new { code = "UNAVAILABLE", messageKey = "service.unavailable" });
        }
        finally
        {
            pending.Remove(requestId);
        }
    }

    internal void AllowExit() => exiting = true;

    internal void ShowFromTray()
    {
        if (closed) return;
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
#if WIREVANTA_ACCEPTANCE
        if (smokeReport is not null && smokeMode == "--smoke-shell")
        {
            File.WriteAllText(smokeReport, "PASS Existing WPF window handled a second-launch activation.");
            Application.Current.Shutdown();
        }
#endif
    }

    private void ApplyTray()
    {
        var visible = !IsSmoke;
        var serviceControls = FirewallElevation.IsInstalledImage() && WireVantaServiceControl.IsTrustedService();
        notifications.Configure(visible, DesktopProfile.Culture(profile.Current.Locale), ShowFromTray, () =>
        {
            AllowExit();
            Close();
        }, serviceControls ? ChangeServiceAsync : null);
#if WIREVANTA_ACCEPTANCE
        if (evidence is not null)
        {
            using var current = System.Diagnostics.Process.GetCurrentProcess();
            evidence.Record("TrayInitialized", FormattableString.Invariant(
                $"pid={current.Id}; session={current.SessionId}; requested={visible}; configured={notifications.ConfiguredVisible}; closeToTray={profile.Current.CloseToTray}; scmMenu={serviceControls}"));
        }
#endif
    }

    private async void ChangeServiceAsync(ServiceAction action)
    {
        if (changingService || closed) return;
        var culture = DesktopProfile.Culture(profile.Current.Locale);
        var label = NativeText.Get(ScmCommandRelay.ActionText(action), culture);
        if (MessageBox.Show(label + "?", "WireVanta", MessageBoxButton.YesNo, MessageBoxImage.Question,
            MessageBoxResult.No) != MessageBoxResult.Yes) return;
        changingService = true;
        var result = false;
        try
        {
            result = await ScmCommandRelay.RequestAsync(action, closingScope.Token);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or UnauthorizedAccessException)
        {
            // The native UI below reports an unverified outcome.
        }
        finally
        {
            changingService = false;
        }
        if (!closed)
        {
            MessageBox.Show(NativeText.Get(result ? "ServiceVerified" : "ServiceUnverified", culture), "WireVanta",
                MessageBoxButton.OK, result ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
    }

    private DesktopOptionsState ReadDesktop(string outcome)
    {
        var startup = DesktopProfile.ReadStartup();
        return new DesktopOptionsState
        {
            CloseToTray = profile.Current.CloseToTray,
            StartupAvailable = startup.Available,
            StartupEnabled = startup.Enabled,
            Outcome = outcome
        };
    }

    private DesktopOptionsState SaveDesktop(DesktopOptionsRequest request)
    {
        if (request.HasStartupEnabled && !DesktopProfile.TrySetStartup(request.StartupEnabled))
            return ReadDesktop("startup-unavailable");
        if (request.HasCloseToTray && request.CloseToTray != profile.Current.CloseToTray)
        {
            if (!profile.TrySave(profile.Current with { CloseToTray = request.CloseToTray })) return ReadDesktop("file-error");
            ApplyTray();
        }
        return ReadDesktop("ok");
    }

    private OperationsResult SetLocale(string locale)
    {
        if (locale == profile.Current.Locale) return new OperationsResult { Outcome = "ok" };
        if (!profile.TrySave(profile.Current with { Locale = locale })) return new OperationsResult { Outcome = "file-error" };
        ApplyTray();
        return new OperationsResult { Outcome = "ok" };
    }

    private void RestorePlacement(WindowPlacement? placement)
    {
        if (placement is null || !double.IsFinite(placement.Left) || !double.IsFinite(placement.Top) ||
            !double.IsFinite(placement.Width) || !double.IsFinite(placement.Height))
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            return;
        }
        var viewport = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        Width = Math.Clamp(placement.Width, MinWidth, Math.Max(MinWidth, viewport.Width));
        Height = Math.Clamp(placement.Height, MinHeight, Math.Max(MinHeight, viewport.Height));
        Left = Math.Clamp(placement.Left, viewport.Left - Width + 64, viewport.Right - 64);
        Top = Math.Clamp(placement.Top, viewport.Top, Math.Max(viewport.Top, viewport.Bottom - 64));
        WindowStartupLocation = WindowStartupLocation.Manual;
        if (placement.Maximized) WindowState = WindowState.Maximized;
    }

    private void RememberPlacement()
    {
        var bounds = RestoreBounds;
        if (bounds.IsEmpty || bounds.Width < MinWidth || bounds.Height < MinHeight) return;
        _ = profile.TrySave(profile.Current with
        {
            Window = new WindowPlacement(bounds.Left, bounds.Top, bounds.Width, bounds.Height, WindowState == WindowState.Maximized)
        });
    }

    private void Post(Guid requestId, string operation, string status, object? payload, object? error = null)
    {
        if (!closed && IsTrusted(browser.CoreWebView2.Source))
        {
            browser.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new
            {
                version = 1,
                type = "response",
                requestId,
                operation,
                timestampUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                status,
                payload,
                error
            }));
        }
    }

    private static bool IsTrusted(string? text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
        uri.Host == LocalHost && uri.IsDefaultPort && uri.UserInfo.Length == 0;
}
