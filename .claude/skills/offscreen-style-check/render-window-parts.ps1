# Renders parts of the main window from PlayerWindow.xaml (cut out by name, event attributes removed, ConfigBinding of
# the clipped outputs replaced by a plain binding to a fake) with the player's compiled dictionaries, in every skin:
# the tool bar, the add bar, the add flyout (its rows; one row with the keyboard cursor), the recent playlists flyout,
# and the clock row with no, one, three and five clipped outputs at two pane widths. Prints texts, tool tips and
# positions (the clock must not move).
# The example of cutting parts out of a window's XAML: copy it and change the parts and the fake for another window.
# powershell.exe -NoProfile -STA -File render-window-parts.ps1 -Bin <copy of bin\Debug> -Out <dir> [-Xaml <PlayerWindow.xaml>] [-Skins dark,bw]
param([Parameter(Mandatory)][string]$Bin, [Parameter(Mandatory)][string]$Out,
      [string]$Xaml, [string]$Skins = 'dark,light,rainbow,bw')

trap { Write-Host $_.ScriptStackTrace; break }
$PreLoad = { }
. (Join-Path $PSScriptRoot 'app-load.ps1')
# Windows PowerShell leaves $PSScriptRoot empty in a param default: the default is set here
if (-not $Xaml) { $Xaml = Join-Path $Repo 'NextPlayer\Windows\PlayerWindow.xaml' }
New-Item -ItemType Directory -Force $Out | Out-Null
$skinDir = Join-Path $Repo 'NextPlayer\Resources\Skins'
$report = New-Object System.Collections.Generic.List[string]

Add-Type -ReferencedAssemblies "$Bin\AudioChannelLibrary.dll", "$Bin\Common.dll", 'System.dll' -TypeDefinition @'
using System.Collections.Generic;
using System.Collections.ObjectModel;
public class FakePlacement { public object DefaultPlace { get; set; } }
public class FakeRecent { public ObservableCollection<object> Items { get; set; } }
public class FakeMainWindow : System.ComponentModel.INotifyPropertyChanged {
    public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
    public FakeMainWindow() {
        AddPlacement = new FakePlacement();
        RecentPlaylists = new FakeRecent { Items = new ObservableCollection<object>() };
        ActiveTime = new System.TimeSpan(0, 12, 34);
        ClippedOutputs = new ReadOnlyCollection<AudioChannelLibrary.ClippedOutput>(new AudioChannelLibrary.ClippedOutput[0]);
        PlaybackLockNote = "";
    }
    public FakePlacement AddPlacement { get; set; }
    public FakeRecent RecentPlaylists { get; set; }
    public System.TimeSpan ActiveTime { get; set; }
    public string PlaybackLockNote { get; set; }
    public bool IsShowRunning { get; set; }
    public bool IsRecentPlaylistsOpen { get; set; }
    private ReadOnlyCollection<AudioChannelLibrary.ClippedOutput> mClipped;
    public ReadOnlyCollection<AudioChannelLibrary.ClippedOutput> ClippedOutputs {
        get { return mClipped; }
        set { mClipped = value; if (PropertyChanged != null) PropertyChanged(this, new System.ComponentModel.PropertyChangedEventArgs("ClippedOutputs")); }
    }
}
'@

# Physical channels need an output interface type
[Common.InterfaceMapper].GetMethod('SetType').MakeGenericMethod([AudioChannelLibrary.IAudioOutputInterface], [AudioChannelLibrary.WaveOutAudioInterface]).Invoke($null, $null) | Out-Null

function New-Clipped([int]$Channel, [string]$Description, [string[]]$Names) {
    $ph = New-Object AudioChannelLibrary.AudioPhysicalChannel
    $ph.Channel = $Channel
    $ph.Description = $Description
    New-Object AudioChannelLibrary.ClippedOutput $ph, ([string[]]$Names)
}

# --- cut the parts out of the window XAML ---
$text = [IO.File]::ReadAllText($Xaml)
$text = $text -replace '\s(MouseDoubleClick|Click|res:AddFlyoutButton\.FlyoutStateChanged)="[^"]*"', ''
$text = $text -replace '\{res:ConfigBinding OutputHosts\.ClippedOutputs', '{Binding ClippedOutputs'
$doc = New-Object Xml.XmlDocument
$doc.PreserveWhitespace = $true
$doc.LoadXml($text)
$ns = New-Object Xml.XmlNamespaceManager $doc.NameTable
$ns.AddNamespace('p', 'http://schemas.microsoft.com/winfx/2006/xaml/presentation')
$ns.AddNamespace('x', 'http://schemas.microsoft.com/winfx/2006/xaml')
$resources = ($doc.SelectSingleNode('/p:Window/p:Window.Resources', $ns).ChildNodes | Where-Object { $_.NodeType -eq 'Element' } | ForEach-Object { $_.OuterXml }) -join "`n"
$toolBar = $doc.SelectSingleNode("//*[@x:Name='LoadPlaylistButton']", $ns).ParentNode.OuterXml
$addBar = $doc.SelectSingleNode("//*[@x:Name='AddBar']", $ns).OuterXml
$clockRow = $doc.SelectSingleNode("//*[@Name='ClockText']", $ns).ParentNode.ParentNode.OuterXml

