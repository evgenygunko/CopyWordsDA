param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('Android', 'Windows')]
    [string] $Platform
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repositoryRoot 'source/CopyWords.MAUI/CopyWords.MAUI.csproj'

Push-Location $repositoryRoot
try {
    if ($Platform -eq 'Android') {
        if ([string]::IsNullOrWhiteSpace($env:ANDROID_HOME)) {
            throw 'Set ANDROID_HOME to your Android SDK directory before deploying.'
        }
        $adbExecutable = if ($env:OS -eq 'Windows_NT') { 'adb.exe' } else { 'adb' }
        $adb = Join-Path $env:ANDROID_HOME "platform-tools/$adbExecutable"
        if (-not (Test-Path -LiteralPath $adb)) {
            throw 'Set ANDROID_HOME to your Android SDK directory before deploying.'
        }
        $devices = @(& $adb devices)
        if ($LASTEXITCODE -ne 0) {
            exit $LASTEXITCODE
        }
        $connectedDevices = @($devices | Where-Object { $_ -match '\sdevice$' })
        if ($connectedDevices.Count -ne 1) {
            throw 'Start one Android emulator or connect one authorized device before deploying.'
        }

        # Install also builds the app and deploys MAUI fast-deployment files.
        # Appium launches the installed app when the UI tests start.
        & dotnet build $project -f net11.0-android -c Debug -t:Install
        if ($LASTEXITCODE -ne 0) {
            exit $LASTEXITCODE
        }
    }
    else {
        $layout = Join-Path $repositoryRoot 'source/CopyWords.MAUI/bin/Debug/net11.0-windows10.0.19041.0/win-x64/UITestAppX'
        $package = Join-Path (Split-Path -Parent $layout) 'UITest.msix'
        $makeAppx = Get-ChildItem "${env:ProgramFiles(x86)}/Windows Kits/10/bin/*/x64/makeappx.exe" |
            Sort-Object { [version] $_.Directory.Parent.Name } -Descending |
            Select-Object -First 1
        if (-not $makeAppx) {
            throw 'Install the Windows SDK (including MakeAppx) before deploying.'
        }
        & dotnet build $project -f net11.0-windows10.0.19041.0 -c Debug -p:RuntimeIdentifierOverride=win-x64
        if ($LASTEXITCODE -ne 0) {
            exit $LASTEXITCODE
        }

        # Package only the app; packaging properties must not flow to the Core library.
        & dotnet build $project -f net11.0-windows10.0.19041.0 -c Debug --no-restore -p:RuntimeIdentifierOverride=win-x64 -p:BuildProjectReferences=false -p:GenerateAppxPackageOnBuild=true -p:AppxBundle=Never -p:AppxPackageSigningEnabled=false -p:AppxSymbolPackageEnabled=false "-p:AppxPackageOutput=$package"
        if ($LASTEXITCODE -ne 0) {
            exit $LASTEXITCODE
        }

        # Extract the freshly built package including assets; AppX may be an older VS deployment.
        # Loose development registration does not require a signed distribution package.
        $unpackLog = Join-Path (Split-Path -Parent $layout) 'UITest-unpack.log'
        & $makeAppx.FullName unpack /p $package /d $layout /o > $unpackLog
        if ($LASTEXITCODE -ne 0) {
            $unpackExitCode = $LASTEXITCODE
            Get-Content -LiteralPath $unpackLog -Tail 30 | Write-Host
            exit $unpackExitCode
        }

        $manifest = Join-Path $layout 'AppxManifest.xml'
        if (-not (Test-Path -LiteralPath $manifest)) {
            throw "The Windows build did not produce the deployment manifest: $manifest"
        }

        Add-AppxPackage -Register $manifest
    }
}
finally {
    Pop-Location
}
