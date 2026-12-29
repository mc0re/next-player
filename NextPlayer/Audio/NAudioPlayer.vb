Imports System.ComponentModel
Imports System.IO
Imports System.Threading
Imports System.Windows.Threading
Imports AudioChannelLibrary
Imports AudioPlayerLibrary
Imports Common
Imports NAudio.Wave
Imports Serilog


''' <summary>
''' Player using NAudio.
''' </summary>
''' <remarks>
''' A single player for the given source file and logical audio channel. An output of a hosted device (ASIO) plays
''' through the device's host (<see cref="IOutputDeviceHosts"/>): the file's links on one device form one input of the
''' device's mixer; every other output gets a device player of its own per link.
''' </remarks>
Public NotInheritable Class NAudioPlayer
    Implements IAudioPlayer

#Region " Events "

    Public Event MediaOpened(ByVal sender As Object, ByVal args As EventArgs) Implements IAudioPlayer.MediaOpened

    Public Event MediaFailed(ByVal sender As Object, ByVal args As MediaFailedEventArgs) Implements IAudioPlayer.MediaFailed

    Public Event MediaEnded(sender As Object, args As MediaEndedEventArgs) Implements IAudioPlayer.MediaEnded

#End Region


#Region " Constants "

    ''' <summary>
    ''' The file name of the voice feedback.
    ''' </summary>
    Private Const SynthesizedName As String = "Synthesized"


    ''' <summary>
    ''' How often a pending stop or close checks whether the outputs have faded out (ms).
    ''' </summary>
    Private Const FadeCheckMilliseconds As Integer = 10


    ''' <summary>
    ''' The longest a stop or close waits for the outputs to fade out (ms); an output that is not read any more
    ''' (a device error) never reports it.
    ''' </summary>
    Private Const FadeTimeoutMilliseconds As Integer = 2000

#End Region


#Region " Fields "

    Private WithEvents mAudioConfig As IAudioEnvironmentStorage


    Private mFileName As String


    Private mNofSourceChannels As Integer


    Private mCoefficientFactory As ICoefficientGeneratorFactory


    ''' <summary>
    ''' A list of mini-players, one for each link in the logical channel setup.
    ''' Each such player outputs only into the defined physical channel,
    ''' the other channels are set to 0.
    ''' </summary>
    Private ReadOnly mInfoList As New List(Of AudioPlayerInfo)()


    ''' <summary>
    ''' Whether failures of the outputs are shown in the message list; not for the voice feedback,
    ''' whose messages would be spoken through this player again.
    ''' </summary>
    Private mIsMessageListUsed As Boolean


    ''' <summary>
    ''' Whether <see cref="MediaEnded"/> was raised for the open file.
    ''' </summary>
    Private mIsEndRaised As Boolean


    ''' <summary>
    ''' All playback will be run on this thread.
    ''' </summary>
    Private mThread As Thread


    ''' <summary>
    ''' A dispatcher to access mThread.
    ''' </summary>
    Private WithEvents mDispatcher As Dispatcher


    ''' <summary>
    ''' Reports a failed operation of the player thread once while the same failure repeats.
    ''' </summary>
    Private ReadOnly mErrorFilter As New RepeatedErrorFilter()


    ''' <summary>
    ''' Checks a pending stop or close (<see cref="mAfterFade"/>); runs on the player thread.
    ''' </summary>
    Private WithEvents mFadeTimer As DispatcherTimer


    ''' <summary>
    ''' What follows when every output has faded out (stop the devices, or close); Nothing when nothing is pending.
    ''' </summary>
    Private mAfterFade As Action


    ''' <summary>
    ''' When the pending fade began (<see cref="Environment.TickCount"/>).
    ''' </summary>
    Private mFadeStart As Integer


    ''' <summary>
    ''' Whether the player is closing for good: a later stop or play is ignored.
    ''' </summary>
    Private mIsClosing As Boolean

#End Region


#Region " NaturalDuration read-only property "

    ''' <summary>
    ''' The duration of the open file in ticks; -1 when none is open.
    ''' </summary>
    Private mDurationTicks As Long = -1


    ''' <summary>
    ''' The duration of the open file, taken from its stream; no output is needed for it.
    ''' </summary>
    ''' <remarks>Read on any thread.</remarks>
    Public ReadOnly Property NaturalDuration As Duration Implements IAudioPlayer.NaturalDuration
        Get
            Dim ticks = Interlocked.Read(mDurationTicks)
            Return If(ticks < 0, Duration.Automatic, New Duration(TimeSpan.FromTicks(ticks)))
        End Get
    End Property

