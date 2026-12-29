Imports Common
Imports AudioChannelLibrary
Imports TextChannelLibrary
Imports LicenseLibrary


''' <summary>
''' A set of playlist settings, which change in different environments.
''' </summary>
<Serializable>
Public Class PlaylistEnvironmentConfiguration
	Inherits PropertyChangedHelper
	Implements IPlaylistConfigurationItem

#Region " Fields "

	Private mIsLoaded As Boolean

#End Region


#Region " Name notifying property "

	Private mName As String


	''' <inheritdoc/>
	Public Property Name As String Implements IPlaylistConfigurationItem.Name
		Get
			Return mName
		End Get
		Set(value As String)
			SetField(mName, value, Function() Name)
		End Set
	End Property

#End Region


#Region " MachineId property "

	Public Property MachineId As String

#End Region


#Region " MachineName property "

	Public Property MachineName As String

#End Region


#Region " AudioOutput notifying property "

	Private WithEvents mAudioOutput As AudioEnvironmentStorage


	Public Property AudioOutput As AudioEnvironmentStorage
		Get
			Return mAudioOutput
		End Get
		Set(value As AudioEnvironmentStorage)
			SetField(mAudioOutput, value, Function() AudioOutput)
		End Set
	End Property


	''' <summary>
	''' A deleted output or link stays deleted: no defaults come back.
	''' </summary>
	Private Sub AudioOutputPropertyChangedHandler() Handles mAudioOutput.PropertyChanged
		RaisePropertyChanged(NameOf(AudioOutput))
		If Not mIsLoaded Then Return

		AudioOutput.PrepareLinks()
		AudioOutput.SetRoom(mRoom)
	End Sub

#End Region


#Region " TextOutput notifying property "

	Private WithEvents mTextOutput As TextEnvironmentStorage


	Public Property TextOutput As TextEnvironmentStorage
		Get
			Return mTextOutput
		End Get
		Set(value As TextEnvironmentStorage)
			SetField(mTextOutput, value, Function() TextOutput)
		End Set
	End Property


	''' <summary>
	''' A deleted output or link stays deleted: no defaults come back.
	''' </summary>
	Private Sub TextOutputPropertyChangedHandler() Handles mTextOutput.PropertyChanged
		RaisePropertyChanged(NameOf(TextOutput))
	End Sub

#End Region


#Region " Room notifying property "

	Private WithEvents mRoom As Room3D


	Public Property Room As Room3D
		Get
			Return mRoom
		End Get
		Set(value As Room3D)
			SetField(mRoom, value, Function() Room)
		End Set
	End Property


	Private Sub RoomPropertyChangedHandler() Handles mRoom.PropertyChanged
		RaisePropertyChanged(NameOf(Room))
		If Not mIsLoaded Then Return

		AudioOutput?.SetRoom(mRoom)
	End Sub

#End Region


#Region " Init and clean-up "

	Public Sub New()
		Name = "Default"
		MachineId = MachineFingerPrint.MachineInstance.FingerPrint
		MachineName = Environment.MachineName
		AudioOutput = New AudioEnvironmentStorage()
		TextOutput = New TextEnvironmentStorage()
		Room = New Room3D()
	End Sub

#End Region


#Region " Ensure the correct setup "

	''' <summary>
	''' Prepare the environment for use; the default outputs and links only the first time, when it has none.
	''' </summary>
	''' <remarks>Called each time the environment becomes the current one.</remarks>
	Public Sub AfterLoad()
		If Not mIsLoaded Then
			AudioOutput.AfterLoad()
			TextOutput.AfterLoad()
		End If

		AudioOutput.SetRoom(Room)
		InterfaceMapper.GetImplementation(Of ISpeechSynthesizer)().Setup()

		mIsLoaded = True
	End Sub

#End Region


#Region " API "

	''' <summary>
	''' Whether the environment is for the given computer: by its fingerprint, by name when one has none.
	''' </summary>
	Public Function IsOnMachine(otherId As String, otherName As String) As Boolean
		If String.IsNullOrEmpty(MachineId) OrElse String.IsNullOrEmpty(otherId) Then Return MachineName = otherName

		Return MachineFingerPrint.Create(MachineId).IsMatching(otherId)
	End Function

#End Region


#Region " Clone "

	Public Shadows Function Clone() As PlaylistEnvironmentConfiguration
		' Create a shallow copy
		Dim cl = MyBase.Clone(Of PlaylistEnvironmentConfiguration)

		' Take a deep copy of complex objects
		cl.AudioOutput = AudioOutput.Clone(Of AudioEnvironmentStorage)()
		cl.TextOutput = TextOutput.Clone(Of TextEnvironmentStorage)()
		cl.Room = Room.Clone(Of Room3D)()

		Return cl
	End Function

#End Region


#Region " ToString "

	''' <summary>
	''' For debugging.
	''' </summary>
	Public Overrides Function ToString() As String
		Return String.Format("{0} on {1}", Name, MachineName)
	End Function

#End Region

End Class
