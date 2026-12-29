Imports System.Threading
Imports System.Windows.Threading
Imports NAudio.Wave


''' <summary>
''' Holds one output device open with one stream (<see cref="DeviceMixer"/>) that every sound on the device plays
''' through (<see cref="DeviceInput"/>). Between sounds the device plays silence.
''' </summary>
''' <remarks>
''' Created and closed by <see cref="OutputDeviceHosts"/>. The device is opened, played, stopped and closed on the
''' host's own thread (STA, as ASIO drivers need), never on the UI or the audio thread; NAudio reports a stop there.
''' <see cref="Attach"/> and <see cref="Detach"/> run on any thread. A device error or an ASIO reset request ends every
''' input with the error and closes the host; the next sound opens a new one.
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


    Private WithEvents mMixer As DeviceMixer


    Private mState As Integer = OpeningState


    Private mOpenError As Exception


    Private ReadOnly mOpened As New ManualResetEventSlim(False)


    Private ReadOnly mClosed As New ManualResetEventSlim(False)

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
        mDispatcher?.BeginInvoke(
            New Action(Sub() Fail(New InvalidOperationException("The ASIO driver asked to be reset (its settings changed)."))))
    End Sub


    ''' <summary>
    ''' The input has played out or faded out: detach it and tell its owner.
    ''' </summary>
    ''' <remarks>Pool thread.</remarks>
    Private Sub InputEndedHandler(sender As DeviceMixer, input As DeviceInput) Handles mMixer.InputEnded
        Detach(input)
        input.RaiseEnded()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Add a built input to the device's mix; it takes over the claim of <see cref="OutputDeviceHosts.Acquire"/>.
    ''' </summary>
    ''' <remarks>Any thread. The input sounds once it is played (<see cref="DeviceInput.Play"/>).</remarks>
    Public Sub Attach(input As DeviceInput)
        If input Is Nothing Then Throw New ArgumentNullException(NameOf(input))
        If Not IsOpen Then Throw New InvalidOperationException($"The output device of '{Description}' is not open.")

        input.Prepare(mMixer.MaxReadFrames)
        input.Host = Me
        mMixer.Add(input)

        ' The device may have failed meanwhile: then nothing reads or ends the input
        If Not IsOpen AndAlso input.MarkEnded("The output device was closed.") Then
            Detach(input)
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

        If mMixer.Remove(input) Then
            mRegistry.Release(Me)
        End If
    End Sub

#End Region


#Region " Friend API "

    ''' <summary>
    ''' Wait until the device is open.
    ''' </summary>
    ''' <exception cref="InvalidOperationException">It cannot be opened, or did not open in time.</exception>
    ''' <remarks>Any thread but the host's.</remarks>
    Friend Sub WaitOpen(timeoutMilliseconds As Integer)
        If Not mOpened.Wait(timeoutMilliseconds) Then
            Throw New InvalidOperationException($"The output device did not open within {timeoutMilliseconds} ms.")
        End If

        If IsOpen Then Return

        Dim ex = mOpenError
        Throw New InvalidOperationException(If(ex?.Message, "The output device was closed."), ex)
    End Sub


    ''' <summary>
    ''' Wait until the device is closed.
    ''' </summary>
    Friend Function WaitClosed(timeoutMilliseconds As Integer) As Boolean
        Return mClosed.Wait(timeoutMilliseconds)
    End Function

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

            Dim output = mPhysical.AudioInterface
            mPlayer = output.CreatePlayer()

            If mPlayer Is Nothing Then
                Throw New InvalidOperationException($"The output device of '{Description}' is not available.")
            End If

            mMixer = New DeviceMixer(output.GetHostFormat(mPlayer), mPhysical)
            mPlayer.Init(mMixer)
            AddHandler mPlayer.PlaybackStopped, AddressOf PlaybackStoppedHandler

            Dim asio = TryCast(mPlayer, AsioOut)

            If asio IsNot Nothing Then
                AddHandler asio.DriverResetRequest, AddressOf DriverResetRequestHandler
            End If

            mPlayer.Play()

            If Interlocked.CompareExchange(mState, OpenState, OpeningState) = OpeningState Then
                mRegistry.HostOpened(Me)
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
                    Detach(mixInput)
                    mixInput.RaiseEnded()
                End Sub)
        Next
    End Sub


    ''' <summary>
    ''' Stop and dispose the device, end the thread.
    ''' </summary>
    ''' <remarks>Host's thread; runs once.</remarks>
    Private Sub CloseUnsafe()
        If mClosed.IsSet Then Return

        Dim pl = mPlayer
        mPlayer = Nothing

        If pl IsNot Nothing Then
            RemoveHandler pl.PlaybackStopped, AddressOf PlaybackStoppedHandler

            Dim asio = TryCast(pl, AsioOut)

            If asio IsNot Nothing Then
                RemoveHandler asio.DriverResetRequest, AddressOf DriverResetRequestHandler
            End If

            Try
                pl.Stop()
            Catch ex As Exception
                mRegistry.LogError(ex, $"Stopping the output device of '{Description}' failed")
            End Try

            Try
                pl.Dispose()
            Catch ex As Exception
                mRegistry.LogError(ex, $"Closing the output device of '{Description}' failed")
            End Try
        End If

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
