# UI tests

The Windows and Android NUnit projects compile the test and helper sources in
this directory. Add cross-platform tests here; keep driver capabilities in each
platform project's AppiumSetup.cs. The shared project is a source container,
matching the example's linked-source approach.

## Prerequisites

- Install Appium and the platform driver: Wincore for Windows (the existing
  CopyWords configuration), or UiAutomator2 for Android.
- Install the Windows app before testing. AppiumFixture.PackageId is the existing
  CopyWords Debug app ID; update it in the Windows AppiumSetup.cs for another build.
- For Android, install the driver with `appium driver install uiautomator2`.
  Set ANDROID_HOME to the Android SDK directory and JAVA_HOME to the JDK directory.
  Restart Visual Studio after changing user environment variables.
- Boot an emulator and deploy the Debug app using `npm run deploy:android`
  or Visual Studio with F5.
  Setup uses the installed `com.companyname.copywords.maui_unpackaged` package
  with `noReset=true` to preserve MAUI fast-deployment files and
  `forceAppLaunch=true` to start on the main page for each fixture. Its generated
  activity name is recorded in Android AppiumSetup.cs; if it changes, update it
  from `source/CopyWords.MAUI/obj/Debug/net11.0-android/AndroidManifest.xml`.
  Configure a device ID or emulator in Android AppiumSetup.cs if needed.

As in the example, AppiumFixture starts a local server on 127.0.0.1:4723 and
disposes it when finished. To use a manually started server, comment out the
StartAppiumLocalServer call in the platform's AppiumSetup.cs.

Run from the repository root:

```powershell
# Build, deploy, and run tests (no Visual Studio required).
npm run test:ui:android
npm run test:ui:windows

# Build and deploy only.
npm run deploy:android
npm run deploy:windows

# Run tests against an already deployed app.
dotnet test tests/CopyWords.UITests.Windows/CopyWords.UITests.Windows.csproj

dotnet test tests/CopyWords.UITests.Android/CopyWords.UITests.Android.csproj
```

### Optional Android check before a PR

`npm run test:ui:android` invokes `scripts/Test-AndroidUI.ps1` using Windows
PowerShell on Windows and PowerShell 7 (`pwsh`) on macOS. Set `ANDROID_HOME` and
`JAVA_HOME`, install Appium and UiAutomator2, and start exactly one authorized
Android device or emulator before running it. To install the Android test tools
with a Node.js version that supports Appium 3, run `npm install -g appium@3` and
`appium driver install uiautomator2`. The script checks prerequisites,
builds and installs the current Debug app using `Deploy-App.ps1`, then runs the
Android tests. It preserves existing app data and MAUI fast-deployment files.
UI tests can modify the Debug app's settings; use a dedicated test emulator.

Each test run writes a TRX report under the ignored
`TestResults/AndroidUI/<timestamp>/` directory. Failed tests attempt to attach a
screenshot to the test result; setup failures may have no screenshot. Failures,
skipped tests, and empty test runs fail the command.

`AGENTS.md` directs Codex to ask whether to run this check before creating or
completing a PR. If the user opts in, Codex verifies that all tests pass and reruns
them after further application or test changes. If a run is blocked or fails,
Codex reports the outcome and asks whether to proceed. The PR description records
the test result or the user's choice to skip. Other validation requirements and
Azure DevOps branch policies still apply.

The npm commands require Node.js/npm and PowerShell. They build Debug apps
matching the package IDs in AppiumSetup.cs. The Windows-specific commands require
Windows PowerShell. Windows deployment
requires the Windows SDK (MakeAppx), builds an unsigned x64 MSIX, extracts it
into the ignored build output, and registers its manifest for the current user.
Enable Windows Developer Mode and close CopyWords before redeploying it.
Build or deployment failures stop the command before tests run.

NUnit OneTimeSetUp and OneTimeTearDown create and dispose AppiumFixture once per
test fixture, replacing the example's xUnit fixture injection. BaseTest retains
the example's wait, lookup, alert, and application lifecycle helpers.
Tests run sequentially within each runner; run the two projects separately
when sharing a local Appium port.