#End Region


#Region " Logger read-only property "

    ''' <summary>
    ''' The application log (not the message list); Nothing in tests.
    ''' </summary>
    Private ReadOnly Property Logger As ILogger
        Get
            Return InterfaceMapper.GetImplementation(Of ILogger)(True)
        End Get
    End Property

#End Region


#Region " Channel read-only property "

    Private mLogicalChannelNr As Integer


    Public ReadOnly Property Channel As Integer Implements IAudioPlayer.Channel
        Get
            Return mLogicalChannelNr
        End Get
    End Property

#End Region


#Region " Position property "

    ''' <summary>
    ''' The position last set and not yet applied on the player thread, in ticks; -1 when none.
    ''' </summary>
    Private mPendingPositionTicks As Long = -1


    ''' <summary>
    ''' Gets or sets playback position.
    ''' </summary>
    ''' <remarks>
    ''' The player must be opened for this to have effect. A position set is read back at once, also while the player
    ''' thread has not yet applied it (an open still pending); read on any thread.
    ''' </remarks>
    Public Property Position As TimeSpan Implements IAudioPlayer.Position
        Get
            Dim pending = Interlocked.Read(mPendingPositionTicks)
            If pending >= 0 Then Return TimeSpan.FromTicks(pending)

            Dim info = mInfoList.FirstOrDefault(Function(i) i.Reader IsNot Nothing)
            If info Is Nothing Then Return TimeSpan.Zero

            ' A hosted input moves its readers on the audio thread, at its next read
            Dim seek = If(info.Input?.PendingSeekTicks, -1L)
            Return If(seek >= 0, TimeSpan.FromTicks(seek), info.Reader.CurrentTime)
        End Get
        Set(value As TimeSpan)
            Interlocked.Exchange(mPendingPositionTicks, value.Ticks)
            BeginExecute(Sub() SetPositionUnsafe(value))
        End Set
    End Property


    ''' <summary>
    ''' Move every reader to the position; a later position set meanwhile stays pending.
    ''' </summary>
    Private Sub SetPositionUnsafe(value As TimeSpan)
        For Each info In mInfoList.Where(Function(i) i.Reader IsNot Nothing AndAlso i.Input Is Nothing)
            info.Reader.CurrentTime = value
        Next

        For Each hostedInput In GetInputs()
            hostedInput.Seek(value)
        Next

        Interlocked.CompareExchange(mPendingPositionTicks, -1, value.Ticks)
    End Sub

#End Region


