# Selection and "Remove selected point" of the point editor off-screen: a left press raised on a point, then the
# command. Windows PowerShell 5.1, -STA. Reuses the set-up of hit-check.ps1 up to the dictionary.
$setup = (Get-Content (Join-Path $PSScriptRoot 'hit-check.ps1') -Raw) -split 'function Test-Case' | Select-Object -First 1
Invoke-Expression $setup

function Find-All($root, [type]$T) {
    $found = @(); $q = New-Object System.Collections.Queue; $q.Enqueue($root)
    while ($q.Count) {
        $v = $q.Dequeue(); if ($v -is $T) { $found += $v }
        for ($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($v); $i++) { $q.Enqueue([Windows.Media.VisualTreeHelper]::GetChild($v, $i)) }
    }
    $found
}

$ed = New-Object WpfResources.PointListEditor
$ed.Resources.MergedDictionaries.Add($dict)
$ed.Style = $dict['PanPointListEditorStyle']
$ed.HasDuration = $true
$ed.Duration = [TimeSpan]::FromMilliseconds(1000)
$points = New-Points @(@(0, -1), @(500, 0), @(1000, 1))
$ed.ItemsSource = $points
$ed.Width = 300; $ed.Height = 64
$host_ = New-Object Windows.Controls.Border; $host_.Child = $ed
$host_.Measure((New-Object Windows.Size 300, 64)); $host_.Arrange((New-Object Windows.Rect 0, 0, 300, 64)); $host_.UpdateLayout()

$cmd = $ed.RemoveSelectedPointCommand
"before: selected=$($ed.SelectedPoint), can remove=$($cmd.CanExecute($null))"

$containers = Find-All $ed ([WpfResources.RelativePositionContainer])
$middle = $containers | Where-Object { $_.DataContext.X -eq 500 }
$ellipse = (Find-All $middle ([Windows.Shapes.Ellipse]))[0]
$down = New-Object Windows.Input.MouseButtonEventArgs ([Windows.Input.Mouse]::PrimaryDevice), 0, ([Windows.Input.MouseButton]::Left)
$down.RoutedEvent = [Windows.UIElement]::MouseDownEvent
try { $ellipse.RaiseEvent($down) } catch { "press: $($_.Exception.InnerException.Message)" }
$up = New-Object Windows.Input.MouseButtonEventArgs ([Windows.Input.Mouse]::PrimaryDevice), 0, ([Windows.Input.MouseButton]::Left)
$up.RoutedEvent = [Windows.UIElement]::MouseUpEvent
try { $ellipse.RaiseEvent($up) } catch { "release: $($_.Exception.InnerException.Message)" }
$host_.UpdateLayout()

$ring = (Find-All $middle ([Windows.Shapes.Ellipse]) | Where-Object { $_.Name -eq 'Ring' })
"after the press: selected=$($ed.SelectedPoint), container selected: $(($containers | ForEach-Object { "$($_.DataContext.X)=$($_.IsSelected)" }) -join ' '), ring fill=$($ring.Fill), can remove=$($cmd.CanExecute($null))"
"point after press and release (no real mouse position): $($middle.DataContext)"
"shapes of the selected point: " + ((Find-All $middle ([Windows.Shapes.Shape])) | ForEach-Object { "$($_.GetType().Name) name=$($_.Name) fill=$($_.Fill)" }) -join "; "
"shapes of another point: " + ((Find-All ($containers | Where-Object { -not $_.IsSelected })[0] ([Windows.Shapes.Shape])) | ForEach-Object { "$($_.GetType().Name) name=$($_.Name) fill=$($_.Fill)" }) -join "; "

$cmd.Execute($null)
"after remove: points=$(($points | ForEach-Object { $_.ToString() }) -join '; '), selected=$($ed.SelectedPoint), can remove=$($cmd.CanExecute($null))"

$ed.SetValue([WpfResources.PointListEditor]::ItemsSourceProperty, (New-Points @(@(0, 0.5))))
"after another list: selected=$($ed.SelectedPoint)"
