using Bunit;
using Klyroo.Display.Internal;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Klyroo.Display.Tests;

/// <summary>What the log tells a developer about a mistake that renders without an error.</summary>
public class DisplayWarningsTests
{
    private sealed class LogLines : ILoggerFactory, ILogger
    {
        public List<string> Lines { get; } = [];
        public void AddProvider(ILoggerProvider provider) { }
        public ILogger CreateLogger(string categoryName) => this;
        public void Dispose() { }
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lock (Lines) Lines.Add($"{logLevel}: {formatter(state, exception)}");
        }
    }

    /// <summary>The checks the library does a moment later. They run when the test says so, never by the clock: how busy the machine is changes nothing.</summary>
    private sealed class Checks
    {
        private readonly List<Action> _waiting = [];
        public void Add(Action check) => _waiting.Add(check);

        /// <summary>Runs the checks that wait, and says how many there were.</summary>
        public int Run()
        {
            var checks = _waiting.ToArray();
            _waiting.Clear();
            foreach (var check in checks) check();
            return checks.Length;
        }
    }

    private static (BunitContext Context, LogLines Log, Checks Checks) Start(bool interactive, string environment = "Development")
    {
        var log = new LogLines();
        var checks = new Checks();
        var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddSingleton(new DisplayWarnings(log, () => environment, checks.Add));
        context.Services.AddKlyrooDisplay();
        context.SetRendererInfo(new RendererInfo(interactive ? "Server" : "Static", interactive));
        return (context, log, checks);
    }

    private static readonly FilePreviewFile File = new() { Src = "/a.png", Name = "a.png" };

    [Fact]
    public async Task A_file_opened_without_a_provider_is_said_once()
    {
        var (context, log, checks) = Start(interactive: true);
        await using var _ = context;
        var preview = context.Services.GetRequiredService<FilePreviewService>();
        preview.Open(File);
        preview.Open(File);
        Assert.Equal(2, checks.Run());
        var line = Assert.Single(log.Lines);
        Assert.StartsWith("Warning: FilePreviewService opened a file that nothing shows", line);
        Assert.Contains("<KlyFilePreviewProvider @rendermode=\"InteractiveServer\" />", line);
    }

    [Fact]
    public async Task A_provider_that_comes_after_a_file_closed_at_once_and_an_own_overlay_say_nothing()
    {
        var (context, log, checks) = Start(interactive: true);
        await using var _ = context;
        var preview = context.Services.GetRequiredService<FilePreviewService>();
        preview.Open(File);
        preview.Close();
        Assert.Equal(1, checks.Run());
        preview.Changed += Shown;
        preview.Open(File);
        Assert.Equal(1, checks.Run());
        preview.Changed -= Shown;
        preview.Open(File);
        context.Render<KlyFilePreviewProvider>();
        await context.DisposeComponentsAsync();
        Assert.Equal(1, checks.Run());
        Assert.Empty(log.Lines);

        static void Shown() { }
    }

    [Fact]
    public async Task Nothing_is_said_outside_Development()
    {
        var (context, log, checks) = Start(interactive: true, environment: "Production");
        await using var _ = context;
        context.Services.GetRequiredService<FilePreviewService>().Open(File);
        Assert.Equal(0, checks.Run());
        Assert.Empty(log.Lines);
    }

    [Fact]
    public async Task A_missing_registration_names_the_call()
    {
        await using var context = new BunitContext();
        context.SetRendererInfo(new RendererInfo("Static", false));
        Assert.Contains("AddKlyrooDisplay()", Assert.Throws<InvalidOperationException>(() => context.Render<KlyFilePreviewProvider>()).Message);
        Assert.Contains("AddKlyrooDisplay()", Assert.Throws<InvalidOperationException>(() => context.Render<KlySecretBlock>()).Message);
    }

    [Fact]
    public async Task Without_a_test_in_charge_the_check_comes_by_itself()
    {
        var log = new LogLines();
        new DisplayWarnings(log, () => "Development").ExpectProvider("FilePreviewService", "Provider", "something", () => true);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(Xunit.TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(60));
        while (true)
        {
            lock (log.Lines) if (log.Lines.Count > 0) break;
            await Task.Delay(20, limit.Token);
        }
        Assert.Contains("FilePreviewService opened something", Assert.Single(log.Lines));
    }
}
