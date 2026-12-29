Imports System.ComponentModel
Imports System.Reflection
Imports System.Threading
Imports System.Windows
Imports Common
Imports NAudio.Wave
Imports NAudio.Wave.Asio


<Description("ASIO")>
<Serializable>
Public Class AsioAudioInterface
    Inherits AudioOutputInterfaceBase

#Region " Commands "

    <NonSerialized>
    Private ReadOnly mOpenAsioControlCommand As DelegateCommand = New DelegateCommand(
        AddressOf OpenAsioControlCommandExecuted, AddressOf OpenAsioControlCommandCanExecute)


    Public ReadOnly Property OpenAsioControlCommand As DelegateCommand
        Get
            Return mOpenAsioControlCommand
        End Get
    End Property


    ''' <remarks>Not while a device host holds the driver: the control panel may change its rate or buffers.</remarks>
    Private Function OpenAsioControlCommandCanExecute(obj As Object) As Boolean
        Return Not String.IsNullOrEmpty(DriverName) AndAlso Not IsDeviceInUse
    End Function


    ''' <remarks>The driver is released when the control panel returns: ASIO drivers allow one user at a time.</remarks>
    Private Sub OpenAsioControlCommandExecuted(param As Object)
        Try
            Using asioDrv As New AsioOut(DriverName)
                asioDrv.ShowControlPanel()
            End Using

        Catch ex As Exception
            InterfaceMapper.GetImplementation(Of IMessageLog).LogAudioError(
                "Cannot open control panel for '{0}': {1}", DriverName, ex.Message)
        End Try
    End Sub


    <NonSerialized>
    Private ReadOnly mSelectDeviceCommand As New DelegateCommand(AddressOf SelectDeviceCommandExecuted)


    ''' <summary>
    ''' Take the driver the user chose (parameter: its name).
    ''' </summary>
    ''' <remarks>
    ''' The driver box binds one way and calls this: a driver that leaves the list clears the box, not the saved name.
    ''' </remarks>
    Public ReadOnly Property SelectDeviceCommand As DelegateCommand
        Get
            Return mSelectDeviceCommand
        End Get
    End Property


    ''' <remarks>The output's channels follow the driver's.</remarks>
    Private Sub SelectDeviceCommandExecuted(param As Object)
        Dim drvName = TryCast(param, String)
        If String.IsNullOrEmpty(drvName) Then Return

        DriverName = drvName

        Dim info = DeviceList.FirstOrDefault(Function(d) d.DriverName = drvName)

        If info IsNot Nothing AndAlso info.Channels > 0 Then
            Channels = info.Channels
        End If
    End Sub

#End Region


#Region " DriverName notifying property "

    Private mDriverName As String = String.Empty


    ''' <summary>
    ''' Driver name, from AsioOut.GetDrivers()
    ''' </summary>
    Public Property DriverName As String
        Get
            Return mDriverName
        End Get
        Set(value As String)
            SetField(mDriverName, value, Function() DriverName)
        End Set
    End Property

#End Region


#Region " DeviceList read-only property "

    ''' <summary>
    ''' List of ASIO devices; updated on the UI thread.
    ''' </summary>
    Private Shared ReadOnly sDeviceList As New BindingList(Of AsioInterfaceInfo)()


    ''' <summary>
    ''' 1 while an update of <see cref="sDeviceList"/> is queued and has not started.
    ''' </summary>
    Private Shared sIsUpdateQueued As Integer


    ' ReSharper disable once MemberCanBeMadeStatic.Global
    ''' <summary>
    ''' List of devices
    ''' </summary>
    Public ReadOnly Property DeviceList As IEnumerable(Of AsioInterfaceInfo)
        Get
            Return sDeviceList
        End Get
    End Property

#End Region


#Region " Properties "

    ''' <summary>
    ''' ASIO plays past the Windows audio engine: a driver serves one program at a time.
    ''' </summary>
    Public Overrides ReadOnly Property IsShared As Boolean
        Get
            Return False
        End Get
    End Property


    ''' <summary>
    ''' A driver allows one opening: every sound on it goes through one device host.
    ''' </summary>
    Public Overrides ReadOnly Property IsHostable As Boolean
        Get
            Return True
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Create as a default audio interface.
    ''' </summary>
    Public Sub New()
        WeakEventManager(Of AudioChangedListener, EventArgs).
            AddHandler(AudioChangedListener.Instance, "DevicesUpdated", AddressOf DevicesUpdatedHandler)
        UpdateDeviceInfo()
        Application.Current?.Dispatcher.BeginInvoke(New Action(AddressOf UpdateFirstDeviceUnsafe))
    End Sub

#End Region


