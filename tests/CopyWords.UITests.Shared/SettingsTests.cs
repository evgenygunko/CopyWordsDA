using NUnit.Framework;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;
using OpenQA.Selenium.Support.UI;

namespace CopyWords.UITests.Shared;

[TestFixture]
public class SettingsTests : BaseTest
{
    [Test]
    public void SettingsDialog_CanBeOpened()
    {
        var wait = new WebDriverWait(App, TimeSpan.FromSeconds(10));
        var settingsButton = wait.Until(_ =>
        {
            var element = App.FindElement(MobileBy.AccessibilityId("SettingsToolbarItem"));
            return element.Displayed && element.Enabled ? element : null;
        });
        settingsButton!.Click();

        var settingsTitle = wait.Until(_ =>
        {
            // A missing accessibility ID during navigation should be retried by the wait.
            // The base helper falls back to an ID lookup, which Wincore rejects for this ID.
            // Android Shell exposes the heading text, but not the ContentPage automation ID.
            var element = App is AndroidDriver
                ? App.FindElement(MobileBy.AndroidUIAutomator("new UiSelector().className(\"android.widget.TextView\").text(\"Settings\")"))
                : App.FindElement(MobileBy.AccessibilityId("SettingsTitle"));
            return element.Displayed ? element : null;
        });

        Assert.That(settingsTitle!.Displayed, Is.True);
    }
}
