# Off-screen render of the framed toggles (axis X/Y/Z, projection X-Y.., skin editor B/I, framed image toggles) in the
# three skins, and the ink bounding box of each button's content against the button box.
# Windows PowerShell 5.1, -STA:  powershell.exe -NoProfile -STA -File measure-toggles.ps1 -Bin <bin> -Src <dir> -Out <dir>
#   -Src: Skins\*.xaml (NextPlayer\Skins plus WpfTemplates Colors.xaml), Tps\*.tps, Mimic\*.xaml (single elements copied
#         from windows that cannot be loaded here: projection buttons, skin editor B / I)
param([string]$Bin, [string]$Src, [string]$Out, [double]$Dpi = 120)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Xaml
foreach ($a in 'Common', 'AudioChannelLibrary', 'AudioPlayerLibrary', 'PlayerActions', 'WpfResources', 'WpfTemplates') {
    [Reflection.Assembly]::LoadFrom("$Bin\$a.dll") | Out-Null
}
New-Item -ItemType Directory -Force $Out, "$Out\cells" | Out-Null
$metrics = Join-Path $Out 'metrics.txt'
$csv = Join-Path $Out 'metrics.csv'
Set-Content $metrics "Measure $(Get-Date -Format s) bin=$Bin src=$Src dpi=$Dpi"
Set-Content $csv 'skin,control,state,boxX,boxW,boxY,boxH,inkL,inkR,inkT,inkB,dH,dV'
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
$ns = 'xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:res="http://nextplayer.nikitins.dk/Resources"'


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
        $i = $x.IndexOf('>', $x.IndexOf('<ResourceDictionary')) + 1
        $x = $x.Insert($i, "`r`n$opacities")
    }
    [Windows.Markup.XamlReader]::Parse($x)
}


function New-Resources($Skin) {
    $rd = New-Object Windows.ResourceDictionary
    $rd.MergedDictionaries.Add((Read-Dictionary "$Src\Skins\Colors.xaml" $Skin))
    foreach ($f in 'Texts', 'Graphics', 'Buttons', 'CheckBox', 'CoordinateAxisSelector') {
        $rd.MergedDictionaries.Add((Read-Dictionary "$Src\Skins\$f.xaml" $Skin -Inject))
    }
    $rd
}


