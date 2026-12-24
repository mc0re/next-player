Imports System.Collections.Specialized
Imports System.Threading
Imports System.Timers
Imports AudioPlayerLibrary


''' <summary>
''' Offload the UI with audio playback management.
''' The library calls run on pool threads, one at a time; events come back on the creator's thread.
''' </summary>
Public Class AudioManager
    Implements IAudioManager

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


#Region " Fields "

    ''' <summary>
    ''' Which thread to use for events.
    ''' </summary>
    Private ReadOnly mCallbackSc As SynchronizationContext


    '''' <summary>
    '''' The working thread of the audio manager.
    '''' </summary>
    'Private ReadOnly mWorkerSc As SynchronizationContext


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
    ''' The newest snapshot of the list not yet given to the library.
    ''' </summary>
    Private mPendingSnapshot As IReadOnlyList(Of IPlayerAction)


    ''' <summary>
    ''' Keeps the snapshots given to the library in order: never an older one after a newer one.
    ''' </summary>
    Private ReadOnly mSnapshotLock As New Object()

#End Region


#Region " IAudioManager properties "

    ''' <summary>
    ''' Whether any sound is being played or expected to be played (on pause).
    ''' </summary>
    Public ReadOnly Property IsActive As Boolean Implements IAudioManager.IsActive
        Get
            Return mAudioLib.PlaybackStatus.IsActive
        End Get
    End Property



    ''' <summary>
    ''' Whether any action is being played.
    ''' </summary>
    Public ReadOnly Property IsPlaying As Boolean Implements IAudioManager.IsPlaying
        Get
            Return mAudioLib.PlaybackStatus.IsPlaying
        End Get
    End Property


    ''' <summary>
    ''' Whether the playback is temporarily stalled.
    ''' </summary>
    Public ReadOnly Property IsManuallyPaused As Boolean Implements IAudioManager.IsManuallyPaused
        Get
            Return mAudioLib.PlaybackStatus.IsManuallyPaused
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    Public Sub New(playbackTick As Integer, actionList As PlayerActionCollection)
        mCallbackSc = SynchronizationContext.Current
        mAudioLib = New AudioPlaybackLibrary()
        'mWorkerSc = Task.Run(Function() SynchronizationContext.Current).GetAwaiter().GetResult()

        mActionList = actionList
        mTickTimer = New Timers.Timer(playbackTick)
    End Sub

#End Region


#Region " IAudioManager API "

    ''' <summary>
    ''' Set a new playlist to operate on. Resets the status.
    ''' </summary>
    ''' <remarks>Call it on the UI thread: the list is copied here.</remarks>
    Public Sub SetPlaylist(actionList As PlayerActionCollection) Implements IAudioManager.SetPlaylist
        mActionList = actionList
        Dim snapshot = actionList.Items.Cast(Of IPlayerAction)().ToList()

        StartOperation(Sub()
                           SyncLock mSnapshotLock
                               ' A snapshot of the previous list is stale now
                               Interlocked.Exchange(mPendingSnapshot, Nothing)
                               ProcessActions(mAudioLib.SetPlaylist(snapshot), False)
                               RaiseStateChanged(CreateState(mAudioLib.PlaybackStatus))
                           End SyncLock
                       End Sub)
    End Sub


    ''' <summary>
    ''' Reset the current playlist and all triggers.
    ''' </summary>
    Public Sub Reset() Implements IAudioManager.Reset
        StopProgressTimer()

        StartOperation(Sub()
                           ProcessActions(mAudioLib.Reset(), False)
                           RaiseStateChanged(CreateState(mAudioLib.PlaybackStatus))
                           RaisePlaybackTimeChanged(TimeSpan.Zero)
                       End Sub)
    End Sub


    ''' <inheritdoc/>
    Public Sub StartWaiting() Implements IAudioManager.StartWaiting
        StartOperation(Sub()
                           ProcessActions(mAudioLib.Play(Nothing, ExecutionTypes.MainStopAll))
                           RaiseStateChanged(CreateState(mAudioLib.PlaybackStatus))
                       End Sub)
    End Sub


    ''' <inheritdoc/>
    Public Sub Play(
        item As IPlayerAction, interrupt As ExecutionTypes, command As ManualStarts) Implements IAudioManager.Play
        StartOperation(Sub()
                           ProcessActions(mAudioLib.Play(item, interrupt, command))
                           RaiseStateChanged(CreateState(mAudioLib.PlaybackStatus))
                       End Sub)
    End Sub


    ''' <inheritdoc/>
    Public Sub Restart(
        item As IPlayerAction, interrupt As ExecutionTypes, command As ManualStarts) Implements IAudioManager.Restart
        StartOperation(Sub()
                           ' Must stop the playback to calculate the correct time
                           ProcessActions(mAudioLib.StopSingle(item), postAction:=
                           Sub()
                               ProcessActions(mAudioLib.Play(item, interrupt, command))
                               RaiseStateChanged(CreateState(mAudioLib.PlaybackStatus))
                           End Sub)
                       End Sub)
    End Sub


    Public Sub StopSingle(item As IPlayerAction) Implements IAudioManager.StopSingle
        StartOperation(Sub()
                           ProcessActions(mAudioLib.StopSingle(item))
                           RaiseStateChanged(CreateState(mAudioLib.PlaybackStatus))
                       End Sub)
    End Sub


    Public Sub PauseAll() Implements IAudioManager.PauseAll
        StartOperation(Sub()
                           ProcessActions(mAudioLib.PauseAll())
                           RaiseStateChanged(CreateState(mAudioLib.PlaybackStatus))
                       End Sub)
    End Sub


    Public Sub ResumeMain() Implements IAudioManager.ResumeMain
        StartOperation(Sub()
                           ProcessActions(mAudioLib.ResumeMain())
                           RaiseStateChanged(CreateState(mAudioLib.PlaybackStatus))
                       End Sub)
    End Sub

