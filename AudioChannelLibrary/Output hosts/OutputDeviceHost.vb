Imports System.Threading
Imports System.Windows.Threading
Imports Common
Imports NAudio.Wave


''' <summary>
''' Holds one output device open with one stream (<see cref="DeviceMixer"/>) that every sound on the device plays
''' through (<see cref="DeviceInput"/>). Between sounds the device plays silence.
''' </summary>
''' <remarks>
''' Created and closed by <see cref="OutputDeviceHosts"/>. The device is opened, played, stopped and closed on the
''' host's own thread (STA, as ASIO drivers need), never on the UI or the audio thread; NAudio reports a stop there.
''' <see cref="Attach"/> and <see cref="Detach"/> run on any thread. An ASIO reset request opens the device again: with
''' the same mix, or with a new one when the driver now runs at another rate (the sounds of the old mix end). A host of
''' a device Windows does not share (ASIO) also checks its driver's rate every second: a driver may change it in its
''' control panel without asking for a reset. A device error ends every input with the error and closes the host; the next sound opens a new one.
''' </remarks>
Public NotInheritable Class OutputDeviceHost

#Region " Constants "

    ''' <summary>
    ''' The longest a new host waits for the previous host of its device to close it (ms).
    ''' </summary>
    Private Const PredecessorWaitMilliseconds As Integer = 3000


    ''' <summary>
    ''' The longest <see cref="Close"/> waits for the device to close when asked to wait (ms).
    ''' </summary>
    Private Const CloseWaitMilliseconds As Integer = 3000


    Private Const OpeningState As Integer = 0


    Private Const OpenState As Integer = 1


    Private Const FailedState As Integer = 2


    Private Const ClosedState As Integer = 3


    ''' <summary>
    ''' The most resets of the driver within <see cref="ResetWindowMilliseconds"/> before the host gives up.
    ''' </summary>
    Private Const MaxResets As Integer = 3


    Private Const ResetWindowMilliseconds As Integer = 10000


    ''' <summary>
    ''' How often a host of a device that Windows does not share (ASIO) asks the driver for its rate (ms).
    ''' </summary>
    Private Const FormatCheckMilliseconds As Integer = 1000

#End Region


#Region " Fields "

    Private ReadOnly mRegistry As OutputDeviceHosts


    ''' <summary>
    ''' The output whose interface opens the device.
    ''' </summary>
    Private ReadOnly mPhysical As AudioPhysicalChannel


    ''' <summary>
    ''' The host this one replaces: the device is opened only after it has closed it.
    ''' </summary>
    Private mPredecessor As OutputDeviceHost


    Private mDispatcher As Dispatcher


    ''' <summary>
    ''' The device; used on the host's thread only.
    ''' </summary>
    Private mPlayer As IWavePlayer


    ''' <summary>
    ''' What the device reads: the mixer on a raised thread; Nothing for a test player. Host's thread only.
    ''' </summary>
    Private mThreadPriority As DeviceThreadPriority


    Private WithEvents mMixer As DeviceMixer


    Private mState As Integer = OpeningState


    Private mOpenError As Exception


    Private ReadOnly mOpened As New ManualResetEventSlim(False)


    Private ReadOnly mClosed As New ManualResetEventSlim(False)


    ''' <summary>
    ''' When the driver asked to be reset lately (<see cref="Environment.TickCount"/>); host's thread only.
    ''' </summary>
    Private ReadOnly mResetTimes As New Queue(Of Integer)()


    ''' <summary>
    ''' Guards the change of the mix against an attach.
    ''' </summary>
    Private ReadOnly mMixerLock As New Object()


    ''' <summary>
    ''' Checks the driver's rate while the device is open; host's thread, only for devices Windows does not share.
    ''' </summary>
    Private mFormatTimer As DispatcherTimer


    ''' <summary>
    ''' Whether the driver's control panel is open now, called from this thread; host's thread only.
    ''' </summary>
    Private mIsInControlPanel As Boolean


    ''' <summary>
    ''' A close that came while the control panel was open: done when it returns; host's thread only.
    ''' </summary>
    Private mIsCloseDeferred As Boolean


    ''' <summary>
    ''' Why the device is to be opened again, asked while the control panel was open; Nothing when not; host's thread
    ''' only.
    ''' </summary>
    Private mDeferredReopen As String


    ''' <summary>
    ''' Whether the device player is a <see cref="SilentWavePlayer"/>.
    ''' </summary>
    Private mIsSilent As Boolean

