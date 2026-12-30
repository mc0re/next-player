Imports System.ComponentModel
Imports System.Windows.Threading
Imports AudioChannelLibrary
Imports WpfResources


Public Class AudioChannelEditorWindow

#Region " Constants "

	''' <summary>
	''' Reads of the output level per second: the endpoint meter's period is about 10 ms and it keeps no peak between reads.
	''' </summary>
	Private Const LevelReadsPerSecond As Integer = 30

#End Region


#Region " Fields "

	Private WithEvents mLevelTimer As New DispatcherTimer()


	Private ReadOnly mLevelClock As New Stopwatch()


	Private mLastLevelTime As TimeSpan

#End Region


#Region " Channel dependency property "

	Public Shared ReadOnly ChannelProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(Channel), GetType(AudioPhysicalChannel), GetType(AudioChannelEditorWindow),
		New PropertyMetadata(Nothing, AddressOf OnChannelChanged))


	<Description("The channel to edit")>
	Public Property Channel As AudioPhysicalChannel
		Get
			Return CType(GetValue(ChannelProperty), AudioPhysicalChannel)
		End Get
		Set(value As AudioPhysicalChannel)
			SetValue(ChannelProperty, value)
		End Set
	End Property


	Private Shared Sub OnChannelChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
		CType(d, AudioChannelEditorWindow).OpenLevelReader()
	End Sub

#End Region


#Region " LevelReader read-only dependency property "

	Private Shared ReadOnly LevelReaderPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
		NameOf(LevelReader), GetType(OutputLevelReader), GetType(AudioChannelEditorWindow),
		New PropertyMetadata(Nothing))


	Public Shared ReadOnly LevelReaderProperty As DependencyProperty = LevelReaderPropertyKey.DependencyProperty


	<Description("The output levels of the channel: what the player sends and what the device reports")>
	Public ReadOnly Property LevelReader As OutputLevelReader
		Get
			Return CType(GetValue(LevelReaderProperty), OutputLevelReader)
		End Get
	End Property

#End Region


#Region " OutputLevelStatus read-only dependency property "

	Private Shared ReadOnly OutputLevelStatusPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
		NameOf(OutputLevelStatus), GetType(String), GetType(AudioChannelEditorWindow),
		New PropertyMetadata(String.Empty))


	Public Shared ReadOnly OutputLevelStatusProperty As DependencyProperty = OutputLevelStatusPropertyKey.DependencyProperty


	<Description("Both figures of the output level as text, for scripts and screen readers")>
	Public ReadOnly Property OutputLevelStatus As String
		Get
			Return CStr(GetValue(OutputLevelStatusProperty))
		End Get
	End Property

#End Region


#Region " Properties "

	''' <summary>
	''' The player's output level as the bar shows it.
	''' </summary>
	Public ReadOnly Property OutputLevel As New LevelBarBallistics()


	''' <summary>
	''' The device's output level as the thin bar and the legend show it.
	''' </summary>
	Public ReadOnly Property DeviceOutputLevel As New LevelBarBallistics()

#End Region


#Region " Init and clean-up "

	''' <summary>
	''' Read the output level while the window is open.
	''' </summary>
	Private Sub LoadedHandler() Handles Me.Loaded
		mLevelTimer.Interval = TimeSpan.FromSeconds(1 / LevelReadsPerSecond)
		mLevelClock.Restart()
		mLastLevelTime = TimeSpan.Zero
		mLevelTimer.Start()
	End Sub


	Private Sub ClosedHandler() Handles Me.Closed
		mLevelTimer.Stop()
		mLevelClock.Stop()
		LevelReader?.Dispose()
		SetValue(LevelReaderPropertyKey, Nothing)
	End Sub

#End Region


#Region " Event listeners "

	Private Sub LevelTimerTickHandler(sender As Object, args As EventArgs) Handles mLevelTimer.Tick
		Dim reader = LevelReader
		If reader Is Nothing Then Return

		reader.Update()

		Dim now = mLevelClock.Elapsed
		Dim elapsed = (now - mLastLevelTime).TotalSeconds
		mLastLevelTime = now

		OutputLevel.Update(reader.PlayerPeak, elapsed)
		DeviceOutputLevel.Update(reader.DevicePeak, elapsed)
		SetValue(OutputLevelStatusPropertyKey,
			LevelBarBallistics.FormatStatus(OutputLevel.ReadOut, DeviceOutputLevel.ReadOut, reader.HasDeviceLevel,
				reader.IsClipped))
	End Sub

#End Region


#Region " Utility "

	''' <remarks>UI thread.</remarks>
	Private Sub OpenLevelReader()
		LevelReader?.Dispose()
		SetValue(LevelReaderPropertyKey, If(Channel Is Nothing, Nothing, New OutputLevelReader(Channel)))
	End Sub

#End Region

End Class
