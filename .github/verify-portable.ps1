# Uses a disposable Windows runner and stops if a user configuration already exists.
$ErrorActionPreference = 'Stop'
$key = 'HKCU:\Software\Bozi\App Opening'
if ($env:GITHUB_ACTIONS -ne 'true' -or (Test-Path $key)) { throw 'Requires a clean Actions runner.' }
$root = Join-Path $env:RUNNER_TEMP 'App Opening package test'
Expand-Archive 'downloads/App-Opening-Windows-x64.zip' $root
$exe = Join-Path $root 'App Opening.exe'
if ((Get-Item $exe).VersionInfo.FileVersion -ne '0.1.0.0') { throw 'Unexpected file version.' }
$media = Join-Path $root 'Media\Presets'
$movies = Get-ChildItem $media -Filter *.mp4
if ($movies.Count -ne 5) { throw 'Expected five movies.' }
foreach ($movie in $movies) {
    if ((Get-FileHash $movie.FullName).Hash -ne (Get-FileHash "Media/Presets/$($movie.Name)").Hash) { throw $movie.Name }
}

# Two independent GUI executables with a normal top-level window and no external dependencies.
$source = 'using System.Windows.Forms; class Demo { [System.STAThread] static void Main() { Application.Run(new Form { Text = "Desktop fixture", Width = 600, Height = 400 }); } }'
$fixtureA = Join-Path $root 'FixtureA.exe'
$fixtureB = Join-Path $root 'FixtureB.exe'
Add-Type -TypeDefinition $source -ReferencedAssemblies System.Windows.Forms -OutputAssembly $fixtureA -OutputType WindowsApplication
Copy-Item $fixtureA $fixtureB
[void][Reflection.Assembly]::LoadFrom($exe)
$settings = [AppOpening.Profiles]::new()
$settings.Imported = $true
foreach ($path in @($fixtureA,$fixtureB)) {
    $profile = [AppOpening.Profile]::new()
    $profile.Name = [IO.Path]::GetFileNameWithoutExtension($path)
    $profile.Exe = $path
    $profile.Watch = $true
    $profile.Movie = if ($path -eq $fixtureA) { 'gemini-stargate' } else { $movies[0].FullName }
    $settings.Apps.Add($profile)
}
$writer = New-Object IO.StringWriter
([Xml.Serialization.XmlSerializer]::new([AppOpening.Profiles])).Serialize($writer,$settings)
[void](New-Item $key -Force)
Set-ItemProperty $key Profiles $writer.ToString()

Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
function Wait-For($label, [scriptblock]$probe) {
    $until = [DateTime]::UtcNow.AddSeconds(14)
    do {
        $found = & $probe
        if ($found) { return $found }
        Start-Sleep -Milliseconds 150
    } while ([DateTime]::UtcNow -lt $until)
    throw "Timed out: $label"
}
function Get-Workers {
    Get-CimInstance Win32_Process -Filter "Name='App Opening.exe'" | Where-Object CommandLine -Match ' --handoff '
}
function Get-AppWindow($process) {
    $process.Refresh()
    if (!$process.HasExited -and $process.MainWindowHandle -ne [IntPtr]::Zero) {
        [Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
    }
}
function Find-Control($window, $type) {
    $cond = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty,$type)
    $window.FindAll([Windows.Automation.TreeScope]::Descendants,$cond)
}
$manager = Start-Process $exe -PassThru
$window = Wait-For 'configuration center' { Get-AppWindow $manager }
$rows = @(Find-Control $window ([Windows.Automation.ControlType]::ListItem))
if ($rows.Count -lt 2) { throw 'Missing fixture profiles.' }
Write-Host "Configuration center opened; $($rows.Count) profiles."
$observer = Start-Process $exe '--observe' -PassThru
Start-Sleep -Seconds 2
foreach ($path in @($fixtureA,$fixtureB)) {
    $target = Start-Process $path -PassThru
    $worker = Wait-For 'cold start overlay' { Get-Workers | Where-Object CommandLine -Match (" " + $target.Id + "$") }
    $viewer = Get-Process -Id $worker.ProcessId
    $overlay = Wait-For 'playback window' { Get-AppWindow $viewer }
    $buttons = @(Find-Control $overlay ([Windows.Automation.ControlType]::Button))
    if ($buttons.Count -lt 1) { throw 'Missing skip button.' }
    $buttons[0].GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
    if (!$viewer.WaitForExit(5000)) { throw 'Skip failed.' }
    Start-Sleep -Seconds 1
    if (@(Get-Workers).Count) { throw 'Repeated overlay for one launch.' }
    if ($target.HasExited -or $manager.HasExited) { throw 'Target or configuration center exited.' }
    Stop-Process -Id $target.Id
    Write-Host "Observed one cold launch and skipped overlay for $path."
}
foreach ($profile in $settings.Apps) { $profile.Watch = $false }
$writer = New-Object IO.StringWriter
([Xml.Serialization.XmlSerializer]::new([AppOpening.Profiles])).Serialize($writer,$settings)
Set-ItemProperty $key Profiles $writer.ToString()
if (!$observer.WaitForExit(5000)) { throw 'Last group disabled but observer remained.' }
[void]$manager.CloseMainWindow()
if (!$manager.WaitForExit(5000)) { throw 'Manager failed to close.' }
Write-Host 'Portable package smoke check passed.'
