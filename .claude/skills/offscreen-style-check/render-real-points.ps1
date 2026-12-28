# Example of a render with the player's own compiled dictionaries (app-load.ps1): the effect graph points of the
# volume and panning editors in every skin, not played and half played, the middle point selected (240 DPI).
# powershell.exe -NoProfile -STA -File render-real-points.ps1 -Bin <copy of bin\Debug> -Out <dir> [-Order before|after]
#   -Order before: the skin is loaded before the controls exist (the player's start-up with a stored skin)
#   -Order after:  the controls exist in DarkSkin, then the skin is loaded (a skin loaded while an editor is shown)
param([Parameter(Mandatory)][string]$Bin,
      [Parameter(Mandatory)][string]$Out,
      [string]$Order = 'before',
      [string[]]$Skins = @('DarkSkin', 'Rainbow', 'Black and white'))

# PointListEditor's type initializer reads IEffectDurationConfiguration: register a fake before the dictionaries load
$PreLoad = {
    Add-Type -ReferencedAssemblies "$Bin\Common.dll", 'System.dll' -TypeDefinition @'
public class FakeDuration : Common.IEffectDurationConfiguration {
    public System.TimeSpan DefaultDuration { get; set; }
}
'@
    $d = New-Object FakeDuration
    $d.DefaultDuration = [TimeSpan]::FromSeconds(10)
    Register-Fake ([Common.IEffectDurationConfiguration]) $d
}
. "$PSScriptRoot\app-load.ps1"
New-Item -ItemType Directory -Force $Out | Out-Null
$skinDir = "$Repo\NextPlayer\Resources\Skins"


function New-Points([single]$Min, [double[][]]$Xy) {
    $list = New-Object PlayerActions.AutomationPointCollection
    $list.MinimumY = $Min
    foreach ($p in $Xy) { $list.Add((New-Object PlayerActions.AutomationPoint ([double]$p[0]), ([single]$p[1]))) }
    , $list
}


function New-Editor([string]$Style, $Points, [int]$PlayedMs) {
    $ed = New-Object WpfResources.PointListEditor
    $ed.SetResourceReference([Windows.FrameworkElement]::StyleProperty, $Style)
    $ed.ItemsSource = $Points
    $ed.HasDuration = $true
    $ed.Duration = [TimeSpan]::FromSeconds(10)
    $ed.NoDurationFactor = 1.5
    $ed.Position = [TimeSpan]::FromMilliseconds($PlayedMs)
    $ed.Height = 90
    $ed.Margin = '6'
    $ed
}


foreach ($skinName in $Skins) {
    $tag = switch ($skinName) { 'DarkSkin' { 'dark' } 'Rainbow' { 'rainbow' } 'Black and white' { 'bw' } }
    if ($Order -eq 'before') { Load-Skin "$skinDir\$skinName.tps" } else { Load-Skin "$skinDir\DarkSkin.tps" }
    $grid = New-Object Windows.Controls.Primitives.UniformGrid -Property @{ Columns = 2 }
    $grid.SetResourceReference([Windows.Controls.Panel]::BackgroundProperty, 'BackgroundBrush')
    $editors = @()
    foreach ($played in 0, 5000) {
        $vol = New-Points 0 @(@(0, 0.2), @(2500, 0.8), @(5000, 0.5), @(7500, 1.0), @(10000, 0.1))
        $pan = New-Points -1 @(@(0, -0.6), @(2500, 0.6), @(5000, 0.0), @(7500, -0.9), @(10000, 0.9))
        $e1 = New-Editor 'PointListEditorStyle' $vol $played
        $e2 = New-Editor 'PanPointListEditorStyle' $pan $played
        $grid.Children.Add($e1) | Out-Null
        $grid.Children.Add($e2) | Out-Null
        $editors += $e1, $e2
    }
    $w = 760; $h = 220
    # Containers exist only after a layout pass; the selection is the container's IsSelected
    Render $grid $w $h | Out-Null
    foreach ($e in $editors) { $c = $e.ItemContainerGenerator.ContainerFromIndex(2); if ($c) { $c.IsSelected = $true } }
    Render $grid $w $h | Out-Null
    if ($Order -eq 'after') {
        Load-Skin "$skinDir\$skinName.tps"
        Render $grid $w $h | Out-Null
    }
    # A template part's state, read after the layout: how many points show the outline
    $n = 0
    foreach ($e in $editors) {
        for ($i = 0; $i -lt $e.Items.Count; $i++) {
            $pt = [Windows.Media.VisualTreeHelper]::GetChild($e.ItemContainerGenerator.ContainerFromIndex($i), 0)
            $o = $pt.Template.FindName('Outline', $pt)
            if ($o -and $o.Visibility -eq 'Visible') { $n++ }
        }
    }
    "$skinName ($Order): $n points outlined"
    Save-Png (Render $grid $w $h 240) "$Out\$tag-points.png"
}
