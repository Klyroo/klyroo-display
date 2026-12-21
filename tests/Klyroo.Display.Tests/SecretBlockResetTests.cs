using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Display.Tests;

public sealed class SecretBlockResetTests : BunitContext
{
    public SecretBlockResetTests()
    {
        Services.AddKlyrooDisplay();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void A_new_value_is_masked_again()
    {
        var cut = Render<KlySecretBlock>(p => p.Add(x => x.Value, "sk_live_first_0001"));
        cut.Find("[data-slot=code-secret-toggle]").Click();
        Assert.Equal("sk_live_first_0001", cut.Find("[data-slot=code-value]").TextContent);

        cut.Render(p => p.Add(x => x.Value, "sk_live_second_0002"));

        Assert.Equal("••••••••0002", cut.Find("[data-slot=code-value]").TextContent);
        Assert.Equal("false", cut.Find("[data-slot=code-secret-toggle]").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void A_re_render_with_the_same_value_keeps_it_revealed()
    {
        var cut = Render<KlySecretBlock>(p => p.Add(x => x.Value, "sk_live_first_0001"));
        cut.Find("[data-slot=code-secret-toggle]").Click();

        cut.Render(p => p.Add(x => x.Label, "API key"));

        Assert.Equal("sk_live_first_0001", cut.Find("[data-slot=code-value]").TextContent);
    }
}
