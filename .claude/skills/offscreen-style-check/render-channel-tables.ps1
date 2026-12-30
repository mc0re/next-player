# Off-screen render of the channel tables of the Settings window (Audio output and Text output editors) with the real
# compiled dictionaries, in a hidden HwndSource so that Loaded and LayoutUpdated run (lanes, fit rule).
# Prints the switch states, tool tips and size of every render. -Probe: three renders inside a ScrollViewer, with
# the column widths dumped.
# powershell.exe -NoProfile -STA -File render-channel-tables.ps1 -Bin <copy of bin\Debug> -Out <dir> [-Skins a,b] [-Probe]
param(
    [Parameter(Mandatory)] [string]$Bin,
    [Parameter(Mandatory)] [string]$Out,
    [string[]]$Skins = @('DarkSkin', 'Light', 'Black and white'),
    [switch]$Probe
)

. (Join-Path $PSScriptRoot 'app-load.ps1')
$skinDir = Join-Path $Repo 'NextPlayer\Resources\Skins'
$Skins = @($Skins | ForEach-Object { $_ -split ',' })   # -File hands 'A,B' over as one string
New-Item -ItemType Directory -Force $Out | Out-Null
[Reflection.Assembly]::LoadFrom("$Bin\TextChannelLibrary.dll") | Out-Null

[Common.InterfaceMapper].GetMethod('SetType').MakeGenericMethod([AudioChannelLibrary.IAudioOutputInterface], [AudioChannelLibrary.WaveOutAudioInterface]).Invoke($null, @()) | Out-Null
$txtIf = [AppDomain]::CurrentDomain.GetAssemblies() | ForEach-Object { $_.GetTypes() } 2>$null | Where-Object { $_.Name -eq 'ITextOutputInterface' } | Select-Object -First 1
$txtImpl = [AppDomain]::CurrentDomain.GetAssemblies() | ForEach-Object { $_.GetTypes() } 2>$null | Where-Object { $_.IsClass -and -not $_.IsAbstract -and $txtIf.IsAssignableFrom($_) } | Select-Object -First 1
if ($Probe) { Write-Host "text interface: $txtIf -> $txtImpl" }
[Common.InterfaceMapper].GetMethod('SetType').MakeGenericMethod($txtIf, $txtImpl).Invoke($null, @()) | Out-Null
$editorType = $np.GetType('NextPlayer.AudioOutputEditorControl')
$textEditorType = $np.GetType('NextPlayer.TextOutputEditorControl')


function Pump {
    for ($i = 0; $i -lt 6; $i++) {
        [Windows.Threading.Dispatcher]::CurrentDispatcher.Invoke([Action] {}, 'ApplicationIdle')
    }
}