#Region " PlaybackInfo property "

    Private WithEvents mPlaybackInfo As New AudioPlaybackInfo()


    ''' <summary>
    ''' When setting, set all underlying players with the same link.
    ''' </summary>
    Public Property PlaybackInfo As AudioPlaybackInfo Implements IAudioPlayer.PlaybackInfo
        Get
            Return mPlaybackInfo
        End Get
        Set(value As AudioPlaybackInfo)
            mPlaybackInfo = value
            CreateGeneratorFactory()

            Execute(Sub()
                        For Each info In mInfoList.Where(Function(i) i.Provider IsNot Nothing)
                            info.Provider.PlaybackInfo = value
                        Next
                    End Sub)
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    Public Sub New()
        mAudioConfig = InterfaceMapper.GetImplementation(Of IAudioEnvironmentStorage)()

        Using dispatcherReadyEvent As New ManualResetEvent(False)
            mThread = New Thread(
                Sub()
                    mDispatcher = Dispatcher.CurrentDispatcher
                    dispatcherReadyEvent.Set()
                    Dispatcher.Run()
                End Sub
            ) With {
                .Name = "Player thread",
                .IsBackground = True,
                .Priority = ThreadPriority.AboveNormal
            }

            mThread.Start()
            dispatcherReadyEvent.WaitOne()
        End Using
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' An output stopped (its end, Stop or an error); raise MediaEnded when all have stopped.
    ''' </summary>
    ''' <remarks>NAudio raises it on the player thread or on a thread of its own; it is handled on the player thread.</remarks>
    Private Sub PlaybackStoppedHandler(sender As Object, args As StoppedEventArgs)
        Dim pl = CType(sender, IWavePlayer)
        BeginExecute(Sub() OutputStopped(pl, args.Exception))
    End Sub


    ''' <summary>
    ''' A hosted input ended (its end, a stop, or its device failed); raise MediaEnded when all outputs have stopped.
    ''' </summary>
    ''' <remarks>Raised on a pool thread or a host's thread; handled on the player thread.</remarks>
    Private Sub InputEndedHandler(sender As DeviceInput, errorMessage As String)
        BeginExecute(Sub() InputStopped(sender, errorMessage))
    End Sub


    ''' <summary>
    ''' An operation on the player thread failed: report it (once while the same failure repeats, and counted every
    ''' time) and keep the thread, so later calls do not block. What must end the process is left unhandled.
    ''' </summary>
    Private Sub DispatcherUnhandledExceptionHandler(sender As Object, args As DispatcherUnhandledExceptionEventArgs) _
    Handles mDispatcher.UnhandledException
        If RepeatedErrorFilter.IsFatal(args.Exception) Then Return

        args.Handled = True

        InterfaceMapper.GetImplementation(Of IUnexpectedErrorReport)(True)?.Report(args.Exception, NameOf(NAudioPlayer))

        If Not mErrorFilter.IsNew(args.Exception) Then Return

        Logger?.Error(args.Exception, "Operation of the player of {File} failed", mFileName)
        ReportOutputError($"Player of '{IO.Path.GetFileName(mFileName)}' failed: {args.Exception.Message}")
    End Sub


    Private Sub PlaybackInfoChangedHandler(sender As Object, args As PropertyChangedEventArgs) _
    Handles mPlaybackInfo.PropertyChanged
        ' The channel will be set later, so ignore for now
        If Channel = 0 Then Return

        Select Case args.PropertyName
            Case NameOf(AudioPlaybackInfo.CoefficientGenerator)
                Return

            Case NameOf(AudioPlaybackInfo.PanningModel)
                CreateGeneratorFactory()

            Case Else
                CreateGenerator()
        End Select
    End Sub


    Private Sub AudioConfigChangedHandler(sender As Object, args As PropertyChangedEventArgs) _
    Handles mAudioConfig.PropertyChanged
        CreateGeneratorFactory()
    End Sub


    Private Sub FadeTimerTickHandler(sender As Object, args As EventArgs) Handles mFadeTimer.Tick
        RunAfterFadeIfDone()
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Execute the given action on the <see cref="mDispatcher"/> thread some time later.
    ''' </summary>
    Private Sub BeginExecute(act As Action)
        If mDispatcher Is Nothing Then Return
        mDispatcher.BeginInvoke(act)
    End Sub


    ''' <summary>
    ''' Create a new factory when the panning model is changed,
    ''' or the audio environment is changed.
    ''' 
    ''' Also create the actual generator.
    ''' </summary>
    Private Sub CreateGeneratorFactory()
        If mLogicalChannelNr = 0 OrElse mAudioConfig Is Nothing Then Return

        Select Case mPlaybackInfo.PanningModel
            Case PanningModels.Coordinates
                mCoefficientFactory = New PositionCoefficientGeneratorFactory(
                    mLogicalChannelNr, mAudioConfig, mNofSourceChannels)

            Case Else
                mCoefficientFactory = New PanningCoefficientGeneratorFactory(
                    mLogicalChannelNr, mAudioConfig, mNofSourceChannels)
        End Select

        CreateGenerator()
    End Sub


    ''' <summary>
    ''' Update <see cref="AudioPlaybackInfo.CoefficientGenerator"/> with the new generator,
    ''' corresponding to the changes in the playback information.
    ''' </summary>
    Private Sub CreateGenerator()
        mPlaybackInfo.CoefficientGenerator = mCoefficientFactory.Create(mPlaybackInfo)
    End Sub


    ''' <summary>
    ''' Run <paramref name="operation"/> on every output. An output that fails is released and counts as stopped;
    ''' when none is left, the file ends with the error.
    ''' </summary>
    ''' <remarks>Runs on the player thread: a device error must not end the thread.</remarks>
    Private Sub RunOnOutputs(operationName As String, operation As Action(Of IWavePlayer))
        Dim errorMessage As String = Nothing

        For Each info In mInfoList
            If info.Player Is Nothing Then Continue For

            Try
                operation(info.Player)

            Catch ex As Exception
                Logger?.Error(ex, "{Operation} failed on physical channel {PhysicalChannel}", operationName, info.ToString())
                errorMessage = $"{operationName} failed on physical channel '{info}': {ex.Message}"
                ReleaseOutput(info)
                info.HasStopped = True
            End Try
        Next

        If errorMessage Is Nothing Then Return

        If mInfoList.Any(Function(i) Not i.HasStopped) Then
            ReportOutputError(errorMessage)
        Else
            RaiseEndedIfAllStopped(errorMessage)
        End If
    End Sub


    ''' <summary>
    ''' Stop one output and stop listening to it; a failure is logged.
    ''' </summary>
    Private Sub StopOutput(info As AudioPlayerInfo)
        Dim pl = info.Player
        If pl Is Nothing Then Return

        RemoveHandler pl.PlaybackStopped, AddressOf PlaybackStoppedHandler

        Try
            pl.Stop()
        Catch ex As Exception
            Logger?.Error(ex, "Stop failed on physical channel {PhysicalChannel}", info.ToString())
        End Try
    End Sub


    ''' <summary>
    ''' Dispose the player, the provider and the reader of one output, each on its own.
    ''' </summary>
    ''' <remarks>Stop the output first: the player reads from the reader.</remarks>
    Private Sub ReleaseOutput(info As AudioPlayerInfo)
        Dim pl = info.Player

        If pl IsNot Nothing Then
            RemoveHandler pl.PlaybackStopped, AddressOf PlaybackStoppedHandler

            Try
                pl.Dispose()
            Catch ex As Exception
                Logger?.Error(ex, "Dispose failed on physical channel {PhysicalChannel}", info.ToString())
            End Try

            info.Player = Nothing
        End If

        info.Provider?.Detach()
        info.Provider = Nothing

        Try
            info.Reader?.Dispose()
        Catch ex As Exception
            Logger?.Error(ex, "Closing the reader of physical channel {PhysicalChannel} failed", info.ToString())
        End Try

        info.Reader = Nothing
    End Sub


    ''' <summary>
    ''' Show the failure of an output to the operator; the voice feedback only logs it.
    ''' </summary>
    Private Sub ReportOutputError(message As String)
        If mIsMessageListUsed Then
            InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogAudioError("{0}", message)
        Else
            Logger?.Warning("Voice feedback: {Message}", message)
        End If
    End Sub


    ''' <summary>
    ''' Find the output that stopped and raise MediaEnded when it was the last one.
    ''' </summary>
    Private Sub OutputStopped(pl As IWavePlayer, ex As Exception)
        Dim info = mInfoList.FirstOrDefault(Function(i) i.Player Is pl)
        ' Closed or opened again meanwhile
        If info Is Nothing Then Return

        info.HasStopped = True
        RaiseEndedIfAllStopped(ex?.Message)
    End Sub


    ''' <summary>
    ''' Mark the outputs of the input stopped and raise MediaEnded when they were the last ones.
    ''' </summary>
    Private Sub InputStopped(input As DeviceInput, errorMessage As String)
        Dim infos = mInfoList.Where(Function(i) i.Input Is input).ToList()
        ' Closed or opened again meanwhile
        If infos.Count = 0 Then Return

        For Each info In infos
            info.HasStopped = True
        Next

        RaiseEndedIfAllStopped(errorMessage)
    End Sub


    ''' <summary>
    ''' The hosted inputs of the open file, one per device.
    ''' </summary>
    Private Function GetInputs() As List(Of DeviceInput)
        Return mInfoList.Where(Function(i) i.Input IsNot Nothing).Select(Function(i) i.Input).Distinct().ToList()
    End Function


    ''' <summary>
    ''' Take the input out of its device's mix and stop listening to it; its readers may be disposed afterwards.
    ''' </summary>
    Private Sub DetachInput(input As DeviceInput)
        RemoveHandler input.Ended, AddressOf InputEndedHandler
        input.Host?.Detach(input)
    End Sub


    ''' <summary>
    ''' Start or resume every output: the providers of the own players fade in, the hosted inputs play.
    ''' </summary>
    Private Sub PlayOutputs()
        For Each info In mInfoList.Where(Function(i) i.Input Is Nothing)
            info.Provider?.Resume()
        Next

        For Each hostedInput In GetInputs()
            hostedInput.Play()
        Next

        RunOnOutputs(NameOf(Play), Sub(pl) pl.Play())
    End Sub


    Private Sub RaiseEndedIfAllStopped(errorMessage As String)
        If mIsEndRaised OrElse mInfoList.Any(Function(i) Not i.HasStopped) Then Return

        mIsEndRaised = True
        RaiseEvent MediaEnded(Me, New MediaEndedEventArgs With {.FileName = mFileName, .ErrorMessage = errorMessage})
    End Sub


    ''' <summary>
    ''' Fade every output to silence, then run <paramref name="action"/>: at once when nothing sounds, else when every
    ''' output has faded out (<see cref="VolumeProvider.IsFadedOut"/>) or after <see cref="FadeTimeoutMilliseconds"/>.
    ''' </summary>
    ''' <param name="isClose">Whether the action closes the player; it then replaces any pending stop for good.</param>
    ''' <remarks>Runs on the player thread; the devices keep running until the action.</remarks>
    Private Sub FadeOutThen(action As Action, isClose As Boolean)
        If mIsClosing Then Return

        mIsClosing = isClose
        mAfterFade = action
        mFadeStart = Environment.TickCount

        For Each info In mInfoList.Where(Function(i) i.Input Is Nothing)
            info.Provider?.Pause()
        Next

        ' A hosted input fades out and then leaves its device's mix
        For Each hostedInput In GetInputs()
            hostedInput.Stop()
        Next

        If mFadeTimer Is Nothing Then
            mFadeTimer = New DispatcherTimer(DispatcherPriority.Normal, mDispatcher) With {
                .Interval = TimeSpan.FromMilliseconds(FadeCheckMilliseconds)
            }
        End If

        mFadeTimer.Start()
        RunAfterFadeIfDone()
    End Sub


    ''' <summary>
    ''' Run the pending action of <see cref="FadeOutThen"/> once no output sounds any more.
    ''' </summary>
    Private Sub RunAfterFadeIfDone()
        Dim action = mAfterFade
        If action Is Nothing Then Return

        Dim isTimedOut = Environment.TickCount - mFadeStart > FadeTimeoutMilliseconds
        If Not isTimedOut AndAlso Not mInfoList.All(AddressOf IsSilent) Then Return

        CancelFade()
        action.Invoke()
    End Sub


    ''' <summary>
    ''' Forget a pending stop or close.
    ''' </summary>
    Private Sub CancelFade()
        mAfterFade = Nothing
        mFadeTimer?.Stop()
    End Sub


    ''' <summary>
    ''' Whether nothing of the output can still be heard.
    ''' </summary>
    Private Shared Function IsSilent(info As AudioPlayerInfo) As Boolean
        If info.Input IsNot Nothing Then
            Return info.HasStopped OrElse info.Input.IsEnded OrElse Not info.Input.IsStarted
        End If

        Return info.Player Is Nothing OrElse info.HasStopped OrElse info.Provider Is Nothing OrElse
            info.Provider.IsFadedOut
    End Function


    ''' <summary>
    ''' End the player thread; the dispatcher accepts no more calls.
    ''' </summary>
    Private Sub ShutdownThread()
        Dim disp = mDispatcher
        mDispatcher = Nothing
        mThread = Nothing
        disp?.InvokeShutdown()
    End Sub

