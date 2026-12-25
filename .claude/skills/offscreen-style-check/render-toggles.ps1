# Off-screen render of the toggle-like controls of NexT Player in the three skins, every state, without the player.
# Windows PowerShell 5.1, -STA:  powershell.exe -NoProfile -STA -File render-toggles.ps1 -Bin <bin> -Src <dir> -Out <dir>
#   -Bin  build output (DLLs); -Src folder with Skins\*.xaml (NextPlayer\Skins plus WpfTemplates Colors.xaml) and Tps\*.tps
# Writes per skin a sheet <skin>-sheet.png, one PNG per cell (cells\<skin>-<control>-<state>.png) and metrics.txt.
param([string]$Bin, [string]$Src, [string]$Out, [double]$Dpi = 120)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Xaml
foreach ($a in 'Common', 'AudioChannelLibrary', 'AudioPlayerLibrary', 'PlayerActions', 'WpfResources', 'WpfTemplates') {
    [Reflection.Assembly]::LoadFrom("$Bin\$a.dll") | Out-Null
}
New-Item -ItemType Directory -Force $Out, "$Out\cells" | Out-Null
$metrics = Join-Path $Out 'metrics.txt'
Set-Content $metrics "Render $(Get-Date -Format s) bin=$Bin src=$Src dpi=$Dpi"
function Log([string]$s) { Add-Content $metrics $s; $s }

$opacities = @'
	<system:Double xmlns:system="clr-namespace:System;assembly=mscorlib" x:Key="DisabledElementOpacity">0.6</system:Double>
	<system:Double xmlns:system="clr-namespace:System;assembly=mscorlib" x:Key="MouseOverOpacity">0.6</system:Double>
	<system:Double xmlns:system="clr-namespace:System;assembly=mscorlib" x:Key="MouseOverOnOpacity">0.8</system:Double>
	<system:Double xmlns:system="clr-namespace:System;assembly=mscorlib" x:Key="MouseOverOffOpacity">0.3</system:Double>
	<system:Double xmlns:system="clr-namespace:System;assembly=mscorlib" x:Key="DisabledTextOpacity">0.4</system:Double>
'@
$changer = New-Object WpfResources.ColorChangerConverter
$culture = [Globalization.CultureInfo]::InvariantCulture


function Get-Skin([string]$Tps) {
    [Windows.Markup.XamlReader]::Parse((Get-Content $Tps -Raw))
}


function Read-Dictionary([string]$File, $Skin, [switch]$Inject) {
    $x = Get-Content $File -Raw
    $x = [regex]::Replace($x, '\{res:SkinColorBinding (\w+)(?:, ConverterParameter=([-\d.]+))?\}', {
        param($m)
        $c = $Skin.($m.Groups[1].Value)
        $p = if ($m.Groups[2].Success) { $m.Groups[2].Value } else { '0' }
        $changer.Convert($c, [Windows.Media.Color], $p, $culture).ToString()
    })
    $x = [regex]::Replace($x, '\{res:SkinBinding (\w+)\}', { param($m) [string]$Skin.($m.Groups[1].Value) })
    $x = $x.Replace('Cursor="/Resources/AddCursor.cur"', 'Cursor="Cross"')
    if ($Inject) {
        # Style setters resolve StaticResource at parse time: give each file the opacities of Colors.xaml
        $i = $x.IndexOf('>', $x.IndexOf('<ResourceDictionary')) + 1
        $x = $x.Insert($i, "`r`n$opacities")
    }
    [Windows.Markup.XamlReader]::Parse($x)
}


function New-Resources($Skin) {
    $rd = New-Object Windows.ResourceDictionary
    $rd.MergedDictionaries.Add((Read-Dictionary "$Src\Skins\Colors.xaml" $Skin))
    foreach ($f in 'Texts', 'Graphics', 'Buttons', 'CheckBox', 'TabControl') {
        $rd.MergedDictionaries.Add((Read-Dictionary "$Src\Skins\$f.xaml" $Skin -Inject))
    }
    $rd
}


# Cells: control kind, content, states
$states = @(
    @{ Id = 'off'; Checked = $false; Enabled = $true },
    @{ Id = 'on'; Checked = $true; Enabled = $true },
    @{ Id = 'off-dis'; Checked = $false; Enabled = $false },
    @{ Id = 'on-dis'; Checked = $true; Enabled = $false })