#End Region


#Region " Action list event handlers "

    ''' <summary>
    ''' A change that can move triggers or the structure: let the library reconcile once the edit has finished.
    ''' </summary>
    ''' <remarks>
    ''' Runs on the thread that changed the list, usually the UI thread. A move is a removal and an insertion,
    ''' a removal does not say what was removed, and every change is raised twice; so the library is never called
    ''' from here, but once per burst of changes (<see cref="TakePlaylistSnapshot"/> is posted).
    ''' </remarks>
    Private Sub ActionListChangedHandler(sender As Object, args As NotifyCollectionChangedEventArgs) Handles mActionList.CollectionChanged
        Dim pargs = CType(args, PlayerNotifyCollectionChangedEventArgs)
        If Not PlayerActionCollection.CanAffectTriggers(pargs) AndAlso
           Not PlayerActionCollection.CanAffectStructure(pargs) Then Return
        If Interlocked.Exchange(mIsSnapshotPosted, 1) = 1 Then Return

        mCallbackSc.Post(Sub(s) TakePlaylistSnapshot(), Nothing)
    End Sub


    ''' <summary>
    ''' Copy the edited list and give it to the library.
    ''' </summary>
    ''' <remarks>
    ''' Runs on the UI thread after the command that edited the list has finished; the newest snapshot wins.
    ''' </remarks>
    Private Sub TakePlaylistSnapshot()
        Interlocked.Exchange(mIsSnapshotPosted, 0)
        Interlocked.Exchange(Of IReadOnlyList(Of IPlayerAction))(
            mPendingSnapshot, mActionList.Items.Cast(Of IPlayerAction)().ToList())
        StartOperation(AddressOf ApplyPlaylistSnapshot)
    End Sub


    ''' <summary>
    ''' Reconcile the library with the newest snapshot, if no other call has taken it.
    ''' </summary>
    ''' <remarks>Runs on a pool thread.</remarks>
    Private Sub ApplyPlaylistSnapshot()
        SyncLock mSnapshotLock
            Dim snapshot = Interlocked.Exchange(mPendingSnapshot, Nothing)
            If snapshot Is Nothing Then Return

            ProcessActions(mAudioLib.PlaylistChanged(snapshot), False)
            RaiseStateChanged(CreateState(mAudioLib.PlaybackStatus))
        End SyncLock
    End Sub

#End Region