$wrapper = @'
<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      xmlns:res="http://nextplayer.nikitins.dk/Resources" xmlns:local="clr-namespace:NextPlayer;assembly=NextPlayer"
      xmlns:common="http://nextplayer.nikitins.dk/Common">
  <Grid.Resources>RESOURCES</Grid.Resources>
  PART
</Grid>
'@
function New-Part([string]$Part) {
    $x = $wrapper.Replace('RESOURCES', $resources).Replace('PART', $Part)
    $x = $x.Replace('clr-namespace:NextPlayer;assembly="', 'clr-namespace:NextPlayer;assembly=NextPlayer"')
    [Windows.Markup.XamlReader]::Parse($x)
}

function Add-CommandBindings($Element) {
    foreach ($rd in $app.Resources.MergedDictionaries) {
        foreach ($k in @($rd.Keys)) {
            $v = $rd[$k]
            if ($v -is [Windows.Input.RoutedCommand]) {
                $cb = New-Object Windows.Input.CommandBinding $v
                $cb.add_CanExecute({ param($s, $e) $e.CanExecute = $true; $e.Handled = $true })
                $Element.CommandBindings.Add($cb) | Out-Null
            }
        }
    }
}

function New-Back($Child, [int]$Margin = 6) {
    $b = New-Object Windows.Controls.Border
    $b.SetResourceReference([Windows.Controls.Border]::BackgroundProperty, 'BackgroundBrush')
    $b.Padding = "$Margin"
    $b.Child = $Child
    Add-CommandBindings $b
    $b
}

function Settle($Element, [int]$W, [int]$H) {
    $Element.Measure((New-Object Windows.Size $W, $H))
    $Element.Arrange((New-Object Windows.Rect 0, 0, $W, $H))
    $Element.UpdateLayout()
    [Windows.Input.CommandManager]::InvalidateRequerySuggested()
    $Element.Dispatcher.Invoke([Action] {}, 'ApplicationIdle')
    $Element.UpdateLayout()
}

function Shoot($Element, [int]$W, [int]$H, [string]$File) {
    Settle $Element $W $H
    Save-Png (Render $Element $W $H) $File
}

function Find-Named($Root, [string]$Name) {
    $stack = New-Object Collections.Stack
    $stack.Push($Root)
    while ($stack.Count) {
        $v = $stack.Pop()
        if ($v -is [Windows.FrameworkElement] -and $v.Name -eq $Name) { return $v }
        for ($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($v); $i++) { $stack.Push([Windows.Media.VisualTreeHelper]::GetChild($v, $i)) }
    }
    $null
}

function Rect-Of($Element, $Root) {
    $r = $Element.TransformToAncestor($Root).TransformBounds((New-Object Windows.Rect 0, 0, $Element.ActualWidth, $Element.ActualHeight))
    '{0:0.0}..{1:0.0} x {2:0.0}..{3:0.0}' -f $r.Left, $r.Right, $r.Top, $r.Bottom
}

$skinFiles = @{ dark = 'DarkSkin'; light = 'Light'; rainbow = 'Rainbow'; bw = 'Black and white' }
$clipSets = @(
    @{ N = 'none'; L = @() },
    @{ N = 'one'; L = @(, @(2, 'Left', @('Thunder', 'Rain'))) },
    @{ N = 'three'; L = @(@(2, 'Left', @('Thunder')), @(4, 'Sub', @('Thunder', 'Rain', 'Wind', 'Sea')), @(6, 'Balcony left rear surround', @())) },
    @{ N = 'five'; L = @(@(1, 'L', @('A')), @(2, 'R', @('A')), @(3, 'C', @('B')), @(4, 'Sub', @('B')), @(5, '', @('C'))) }
)

