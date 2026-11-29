# Uses a disposable Windows runner and stops if a user configuration already exists.
$ErrorActionPreference = 'Stop'
trap {
    Write-Host ("::error file=.github/verify-portable.ps1,line={0}::{1}" -f $_.InvocationInfo.ScriptLineNumber, $_.Exception.Message)
    exit 1
}
$key = 'HKCU:\Software\Bozi\App Opening'
if ($env:GITHUB_ACTIONS -ne 'true' -or (Test-Path $key)) { throw 'Requires a clean Actions runner.' }
$root = Join-Path $env:RUNNER_TEMP 'App Opening package test'
Expand-Archive 'downloads/App-Opening-Windows-x64.zip' $root
$exe = Join-Path $root 'App Opening.exe'
if ((Get-Item $exe).VersionInfo.FileVersion -ne '0.1.0.0') { throw 'Unexpected file version.' }
$media = Join-Path $root 'Media\Presets'
$movies = Get-ChildItem $media -Filter *.mp4
if ($movies.Count -ne 9) { throw 'Expected nine movies.' }
foreach ($movie in $movies) {
    if ((Get-FileHash $movie.FullName).Hash -ne (Get-FileHash "Media/Presets/$($movie.Name)").Hash) { throw $movie.Name }
}

# Two independent GUI executables with a normal top-level window and no external dependencies.
$source = 'using System.Windows.Forms; class Demo { [System.STAThread] static void Main() { Application.Run(new Form { Text = "Desktop fixture", Width = 600, Height = 400 }); } }'
$fixtureA = Join-Path $root 'FixtureA.exe'
$fixtureB = Join-Path $root 'FixtureB.exe'
Add-Type -TypeDefinition $source -ReferencedAssemblies System.Windows.Forms -OutputAssembly $fixtureA -OutputType WindowsApplication
Copy-Item $fixtureA $fixtureB
# Model the reported installation: an entry EXE starts a private JVM and exits.
$finalShell = Join-Path $root 'FinalShell\finalshell.exe'
$java = Join-Path $root 'FinalShell\jre\bin\java.exe'
[void](New-Item -ItemType Directory (Split-Path $java) -Force)
$hostSource = @'
using System;
using System.Windows.Forms;
class Host {
    [STAThread] static void Main(string[] args) {
        var main = new Form { Text = args.Length == 0 ? "FinalShell 4.6.5" : args[0] };
        Application.Run(main);
    }
}
'@
Add-Type -TypeDefinition $hostSource -ReferencedAssemblies System.Windows.Forms -OutputAssembly $java -OutputType WindowsApplication
$entrySource = @'
using System;
using System.Diagnostics;
using System.IO;
class Entry {
    static void Main() {
        string java = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"jre\bin\java.exe");
        using (Process.Start(java)) { }
    }
}
'@
Add-Type -TypeDefinition $entrySource -OutputAssembly $finalShell -OutputType WindowsApplication
$gitCmd = Join-Path $env:ProgramFiles 'Git\git-cmd.exe'
if (!(Test-Path $gitCmd)) { throw 'Git for Windows git-cmd.exe is missing.' }
[void][Reflection.Assembly]::LoadFrom($exe)
$settings = [AppOpening.Profiles]::new()
$settings.Imported = $true
foreach ($path in @($fixtureA,$fixtureB,$finalShell,$gitCmd)) {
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
function Select-Fixture($window, $name) {
    $rows = @(Find-Control $window ([Windows.Automation.ControlType]::ListItem))
    foreach ($row in $rows) {
        $text = @(Find-Control $row ([Windows.Automation.ControlType]::Text)) | Where-Object { $_.Current.Name -like "$name*" }
        if ($text -or $row.Current.Name -like "$name*") {
            $row.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select()
            return
        }
    }
    throw "Missing row $name"
}
function Invoke-Button($rootElement, $name) {
    $button = Wait-For "enabled button $name" {
        @(Find-Control $rootElement ([Windows.Automation.ControlType]::Button)) | Where-Object { $_.Current.Name -eq $name -and $_.Current.IsEnabled } | Select-Object -First 1
    }
    $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
}
function Wait-Window($name) {
    $condition = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::NameProperty,$name)
    $rootElement = [Windows.Automation.AutomationElement]::RootElement
    $ownerCondition = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$manager.Id)
    try {
        Wait-For $name {
            foreach ($top in $rootElement.FindAll([Windows.Automation.TreeScope]::Children,$ownerCondition)) {
                if ($top.Current.Name -eq $name) { return $top }
                $dialog = $top.FindFirst([Windows.Automation.TreeScope]::Descendants,$condition)
                if ($dialog) { return $dialog }
            }
        }
    } catch {
        $titles = foreach ($top in $rootElement.FindAll([Windows.Automation.TreeScope]::Children,$ownerCondition)) {
            $top.Current.Name
            foreach ($child in @(Find-Control $top ([Windows.Automation.ControlType]::Window))) { $child.Current.Name }
            foreach ($child in @(Find-Control $top ([Windows.Automation.ControlType]::Text))) { $child.Current.Name }
        }
        throw "Could not find $name in: $($titles -join ' | ')"
    }
}
# Resolve a desktop shortcut using the same shell API as the file picker.
$shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path $root 'fixture.lnk'))
$shortcut.TargetPath = $fixtureA
$shortcut.Arguments = '--fixture-argument'
$shortcut.WorkingDirectory = $media
$shortcut.Save()
$resolve = [AppOpening.Profiles].GetMethod('FromFile',[Reflection.BindingFlags]'NonPublic,Static')
$linkPath = [IO.Path]::Combine($root,'fixture.lnk')
$resolved = $resolve.Invoke($null, [string[]]@($linkPath))
if ($resolved.Exe -ne $fixtureA -or $resolved.Arguments -ne $shortcut.Arguments -or $resolved.Directory -ne $media -or $resolved.CanWatch) { throw 'Shortcut resolution mismatch.' }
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
Select-Fixture $window 'FixtureA'
Invoke-Button $window '预览动画'
$preview = Wait-Window '预览 · Gemini娘·星门回眸'
Invoke-Button $preview '返回设置'
Invoke-Button $window '保存'
Invoke-Button $window '启动'
$manualTarget = Wait-For 'manual target' { Get-Process -Name FixtureA -ErrorAction SilentlyContinue }
$player = Wait-For 'manual playback' { Get-AppWindow $manager }
$skip = Wait-For 'manual skip control' { @(Find-Control $player ([Windows.Automation.ControlType]::Button)) | Where-Object { $_.Current.Name -like '*Esc*' } }
$skip.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
if (!$manager.WaitForExit(5000)) { throw 'Manual playback did not exit.' }
Start-Sleep -Seconds 2
if (@(Get-Workers).Count -or $manualTarget.HasExited) { throw 'Manual launch was duplicated or target exited.' }
Stop-Process -Id $manualTarget.Id