# --- Data: 4 logical channels, 6 outputs, links as in Anna's pictures
function New-AudioData([int]$Count = 4, [switch]$EmptyDescription) {
    $logical = New-Object 'Common.ChannelCollection[AudioChannelLibrary.AudioLogicalChannel]'
    $names = 'Whole scene', 'Spot 1', 'Surround', 'Test', 'Fx', 'Voice', 'Band', 'Extra', 'Reserve'
    for ($i = 0; $i -lt $Count; $i++) {
        $ch = $logical.CreateNewChannel()
        $ch.Description = $names[$i]
    }

    $st = New-Object AudioChannelLibrary.AudioEnvironmentStorage
    $types = $null
    $outs = @(
        @('Main left', 'ASIO', 'Focusrite USB ASIO', 1),
        @('Main right', 'ASIO', 'Focusrite USB ASIO', 2),
        @('Spot 1', 'ASIO', 'Focusrite USB ASIO', 3),
        @('Surround left', 'WASAPI', $null, 1),
        @('Surround right', 'ASIO', 'Focusrite USB ASIO with a very long driver name', 4),
        @('Foyer', 'Wave Out', $null, 1)
    )
    foreach ($o in $outs) {
        $p = $st.Physical.CreateNewChannel()
        $types = [AudioChannelLibrary.AudioPhysicalChannel]::AudioInterfaceTypeList
        try { $st.PrepareLinks() } catch { Write-Host "PrepareLinks: $($_.Exception.InnerException.Message)" }
    if ($Probe) { $l0 = @($st.Links)[0]; Write-Host "link0 mappings=$($l0.MappingCollection.Count) volume=$($l0.Volume) enabled=$($l0.IsEnabled)" }
    if ($Probe) { Write-Host ('types: ' + (($types | ForEach-Object { "[$($_.Name)]" }) -join ', ')) }
        $t = $types | Where-Object { $_.Name -eq $o[1] } | Select-Object -First 1
        if ($t) { $p.AudioInterfaceType = $t }
        if ($o[2]) { $p.AudioInterface.DriverName = $o[2] }
        $p.DeviceChannel = $o[3]
        $p.Description = $o[0]
    }
    if ($EmptyDescription) {
        $st.Physical[2].Description = ''
        $st.Physical[4].Description = ''
        $st.Physical[3].Description = ''
    }
    foreach ($pair in @(@(1, 1), @(1, 2), @(4, 1), @(4, 2), @(2, 3), @(3, 4), @(3, 5), @(1, 6))) {
        if ($pair[0] -le $Count) { $st.Links.CreateNewLink($pair[0], $pair[1]) | Out-Null }
    }
    try { $st.PrepareLinks() } catch { Write-Host "PrepareLinks: $($_.Exception.InnerException.Message)" }
    if ($Probe) { $l0 = @($st.Links)[0]; Write-Host "link0 mappings=$($l0.MappingCollection.Count) volume=$($l0.Volume) enabled=$($l0.IsEnabled)" }
    if ($Probe) { Write-Host ('types: ' + (($types | ForEach-Object { $_.Name }) -join ', ')) }
    @{ Logical = $logical; Storage = $st }
}


function New-TextData {
    $logical = New-Object 'Common.ChannelCollection[TextChannelLibrary.TextLogicalChannel]'
    foreach ($n in 'Subtitles', 'Prompter') { ($logical.CreateNewChannel()).Description = $n }
    $st = New-Object TextChannelLibrary.TextEnvironmentStorage
    foreach ($n in 'Screen left', 'Screen right', 'Prompter') {
        $p = $st.Physical.GetType().GetMethods() | Where-Object { $_.Name -eq 'CreateNewChannel' -and $_.IsGenericMethodDefinition } | ForEach-Object { $_.MakeGenericMethod([TextChannelLibrary.TextPhysicalChannel]).Invoke($st.Physical, @()) } | Select-Object -First 1
        $p.Description = $n
    }
    $st.Links.CreateNewLink(1, 1) | Out-Null
    $st.Links.CreateNewLink(1, 2) | Out-Null
    $st.Links.CreateNewLink(2, 3) | Out-Null
    @{ Logical = $logical; Storage = $st }
}


function Dump-Columns($ed) {
    $hdr = $ed.Template.FindName('PART_PhysicalHeader', $ed)
    $rows = $ed.Template.FindName('PART_PhysicalRows', $ed)
    $grids = @()
    $stack = New-Object Collections.Stack; $stack.Push($hdr); $stack.Push($rows)
    while ($stack.Count) { $n = $stack.Pop(); if ($n -is [WpfResources.CustomizableGrid]) { $grids += $n; continue }
        for ($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($n); $i++) { $stack.Push([Windows.Media.VisualTreeHelper]::GetChild($n, $i)) } }
    $g0 = $grids | Where-Object { $_.TemplatedParent -eq $null } | Select-Object -First 1
    $hg = $grids[0]
    Write-Host ("editor {0:N1} slot {1:N1} grids {2}" -f $ed.ActualWidth, [Windows.Controls.Primitives.LayoutInformation]::GetLayoutSlot($ed).Width, $grids.Count)
    foreach ($g in $grids | Select-Object -First 2) {
        $cols = for ($c = 0; $c -lt $g.ColumnDefinitions.Count; $c++) {
            $max = ($grids | ForEach-Object { $_.Children } | Where-Object { [Windows.Controls.Grid]::GetColumn($_) -eq $c } | ForEach-Object { $_.DesiredSize.Width } | Measure-Object -Maximum).Maximum
            "{0}:{1:N1}/{2:N1}" -f $c, $g.ColumnDefinitions[$c].ActualWidth, $max }
        Write-Host ("grid w={0:N1} desired={1:N1}  {2}" -f $g.ActualWidth, $g.DesiredSize.Width, ($cols -join ' '))
    }
}


