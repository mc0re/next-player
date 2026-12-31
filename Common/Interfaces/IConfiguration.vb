Imports System.ComponentModel


''' <summary>
''' Configuration interface.
''' </summary>
Public Interface IConfiguration
	Inherits IVolumeConfiguration, IEffectDurationConfiguration

	ReadOnly Property Skin As ISkinConfiguration

	Property CurrentActionCollection As IPlaylist

	Property CurrentSkinPath As String

	Property CurrentEnvironment As INotifyPropertyChanged


	''' <summary>
	''' Adjust the environments to a playlist being loaded and make <paramref name="environmentName"/> the current one.
	''' </summary>
	''' <remarks>The playlist being loaded is not yet <see cref="CurrentActionCollection"/>: it applies the name itself.</remarks>
	Sub SetEnvironments(environmentList As IEnumerable(Of IPlaylistConfigurationItem), environmentName As String)


	''' <summary>
	''' The name of the current environment.
	''' </summary>
	Property EnvironmentName As String

End Interface
