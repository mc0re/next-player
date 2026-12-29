Imports System.Threading
Imports Common


''' <summary>
''' The device hosts of the application: one per output device whose outputs are hosted
''' (<see cref="IsHosted"/>), opened when a sound needs it or when the show starts, closed when the show has ended and
''' nothing plays on it any more. Warns once per output and show when the mix of an output clips.
''' </summary>
''' <remarks>
''' Any thread; the hosts open and close their devices on threads of their own. Decisions that are still open with the
''' user live here and in <see cref="SincResampler.SincTaps"/> and <see cref="AsioAudioInterface.GetHostFormat"/>.
''' </remarks>
Public NotInheritable Class OutputDeviceHosts
    Implements IOutputDeviceHosts

#Region " Constants "

    ''' <summary>
    ''' The longest a sound waits for its device to open (ms); loading an ASIO driver takes about half a second.
    ''' </summary>
    Public Const OpenTimeoutMilliseconds As Integer = 10000


    ''' <summary>
    ''' How often the outputs are checked for clipping while a host is open (ms).
    ''' </summary>
    Private Const ClipCheckMilliseconds As Integer = 500

#End Region


#Region " Fields "

    Private ReadOnly mLock As New Object()


    ''' <summary>
    ''' The hosts by device key.
    ''' </summary>
    Private ReadOnly mHosts As New Dictionary(Of Object, OutputDeviceHost)()


    ''' <summary>
    ''' Hosts that are closing, by device key: a new host of the device opens it after them.
    ''' </summary>
    Private ReadOnly mClosing As New Dictionary(Of Object, OutputDeviceHost)()


    Private mIsShowRunning As Boolean


    ''' <summary>
    ''' The devices whose failure was shown in the message list since the show started or ended: a failure is shown
    ''' once (the voice feedback would speak it through the failing device again).
    ''' </summary>
    Private ReadOnly mReportedFailures As New HashSet(Of Object)()


    ''' <summary>
    ''' The outputs whose clipping was shown since the show started or ended.
    ''' </summary>
    Private ReadOnly mReportedClips As New HashSet(Of AudioPhysicalChannel)()


    ''' <summary>
    ''' Checks the outputs for clipping while a host exists.
    ''' </summary>
    Private mClipTimer As Timer


    ''' <summary>
    ''' Writes an error with its exception, or a note without one, to the application's log; Nothing: not logged.
    ''' </summary>
    Private ReadOnly mLog As Action(Of Exception, String)

#End Region


