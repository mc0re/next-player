Imports System.Collections.Concurrent
Imports System.Collections.Specialized
Imports System.ComponentModel
Imports System.Threading
Imports AudioPlayerLibrary
Imports Common
Imports Serilog


''' <summary>
''' Offload the UI with audio playback management.
''' The library calls run on one worker, one at a time and in the order they were given; events come back on the
''' creator's thread.
''' </summary>
''' <remarks>
''' The UI thread never calls the library: the status properties return what the worker stored after its last
''' operation. A failed operation is logged and shown in the message list; the next one runs as usual.
''' </remarks>
Public Class AudioManager
    Implements IAudioManager, IDisposable

#Region " Events "

#Region " PlaybackStarted event "

    ''' <summary>
    ''' Playback of a new item has started.
    ''' This event is triggered on the creator's thread.
    ''' </summary>
    Public Event PlaybackStarted(sender As IAudioManager, action As IPlayerAction) Implements IAudioManager.PlaybackStarted


    Private Sub RaisePlaybackStarted(action As IPlayerAction)
        mCallbackSc.Post(Sub() RaiseEvent PlaybackStarted(Me, action), Nothing)
    End Sub

#End Region


#Region " PlaybackEnded event "

    ''' <summary>
    ''' Playback of an item has ended or was stopped.
    ''' This event is triggered on the creator's thread.
    ''' </summary>
    Public Event PlaybackEnded(sender As IAudioManager, action As IPlayerAction) Implements IAudioManager.PlaybackEnded


    Private Sub RaisePlaybackEnded(action As IPlayerAction)
        mCallbackSc.Post(Sub() RaiseEvent PlaybackEnded(Me, action), Nothing)
    End Sub

#End Region


#Region " StateChanged event "

    ''' <summary>
    ''' Playlist state is changed.
    ''' This event is triggered on the creator's thread.
    ''' </summary>
    Public Event StateChanged(sender As IAudioManager, state As PlaylistState) Implements IAudioManager.StateChanged


    Private Sub RaiseStateChanged(state As PlaylistState)
        mCallbackSc.Post(Sub() RaiseEvent StateChanged(Me, state), Nothing)
    End Sub

#End Region


#Region " PlaybackTimeChanged event "

    ''' <summary>
    ''' Playlist time is changed.
    ''' This event is triggered on the creator's thread.
    ''' </summary>
    Public Event PlaybackTimeChanged(sender As IAudioManager, time As TimeSpan) Implements IAudioManager.PlaybackTimeChanged


    Private Sub RaisePlaybackTimeChanged(time As TimeSpan)
        mCallbackSc.Post(Sub() RaiseEvent PlaybackTimeChanged(Me, time), Nothing)
    End Sub

#End Region

#End Region


#Region " Constants "

    Private Const ActiveFlag = 1


    Private Const PlayingFlag = 2


    Private Const PausedFlag = 4


    Private Const SoundingFlag = 8

#End Region


#Region " Fields "

    ''' <summary>
    ''' Which thread to use for events.
    ''' </summary>
    Private ReadOnly mCallbackSc As SynchronizationContext


    ''' <summary>
    ''' The worker: runs the library operations in the order they were given.
    ''' </summary>
    Private ReadOnly mQueue As IOperationQueue


    ''' <summary>
    ''' A set of methods to operate on the playlist.
    ''' </summary>
    Private ReadOnly mAudioLib As AudioPlaybackLibrary


    ''' <summary>
    ''' A list of all actions to be played. Used for change notifications.
    ''' </summary>
    ''' <remarks>
    ''' The action list actually belongs to the UI thread.
    ''' We can only read item properties, and cannot modify.
    ''' </remarks>
    Private WithEvents mActionList As PlayerActionCollection


    ''' <summary>
    ''' 1 while a call to <see cref="TakePlaylistSnapshot"/> is posted and has not yet run.
    ''' </summary>
    Private mIsSnapshotPosted As Integer


    ''' <summary>
    ''' The status flags (<see cref="ActiveFlag"/>, ...) the worker stored after its last operation.
    ''' </summary>
    Private mStatusFlags As Integer


    ''' <summary>
    ''' The playlist state the worker stored after its last operation; never changed once stored.
    ''' </summary>
    Private mState As PlaylistState


    ''' <summary>
    ''' 1 once <see cref="Dispose"/> has run.
    ''' </summary>
    Private mIsDisposed As Integer


    ''' <summary>
    ''' How often the progress is updated during playback.
    ''' </summary>
    Private WithEvents mTickSource As ITickSource


    ''' <summary>
    ''' The ticks not yet given to the library; a tick operation is queued when the first one comes.
    ''' </summary>
    Private mPendingTicks As Integer


    ''' <summary>
    ''' The time of <see cref="mTickSource"/> at the last tick operation, or when the playlist clock last started [ms].
    ''' </summary>
    ''' <remarks>Worker only.</remarks>
    Private mLastTickTime As Double


    ''' <summary>
    ''' The number of the last run of each producer the worker has started (1 for the first start).
    ''' </summary>
    Private ReadOnly mIssuedRuns As New ConcurrentDictionary(Of IPlayerAction, Integer)()


    ''' <summary>
    ''' The number of the run of each producer the creator's thread has started last: an end belongs to that run.
    ''' </summary>
    Private ReadOnly mAppliedRuns As New ConcurrentDictionary(Of IPlayerAction, Integer)()


    ''' <summary>
    ''' Reports a failed operation once while the same failure repeats.
    ''' </summary>
    Private ReadOnly mErrorFilter As New RepeatedErrorFilter()


    ''' <summary>
    ''' The text and slide actions started or resumed that may end by themselves, with the handler that reports the end.
    ''' </summary>
    ''' <remarks>Changed on the creator's thread and on the thread that ends a cue.</remarks>
    Private ReadOnly mCueWatches As New ConcurrentDictionary(Of IPlayerAction, PropertyChangedEventHandler)()


    ''' <summary>
    ''' The number of the start of each text and slide action the creator's thread has started last: a resume and an
    ''' end belong to that start.
    ''' </summary>
    ''' <remarks>Creator's thread only.</remarks>
    Private ReadOnly mCueStarts As New Dictionary(Of IPlayerAction, Integer)()

#End Region


#Region " Logger read-only property "

    Private mLogger As ILogger


    Private ReadOnly Property Logger As ILogger
        Get
            If mLogger Is Nothing Then
                mLogger = InterfaceMapper.GetImplementation(Of ILogger)(True)
            End If

            Return mLogger
        End Get
    End Property

#End Region


#Region " IAudioManager properties "

    ''' <summary>
    ''' Whether any sound is being played or expected to be played (on pause).
    ''' </summary>
    ''' <remarks>Any thread: the status after the last operation that has run.</remarks>
    Public ReadOnly Property IsActive As Boolean Implements IAudioManager.IsActive
        Get
            Return (Volatile.Read(mStatusFlags) And ActiveFlag) <> 0
        End Get
    End Property


    ''' <summary>
    ''' Whether any action is being played.
    ''' </summary>
    ''' <remarks>Any thread: the status after the last operation that has run.</remarks>
    Public ReadOnly Property IsPlaying As Boolean Implements IAudioManager.IsPlaying
        Get
            Return (Volatile.Read(mStatusFlags) And PlayingFlag) <> 0
        End Get
    End Property


    ''' <summary>
    ''' Whether a sound producer plays: something is heard (a text or slide cue does not count).
    ''' </summary>
    ''' <remarks>Any thread: the status after the last operation that has run.</remarks>
    Public ReadOnly Property IsSounding As Boolean Implements IAudioManager.IsSounding
        Get
            Return (Volatile.Read(mStatusFlags) And SoundingFlag) <> 0
        End Get
    End Property


    ''' <summary>
    ''' Whether the playback is temporarily stalled.
    ''' </summary>
    ''' <remarks>Any thread: the status after the last operation that has run.</remarks>
    Public ReadOnly Property IsManuallyPaused As Boolean Implements IAudioManager.IsManuallyPaused
        Get
            Return (Volatile.Read(mStatusFlags) And PausedFlag) <> 0
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <param name="playbackTick">The time between two progress updates [ms]</param>
    Public Sub New(playbackTick As Integer, actionList As PlayerActionCollection)
        Me.New(actionList, New OperationQueue("Playback operations"), New TimerTickSource(playbackTick))
    End Sub


    ''' <summary>
    ''' Run the library operations on <paramref name="queue"/>, update the progress on every tick of
    ''' <paramref name="tickSource"/>.
    ''' </summary>
    ''' <remarks>The events are raised on the synchronization context current here.</remarks>
    Public Sub New(actionList As PlayerActionCollection, queue As IOperationQueue, tickSource As ITickSource)
        mCallbackSc = SynchronizationContext.Current
        mAudioLib = New AudioPlaybackLibrary() With {.TickInterval = tickSource.Interval}
        mQueue = queue
        mTickSource = tickSource
        mActionList = actionList
        StoreStatus()
    End Sub


    ''' <summary>
    ''' Stop the progress ticks and the worker: operations already given still run, later ones are ignored.
    ''' </summary>
    ''' <remarks>Does not wait for the worker.</remarks>
    Public Sub Dispose() Implements IDisposable.Dispose
        If Interlocked.Exchange(mIsDisposed, 1) = 1 Then Return

        mTickSource.Dispose()
        mQueue.Dispose()
    End Sub