# What UI Automation's Toggle does to the switch (ToggleButtonAutomationPeer): OnToggle, no click
function Toggle-Switch($ed, [string]$Id) {
    $stack = New-Object Collections.Stack; $stack.Push($ed)
    while ($stack.Count) { $n = $stack.Pop()
        if ($n -is [Windows.Controls.Primitives.ToggleButton] -and [Windows.Automation.AutomationProperties]::GetAutomationId($n) -eq $Id) {
            [Windows.Controls.Primitives.ToggleButton].GetMethod('OnToggle', [Reflection.BindingFlags]'NonPublic,Instance').Invoke($n, $null); return }
        for ($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($n); $i++) { $stack.Push([Windows.Media.VisualTreeHelper]::GetChild($n, $i)) } }
    throw "switch $Id not found"
}


function Switch-States($ed) {
    $s = @()
    $stack = New-Object Collections.Stack; $stack.Push($ed)
    while ($stack.Count) { $n = $stack.Pop()
        if ($n -is [Windows.Controls.Primitives.ToggleButton] -and [Windows.Automation.AutomationProperties]::GetAutomationId($n) -like 'Show*Switch') { $s += "$([Windows.Automation.AutomationProperties]::GetAutomationId($n))=$($n.IsChecked)" }
        for ($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($n); $i++) { $stack.Push([Windows.Media.VisualTreeHelper]::GetChild($n, $i)) } }
    $s -join ' '
}


function Get-Cells($root) {
    $list = New-Object Collections.ArrayList
    $stack = New-Object Collections.Stack; $stack.Push($root)
    while ($stack.Count) { $n = $stack.Pop(); if ($n -is [WpfResources.ChannelLinkCell]) { [void]$list.Add($n) }
        for ($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($n); $i++) { $stack.Push([Windows.Media.VisualTreeHelper]::GetChild($n, $i)) } }
    $list
}


