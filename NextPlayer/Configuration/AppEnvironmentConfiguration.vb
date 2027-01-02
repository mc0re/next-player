Imports System.ComponentModel
Imports Common


''' <summary>
''' A set of application-wide settings, which change in different environments.
''' </summary>
Public Class AppEnvironmentConfiguration
	Inherits PropertyChangedHelper

#Region " Name notifying property "

	Private mName As String = "Default"


	<Category("Common Properties"), Description("Environment name")>
	Public Property Name As String
		Get
			Return mName
		End Get
		Set(value As String)
			SetField(mName, value, Function() Name)
		End Set
	End Property

#End Region


#Region " IsEditEnabled notifying property "

	Private mIsEditEnabled As Boolean = True


	<Category("Common Properties"), Description("Whether the playlist is currently editable")>
	Public Property IsEditEnabled As Boolean
		Get
			Return mIsEditEnabled
		End Get
		Set(value As Boolean)
			SetField(mIsEditEnabled, value, Function() IsEditEnabled)
		End Set
	End Property

#End Region


#Region " IsPositionChangeEnabled notifying property "

	Private mIsPositionChangeEnabled As Boolean


	<Category("Common Properties"), Description("Whether clicking on the progress indicator changes the playback position")>
	Public Property IsPositionChangeEnabled As Boolean
		Get
			Return mIsPositionChangeEnabled
		End Get
		Set(value As Boolean)
			SetField(mIsPositionChangeEnabled, value, Function() IsPositionChangeEnabled)
		End Set
	End Property

#End Region


#Region " IsVoiceControlEnabled notifying property "

	Private mIsVoiceControlEnabled As Boolean


	<Category("Common Properties"), Description("Whether voice control is enabled")>
	Public Property IsVoiceControlEnabled As Boolean
		Get
			Return mIsVoiceControlEnabled
		End Get
		Set(value As Boolean)
			SetField(mIsVoiceControlEnabled, value, Function() IsVoiceControlEnabled)
		End Set
	End Property

#End Region


#Region " PlayerWindowPosition notifying property "

	Private WithEvents mPlayerWindowPosition As New WindowPosition()


	<Category("Common Properties"), Description("Player window position")>
	Public Property PlayerWindowPosition As WindowPosition
		Get
			Return mPlayerWindowPosition
		End Get
		Set(value As WindowPosition)
			SetField(mPlayerWindowPosition, value, Function() PlayerWindowPosition)
		End Set
	End Property


	Private Sub PlayerWindowPositionPropertyChanged(sender As Object, args As PropertyChangedEventArgs) Handles mPlayerWindowPosition.PropertyChanged
		RaisePropertyChanged(Me, args.PropertyName, sender)
	End Sub

#End Region


#Region " MainWindowSplit notifying property "

	Private mMainWindowSplit As GridLength


	<Category("Common Properties"), Description("Player window main splitter")>
	Public Property MainWindowSplit As GridLength
		Get
			Return mMainWindowSplit
		End Get
		Set(value As GridLength)
			SetField(mMainWindowSplit, value, Function() MainWindowSplit)
		End Set
	End Property

#End Region


#Region " StatusWindowSplit notifying property "

	Private mStatusWindowSplit As GridLength


	<Category("Common Properties"), Description("Player window status panel splitter")>
	Public Property StatusWindowSplit As GridLength
		Get
			Return mStatusWindowSplit
		End Get
		Set(value As GridLength)
			SetField(mStatusWindowSplit, value, Function() StatusWindowSplit)
		End Set
	End Property

#End Region


#Region " ICloneable implementation "

	''' <summary>
	''' A copy with a window position of its own.
	''' </summary>
	Public Overrides Function Clone() As Object
		Dim copy = CType(MyBase.Clone(), AppEnvironmentConfiguration)
		copy.PlayerWindowPosition = CType(PlayerWindowPosition.Clone(), WindowPosition)

		Return copy
	End Function

#End Region


#Region " API "

	''' <summary>
	''' Add to the list the environments of the given names it does not have, as copies of <paramref name="template"/>;
	''' the existing ones keep their settings, none is removed.
	''' </summary>
	Public Shared Sub AddMissing(list As IList(Of AppEnvironmentConfiguration), names As IEnumerable(Of String),
								 template As AppEnvironmentConfiguration)
		For Each envName In names.Distinct()
			If list.Any(Function(e) e.Name = envName) Then Continue For

			Dim envSett = CType(template.Clone(), AppEnvironmentConfiguration)
			envSett.Name = envName
			list.Add(envSett)
		Next
	End Sub


	''' <summary>
	''' The environments to offer for a playlist: the local settings of its environment names, in its order, and the
	''' current one.
	''' </summary>
	''' <param name="names">The playlist's environment names, of any computer</param>
	''' <remarks>A name without local settings is left out; the current one is taken for its name, or added last.</remarks>
	Public Shared Function SelectOffered(list As IEnumerable(Of AppEnvironmentConfiguration), names As IEnumerable(Of String),
										 current As AppEnvironmentConfiguration) As List(Of AppEnvironmentConfiguration)
		Dim offered = names.Distinct().
			Select(Function(n) If(current IsNot Nothing AndAlso current.Name = n, current, list.FirstOrDefault(Function(e) e.Name = n))).
			Where(Function(e) e IsNot Nothing).
			ToList()

		If current IsNot Nothing AndAlso Not offered.Contains(current) Then
			offered.Add(current)
		End If

		Return offered
	End Function

#End Region


#Region " ToString "

	''' <summary>
	''' For debugging.
	''' </summary>
	Public Overrides Function ToString() As String
		Return Name
	End Function

#End Region

End Class
