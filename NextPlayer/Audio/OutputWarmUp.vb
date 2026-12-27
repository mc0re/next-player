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
''' Opens and closes one output per device of the current audio environment in the background, without playing: the
''' first open of a device in a process is the slow one, and it should not delay the first start.
''' </summary>
''' <remarks>
''' Requested when a playlist or an environment is applied, when the environment's channels change and when the
''' devices change; a burst of requests runs once. ASIO is left out; a device that fails to open is only logged.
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

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' A device came, went or changed: every device is opened again.
    ''' </summary>
    Private Sub DevicesUpdatedHandler(sender As Object, args As EventArgs)
        SyncLock mRunLock
            mWarmDevices.Clear()
        End SyncLock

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
    ''' Open and close one output of each device the enabled physical channels use, ASIO left out.
    ''' </summary>
    ''' <param name="warmDevices">Devices to leave out; the ones opened are added. Nothing: open all.</param>
    ''' <returns>The number of devices opened</returns>
    ''' <remarks>Runs on the calling thread and waits for each open; a failing device is logged.</remarks>
    Public Shared Function WarmUp(
        storage As IAudioEnvironmentStorage, logger As ILogger, Optional warmDevices As ISet(Of Object) = Nothing
    ) As Integer
        Dim channels = storage.Physical.Where(Function(ph) ph.IsEnabled AndAlso ph.AudioInterface IsNot Nothing).ToList()
        Dim opened = 0

        For Each device In channels.Where(Function(ph) TypeOf ph.AudioInterface IsNot AsioAudioInterface).
                                    GroupBy(Function(ph) GetDeviceKey(ph.AudioInterface))
            If warmDevices IsNot Nothing AndAlso warmDevices.Contains(device.Key) Then Continue For

            Dim ph = device.First()

            Try
                Using player = ph.AudioInterface.CreatePlayer()
                    If player Is Nothing Then
                        logger?.Warning("Warm-up: physical channel {PhysicalChannel} is not available", ph.Description)
                        Continue For
                    End If

                    player.Init(New SilenceProvider(
                        WaveFormat.CreateIeeeFloatWaveFormat(44100, Math.Max(1, ph.AudioInterface.Channels))))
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
    ''' Warm up the current environment and listen to its changes.
    ''' </summary>
    ''' <remarks>Runs on a pool thread.</remarks>
    Private Sub Run()
        Interlocked.Exchange(mIsQueued, 0)

        SyncLock mRunLock
            Try
                Dim storage = InterfaceMapper.GetImplementation(Of IAudioEnvironmentStorage)(True)

                If storage IsNot mStorage Then
                    mStorage = storage
                End If

                If storage Is Nothing Then Return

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
    ''' What tells the devices apart; an output of a kind not known here counts as a device of its own.
    ''' </summary>
    Private Shared Function GetDeviceKey(output As IAudioOutputInterface) As Object
        Dim waveOut = TryCast(output, WaveOutAudioInterface)
        If waveOut IsNot Nothing Then Return $"WaveOut {waveOut.DeviceNumber}"

        Dim wasapi = TryCast(output, WasapiAudioInterface)
        If wasapi IsNot Nothing Then Return $"WASAPI {wasapi.DeviceId}"

        Dim directSound = TryCast(output, DirectSoundAudioInterface)
        If directSound IsNot Nothing Then Return $"DirectSound {directSound.DeviceGuid}"

        Return output
    End Function

#End Region

End Class
