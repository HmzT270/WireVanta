using System.IO;
using System.Text.Json;
using System.Windows;
using FluentValidation;
using Json.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.Web.WebView2.Wpf;
using Serilog;

namespace WireVanta.Feasibility;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        using var logger = new LoggerConfiguration().WriteTo.Console().CreateLogger();
        using var database = new ProbeDatabase();
        database.Database.OpenConnection();
        database.Database.EnsureCreated();
        database.Items.Add(new ProbeItem(1, 4096));
        database.SaveChanges();

        var engineVersion = database.Database.SqlQueryRaw<string>("SELECT sqlite_version() AS Value").Single();
        var item = database.Items.Single();
        var validator = new InlineValidator<ProbeItem>();
        validator.RuleFor(value => value.Bytes).GreaterThan(0L);
        var schema = JsonSchema.FromText("""{"type":"integer","minimum":1}""");
        if (engineVersion != "3.53.3" || item.Bytes != 4096 ||
            !validator.Validate(item).IsValid || !schema.Evaluate(JsonSerializer.SerializeToElement(item.Bytes)).IsValid)
        {
            throw new InvalidOperationException($"Unexpected compatibility result. SQLite {engineVersion}.");
        }

        _ = typeof(BenchmarkDotNet.Attributes.BenchmarkAttribute);
        _ = typeof(NetArchTest.Rules.Types);
        logger.Information("EF Core, native SQLite {SQLiteVersion}, Serilog, FluentValidation and JSON Schema verified.", engineVersion);
        return args.SequenceEqual(["--webview"]) ? VerifyWebView() : 0;
    }

    private static int VerifyWebView()
    {
        var profile = Path.Combine(AppContext.BaseDirectory, $"webview2-probe-profile-{Guid.NewGuid():N}");
        using var browser = new WebView2 { CreationProperties = new CoreWebView2CreationProperties { UserDataFolder = profile } };
        var app = new Application();
        var window = new Window
        {
            Title = "WireVanta WebView2 feasibility",
            Width = 400,
            Height = 200,
            Content = browser
        };
        var exitCode = 1;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var stop = timeout.Token.Register(() => app.Dispatcher.InvokeAsync(window.Close));
        window.Loaded += async (_, _) =>
        {
            try
            {
                Console.WriteLine("Initializing the installed WebView2 Runtime.");
                await browser.EnsureCoreWebView2Async().WaitAsync(timeout.Token);
                Console.WriteLine($"WebView2 initialized ({browser.CoreWebView2.Environment.BrowserVersionString}).");
                var loaded = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                browser.NavigationCompleted += (_, result) => loaded.TrySetResult(result.IsSuccess);
                browser.NavigateToString("<!doctype html><html><body><main>WireVanta</main></body></html>");
                if (!await loaded.Task.WaitAsync(timeout.Token) ||
                    await browser.ExecuteScriptAsync("document.querySelector('main').textContent") != "\"WireVanta\"")
                {
                    throw new InvalidOperationException("The WebView2 probe did not render its local HTML.");
                }

                Console.WriteLine($"WebView2 local render verified ({browser.CoreWebView2.Environment.BrowserVersionString}).");
                exitCode = 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
            }
            finally
            {
                window.Close();
            }
        };
        app.Run(window);
        return exitCode;
    }

    private sealed class ProbeDatabase : DbContext
    {
        public DbSet<ProbeItem> Items => Set<ProbeItem>();

        protected override void OnConfiguring(DbContextOptionsBuilder builder)
        {
            builder.UseSqlite("Data Source=:memory:");
        }
    }

    private sealed record ProbeItem(int Id, long Bytes);
}
