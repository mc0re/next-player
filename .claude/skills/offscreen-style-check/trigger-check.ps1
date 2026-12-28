# Example of a trigger check: IsIndicatorMoveable of PlayPositionWaveformStyle (the playlist row's waveform) for idle,
# playing and paused data contexts. Copy it, then change the style, the fake data context and the cases.
# Run with: powershell.exe -STA -NoProfile -File trigger-check.ps1 [-Repo C:\Dev\next-player]
param([string]$Repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Xaml
$bin = Join-Path $Repo 'NextPlayer\bin\Debug'
foreach ($d in 'Common.dll', 'PlayerActions.dll', 'WpfResources.dll') { [Reflection.Assembly]::LoadFrom((Join-Path $bin $d)) | Out-Null }

Add-Type -TypeDefinition @'
using System.ComponentModel;
public class FakeAction : INotifyPropertyChanged {
    bool mPlaying, mPaused;
    public event PropertyChangedEventHandler PropertyChanged;
    public bool IsPlaying { get { return mPlaying; } set { mPlaying = value; Raise("IsPlaying"); } }
    public bool IsPaused { get { return mPaused; } set { mPaused = value; Raise("IsPaused"); } }
    public string AbsFileToPlay { get { return null; } }
    void Raise(string n) { var h = PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs(n)); }
}
'@

$skins = Join-Path $Repo 'NextPlayer\Skins'
$baseXaml = Get-Content "$skins\PositionedRangeBase.xaml" -Raw
$posXaml = (Get-Content "$skins\PlayPositionControl.xaml" -Raw) -replace '\s*xmlns:local="[^"]*"', '' -replace '<local:WaveformConverter x:Key="WaveformConverter"/>', '<common:StringFormatConverter x:Key="WaveformConverter"/>'

# BasedOn="{StaticResource PositionedRangeBaseStyle}" resolves at parse time: put the base into the application
$app = New-Object System.Windows.Application
$app.Resources.MergedDictionaries.Add([System.Windows.Markup.XamlReader]::Parse($baseXaml))
$dict = New-Object System.Windows.ResourceDictionary
$dict.MergedDictionaries.Add([System.Windows.Markup.XamlReader]::Parse($posXaml))
$style = $dict['PlayPositionWaveformStyle']

$type = [AppDomain]::CurrentDomain.GetAssemblies() | ForEach-Object { $_.GetType('WpfResources.PlayPositionControl') } | Where-Object { $_ } | Select-Object -First 1
if (-not $type) { $type = ([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq 'WpfResources' }).GetTypes() | Where-Object { $_.Name -eq 'PlayPositionControl' } }
$ctl = [Activator]::CreateInstance($type)
$ctl.Resources.MergedDictionaries.Add($dict)
$ctl.Style = $style
$act = New-Object FakeAction
$ctl.DataContext = $act

function Show([string]$Case) {
    $ctl.Dispatcher.Invoke([Action] {}, [System.Windows.Threading.DispatcherPriority]::DataBind)
    "{0,-22} IsPlaying={1,-5} IsPaused={2,-5} -> IsIndicatorMoveable={3}" -f $Case, $act.IsPlaying, $act.IsPaused, $ctl.IsIndicatorMoveable
}

Show 'idle'
$act.IsPlaying = $true; Show 'playing'
$act.IsPlaying = $false; $act.IsPaused = $true; Show 'paused'
$act.IsPaused = $false; Show 'stopped (pause ended)'
$act.IsPlaying = $true; Show 'resumed'
