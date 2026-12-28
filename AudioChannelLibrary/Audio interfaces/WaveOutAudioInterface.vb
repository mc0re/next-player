Imports System.ComponentModel
Imports System.Windows
Imports Common
Imports NAudio.Wave


<Description("Wave Out")>
<Serializable>
Public Class WaveOutAudioInterface
    Inherits AudioOutputInterfaceBase

#Region " Constants "

    Private Const DefaultName As String = "Default windows device"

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
            Channels = GetDeviceChannels(value, Channels)
        End Set
    End Property

#End Region


#Region " DeviceList read-only notifying property "

    ''' <summary>
    ''' List of WaveOut devices.
    ''' </summary>
    Private Shared sDeviceList As BindingList(Of WaveOutInterfaceInfo)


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

        Return New WaveOutEvent With {.DeviceNumber = DeviceNumber}
    End Function

#End Region


#Region " API "

    ''' <remarks>Nothing when the device is not present.</remarks>
    Public Overrides Function FindEndpointId() As String
        If DeviceNumber >= WaveOut.DeviceCount Then Return Nothing

        Return EndpointLookup.FindWaveOutEndpointId(DeviceNumber)
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' React on audio device updates.
    ''' </summary>
    Private Sub DevicesUpdatedHandler(sender As Object, args As EventArgs)
        UpdateDeviceInfo()
    End Sub


    Private Sub UpdateDeviceInfo()
        If sDeviceList IsNot Nothing AndAlso IsListCurrent(sDeviceList.ToList()) Then Return

        Application.Current?.Dispatcher.BeginInvoke(
            Sub()
                UpdateDeviceInfoUnsafe()
                RaisePropertyChanged(Function() DeviceList)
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
        If sDeviceList Is Nothing Then
            sDeviceList = New BindingList(Of WaveOutInterfaceInfo)()
        End If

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