#End Region


#Region " Properties "

    ''' <summary>
    ''' What tells the device apart (<see cref="AudioOutputInterfaceBase.GetDeviceKey"/>).
    ''' </summary>
    Public ReadOnly Property DeviceKey As Object


    ''' <summary>
    ''' The device's name for messages.
    ''' </summary>
    Public ReadOnly Property Description As String


    ''' <summary>
    ''' Whether Windows shares the device with other programs (not ASIO): it may be kept open between shows.
    ''' </summary>
    Public ReadOnly Property IsShared As Boolean


    ''' <summary>
    ''' The number of sounds that hold the host (attached inputs and pending ones).
    ''' </summary>
    ''' <remarks>Guarded by the registry's lock.</remarks>
    Friend Property Claims As Integer


    ''' <summary>
    ''' Whether the device is open and plays.
    ''' </summary>
    Public ReadOnly Property IsOpen As Boolean
        Get
            Return Volatile.Read(mState) = OpenState
        End Get
    End Property


    ''' <summary>
    ''' The device's format; Nothing until it is open.
    ''' </summary>
    Public ReadOnly Property WaveFormat As WaveFormat
        Get
            Return mMixer?.WaveFormat
        End Get
    End Property


    ''' <summary>
    ''' The mixer of the device; Nothing until it is open.
    ''' </summary>
    Public ReadOnly Property Mixer As DeviceMixer
        Get
            Return mMixer
        End Get
    End Property


    ''' <summary>
    ''' Whether the host plays without a device (<see cref="SilentWavePlayer"/>): its output's device is missing, nothing
    ''' is heard or measured.
    ''' </summary>
    ''' <remarks>Known once the host has opened.</remarks>
    Public ReadOnly Property IsSilent As Boolean
        Get
            Return Volatile.Read(mIsSilent)
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Start opening the device of <paramref name="physical"/> on a thread of the host's own.
    ''' </summary>
    ''' <param name="predecessor">The previous host of the device, perhaps still closing; Nothing when none</param>
    Friend Sub New(registry As OutputDeviceHosts, physical As AudioPhysicalChannel, predecessor As OutputDeviceHost)
        mRegistry = registry
        mPhysical = physical
        mPredecessor = predecessor
        DeviceKey = physical.AudioInterface.GetDeviceKey()
        Description = physical.Description
        IsShared = physical.AudioInterface.IsShared

        Using ready As New ManualResetEventSlim(False)
            Dim thread As New Thread(
                Sub()
                    mDispatcher = Dispatcher.CurrentDispatcher
                    ready.Set()
                    Dispatcher.Run()
                End Sub) With {
                .Name = "Output device host",
                .IsBackground = True,
                .Priority = ThreadPriority.AboveNormal
            }

            thread.SetApartmentState(ApartmentState.STA)
            thread.Start()
            ready.Wait()
        End Using

        mDispatcher.BeginInvoke(New Action(AddressOf OpenUnsafe))
    End Sub


    ''' <summary>
    ''' Stop and close the device and end the host's thread; inputs still attached end.
    ''' </summary>
    ''' <param name="isWaiting">Whether to wait until the device is closed</param>
    ''' <remarks>Any thread; called by the registry once nothing holds the host.</remarks>
    Friend Sub Close(isWaiting As Boolean)
        Interlocked.CompareExchange(mState, ClosedState, OpeningState)
        Interlocked.CompareExchange(mState, ClosedState, OpenState)

        EndInputs("The output device was closed.")

        Dim disp = mDispatcher
        disp?.BeginInvoke(New Action(AddressOf CloseUnsafe))

        If isWaiting Then
            mClosed.Wait(CloseWaitMilliseconds)
        End If
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' The device stopped by itself: an error, or it was taken away.
    ''' </summary>
    ''' <remarks>Raised on the host's thread (NAudio posts it to the thread that created the device).</remarks>
    Private Sub PlaybackStoppedHandler(sender As Object, args As StoppedEventArgs)
        Fail(If(args.Exception, New InvalidOperationException("The output device stopped.")))
    End Sub


    ''' <summary>
    ''' The ASIO driver asks to be reset: its rate or buffers were changed in its control panel.
    ''' </summary>
    ''' <remarks>Raised on the driver's thread.</remarks>
    Private Sub DriverResetRequestHandler(sender As Object, args As EventArgs)
        RequestReset()
    End Sub


    ''' <summary>
    ''' The input has played out or faded out: detach it and tell its owner.
    ''' </summary>
    ''' <remarks>Pool thread.</remarks>
    Private Sub InputEndedHandler(sender As DeviceMixer, input As DeviceInput) Handles mMixer.InputEnded
        If RemoveInput(input) Then
            input.RaiseEnded()
        End If
    End Sub


    ''' <summary>
    ''' Check whether the driver still runs at the rate of the mix.
    ''' </summary>
    ''' <remarks>Host's thread.</remarks>
    Private Sub FormatTimerTickHandler(sender As Object, args As EventArgs)
        CheckFormatUnsafe()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Add a built input to the device's mix; it takes over the claim of <see cref="OutputDeviceHosts.Acquire"/>.
    ''' </summary>
    ''' <exception cref="InvalidOperationException">
    ''' The device is not open, or now runs at another format than the input was made for.
    ''' </exception>
    ''' <remarks>Any thread. The input sounds once it is played (<see cref="DeviceInput.Play"/>).</remarks>
    Public Sub Attach(input As DeviceInput)
        If input Is Nothing Then Throw New ArgumentNullException(NameOf(input))
        If Not IsOpen Then Throw New InvalidOperationException($"The output device of '{Description}' is not open.")

        SyncLock mMixerLock
            Dim mixer = mMixer

            If Not IsSameFormat(input.DeviceFormat, mixer.WaveFormat) Then
                Throw New InvalidOperationException(
                    $"The output device of '{Description}' now runs at {mixer.WaveFormat.SampleRate} Hz with {mixer.WaveFormat.Channels} channel(s).")
            End If

            input.Prepare(mixer.MaxReadFrames, mixer.HeldReads)
            input.Host = Me
            input.Mixer = mixer
            mixer.Add(input)
        End SyncLock

        mRegistry.InputAttached(Me, input)

        ' The device may have failed meanwhile: then nothing reads or ends the input
        If Not IsOpen AndAlso input.MarkEnded("The output device was closed.") AndAlso RemoveInput(input) Then
            ThreadPool.QueueUserWorkItem(Sub(state) input.RaiseEnded())
        End If
    End Sub


    ''' <summary>
    ''' Take an input out of the mix at once (a step if it still sounds) and give back its claim.
    ''' </summary>
    ''' <remarks>
    ''' Any thread but the audio thread; returns when no read uses the input any more, so its readers may be disposed.
    ''' Detaching twice does nothing.
    ''' </remarks>
    Public Sub Detach(input As DeviceInput)
        If input Is Nothing OrElse input.Host IsNot Me Then Return

        RemoveInput(input)
    End Sub

