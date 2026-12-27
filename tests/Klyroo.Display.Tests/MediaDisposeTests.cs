using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Xunit;

namespace Klyroo.Display.Tests;

public sealed class MediaDisposeTests : BunitContext
{
    private readonly BunitJSModuleInterop _media;

    public MediaDisposeTests()
    {
        Services.AddKlyrooDisplay();
        _media = JSInterop.SetupModule("./_content/Klyroo.Display/klyroo-display-media.js");
        _media.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public async Task A_player_whose_detach_call_fails_is_still_disposed_quietly()
    {
        _media.SetupVoid("detach", _ => true).SetException(new JSException("The element is gone."));
        var cut = Render<KlyAudioPlayer>(p => p.Add(x => x.Src, "/media/brief.mp3"));
        Assert.Single(_media.Invocations["attach"]);

        await cut.Instance.DisposeAsync();

        Assert.Single(_media.Invocations["detach"]);
    }

    [Fact]
    public async Task A_player_whose_detach_call_times_out_is_still_disposed_quietly()
    {
        _media.SetupVoid("detach", _ => true).SetCanceled();
        var cut = Render<KlyVideoPlayer>(p => p.Add(x => x.Src, "/media/clip.mp4"));

        await cut.Instance.DisposeAsync();

        Assert.Single(_media.Invocations["detach"]);
    }
}
