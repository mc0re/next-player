Imports System.ComponentModel
Imports System.Threading
Imports System.Windows
Imports Common
Imports NAudio.Wave


<Description("Wave Out")>
<Serializable>
Public Class WaveOutAudioInterface
    Inherits AudioOutputInterfaceBase

#Region " Constants "

    Private Const DefaultName As String = "Default windows device"


    ''' <summary>
    ''' The number of buffers the latency is divided into.
    ''' </summary>
    Public Const NumberOfBuffers As Integer = 3

#End Region


#Region " DeviceNumber notifying property "

    Private mDeviceNumber As Integer


    ''' <summary>
    ''' Device number; -1 = default
    ''' </summary>
    ''' <remarks>
    ''' A number of a device that is not present is kept, so the setting survives until the device returns;
    ''' meanwhile the output plays nothing.
    ''' </remarks>
    Public Property DeviceNumber As Integer
        Get
            Return mDeviceNumber
        End Get
        Set(value As Integer)
            If value = DeviceNumber Then Return

            SetField(mDeviceNumber, value, Function() DeviceNumber)
            RaisePropertyChanged(Function() DeviceDisplayName)
            Channels = GetDeviceChannels(value, Channels)
            DeviceName = GetDeviceName(value, DeviceName)
        End Set
    End Property

#End Region


#Region " DeviceName notifying property "

    Private mDeviceName As String


    ''' <summary>
    ''' The name of the device at <see cref="DeviceNumber"/> when it was chosen; Nothing for the default device.
    ''' </summary>
    ''' <remarks>
    ''' Set with the number; the saved name follows the number in the file, so a load keeps it.
    ''' <see cref="CheckDevice"/> finds the device by it when the numbers have shifted.
    ''' </remarks>
    Public Property DeviceName As String
        Get
            Return mDeviceName
        End Get
        Set(value As String)
            SetField(mDeviceName, value, Function() DeviceName)
            RaisePropertyChanged(Function() DeviceDisplayName)
        End Set
    End Property

#End Region


#Region " DeviceDisplayName read-only property "

    Public Overrides ReadOnly Property DeviceDisplayName As String
        Get
            Return If(DeviceNumber < 0, DefaultName, DeviceName)
        End Get
    End Property

#End Region


#Region " Latency property "

    ''' <summary>
    ''' Desired latency [milliseconds]: the silence queued before a new sound, in <see cref="NumberOfBuffers"/> buffers.
    ''' </summary>
    ''' <remarks>Saved after the device; missing in a file, it is the default.</remarks>
    Public Property Latency As Integer = 100

#End Region


#Region " DeviceList read-only property "

    ''' <summary>
    ''' List of WaveOut devices; updated on the UI thread.
    ''' </summary>
    Private Shared ReadOnly sDeviceList As New BindingList(Of WaveOutInterfaceInfo)()


    ''' <summary>
    ''' 1 while an update of <see cref="sDeviceList"/> is queued and has not started.
    ''' </summary>
    Private Shared sIsUpdateQueued As Integer


    ' ReSharper disable once MemberCanBeMadeStatic.Global
    ''' <summary>
    ''' The Wave Out devices, the default device (-1) first.
    ''' </summary>
    Public ReadOnly Property DeviceList As IEnumerable(Of WaveOutInterfaceInfo)
        Get
            Return sDeviceList
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Create as a default audio interface.
    ''' </summary>
    Public Sub New()
        DeviceNumber = -1
        WeakEventManager(Of AudioChangedListener, EventArgs).
            AddHandler(AudioChangedListener.Instance, "DevicesUpdated", AddressOf DevicesUpdatedHandler)
        UpdateDeviceInfo()
    End Sub

#End Region


#Region " IAudioOutputInterface implementation "

    ''' <remarks>Nothing when the device is not present.</remarks>
    Public Overrides Function CreatePlayer() As IWavePlayer
        Dim devCount = WaveOut.DeviceCount
        If devCount = 0 OrElse DeviceNumber >= devCount Then Return Nothing

        Return New WaveOutEvent With {.DeviceNumber = DeviceNumber, .DesiredLatency = Latency, .NumberOfBuffers = NumberOfBuffers}
    End Function


    Public Overrides Function GetDeviceKey() As Object
        Return $"WaveOut {DeviceNumber}"
    End Function

