using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;
using OpenQA.Selenium.Appium.Service;

namespace CopyWords.UITests.Shared;

public class AppiumFixture : IDisposable
{
    private readonly AppiumDriver? session;
    private readonly AppiumLocalService? service;

    public AppiumDriver App => session ?? throw new NullReferenceException("AppiumDriver is null");

    public string PackageId => "com.companyname.copywords.maui_unpackaged";

    public AppiumFixture()
    {
        try
        {
            // If you started an Appium server manually, make sure to comment out the next line
            // This line starts a local Appium server for you as part of the test run
#if !BROWSERSTACK
            service = AppiumServerHelper.StartAppiumLocalServer();

            var androidOptions = new AppiumOptions
            {
                // Specify UIAutomator2 as the driver, typically don't need to change this
                AutomationName = "UIAutomator2",
                // Always Android for Android
                PlatformName = "Android",
            };

            // DEBUG BUILD SETUP: use the app already deployed by Visual Studio.
            // Preserve the libraries installed by MAUI fast deployment.
            androidOptions.AddAdditionalAppiumOption("noReset", true);
            // Start on the main page even if the previous run left Settings open.
            androidOptions.AddAdditionalAppiumOption("forceAppLaunch", true);
            androidOptions.AddAdditionalAppiumOption("appPackage", PackageId);
            // Generated activity name from the Android build's AndroidManifest.xml.
            androidOptions.AddAdditionalAppiumOption("appActivity", "crc640ebd50e47dd335a2.MainActivity");

            // Specifying the avd option will boot the emulator for you
            // make sure there is an emulator with the name below
            // If not specified, make sure you have an emulator booted
            //androidOptions.AddAdditionalAppiumOption("avd", "pixel_5_-_api_33");

            // Note there are many more options that you can use to influence the app under test according to your needs
            session = new AndroidDriver(androidOptions);
#else
            session = new AndroidDriver(new Uri("http://127.0.0.1:4723/wd/hub"), new AppiumOptions());
#endif
        }
        catch
        {
            Dispose();

            throw;
        }

        Assert.That(session, Is.Not.Null);
    }

    public void Dispose()
    {
        session?.Quit();

        // If an Appium server was started locally above, make sure we clean it up here
        AppiumServerHelper.DisposeAppiumLocalServer(service);
    }
}
