namespace Klyroo.Display.Maui;

/// <summary>Opens a file or an address with the platform: <see cref="Launcher"/> hands it to the browser or to the app registered for it.</summary>
internal static class DisplayLauncher
{
    /// <summary>
    /// Opens <paramref name="src"/>: an absolute address (<c>https:</c>, <c>mailto:</c>...) as it is, a path or <c>file:</c> address of the device as a file.
    /// Nothing happens for an empty value, for an address <see cref="IsRefused"/> refuses, and when the platform cannot open it: the caller has nowhere to report it, so the page that
    /// holds the control keeps working.
    /// </summary>
    /// <param name="src">The address or path.</param>
    /// <param name="opener">Opens the address instead of the platform; for tests.</param>
    /// <returns>True when the platform accepted it.</returns>
    public static async Task<bool> OpenAsync(string? src, Func<string, Task>? opener = null)
    {
        if (string.IsNullOrWhiteSpace(src) || IsRefused(src)) return false;
        try
        {
            await (opener ?? OpenWithPlatform)(src);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Whether the address would run script or open a document of its own in the browser it is handed to: a <c>javascript:</c> or <c>vbscript:</c> address, or a <c>data:</c> address
    /// other than the safe media ones <see cref="FilePreviewService.SafeUrl"/> allows (so <c>data:text/html</c> is refused, <c>data:image/png</c> is not). The browser ignores tabs,
    /// line breaks and leading spaces in a scheme, so they are ignored here too. Paths, <c>file:</c>, <c>http:</c>, <c>https:</c>, <c>mailto:</c> and app schemes are kept.
    /// </summary>
    public static bool IsRefused(string src)
    {
        Span<char> scheme = stackalloc char[16];
        var length = 0;
        foreach (var ch in src)
        {
            if (ch <= ' ' || ch == '\u007F') continue;
            if (ch == ':')
            {
                var name = scheme[..length];
                if (name is "javascript" or "vbscript") return true;
                return name is "data" && FilePreviewService.SafeUrl(src) is null;
            }
            if (ch is '/' or '?' or '#' or '\\' || length == scheme.Length) return false;
            scheme[length++] = char.ToLowerInvariant(ch);
        }
        return false;
    }

    /// <summary>Whether the value is an address that is not a file of the device.</summary>
    public static bool IsRemote(string? src) =>
        Uri.TryCreate(src, UriKind.Absolute, out var uri) && uri.Scheme != Uri.UriSchemeFile;

    private static async Task OpenWithPlatform(string src)
    {
        if (IsRemote(src))
        {
            await Launcher.Default.OpenAsync(new Uri(src));
            return;
        }
        var path = Uri.TryCreate(src, UriKind.Absolute, out var file) && file.IsFile ? file.LocalPath : src;
        await Launcher.Default.OpenAsync(new OpenFileRequest(Path.GetFileName(path), new ReadOnlyFile(path)));
    }
}
