Imports System.Threading
Imports Common
Imports NAudio.CoreAudioApi
Imports NAudio.CoreAudioApi.Interfaces


''' <summary>
''' The one registration for audio endpoint notifications of the process.
''' </summary>
''' <remarks>
''' MMDevAPI keeps no reference to a registered client: the client and its enumerator must stay reachable
''' until the client is unregistered, or MMDevAPI calls into freed memory. The singleton keeps both.
''' </remarks>
Public NotInheritable Class AudioChangedListener
    Implements IMMNotificationClient, IDisposable

#Region " Events "

    ''' <summary>
    ''' Audio devices were added, removed, enabled, disabled or the default device changed.
    ''' </summary>
    ''' <remarks>Raised on a thread pool thread, never inside the MMDevAPI notification.</remarks>
    <CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1009:DeclareEventHandlersCorrectly")>
    Public Event DevicesUpdated(sender As Object, args As EventArgs)


    Private Sub RaiseDevicesUpdated()
        RaiseEvent DevicesUpdated(Me, EventArgs.Empty)
    End Sub

#End Region


#Region " Fields "

    Private ReadOnly mDeviceEnum As New MMDeviceEnumerator()


    ''' <summary>
    ''' 1 while a raise of <see cref="DevicesUpdated"/> is queued and has not started.
    ''' </summary>
    Private mIsRaiseQueued As Integer

#End Region


#Region " Singleton "

    Public Shared ReadOnly Property Instance As AudioChangedListener = New AudioChangedListener()


    Private Sub New()
        If Environment.OSVersion.Version.Major < 6 Then
            Throw New NotSupportedException("This functionality is only supported on Windows Vista or newer.")
        End If

        mDeviceEnum.RegisterEndpointNotificationCallback(Me)
    End Sub

#End Region


#Region " IMMNotificationClient implementation "

    Public Sub OnDeviceAdded(pwstrDeviceId As String) Implements IMMNotificationClient.OnDeviceAdded
        QueueDevicesUpdated()
    End Sub


    Public Sub OnDeviceRemoved(deviceId As String) Implements IMMNotificationClient.OnDeviceRemoved
        QueueDevicesUpdated()
    End Sub


    Public Sub OnDefaultDeviceChanged(flow As DataFlow, role As Role, defaultDeviceId As String) Implements IMMNotificationClient.OnDefaultDeviceChanged
        QueueDevicesUpdated()
    End Sub


    Public Sub OnDeviceStateChanged(deviceId As String, newState As DeviceState) Implements IMMNotificationClient.OnDeviceStateChanged
        QueueDevicesUpdated()
    End Sub


    Public Sub OnPropertyValueChanged(pwstrDeviceId As String, key As PropertyKey) Implements IMMNotificationClient.OnPropertyValueChanged
        ' Ignore
    End Sub

#End Region


#Region " IDisposable implementation "

    Private mDisposed As Boolean ' To detect redundant calls


    ''' <summary>
    ''' Unregister from the notifications and release the enumerator.
    ''' </summary>
    Public Sub Dispose() Implements IDisposable.Dispose
        If mDisposed Then Return

        mDisposed = True
        mDeviceEnum.UnregisterEndpointNotificationCallback(Me)
        mDeviceEnum.Dispose()
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Raise <see cref="DevicesUpdated"/> on a thread pool thread; a burst of notifications raises it once.
    ''' </summary>
    ''' <remarks>
    ''' Runs on the MMDevAPI notification thread, which must not call MMDevAPI or wait for anything.
    ''' </remarks>
    Private Sub QueueDevicesUpdated()
        If mDisposed OrElse Interlocked.Exchange(mIsRaiseQueued, 1) = 1 Then Return

        ThreadPool.QueueUserWorkItem(
            Sub()
                Interlocked.Exchange(mIsRaiseQueued, 0)
                If mDisposed Then Return

                Try
                    RaiseDevicesUpdated()
                Catch ex As Exception
                    InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogAudioError(
                        "Audio device list update failed: {0}", ex.Message)
                End Try
            End Sub)
    End Sub

#End Region

End Class
