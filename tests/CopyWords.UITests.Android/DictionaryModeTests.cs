using CopyWords.UITests.Shared;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Support.UI;

namespace CopyWords.UITests.Android;

[TestFixture]
public class DictionaryModeTests : BaseTest
{
    [Test]
    public void Settings_AnkiSettingsAreVisibleOnlyWhenDictionaryModeIsOff()
    {
        var wait = new WebDriverWait(App, TimeSpan.FromSeconds(10));
        var settingsButton = wait.Until(_ =>
        {
            var element = App.FindElement(MobileBy.AccessibilityId("SettingsToolbarItem"));
            return element.Displayed && element.Enabled ? element : null;
        });
        settingsButton!.Click();

        var dictionaryMode = wait.Until(_ =>
        {
            // MAUI exposes control AutomationIds as Android resource IDs.
            var element = FindByAutomationId("DictionaryModeSwitch");
            return element.Displayed && element.Enabled ? element : null;
        })!;
        var originalMode = IsDictionaryModeOn();

        try
        {
            // Establish visibility before checking absence, then verify both transitions.
            SetDictionaryMode(false);
            AssertAnkiSettingsVisible(true);
            SetDictionaryMode(true);
            AssertAnkiSettingsVisible(false);
            SetDictionaryMode(false);
            AssertAnkiSettingsVisible(true);
        }
        finally
        {
            try
            {
                SetDictionaryMode(originalMode);
            }
            finally
            {
                App.Navigate().Back();
            }
        }

        bool IsDictionaryModeOn() =>
            string.Equals(dictionaryMode.GetAttribute("checked"), "true", StringComparison.OrdinalIgnoreCase);

        void SetDictionaryMode(bool enabled)
        {
            if (IsDictionaryModeOn() != enabled)
            {
                dictionaryMode.Click();
            }

            Assert.That(wait.Until(_ => IsDictionaryModeOn() == enabled), Is.True,
                $"Dictionary mode should be {(enabled ? "ON" : "OFF")}.");
        }

        void AssertAnkiSettingsVisible(bool expected)
        {
            Assert.That(wait.Until(_ =>
                FindAllByAutomationId("AnkiSettingsTitle")
                    .Any(element => element.Displayed) == expected), Is.True,
                $"Anki settings should be {(expected ? "visible when Dictionary mode is OFF" : "hidden when Dictionary mode is ON")}.");
        }
    }
}