#Region " IsOneStreamPerSound shared property "

    ''' <summary>
    ''' 1 while the fallback setting is on.
    ''' </summary>
    Private Shared sIsOneStreamPerSound As Integer


    ''' <summary>
    ''' The fallback: every sound opens streams of its own on every output, as before the device hosts; ASIO then
    ''' allows one sound per driver.
    ''' </summary>
    ''' <remarks>Set on any thread (the settings); applies to the sounds started afterwards.</remarks>
    Public Shared Property IsOneStreamPerSound As Boolean
        Get
            Return Volatile.Read(sIsOneStreamPerSound) = 1
        End Get
        Set(value As Boolean)
            Volatile.Write(sIsOneStreamPerSound, If(value, 1, 0))
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    ''' <param name="log">
    ''' Writes an error with its exception, or a note without one, to the application's log; Nothing: not logged
    ''' </param>
    Public Sub New(Optional log As Action(Of Exception, String) = Nothing)
        mLog = log
    End Sub

#End Region


#Region " IOutputDeviceHosts implementation "

    ''' <summary>
    ''' Whether the show runs (the playlist is active): the hosts stay open between sounds. Its start opens the hosts
    ''' of the current environment in the background; its end closes those without a sound. Both forget the clipping
    ''' and the failures shown.
    ''' </summary>
    ''' <remarks>Set on the UI thread from the playback state.</remarks>
    Public Property IsShowRunning As Boolean Implements IOutputDeviceHosts.IsShowRunning
        Get
            SyncLock mLock
                Return mIsShowRunning
            End SyncLock
        End Get
        Set(value As Boolean)
            Dim storage = InterfaceMapper.GetImplementation(Of IAudioEnvironmentStorage)(True)
            Dim channels = GetPhysicalChannels(storage)

            SyncLock mLock
                If mIsShowRunning = value Then Return

                mIsShowRunning = value
                mReportedFailures.Clear()
                mReportedClips.Clear()

                For Each ph In channels
                    ph.LevelMeter.ResetClipping()
                Next

                If value Then
                    ' All devices of the environment at once; the first sound waits only for its own
                    For Each ph In channels.Where(Function(c) c.IsEnabled AndAlso IsHosted(c.AudioInterface))
                        GetOrCreateHost(ph)
                    Next
                Else
                    For Each host In mHosts.Values.ToList()
                        CloseIfIdle(host)
                    Next
                End If
            End SyncLock
        End Set
    End Property


    ''' <summary>
    ''' Whether sounds on the output play through its device's host: ASIO, unless <see cref="IsOneStreamPerSound"/>.
    ''' </summary>
    Public Function IsHosted(output As AudioOutputInterfaceBase) As Boolean Implements IOutputDeviceHosts.IsHosted
        Return output IsNot Nothing AndAlso output.IsHostable AndAlso Not IsOneStreamPerSound
    End Function


    Public Function Acquire(physical As AudioPhysicalChannel) As OutputDeviceHost Implements IOutputDeviceHosts.Acquire
        If physical?.AudioInterface Is Nothing Then Throw New ArgumentNullException(NameOf(physical))

        Dim host As OutputDeviceHost

        SyncLock mLock
            host = GetOrCreateHost(physical)
            host.Claims += 1
        End SyncLock

        Try
            host.WaitOpen(OpenTimeoutMilliseconds)

        Catch ex As Exception
            Release(host)
            Throw
        End Try

        Return host
    End Function


    ''' <remarks>A host that is no longer registered (failed or closed) is left alone.</remarks>
    Public Sub Release(host As OutputDeviceHost) Implements IOutputDeviceHosts.Release
        If host Is Nothing Then Return

        SyncLock mLock
            host.Claims = Math.Max(0, host.Claims - 1)
            CloseIfIdle(host)
        End SyncLock
    End Sub


    Public Sub CloseAll() Implements IOutputDeviceHosts.CloseAll
        Dim hosts As List(Of OutputDeviceHost)

        SyncLock mLock
            hosts = mHosts.Values.ToList()

            For Each host In hosts
                mHosts.Remove(host.DeviceKey)
                mClosing(host.DeviceKey) = host
            Next

            StopClipCheck()
        End SyncLock

        For Each host In hosts
            host.Close(True)
        Next
    End Sub

#End Region


#Region " Host API "

    ''' <summary>
    ''' A host has opened its device: its outputs are in use.
    ''' </summary>
    ''' <remarks>Host's thread.</remarks>
    Friend Sub HostOpened(host As OutputDeviceHost)
        SetDeviceInUse(host.DeviceKey, True)
    End Sub


    ''' <summary>
    ''' A host could not open its device, or its device failed while open: the host is closing; a failure while open is
    ''' shown once per device and show.
    ''' </summary>
    ''' <remarks>Host's thread.</remarks>
    Friend Sub HostFailed(host As OutputDeviceHost, ex As Exception, isWhileOpen As Boolean)
        Dim isNew As Boolean

        SyncLock mLock
            Dim registered As OutputDeviceHost = Nothing

            If mHosts.TryGetValue(host.DeviceKey, registered) AndAlso registered Is host Then
                mHosts.Remove(host.DeviceKey)
                mClosing(host.DeviceKey) = host
            End If

            isNew = isWhileOpen AndAlso mReportedFailures.Add(host.DeviceKey)
            If mHosts.Count = 0 Then StopClipCheck()
        End SyncLock

        Log(ex, If(isWhileOpen, $"The output device of '{host.Description}' stopped",
                   $"The output device of '{host.Description}' cannot be opened"))

        If isNew Then
            InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogAudioError(
                "The output device of '{0}' stopped: {1}", host.Description, ex.Message)
        End If
    End Sub


    ''' <summary>
    ''' A host has closed its device.
    ''' </summary>
    ''' <remarks>Host's thread.</remarks>
    Friend Sub HostClosed(host As OutputDeviceHost)
        Dim isStillInUse As Boolean

        SyncLock mLock
            Dim closing As OutputDeviceHost = Nothing

            If mClosing.TryGetValue(host.DeviceKey, closing) AndAlso closing Is host Then
                mClosing.Remove(host.DeviceKey)
            End If

            Dim successor As OutputDeviceHost = Nothing
            isStillInUse = mHosts.TryGetValue(host.DeviceKey, successor) AndAlso successor.IsOpen
        End SyncLock

        If Not isStillInUse Then
            SetDeviceInUse(host.DeviceKey, False)
        End If
    End Sub


    ''' <summary>
    ''' Write an error with its exception, or a note (<paramref name="ex"/> Nothing), to the application's log.
    ''' </summary>
    Friend Sub Log(ex As Exception, message As String)
        mLog?.Invoke(ex, message)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' The host of the output's device; a new one starts opening it.
    ''' </summary>
    ''' <remarks>Under <see cref="mLock"/>.</remarks>
    Private Function GetOrCreateHost(physical As AudioPhysicalChannel) As OutputDeviceHost
        Dim key = physical.AudioInterface.GetDeviceKey()
        Dim host As OutputDeviceHost = Nothing
        If mHosts.TryGetValue(key, host) Then Return host

        Dim predecessor As OutputDeviceHost = Nothing
        mClosing.TryGetValue(key, predecessor)

        host = New OutputDeviceHost(Me, physical, predecessor)
        mHosts(key) = host

        If mClipTimer Is Nothing Then
            mClipTimer = New Timer(AddressOf CheckClipping, Nothing, ClipCheckMilliseconds, ClipCheckMilliseconds)
        End If

        Return host
    End Function


    ''' <summary>
    ''' Close the host when no sound holds it and the show does not run.
    ''' </summary>
    ''' <remarks>Under <see cref="mLock"/>.</remarks>
    Private Sub CloseIfIdle(host As OutputDeviceHost)
        If host.Claims > 0 OrElse mIsShowRunning Then Return

        Dim registered As OutputDeviceHost = Nothing
        If Not mHosts.TryGetValue(host.DeviceKey, registered) OrElse registered IsNot host Then Return

        mHosts.Remove(host.DeviceKey)
        mClosing(host.DeviceKey) = host
        host.Close(False)

        If mHosts.Count = 0 Then StopClipCheck()
    End Sub


    ''' <remarks>Under <see cref="mLock"/>.</remarks>
    Private Sub StopClipCheck()
        mClipTimer?.Dispose()
        mClipTimer = Nothing
    End Sub


    ''' <summary>
    ''' Show once per output and show that its mix was clamped.
    ''' </summary>
    ''' <remarks>Timer thread.</remarks>
    Private Sub CheckClipping(state As Object)
        Dim storage = InterfaceMapper.GetImplementation(Of IAudioEnvironmentStorage)(True)
        Dim clipped As New List(Of AudioPhysicalChannel)()

        SyncLock mLock
            For Each ph In GetPhysicalChannels(storage)
                If ph.LevelMeter.IsClipped AndAlso mReportedClips.Add(ph) Then
                    clipped.Add(ph)
                End If
            Next
        End SyncLock

        Dim log = InterfaceMapper.GetImplementation(Of IMessageLog)(True)

        For Each ph In clipped
            log?.LogAudioError(
                "Output '{0}' is clipping: the sounds on it add up to more than full scale. Lower their volume.",
                ph.Description)
        Next
    End Sub


    ''' <summary>
    ''' Tell the outputs of the environment on the device whether a host holds it.
    ''' </summary>
    ''' <remarks>Any thread, outside the lock: the outputs raise property changes.</remarks>
    Private Shared Sub SetDeviceInUse(deviceKey As Object, value As Boolean)
        Dim storage = InterfaceMapper.GetImplementation(Of IAudioEnvironmentStorage)(True)

        For Each ph In GetPhysicalChannels(storage)
            Dim output = ph.AudioInterface

            If output IsNot Nothing AndAlso Equals(output.GetDeviceKey(), deviceKey) Then
                output.SetDeviceInUse(value)
            End If
        Next
    End Sub


    ''' <summary>
    ''' A copy of the environment's outputs; none when they cannot be read now.
    ''' </summary>
    ''' <remarks>Any thread: the list may change on the UI thread while it is copied.</remarks>
    Private Shared Function GetPhysicalChannels(storage As IAudioEnvironmentStorage) As List(Of AudioPhysicalChannel)
        If storage Is Nothing Then Return New List(Of AudioPhysicalChannel)()

        Try
            Return storage.Physical.ToList()

        Catch ex As InvalidOperationException
            Return New List(Of AudioPhysicalChannel)()
        End Try
    End Function

#End Region

End Class
