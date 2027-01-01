Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows
Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave
Imports Serilog


''' <summary>
''' Keeps the device hosts (<see cref="IOutputDeviceHosts"/>) in line with the current audio environment, and opens and
''' closes one output per other device in the background, without playing: the first open of a device in a process is
''' the slow one, and it should not delay the first start.
''' </summary>
''' <remarks>
''' Requested when a playlist or an environment is applied, when the environment's channels change, when the devices
''' change and when <see cref="KeepOutputsAwake"/> changes; a burst of requests runs once. ASIO is left out of the
''' warm-up, and so is a device a host holds open; a device that fails to open is only logged.
''' </remarks>
Public NotInheritable Class OutputWarmUp

#Region " Constants "

    ''' <summary>
    ''' How long a request waits for more before the warm-up runs (ms).
    ''' </summary>
    Private Const DelayMilliseconds As Integer = 500

#End Region


#Region " Fields "

    ''' <summary>
    ''' The instance of the application; Nothing before <see cref="Start"/>.
    ''' </summary>
    Private Shared sInstance As OutputWarmUp


    Private ReadOnly mLogger As ILogger


    ''' <summary>
    ''' 1 while a run is queued and has not started.
    ''' </summary>
    Private mIsQueued As Integer


    ''' <summary>
    ''' One run at a time.
    ''' </summary>
    Private ReadOnly mRunLock As New Object()


    ''' <summary>
    ''' The environment whose changes are listened to: the one of the last run.
    ''' </summary>
    Private WithEvents mStorage As IAudioEnvironmentStorage


    ''' <summary>
    ''' The devices opened since the devices last changed: only the first open in a process is slow.
    ''' </summary>
    ''' <remarks>Guarded by <see cref="mRunLock"/>.</remarks>
    Private ReadOnly mWarmDevices As New HashSet(Of Object)()


    ''' <summary>
    ''' Whether the devices changed since the last run: the hosts kept open are opened again.
    ''' </summary>
    ''' <remarks>Guarded by <see cref="mRunLock"/>.</remarks>
    Private mIsRenewNeeded As Boolean


    ''' <summary>
    ''' Whether the application is closing: nothing is opened any more.
    ''' </summary>
    ''' <remarks>Guarded by <see cref="mRunLock"/>.</remarks>
    Private mIsShutDown As Boolean

#End Region


#Region " KeepOutputsAwake property "

    ''' <summary>
    ''' 1 while the setting is on.
    ''' </summary>
    Private Shared sKeepOutputsAwake As Integer


    ''' <summary>
    ''' Whether the hosts of the shared output devices of the current environment stay open between shows
    ''' (<see cref="IOutputDeviceHosts.KeepsSharedDevicesOpen"/>).
    ''' </summary>
    ''' <remarks>Set on any thread (the settings, on the UI thread); a change is applied by the next run.</remarks>
    Public Shared Property KeepOutputsAwake As Boolean
        Get
            Return Volatile.Read(sKeepOutputsAwake) = 1
        End Get
        Set(value As Boolean)
            Dim old = Interlocked.Exchange(sKeepOutputsAwake, If(value, 1, 0))
            If old <> If(value, 1, 0) Then Request()
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    Private Sub New(logger As ILogger)
        mLogger = logger
        WeakEventManager(Of AudioChangedListener, EventArgs).AddHandler(
            AudioChangedListener.Instance, NameOf(AudioChangedListener.DevicesUpdated), AddressOf DevicesUpdatedHandler)
    End Sub


    ''' <summary>
    ''' Create the instance of the application and warm up the current environment.
    ''' </summary>
    Public Shared Sub Start(logger As ILogger)
        sInstance = New OutputWarmUp(logger)
        Request()
    End Sub


    ''' <summary>
    ''' Stop: nothing is opened afterwards.
    ''' </summary>
    ''' <remarks>Called on the UI thread when the application exits, before the hosts close; waits for a run in progress.</remarks>
    Public Shared Sub Shutdown()
        Dim inst = sInstance
        If inst Is Nothing Then Return

        SyncLock inst.mRunLock
            inst.mIsShutDown = True
        End SyncLock
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' A device came, went or changed: every device is opened again, after the current environment has followed its
    ''' devices.
    ''' </summary>
    ''' <remarks>Runs on a thread pool thread.</remarks>
    Private Sub DevicesUpdatedHandler(sender As Object, args As EventArgs)
        SyncLock mRunLock
            mWarmDevices.Clear()
            mIsRenewNeeded = True
        End SyncLock

        Application.Current?.Dispatcher.BeginInvoke(
            Sub()
                Dim storage = TryCast(InterfaceMapper.GetImplementation(Of IAudioEnvironmentStorage)(True), AudioEnvironmentStorage)
                storage?.CheckDevices()
            End Sub)
        Request()
    End Sub


    Private Sub StorageChangedHandler(sender As Object, args As PropertyChangedEventArgs) Handles mStorage.PropertyChanged
        Request()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Warm up the outputs of the current environment in the background, a little later.
    ''' </summary>
    ''' <remarks>Called on any thread; does nothing before <see cref="Start"/>.</remarks>
    Public Shared Sub Request()
        Dim inst = sInstance
        If inst Is Nothing OrElse Interlocked.Exchange(inst.mIsQueued, 1) = 1 Then Return

        Task.Delay(DelayMilliseconds).ContinueWith(Sub(t) inst.Run(), TaskScheduler.Default)
    End Sub


    ''' <summary>
    ''' Open the shared devices kept open between shows anew at the next run: how a device is opened has changed.
    ''' </summary>
    ''' <remarks>Any thread; does nothing before <see cref="Start"/>. Hosts a sound holds, or any while the show runs, are left as they are.</remarks>
    Public Shared Sub RequestRenew()
        Dim inst = sInstance
        If inst Is Nothing Then Return

        SyncLock inst.mRunLock
            inst.mIsRenewNeeded = True
        End SyncLock

        Request()
    End Sub


    ''' <summary>
    ''' Open and close one output of each device the enabled physical channels use, ASIO, missing devices and the
    ''' devices a host holds open left out.
    ''' </summary>
    ''' <param name="warmDevices">Devices to leave out; the ones opened are added. Nothing: open all.</param>
    ''' <returns>The number of devices opened</returns>
    ''' <remarks>Runs on the calling thread and waits for each open; a failing device is logged.</remarks>
    Public Shared Function WarmUp(
        storage As IAudioEnvironmentStorage, logger As ILogger, Optional warmDevices As ISet(Of Object) = Nothing
    ) As Integer
        Dim channels = storage.Physical.Where(
            Function(ph) ph.IsEnabled AndAlso ph.AudioInterface IsNot Nothing AndAlso Not ph.AudioInterface.IsDeviceMissing).ToList()
        Dim opened = 0

        For Each device In channels.Where(Function(ph) ph.AudioInterface.IsShared).
                                    GroupBy(Function(ph) GetDeviceKey(ph.AudioInterface))
            If warmDevices IsNot Nothing AndAlso warmDevices.Contains(device.Key) Then Continue For
            If device.Any(Function(c) c.AudioInterface.IsDeviceInUse) Then Continue For

            Dim ph = device.First()

            Try
                Using player = ph.AudioInterface.CreatePlayer()
                    If player Is Nothing Then
                        logger?.Warning("Warm-up: physical channel {PhysicalChannel} is not available", ph.Description)
                        Continue For
                    End If

                    ' Above two channels Windows wants the speakers of an extensible format
                    player.Init(New SilenceProvider(
                        AudioOutputInterfaceBase.CreateHostFormat(44100, Math.Max(1, ph.AudioInterface.Channels), 0)))
                End Using

                opened += 1
                warmDevices?.Add(device.Key)

            Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
                logger?.Warning(ex, "Warm-up: physical channel {PhysicalChannel} cannot be opened", ph.Description)
            End Try
        Next

        Return opened
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Bring the device hosts in line with the current environment, warm up its other devices and listen to its
    ''' changes.
    ''' </summary>
    ''' <remarks>
    ''' Runs on a pool thread: the warm-up opens and closes there, the hosts on threads of their own; never on the UI or
    ''' audio thread.
    ''' </remarks>
    Private Sub Run()
        Interlocked.Exchange(mIsQueued, 0)

        SyncLock mRunLock
            If mIsShutDown Then Return

            Try
                Dim storage = InterfaceMapper.GetImplementation(Of IAudioEnvironmentStorage)(True)

                If storage IsNot mStorage Then
                    mStorage = storage
                End If

                Dim hosts = InterfaceMapper.GetImplementation(Of IOutputDeviceHosts)(True)

                If hosts IsNot Nothing Then
                    hosts.KeepsSharedDevicesOpen = KeepOutputsAwake
                    hosts.Refresh(mIsRenewNeeded)
                End If

                mIsRenewNeeded = False

                ' The hosts kept open are the warm-up of the shared devices
                If storage Is Nothing OrElse KeepOutputsAwake Then Return

                Dim watch = Stopwatch.StartNew()
                Dim opened = WarmUp(storage, mLogger, mWarmDevices)
                If opened = 0 Then Return

                mLogger?.Debug("Warm-up: {Count} output device(s) opened and closed in {Milliseconds} ms",
                               opened, watch.ElapsedMilliseconds)

            Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
                ' The channels may change while they are read; the change requests another run
                mLogger?.Warning(ex, "Warm-up of the audio outputs failed")
            End Try
        End SyncLock
    End Sub


    ''' <summary>
    ''' What tells the devices apart (<see cref="AudioOutputInterfaceBase.GetDeviceKey"/>); an output of a kind not known here counts as a device of its own.
    ''' </summary>
    Friend Shared Function GetDeviceKey(output As IAudioOutputInterface) As Object
        Return If(TryCast(output, AudioOutputInterfaceBase)?.GetDeviceKey(), output)
    End Function

#End Region

End Class