# Exercise the shortcut that configuration creates, with the observer still active.
$makeLink = [AppOpening.Profile].GetMethod('CreateShortcut',[Reflection.BindingFlags]'NonPublic,Instance')
$desktop = (New-Item -ItemType Directory (Join-Path $root '测试 Desktop')).FullName
$intro = $makeLink.Invoke($settings.Apps[0], [object[]]@($desktop))
if ($makeLink.Invoke($settings.Apps[0], [object[]]@($desktop)) -ne $intro) { throw 'Duplicate desktop shortcut.' }
# Inspect a byte-identical copy via an independent reader with an ASCII file name.
$inspect = Join-Path $root 'inspect.lnk'
Copy-Item -LiteralPath $intro -Destination $inspect
$lnk = (New-Object -ComObject WScript.Shell).CreateShortcut($inspect)
if ($lnk.TargetPath -ne $exe -or $lnk.Arguments -ne ('--intro "' + $fixtureA + '"')) { throw 'Wrong shortcut destination.' }
Start-Process -FilePath $intro
$introWorker = Wait-For 'shortcut playback process' {
    Get-CimInstance Win32_Process -Filter "Name='App Opening.exe'" | Where-Object CommandLine -Match ' --intro '
}
$viewer = Get-Process -Id $introWorker.ProcessId
$overlay = Wait-For 'shortcut playback window' { Get-AppWindow $viewer }
$fromLink = Wait-For 'target started during playback' { Get-Process -Name FixtureA -ErrorAction SilentlyContinue }
if (@(Get-Workers).Count) { throw 'Observer duplicated the shortcut playback.' }
$skip = @(Find-Control $overlay ([Windows.Automation.ControlType]::Button)) | Select-Object -First 1
$skip.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
if (!$viewer.WaitForExit(7000)) { throw 'Shortcut playback did not exit.' }
$reopen = Start-Process $exe $lnk.Arguments -PassThru
if (!$reopen.WaitForExit(5000) -or $fromLink.HasExited -or @(Get-Process -Name FixtureA).Count -ne 1 -or @(Get-Workers).Count) {
    throw 'Reopening the shortcut duplicated the target or the playback.'
}
Stop-Process -Id $fromLink.Id
$store = [AppOpening.Profile]::new()
$store.StoreId = 'OpenAI.Codex_2p2nqsd0c76g0!App'
if (!$store.CanWatch) { throw 'ChatGPT store profile cannot enable observation.' }
$store.StoreId = 'Other.Package!App'
if ($store.CanWatch) { throw 'Unexpected observation for an unrelated store profile.' }
Write-Host 'Desktop shortcut creation, playback, reuse and store-profile eligibility passed.'

