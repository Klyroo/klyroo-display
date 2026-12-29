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

    private static (BunitContext Context, LogLines Log) Start(bool interactive, string environment = "Development")
    {
        var log = new LogLines();
        var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddSingleton(new DisplayWarnings(log, () => environment, TimeSpan.FromMilliseconds(20)));
        context.Services.AddKlyrooDisplay();
        context.SetRendererInfo(new RendererInfo(interactive ? "Server" : "Static", interactive));
        return (context, log);
    }

    private static readonly FilePreviewFile File = new() { Src = "/a.png", Name = "a.png" };

    private static readonly TimeSpan Longer = TimeSpan.FromMilliseconds(200);

    [Fact]
    public async Task A_file_opened_without_a_provider_is_said_once()
    {
        var (context, log) = Start(interactive: true);
        await using var _ = context;
        var preview = context.Services.GetRequiredService<FilePreviewService>();
        preview.Open(File);
        preview.Open(File);
        await Task.Delay(Longer, Xunit.TestContext.Current.CancellationToken);
        var line = Assert.Single(log.Lines);
        Assert.StartsWith("Warning: FilePreviewService opened a file that nothing shows", line);
        Assert.Contains("<KlyFilePreviewProvider @rendermode=\"InteractiveServer\" />", line);
    }

    [Fact]
    public async Task A_provider_that_comes_after_a_file_closed_at_once_and_an_own_overlay_say_nothing()
    {
        var (context, log) = Start(interactive: true);
        await using var _ = context;
        var preview = context.Services.GetRequiredService<FilePreviewService>();
        preview.Open(File);
        preview.Close();
        await Task.Delay(Longer, Xunit.TestContext.Current.CancellationToken);
        preview.Changed += Shown;
        preview.Open(File);
        await Task.Delay(Longer, Xunit.TestContext.Current.CancellationToken);
        preview.Changed -= Shown;
        preview.Open(File);
        context.Render<KlyFilePreviewProvider>();
        await context.DisposeComponentsAsync();
        await Task.Delay(Longer, Xunit.TestContext.Current.CancellationToken);
        Assert.Empty(log.Lines);

        static void Shown() { }
    }

    [Fact]
    public async Task Nothing_is_said_outside_Development()
    {
        var (context, log) = Start(interactive: true, environment: "Production");
        await using var _ = context;
        context.Services.GetRequiredService<FilePreviewService>().Open(File);
        await Task.Delay(Longer, Xunit.TestContext.Current.CancellationToken);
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
}