foreach ($s in $Skins.Split(',')) {
    Load-Skin "$skinDir\$($skinFiles[$s]).tps"

    # Tool bar at the default pane width
    $fake = New-Object FakeMainWindow
    $fake.AddPlacement.DefaultPlace = [Enum]::Parse($np.GetType('NextPlayer.AddPlaces'), 'After')
    $tb = New-Part $toolBar
    $tb.DataContext = $fake
    Shoot (New-Back $tb) 322 40 "$Out\toolbar-$s.png"
    if ($s -eq 'dark') {
        $lb = Find-Named $tb 'LoadPlaylistButton'
        $report.Add("toolbar: load button $($lb.ActualWidth) x $($lb.ActualHeight); tool tip '$($lb.ToolTip)'")
    }

    # Recent playlists flyout content
    $rp = Find-Named $tb 'LoadPlaylistButton'
    foreach ($p in 'D:\Shows\Hamlet 2026\Hamlet.tpl', 'E:\Backup\Hamlet 2026\Hamlet rehearsal.tpl', 'C:\Users\Operator\Documents\Christmas concert.tpl') {
        $i = $np.CreateInstance('NextPlayer.RecentPlaylist'); $i.Path = $p; $fake.RecentPlaylists.Items.Add($i)
    }
    $fake.RecentPlaylists.Items[0].IsCurrent = $true
    $fake.RecentPlaylists.Items[1].Number = 1
    $fake.RecentPlaylists.Items[2].Number = 2
    $rp.ItemsSource = $fake.RecentPlaylists.Items
    $rp.ApplyTemplate() | Out-Null
    $popup = $rp.Template.FindName('PART_Popup', $rp)
    $chrome = $popup.Child; $popup.Child = $null
    $border = $rp.Template.FindName('PART_FlyoutBorder', $rp)
    $border.Width = 310; $border.ClearValue([Windows.FrameworkElement]::MaxHeightProperty)
    Shoot (New-Back $chrome) 330 300 "$Out\recent-flyout-$s.png"

    # Add bar and its flyout
    $ab = New-Part $addBar
    $ab.DataContext = $fake
    Shoot (New-Back $ab) 322 50 "$Out\addbar-$s.png"
    $btn = Find-Named $ab 'AddItemButton'
    if ($s -eq 'dark') { $report.Add("addbar: add button $($btn.ActualWidth) x $($btn.ActualHeight) at $(Rect-Of $btn $ab); tool tip '$($btn.ToolTip)'") }
    $popup = $btn.Template.FindName('PART_Popup', $btn)
    $chrome = $popup.Child; $popup.Child = $null
    $panel = New-Object Windows.Controls.Grid
    $panel.DataContext = $fake
    $panel.Children.Add($chrome) | Out-Null
    $rows = $btn.GetRows()
    $back = New-Back $panel
    Shoot $back 300 300 "$Out\add-flyout-$s.png"
    $rows[3].CursorColumn = 2
    Shoot $back 300 300 "$Out\add-flyout-cursor-$s.png"
    $rows[3].CursorColumn = -1
    if ($s -eq 'dark') { $report.Add("add flyout rows: " + (($rows | ForEach-Object { $_.Text }) -join ', ')) }

    # Clock row: no, one, three, five clipped outputs at the minimum right pane and a wide one
    foreach ($w in 375, 600) {
        $clockLeft = $null
        foreach ($set in $clipSets) {
            $list = New-Object 'System.Collections.Generic.List[AudioChannelLibrary.ClippedOutput]'
            foreach ($c in $set.L) { $list.Add((New-Clipped $c[0] $c[1] $c[2])) }
            $fake.ClippedOutputs = New-Object 'System.Collections.ObjectModel.ReadOnlyCollection[AudioChannelLibrary.ClippedOutput]' (, $list)
            $cr = New-Part $clockRow
            $cr.DataContext = $fake
            Shoot (New-Back $cr 0) $w 50 "$Out\clock-$w-$($set.N)-$s.png"
            if ($s -eq 'dark') {
                $clock = Find-Named $cr 'ClockText'
                $mark = Find-Named $cr 'ClippedOutputsMark'
                $txt = Find-Named $cr 'ClippedOutputsText'
                $markText = if ($mark -and $mark.Visibility -eq 'Visible') { "mark $(Rect-Of $mark $cr) text '$($txt.Text)' shown width $([Math]::Round($txt.ActualWidth, 1)) of desired $([Math]::Round($txt.DesiredSize.Width, 1)); help '$([Windows.Automation.AutomationProperties]::GetHelpText($txt) -replace "`n", ' | ')'" } else { "mark $($mark.Visibility)" }
                $report.Add("clock $w $($set.N): clock $(Rect-Of $clock $cr); $markText")
            }
        }
    }
    Write-Host "rendered $s"
}

$report | Set-Content "$Out\report.txt"
$report
