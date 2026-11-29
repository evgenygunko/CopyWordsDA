using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;
using OpenQA.Selenium.Appium.Android.Enums;
using OpenQA.Selenium.Support.UI;

namespace CopyWords.UITests.Shared;

[TestFixture("Danish", "haj", false)]
[TestFixture("Spanish", "casa", true)]
public class DictionaryLookupTests(string dictionary, string word, bool expectMeaningImage) : BaseTest
{
    private const string DanishOption = "DictionaryOptionDanish";
    private const string SpanishOption = "DictionaryOptionSpanish";
    private const string DictionaryToolbarItem = "DictionaryToolbarItem";

    [Test]
    public void Lookup_ShowsHeadwordAndEnablesSoundButtons()
    {
        bool isAndroid = App is AndroidDriver;
        bool useSuggestion = dictionary == "Spanish";
        string ankiOption = isAndroid ? "DictionaryModeSwitch" : "ShowAnkiButtonCheckBox";
        var wait = new WebDriverWait(App, TimeSpan.FromSeconds(15));
        wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));

        Clickable("SettingsToolbarItem").Click();
        bool originalAnkiOption = IsChecked(Clickable(ankiOption));
        bool originalDanishOption = IsChecked(Clickable(DanishOption));
        bool originalSpanishOption = IsChecked(Clickable(SpanishOption));
        bool ankiOptionForLookup = !isAndroid;

        SetChecked(ankiOption, ankiOptionForLookup);
        // The dictionary picker opens only when both dictionaries are enabled.
        SetChecked(DanishOption, true);
        SetChecked(SpanishOption, true);
        CloseSettings();

        try
        {
            Clickable(DictionaryToolbarItem).Click();
            By dictionaryOption = isAndroid
                ? MobileBy.AndroidUIAutomator($"new UiSelector().text(\"{dictionary}\")")
                : By.Name(dictionary);
            wait.Message = $"The dictionary picker should offer {dictionary}.";
            wait.Until(_ => App.FindElements(dictionaryOption).FirstOrDefault(option =>
                option.Displayed && option.Enabled &&
                (isAndroid || option.GetAttribute("AutomationId") != DictionaryToolbarItem)))!.Click();

            FocusLookupInput();
            App.SwitchTo().ActiveElement().Clear();
            // Clearing a previous lookup can move focus out of the autocomplete.
            FocusLookupInput();
            var input = App.SwitchTo().ActiveElement();
            input.SendKeys(word);
            if (useSuggestion)
            {
                if (App is AndroidDriver androidWithPopup)
                {
                    // Syncfusion displays the suggestions in a separate Android window.
                    androidWithPopup.SetSetting("enableMultiWindows", true);
                }

                By suggestion = isAndroid
                    ? By.XPath($"//android.widget.TextView[@text='{word}']")
                    : By.XPath($"//Text[@Name='{word}']");
                wait.Message = $"The autocomplete should offer '{word}'.";
                wait.Until(_ => App.FindElements(suggestion)
                    .FirstOrDefault(element => element.Displayed && element.Enabled))!.Click();

                wait.Message = "The autocomplete dropdown should close after selecting a suggestion.";
                wait.Until(_ => !App.FindElements(suggestion).Any(element => element.Displayed));
            }
            else if (App is AndroidDriver android)
            {
                android.PressKeyCode((int)AndroidKeyCode.Keycode_ENTER);
            }
            else
            {
                input.SendKeys(Keys.Enter);
            }

            wait.Message = $"The lookup should display a headword containing '{word}'.";
            wait.Until(_ =>
            {
                var label = FindByAutomationId("HeadwordLabel");
                string text = isAndroid ? label.Text : label.GetAttribute("Name");
                return label.Displayed && text.Contains(word, StringComparison.OrdinalIgnoreCase);
            });

            Clickable("PlaySoundButton");
            // The standalone Save sound button is available on desktop.
            if (!isAndroid)
            {
                Clickable("SaveSoundButton");
            }

            if (expectMeaningImage)
            {
                // The definition can appear before its remote illustration finishes loading.
                var imageWait = new WebDriverWait(App, TimeSpan.FromSeconds(45))
                {
                    Message = $"The meanings for '{word}' should display at least one image."
                };
                imageWait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
                imageWait.Until(_ =>
                {
                    var images = isAndroid
                        ? FindAllByAutomationId("MeaningImage")
                        : App.FindElements(MobileBy.AccessibilityId("MeaningImage"));
                    return images.Any(image => image.Displayed && image.Size is { Width: > 0, Height: > 0 });
                });
            }
        }
        finally
        {
            if (originalAnkiOption != ankiOptionForLookup || !originalDanishOption || !originalSpanishOption)
            {
                Clickable("SettingsToolbarItem").Click();
                SetChecked(ankiOption, originalAnkiOption);
                SetChecked(DanishOption, originalDanishOption);
                SetChecked(SpanishOption, originalSpanishOption);
                CloseSettings();
            }
        }

        void FocusLookupInput()
        {
            var autocomplete = Clickable("LookupAutocomplete");
            var editor = isAndroid
                ? autocomplete.FindElement(By.ClassName("android.widget.EditText"))
                : autocomplete;
            editor.Click();
        }

        AppiumElement Clickable(string id)
        {
            wait.Message = $"{id} should be visible and enabled.";
            return wait.Until(_ =>
            {
                var element = FindByAutomationId(id);
                return element.Displayed && element.Enabled ? element : null;
            })!;
        }

        bool IsChecked(AppiumElement element) => isAndroid
            ? string.Equals(element.GetAttribute("checked"), "true", StringComparison.OrdinalIgnoreCase)
            : element.Selected;

        void SetChecked(string id, bool value)
        {
            var element = Clickable(id);
            if (IsChecked(element) != value)
            {
                element.Click();
            }

            wait.Message = $"{id} should be {(value ? "checked" : "unchecked")}.";
            wait.Until(_ => IsChecked(FindByAutomationId(id)) == value);
        }

        void CloseSettings()
        {
            if (isAndroid)
            {
                App.Navigate().Back();
            }
            else
            {
                // Invoke also works when Save is below the visible part of the settings page.
                App.ExecuteScript("windows: invoke", FindByAutomationId("SaveSettingsButton"));
            }

            Clickable(DictionaryToolbarItem);
        }
    }
}
