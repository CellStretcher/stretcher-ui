using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(StretcherUI.Tests.TestAppBuilder))]

namespace StretcherUI.Tests;

public class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
