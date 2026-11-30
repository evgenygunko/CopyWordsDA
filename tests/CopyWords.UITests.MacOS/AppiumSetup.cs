using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Mac;
using OpenQA.Selenium.Appium.Service;

namespace CopyWords.UITests.Shared;

public sealed class AppiumFixture : IDisposable
{
    private readonly AppiumLocalService service;

    public AppiumDriver App { get; }

    public string PackageId => "com.companyname.copywords.maui_unpackaged";

    public AppiumFixture()
    {
        if (!OperatingSystem.IsMacOS())
        {
            throw new PlatformNotSupportedException("The Mac2 UI tests require macOS.");
        }

        var options = new AppiumOptions
        {
            AutomationName = "Mac2",
            PlatformName = "Mac",
        };
        options.AddAdditionalAppiumOption("bundleId", PackageId);
        if (Environment.GetEnvironmentVariable("COPYWORDS_MACOS_APP_PATH") is { Length: > 0 } appPath)
        {
            options.AddAdditionalAppiumOption("appPath", appPath);
        }

        service = AppiumServerHelper.StartAppiumLocalServer();
        try
        {
            App = new MacDriver(service.ServiceUrl, options, TimeSpan.FromMinutes(3));
        }
        catch
        {
            service.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        try
        {
            App.Dispose();
        }
        finally
        {
            service.Dispose();
        }
    }
}