#End Region


#Region " Data API "

    Public Sub Open(fileName As String, channelNo As Integer) Implements IAudioPlayer.Open
        BeginExecute(Sub() OpenUnsafe(fileName, channelNo))
    End Sub


    Public Sub Close() Implements IAudioPlayer.Close
        BeginExecute(Sub() CloseUnsafe(False))
    End Sub


    Public Sub PlayAndForget(strm As Stream, channelNo As Integer) Implements IVoicePlayer.PlayAndForget
        BeginExecute(Sub() PlayUnsafe(strm, channelNo))
    End Sub


    ''' <summary>
    ''' Execute the given action on the <see cref="mDispatcher"/> thread and wait for it to finish.
    ''' </summary>
    ''' <remarks>
    ''' Returns at once when the player thread has ended; an action the closing player drops is not run. A failing
    ''' action is logged (once while the same failure repeats) and counted every time.
    ''' </remarks>
    Public Sub Execute(action As Action) Implements IAudioPlayer.Execute
        Dim disp = mDispatcher
        Dim playerThread = mThread
        If disp Is Nothing OrElse playerThread Is Nothing OrElse Not playerThread.IsAlive Then Return

        Try
            disp.Invoke(action)

        Catch ex As OperationCanceledException When disp.HasShutdownStarted
            ' The player closed while the action waited (a stop fades out first): there is nothing left to act on

        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            InterfaceMapper.GetImplementation(Of IUnexpectedErrorReport)(True)?.Report(ex, NameOf(NAudioPlayer))

            If mErrorFilter.IsNew(ex) Then
                Logger?.Error(ex, "Operation of the player of {File} failed", mFileName)
            End If
        End Try
    End Sub

#End Region


#Region " Data methods "

    ''' <summary>
    ''' Open the given file as audio file.
    ''' </summary>
    ''' <param name="channelNo">The logical channel; 0 reads the duration only and opens no output</param>
    Private Sub OpenUnsafe(fileName As String, channelNo As Integer)
        CloseUnsafe(False)
        Dim streamProvider = InterfaceMapper.GetImplementation(Of IInputStreamProvider)()

        Try
            Dim fileDuration As TimeSpan

            Using f = streamProvider.CreateStream(fileName)
                mNofSourceChannels = f.WaveFormat.Channels
                fileDuration = f.TotalTime
            End Using

            mFileName = fileName
            mIsMessageListUsed = True

            If channelNo > 0 Then
                ' The environment may have changed since this player was created
                mAudioConfig = InterfaceMapper.GetImplementation(Of IAudioEnvironmentStorage)()
                mLogicalChannelNr = channelNo
                CreateGeneratorFactory()
                CollectLinks(Function() streamProvider.CreateStream(fileName))
            End If

            Interlocked.Exchange(mDurationTicks, fileDuration.Ticks)
            RaiseEvent MediaOpened(Me, EventArgs.Empty)

        Catch ex As Exception
            CloseUnsafe(False)
            RaiseEvent MediaFailed(Me, New MediaFailedEventArgs With {.FileName = fileName, .Reason = ex.Message})
        End Try
    End Sub


    ''' <summary>
    ''' Close the currently opened file: stop and release every output.
    ''' If <paramref name="dispose"/>, also stop listening to the settings and end the player thread.
    ''' </summary>
    ''' <param name="dispose">Whether to dispose the player and other resources.</param>
    ''' <remarks>Runs on the player thread; a failing output keeps neither the others nor the shutdown.</remarks>
    Private Sub CloseUnsafe(dispose As Boolean)
        CancelFade()

        Try
            ' Every output stops before any reader is disposed
            For Each info In mInfoList
                StopOutput(info)
            Next

            For Each hostedInput In GetInputs()
                DetachInput(hostedInput)
            Next

            For Each info In mInfoList
                ReleaseOutput(info)
            Next

            mInfoList.Clear()
            mIsEndRaised = False
            mFileName = Nothing
            Interlocked.Exchange(mDurationTicks, -1)

            If dispose Then
                mAudioConfig = Nothing
            End If

        Finally
            If dispose Then
                ShutdownThread()
            End If
        End Try
    End Sub


    ''' <summary>
    ''' Play the given voice feedback; the stream is read here and disposed.
    ''' </summary>
    ''' <remarks>A phrase still playing is stopped.</remarks>
    Private Sub PlayUnsafe(strm As Stream, channelNo As Integer)
        CloseUnsafe(False)

        Try
            ' Each output reads a stream of its own
            Dim data As Byte()

            Using strm
                Using copy As New MemoryStream()
                    strm.CopyTo(copy)
                    data = copy.ToArray()
                End Using
            End Using

            mAudioConfig = InterfaceMapper.GetImplementation(Of IAudioEnvironmentStorage)()
            mLogicalChannelNr = If(channelNo = 0, 1, channelNo)
            mNofSourceChannels = 1
            mFileName = SynthesizedName
            mIsMessageListUsed = False
            CreateGeneratorFactory()

            ' The WaveFormat must match the generated one in SpeechSynthesizerControl
            CollectLinks(Function() New RawSourceWaveStream(New MemoryStream(data, False), New WaveFormat(44100, 16, 1)))
            PlayOutputs()

            RaiseEvent MediaOpened(Me, EventArgs.Empty)

        Catch ex As Exception
            Logger?.Warning(ex, "Voice feedback cannot be played")
            CloseUnsafe(False)
            RaiseEvent MediaFailed(Me, New MediaFailedEventArgs With {.FileName = SynthesizedName, .Reason = ex.Message})
        End Try
    End Sub


    ''' <summary>
    ''' Collect all assigned links and connected physical channels.
    ''' For each physical channel create a player with a shared mPlaybackInfo.
    ''' </summary>
    ''' <param name="generateStreamFn">
    ''' A function to generate a <see cref="WaveStream"/> for each linked physical channel.
    ''' </param>
    ''' <remarks>
    ''' Every open creates new players: WASAPI and ASIO outputs accept one Init only. The links on a hosted device go
    ''' into one input of its host, which the open waits for.
    ''' An output that cannot be opened is left out with a message; when none is left, the open fails.
    ''' </remarks>
    Private Sub CollectLinks(generateStreamFn As Func(Of WaveStream))
        Dim hosts = InterfaceMapper.GetImplementation(Of IOutputDeviceHosts)(True)
        Dim hostedLinks As New List(Of LinkResult(Of AudioChannelLink, AudioPhysicalChannel))()

        For Each chOutput In mAudioConfig.GetLinks(mLogicalChannelNr)
            If hosts IsNot Nothing AndAlso hosts.IsHosted(chOutput.Physical.AudioInterface) Then
                hostedLinks.Add(chOutput)
                Continue For
            End If

            Dim info = CreateOutput(chOutput, generateStreamFn)

            If info IsNot Nothing Then
                mInfoList.Add(info)
            End If
        Next

        ' All links of the file on one device in one input: its channels start in the same read
        For Each device In hostedLinks.GroupBy(Function(l) l.Physical.AudioInterface.GetDeviceKey())
            AddInput(hosts, device.ToList(), generateStreamFn)
        Next

        If mInfoList.IsEmpty() Then
            Throw New InvalidOperationException(
                $"Logical channel {mLogicalChannelNr} has no physical channel that can be opened.")
        End If
    End Sub


    ''' <summary>
    ''' Create the player, the reader and the provider of one link.
    ''' </summary>
    ''' <returns>Nothing if the output cannot be opened</returns>
    Private Function CreateOutput(
        chOutput As LinkResult(Of AudioChannelLink, AudioPhysicalChannel), generateStreamFn As Func(Of WaveStream)
    ) As AudioPlayerInfo
        Dim ph = chOutput.Physical
        Dim info As New AudioPlayerInfo With {.Channel = ph, .Link = chOutput.Link}

        Try
            info.Player = ph.AudioInterface.CreatePlayer()

            If info.Player Is Nothing Then
                ReportOutputError($"Physical channel '{ph.Description}' is not available.")
                Return Nothing
            End If

            info.Reader = generateStreamFn.Invoke()
            info.Provider = New VolumeProvider(
                info.Reader.ToSampleProvider(), mPlaybackInfo, ph, chOutput.Link, mIsMessageListUsed)
            info.Player.Init(info.Provider)
            AddHandler info.Player.PlaybackStopped, AddressOf PlaybackStoppedHandler

            Return info

        Catch ex As Exception
            Logger?.Error(ex, "Physical channel {PhysicalChannel} cannot be opened", ph.Description)
            ReportOutputError($"Physical channel '{ph.Description}' cannot be opened: {ex.Message}")
            ReleaseOutput(info)
            Return Nothing
        End Try
    End Function


    ''' <summary>
    ''' Create the input of the file on the host of one device: a reader and a provider per link.
    ''' </summary>
    ''' <param name="links">The file's links on the device</param>
    ''' <remarks>Waits for the device to open. A device that cannot be opened is left out with a message per link.</remarks>
    Private Sub AddInput(
        hosts As IOutputDeviceHosts, links As List(Of LinkResult(Of AudioChannelLink, AudioPhysicalChannel)),
        generateStreamFn As Func(Of WaveStream)
    )
        Dim host As OutputDeviceHost

        Try
            host = hosts.Acquire(links(0).Physical)

        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            Logger?.Error(ex, "The device of physical channel {PhysicalChannel} cannot be opened", links(0).Physical.Description)

            For Each lnk In links
                ReportOutputError($"Physical channel '{lnk.Physical.Description}' cannot be opened: {ex.Message}")
            Next

            Return
        End Try

        Dim input As New DeviceInput(host.WaveFormat, Path.GetFileName(mFileName))
        Dim infos As New List(Of AudioPlayerInfo)()

        Try
            For Each lnk In links
                Dim info As New AudioPlayerInfo With {.Channel = lnk.Physical, .Link = lnk.Link, .Input = input}
                infos.Add(info)
                info.Reader = generateStreamFn.Invoke()
                info.Provider = input.AddLink(info.Reader, mPlaybackInfo, lnk.Physical, lnk.Link, mIsMessageListUsed)
            Next

            AddHandler input.Ended, AddressOf InputEndedHandler
            host.Attach(input)
            mInfoList.AddRange(infos)

        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            RemoveHandler input.Ended, AddressOf InputEndedHandler

            If input.Host Is Nothing Then
                hosts.Release(host)
            Else
                host.Detach(input)
            End If

            Logger?.Error(ex, "The input on the device of {PhysicalChannel} cannot be created", links(0).Physical.Description)

            For Each info In infos
                ReleaseOutput(info)
                ReportOutputError($"Physical channel '{info}' cannot be opened: {ex.Message}")
            Next
        End Try
    End Sub

