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

namespace WireVanta.Desktop;

internal sealed class DesktopWindow : Window
{
    internal const string LocalHost = "app.wirevanta.local";
    private readonly LocalHealthClient client;
    private readonly string? smokeReport;
    private readonly bool smokeTelemetry;
    private readonly WebView2 browser = new();
    private readonly Dictionary<Guid, CancellationTokenSource> pending = [];
    private readonly JsonSchema schema;
    private readonly NotificationTray notifications = new();
    private static readonly JsonFormatter ProtoJson = new(new JsonFormatter.Settings(formatDefaultValues: true));
    private bool closed;

    public DesktopWindow(LocalHealthClient client, string? dataRoot, string? smokeReport, bool smokeTelemetry)
    {
        this.client = client;
        this.smokeReport = smokeReport;
        this.smokeTelemetry = smokeTelemetry;
        using var resource = typeof(DesktopWindow).Assembly.GetManifestResourceStream("WireVanta.BridgeRequest")
            ?? throw new InvalidOperationException("Bridge schema resource is missing.");
        using var reader = new StreamReader(resource);
        schema = JsonSchema.FromText(reader.ReadToEnd());
        Title = "WireVanta";
        Width = 1120;
        Height = 720;
        MinWidth = 640;
        MinHeight = 420;
        browser.CreationProperties = new CoreWebView2CreationProperties
        {
            UserDataFolder = dataRoot is null
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WireVanta", "WebView2")
                : Path.Combine(dataRoot, "WebView2")
        };
        Content = browser;
        Loaded += InitializeAsync;
        Closed += (_, _) =>
        {
            closed = true;
            foreach (var cancellation in pending.Values)
            {
                cancellation.Cancel();
            }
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
            core.WebMessageReceived += HandleMessageAsync;
            core.Navigate($"https://{LocalHost}/index.html");
        }
        catch (Exception ex)
        {
            if (!closed)
            {
                Content = new TextBlock { Text = "WireVanta requires the Microsoft Edge WebView2 Runtime.", Margin = new Thickness(24) };
            }
            if (smokeReport is not null)
            {
                File.WriteAllText(smokeReport, $"FAIL {ex.GetType().Name}");
                Application.Current.Shutdown(1);
            }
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

        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(operation is "firewall.request" or "report.export" ? 122 : 5));
        pending.Add(requestId, cancellation);
        try
        {
            var deadline = DateTime.UtcNow.AddSeconds(5);
            IMessage? result = operation switch
            {
                "telemetry.get" => await client.GetTelemetryAsync(cancellation.Token),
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
                _ => null
            };
            if (result is not null)
            {
                if (result is FirewallSnapshot firewall && !FirewallElevation.IsInstalledImage())
                {
                    firewall.CanModify = false;
                }
                using var payload = JsonDocument.Parse(ProtoJson.Format(result));
                Post(requestId, operation, "ok", payload.RootElement);
                if (smokeReport is not null && smokeTelemetry &&
                    result is WireVanta.Contracts.V1.TelemetrySnapshot { ObservedUtcMs: > 0 } telemetry &&
                    telemetry.Adapters.Count > 0 && telemetry.Adapters.Any(adapter => adapter.HasDownloadPerSecond))
                {
                    File.WriteAllText(smokeReport, "PASS WebView2 requested and received actual adapter rates over gRPC Named Pipes.");
                    Application.Current.Shutdown();
                }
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
            if (smokeReport is not null && !smokeTelemetry && health.State == "ready")
            {
                File.WriteAllText(smokeReport, "PASS WebView2 JSON bridge received ready over gRPC Named Pipes.");
                Application.Current.Shutdown();
            }
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.PermissionDenied)
        {
            Post(requestId, operation, "error", null, new { code = "PERMISSION_REQUIRED", messageKey = "service.permissionRequired" });
        }
        catch (InvalidDataException)
        {
            Post(requestId, operation, "error", null, new { code = "VERSION_MISMATCH", messageKey = "service.versionMismatch" });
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
