namespace Klyroo.Display;

/// <summary>
/// The attributes of the <c>iframe</c> in which <see cref="KlyFilePreviewProvider"/> shows a PDF with the built-in viewer of the browser. Set them for the
/// whole app in <see cref="KlyrooDisplayOptions.PdfFrame"/> or for one provider with its <c>PdfFrame</c> parameter. A <see langword="null"/> value leaves its
/// attribute out. The defaults keep the viewers of Chrome and Firefox working; the guide "Display untrusted files" says what else makes a user's file
/// safe to show, most of it on the server that sends the file.
/// </summary>
public sealed class PdfFrameOptions
{
    /// <summary>The <c>allow</c> attribute of the defaults: no camera, microphone, location or screen capture for what the frame loads.</summary>
    public const string DefaultAllow = "camera 'none'; microphone 'none'; geolocation 'none'; display-capture 'none'";

    /// <summary>
    /// The <c>sandbox</c> attribute: <see langword="null"/>, the default, for none. A sandboxed frame keeps a document that is not a PDF (an HTML file sent
    /// under a <c>.pdf</c> name) from running script with the rights of your page, but the PDF viewer of Chrome refuses any sandboxed frame, whatever
    /// the flags ("This page has been blocked by Chrome"), and the one of Firefox needs at least <c>allow-scripts allow-same-origin</c>, which gives a file of
    /// your own origin its rights back. Set it when <see cref="FilePreviewFile.Src"/> is a viewer page of your own (a pdf.js viewer on another origin), or when
    /// you accept that those browsers show no preview; otherwise send the file with <c>Content-Security-Policy: sandbox</c>, which the viewers accept.
    /// </summary>
    public string? Sandbox { get; set; }

    /// <summary>
    /// The <c>referrerpolicy</c> attribute: <c>no-referrer</c> by default, so the request for the file does not tell the file host the address of the page
    /// (which can hold identifiers). Set <see langword="null"/> for the policy of the page when the file host checks the <c>Referer</c> header (hotlink protection).
    /// </summary>
    public string? ReferrerPolicy { get; set; } = "no-referrer";

    /// <summary>
    /// The <c>allow</c> attribute (a permissions policy): <see cref="DefaultAllow"/> by default, which the PDF viewers do not use. It matters for a file served
    /// from the origin of your app, whose frame would otherwise get the permissions of your page. <see langword="null"/> leaves the attribute out.
    /// </summary>
    public string? Allow { get; set; } = DefaultAllow;
}