#End Region


#Region " Friend API "

    ''' <summary>
    ''' Wait until the device is open.
    ''' </summary>
    ''' <exception cref="InvalidOperationException">It cannot be opened, or did not open in time.</exception>
    ''' <remarks>Any thread but the host's.</remarks>
    Friend Sub WaitOpen(timeoutMilliseconds As Integer)
        Dim isDone = mOpened.Wait(timeoutMilliseconds)
        If Not isDone Then Throw New InvalidOperationException($"The device did not open in {timeoutMilliseconds} ms.")

        If IsOpen Then Return

        Dim ex = mOpenError
        Throw New InvalidOperationException(If(ex?.Message, "The output device was closed."), ex)
    End Sub


    ''' <summary>
    ''' Wait until the device is open or has failed to open.
    ''' </summary>
    ''' <returns>False when neither happened in time</returns>
    Friend Function WaitOpened(timeoutMilliseconds As Integer) As Boolean
        Return mOpened.Wait(timeoutMilliseconds)
    End Function


    ''' <summary>
    ''' Wait until the device is closed.
    ''' </summary>
    Friend Function WaitClosed(timeoutMilliseconds As Integer) As Boolean
        Return mClosed.Wait(timeoutMilliseconds)
    End Function


    ''' <summary>
    ''' Open the device again, as its driver asks (<see cref="ReopenUnsafe"/>).
    ''' </summary>
    ''' <remarks>Any thread; the reset runs on the host's thread.</remarks>
    Friend Sub RequestReset()
        mDispatcher?.BeginInvoke(New Action(Sub() ReopenUnsafe($"The driver of '{Description}' asked to be reset")))
    End Sub


    ''' <summary>
    ''' Open the control panel of the device's driver on the running device (<see cref="ShowControlPanelUnsafe"/>).
    ''' </summary>
    ''' <remarks>Any thread; returns at once. A host that closes meanwhile opens nothing.</remarks>
    Friend Sub ShowControlPanel()
        mDispatcher?.BeginInvoke(New Action(AddressOf ShowControlPanelUnsafe))
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Open the device with the mixer and start it.
    ''' </summary>
    ''' <remarks>Host's thread.</remarks>
    Private Sub OpenUnsafe()
        Try
            mPredecessor?.WaitClosed(PredecessorWaitMilliseconds)
            mPredecessor = Nothing
            If Volatile.Read(mState) <> OpeningState Then Return

            StartDevice()

            If Interlocked.CompareExchange(mState, OpenState, OpeningState) = OpeningState Then
                mRegistry.HostOpened(Me)
                StartFormatCheck()
            End If

        Catch ex As Exception
            mOpenError = ex
            Interlocked.CompareExchange(mState, FailedState, OpeningState)
            mRegistry.HostFailed(Me, ex, False)
            CloseUnsafe()

        Finally
            mOpened.Set()
        End Try
    End Sub


    ''' <summary>
    ''' Create the device, open it with the mixer (made now, the first time) and start it.
    ''' </summary>
    ''' <exception cref="InvalidOperationException">The device is missing.</exception>
    ''' <remarks>Host's thread.</remarks>
    Private Sub StartDevice()
        Dim output = mPhysical.AudioInterface
        Dim pl = output.CreatePlayer()
        If pl Is Nothing Then Throw New InvalidOperationException($"The device of '{Description}' is not available.")

        mPlayer = pl
        Volatile.Write(mIsSilent, TypeOf pl Is SilentWavePlayer)
        Dim format = output.GetHostFormat(pl)

        If mMixer Is Nothing Then
            mMixer = New DeviceMixer(format, mPhysical)
        ElseIf Not IsSameFormat(format, mMixer.WaveFormat) Then
            ReplaceMixer(format)
        End If

        mMixer.HeldReads = GetHeldReads(pl)
        mMixer.IsMeasured = Not IsSilent

        If IsDevicePlayer(pl) Then
            Dim playerType = pl.GetType().Name
            mThreadPriority = New DeviceThreadPriority(
                mMixer, Sub(result) mRegistry.Log(Nothing, $"Output device of '{Description}' ({playerType}): {result}"))
            pl.Init(mThreadPriority)
        Else
            pl.Init(mMixer)
        End If

        AddHandler pl.PlaybackStopped, AddressOf PlaybackStoppedHandler

        Dim asio = TryCast(pl, AsioOut)

        If asio IsNot Nothing Then
            AddHandler asio.DriverResetRequest, AddressOf DriverResetRequestHandler
        End If

        pl.Play()
    End Sub


    ''' <summary>
    ''' Stop and dispose the device; the mixer and its inputs stay.
    ''' </summary>
    ''' <remarks>Host's thread; a failure is logged.</remarks>
    Private Sub ReleaseDevice()
        Dim pl = mPlayer
        mPlayer = Nothing
        If pl Is Nothing Then Return

        RemoveHandler pl.PlaybackStopped, AddressOf PlaybackStoppedHandler

        Dim asio = TryCast(pl, AsioOut)

        If asio IsNot Nothing Then
            RemoveHandler asio.DriverResetRequest, AddressOf DriverResetRequestHandler
        End If

        Try
            pl.Stop()
        Catch ex As Exception
            mRegistry.Log(ex, $"Stopping the output device of '{Description}' failed")
        End Try

        Try
            pl.Dispose()
        Catch ex As Exception
            mRegistry.Log(ex, $"Closing the output device of '{Description}' failed")
        End Try

        mThreadPriority?.Restore()
        mThreadPriority = Nothing
    End Sub


    ''' <summary>
    ''' Whether the player is one of NAudio's device players, whose reading thread is raised; test players are not.
    ''' </summary>
    Private Shared Function IsDevicePlayer(pl As IWavePlayer) As Boolean
        Return TypeOf pl Is WaveOutEvent OrElse TypeOf pl Is DirectSoundOut OrElse
            TypeOf pl Is WasapiOut OrElse TypeOf pl Is AsioOut
    End Function


    ''' <summary>
    ''' How many reads the device player may hold queued: its buffers for Wave Out, else <see cref="DeviceMixer.DefaultHeldReads"/>.
    ''' </summary>
    Friend Shared Function GetHeldReads(pl As IWavePlayer) As Integer
        Dim waveOut = TryCast(pl, WaveOutEvent)
        If waveOut Is Nothing Then Return DeviceMixer.DefaultHeldReads

        Return Math.Max(DeviceMixer.DefaultHeldReads, waveOut.NumberOfBuffers)
    End Function


    ''' <summary>
    ''' Open the device again, with the same mix, or with a new one when it now runs at another rate or channel count; the
    ''' sounds go on after a short gap (those of a replaced mix end). A failed reopen or too many reopens end the inputs
    ''' as a failure does.
    ''' </summary>
    ''' <param name="cause">Why, for the log</param>
    ''' <remarks>
    ''' Host's thread. ASIO4ALL asks shortly after many starts. While the control panel is open it waits for the panel to
    ''' return.
    ''' </remarks>
    Private Sub ReopenUnsafe(cause As String)
        If Not IsOpen Then Return

        If mIsInControlPanel Then
            mDeferredReopen = cause
            Return
        End If

        Dim now = Environment.TickCount

        While mResetTimes.Count > 0 AndAlso now - mResetTimes.Peek() > ResetWindowMilliseconds
            mResetTimes.Dequeue()
        End While

        mResetTimes.Enqueue(now)

        If mResetTimes.Count > MaxResets Then
            Fail(New InvalidOperationException("The ASIO driver keeps asking to be reset."))
            Return
        End If

        mRegistry.Log(Nothing, $"{cause}: opened again")

        Try
            ReleaseDevice()
            StartDevice()

        Catch ex As Exception
            Fail(ex)
            Return
        End Try

        ' The outputs learn the rate the device runs at now
        If IsOpen Then
            mRegistry.HostOpened(Me)
        End If
    End Sub


    ''' <summary>
    ''' The device now runs at another rate or channel count: a new mix for it. The sounds of the old mix were made for
    ''' the old format: they end with a message.
    ''' </summary>
    ''' <remarks>Host's thread, while the device is released.</remarks>
    Private Sub ReplaceMixer(format As WaveFormat)
        Dim reason = $"The output device changed to {format.SampleRate} Hz with {format.Channels} channel(s)."
        Dim old As DeviceMixer

        SyncLock mMixerLock
            old = mMixer
            mMixer = New DeviceMixer(format, mPhysical)
        End SyncLock

        mRegistry.Log(Nothing,
            $"The output device of '{Description}' now runs at {format.SampleRate} Hz with {format.Channels} channel(s): its sounds end")

        For Each mixInput In old.Inputs
            mixInput.MarkEnded(reason)

            If RemoveInput(mixInput) Then
                ThreadPool.QueueUserWorkItem(Sub(state) mixInput.RaiseEnded())
            End If
        Next
    End Sub


    ''' <summary>
    ''' Take the input out of the mix it was added to and give back its claim.
    ''' </summary>
    ''' <returns>True when this call took it out; False when it was out already</returns>
    ''' <remarks>Any thread but the audio thread.</remarks>
    Private Function RemoveInput(input As DeviceInput) As Boolean
        Dim mixer = input.Mixer
        If mixer Is Nothing OrElse Not mixer.Remove(input) Then Return False

        mRegistry.InputDetached(input)
        mRegistry.Release(Me)

        Return True
    End Function


    ''' <summary>
    ''' Open the driver's control panel on the running device; a close or a reopen asked meanwhile is done when it
    ''' returns, and a rate changed in it opens the device again.
    ''' </summary>
    ''' <remarks>Host's thread. A modal panel runs a message loop here, which would run the queued work of this thread.</remarks>
    Private Sub ShowControlPanelUnsafe()
        Dim pl = mPlayer
        If Not IsOpen OrElse pl Is Nothing Then Return

        mIsInControlPanel = True

        Try
            mPhysical.AudioInterface.ShowControlPanel(pl)

        Catch ex As Exception
            mRegistry.Log(ex, $"The control panel of '{Description}' cannot be opened")
            InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogAudioError(
                "Cannot open control panel for '{0}': {1}", Description, ex.Message)

        Finally
            mIsInControlPanel = False
        End Try

        If mIsCloseDeferred Then
            CloseUnsafe()
        ElseIf mDeferredReopen IsNot Nothing Then
            Dim cause = mDeferredReopen
            mDeferredReopen = Nothing
            ReopenUnsafe(cause)
        Else
            CheckFormatUnsafe()
        End If
    End Sub


    ''' <summary>
    ''' Check the driver's rate every second while the device is open, for a device Windows does not share (ASIO).
    ''' </summary>
    ''' <remarks>Host's thread.</remarks>
    Private Sub StartFormatCheck()
        If IsShared Then Return

        mFormatTimer = New DispatcherTimer(
            TimeSpan.FromMilliseconds(FormatCheckMilliseconds), DispatcherPriority.Background,
            AddressOf FormatTimerTickHandler, Dispatcher.CurrentDispatcher)
    End Sub


    ''' <summary>
    ''' Open the device again when its driver runs at another rate or channel count than the mix (changed in its control
    ''' panel without a reset request).
    ''' </summary>
    ''' <remarks>Host's thread.</remarks>
    Private Sub CheckFormatUnsafe()
        Dim pl = mPlayer
        If Not IsOpen OrElse pl Is Nothing OrElse mIsInControlPanel Then Return

        Dim format As WaveFormat

        Try
            format = mPhysical.AudioInterface.GetHostFormat(pl)
        Catch ex As Exception
            Return
        End Try

        If IsSameFormat(format, mMixer.WaveFormat) Then Return

        ReopenUnsafe($"The driver of '{Description}' runs at {format.SampleRate} Hz now")
    End Sub


    ''' <summary>
    ''' Whether the two formats have the same rate and channel count.
    ''' </summary>
    Private Shared Function IsSameFormat(format As WaveFormat, other As WaveFormat) As Boolean
        Return format.SampleRate = other.SampleRate AndAlso format.Channels = other.Channels
    End Function


    ''' <summary>
    ''' The device failed while open: end every input with the error and close.
    ''' </summary>
    ''' <remarks>Host's thread.</remarks>
    Private Sub Fail(ex As Exception)
        If Interlocked.CompareExchange(mState, FailedState, OpenState) <> OpenState Then Return

        mRegistry.HostFailed(Me, ex, True)
        EndInputs($"The output device stopped: {ex.Message}")
        CloseUnsafe()
    End Sub


    ''' <summary>
    ''' End every input still in the mix with the reason.
    ''' </summary>
    ''' <remarks>Any thread; the owners hear of it on a pool thread.</remarks>
    Private Sub EndInputs(reason As String)
        Dim mixer = mMixer
        If mixer Is Nothing Then Return

        For Each mixInput In mixer.Inputs
            If Not mixInput.MarkEnded(reason) Then Continue For

            ThreadPool.QueueUserWorkItem(
                Sub(state)
                    If RemoveInput(mixInput) Then
                        mixInput.RaiseEnded()
                    End If
                End Sub)
        Next
    End Sub


    ''' <summary>
    ''' Stop and dispose the device, end the thread.
    ''' </summary>
    ''' <remarks>Host's thread; runs once; while the control panel is open, when it returns.</remarks>
    Private Sub CloseUnsafe()
        If mClosed.IsSet Then Return

        If mIsInControlPanel Then
            mIsCloseDeferred = True
            Return
        End If

        mFormatTimer?.Stop()
        mFormatTimer = Nothing
        ReleaseDevice()
        mRegistry.HostClosed(Me)
        mClosed.Set()
        Dispatcher.CurrentDispatcher.BeginInvokeShutdown(DispatcherPriority.Normal)
    End Sub

#End Region


#Region " ToString "

    Public Overrides Function ToString() As String
        Return $"{DeviceKey}"
    End Function

#End Region

End Class