#End Region


#Region " IAudioManager API "

    ''' <summary>
    ''' Set a new playlist to operate on. Resets the status.
    ''' </summary>
    ''' <remarks>Call it on the UI thread: the list and the values of its items are copied here.</remarks>
    Public Sub SetPlaylist(actionList As PlayerActionCollection) Implements IAudioManager.SetPlaylist
        mActionList = actionList
        Dim snapshot = PlaylistSnapshot.Take(actionList.Items.Cast(Of IPlayerAction)())

        ' The items of the old list are stopped by the reset: forget their runs and watches
        For Each act In mCueWatches.Keys.ToList()
            UnwatchCue(act)
        Next

        mCueStarts.Clear()
        mAppliedRuns.Clear()

        StartOperation(Sub()
                           mIssuedRuns.Clear()
                           ProcessActions(mAudioLib.SetPlaylist(snapshot), False)
                           ReportState()
                       End Sub)
    End Sub


    ''' <summary>
    ''' Reset the current playlist and all triggers.
    ''' </summary>
    Public Sub Reset() Implements IAudioManager.Reset
        StopProgressTimer()

        StartOperation(Sub()
                           ' An operation given before may have started the timer again
                           StopProgressTimer()
                           ProcessActions(mAudioLib.Reset(), False)
                           ReportState()
                           RaisePlaybackTimeChanged(TimeSpan.Zero)
                       End Sub)
    End Sub


    ''' <inheritdoc/>
    Public Sub StartWaiting() Implements IAudioManager.StartWaiting
        StartOperation(Sub()
                           ProcessActions(mAudioLib.Play(Nothing, ExecutionTypes.MainStopAll))
                           ReportState()
                       End Sub)
    End Sub


    ''' <inheritdoc/>
    ''' <remarks>
    ''' Call it on the UI thread: an edit not yet given to the library is given first, so the start sees the list as
    ''' the operator does (a deleted item is not started); the "play from here" mark is read here.
    ''' </remarks>
    Public Sub Play(
        item As IPlayerAction, interrupt As ExecutionTypes, command As ManualStarts) Implements IAudioManager.Play
        FlushPlaylistSnapshot()
        Dim mark = TryCast(item, ISoundProducer)?.UsablePlayFromPosition

        StartOperation(Sub()
                           ProcessActions(mAudioLib.Play(item, interrupt, command, mark))
                           ReportState()
                       End Sub)
    End Sub


    ''' <inheritdoc/>
    ''' <remarks>
    ''' The start is given as a new operation once the creator's thread has stopped the item: operations given in
    ''' between run before it. Call it on the UI thread: an edit not yet given to the library is given first.
    ''' </remarks>
    Public Sub Restart(
        item As IPlayerAction, interrupt As ExecutionTypes, command As ManualStarts) Implements IAudioManager.Restart
        FlushPlaylistSnapshot()
        StartOperation(Sub()
                           ' Must stop the playback to calculate the correct time
                           ProcessActions(mAudioLib.StopSingle(item), postAction:=Sub() Play(item, interrupt, command))
                       End Sub)
    End Sub


    ''' <inheritdoc/>
    ''' <remarks>Call it on the UI thread: an edit not yet given to the library is given first.</remarks>
    Public Sub SetNextAction(item As IPlayerAction) Implements IAudioManager.SetNextAction
        FlushPlaylistSnapshot()
        StartOperation(Sub()
                           mAudioLib.SetNextAction(item)
                           ReportState()
                       End Sub)
    End Sub


    ''' <inheritdoc/>
    Public Sub StopSingle(item As IPlayerAction) Implements IAudioManager.StopSingle
        StartOperation(Sub()
                           ProcessActions(mAudioLib.StopSingle(item))
                           ReportState()
                       End Sub)
    End Sub


    ''' <inheritdoc/>
    ''' <remarks>
    ''' The playlist clock stands until <see cref="ResumeAll"/>, also while a parallel started meanwhile plays.
    ''' </remarks>
    Public Sub PauseAll() Implements IAudioManager.PauseAll
        StartOperation(Sub()
                           ProcessActions(mAudioLib.PauseAll())
                           ReportState()
                       End Sub)
    End Sub


    ''' <inheritdoc/>
    ''' <remarks>Does nothing when the playback is not paused (a second "Resume" given before the first has run).</remarks>
    Public Sub ResumeAll() Implements IAudioManager.ResumeAll
        StartOperation(Sub()
                           ProcessActions(mAudioLib.ResumeAll())
                           ReportState()
                       End Sub)
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' A change that can move triggers or the structure: let the library reconcile once the edit has finished.
    ''' </summary>
    ''' <remarks>
    ''' Runs on the thread that changed the list, usually the UI thread. A move is a removal and an insertion,
    ''' a removal does not say what was removed, and one edit can change several properties; so the library is never
    ''' called from here, but once per burst of changes (<see cref="TakePlaylistSnapshot"/> is posted).
    ''' </remarks>
    Private Sub ActionListChangedHandler(sender As Object, args As NotifyCollectionChangedEventArgs) Handles mActionList.CollectionChanged
        Dim pargs = CType(args, PlayerNotifyCollectionChangedEventArgs)
        If Not PlayerActionCollection.CanAffectTriggers(pargs) AndAlso
           Not PlayerActionCollection.CanAffectStructure(pargs) Then Return
        If Interlocked.Exchange(mIsSnapshotPosted, 1) = 1 Then Return

        mCallbackSc.Post(Sub(s) TakePlaylistSnapshot(), Nothing)
    End Sub


    ''' <summary>
    ''' Copy the edited list with the values of its items and give it to the library.
    ''' </summary>
    ''' <remarks>
    ''' Runs on the UI thread after the command that edited the list has finished, so after the structure was
    ''' arranged. Every snapshot is applied, in the order taken: an operation queued between two of them (a start
    ''' that flushed the first) sees the list as it was when it was given. Does nothing when a start has taken the
    ''' snapshot already (<see cref="FlushPlaylistSnapshot"/>).
    ''' </remarks>
    Private Sub TakePlaylistSnapshot()
        If Interlocked.Exchange(mIsSnapshotPosted, 0) = 0 Then Return

        Dim snapshot = PlaylistSnapshot.Take(mActionList.Items.Cast(Of IPlayerAction)())

        StartOperation(Sub() ApplyPlaylistSnapshot(snapshot))
    End Sub


    ''' <summary>
    ''' Give an edit whose snapshot is posted but not yet taken to the library now, ahead of the operation that follows.
    ''' </summary>
    ''' <remarks>Runs on the UI thread; the posted call then finds nothing to do.</remarks>
    Private Sub FlushPlaylistSnapshot()
        If Volatile.Read(mIsSnapshotPosted) = 0 Then Return

        TakePlaylistSnapshot()
    End Sub


    ''' <summary>
    ''' Reconcile the library with a snapshot.
    ''' </summary>
    ''' <remarks>Runs on the worker.</remarks>
    Private Sub ApplyPlaylistSnapshot(snapshot As PlaylistSnapshot)
        ProcessActions(mAudioLib.PlaylistChanged(snapshot), False)
        ReportState()
    End Sub