#End Region


#Region " API "

    ''' <remarks>Nothing when the device is not present.</remarks>
    Public Overrides Function FindEndpointId() As String
        If DeviceNumber >= WaveOut.DeviceCount Then Return Nothing

        Return EndpointLookup.FindWaveOutEndpointId(DeviceNumber)
    End Function


    ''' <summary>
    ''' Follow the device by its name when its number has changed; report it once when no device has the name.
    ''' </summary>
    ''' <remarks>Runs on the UI thread. A missing device keeps the number: the device at it, if any, plays.</remarks>
    Public Overrides Function CheckDevice() As String
        If DeviceNumber < 0 OrElse String.IsNullOrEmpty(DeviceName) Then Return Nothing

        Dim names = ReadDeviceNames()
        Dim found = FindDevice(DeviceNumber, DeviceName, names)

        If found.HasValue Then
            DeviceNumber = found.Value
            mReportedProblem = Nothing
            Return Nothing
        End If

        Dim problem = If(DeviceNumber < names.Count,
            $"Wave Out device '{DeviceName}' is not present; device {DeviceNumber} '{names(DeviceNumber)}' plays instead.",
            $"Wave Out device '{DeviceName}' is not present.")
        If problem = mReportedProblem Then Return Nothing

        mReportedProblem = problem
        Return problem
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' The problem <see cref="CheckDevice"/> reported last.
    ''' </summary>
    <NonSerialized>
    Private mReportedProblem As String


    ''' <summary>
    ''' The number of the device with the given name: the saved number when its device has the name, else the first one
    ''' with it.
    ''' </summary>
    ''' <param name="names">The names of the present devices by number (0..)</param>
    ''' <returns>Nothing when no device has the name</returns>
    Friend Shared Function FindDevice(savedNumber As Integer, savedName As String, names As IList(Of String)) As Integer?
        If savedNumber >= 0 AndAlso savedNumber < names.Count AndAlso names(savedNumber) = savedName Then Return savedNumber

        Dim idx = names.IndexOf(savedName)
        If idx < 0 Then Return Nothing

        Return idx
    End Function


    ''' <summary>
    ''' The names of the present devices by number; a device that cannot be read ends the list.
    ''' </summary>
    Private Shared Function ReadDeviceNames() As IList(Of String)
        Dim names As New List(Of String)()

        Try
            For devNum = 0 To WaveOut.DeviceCount - 1
                names.Add(WaveOut.GetCapabilities(devNum).ProductName)
            Next

        Catch ex As Exception
            ' A device went away while reading: the ones read so far
        End Try

        Return names
    End Function


    ''' <summary>
    ''' The name of the given device; Nothing for the default device, <paramref name="fallback"/> when it is not present.
    ''' </summary>
    Private Shared Function GetDeviceName(deviceNumber As Integer, fallback As String) As String
        If deviceNumber < 0 Then Return Nothing
        If deviceNumber >= WaveOut.DeviceCount Then Return fallback

        Try
            Return WaveOut.GetCapabilities(deviceNumber).ProductName
        Catch ex As Exception
            Return fallback
        End Try
    End Function


    ''' <summary>
    ''' React on audio device updates.
    ''' </summary>
    ''' <remarks>Runs on a thread pool thread.</remarks>
    Private Sub DevicesUpdatedHandler(sender As Object, args As EventArgs)
        UpdateDeviceInfo()
    End Sub


    ''' <summary>
    ''' Queue one update of the device list on the UI thread, whichever interface asks.
    ''' </summary>
    ''' <remarks>Any thread; without a WPF application (tests, tools) the list stays as it is.</remarks>
    Private Shared Sub UpdateDeviceInfo()
        Dim dispatcher = Application.Current?.Dispatcher
        If dispatcher Is Nothing OrElse Interlocked.Exchange(sIsUpdateQueued, 1) = 1 Then Return

        dispatcher.BeginInvoke(
            Sub()
                Interlocked.Exchange(sIsUpdateQueued, 0)
                If IsListCurrent(sDeviceList) Then Return

                UpdateDeviceInfoUnsafe()
            End Sub)
    End Sub


    ''' <summary>
    ''' Whether the list shows the present devices: the same number and the same names.
    ''' </summary>
    Private Shared Function IsListCurrent(list As IList(Of WaveOutInterfaceInfo)) As Boolean
        Dim devCount = WaveOut.DeviceCount

        ' The default device (-1) comes first
        If list.Count <> devCount + 1 Then Return False

        Try
            For devNum = 0 To devCount - 1
                If list(devNum + 1).Name <> WaveOut.GetCapabilities(devNum).ProductName Then Return False
            Next

        Catch ex As Exception
            ' A device went away while reading: update
            Return False
        End Try

        Return True
    End Function


    ''' <summary>
    ''' The number of channels of the given device; <paramref name="fallback"/> when it is not present.
    ''' </summary>
    Private Shared Function GetDeviceChannels(deviceNumber As Integer, fallback As Integer) As Integer
        Dim devCount = WaveOut.DeviceCount
        If devCount = 0 OrElse deviceNumber >= devCount Then Return fallback

        Try
            Return WaveOut.GetCapabilities(deviceNumber).Channels
        Catch ex As Exception
            InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogAudioError(
                "Wave Out device {0} cannot be read: {1}", deviceNumber, ex.Message)
            Return fallback
        End Try
    End Function


    ''' <summary>
    ''' Remove the entries of devices that are no longer present, from the end of the list.
    ''' </summary>
    ''' <param name="list">The devices, the default device (-1) first, then 0, 1, ...</param>
    ''' <param name="deviceCount">The number of devices present</param>
    Friend Shared Sub RemoveMissingDevices(list As IList(Of WaveOutInterfaceInfo), deviceCount As Integer)
        For idx = list.Count - 1 To deviceCount + 1 Step -1
            list.RemoveAt(idx)
        Next
    End Sub


    ''' <summary>
    ''' Creation and updating of the list shall happen on the same thread.
    ''' </summary>
    Private Shared Sub UpdateDeviceInfoUnsafe()
        Dim devCount = WaveOut.DeviceCount

        ' Just empty the list
        If devCount = 0 Then
            sDeviceList.Clear()
            Return
        End If

        ' Add or update devices
        ' Default device = -1
        For devNum = -1 To devCount - 1
            Dim devNum1 = devNum
            Try
                ' If any changes occurred on the way
                If devNum1 >= WaveOut.DeviceCount Then Exit For

                Dim cap = WaveOut.GetCapabilities(devNum1)
                Dim devName = If(devNum = -1, DefaultName, cap.ProductName)
                Dim existing = sDeviceList.SingleOrDefault(Function(dev) dev.DeviceNumber = devNum1)

                If existing Is Nothing Then
                    Dim info As New WaveOutInterfaceInfo With {
                        .DeviceNumber = devNum,
                        .Name = devName,
                        .Channels = cap.Channels
                    }
                    sDeviceList.Add(info)
                Else
                    existing.Name = devName
                    existing.Channels = cap.Channels
                End If

            Catch ex As Exception
                InterfaceMapper.GetImplementation(Of IMessageLog).LogAudioError(
                    "WaveOut error on channel {0}: {1}", devNum1, ex.Message)
            End Try
        Next

        RemoveMissingDevices(sDeviceList, WaveOut.DeviceCount)
    End Sub

#End Region

End Class
