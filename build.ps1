param([switch]$Test)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
New-Item -ItemType Directory -Force 'bin' | Out-Null
$core = (Get-Item 'src/PrayerSchedule.cs','src/Timetable.cs','src/Weather.cs').FullName
$weatherRefs = @('/reference:System.Net.Http.dll', '/reference:System.Runtime.Serialization.dll')
if ($Test) {
    $testSource = (Get-Item 'tests/ScheduleTests.cs').FullName
    $testExe = Join-Path $PSScriptRoot 'bin\ClockTests.exe'
    & $csc /nologo /warnaserror "/out:$testExe" @weatherRefs @core $testSource
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    & .\bin\ClockTests.exe
    exit $LASTEXITCODE
}
$wpf = @('PresentationCore', 'PresentationFramework', 'WindowsBase') |
    ForEach-Object { '/reference:' + (Join-Path $framework "WPF\$_.dll") }
$speech = Get-ChildItem (Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL\System.Speech') -Filter System.Speech.dll -Recurse | Select-Object -First 1
$sources = (Get-ChildItem src -Filter '*.cs').FullName
$appExe = Join-Path $PSScriptRoot 'bin\BedsideClock.exe'
& $csc /nologo /warnaserror /target:winexe /optimize+ "/out:$appExe" @wpf @weatherRefs /reference:System.Xaml.dll "/reference:$($speech.FullName)" @sources
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
New-Item -ItemType Directory -Force 'bin/data' | Out-Null
Copy-Item 'data/atlanta-2026.csv' 'bin/data/' -Force