# Renders one editor; $Width is the width the window gives the table (window width - 18)
function Render-Editor($Data, [double]$Width, [bool]$Links, [bool]$Devices, [string]$File, [switch]$Text,
                       [scriptblock]$After, [switch]$Scroll) {
    $ed = if ($Text) { [Activator]::CreateInstance($textEditorType) } else { [Activator]::CreateInstance($editorType) }
    $ed.SetResourceReference([Windows.FrameworkElement]::StyleProperty, $(if ($Text) { 'TextOutputEditorStyle' } else { 'AudioOutputEditorStyle' }))
    $ed.LogicalChannels = $Data.Logical
    $ed.ChannelStorage = $Data.Storage
    $ed.ShowLinks = $Links
    $ed.ShowDevices = $Devices

    $frame = New-Object Windows.Controls.Border
    $frame.SetResourceReference([Windows.Controls.Border]::BackgroundProperty, 'BackgroundBrush')
    $frame.SetResourceReference([Windows.Controls.Control]::ForegroundProperty, 'MainTextBrush') 2>$null
    $frame.Padding = New-Object Windows.Thickness 4
    $frame.Width = $Width + 8
    $frame.VerticalAlignment = 'Top'
    if ($Scroll) {
        # As in the Settings window: a ScrollViewer (vertical only) around a StackPanel around the editor
        $sv = New-Object Windows.Controls.ScrollViewer
        $sv.SetResourceReference([Windows.FrameworkElement]::StyleProperty, 'ScrollViewerAutoStyle')
        $sv.HorizontalScrollBarVisibility = 'Disabled'
        $sv.Height = 300
        $panel = New-Object Windows.Controls.StackPanel
        [void]$panel.Children.Add($ed)
        $sv.Content = $panel
        $frame.Child = $sv
    } else {
        $frame.Child = $ed
    }

    $p = New-Object Windows.Interop.HwndSourceParameters 'render'
    $p.Width = [int]($Width + 8); $p.Height = 1200
    $p.WindowStyle = 0x80000000   # WS_POPUP, never shown
    $src = New-Object Windows.Interop.HwndSource $p
    $src.SizeToContent = 'WidthAndHeight'
    $src.RootVisual = $frame
    Pump
    if ($After) { & $After $ed; Pump }

    $h = [Math]::Ceiling($frame.ActualHeight)
    $w = $frame.ActualWidth
    $dpi = 120
    $bmp = New-Object Windows.Media.Imaging.RenderTargetBitmap ([int][Math]::Ceiling($w * $dpi / 96)), ([int][Math]::Ceiling($h * $dpi / 96)), $dpi, $dpi, ([Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($frame)
    Save-Png $bmp $File

    if ($Probe) { Dump-Columns $ed }
    if ($Probe) { Write-Host "loaded=$($ed.IsLoaded) links=$($Data.Storage.Links.Count) cells=$((Get-Cells $ed | Where-Object { $_.HasLink }).Count)/$((Get-Cells $ed).Count)" }
    $state = "$(Switch-States $ed) links=$($ed.ShowLinks) devices=$($ed.ShowDevices) tipL='$($ed.ShowLinksToolTip)' tipD='$($ed.ShowDevicesToolTip)' size=$([int]$w)x$([int]$h)"
    $src.RootVisual = $null
    $src.Dispose()
    $state
}


if ($Probe) {
    Load-Skin "$skinDir\DarkSkin.tps"
    Write-Host "scroll both 480:  $(Render-Editor (New-AudioData) 462 $true $true "$Out\scroll-both-480.png" -Scroll)"
    Write-Host "scroll both 640:  $(Render-Editor (New-AudioData) 622 $true $true "$Out\scroll-both-640.png" -Scroll)"
    Write-Host "scroll devs 480:  $(Render-Editor (New-AudioData) 462 $false $true "$Out\scroll-devices-480.png" -Scroll)"
    return
}


foreach ($skinName in $Skins) {
    Load-Skin "$skinDir\$skinName.tps"
    $tag = ($skinName -replace ' ', '-').ToLower()
    $data = New-AudioData

    Write-Host "$skinName links-only 480:    $(Render-Editor $data 462 $true $false "$Out\$tag-links-only-480.png")"
    Write-Host "$skinName devices-only 480:  $(Render-Editor $data 462 $false $true "$Out\$tag-devices-only-480.png")"
    Write-Host "$skinName both 640:          $(Render-Editor $data 622 $true $true "$Out\$tag-both-640.png")"
    Write-Host "$skinName both-off 480:      $(Render-Editor $data 462 $false $false "$Out\$tag-both-off-480.png")"
    Write-Host "$skinName both stored, 480:  $(Render-Editor $data 462 $true $true "$Out\$tag-narrow-both-stored-480.png")"

    $empty = New-AudioData -EmptyDescription
    Write-Host "$skinName empty desc 480:    $(Render-Editor $empty 462 $false $true "$Out\$tag-empty-description-480.png")"
    Write-Host "$skinName empty desc links:  $(Render-Editor $empty 462 $true $false "$Out\$tag-empty-description-links-480.png")"

    Write-Host "$skinName text 480:          $(Render-Editor (New-TextData) 462 $true $true "$Out\$tag-text-480.png" -Text)"

    # Narrow-window rule: links only at 480, click "Show devices" (the off switch)
    $clickDevices = { param($ed) Toggle-Switch $ed 'ShowDevicesSwitch' }
    Write-Host "$skinName click devices 480: $(Render-Editor $data 462 $true $false "$Out\$tag-click-devices-480.png" -After $clickDevices)"
    $clickLinks = { param($ed) Toggle-Switch $ed 'ShowLinksSwitch' }
    Write-Host "$skinName click links 480:   $(Render-Editor $data 462 $false $true "$Out\$tag-click-links-480.png" -After $clickLinks)"
    Write-Host "$skinName click devices 640: $(Render-Editor $data 622 $true $false "$Out\$tag-click-devices-640.png" -After $clickDevices)"

    # Room runs out: both at 640, then 2 more logical channels
    $addTwo = { param($ed) $ed.LogicalChannels.CreateNewChannel() | Out-Null; $ed.LogicalChannels.CreateNewChannel() | Out-Null; $ed.LogicalChannels.CreateNewChannel() | Out-Null }
    Write-Host "$skinName 640 + 3 logical:   $(Render-Editor (New-AudioData) 622 $true $true "$Out\$tag-both-640-add-logical.png" -After $addTwo)"
}