#Region " IAudioOutputInterface implementation "

    Public Overrides Function CreatePlayer() As IWavePlayer
        Try
            If String.IsNullOrEmpty(DriverName) Then Return Nothing

            Return New AsioOut(DriverName)

        Catch ex As Exception
            InterfaceMapper.GetImplementation(Of IMessageLog).LogAudioError(
                "Cannot open ASIO driver '{0}'", DriverName)
            Return Nothing
        End Try
    End Function


    Public Overrides Function GetDeviceKey() As Object
        Return $"ASIO {DriverName}"
    End Function


    ''' <summary>
    ''' The driver's current rate (as set in its control panel) and all its output channels.
    ''' </summary>
    Public Overrides Function GetHostFormat(player As IWavePlayer) As WaveFormat
        Dim asio = CType(player, AsioOut)

        Return WaveFormat.CreateIeeeFloatWaveFormat(GetDriverSampleRate(asio), asio.DriverOutputChannelCount)
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' The control panel button follows the device host.
    ''' </summary>
    ''' <remarks>Any thread: the command is re-queried on the UI thread.</remarks>
    Protected Overrides Sub OnDeviceInUseChanged()
        Dim dispatcher = Application.Current?.Dispatcher

        If dispatcher Is Nothing Then
            mOpenAsioControlCommand.RaiseCanExecuteChanged()
        Else
            dispatcher.BeginInvoke(New Action(AddressOf mOpenAsioControlCommand.RaiseCanExecuteChanged))
        End If
    End Sub


    ''' <summary>
    ''' The sample rate the driver runs at now.
    ''' </summary>
    ''' <remarks>
    ''' <see cref="AsioOut"/> does not tell it (NAudio 2.4): the driver object behind it is read by reflection. Without it,
    ''' the first of 48, 44.1 and 96 kHz the driver accepts; <see cref="AsioOut.Init"/> sets the driver to the rate.
    ''' </remarks>
    Private Shared Function GetDriverSampleRate(asio As AsioOut) As Integer
        Dim field = GetType(AsioOut).GetField("driver", BindingFlags.Instance Or BindingFlags.NonPublic)
        Dim driver = TryCast(field?.GetValue(asio), AsioDriverExt)
        Dim rate = If(driver Is Nothing, 0, CInt(Math.Round(driver.Driver.GetSampleRate())))
        If rate > 0 Then Return rate

        For Each candidate In {48000, 44100, 96000}
            If asio.IsSampleRateSupported(candidate) Then Return candidate
        Next

        Return 44100
    End Function


    ''' <summary>
    ''' React on audio device updates.
    ''' </summary>
    ''' <remarks>Runs on a thread pool thread.</remarks>
    Private Sub DevicesUpdatedHandler(sender As Object, args As EventArgs)
        UpdateDeviceInfo()
        Application.Current?.Dispatcher.BeginInvoke(New Action(AddressOf UpdateFirstDeviceUnsafe))
    End Sub


    ''' <summary>
    ''' Queue one reading of the ASIO drivers on the UI thread, whichever interface asks.
    ''' </summary>
    ''' <remarks>Any thread; without a WPF application (tests, tools) the list stays as it is.</remarks>
    Private Shared Sub UpdateDeviceInfo()
        Dim dispatcher = Application.Current?.Dispatcher
        If dispatcher Is Nothing OrElse Interlocked.Exchange(sIsUpdateQueued, 1) = 1 Then Return

        dispatcher.BeginInvoke(
            Sub()
                Interlocked.Exchange(sIsUpdateQueued, 0)
                Dim devList = If(AsioOut.isSupported, AsioOut.GetDriverNames(), New String() {})
                UpdateDeviceInfoUnsafe(devList)
            End Sub)
    End Sub


    ''' <summary>
    ''' Creation and updating of the list shall happen on the same thread.
    ''' </summary>
    ''' <remarks>
    ''' Only a driver not yet in the list is opened (to read its channels): opening takes the driver,
    ''' and every device change of any endpoint calls this.
    ''' </remarks>
    Private Shared Sub UpdateDeviceInfoUnsafe(devList As IEnumerable(Of String))
        ' No devices - just empty the list
        If devList.Count = 0 Then
            sDeviceList.Clear()
            Return
        End If

        ' Add new devices
        For Each drvName In devList
            If sDeviceList.Any(Function(d) d.DriverName = drvName) Then Continue For

            Try
                Using asioDriver As New AsioOut(drvName)
                    sDeviceList.Add(New AsioInterfaceInfo With {
                        .DriverName = drvName,
                        .Channels = asioDriver.DriverOutputChannelCount
                    })
                End Using

            Catch ex As Exception
                InterfaceMapper.GetImplementation(Of IMessageLog)().LogAudioError(
                    "Error opening ASIO driver '{0}': {1}", drvName, ex.Message)
            End Try
        Next

        ' Delete superfluous devices
        Dim toDel = sDeviceList.Where(Function(d) Not devList.Any(Function(s) s = d.DriverName)).ToList()
        For Each delDev In toDel
            sDeviceList.Remove(delDev)
        Next
    End Sub


    ''' <summary>
    ''' If the current device is not set, set to the first available.
    ''' </summary>
    Private Sub UpdateFirstDeviceUnsafe()
        If String.IsNullOrEmpty(DriverName) AndAlso DeviceList.Count > 0 Then
            Dim first = DeviceList.First()
            DriverName = first.DriverName
            Channels = first.Channels
        End If
    End Sub

#End Region

End Class
