using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Klyroo.Display.Internal;

/// <summary>Says in the log, in Development and once per mistake, what makes a preview show nothing without an error, and how to fix it.</summary>
internal sealed class DisplayWarnings(ILoggerFactory? loggers, Func<string?> environment, Action<Action>? later = null)
{
    private readonly ConcurrentDictionary<string, byte> _said = new(StringComparer.Ordinal);

    /// <summary>Only in Development: elsewhere nothing is checked.</summary>
    public bool Enabled { get; } = loggers is not null && string.Equals(environment(), "Development", StringComparison.OrdinalIgnoreCase);

    public static DisplayWarnings Create(IServiceProvider services) => new(
        services.GetService<ILoggerFactory>(),
        () => Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT"));

    /// <summary>An overlay was opened: says so when, a moment later, it is still open and nothing has ever been there to show it. A provider that renders after the page that opened it has the time to come.</summary>
    public void ExpectProvider(string service, string provider, string consequence, Func<bool> unseen)
    {
        if (!Enabled) return;
        if (later is null) _ = LaterAsync(Check);
        else later(Check);

        void Check()
        {
            if (!unseen()) return;
            Say($"provider|{service}",
                $"{service} opened {consequence}, because no {provider} shares its services. Add <{provider} @rendermode=\"InteractiveServer\" /> to the layout, next to @Body, with the render mode of your pages, "
                + $"or <{provider} /> to the page that opens it. A provider without a render mode in a static layout has its own services.");
        }
    }

    private static async Task LaterAsync(Action check)
    {
        await Task.Delay(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
        check();
    }

    // Once per mistake, and never more than a page of them.
    private void Say(string key, string message)
    {
        if (_said.Count >= 50 || !_said.TryAdd(key, 0)) return;
        loggers!.CreateLogger("Klyroo.Display").LogWarning("{Message}", message);
    }
}