# Do not match a help-only window or a same-name JVM from another directory.
$help = Start-Process $java 'Help' -PassThru
$otherJava = Join-Path $root 'java.exe'
Copy-Item $java $otherJava
$unrelated = Start-Process $otherJava -PassThru
[void](Wait-For 'unrelated JVM window' { Get-AppWindow $unrelated })
Start-Sleep -Seconds 2
if (@(Get-Workers).Count) { throw 'Unrelated JVM or help window triggered playback.' }
Stop-Process -Id $help.Id,$unrelated.Id

foreach ($path in @($finalShell,$gitCmd)) {
    $entry = Start-Process $path -PassThru
    if ($path -eq $finalShell) {
        $owner = Wait-For 'private JVM' { Get-Process -Name java -ErrorAction SilentlyContinue | Where-Object Path -EQ $java }
    } else { $owner = $entry }
    $worker = Wait-For 'one handoff to the window owner' { Get-Workers | Where-Object CommandLine -Match (" " + $owner.Id + "$") }
    $viewer = Get-Process -Id $worker.ProcessId
    $overlay = Wait-For 'visible playback' { Get-AppWindow $viewer }
    if (@(Get-Workers).Count -ne 1) { throw "Multiple handoffs for $path" }
    if ($path -eq $gitCmd) { $repeat = Start-Process $gitCmd -PassThru }
    $skip = @(Find-Control $overlay ([Windows.Automation.ControlType]::Button)) | Select-Object -First 1
    $skip.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
    if (!$viewer.WaitForExit(5000)) { throw 'Skip failed' }
    Start-Sleep -Seconds 2
    if ($owner.HasExited -or @(Get-Workers).Count) { throw "Target exited or duplicate playback for $path" }
    if ($path -eq $gitCmd -and !$repeat.HasExited) { Stop-Process -Id $repeat.Id }
    Stop-Process -Id $owner.Id
    Write-Host "One playback for $path; no repeat after skip."
}
$manager = Start-Process $exe -PassThru
$window = Wait-For 'reopened configuration center' { Get-AppWindow $manager }
Select-Fixture $window 'FixtureB'
Invoke-Button $window '预览动画'
$preview = Wait-Window ('预览 · ' + $movies[0].BaseName)
Invoke-Button $preview '返回设置'
Invoke-Button $window '移除配置'
Select-Fixture $window 'FixtureA'
Invoke-Button $window '移除配置'
foreach ($name in @('finalshell','git-cmd')) {
    Select-Fixture $window $name
    Invoke-Button $window '移除配置'
}
if (!$observer.WaitForExit(5000)) { throw 'Last group disabled but observer remained.' }
if (!(Test-Path $fixtureA) -or !(Test-Path $fixtureB)) { throw 'Removing a profile affected the target executable.' }
$login = Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -ErrorAction SilentlyContinue
if ($login.BoziAppOpening) { throw 'Login item still registered.' }
[void]$manager.CloseMainWindow()
if (!$manager.WaitForExit(5000)) { throw 'Manager failed to close.' }
Write-Host 'Portable package smoke check passed.'
