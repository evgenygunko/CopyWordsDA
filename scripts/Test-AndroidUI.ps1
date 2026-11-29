$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent $PSScriptRoot

Push-Location $repositoryRoot
try {
    foreach ($command in @('dotnet', 'appium')) {
        if (-not (Get-Command $command -ErrorAction SilentlyContinue)) {
            throw "Install $command before running Android UI tests."
        }
    }
    $java = if ($env:OS -eq 'Windows_NT') { 'bin/java.exe' } else { 'bin/java' }
    if ([string]::IsNullOrWhiteSpace($env:JAVA_HOME) -or
        -not (Test-Path -LiteralPath (Join-Path $env:JAVA_HOME $java))) {
        throw 'Set JAVA_HOME to your JDK directory before running Android UI tests.'
    }
    $drivers = & appium driver list --installed --json
    if ($LASTEXITCODE -ne 0) { throw 'Unable to inspect installed Appium drivers.' }
    $installed = ($drivers -join "`n") | ConvertFrom-Json
    if (-not $installed.PSObject.Properties['uiautomator2']) {
        throw 'Install the Android driver with: appium driver install uiautomator2'
    }

    # Run deployment in a child process because it propagates native failures with exit.
    $powerShell = (Get-Process -Id $PID).Path
    & $powerShell -NoProfile -File (Join-Path $PSScriptRoot 'Deploy-App.ps1') -Platform Android
    if ($LASTEXITCODE -ne 0) { throw 'Android build/deployment failed; UI tests were not run.' }

    $results = Join-Path $repositoryRoot ("TestResults/AndroidUI/" + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
    New-Item -ItemType Directory -Path $results -Force | Out-Null
    Write-Host "UI test results: $results"
    & dotnet test tests/CopyWords.UITests.Android/CopyWords.UITests.Android.csproj --logger 'trx;LogFileName=android-ui.trx' --results-directory $results
    if ($LASTEXITCODE -ne 0) { throw "Android UI tests failed. See $results" }

    [xml] $report = Get-Content -LiteralPath (Join-Path $results 'android-ui.trx') -Raw
    $counters = $report.TestRun.ResultSummary.Counters
    if ([int] $counters.total -eq 0 -or [int] $counters.passed -ne [int] $counters.total) {
        throw "Android UI tests did not all pass (including skipped tests). See $results"
    }
    Write-Host 'Android UI tests passed. Rerun after any further code changes before creating or completing the PR.'
}
finally {
    Pop-Location
}