function Get-Mimic([string]$Name) {
    $x = (Get-Content "$Src\Mimic\$Name.xaml" -Raw).Trim()
    $x = $x -replace '^<(\w+)', "<`$1 $ns"
    [Windows.Markup.XamlReader]::Parse($x)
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


# Ink bounding box of the button's content: pixels inside the frame (inset 3 px) that differ from the same button
# rendered without content ($Bare) by more than half the largest difference; margins in px against the layout box
function Measure-Button($Bmp, $Bare, $Root, $Button) {
    $k = $Dpi / 96
    $p = $Button.TranslatePoint((New-Object Windows.Point 0, 0), $Root)
    $bx = $p.X * $k; $by = $p.Y * $k; $bw = $Button.ActualWidth * $k; $bh = $Button.ActualHeight * $k
    $x0 = [int][Math]::Ceiling($bx) + 3; $y0 = [int][Math]::Ceiling($by) + 3
    $x1 = [int][Math]::Floor($bx + $bw) - 4; $y1 = [int][Math]::Floor($by + $bh) - 4
    $w = $x1 - $x0 + 1; $h = $y1 - $y0 + 1
    $stride = $w * 4
    $buf = New-Object byte[] ($stride * $h)
    $Bmp.CopyPixels((New-Object Windows.Int32Rect $x0, $y0, $w, $h), $buf, $stride, 0)
    $bareBuf = New-Object byte[] ($stride * $h)
    $Bare.CopyPixels((New-Object Windows.Int32Rect $x0, $y0, $w, $h), $bareBuf, $stride, 0)
    $dist = New-Object double[] ($w * $h)
    $max = 0.0
    for ($j = 0; $j -lt $w * $h; $j++) {
        $i = $j * 4
        $d = [Math]::Sqrt([Math]::Pow($buf[$i + 2] - $bareBuf[$i + 2], 2) + [Math]::Pow($buf[$i + 1] - $bareBuf[$i + 1], 2) + [Math]::Pow($buf[$i] - $bareBuf[$i], 2))
        $dist[$j] = $d
        if ($d -gt $max) { $max = $d }
    }
    $minX = $w; $maxX = -1; $minY = $h; $maxY = -1
    for ($y = 0; $y -lt $h; $y++) {
        for ($x = 0; $x -lt $w; $x++) {
            if ($dist[$y * $w + $x] -gt $max / 2) {
                if ($x -lt $minX) { $minX = $x }; if ($x -gt $maxX) { $maxX = $x }
                if ($y -lt $minY) { $minY = $y }; if ($y -gt $maxY) { $maxY = $y }
            }
        }
    }
    if ($maxX -lt 0) { return $null }
    $l = $x0 + $minX - $bx; $r = $bx + $bw - ($x0 + $maxX + 1)
    $t = $y0 + $minY - $by; $b = $by + $bh - ($y0 + $maxY + 1)
    [pscustomobject]@{ BoxX = $bx; BoxW = $bw; BoxY = $by; BoxH = $bh; L = $l; R = $r; T = $t; B = $b; DH = $l - $r; DV = $t - $b }
}


function Write-Result([string]$Skin, [string]$Control, [string]$State, $M) {
    if ($null -eq $M) { Log ('{0,-12} {1,-8} no ink' -f $Control, $State); return }
    $f = { param($v) $v.ToString('0.0', $culture) }
    Log ('{0,-12} {1,-8} box {2,5}x{3,-5} L {4,5} R {5,5} T {6,5} B {7,5}   dH {8,5} dV {9,5}' -f $Control, $State,
        (& $f $M.BoxW), (& $f $M.BoxH), (& $f $M.L), (& $f $M.R), (& $f $M.T), (& $f $M.B), (& $f $M.DH), (& $f $M.DV))
    Add-Content $csv (($Skin, $Control, $State, (& $f $M.BoxX), (& $f $M.BoxW), (& $f $M.BoxY), (& $f $M.BoxH),
        (& $f $M.L), (& $f $M.R), (& $f $M.T), (& $f $M.B), (& $f $M.DH), (& $f $M.DV)) -join ',')
}


function Render-Cell($Res, $Content, [string]$File, [int]$W = 120, [int]$H = 40) {
    $cell = New-Object Windows.Controls.Border -Property @{ Background = $Res['BackgroundBrush']; Padding = '4' }
    $cell.Resources = $Res
    $Content.HorizontalAlignment = 'Left'; $Content.VerticalAlignment = 'Top'
    $cell.Child = $Content
    $bmp = Render $cell $W $H
    Save-Png $bmp $File
    @{ Bmp = $bmp; Root = $cell }
}


# The same cell again with the content of the buttons removed
function Render-Bare($Cell, $Buttons, [int]$W = 120, [int]$H = 40) {
    foreach ($b in $Buttons) { $b.ContentTemplate = $null; $b.Content = $null }
    Render $Cell.Root $W $H
}


function Find-Children($Element, [type]$Type) {
    $n = [Windows.Media.VisualTreeHelper]::GetChildrenCount($Element)
    for ($i = 0; $i -lt $n; $i++) {
        $c = [Windows.Media.VisualTreeHelper]::GetChild($Element, $i)
        if ($c -is $Type) { $c } else { Find-Children $c $Type }
    }
}


foreach ($tps in Get-ChildItem "$Src\Tps\*.tps") {
    $tag = switch ($tps.BaseName) { 'DarkSkin' { 'dark' } 'Rainbow' { 'rainbow' } 'Black and white' { 'bw' } default { $tps.BaseName } }
    $skin = [Windows.Markup.XamlReader]::Parse((Get-Content $tps.FullName -Raw))
    $res = New-Resources $skin
    Log ""
    Log "#### $($tps.Name) ($tag)"

    # Axis selector of the 3D panning editor: each axis selected in turn, then disabled
    foreach ($sel in 'X', 'Y', 'Z', 'dis') {
        $axis = New-Object WpfResources.CoordinateAxisSelector
        $axis.Resources = $res
        $axis.Style = $res['CoordinateAxisSelectorStyle']
        $axis.SelectedAxis = [WpfResources.CoordinateAxes]$(if ($sel -eq 'dis') { 'X' } else { $sel })
        if ($sel -eq 'dis') { $axis.IsEnabled = $false }
        $r = Render-Cell $res $axis "$Out\cells\$tag-axis-$sel.png"
        $radios = @(Find-Children $axis ([Windows.Controls.RadioButton]))
        $labels = $radios | ForEach-Object { $_.Content }
        $results = foreach ($rb in $radios) { , @($rb, $rb.Content, $rb.IsChecked) }
        $bare = Render-Bare $r $radios
        foreach ($item in $results) {
            $rb = $item[0]; $content = $item[1]
            $state = if ($sel -eq 'dis') { if ($item[2]) { 'on-dis' } else { 'off-dis' } } elseif ($item[2]) { 'on' } else { 'off' }
            if ($sel -ne 'dis' -and $state -eq 'off' -and $content -ne $(if ($sel -eq 'X') { 'Y' } else { 'X' })) { continue }
            Write-Result $tag "axis-$content" $state (Measure-Button $r.Bmp $bare $r.Root $rb)
        }
    }

    # Mimics: projection buttons of the position editor, skin editor Bold / Italic
    foreach ($m in Get-ChildItem "$Src\Mimic\*.xaml") {
        foreach ($checked in $false, $true) {
            $c = Get-Mimic $m.BaseName
            $c.IsChecked = $checked
            $state = if ($checked) { 'on' } else { 'off' }
            $r = Render-Cell $res $c "$Out\cells\$tag-$($m.BaseName)-$state.png"
            $bare = Render-Bare $r @($c); Write-Result $tag $m.BaseName $state (Measure-Button $r.Bmp $bare $r.Root $c)
        }
    }

    # Framed image toggles
    foreach ($img in 'PreviewImage', 'PlayingImage', 'NextImage') {
        foreach ($checked in $false, $true) {
            $c = New-Object Windows.Controls.Primitives.ToggleButton
            $c.Style = $res['ToggleImageButtonStyle']; $c.Content = $res[$img]; $c.IsChecked = $checked
            $state = if ($checked) { 'on' } else { 'off' }
            $r = Render-Cell $res $c "$Out\cells\$tag-$img-$state.png"
            $bare = Render-Bare $r @($c); Write-Result $tag $img $state (Measure-Button $r.Bmp $bare $r.Root $c)
        }
    }
}