$rows = @(
    @{ Id = 'set-assign'; Kind = 'setting'; Content = 'EffectAssignImage'; Note = 'ToggleImageSettingButtonStyle, PlaylistIconPen' },
    @{ Id = 'set-stop'; Kind = 'setting'; Content = 'MainLineStopImage'; Note = 'ToggleImageSettingButtonStyle, ExecutionTypePen' },
    @{ Id = 'set-target'; Kind = 'setting'; Content = 'EffectToLastMainImage'; Note = 'ToggleImageSettingButtonStyle, EffectThinPen' },
    @{ Id = 'set-mute'; Kind = 'setting'; Content = 'MuteImage'; Note = 'ToggleImageSettingButtonStyle (ToggleButton)' },
    @{ Id = 'text-x'; Kind = 'text'; Content = 'X'; Note = 'ToggleTextButtonStyle' },
    @{ Id = 'rect-preview'; Kind = 'rectimage'; Content = 'PreviewImage'; Note = 'ToggleImageButtonStyle' },
    @{ Id = 'rect-playing'; Kind = 'rectimage'; Content = 'PlayingImage'; Note = 'ToggleImageButtonStyle' },
    @{ Id = 'rect-next'; Kind = 'rectimage'; Content = 'NextImage'; Note = 'ToggleImageButtonStyle' },
    @{ Id = 'check-text'; Kind = 'check'; Content = 'Stop after'; Note = 'CheckBoxWithTextStyle' },
    @{ Id = 'check-notext'; Kind = 'checknotext'; Content = ''; Note = 'CheckBoxNoTextStyle' },
    @{ Id = 'parallel'; Kind = 'parallel'; Content = '2'; Note = 'ParallelPlayFileButtonStyle: off=active, on=playing, dis=inactive' },
    @{ Id = 'parallel-fx'; Kind = 'parallelfx'; Content = '3'; Note = 'ParallelPlayEffectButtonStyle: off=active, on=playing, dis=inactive' })


function New-Control($Row, $State, $Res) {
    switch ($Row.Kind) {
        'setting' {
            $c = if ($Row.Content -eq 'MuteImage') { New-Object Windows.Controls.Primitives.ToggleButton } else { New-Object Windows.Controls.RadioButton }
            $c.Style = $Res['ToggleImageSettingButtonStyle']; $c.Content = $Res[$Row.Content]
        }
        'text' {
            $c = New-Object Windows.Controls.RadioButton
            $c.Style = $Res['ToggleTextButtonStyle']; $c.Content = $Row.Content
            $c.VerticalContentAlignment = 'Center'; $c.Padding = New-Object Windows.Thickness 2, 2, 2, 2
        }
        'rectimage' {
            $c = New-Object Windows.Controls.Primitives.ToggleButton
            $c.Style = $Res['ToggleImageButtonStyle']; $c.Content = $Res[$Row.Content]
        }
        'check' {
            $c = New-Object Windows.Controls.CheckBox
            $c.Style = $Res['CheckBoxWithTextStyle']; $c.Content = $Row.Content
        }
        'checknotext' {
            $c = New-Object Windows.Controls.CheckBox
            $c.Style = $Res['CheckBoxNoTextStyle']; $c.Height = 24
        }
        { $_ -in 'parallel', 'parallelfx' } {
            $c = New-Object WpfResources.ParallelPlayButton
            $c.Style = $Res[$(if ($Row.Kind -eq 'parallel') { 'ParallelPlayFileButtonStyle' } else { 'ParallelPlayEffectButtonStyle' })]
            $c.Content = $Row.Content; $c.Visibility = 'Visible'; $c.Height = 30
            $c.IsPlaying = $State.Checked
            $c.IsEnabled = $State.Enabled
            return $c
        }
    }
    $c.IsChecked = $State.Checked
    $c.IsEnabled = $State.Enabled
    $c
}


