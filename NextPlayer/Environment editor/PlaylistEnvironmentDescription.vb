Imports Common


''' <summary>
''' Represents an existance of a given configuration for the given machine
''' in the playlist.
''' </summary>
Public Class PlaylistEnvironmentDescription
	Inherits PropertyChangedHelper

#Region " Properties "

	Public Property EnvName As String

	Public Property MachineName As String

	Public Property MachineId As String

#End Region


#Region " Exists notifying property "

	Private mExists As Boolean


	Public Property Exists As Boolean
		Get
			Return mExists
		End Get
		Set(value As Boolean)
			If mExists = value Then Return

			If value Then
				ConfigurationManager.CreatePlaylist(EnvName, MachineId, MachineName)
			Else
				ConfigurationManager.DeletePlaylist(EnvName, MachineId, MachineName)
			End If

			SetField(mExists, value, Function() Exists)
		End Set
	End Property

#End Region


#Region " Init and clean-up "

	Public Sub New(eName As String, machine As String, machId As String, ex As Boolean)
		EnvName = eName
		MachineName = machine
		MachineId = machId
		mExists = ex
	End Sub

#End Region

End Class
