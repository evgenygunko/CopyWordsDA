using CopyWords.UITests.Shared;
using OpenQA.Selenium.Support.UI;

namespace CopyWords.UITests.MacOS;

[TestFixture]
public class AnkiSettingsTests : BaseTest
{
    [Test]
    public void Settings_AnkiMediaPathIsEnabledOnlyWhenAnkiIsOn()
    {
        var wait = new WebDriverWait(App, TimeSpan.FromSeconds(10));
        wait.Until(_ => FindByAutomationId("SettingsToolbarItem")).Click();

        var ankiOption = wait.Until(_ => FindByAutomationId("ShowAnkiButtonCheckBox"));
        bool originalValue = IsAnkiOn();
        try
        {
            SetAnkiOption(false);
            SetAnkiOption(true);
            SetAnkiOption(false);
        }
        finally
        {
            try
            {
                SetAnkiOption(originalValue);
            }
            finally
            {
                ClickMacSettingsButton("CancelSettingsButton");
            }
        }

        bool IsAnkiOn() => ankiOption.GetAttribute("value") == "1";

        void SetAnkiOption(bool enabled)
        {
            if (IsAnkiOn() != enabled)
            {
                ankiOption.Click();
            }

            wait.Message = $"The Anki media path should be {(enabled ? "enabled" : "disabled")}.";
            wait.Until(_ => IsAnkiOn() == enabled &&
                FindByAutomationId("AnkiMediaPathEntry").Enabled == enabled);
        }
    }
}