function Render($Element, [int]$W, [int]$H) {
    $Element.Measure((New-Object Windows.Size $W, $H))
    $Element.Arrange((New-Object Windows.Rect 0, 0, $W, $H))
    $Element.UpdateLayout()
    $px = [int][Math]::Ceiling($W * $Dpi / 96); $py = [int][Math]::Ceiling($H * $Dpi / 96)
    $bmp = New-Object Windows.Media.Imaging.RenderTargetBitmap $px, $py, $Dpi, $Dpi, ([Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($Element)
    $bmp
}


function Save-Png($Bmp, [string]$File) {
    $enc = New-Object Windows.Media.Imaging.PngBitmapEncoder
    $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($Bmp))
    $fs = [IO.File]::Create($File); try { $enc.Save($fs) } finally { $fs.Close() }
}


function Get-Pixels($Bmp, $Element) {
    # The pixels of the element alone (its layout box inside the rendered cell)
    $p = $Element.TranslatePoint((New-Object Windows.Point 0, 0), [Windows.Media.VisualTreeHelper]::GetParent($Element))
    $k = $Dpi / 96
    $x = [int][Math]::Round($p.X * $k); $y = [int][Math]::Round($p.Y * $k)
    $w = [int][Math]::Floor($Element.ActualWidth * $k); $h = [int][Math]::Floor($Element.ActualHeight * $k)
    $w = [Math]::Min($w, $Bmp.PixelWidth - $x); $h = [Math]::Min($h, $Bmp.PixelHeight - $y)
    $stride = $w * 4
    $buf = New-Object byte[] ($stride * $h)
    $Bmp.CopyPixels((New-Object Windows.Int32Rect $x, $y, $w, $h), $buf, $stride, 0)
    , $buf
}


# Ink: share of pixels whose colour lies farther than 60 (RGB distance) from the most frequent colour of the cell
function Get-Ink([byte[]]$Buf) {
    $count = @{}
    for ($i = 0; $i -lt $Buf.Length; $i += 4) { $k = ([int]$Buf[$i + 2] -shl 16) -bor ([int]$Buf[$i + 1] -shl 8) -bor [int]$Buf[$i]; $count[$k] = 1 + [int]$count[$k] }
    $mode = ($count.GetEnumerator() | Sort-Object Value -Descending | Select-Object -First 1).Key
    $mr = ($mode -shr 16) -band 255; $mg = ($mode -shr 8) -band 255; $mb = $mode -band 255
    $ink = 0; $n = $Buf.Length / 4
    for ($i = 0; $i -lt $Buf.Length; $i += 4) {
        $d = [Math]::Sqrt([Math]::Pow($Buf[$i + 2] - $mr, 2) + [Math]::Pow($Buf[$i + 1] - $mg, 2) + [Math]::Pow($Buf[$i] - $mb, 2))
        if ($d -gt 60) { $ink++ }
    }
    @{ Mode = ('#{0:X2}{1:X2}{2:X2}' -f $mr, $mg, $mb); Ink = [Math]::Round(100.0 * $ink / $n, 1) }
}


# Mean RGB distance between two cells of the same size (0..441)
function Get-Difference([byte[]]$A, [byte[]]$B) {
    if ($A.Length -ne $B.Length) { return -1 }
    $sum = 0.0
    for ($i = 0; $i -lt $A.Length; $i += 4) {
        $sum += [Math]::Sqrt([Math]::Pow($A[$i + 2] - $B[$i + 2], 2) + [Math]::Pow($A[$i + 1] - $B[$i + 1], 2) + [Math]::Pow($A[$i] - $B[$i], 2))
    }
    [Math]::Round($sum / ($A.Length / 4), 1)
}


foreach ($tps in Get-ChildItem "$Src\Tps\*.tps") {
    $tag = switch ($tps.BaseName) { 'DarkSkin' { 'dark' } 'Rainbow' { 'rainbow' } 'Black and white' { 'bw' } default { $tps.BaseName } }
    $skin = Get-Skin $tps.FullName
    $res = New-Resources $skin
    Log ""
    Log "#### $($tps.Name) ($tag)"
    Log ('{0,-14} {1,-8} {2,-9} {3,6} {4,10}' -f 'control', 'state', 'mode', 'ink%', 'diff(off)')

    # Sheet
    $grid = New-Object Windows.Controls.Grid
    $grid.Resources = $res
    $grid.Background = $res['BackgroundBrush']
    $grid.ColumnDefinitions.Add((New-Object Windows.Controls.ColumnDefinition -Property @{ Width = [Windows.GridLength]::new(110) }))
    foreach ($s in $states) { $grid.ColumnDefinitions.Add((New-Object Windows.Controls.ColumnDefinition -Property @{ Width = [Windows.GridLength]::new(90) })) }
    $r = 0
    foreach ($row in $rows) {
        $grid.RowDefinitions.Add((New-Object Windows.Controls.RowDefinition -Property @{ Height = [Windows.GridLength]::new(42) }))
        $label = New-Object Windows.Controls.TextBlock -Property @{ Text = $row.Id; Foreground = $res['MainTextBrush']; VerticalAlignment = 'Center'; Margin = '4,0' }
        [Windows.Controls.Grid]::SetRow($label, $r); $grid.Children.Add($label) | Out-Null
        $col = 1
        $offPixels = $null
        foreach ($s in $states) {
            # The cell alone, for the metrics and the before/after comparison
            $cell = New-Object Windows.Controls.Border -Property @{ Background = $res['BackgroundBrush']; Padding = '4' }
            $cell.Resources = $res
            $ctl = New-Control $row $s $res
            $ctl.HorizontalAlignment = 'Left'; $ctl.VerticalAlignment = 'Top'
            $cell.Child = $ctl
            $bmp = Render $cell 84 40
            Save-Png $bmp "$Out\cells\$tag-$($row.Id)-$($s.Id).png"
            $pix = Get-Pixels $bmp $ctl
            if ($s.Id -eq 'off') { $offPixels = $pix }
            $ink = Get-Ink $pix
            $diff = if ($s.Id -eq 'off') { '' } else { Get-Difference $offPixels $pix }
            Log ('{0,-14} {1,-8} {2,-9} {3,6} {4,10}' -f $row.Id, $s.Id, $ink.Mode, $ink.Ink, $diff)

            $ctl2 = New-Control $row $s $res
            $ctl2.HorizontalAlignment = 'Center'; $ctl2.VerticalAlignment = 'Center'
            [Windows.Controls.Grid]::SetRow($ctl2, $r); [Windows.Controls.Grid]::SetColumn($ctl2, $col)
            $grid.Children.Add($ctl2) | Out-Null
            $col++
        }
        $r++
    }
    Save-Png (Render $grid 470 (42 * $rows.Count)) "$Out\$tag-sheet.png"
}