#End Region


#Region " Playback API "

    ''' <summary>
    ''' Start playback, or resume it after <see cref="Pause"/>: the outputs fade in where they were held.
    ''' </summary>
    Public Sub Play() Implements IAudioPlayer.Play
        BeginExecute(
            Sub()
                If mIsClosing Then Return

                CancelFade()
                PlayOutputs()
            End Sub)
    End Sub


    ''' <summary>
    ''' Pause playback: every output fades to silence and keeps running (a device paused or resumed in the middle of
    ''' a wave clicks); the position stays where the fade ended.
    ''' </summary>
    Public Sub Pause() Implements IAudioPlayer.Pause
        BeginExecute(
            Sub()
                For Each info In mInfoList.Where(Function(i) i.Input Is Nothing)
                    info.Provider?.Pause()
                Next

                For Each hostedInput In GetInputs()
                    hostedInput.Pause()
                Next
            End Sub)
    End Sub


    ''' <summary>
    ''' Stop playback: the outputs fade out, then the devices stop.
    ''' </summary>
    Public Sub [Stop]() Implements IAudioPlayer.Stop
        BeginExecute(Sub() FadeOutThen(Sub() RunOnOutputs(NameOf([Stop]), Sub(pl) pl.Stop()), False))
    End Sub

#End Region


#Region " IDisposable implementation "

    ''' <summary>
    ''' Close the player and end its thread.
    ''' </summary>
    ''' <remarks>
    ''' Outputs that still sound fade out first: then the close happens later on the player thread, and this returns
    ''' at once.
    ''' </remarks>
    Public Sub Dispose() Implements IDisposable.Dispose
        Execute(Sub() FadeOutThen(Sub() CloseUnsafe(True), True))
    End Sub

#End Region

End Class
