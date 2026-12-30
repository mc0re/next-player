Imports System.ComponentModel
Imports System.Threading
Imports System.Windows
Imports Common
Imports NAudio.CoreAudioApi
Imports NAudio.Wave


<Description("WASAPI")>
<Serializable>
Public Class WasapiAudioInterface
    Inherits AudioOutputInterfaceBase

#Region " SelectDevice command "

    <NonSerialized>
    Private ReadOnly mSelectDeviceCommand As New DelegateCommand(AddressOf SelectDeviceCommandExecuted)


    ''' <summary>
    ''' Take the device the user chose (parameter: its ID).
    ''' </summary>
    ''' <remarks>
    ''' The device box binds one way and calls this: a device that leaves the list clears the box, not the saved ID.
    ''' </remarks>
    Public ReadOnly Property SelectDeviceCommand As DelegateCommand
        Get
            Return mSelectDeviceCommand
        End Get
    End Property


    Private Sub SelectDeviceCommandExecuted(param As Object)
        Dim id = TryCast(param, String)
        If String.IsNullOrEmpty(id) Then Return

        DeviceId = id
    End Sub

#End Region


#Region " Latency property "

    ''' <summary>
    ''' Desired latency [milliseconds]: the silence queued before a new sound.
    ''' </summary>
    ''' <remarks>A saved value is kept; a new output starts with 50.</remarks>
    Public Property Latency As Integer = 50

#End Region


#Region " DeviceId notifying property "

    Private mDeviceId As String


    ''' <summary>
    ''' Device ID
    ''' </summary>
    ''' <remarks><see cref="Channels"/> follows the endpoint's mix format when Windows knows the device.</remarks>
    Public Property DeviceId As String
        Get
            Return mDeviceId
        End Get
        Set(value As String)
            SetField(mDeviceId, value, Function() DeviceId)
            RaisePropertyChanged(Function() DeviceDisplayName)
            Channels = ReadEndpointChannels(value, Channels)
        End Set
    End Property

#End Region


#Region " DeviceDisplayName read-only property "

    ''' <summary>
    ''' The name of the chosen device in the device list; Nothing when none is chosen or the list does not have it.
    ''' </summary>
    Public Overrides ReadOnly Property DeviceDisplayName As String
        Get
            If String.IsNullOrEmpty(DeviceId) Then Return Nothing

            Return sDeviceList.FirstOrDefault(Function(d) d.Id = DeviceId)?.Name
        End Get
    End Property

#End Region


#Region " DeviceList read-only property "

    ''' <summary>
    ''' List of WASAPI devices; updated on the UI thread.
    ''' </summary>
    Private Shared ReadOnly sDeviceList As New BindingList(Of WasapiInterfaceInfo)()


    ''' <summary>
    ''' 1 while an update of <see cref="sDeviceList"/> is queued and has not started.
    ''' </summary>
    Private Shared sIsUpdateQueued As Integer


    ''' <summary>
    ''' Maximum device number
    ''' </summary>
    Public ReadOnly Property DeviceList As IEnumerable(Of WasapiInterfaceInfo)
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
        WeakEventManager(Of AudioChangedListener, EventArgs).
            AddHandler(AudioChangedListener.Instance, "DevicesUpdated", AddressOf DevicesUpdatedHandler)
        WeakEventManager(Of BindingList(Of WasapiInterfaceInfo), ListChangedEventArgs).
            AddHandler(sDeviceList, "ListChanged", AddressOf DeviceListChangedHandler)
        UpdateDeviceInfo()
    End Sub


    Private Sub DeviceListChangedHandler(sender As Object, args As ListChangedEventArgs)
        RaisePropertyChanged(Function() DeviceDisplayName)
    End Sub

#End Region


#Region " IAudioOutputInterface implementation "

    Public Overrides Function CreatePlayer() As IWavePlayer
        Using deviceEnumerator As New MMDeviceEnumerator()
            Dim dev = (
                From d In deviceEnumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)
                Where d.ID = DeviceId
            ).FirstOrDefault()

            If dev Is Nothing Then Return Nothing

            Return New WasapiOut(dev, AudioClientShareMode.Shared, True, Latency)
        End Using
    End Function


    Public Overrides Function GetDeviceKey() As Object
        Return $"WASAPI {DeviceId}"
    End Function

#End Region


#Region " API "

    Public Overrides Function FindEndpointId() As String
        Return If(String.IsNullOrEmpty(DeviceId), Nothing, DeviceId)
    End Function

#End Region


#Region " Utility "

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
                ReadDevices()
            End Sub)
    End Sub


    ''' <summary>
    ''' Read the devices into the list.
    ''' </summary>
    ''' <remarks>Runs on the UI thread, which owns the list.</remarks>
    Private Shared Sub ReadDevices()
        Try
            Dim wasapiList As List(Of WasapiInterfaceInfo)

            Using deviceEnumerator As New MMDeviceEnumerator()
                Dim devList = deviceEnumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)
                Dim defDevice = deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)

                wasapiList = (
                    From d In devList
                    Select New WasapiInterfaceInfo With {
                        .Id = d.ID,
                        .Name = d.FriendlyName,
                        .Icon = d.IconPath,
                        .IsDefault = (d.ID = defDevice.ID)
                    }
                ).ToList()
            End Using

            ' The same devices: nothing to update
            Dim isListCurrent = wasapiList.Select(Function(d) $"{d.Id}|{d.Name}|{d.IsDefault}").SequenceEqual(
                sDeviceList.Select(Function(d) $"{d.Id}|{d.Name}|{d.IsDefault}"))
            If isListCurrent Then Return

            UpdateDeviceInfoUnsafe(wasapiList)

        Catch ex As Exception
            InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogAudioError(
                "The list of WASAPI devices cannot be read: {0}", ex.Message)
        End Try
    End Sub


    ''' <summary>
    ''' Creation and updating of the list shall happen on the same thread.
    ''' </summary>
    Private Shared Sub UpdateDeviceInfoUnsafe(devList As IList(Of WasapiInterfaceInfo))
        ' Just empty the list
        If devList.Count = 0 Then
            sDeviceList.Clear()
            Return
        End If

        ' Add or update devices
        For Each dev In devList
            Dim existing = sDeviceList.SingleOrDefault(Function(d) d.Id = dev.Id)

            If existing Is Nothing Then
                sDeviceList.Add(dev)
            Else
                existing.Name = dev.Name
                existing.Icon = dev.Icon
                existing.IsDefault = dev.IsDefault
            End If
        Next

        ' Delete superfluous devices
        Dim toDel = sDeviceList.Where(Function(d) Not devList.Any(Function(s) s.Id = d.Id)).ToList()
        For Each delDev In toDel
            sDeviceList.Remove(delDev)
        Next
    End Sub

#End Region

End Class
