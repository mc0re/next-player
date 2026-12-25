# Hit areas of the panning point editor, off-screen (hit-area-check skill). Windows PowerShell 5.1, -STA.
$bin = 'C:\Dev\next-player\NextPlayer\bin\Debug'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
foreach ($a in 'Common', 'AudioChannelLibrary', 'AudioPlayerLibrary', 'PlayerActions', 'WpfResources') {
    [Reflection.Assembly]::LoadFrom("$bin\$a.dll") | Out-Null
}
Add-Type -ReferencedAssemblies "$bin\Common.dll" -TypeDefinition @'
public class HitDurationConfiguration : Common.IEffectDurationConfiguration {
    public System.TimeSpan DefaultDuration { get; set; }
    public HitDurationConfiguration() { DefaultDuration = System.TimeSpan.FromSeconds(1); }
}
'@
$mapper = [Reflection.Assembly]::LoadFrom("$bin\Common.dll").GetType('Common.InterfaceMapper')
$set = $mapper.GetMethods() | Where-Object { $_.Name -eq 'SetInstance' -and $_.IsGenericMethod } | Select-Object -First 1
$set.MakeGenericMethod([Common.IEffectDurationConfiguration]).Invoke($null, @([HitDurationConfiguration]::new())) | Out-Null

$xaml = Get-Content 'C:\Dev\next-player\NextPlayer\Skins\PointListEditor.xaml' -Raw
$xaml = $xaml.Replace('{res:SkinBinding MainFontSize}', '12').Replace('Cursor="/Resources/AddCursor.cur"', 'Cursor="Cross"')
$dict = [Windows.Markup.XamlReader]::Parse($xaml)
foreach ($k in 'GraphicsMarkBrush', 'ButtonTextBrush', 'MainTextBrush', 'PlaylistIconBrush', 'GraphicsBrush', 'GraphicsPlayedBrush',
               'EffectPointBrush', 'EffectPlainBrush', 'ActiveTextBrush', 'BackgroundBrush') {
    if (-not $dict.Contains($k)) { $dict[$k] = [Windows.Media.Brushes]::Gray }
}

function New-Points([double[][]]$List) {
    $coll = New-Object PlayerActions.AutomationPointCollection; $coll.MinimumY = -1
    foreach ($p in $List) { $coll.Add([PlayerActions.AutomationPoint]::new([double]$p[0], [single]$p[1])) }
    , $coll
}

function Test-Case([string]$Name, $Points, $Refs) {
    $ed = New-Object WpfResources.PointListEditor
    $ed.Resources.MergedDictionaries.Add($dict)
    $ed.Style = $dict['PanPointListEditorStyle']
    $ed.HasDuration = $true
    $ed.Duration = [TimeSpan]::FromMilliseconds(1000)
    $ed.ItemsSource = $Points
    if ($Refs) { $ed.ReferencePoints = $Refs; $ed.ReferenceLabel = 'Y' }
    $ed.Width = 300; $ed.Height = 64
    $host_ = New-Object Windows.Controls.Border; $host_.Child = $ed
    $host_.Measure((New-Object Windows.Size 300, 64)); $host_.Arrange((New-Object Windows.Rect 0, 0, 300, 64)); $host_.UpdateLayout()
    $graph = $ed.Template.FindName('PART_Graph', $ed)
    $curves = $null; $q = New-Object System.Collections.Queue; $q.Enqueue($ed); while ($q.Count) { $v = $q.Dequeue(); if ($v -is [WpfResources.PointListReferenceCurves]) { $curves = $v }; for ($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($v); $i++) { $q.Enqueue([Windows.Media.VisualTreeHelper]::GetChild($v, $i)) } }
    "   curves: style set=$($curves.Style -ne $null), IsHitTestVisible=$($curves.IsHitTestVisible), Stroke=$($curves.Stroke)"
    "== $Name (editor $($ed.ActualWidth) x $($ed.ActualHeight), graph $($graph.ActualWidth) x $($graph.ActualHeight))"

    foreach ($x in @(1, 2.5, 150, 156, 158, 160, 297.5, 299)) {
        $runs = @(); $last = $null; $from = 0
        for ($y = 0.0; $y -le 64; $y += 0.5) {
            $script:hitV = $null
            $filter = [Windows.Media.HitTestFilterCallback]{ param($d) if ($d -is [Windows.UIElement] -and -not $d.IsHitTestVisible) { [Windows.Media.HitTestFilterBehavior]::ContinueSkipSelfAndChildren } else { [Windows.Media.HitTestFilterBehavior]::Continue } }
            $result = [Windows.Media.HitTestResultCallback]{ param($r) $script:hitV = $r.VisualHit; [Windows.Media.HitTestResultBehavior]::Stop }
            [Windows.Media.VisualTreeHelper]::HitTest($ed, $filter, $result, (New-Object Windows.Media.PointHitTestParameters (New-Object Windows.Point ([Math]::Min($x, 299.5)), ([Math]::Min($y, 63.5)))))
            $hit = $script:hitV
            $what = 'none'
            if ($hit) {
                $v = $hit
                while ($v -and -not ($v -is [WpfResources.RelativePositionContainer]) -and -not ($v -is [WpfResources.PointListReferenceCurves]) -and -not ($v -is [WpfResources.PointListEditor])) {
                    $v = [Windows.Media.VisualTreeHelper]::GetParent($v)
                }
                $what = if ($v -is [WpfResources.RelativePositionContainer]) { "point($($v.DataContext.X),$($v.DataContext.Y))" } elseif ($v) { $v.GetType().Name } else { 'other' }
            }
            if ($what -ne $last) { if ($last) { $runs += "$last $from-$($y - 0.5)" }; $last = $what; $from = $y }
        }
        $runs += "$last $from-64"
        "  x=$x : $($runs -join '; ')"
    }
    $zeroY = $graph.ActualHeight / 2
    "  graph centre $zeroY; value " + ((-4, -3, -2, 2, 3, 4) | ForEach-Object { "at {0:+0;-0}: {1}" -f $_, [WpfResources.PointListEditor]::ConvertCanvasYToValue($zeroY + $_, $graph.ActualHeight, -1, 3) }) -join ", "
}

Test-Case 'points at both ends and the centre' (New-Points @(@(0, -1), @(500, 0), @(1000, 1)))
Test-Case 'with a reference curve through the points' (New-Points @(@(0, -1), @(500, 0), @(1000, 1))) (New-Points @(@(0, -1), @(500, 0), @(1000, 1)))
Test-Case 'two points close together (500 and 530 ms at 0)' (New-Points @(@(500, 0), @(530, 0)))
