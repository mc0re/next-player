Imports System.ComponentModel
Imports System.Windows
Imports Common
Imports NAudio.CoreAudioApi
Imports NAudio.Wave


<Description("WASAPI")>
<Serializable>
Public Class WasapiAudioInterface
    Inherits AudioOutputInterfaceBase

#Region " Latency property "

    ''' <summary>
    ''' Desired latency [milliseconds].
    ''' </summary>
    Public Property Latency As Integer = 100

#End Region


#Region " DeviceId notifying property "

    Private mDeviceId As String


    ''' <summary>
    ''' Device ID
    ''' </summary>
    Public Property DeviceId As String
        Get
            Return mDeviceId
        End Get
        Set(value As String)
            SetField(mDeviceId, value, Function() DeviceId)
        End Set
    End Property

#End Region


#Region " DeviceList read-only notifying property "

    ''' <summary>
    ''' List of WASAPI devices.
    ''' </summary>
    Private Shared sDeviceList As BindingList(Of WasapiInterfaceInfo)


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
        UpdateDeviceInfo()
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


    Private Sub UpdateDeviceInfo()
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
            Dim isListCurrent = sDeviceList IsNot Nothing AndAlso
                wasapiList.Select(Function(d) $"{d.Id}|{d.Name}|{d.IsDefault}").SequenceEqual(
                    sDeviceList.ToList().Select(Function(d) $"{d.Id}|{d.Name}|{d.IsDefault}"))
            If isListCurrent Then Return

            Application.Current?.Dispatcher.BeginInvoke(
                Sub()
                    UpdateDeviceInfoUnsafe(wasapiList)
                    RaisePropertyChanged(Function() DeviceList)
                End Sub)

        Catch ex As Exception
            InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogAudioError(
                "The list of WASAPI devices cannot be read: {0}", ex.Message)
        End Try
    End Sub


    ''' <summary>
    ''' Creation and updating of the list shall happen on the same thread.
    ''' </summary>
    Private Shared Sub UpdateDeviceInfoUnsafe(devList As IList(Of WasapiInterfaceInfo))
        If sDeviceList Is Nothing Then
            sDeviceList = New BindingList(Of WasapiInterfaceInfo)()
        End If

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