#Region " Progress timer "

    ''' <summary>
    ''' How often the progress is updated during playback.
    ''' </summary>
    Private WithEvents mTickTimer As Timers.Timer


    ''' <summary>
    ''' Start the progress timer.
    ''' </summary>
    Private Sub StartProgressTimer()
        If mTickTimer.Enabled Then Return

        mTickTimer.Start()
    End Sub


    ''' <summary>
    ''' Stop the progress timer.
    ''' </summary>
    Private Sub StopProgressTimer()
        If Not mTickTimer.Enabled Then Return

        mTickTimer.Stop()
    End Sub


    ''' <summary>
    ''' Synchronize playback progress.
    ''' Check notifications.
    ''' </summary>
    ''' <remarks>
    ''' The state is reported when the tick started or stopped something, or changed whether the playback is active,
    ''' playing or paused (a started item plays only after the UI thread has started it); not on every tick.
    ''' </remarks>
    Private Sub OnProgressTickEvent(sender As Object, args As ElapsedEventArgs) Handles mTickTimer.Elapsed
        StartOperation(Sub()
                           Dim upd = mAudioLib.AdvancePlaylistTime(mTickTimer.Interval)
                           RaisePlaybackTimeChanged(TimeSpan.FromMilliseconds(upd.PlaybackTime))

                           If upd.HasActions Then
                               ProcessActions(upd.Actions)
                               RaiseStateChanged(CreateState(mAudioLib.PlaybackStatus))
                           ElseIf upd.IsStatusChanged Then
                               RaiseStateChanged(CreateState(mAudioLib.PlaybackStatus))
                           End If
                       End Sub)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Start a library operation.
    ''' </summary>
    Private Sub StartOperation(oper As Action)
        'mWorkerSc.Post(p, Nothing)
        ThreadPool.QueueUserWorkItem(Sub(s) oper.Invoke())
    End Sub


    Private Function CreateState(playbackStatus As PlaybackStatus) As PlaylistState
        Return New PlaylistState With {
            .ActiveMainAction = playbackStatus.ActiveMainAction,
            .ActiveMainProducer = playbackStatus.ActiveMainProducer,
            .LastMainProducer = playbackStatus.LastMainProducer,
            .ManualParallels = (From a In playbackStatus.ActiveParallels Where a.DelayType = DelayTypes.Manual).ToList(),
            .NextAction = playbackStatus.NextAction
            }
    End Function


    Private Sub ProcessActions(
        playActions As AudioActions,
        Optional startTimer As Boolean = True,
        Optional postAction As Action = Nothing
        )
        mCallbackSc.Post(Sub()
                             For Each act In playActions.Pausing
                                 act.Stop(True)
                                 RaisePlaybackEnded(act)
                             Next

                             For Each act In playActions.Stopping
                                 act.Stop(False)
                                 UnwatchProducer(act)
                                 RaisePlaybackEnded(act)
                             Next

                             ' First prepare to start the producers, so non-producers have references
                             For Each act In playActions.StartingProducers
                                 WatchProducer(act)
                                 PrepareProducer(act, playActions)
                             Next

                             ' Start the non-producers, so their effect is applied at once
                             For Each act In playActions.StartingNonProducers
                                 PrepareNonProducer(act, playActions)
                                 act.Start()
                                 RaisePlaybackStarted(act)
                             Next

                             ' Finally start the producers
                             For Each act In playActions.StartingProducers
                                 act.Start()
                                 RaisePlaybackStarted(act)
                             Next

                             ' Start the producers with applied automations
                             For Each act In playActions.Resuming
                                 act.Start()
                                 RaisePlaybackStarted(act)
                             Next

                             RaiseStateChanged(CreateState(mAudioLib.PlaybackStatus))
                             postAction?.Invoke()
                         End Sub, Nothing)

        If startTimer Then
            OnProgressTickEvent(Nothing, Nothing)
            StartProgressTimer()
        End If
    End Sub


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
    ''' Listen to the seeks and the end of a starting producer, once however often it is started.
    ''' </summary>
    ''' <remarks>Runs on the UI thread.</remarks>
    Private Sub WatchProducer(act As ISoundProducer)
        UnwatchProducer(act)
        AddHandler act.PositionChanged, AddressOf PositionChangedHandler
        AddHandler act.EndReached, AddressOf EndReachedHandler
    End Sub


    ''' <summary>
    ''' Stop listening to a stopped or ended producer.
    ''' </summary>
    Private Sub UnwatchProducer(act As IPlayerAction)
        Dim producer = TryCast(act, ISoundProducer)
        If producer Is Nothing Then Return

        RemoveHandler producer.PositionChanged, AddressOf PositionChangedHandler
        RemoveHandler producer.EndReached, AddressOf EndReachedHandler
    End Sub


    ''' <summary>
    ''' Event handler for sudden position change.
    ''' </summary>
    Private Sub PositionChangedHandler(sender As ISoundProducer)
        StartOperation(Sub() mAudioLib.RecalculateNotifications())
    End Sub


    ''' <summary>
    ''' Event handler for natural end of the media.
    ''' </summary>
    Private Sub EndReachedHandler(act As ISoundProducer)
        UnwatchProducer(act)

        StartOperation(Sub() ProcessActions(mAudioLib.NotifyEndReached(act)))
    End Sub

#End Region

End Class
