Imports System.Threading
Imports Common


''' <summary>
''' The device hosts of the application: one per output device, opened when a sound needs it or when the show starts,
''' closed when the show has ended and nothing plays on it any more (shared devices may be kept open between shows).
''' Warns once per output and show when the mix of an output clips, and once per device and show when sounds are
''' resampled for it.
''' </summary>
''' <remarks>
''' Any thread; the hosts open and close their devices on threads of their own. <see cref="IsResampling"/> changes on
''' the thread that attaches or detaches an input.
''' </remarks>
Public NotInheritable Class OutputDeviceHosts
    Inherits PropertyChangedHelper
    Implements IOutputDeviceHosts

#Region " Constants "

    ''' <summary>
    ''' The longest a sound waits for its device to open (ms); loading an ASIO driver takes about half a second.
    ''' </summary>
    Public Const OpenTimeoutMilliseconds As Integer = 10000


    ''' <summary>
    ''' The longest a sound of the show waits for the other devices the show start is opening (ms), so the first sounds
    ''' do not start while a slow device still opens.
    ''' </summary>
    Public Const ShowStartWaitMilliseconds As Integer = 3000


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
    ''' Whether a sound of the show opened the devices before the show start was reported: they stay open until
    ''' <see cref="IsShowRunning"/> is set.
    ''' </summary>
    Private mIsShowStarting As Boolean


    Private mKeepsSharedDevicesOpen As Boolean


    ''' <summary>
    ''' The shared devices of the environment as last read: the ones kept open between shows.
    ''' </summary>
    Private ReadOnly mSharedDevices As New HashSet(Of Object)()


    ''' <summary>
    ''' The hosts the show start opened that are neither open nor failed yet: a sound of the show waits for them.
    ''' </summary>
    Private ReadOnly mShowOpens As New List(Of OutputDeviceHost)()


    ''' <summary>
    ''' The devices whose host failed since the show started or ended, or the devices changed: <see cref="Refresh"/>
    ''' does not try them again (a sound does).
    ''' </summary>
    Private ReadOnly mFailedDevices As New HashSet(Of Object)()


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
    ''' The devices whose resampling was shown since the show started or ended.
    ''' </summary>
    Private ReadOnly mReportedResampling As New HashSet(Of Object)()


    ''' <summary>
    ''' The attached inputs with a resampler.
    ''' </summary>
    Private mResamplingCount As Integer


    ''' <summary>
    ''' Checks the outputs for clipping while a host exists.
    ''' </summary>
    Private mClipTimer As Timer


    ''' <summary>
    ''' Writes an error with its exception, or a note without one, to the application's log; Nothing: not logged.
    ''' </summary>
    Private ReadOnly mLog As Action(Of Exception, String)

#End Region


#Region " ResamplingQuality shared property "

    Private Shared sResamplingQuality As Integer = CInt(ResamplingQualities.High)


    ''' <summary>
    ''' How sounds of another sample rate than their device's are converted.
    ''' </summary>
    ''' <remarks>Set on any thread (the settings); applies to the sounds started afterwards.</remarks>
    Public Shared Property ResamplingQuality As ResamplingQualities
        Get
            Return CType(Volatile.Read(sResamplingQuality), ResamplingQualities)
        End Get
        Set(value As ResamplingQualities)
            Volatile.Write(sResamplingQuality, CInt(value))
        End Set
    End Property

#End Region


#Region " IsResampling read-only notifying property "

    ''' <summary>
    ''' Whether a sound is converted to its device's sample rate now: an input with a resampler is attached.
    ''' </summary>
    ''' <remarks>Changes on the thread that attaches or detaches the input.</remarks>
    Public ReadOnly Property IsResampling As Boolean Implements IOutputDeviceHosts.IsResampling
        Get
            Return Volatile.Read(mResamplingCount) > 0
        End Get
    End Property

#End Region


#Region " Properties "

    ''' <summary>
    ''' The longest a sound of the show waits for the other devices the show start is opening (ms).
    ''' </summary>
    ''' <remarks>Shorter in tests.</remarks>
    Friend Property ShowStartWait As Integer = ShowStartWaitMilliseconds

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
    ''' of the current environment in the background; its end closes those without a sound (but the shared ones kept
    ''' open). Both forget the clipping, the resampling and the failures shown.
    ''' </summary>
    ''' <remarks>
    ''' Set on the UI thread from the playback state. Any set ends the holding of the devices a sound of the show opened
    ''' before the show start was reported.
    ''' </remarks>
    Public Property IsShowRunning As Boolean Implements IOutputDeviceHosts.IsShowRunning
        Get
            SyncLock mLock
                Return mIsShowRunning
            End SyncLock
        End Get
        Set(value As Boolean)
            Dim channels = GetPhysicalChannels()

            SyncLock mLock
                Dim wasStarting = mIsShowStarting
                mIsShowStarting = False

                If mIsShowRunning = value Then
                    ' The show a sound opened the devices for did not start after all
                    If wasStarting Then
                        CloseIdleHosts()
                    End If

                    Return
                End If

                mIsShowRunning = value
                mReportedFailures.Clear()
                mReportedClips.Clear()
                mReportedResampling.Clear()
                mFailedDevices.Clear()
                UpdateSharedDevices(channels)

                For Each ph In channels
                    ph.LevelMeter.ResetClipping()
                Next

                If value Then
                    ' A sound of the show may have opened them already
                    OpenDevices(channels, isSharedOnly:=False, isShowStart:=True)
                Else
                    mShowOpens.Clear()
                    CloseIdleHosts()
                End If
            End SyncLock
        End Set
    End Property


    ''' <summary>
    ''' Whether the shared devices of the environment (not ASIO) stay open between shows: on, they open now; off, the
    ''' idle ones close now unless the show runs.
    ''' </summary>
    ''' <remarks>Set on any thread (the setting).</remarks>
    Public Property KeepsSharedDevicesOpen As Boolean Implements IOutputDeviceHosts.KeepsSharedDevicesOpen
        Get
            SyncLock mLock
                Return mKeepsSharedDevicesOpen
            End SyncLock
        End Get
        Set(value As Boolean)
            Dim channels = GetPhysicalChannels()

            SyncLock mLock
                If mKeepsSharedDevicesOpen = value Then Return

                mKeepsSharedDevicesOpen = value
                UpdateSharedDevices(channels)

                If value Then
                    OpenDevices(channels, isSharedOnly:=True, isShowStart:=False)
                Else
                    CloseIdleHosts()
                End If
            End SyncLock

            Log(Nothing, $"Keep shared output devices open between shows: {If(value, "on", "off")}")
        End Set
    End Property


    ''' <remarks>
    ''' A sound of the show waits for its own device up to <see cref="OpenTimeoutMilliseconds"/>, and for the other
    ''' devices the show start is still opening up to <see cref="ShowStartWaitMilliseconds"/> from the call; a device
    ''' that failed to open does not hold it.
    ''' </remarks>
    Public Function Acquire(physical As AudioPhysicalChannel, Optional isShowSound As Boolean = False) As OutputDeviceHost _
    Implements IOutputDeviceHosts.Acquire
        If physical?.AudioInterface Is Nothing Then Throw New ArgumentNullException(NameOf(physical))

        Dim startTime = Environment.TickCount
        Dim channels = If(isShowSound, GetPhysicalChannels(), Nothing)
        Dim host As OutputDeviceHost
        Dim others As OutputDeviceHost() = {}

        SyncLock mLock
            ' The first sound of a show may come before the show start: it opens the devices of the show itself, and they
            ' stay open until the show's state is reported
            If isShowSound AndAlso Not mIsShowRunning Then
                mIsShowStarting = True
                OpenDevices(channels, isSharedOnly:=False, isShowStart:=True)
            End If

            host = GetOrCreateHost(physical, isShowStart:=False)
            host.Claims += 1

            If isShowSound Then
                others = mShowOpens.Where(Function(h) h IsNot host).ToArray()
            End If
        End SyncLock

        Try
            host.WaitOpen(OpenTimeoutMilliseconds)

        Catch ex As Exception
            Release(host)
            Throw
        End Try

        WaitForOthers(others, startTime)

        Return host
    End Function


    ''' <remarks>A host that is no longer registered (failed or closed) is left alone.</remarks>
    Public Sub Release(host As OutputDeviceHost) Implements IOutputDeviceHosts.Release
        If host Is Nothing Then Return

        SyncLock mLock
            host.Claims = Math.Max(0, host.Claims - 1)
            CloseIdleHosts()
        End SyncLock
    End Sub


    Public Sub Refresh(isDevicesChanged As Boolean) Implements IOutputDeviceHosts.Refresh
        Dim channels = GetPhysicalChannels()
        Dim used As New HashSet(Of Object)(
            channels.Where(Function(c) c.IsEnabled AndAlso c.AudioInterface IsNot Nothing).
                     Select(Function(c) c.AudioInterface.GetDeviceKey()))

        SyncLock mLock
            UpdateSharedDevices(channels)

            If isDevicesChanged Then
                mFailedDevices.Clear()
            End If

            For Each host In mHosts.Values.ToList()
                If host.Claims > 0 Then Continue For

                ' A device kept between shows is opened anew: the default device may be another one now
                Dim isRenewed = isDevicesChanged AndAlso Not mIsShowRunning AndAlso Not mIsShowStarting

                If isRenewed OrElse Not used.Contains(host.DeviceKey) Then
                    CloseHost(host)
                End If
            Next

            If mIsShowRunning OrElse mIsShowStarting Then
                OpenDevices(channels, isSharedOnly:=False, isShowStart:=False)
            ElseIf mKeepsSharedDevicesOpen Then
                OpenDevices(channels, isSharedOnly:=True, isShowStart:=False)
            End If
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

            mShowOpens.Clear()
            mIsShowStarting = False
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
        SyncLock mLock
            mShowOpens.Remove(host)
        End SyncLock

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

            mShowOpens.Remove(host)
            mFailedDevices.Add(host.DeviceKey)
            isNew = isWhileOpen AndAlso mReportedFailures.Add(host.DeviceKey)

            If mHosts.Count = 0 Then
                StopClipCheck()
            End If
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
    ''' An input was added to a host's mix: count it when it is resampled, and show that once per device and show.
    ''' </summary>
    ''' <remarks>The thread that attaches.</remarks>
    Friend Sub InputAttached(host As OutputDeviceHost, input As DeviceInput)
        Dim rate = input.ResampledRate
        If rate = 0 Then Return

        Dim isNew As Boolean

        SyncLock mLock
            isNew = input.IsReporting AndAlso mReportedResampling.Add(host.DeviceKey)
        End SyncLock

        If Interlocked.Increment(mResamplingCount) = 1 Then
            RaisePropertyChanged(Function() IsResampling)
        End If

        If Not isNew Then Return

        InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogAudioError(
            "Sounds at {0} Hz are resampled to {1} Hz for the output device of '{2}'.", rate, input.DeviceRate, host.Description)
    End Sub


    ''' <summary>
    ''' An input left a host's mix.
    ''' </summary>
    ''' <remarks>The thread that detaches.</remarks>
    Friend Sub InputDetached(input As DeviceInput)
        If input.ResampledRate = 0 Then Return

        If Interlocked.Decrement(mResamplingCount) = 0 Then
            RaisePropertyChanged(Function() IsResampling)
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
    ''' <param name="isShowStart">Whether the show start opens it: a sound of the show waits for it a little</param>
    ''' <remarks>Under <see cref="mLock"/>.</remarks>
    Private Function GetOrCreateHost(physical As AudioPhysicalChannel, isShowStart As Boolean) As OutputDeviceHost
        Dim key = physical.AudioInterface.GetDeviceKey()
        Dim host As OutputDeviceHost = Nothing
        If mHosts.TryGetValue(key, host) Then Return host

        Dim predecessor As OutputDeviceHost = Nothing
        mClosing.TryGetValue(key, predecessor)

        host = New OutputDeviceHost(Me, physical, predecessor)
        mHosts(key) = host

        If isShowStart Then
            mShowOpens.Add(host)
        End If

        If mClipTimer Is Nothing Then
            mClipTimer = New Timer(AddressOf CheckClipping, Nothing, ClipCheckMilliseconds, ClipCheckMilliseconds)
        End If

        Return host
    End Function


    ''' <summary>
    ''' Start opening the devices of the enabled outputs that have no host; outside a show start, not the ones that
    ''' failed lately.
    ''' </summary>
    ''' <param name="isSharedOnly">Only the devices Windows shares with other programs (not ASIO)</param>
    ''' <remarks>Under <see cref="mLock"/>; does not wait.</remarks>
    Private Sub OpenDevices(channels As IEnumerable(Of AudioPhysicalChannel), isSharedOnly As Boolean, isShowStart As Boolean)
        For Each ph In channels.Where(Function(c) c.IsEnabled AndAlso c.AudioInterface IsNot Nothing)
            If isSharedOnly AndAlso Not ph.AudioInterface.IsShared Then Continue For
            If Not isShowStart AndAlso mFailedDevices.Contains(ph.AudioInterface.GetDeviceKey()) Then Continue For

            GetOrCreateHost(ph, isShowStart)
        Next
    End Sub


    ''' <summary>
    ''' Note the shared devices of the enabled outputs: the ones kept open between shows.
    ''' </summary>
    ''' <remarks>Under <see cref="mLock"/>.</remarks>
    Private Sub UpdateSharedDevices(channels As IEnumerable(Of AudioPhysicalChannel))
        mSharedDevices.Clear()

        For Each ph In channels.Where(
            Function(c) c.IsEnabled AndAlso c.AudioInterface IsNot Nothing AndAlso c.AudioInterface.IsShared)
            mSharedDevices.Add(ph.AudioInterface.GetDeviceKey())
        Next
    End Sub


    ''' <remarks>Under <see cref="mLock"/>.</remarks>
    Private Sub CloseIdleHosts()
        For Each host In mHosts.Values.ToList()
            CloseIfIdle(host)
        Next
    End Sub


    ''' <summary>
    ''' Close the host when no sound holds it, the show does not run and it is not a shared device kept open.
    ''' </summary>
    ''' <remarks>Under <see cref="mLock"/>.</remarks>
    Private Sub CloseIfIdle(host As OutputDeviceHost)
        If host.Claims > 0 OrElse mIsShowRunning OrElse mIsShowStarting Then Return
        If mKeepsSharedDevicesOpen AndAlso host.IsShared AndAlso mSharedDevices.Contains(host.DeviceKey) Then Return

        CloseHost(host)
    End Sub


    ''' <summary>
    ''' Close a registered host; a new host of its device opens it only after it has closed it.
    ''' </summary>
    ''' <remarks>Under <see cref="mLock"/>.</remarks>
    Private Sub CloseHost(host As OutputDeviceHost)
        Dim registered As OutputDeviceHost = Nothing
        If Not mHosts.TryGetValue(host.DeviceKey, registered) OrElse registered IsNot host Then Return

        mHosts.Remove(host.DeviceKey)
        mClosing(host.DeviceKey) = host
        mShowOpens.Remove(host)
        host.Close(False)

        If mHosts.Count = 0 Then
            StopClipCheck()
        End If
    End Sub


    ''' <summary>
    ''' Wait for the other devices the show start is opening, until <see cref="ShowStartWait"/> after
    ''' <paramref name="startTime"/>; a device that failed is not waited for.
    ''' </summary>
    Private Sub WaitForOthers(others As OutputDeviceHost(), startTime As Integer)
        For Each other In others
            Dim remaining = ShowStartWait - (Environment.TickCount - startTime)

            If remaining <= 0 OrElse Not other.WaitOpened(remaining) Then
                Log(Nothing, $"A sound of the show starts before the output device of '{other.Description}' is open")
                Return
            End If
        Next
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
    ''' A copy of the current environment's outputs; none when they cannot be read now.
    ''' </summary>
    ''' <remarks>Any thread, outside the lock.</remarks>
    Private Shared Function GetPhysicalChannels() As List(Of AudioPhysicalChannel)
        Return GetPhysicalChannels(InterfaceMapper.GetImplementation(Of IAudioEnvironmentStorage)(True))
    End Function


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