#End Region


#Region " Progress timer "

    ''' <summary>
    ''' Start the progress timer.
    ''' </summary>
    Private Sub StartProgressTimer()
        mTickSource.Start()
    End Sub


    ''' <summary>
    ''' Stop the progress timer.
    ''' </summary>
    Private Sub StopProgressTimer()
        mTickSource.Stop()
    End Sub


    Private Sub TickHandler() Handles mTickSource.Tick
        RequestTick()
    End Sub


    ''' <summary>
    ''' Queue a tick operation, unless one is waiting: ticks that come meanwhile are added to that one.
    ''' </summary>
    ''' <remarks>
    ''' Any thread. The queue drops a post only once the manager has disposed it, so the counter never stays up while
    ''' the manager lives.
    ''' </remarks>
    Private Sub RequestTick()
        If Interlocked.Increment(mPendingTicks) > 1 Then Return

        StartOperation(AddressOf AdvancePlaylistTime, True)
    End Sub


    ''' <summary>
    ''' Let the library move the play positions and the playlist clock, then apply the triggers that fired.
    ''' </summary>
    ''' <remarks>
    ''' Runs on the worker. Without a playing main producer the playlist clock moves by the time the tick source
    ''' measured since the last tick operation (or since the clock started), however many ticks came meanwhile.
    ''' A tick that comes after a reset or after the manager is disposed is harmless: the library is inactive and
    ''' starts nothing, a disposed queue ignores the post.
    ''' The state is reported when the tick started or stopped something, or changed whether the playback is active,
    ''' playing or paused (a started item plays only after the UI thread has started it); not on every tick.
    ''' </remarks>
    Private Sub AdvancePlaylistTime()
        Interlocked.Exchange(mPendingTicks, 0)

        Dim now = mTickSource.Time
        Dim upd = mAudioLib.AdvancePlaylistTime(Math.Max(0, now - mLastTickTime))
        mLastTickTime = now

        ' A tick that runs through ends a repeating failure: the same failure later is reported again
        mErrorFilter.Forget()
        RaisePlaybackTimeChanged(TimeSpan.FromMilliseconds(upd.PlaybackTime))

        If upd.HasActions Then
            ProcessActions(upd.Actions)
            ReportState()
        ElseIf upd.IsStatusChanged Then
            ReportState()
        End If
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Queue a library operation behind those given before.
    ''' </summary>
    ''' <param name="isTick">Whether it is a tick: a tick that fails as the one before is not reported again</param>
    ''' <remarks>Any thread.</remarks>
    Private Sub StartOperation(operation As Action, Optional isTick As Boolean = False)
        mQueue.Post(Sub() RunOperation(operation, isTick))
    End Sub


    ''' <summary>
    ''' Run one library operation and store the status it leaves; a failure is logged and shown.
    ''' </summary>
    ''' <remarks>
    ''' Runs on the worker; the next operation runs as usual after a failure. A failed operation may have changed
    ''' the library before it threw: its status is stored and reported, so the window shows what the library holds.
    ''' The playlist clock counts the time from the operation that starts it (a start, a resume), not before.
    ''' </remarks>
    Private Sub RunOperation(operation As Action, isTick As Boolean)
        Dim isFailed = False
        Dim wasClockRunning = IsClockRunning()

        Try
            operation()
        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            isFailed = True
            ReportFailure(ex, isTick)
        End Try

        If Not wasClockRunning Then
            mLastTickTime = mTickSource.Time
        End If

        Try
            If isFailed Then
                ReportState()
            Else
                StoreStatus()
            End If
        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            ReportFailure(ex, isTick)
        End Try
    End Sub


    ''' <summary>
    ''' Count a failed operation as unexpected, every time; log it with its stack and show it in the message list; a
    ''' tick that fails as the tick before it (same type, same throw site) is only counted and written as a short debug
    ''' line, so a tick that fails every time floods nothing.
    ''' </summary>
    ''' <param name="isTick">Whether a tick failed; the failure of any other operation is always shown</param>
    ''' <remarks>
    ''' Runs on the worker, or on the creator's thread for a failure while applying a batch. A tick that runs through
    ''' forgets the failure.
    ''' </remarks>
    Private Sub ReportFailure(ex As Exception, isTick As Boolean)
        InterfaceMapper.GetImplementation(Of IUnexpectedErrorReport)(True)?.Report(ex, NameOf(AudioManager))

        If isTick AndAlso Not mErrorFilter.IsNew(ex) Then
            Logger?.Debug("Playback operation failed again: {Message}", ex.Message)
            Return
        End If

        Logger?.Error(ex, "Playback operation failed")
        InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogAudioError(
            "Playback operation failed: {0}", ex.Message)
    End Sub


    ''' <summary>
    ''' Store the status for the status properties and tell the creator's thread about the state.
    ''' </summary>
    ''' <remarks>Runs on the worker.</remarks>
    Private Sub ReportState()
        RaiseStateChanged(StoreStatus())
    End Sub


    ''' <summary>
    ''' Copy the library's status for the status properties and the creator's thread.
    ''' </summary>
    ''' <remarks>Runs on the worker (and in the constructor).</remarks>
    Private Function StoreStatus() As PlaylistState
        Dim status = mAudioLib.PlaybackStatus
        Dim state = CreateState(status)
        Dim flags = If(status.IsActive, ActiveFlag, 0) Or
                    If(status.IsPlaying, PlayingFlag, 0) Or
                    If(status.IsManuallyPaused, PausedFlag, 0) Or
                    If(status.IsSounding, SoundingFlag, 0)

        Volatile.Write(mState, state)
        Volatile.Write(mStatusFlags, flags)
        Return state
    End Function


    ''' <summary>
    ''' Copy what the window shows of the library's status.
    ''' </summary>
    ''' <remarks>
    ''' Runs on the worker; reads the values the library holds, not the items. The manual parallels are those the
    ''' structure numbers, in the order of their numbers: the parallel key N starts the one at position N.
    ''' </remarks>
    Private Function CreateState(playbackStatus As PlaybackStatus) As PlaylistState
        Return New PlaylistState With {
            .ActiveMainAction = playbackStatus.ActiveMainAction,
            .ActiveMainProducer = playbackStatus.ActiveMainProducer,
            .LastMainProducer = playbackStatus.LastMainProducer,
            .ManualParallels = (From a In playbackStatus.ActiveParallels
                                Where a IsNot Nothing
                                Let values = mAudioLib.GetValues(a)
                                Where values.DelayType = DelayTypes.Manual AndAlso
                                      values.IsEnabled AndAlso
                                      values.CanExecute
                                Select a).ToList(),
            .NextAction = playbackStatus.NextAction
            }
    End Function


    ''' <summary>
    ''' Apply what the library decided on the creator's thread, then run <paramref name="postAction"/> there; tick
    ''' once at once and keep ticking when <paramref name="startTimer"/>.
    ''' </summary>
    ''' <remarks>Runs on the worker.</remarks>
    Private Sub ProcessActions(
        playActions As AudioActions,
        Optional startTimer As Boolean = True,
        Optional postAction As Action = Nothing)

        StoreStatus()

        Dim runs As New Dictionary(Of IPlayerAction, Integer)()

        For Each act In playActions.StartingProducers
            runs(act) = mIssuedRuns.AddOrUpdate(act, 1, Function(a, run) run + 1)
        Next

        mCallbackSc.Post(Sub() ApplyActions(playActions, runs, postAction), Nothing)

        If startTimer Then
            RequestTick()
            StartProgressTimer()
        End If
    End Sub


    ''' <summary>
    ''' Apply what the library decided: pause, stop, prepare and start the items, then report the starts back and run
    ''' <paramref name="postAction"/>.
    ''' </summary>
    ''' <param name="runs">The run number of every starting producer</param>
    ''' <remarks>
    ''' Runs on the creator's thread. Each item is applied on its own: one that throws is reported
    ''' (<see cref="ReportFailure"/>) and the rest of the batch goes on. A starting producer whose prepare or start
    ''' throws is not reported started; the library passes it over as a failed open (<see cref="ProcessStartFailed"/>).
    ''' The generated effects the library changed are set first, then the producers it passed over are reported. A
    ''' reset also stops what still plays without the library knowing it. The text and slide actions started or resumed
    ''' are watched until they end by themselves (<see cref="WatchCue"/>), which is reported as their end.
    ''' </remarks>
    Private Sub ApplyActions(
        playActions As AudioActions, runs As Dictionary(Of IPlayerAction, Integer), postAction As Action)

        For Each pair In playActions.GeneratedEffects
            ApplySafely(Sub() pair.Key.GeneratedEffects = pair.Value)
        Next

        For Each pair In playActions.CannotStart
            ApplySafely(Sub() pair.Key.ReportCannotStart(pair.Value))
        Next

        ' A stop that throws still counts: the item no longer plays for the library and the window.
        ' A cue that has ended by itself before the pause reached the library is not paused: its end is on the way.
        For Each act In playActions.Pausing
            ApplySafely(Sub()
                            Try
                                If UnwatchCue(act) OrElse act.IsPlaying OrElse Not AudioPlaybackLibrary.IsCue(act) Then
                                    act.Stop(True)
                                End If
                            Finally
                                RaisePlaybackEnded(act)
                            End Try
                        End Sub)
        Next

        For Each act In playActions.Stopping.Concat(GetUnknownPlaying(playActions)).ToList()
            ApplySafely(Sub()
                            Try
                                UnwatchCue(act)
                                act.Stop(False)
                            Finally
                                UnwatchProducer(act)
                                RaisePlaybackEnded(act)
                            End Try
                        End Sub)
        Next

        ' First prepare to start the producers, so non-producers have references
        Dim failed As New HashSet(Of ISoundProducer)()

        For Each act In playActions.StartingProducers
            Dim isApplied = ApplySafely(Sub()
                                            mAppliedRuns(act) = runs(act)
                                            WatchProducer(act)
                                            PrepareProducer(act, playActions)
                                        End Sub)

            If Not isApplied Then
                failed.Add(act)
            End If
        Next

        ' Start the non-producers, so their effect is applied at once
        For Each act In playActions.StartingNonProducers
            ApplySafely(Sub()
                            PrepareNonProducer(act, playActions)
                            act.Start()
                            RaisePlaybackStarted(act)
                        End Sub)

            Dim number As Integer
            If AudioPlaybackLibrary.IsCue(act) AndAlso playActions.StartNumbers.TryGetValue(act, number) Then
                mCueStarts(act) = number
                ApplySafely(Sub() WatchCue(act, number))
            End If
        Next

        ' Finally start the producers, and those resumed with their applied automations
        For Each act In playActions.StartingProducers.Where(Function(p) Not failed.Contains(p))
            Dim isApplied = ApplySafely(Sub()
                                            act.Start()
                                            RaisePlaybackStarted(act)
                                        End Sub)

            If Not isApplied Then
                failed.Add(act)
            End If
        Next

        ' A cue not paused (it had ended before the pause, or this batch has started it) is not started again
        For Each act In playActions.Resuming.Where(AddressOf IsResumable)
            ApplySafely(Sub()
                            act.Start()
                            RaisePlaybackStarted(act)
                        End Sub)

            Dim number As Integer
            If mCueStarts.TryGetValue(act, number) Then
                ApplySafely(Sub() WatchCue(act, number))
            End If
        Next

        ' A producer that could not be prepared or started is passed over, as a failed open
        For Each act In failed
            Dim producer = act
            Dim run = runs(producer)
            ApplySafely(Sub() UnwatchProducer(producer))
            StartOperation(Sub() ProcessStartFailed(producer, run))
        Next

        ' The play positions now belong to these starts
        Dim started = playActions.StartNumbers.
                      Where(Function(pair) Not failed.Contains(TryCast(pair.Key, ISoundProducer))).
                      ToDictionary(Function(pair) pair.Key, Function(pair) pair.Value)

        ' The playback flags turn to playing with this report: the window hears of it at once
        If started.Any() Then
            StartOperation(Sub()
                               If mAudioLib.ActionsStarted(started) Then
                                   ReportState()
                               End If
                           End Sub)
        End If

        ApplySafely(Sub() RaiseStateChanged(Volatile.Read(mState)))

        If postAction IsNot Nothing Then
            ApplySafely(postAction)
        End If
    End Sub


    ''' <summary>
    ''' Run one step of a batch; a failure is reported and the batch goes on.
    ''' </summary>
    ''' <returns>Whether the step ran through</returns>
    ''' <remarks>Runs on the creator's thread.</remarks>
    Private Function ApplySafely(applyStep As Action) As Boolean
        Try
            applyStep()
            Return True
        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            ReportFailure(ex, False)
            Return False
        End Try
    End Function


    ''' <summary>
    ''' Prepare a starting producer at the position the library decided: its start position, or the mark.
    ''' </summary>
    ''' <remarks>Runs on the UI thread.</remarks>
    Private Shared Sub PrepareProducer(act As ISoundProducer, playActions As AudioActions)
        Dim position As TimeSpan

        If playActions.StartPositions.TryGetValue(act, position) Then
            act.PrepareStartAt(position)
        Else
            act.PrepareStart()
        End If
    End Sub


    ''' <summary>
    ''' Prepare a starting non-producer: an effect caught up with a mark starts part-way, anything else as usual.
    ''' </summary>
    ''' <remarks>Runs on the UI thread.</remarks>
    Private Shared Sub PrepareNonProducer(act As IPlayerAction, playActions As AudioActions)
        Dim position As TimeSpan
        Dim effect = TryCast(act, ISoundAutomation)

        If effect IsNot Nothing AndAlso playActions.StartPositions.TryGetValue(act, position) Then
            effect.PrepareStartAt(position)
        Else
            act.PrepareStart()
        End If
    End Sub


    ''' <summary>
    ''' Listen to the seeks, the end and a failed start of a starting producer, once however often it is started.
    ''' </summary>
    ''' <remarks>Runs on the UI thread.</remarks>
    Private Sub WatchProducer(act As ISoundProducer)
        UnwatchProducer(act)
        AddHandler act.PositionChanged, AddressOf PositionChangedHandler
        AddHandler act.EndReached, AddressOf EndReachedHandler
        AddHandler act.StartFailed, AddressOf StartFailedHandler
    End Sub


    ''' <summary>
    ''' Stop listening to a stopped or ended producer.
    ''' </summary>
    Private Sub UnwatchProducer(act As IPlayerAction)
        Dim producer = TryCast(act, ISoundProducer)
        If producer Is Nothing Then Return

        RemoveHandler producer.PositionChanged, AddressOf PositionChangedHandler
        RemoveHandler producer.EndReached, AddressOf EndReachedHandler
        RemoveHandler producer.StartFailed, AddressOf StartFailedHandler
    End Sub


    ''' <summary>
    ''' Watch a text or slide action the creator's thread has started or resumed: when it stops playing by itself (its
    ''' text hidden, its slide replaced), tell the library and the window once.
    ''' </summary>
    ''' <param name="number">The number of its start (<see cref="AudioActions.StartNumbers"/>)</param>
    ''' <remarks>
    ''' Runs on the creator's thread, right after the start or resume: one that does not play by then (a text shown
    ''' without a timer) has ended already. The end is seen on the thread that ends the cue.
    ''' </remarks>
    Private Sub WatchCue(act As IPlayerAction, number As Integer)
        UnwatchCue(act)

        If Not act.IsPlaying Then
            ReportCueEnded(act, number)
            Return
        End If

        Dim notifying = TryCast(act, INotifyPropertyChanged)
        If notifying Is Nothing Then Return

        Dim handler As PropertyChangedEventHandler =
            Sub(sender, args)
                If args.PropertyName <> NameOf(IPlayerAction.IsPlaying) OrElse act.IsPlaying Then Return
                If Not UnwatchCue(act) Then Return

                ReportCueEnded(act, number)
            End Sub

        mCueWatches(act) = handler
        AddHandler notifying.PropertyChanged, handler
    End Sub


    ''' <summary>
    ''' A text or slide action has ended by itself: tell the library, and the window, whose row then no longer shows it
    ''' active.
    ''' </summary>
    ''' <remarks>Any thread: the one that ended the cue.</remarks>
    Private Sub ReportCueEnded(act As IPlayerAction, number As Integer)
        StartOperation(Sub() mAudioLib.NotifyCueEnded(act, number))
        RaisePlaybackEnded(act)
    End Sub


    ''' <summary>
    ''' Stop watching a text or slide action: the library stops or pauses it.
    ''' </summary>
    ''' <returns>Whether it was watched</returns>
    ''' <remarks>Any thread; only the call that takes the watch removes the handler.</remarks>
    Private Function UnwatchCue(act As IPlayerAction) As Boolean
        Dim handler As PropertyChangedEventHandler = Nothing
        If Not mCueWatches.TryRemove(act, handler) Then Return False

        RemoveHandler CType(act, INotifyPropertyChanged).PropertyChanged, handler
        Return True
    End Function


    ''' <summary>
    ''' Whether an item the library resumes can be resumed: a text or slide action only while it is paused; a start
    ''' without a pause would show the text again or advance the slide.
    ''' </summary>
    ''' <remarks>Runs on the creator's thread, which owns the items.</remarks>
    Public Shared Function IsResumable(act As IPlayerAction) As Boolean
        Return Not AudioPlaybackLibrary.IsCue(act) OrElse If(TryCast(act, PlayerAction)?.IsPaused, True)
    End Function


    ''' <summary>
    ''' For a reset: the items of the list that still play though the library has not stopped them (left playing by a
    ''' failed operation).
    ''' </summary>
    ''' <remarks>Runs on the creator's thread, which owns the items.</remarks>
    Private Function GetUnknownPlaying(playActions As AudioActions) As IEnumerable(Of IPlayerAction)
        If Not playActions.StopsAll Then Return Enumerable.Empty(Of IPlayerAction)()

        Return mActionList.Items.Cast(Of IPlayerAction)().
               Where(Function(a) a.IsPlaying AndAlso Not playActions.Stopping.Contains(a)).
               ToList()
    End Function


    ''' <summary>
    ''' Event handler for sudden position change.
    ''' </summary>
    ''' <remarks>Runs on the thread that moved the position: the position is read there.</remarks>
    Private Sub PositionChangedHandler(sender As ISoundProducer)
        Dim position = sender.PlayPosition
        StartOperation(Sub() mAudioLib.RecalculateNotifications(sender, position))
    End Sub


    ''' <summary>
    ''' Event handler for natural end of the media.
    ''' </summary>
    ''' <remarks>Runs on the player's thread.</remarks>
    Private Sub EndReachedHandler(act As ISoundProducer)
        UnwatchProducer(act)

        Dim run = GetRun(mAppliedRuns, act)
        StartOperation(Sub() ProcessEnd(act, run))
    End Sub


    ''' <summary>
    ''' Let the library end the given run of a producer, unless the producer was started again since that run: the
    ''' start has stopped the run already, and its end must not stop the new one.
    ''' </summary>
    ''' <remarks>Runs on the worker.</remarks>
    Private Sub ProcessEnd(act As ISoundProducer, run As Integer)
        If GetRun(mIssuedRuns, act) <> run Then
            Logger?.Information($"End of an earlier run of '{mAudioLib.GetValues(act).Name}' ignored: it was started again.")
            Return
        End If

        ProcessActions(mAudioLib.NotifyEndReached(act))
    End Sub


    ''' <summary>
    ''' Event handler for a start that failed: the file is missing or could not be opened.
    ''' </summary>
    ''' <remarks>Runs on the UI thread (the start) or on the player's thread (the open).</remarks>
    Private Sub StartFailedHandler(act As ISoundProducer)
        UnwatchProducer(act)

        Dim run = GetRun(mAppliedRuns, act)
        StartOperation(Sub() ProcessStartFailed(act, run))
    End Sub


    ''' <summary>
    ''' Let the library pass over the given run of a producer that could not start, unless it was started again since.
    ''' </summary>
    ''' <remarks>Runs on the worker.</remarks>
    Private Sub ProcessStartFailed(act As ISoundProducer, run As Integer)
        If GetRun(mIssuedRuns, act) <> run Then
            Logger?.Information($"Failed start of an earlier run of '{mAudioLib.GetValues(act).Name}' ignored: it was started again.")
            Return
        End If

        ProcessActions(mAudioLib.NotifyStartFailed(act))
    End Sub


    ''' <summary>
    ''' Whether the playlist clock runs: the playback is active and not paused.
    ''' </summary>
    ''' <remarks>Runs on the worker.</remarks>
    Private Function IsClockRunning() As Boolean
        Dim status = mAudioLib.PlaybackStatus

        Return status.IsActive AndAlso Not status.IsManuallyPaused
    End Function


    ''' <summary>
    ''' The number of the run of a producer kept in <paramref name="runs"/>; 0 before its first start.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Private Shared Function GetRun(runs As ConcurrentDictionary(Of IPlayerAction, Integer), act As IPlayerAction) As Integer
        Dim run = 0
        runs.TryGetValue(act, run)

        Return run
    End Function

#End Region

End Class
