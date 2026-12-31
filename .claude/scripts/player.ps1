<#
.SYNOPSIS
    Build, test, start and drive NexT Player from the command line.

.DESCRIPTION
    player.ps1 build [Debug|Release]     MSBuild of NextPlayer.sln (the installer project is skipped)
    player.ps1 test [filter] [-Coverage] both MSTest assemblies; filter is a vstest /TestCaseFilter, for example
                                         "FullyQualifiedName~InputSourceTest" or "TestCategory=Output mixer";
                                         -Coverage adds a line coverage table per production assembly; the run uses
                                         Tests.runsettings (CodeCoverage.runsettings with -Coverage)
    player.ps1 start [playlist.tpl] [-Copy [-Levels [-LevelInterval <ms>]]] [-Owner <name>] [-Exe <NextPlayer.exe>]
                     [-Replace]
                                         start NextPlayer\bin\<Configuration>\NextPlayer.exe (or -Exe, for example the
                                         build of another worktree) and record it in C:\Temp\next-player\player.json;
                                         -Copy mirrors the exe's folder to C:\Temp\next-player\run\<Configuration>\ first
                                         and starts the copy: builds are not blocked by the running player, the run is
                                         not changed by a build, and the copy keeps its own user settings (see below).
                                         -Levels (only with -Copy) writes the app setting outputLevels:logIntervalMs
                                         (-LevelInterval, default 250) into the copy's NextPlayer.exe.config: the player
                                         then logs "Output levels: ..." lines (peak/rms per physical channel) to
                                         C:\Temp\NextPlayer*.log; without it the copy gets the built config unchanged.
                                         Refuses while the recorded player still runs (it may be another agent's);
                                         -Replace stops it first (only with its -Owner, when one was recorded)
    player.ps1 status                    the recorded player (owner, start time, exe and its build time, playlist,
                                         whether it logs output levels), its windows, and any other NextPlayer process
                                         (never stop those)
    player.ps1 tree [depth] [-All]       UI Automation tree of the player's windows (default depth 6), read in one
                                         cached call (works during playback); off-screen elements only with -All
    player.ps1 invoke <text>             press the one enabled, on-screen button whose tool tip, name or automation id
                                         is exactly <text>
    player.ps1 shot <file.png>           screenshot of the player's main window (or -Window <title part>)
    player.ps1 crashes [since]           Windows "Application Error" and ".NET Runtime" events of NextPlayer.exe since
                                         the recorded start (or the given time; default the last hour)
    player.ps1 stop                      close the recorded player; kill it after 5 seconds

    -Owner <name> labels the player at "start"; "invoke", "stop" and "-Replace" then refuse without the same -Owner.
    Only the recorded player is ever stopped. Screenshots belong under C:\Temp\next-player\<task>\round<N>\, never in
    the repository. Exit code 0 on success, 1 on failure (a refused action is a failure).

    User settings (last playlist, environments, window position) live in
    %LOCALAPPDATA%\MC\NextPlayer.exe_Url_<hash of the exe path>\<version>\user.config. A player started with -Copy
    therefore starts with defaults the first time and afterwards keeps settings of its own; the user's settings
    (those of bin\<Configuration>) are not read or changed. The copy folder has a fixed name per configuration, so
    neither copies nor settings folders pile up.
#>
param(
    [Parameter(Position = 0)][ValidateSet('build', 'test', 'start', 'status', 'tree', 'invoke', 'shot', 'crashes', 'stop')][string]$Action = 'status',
    [Parameter(Position = 1)][string]$Argument,
    [string]$Configuration = 'Debug',
    [string]$Window,
    [string]$Exe,
    [string]$Owner,
    [switch]$Coverage,
    [switch]$Copy,
    [switch]$Levels,
    [int]$LevelInterval = 250,
    [switch]$Replace,
    [switch]$All
)

$ErrorActionPreference = 'Stop'
$Repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$StateDir = 'C:\Temp\next-player'
$StateFile = Join-Path $StateDir 'player.json'
$LegacyPidFile = Join-Path $StateDir 'player.pid'
$RunDir = Join-Path $StateDir 'run'
$TimeFormat = 'yyyy-MM-dd HH:mm:ss'
$LevelSetting = 'outputLevels:logIntervalMs'
New-Item -ItemType Directory -Force $StateDir | Out-Null


function Get-VsPath {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    $path = & $vswhere -latest -prerelease -property installationPath
    if (-not $path) { throw 'Visual Studio not found by vswhere.' }

    $path
}


function Read-State {
    # The player recorded by the last "start" (kept after it exits, so "crashes" knows the start time).
    if (Test-Path $StateFile) { return Get-Content $StateFile -Raw | ConvertFrom-Json }
    if (-not (Test-Path $LegacyPidFile)) { return $null }

    # written by an older version of this script: the process id only
    [pscustomobject]@{ Pid = [int](Get-Content $LegacyPidFile); ProcessStartTicks = 0; Owner = ''; Started = ''; Exe = ''; ExeTime = ''; Playlist = '' }
}


function Get-Player($state) {
    # The recorded process while it runs; not a later process that got the same id.
    if (-not $state) { return $null }

    $process = Get-Process -Id $state.Pid -ErrorAction Ignore
    if (-not $process -or $process.ProcessName -ne 'NextPlayer' -or $process.HasExited) { return $null }
    if ($state.ProcessStartTicks -and $process.StartTime.Ticks -ne $state.ProcessStartTicks) { return $null }

    $process
}


function Get-PlayerOrThrow {
    $process = Get-Player (Read-State)
    if (-not $process) { throw 'No player started by this script is running; use "player.ps1 start".' }

    $process
}


function Format-State($state) {
    "  owner:    $(if ($state.Owner) { $state.Owner } else { '(none)' })"
    "  started:  $(if ($state.Started) { $state.Started } else { '(unknown)' })"
    "  exe:      $(if ($state.Exe) { $state.Exe } else { '(unknown)' })"
    if ($state.Source) { "  copy of:  $($state.Source)" }
    if ($state.ExeTime) { "  built:    $($state.ExeTime)" }
    "  playlist: $(if ($state.Playlist) { $state.Playlist } else { '(the last playlist of its user settings)' })"
    # recorded since the -Levels switch exists; older records have no such property
    if ($null -ne $state.Levels) { "  levels:   $(if ($state.Levels -gt 0) { "logged every $($state.Levels) ms ($LevelSetting)" } else { 'not logged' })" }
}


function Get-LevelInterval([string]$exePath) {
    # The output level interval in the exe's config (0 when the setting is missing or not a positive number).
    $config = "$exePath.config"
    if (-not (Test-Path $config)) { return 0 }

    $node = ([xml](Get-Content $config -Raw)).SelectSingleNode("/configuration/appSettings/add[@key='$LevelSetting']")
    $ms = 0
    if (-not $node -or -not [int]::TryParse($node.GetAttribute('value'), [ref]$ms) -or $ms -lt 0) { return 0 }

    $ms
}


function Set-LevelSetting([string]$config, [int]$ms) {
    # Adds outputLevels:logIntervalMs to the appSettings of a copy's config (never the build output's).
    $doc = New-Object System.Xml.XmlDocument
    $doc.PreserveWhitespace = $true
    $doc.Load($config)
    $settings = $doc.SelectSingleNode('/configuration/appSettings')

    if (-not $settings) {
        $settings = $doc.CreateElement('appSettings')
        $doc.DocumentElement.AppendChild($settings) | Out-Null
    }

    @($settings.SelectNodes("add[@key='$LevelSetting']")) | ForEach-Object { $settings.RemoveChild($_) | Out-Null }
    $add = $doc.CreateElement('add')
    $add.SetAttribute('key', $LevelSetting)
    $add.SetAttribute('value', $ms.ToString([Globalization.CultureInfo]::InvariantCulture))
    $last = $settings.SelectNodes('add') | Select-Object -Last 1

    if ($last) {
        # same indentation as the entry before it
        $indent = $last.PreviousSibling
        $settings.InsertAfter($add, $last) | Out-Null
        if ($indent -is [System.Xml.XmlWhitespace]) { $settings.InsertBefore($doc.CreateWhitespace($indent.Value), $add) | Out-Null }
    }
    else {
        $settings.AppendChild($add) | Out-Null
    }

    $doc.Save($config)
}


function Assert-Owner($state, [string]$what) {
    if (-not $state.Owner -or $Owner -eq $state.Owner) { return }

    throw "The player (process $($state.Pid)) was started by '$($state.Owner)'; $what refused without -Owner $($state.Owner)."
}


function Stop-Player($process) {
    $process.CloseMainWindow() | Out-Null

    if (-not $process.WaitForExit(5000)) {
        $process.Kill()
        $process.WaitForExit()
        "Killed NextPlayer process $($process.Id) (it did not close within 5 seconds; a dialog or the save question may have been open)"
    }
    else {
        "Closed NextPlayer process $($process.Id)"
    }
}


function Get-PlayerWindows($process, [switch]$Owned) {
    # -Owned: also the windows the top-level ones own (settings, print, about, message boxes), which UI Automation
    # lists under their owner, not at the top level.
    Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
    $ae = [System.Windows.Automation.AutomationElement]
    $children = [System.Windows.Automation.TreeScope]::Children
    $condition = New-Object System.Windows.Automation.PropertyCondition($ae::ProcessIdProperty, $process.Id)
    $top = $ae::RootElement.FindAll($children, $condition)
    if (-not $Owned) { return $top }

    $isWindow = New-Object System.Windows.Automation.PropertyCondition(
        $ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::Window)
    $pending = New-Object System.Collections.Queue
    foreach ($w in $top) { $pending.Enqueue($w) }

    while ($pending.Count -gt 0) {
        $w = $pending.Dequeue()
        $w
        foreach ($c in $w.FindAll($children, $isWindow)) { $pending.Enqueue($c) }
    }
}


function Format-Element($info) {
    # $info: the Current or the Cached properties of an element
    $type = $info.ControlType.ProgrammaticName -replace '^ControlType\.', ''
    $parts = @($type)
    if ($info.Name) { $parts += "name='$($info.Name)'" }
    if ($info.AutomationId) { $parts += "id='$($info.AutomationId)'" }
    if ($info.HelpText) { $parts += "tip='$($info.HelpText)'" }
    if ($info.ItemStatus) { $parts += "status='$($info.ItemStatus)'" }
    if (-not $info.IsEnabled) { $parts += 'disabled' }
    if ($info.IsOffscreen) { $parts += 'offscreen' }

    $parts -join ' '
}


function Write-CachedTree($element, [int]$level, [int]$maxDepth) {
    ('  ' * $level) + (Format-Element $element.Cached)
    if ($level -ge $maxDepth) { return }

    foreach ($child in $element.CachedChildren) { Write-CachedTree $child ($level + 1) $maxDepth }
}


function New-CacheRequest {
    $ae = [System.Windows.Automation.AutomationElement]
    $request = New-Object System.Windows.Automation.CacheRequest
    foreach ($p in 'Name', 'AutomationId', 'HelpText', 'ItemStatus', 'ControlType', 'IsEnabled', 'IsOffscreen') { $request.Add($ae::"${p}Property") }

    $request
}


function Save-WindowShot([IntPtr]$handle, [string]$file) {
    Add-Type -AssemblyName System.Drawing
    Add-Type -Namespace NextPlayerScript -Name Native -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
[DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);
[StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
'@
    $rect = New-Object NextPlayerScript.Native+RECT
    [NextPlayerScript.Native]::GetWindowRect($handle, [ref]$rect) | Out-Null
    $width = $rect.Right - $rect.Left
    $height = $rect.Bottom - $rect.Top
    if ($width -le 0 -or $height -le 0) { throw 'The window has no size (minimised?).' }

    $bitmap = New-Object System.Drawing.Bitmap($width, $height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $hdc = $graphics.GetHdc()
    $ok = [NextPlayerScript.Native]::PrintWindow($handle, $hdc, 2)
    $graphics.ReleaseHdc($hdc)
    $graphics.Dispose()
    if (-not $ok) { throw 'PrintWindow failed.' }

    New-Item -ItemType Directory -Force (Split-Path -Parent $file) | Out-Null
    $bitmap.Save($file, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
    "Saved $file (${width}x${height})"
}


switch ($Action) {
    'build' {
        if ($Argument) { $Configuration = $Argument }
        $msbuild = Join-Path (Get-VsPath) 'MSBuild\Current\Bin\amd64\MSBuild.exe'
        & $msbuild (Join-Path $Repo 'NextPlayer.sln') "/p:Configuration=$Configuration" '/p:Platform=Any CPU' /m /nologo /v:m /clp:Summary
        exit $LASTEXITCODE
    }

    'test' {
        $vstest = Join-Path (Get-VsPath) 'Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe'
        $arguments = @(
            (Join-Path $Repo "PlayerTests\bin\$Configuration\PlayerTests.dll"),
            (Join-Path $Repo "VoiceControlLibraryTests\bin\$Configuration\VoiceControlLibraryTests.dll"),
            '/Platform:x64', "/ResultsDirectory:$StateDir\TestResults")
        if ($Argument) { $arguments += "/TestCaseFilter:$Argument" }
        # Both settings files keep the AppDomain of the test assemblies (MSTest 4 drops it by default: no binding redirects)
        if ($Coverage) { $arguments += '/EnableCodeCoverage', "/Settings:$(Join-Path $Repo 'CodeCoverage.runsettings')" }
        else { $arguments += "/Settings:$(Join-Path $Repo 'Tests.runsettings')" }

        & $vstest @arguments
        $testExit = $LASTEXITCODE

        if ($Coverage) {
            $coverageFile = Get-ChildItem "$StateDir\TestResults" -Recurse -Filter *.coverage | Sort-Object LastWriteTime | Select-Object -Last 1
            $console = Join-Path (Get-VsPath) 'Common7\IDE\Extensions\Microsoft\CodeCoverage.Console\Microsoft.CodeCoverage.Console.exe'
            $cobertura = "$StateDir\TestResults\coverage.cobertura.xml"
            $env:DOTNET_COVERAGE_NOLOGO = '1'
            & $console merge $coverageFile.FullName --output $cobertura --output-format cobertura | Out-Null

            [xml]$report = Get-Content $cobertura
            ''
            'Line coverage per production assembly:'
            $report.coverage.packages.package | Sort-Object name | ForEach-Object { '  {0,-24} {1,6:P1}' -f $_.name, [double]$_.'line-rate' }
            '  {0,-24} {1,6:P1}  ({2} of {3} lines)' -f 'TOTAL', [double]$report.coverage.'line-rate', $report.coverage.'lines-covered', $report.coverage.'lines-valid'
            "Details (hits per line): $cobertura"
        }

        exit $testExit
    }

    'start' {
        $logLevels = $Levels -or $PSBoundParameters.ContainsKey('LevelInterval')

        if ($logLevels -and -not $Copy) {
            throw ('-Levels needs -Copy: the setting goes into the copy''s NextPlayer.exe.config, never into the build ' +
                'output or app.config.')
        }

        if ($logLevels -and $LevelInterval -le 0) { throw "-LevelInterval must be a positive number of milliseconds (got $LevelInterval)." }

        $state = Read-State
        $previous = Get-Player $state

        if ($previous) {
            if (-not $Replace) {
                throw ("A player started by this script still runs (process $($previous.Id)); it may be another agent's:`n" +
                    ((Format-State $state) -join "`n") +
                    "`nWait for it, or stop it with ""player.ps1 stop"" if it is yours (-Replace stops it and starts the new one).")
            }

            Assert-Owner $state '-Replace'
            Stop-Player $previous
        }

        $exePath = if ($Exe) { (Resolve-Path $Exe).Path } else { Join-Path $Repo "NextPlayer\bin\$Configuration\NextPlayer.exe" }
        if (Test-Path $exePath -PathType Container) { $exePath = Join-Path $exePath 'NextPlayer.exe' }
        if (-not (Test-Path $exePath)) { throw "$exePath not found; run ""player.ps1 build"" first." }

        $source = $null

        if ($Copy) {
            $source = $exePath
            $sourceDir = Split-Path -Parent $exePath
            $target = Join-Path $RunDir $Configuration
            $copyExe = Join-Path $target 'NextPlayer.exe'
            $running = Get-Process NextPlayer -ErrorAction Ignore | Where-Object { $_.Path -eq $copyExe }
            if ($running) { throw "A player not started by this script runs from $target (process $($running.Id -join ', '))." }

            # app.publish is the ClickOnce output, not needed to run
            robocopy $sourceDir $target /MIR /XD (Join-Path $sourceDir 'app.publish') /R:2 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
            if ($LASTEXITCODE -ge 8) { throw "Copying $sourceDir to $target failed (robocopy exit code $LASTEXITCODE)." }

            # robocopy reports copied files with 1 to 7; the caller must not read that as a failure
            $global:LASTEXITCODE = 0
            $exePath = $copyExe
            # The mirror restores a config changed by an earlier -Levels run (its time differs); copied again to be sure
            Copy-Item "$source.config" "$copyExe.config" -Force
            if ($logLevels) { Set-LevelSetting "$copyExe.config" $LevelInterval }
        }

        $playlist = if ($Argument) { (Resolve-Path $Argument).Path } else { '' }
        $startArguments = @{ FilePath = $exePath; WorkingDirectory = (Split-Path -Parent $exePath); PassThru = $true }
        if ($playlist) { $startArguments.ArgumentList = '"' + $playlist + '"' }

        $process = Start-Process @startArguments
        $state = [pscustomobject]@{
            Pid               = $process.Id
            ProcessStartTicks = $process.StartTime.Ticks
            Owner             = $Owner
            Started           = $process.StartTime.ToString($TimeFormat)
            Exe               = $exePath
            Source            = $source
            ExeTime           = (Get-Item $(if ($source) { $source } else { $exePath })).LastWriteTime.ToString($TimeFormat)
            Playlist          = $playlist
            Levels            = Get-LevelInterval $exePath
        }
        $state | ConvertTo-Json | Set-Content $StateFile
        Remove-Item $LegacyPidFile -ErrorAction Ignore
        $deadline = (Get-Date).AddSeconds(30)

        while ((Get-Date) -lt $deadline -and -not $process.HasExited -and $process.MainWindowHandle -eq [IntPtr]::Zero) {
            Start-Sleep -Milliseconds 300
            $process.Refresh()
        }

        if ($process.HasExited) { throw "The player exited at once with code $($process.ExitCode); see C:\Temp\NextPlayer.log." }
        if ($process.MainWindowHandle -eq [IntPtr]::Zero) { throw 'The player started but showed no window within 30 seconds.' }

        "Started NextPlayer process $($process.Id), window '$($process.MainWindowTitle)'"
        Format-State $state
    }

    'status' {
        $state = Read-State
        $process = Get-Player $state

        if ($process) {
            "NextPlayer process $($process.Id), responding=$($process.Responding)"
            Format-State $state
            Get-PlayerWindows $process -Owned | ForEach-Object { '  window:   ' + (Format-Element $_.Current) }
        }
        elseif ($state) {
            "No player started by this script is running; the last one (process $($state.Pid)) has exited (see ""player.ps1 crashes""):"
            Format-State $state
        }
        else {
            'No player started by this script is running.'
        }

        $others = @(Get-Process NextPlayer -ErrorAction Ignore | Where-Object { -not $process -or $_.Id -ne $process.Id })

        if ($others.Count -gt 0) {
            'Other NextPlayer processes (not started by this script, or exiting; never stop them):'
            $others | ForEach-Object { "  process $($_.Id), started $($_.StartTime.ToString($TimeFormat)), $($_.Path)" }
        }
    }

    'tree' {
        $process = Get-PlayerOrThrow
        $depth = if ($Argument) { [int]$Argument } else { 6 }
        $request = New-CacheRequest
        $request.TreeScope = [System.Windows.Automation.TreeScope]::Subtree
        $request.AutomationElementMode = [System.Windows.Automation.AutomationElementMode]::None
        $view = [System.Windows.Automation.Automation]::ControlViewCondition

        if (-not $All) {
            $onScreen = New-Object System.Windows.Automation.PropertyCondition(
                [System.Windows.Automation.AutomationElement]::IsOffscreenProperty, $false)
            $view = New-Object System.Windows.Automation.AndCondition($view, $onScreen)
        }

        $request.TreeFilter = $view

        foreach ($top in (Get-PlayerWindows $process)) {
            Write-CachedTree ($top.GetUpdatedCache($request)) 0 $depth
        }
    }

    'invoke' {
        if (-not $Argument) { throw 'Usage: player.ps1 invoke <text>' }

        $process = Get-PlayerOrThrow
        $state = Read-State
        Assert-Owner $state 'invoke'
        Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
        $ae = [System.Windows.Automation.AutomationElement]
        $text = New-Object System.Windows.Automation.OrCondition(
            (New-Object System.Windows.Automation.PropertyCondition($ae::HelpTextProperty, $Argument)),
            (New-Object System.Windows.Automation.PropertyCondition($ae::NameProperty, $Argument)),
            (New-Object System.Windows.Automation.PropertyCondition($ae::AutomationIdProperty, $Argument)))
        $invokable = New-Object System.Windows.Automation.PropertyCondition($ae::IsInvokePatternAvailableProperty, $true)
        $usable = New-Object System.Windows.Automation.AndCondition($text, $invokable,
            (New-Object System.Windows.Automation.PropertyCondition($ae::IsEnabledProperty, $true)),
            (New-Object System.Windows.Automation.PropertyCondition($ae::IsOffscreenProperty, $false)))
        $request = New-CacheRequest
        $handle = $request.Activate()

        try {
            $windows = @(Get-PlayerWindows $process)
            $found = @($windows | ForEach-Object { $_.FindAll([System.Windows.Automation.TreeScope]::Descendants, $usable) })

            if ($found.Count -eq 0) {
                $unusable = @($windows | ForEach-Object { $_.FindAll([System.Windows.Automation.TreeScope]::Descendants, (New-Object System.Windows.Automation.AndCondition($text, $invokable))) })
                $unusable | ForEach-Object { '  ' + (Format-Element $_.Cached) }
                if ($unusable.Count -gt 0) { throw "$($unusable.Count) element(s) match '$Argument' exactly, but none is enabled and on screen." }

                throw "No button has the tool tip, name or automation id '$Argument' (exact match); see ""player.ps1 tree""."
            }

            if ($found.Count -gt 1) {
                $found | ForEach-Object { '  ' + (Format-Element $_.Cached) }
                throw "$($found.Count) enabled, on-screen elements match '$Argument'; press one with smoke-lib.ps1 (Invoke-Ui -Tip ... -Name ...)."
            }

            $found[0].GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
            "Invoked: $(Format-Element $found[0].Cached)"
        }
        finally { $handle.Dispose() }
    }

    'shot' {
        if (-not $Argument) { throw 'Usage: player.ps1 shot <file.png> [-Window <title part>]' }

        $process = Get-PlayerOrThrow
        $handle = $process.MainWindowHandle

        if ($Window) {
            $match = @(Get-PlayerWindows $process -Owned | Where-Object { $_.Current.Name -like "*$Window*" })
            if ($match.Count -ne 1) { throw "$($match.Count) windows match '$Window'; see ""player.ps1 status""." }

            $handle = [IntPtr]$match[0].Current.NativeWindowHandle
        }

        Save-WindowShot $handle ([IO.Path]::GetFullPath($Argument))
    }

    'crashes' {
        $state = Read-State
        $since = if ($Argument) { [datetime]$Argument }
            elseif ($state -and $state.Started) { [datetime]::ParseExact($state.Started, $TimeFormat, $null) }
            else { (Get-Date).AddHours(-1) }
        $events = @(Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = 'Application Error', '.NET Runtime'; StartTime = $since } -ErrorAction Ignore |
            Where-Object { $_.Message -match 'NextPlayer\.exe' } | Sort-Object TimeCreated)
        "Crash events of NextPlayer.exe since $($since.ToString($TimeFormat)): $($events.Count)"

        foreach ($e in $events) {
            if ($e.ProviderName -eq 'Application Error') {
                # 0 application, 3 faulting module, 4 its version, 6 exception code, 7 offset, 8 process id (decimal
                # in the data, hex in the message), 10 exe path
                $p = $e.Properties.Value
                $id = if ("$($p[8])" -match '^0x') { [Convert]::ToInt32($p[8], 16) } else { [int]$p[8] }
                $mark = if ($state -and $id -eq $state.Pid) { ' (the recorded player)' } else { '' }
                '  {0} process {1}{2}: {3} {4}, exception {5} at offset {6}; {7}' -f $e.TimeCreated.ToString($TimeFormat), $id, $mark, $p[3], $p[4], $p[6], $p[7], $p[10]
            }
            else {
                '  {0} {1}: {2}' -f $e.TimeCreated.ToString($TimeFormat), $e.ProviderName, (($e.Message -split "`r?`n" | Where-Object { $_ } | Select-Object -First 4) -join ' | ')
            }
        }
    }

    'stop' {
        $state = Read-State
        $process = Get-Player $state
        if (-not $process) { 'No player started by this script is running.'; exit 0 }

        Assert-Owner $state 'stop'
        Stop-Player $process
        Remove-Item $StateFile, $LegacyPidFile -ErrorAction Ignore
    }
}
