Imports System.ComponentModel
Imports Common


''' <summary>
''' The application configuration a loaded playlist asks for: no skin, the environment "Default".
''' </summary>
Friend Class TestConfiguration
    Implements IConfiguration

    Public Property BalancePrecision As Single = 0.01F Implements IVolumeConfiguration.BalancePrecision


    Public Property VolumePrecision As Single = 0.01F Implements IVolumeConfiguration.VolumePrecision


    Public Property VolumeBlendMilliseconds As Integer = 100 Implements IVolumeConfiguration.VolumeBlendMilliseconds


    Public Property EffectStepMilliseconds As Integer = 100 Implements IVolumeConfiguration.EffectStepMilliseconds


    Public Property StopFadeMilliseconds As Integer = 30 Implements IVolumeConfiguration.StopFadeMilliseconds


    Public Property DefaultDuration As TimeSpan = TimeSpan.FromSeconds(1) Implements IEffectDurationConfiguration.DefaultDuration


    Public ReadOnly Property Skin As ISkinConfiguration Implements IConfiguration.Skin


    Public Property CurrentActionCollection As IPlaylist Implements IConfiguration.CurrentActionCollection


    Public Property CurrentSkinPath As String Implements IConfiguration.CurrentSkinPath


    Public Property CurrentEnvironment As INotifyPropertyChanged Implements IConfiguration.CurrentEnvironment


    Public Property EnvironmentName As String = "Default" Implements IConfiguration.EnvironmentName


    Public Property LoadedEnvironmentNames As New List(Of String)


    Public Sub SetEnvironments(environmentList As IEnumerable(Of IPlaylistConfigurationItem), environmentName As String) Implements IConfiguration.SetEnvironments
        LoadedEnvironmentNames = environmentList.Select(Function(e) e.Name).ToList()
        Me.EnvironmentName = environmentName
    End Sub

End Class
