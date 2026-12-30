Imports System.ComponentModel
Imports System.Threading
Imports System.Windows
Imports NAudio.Wave


<Description("Direct Sound")>
<Serializable>
Public Class DirectSoundAudioInterface
    Inherits AudioOutputInterfaceBase

#Region " Latency property "

    ''' <summary>
    ''' Desired latency [milliseconds]: NAudio queues twice this of silence before a new sound.
    ''' </summary>
    ''' <remarks>A saved value is kept; a new output starts with 50.</remarks>
    Public Property Latency As Integer = 50

#End Region


#Region " DeviceGuid notifying property "

    Private mDeviceGuid As Guid


    ''' <summary>
    ''' Device ID, comes from DirectSoundOut.GetDevices().
    ''' </summary>
    ''' <remarks><see cref="Channels"/> follows the mix format of the device's endpoint when Windows knows it.</remarks>
    Public Property DeviceGuid As Guid
        Get
            Return mDeviceGuid
        End Get
        Set(value As Guid)
            SetField(mDeviceGuid, value, Function() DeviceGuid)
            RaisePropertyChanged(Function() DeviceDisplayName)
            Channels = ReadEndpointChannels(FindEndpointIdQuietly(), Channels)
        End Set
    End Property

#End Region


#Region " DeviceDisplayName read-only property "

    ''' <summary>
    ''' The name of the chosen device in the device list; Nothing when the list does not have it.
    ''' </summary>
    Public Overrides ReadOnly Property DeviceDisplayName As String
        Get
            Return sDeviceList.FirstOrDefault(Function(d) d.DeviceGuid = DeviceGuid)?.Name
        End Get
    End Property

#End Region


#Region " DeviceList read-only property "

    ''' <summary>
    ''' List of DirectSound devices; updated on the UI thread.
    ''' </summary>
    Private Shared ReadOnly sDeviceList As New BindingList(Of DirectSoundInterfaceInfo)()


    ''' <summary>
    ''' 1 while an update of <see cref="sDeviceList"/> is queued and has not started.
    ''' </summary>
    Private Shared sIsUpdateQueued As Integer


    ' ReSharper disable once MemberCanBeMadeStatic.Global
    ''' <summary>
    ''' Maximum device number
    ''' </summary>
    Public ReadOnly Property DeviceList As IEnumerable(Of DirectSoundInterfaceInfo)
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
        DeviceGuid = Guid.Empty
        WeakEventManager(Of AudioChangedListener, EventArgs).
            AddHandler(AudioChangedListener.Instance, "DevicesUpdated", AddressOf DevicesUpdatedHandler)
        WeakEventManager(Of BindingList(Of DirectSoundInterfaceInfo), ListChangedEventArgs).
            AddHandler(sDeviceList, "ListChanged", AddressOf DeviceListChangedHandler)
        UpdateDeviceInfo()
    End Sub


    Private Sub DeviceListChangedHandler(sender As Object, args As ListChangedEventArgs)
        RaisePropertyChanged(Function() DeviceDisplayName)
    End Sub

#End Region


#Region " IAudioOutputInterface implementation "

    ''' <remarks>
    ''' Nothing when the device is not present: DirectSound opens the device only when it plays, so a missing one
    ''' would fail there.
    ''' </remarks>
    Public Overrides Function CreatePlayer() As IWavePlayer
        If DeviceGuid <> Guid.Empty AndAlso Not DirectSoundOut.Devices.Any(Function(d) d.Guid = DeviceGuid) Then Return Nothing

        Return New DirectSoundOut(DeviceGuid, Latency)
    End Function


    Public Overrides Function GetDeviceKey() As Object
        Return $"DirectSound {DeviceGuid}"
    End Function

#End Region


#Region " API "

    Public Overrides Function FindEndpointId() As String
        Return EndpointLookup.FindDirectSoundEndpointId(DeviceGuid)
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' The endpoint of the device; Nothing when Windows cannot tell.
    ''' </summary>
    Private Function FindEndpointIdQuietly() As String
        Try
            Return FindEndpointId()
        Catch ex As Exception When Not Common.RepeatedErrorFilter.IsFatal(ex)
            Return Nothing
        End Try
    End Function


    ''' <summary>
    ''' React on audio device updates.
    ''' </summary>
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
                Dim devList = DirectSoundOut.Devices.ToList()
                Dim isListCurrent = devList.Select(Function(d) d.Guid).SequenceEqual(sDeviceList.Select(Function(d) d.DeviceGuid))
                If isListCurrent Then Return

                UpdateDeviceInfoUnsafe(devList)
            End Sub)
    End Sub


    ''' <summary>
    ''' Creation and updating of the list shall happen on the same thread.
    ''' </summary>
    Private Shared Sub UpdateDeviceInfoUnsafe(devList As IList(Of DirectSoundDeviceInfo))
        ' Just empty the list
        If devList.Count = 0 Then
            sDeviceList.Clear()
            Return
        End If

        ' Add or update devices
        For Each dev In devList
            Dim existing = sDeviceList.SingleOrDefault(Function(d) d.DeviceGuid = dev.Guid)

            If existing Is Nothing Then
                Dim info As New DirectSoundInterfaceInfo With {
                    .DeviceGuid = dev.Guid,
                    .Name = dev.Description
                }
                sDeviceList.Add(info)
            Else
                existing.Name = dev.Description
            End If
        Next

        ' Delete superfluous devices
        Dim toDel = sDeviceList.Where(Function(d) Not devList.Any(Function(s) s.Guid = d.DeviceGuid)).ToList()
        For Each delDev In toDel
            sDeviceList.Remove(delDev)
        Next
    End Sub

#End Region

End Class
