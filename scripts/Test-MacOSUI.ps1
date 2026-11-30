$ErrorActionPreference = 'Stop'
if (-not $IsMacOS) { throw 'The macOS UI tests require macOS.' }

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$originalAppPath = $env:COPYWORDS_MACOS_APP_PATH

Push-Location $repositoryRoot
try {
    foreach ($command in @('dotnet', 'appium', 'xcodebuild')) {
        if (-not (Get-Command $command -ErrorAction SilentlyContinue)) {
            throw "Install $command before running macOS UI tests."
        }
    }

    $drivers = & appium driver list --installed --json
    if ($LASTEXITCODE -ne 0) { throw 'Unable to inspect installed Appium drivers.' }
    $installed = ($drivers -join "`n") | ConvertFrom-Json
    if (-not $installed.PSObject.Properties['mac2']) {
        throw 'Install the macOS driver with: appium driver install mac2'
    }

    $architecture = [System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString().ToLowerInvariant()
    $runtime = "maccatalyst-$architecture"
    $framework = 'net11.0-maccatalyst'
    & dotnet build source/CopyWords.MAUI/CopyWords.MAUI.csproj -c Debug -f $framework -r $runtime
    if ($LASTEXITCODE -ne 0) { throw 'Mac Catalyst build failed; UI tests were not run.' }

    $appPath = Join-Path $repositoryRoot "source/CopyWords.MAUI/bin/Debug/$framework/$runtime/CopyWords.app"
    if (-not (Test-Path -LiteralPath $appPath -PathType Container)) {
        throw "The Mac Catalyst build did not produce the expected app bundle at $appPath."
    }
    $env:COPYWORDS_MACOS_APP_PATH = $appPath

    $results = Join-Path $repositoryRoot ("TestResults/MacOSUI/" + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
    New-Item -ItemType Directory -Path $results -Force | Out-Null
    Write-Host "UI test results: $results"
    & dotnet test tests/CopyWords.UITests.MacOS/CopyWords.UITests.MacOS.csproj --logger 'trx;LogFileName=macos-ui.trx' --results-directory $results
    if ($LASTEXITCODE -ne 0) { throw "macOS UI tests failed. See $results" }

    [xml] $report = Get-Content -LiteralPath (Join-Path $results 'macos-ui.trx') -Raw
    $counters = $report.TestRun.ResultSummary.Counters
    if ([int] $counters.total -eq 0 -or [int] $counters.passed -ne [int] $counters.total) {
        throw "macOS UI tests did not all pass. See $results"
    }
    Write-Host 'macOS UI tests passed.'
}
finally {
    $env:COPYWORDS_MACOS_APP_PATH = $originalAppPath
    Pop-Location
}
