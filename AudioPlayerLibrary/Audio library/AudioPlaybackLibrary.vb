Imports System.Runtime.Remoting.Contexts
Imports Common
Imports Serilog


''' <summary>
''' A set of methods handling playlist mutations during the playback,
''' on a level "command -> list of actions".
''' </summary>
''' <remarks>Must be protected against multi-threading.</remarks>
<Synchronization>
Public Class AudioPlaybackLibrary
    Inherits ContextBoundObject

#Region " Fields "

    ''' <summary>
    ''' A copy of the list of all actions to be played, as of the last <see cref="SetPlaylist"/> or
    ''' <see cref="PlaylistChanged"/>.
    ''' </summary>
    ''' <remarks>
    ''' The actions belong to the UI thread: the library reads their values (<see cref="mValues"/>), not their
    ''' properties, and changes nothing on them.
    ''' </remarks>
    Private mActionList As IReadOnlyList(Of IPlayerAction) = New List(Of IPlayerAction)()


    ''' <summary>
    ''' The values of every action the library knows since <see cref="SetPlaylist"/>: those of the last snapshot, the
    ''' last ones of an action deleted since, and those of the generated effects.
    ''' </summary>
    Private ReadOnly mValues As New Dictionary(Of IPlayerAction, ActionValues)()


    ''' <summary>
    ''' The anchor of every action started since the last reset, the newest start of each.
    ''' </summary>
    Private ReadOnly mAnchors As New Dictionary(Of IPlayerAction, TriggerReference)()


    ''' <summary>
    ''' The number of the newest start of every action anchored since the last reset.
    ''' </summary>
    Private ReadOnly mStartNumbers As New Dictionary(Of IPlayerAction, Integer)()


    ''' <summary>
    ''' The last number given to a start.
    ''' </summary>
    Private mLastStartNumber As Integer


    ''' <summary>
    ''' The actions whose newest start the UI thread has applied (<see cref="ActionsStarted"/>): only then do their
    ''' play positions belong to that start.
    ''' </summary>
    Private ReadOnly mApplied As New HashSet(Of IPlayerAction)()


    ''' <summary>
    ''' The main-line action started last: after an edit, "Next" plays the main action after it.
    ''' </summary>
    Private mLastStartedMain As IPlayerAction


    ''' <summary>
    ''' The global parallels of <see cref="mActionList"/>, in their order.
    ''' </summary>
    Private mGlobalParallels As IReadOnlyList(Of IPlayerAction) = New List(Of IPlayerAction)()


    ''' <summary>
    ''' The main action whose parallels are on offer: the main track (or cue) started last; an effect row runs on
    ''' the track and does not take the offer.
    ''' </summary>
    Private mParallelOwner As IPlayerAction


    ''' <summary>
    ''' The producers that could not start since the last reset and have not started since: "Next" passes over the
    ''' effect rows that act only on them.
    ''' </summary>
    Private ReadOnly mPassedOver As New HashSet(Of IPlayerAction)()


    ''' <summary>
    ''' The main tracks a cross-fade start left playing: each fades out and is ended by its generated fade-out.
    ''' </summary>
    Private ReadOnly mFadingOut As New HashSet(Of IPlayerAction)()


    ''' <summary>
    ''' The main-line effects on a track that fades out: they run until it has ended, then they stop.
    ''' </summary>
    Private ReadOnly mFadeCompanions As New HashSet(Of IPlayerAction)()


    ''' <summary>
    ''' Whether the operator has set the next action (<see cref="SetNextAction"/>) since the last main start.
    ''' </summary>
    Private mIsNextChosen As Boolean


    ''' <summary>
    ''' A list of currently active (playing or paused) actions.
    ''' </summary>
    Private ReadOnly mPlayingList As New List(Of IPlayerAction)()


    ''' <summary>
    ''' The text and slide actions on the main line the operator's pause has paused: they are not in
    ''' <see cref="mPlayingList"/>, which holds only what is started as a sound, an effect or a parallel.
    ''' </summary>
    Private ReadOnly mPausedCues As New List(Of IPlayerAction)()


    ''' <summary>
    ''' The text and slide actions started on the main line that still run: not ended by themselves
    ''' (<see cref="NotifyCueEnded"/>), stopped or paused. They are not in <see cref="mPlayingList"/> either.
    ''' </summary>
    Private ReadOnly mRunningCues As New HashSet(Of IPlayerAction)()


    ''' <summary>
    ''' The play position of every started producer as the library knows it: where its start begins, then what each
    ''' tick read from its playback, or where the operator moved it.
    ''' </summary>
    Private ReadOnly mPositions As New Dictionary(Of IPlayerAction, TimeSpan)()


    ''' <summary>
    ''' A list of auto-generated actions, not to be saved.
    ''' </summary>
    Private ReadOnly mGeneratedList As New List(Of IPlayerAction)()


    ''' <summary>
    ''' The generated effects of each producer as the library made them; every change goes to the UI thread
    ''' (<see cref="AudioActions.GeneratedEffects"/>), which sets them on the producer.
    ''' </summary>
    Private ReadOnly mGeneratedOf As New Dictionary(Of ISoundProducer, IReadOnlyList(Of ISoundAutomation))()


    ''' <summary>
    ''' To generate fade-in / fade-out effects.
    ''' </summary>
    Private mEffectGenerator As IEffectGenerator


    Private ReadOnly mTimeService As ITimeService


    ''' <summary>
    ''' A list of upcoming triggers.
    ''' </summary>
    Private ReadOnly mNotifications As NotificationCollection


    ''' <summary>
    ''' When was the last time (wall clock) <see cref="AdvancePlaylistTime"/> was called.
    ''' </summary>
    ''' <remarks>
    ''' Used to make sure we do not run the same action twice.
    ''' </remarks>
    Private mLastWallTick As Double


    ''' <summary>
    ''' When was the last time (playlist clock) <see cref="AdvancePlaylistTime"/> was called.
    ''' </summary>
    ''' <remarks>
    ''' Used to make sure we do not run the same action twice.
    ''' </remarks>
    Private mLastPlayTick As Double


    ''' <summary>
    ''' The time step of the last tick [ms], at least <see cref="TickInterval"/>: a start between two ticks catches up
    ''' a trigger passed by more than this.
    ''' </summary>
    Private mTickStep As Double

#End Region


#Region " PlaybackStatus property "

    ''' <summary>
    ''' The object the library is using for operation.
    ''' </summary>
    Public ReadOnly Property PlaybackStatus As PlaybackStatus

#End Region


#Region " Logger property "

    Private mLogger As ILogger


    Public ReadOnly Property Logger As ILogger
        Get
            If mLogger Is Nothing Then
                mLogger = InterfaceMapper.GetImplementation(Of ILogger)(True)
            End If

            Return mLogger
        End Get
    End Property

#End Region


#Region " Properties "

    ''' <summary>
    ''' The interval of the playback ticks [ms]: a trigger passed by no more than one tick starts as a tick starts it,
    ''' and the playlist clock may run ahead of the time that has passed by this much in a tick without a seek.
    ''' </summary>
    ''' <remarks>Set before the playback starts.</remarks>
    Public Property TickInterval As Double

#End Region


#Region " Init and clean-up "

    Public Sub New()
        mEffectGenerator = InterfaceMapper.GetImplementation(Of IEffectGenerator)()
        mTimeService = InterfaceMapper.GetImplementation(Of ITimeService)()
        PlaybackStatus = New PlaybackStatus(AddressOf ValuesOf)
        mNotifications = New NotificationCollection(
            PlaybackStatus, AddressOf GetAnchor, AddressOf ValuesOf, AddressOf IsRunning)
    End Sub

#End Region


#Region " Set-up API "

    ''' <summary>
    ''' Set the current playlist.
    ''' </summary>
    ''' <param name="actionList">The items in their order; their values are taken now, on the calling thread</param>
    ''' <returns>A list of individual stop actions to perform</returns>
    ''' <remarks>Call it on the thread that owns the items; the worker uses the other overload.</remarks>
    Public Function SetPlaylist(actionList As IReadOnlyList(Of IPlayerAction)) As AudioActions
        Return SetPlaylist(PlaylistSnapshot.Take(actionList))
    End Function


    ''' <summary>
    ''' Set the current playlist.
    ''' </summary>
    ''' <param name="snapshot">The items and their values, taken on the thread that owns them</param>
    ''' <returns>A list of individual stop actions to perform</returns>
    Public Function SetPlaylist(snapshot As PlaylistSnapshot) As AudioActions
        TakeValues(snapshot)

        Dim res = Reset()

        ' Forget the actions of the previous playlist: the reset has stopped them
        Dim kept As New HashSet(Of IPlayerAction)(snapshot.Items)

        For Each act In mValues.Keys.Where(Function(a) Not kept.Contains(a)).ToList()
            mValues.Remove(act)
        Next

        For Each producer In mGeneratedOf.Keys.Where(Function(p) Not kept.Contains(p)).ToList()
            mGeneratedOf.Remove(producer)
        Next

        Return res
    End Function


    ''' <summary>
    ''' Take the list and the values of a snapshot; an action no longer in it keeps its last values.
    ''' </summary>
    Private Sub TakeValues(snapshot As PlaylistSnapshot)
        mActionList = snapshot.Items
        mGlobalParallels = snapshot.GlobalParallels

        For Each values In snapshot.Values
            mValues(values.Action) = values
        Next

        For Each anchor In mAnchors.Values
            anchor.SetValues(ValuesOf(anchor.Action))
        Next
    End Sub


    ''' <summary>
    ''' The values of an action as the library knows them.
    ''' </summary>
    ''' <remarks>
    ''' An action never given in a snapshot (the manager gives every one before it uses it) is read now, on the worker.
    ''' </remarks>
    Private Function ValuesOf(act As IPlayerAction) As ActionValues
        Dim values As ActionValues = Nothing
        If mValues.TryGetValue(act, values) Then Return values

        values = ActionValues.Take(act)
        mValues(act) = values

        Return values
    End Function


    ''' <summary>
    ''' The values of an action as the library knows them, for the manager's status copy.
    ''' </summary>
    ''' <remarks>Runs on the worker.</remarks>
    Public Function GetValues(act As IPlayerAction) As ActionValues
        Return ValuesOf(act)
    End Function


    ''' <summary>
    ''' The playlist was edited: stop what was deleted, then set the triggers a fresh start in this state would give.
    ''' </summary>
    ''' <param name="snapshot">
    ''' The items in their order with their values, taken on the UI thread after the edit command has finished
    ''' (a move is a removal and an insertion; a removed item is found by comparing with the previous snapshot)
    ''' </param>
    ''' <returns>The deleted items to stop (playing or paused)</returns>
    ''' <remarks>
    ''' Runs on the worker; the values of the snapshot were taken on the UI thread after the structure was arranged.
    ''' References are positional: <see cref="IPlayerAction.ReferenceAction"/> must already be arranged.
    ''' A trigger is set only if it is strictly after the last tick; a pending one that an edit moved into the past
    ''' is dropped with a message. Does nothing to the triggers while the playlist is not active.
    ''' </remarks>
    Public Function PlaylistChanged(snapshot As PlaylistSnapshot) As AudioActions
        Dim res As New AudioActions()
        Dim newList = snapshot.Items.ToList()
        Dim kept As New HashSet(Of IPlayerAction)(newList)
        Dim deleted = mActionList.Where(Function(a) Not kept.Contains(a)).ToList()
        Dim isMainProducerDeleted = deleted.Contains(PlaybackStatus.ActiveMainProducer)
        Dim chosenNext = If(mIsNextChosen, PlaybackStatus.NextAction, Nothing)

        TakeValues(snapshot)
        DropGeneratedAtRest(res)

        If Not PlaybackStatus.IsActive Then
            SetActiveActions()
            KeepChosenNext(chosenNext, kept)
            Return res
        End If

        For Each act In deleted
            StopDeleted(act, res)
        Next

        ' The playlist clock follows the main producer started last among those still playing or paused
        If isMainProducerDeleted Then
            Dim producer = mPlayingList.OfType(Of ISoundProducer)().
                           LastOrDefault(Function(a) Not IsParallel(a))
            If producer IsNot Nothing Then
                PlaybackStatus.SetMainProducer(producer)
            End If
        End If

        UpdateFadeOuts(res)
        SetActiveActions()
        SetNextAfterLastStarted(newList, kept)
        OfferParallels()
        KeepChosenNext(chosenNext, kept)
        ReconcileTriggers()
        VerifyPlayingStatus()

        Return res
    End Function


    ''' <summary>
    ''' A next action the operator set stays through an edit while it is in the list and can play; otherwise the
    ''' rule of the edit applies and the choice is forgotten.
    ''' </summary>
    ''' <param name="chosen">The next action the operator set before the edit, or Nothing</param>
    Private Sub KeepChosenNext(chosen As IPlayerAction, kept As HashSet(Of IPlayerAction))
        If chosen Is Nothing Then Return

        If kept.Contains(chosen) AndAlso ValuesOf(chosen).IsEnabled AndAlso ValuesOf(chosen).CanExecute Then
            PlaybackStatus.NextAction = chosen
            OfferParallels()
        Else
            mIsNextChosen = False
        End If
    End Sub


    ''' <summary>
    ''' The playlist or its structure has changed: set the next action and the parallels on offer.
    ''' </summary>
    Private Sub SetActiveActions()
        Dim act = PlaybackStatus.ActiveMainAction

        If act Is Nothing Then
            PlaybackStatus.NextAction = PlaylistStructureLibrary.GetFirstAction(mActionList.Select(AddressOf ValuesOf))
        Else
            PlaybackStatus.NextAction = ValuesOf(act).NextAction
        End If

        OfferParallels()
    End Sub


    ''' <summary>
    ''' Set the parallels the operator starts by hand (the round buttons, keys 1 to 9): the global ones, then those of
    ''' the main track started last (<see cref="mParallelOwner"/>), from its start until the next main start; before any
    ''' start (or when that one was deleted) those of the action "Next" starts.
    ''' </summary>
    ''' <remarks>
    ''' The order is that of the numbers the structure gives them (<see cref="IPlayerAction.ParallelIndex"/>): the
    ''' manual ones among them are on offer in that order, so key N starts the parallel numbered N.
    ''' </remarks>
    Private Sub OfferParallels()
        Dim isStartedInList = mParallelOwner IsNot Nothing AndAlso mActionList.Contains(mParallelOwner)
        Dim owner = If(isStartedInList, mParallelOwner, PlaybackStatus.NextAction)
        Dim own = If(owner Is Nothing, New List(Of IPlayerAction)(), ValuesOf(owner).Parallels)

        PlaybackStatus.ActiveParallels = mGlobalParallels.Concat(own).ToList()
    End Sub


    ''' <summary>
    ''' Reset all properties and internal states.
    ''' </summary>
    ''' <returns>
    ''' A list of individual stop actions to perform; the UI thread also stops what still plays without the library
    ''' knowing it (<see cref="AudioActions.StopsAll"/>)
    ''' </returns>
    Public Function Reset() As AudioActions
        Dim res = New AudioActions() With {.StopsAll = True}

        StopAllSounds(res)
        StopListedStillPlaying(res)
        mPausedCues.Clear()
        mRunningCues.Clear()
        mNotifications.Clear()
        mPlayingList.Clear()
        mGeneratedList.Clear()
        mAnchors.Clear()
        mStartNumbers.Clear()
        mApplied.Clear()
        mPositions.Clear()
        mLastStartedMain = Nothing
        mParallelOwner = Nothing
        mPassedOver.Clear()
        mFadingOut.Clear()
        mFadeCompanions.Clear()
        mIsNextChosen = False
        DropGeneratedAtRest(res)

        PlaybackStatus.Reset()
        SetActiveActions()

        Return res
    End Function

#End Region


#Region " Playback control API "

    ''' <summary>
    ''' Start playback of the given item as specified in that item, as its trigger does: at its start position.
    ''' </summary>
    ''' <param name="act">
    ''' Play action to start, not Nothing; to wait for a trigger use the other overload
    ''' </param>
    ''' <returns>A list of individual start/stop actions to perform</returns>
    Public Function Play(act As IPlayerAction) As AudioActions
        Return Play(act, ValuesOf(act).ExecutionType, Nothing, False)
    End Function


    ''' <summary>
    ''' Start playback of the given item in the given way, by the operator, as "Next" does: at its start position.
    ''' </summary>
    ''' <param name="act">
    ''' Play action to start, or Nothing, if there is nothing to play, but we need to wait for a trigger
    ''' </param>
    ''' <param name="interruptType">How the start of this item influences the already playing items</param>
    ''' <returns>A list of individual start/stop actions to perform</returns>
    Public Function Play(act As IPlayerAction, interruptType As ExecutionTypes) As AudioActions
        Return Play(act, interruptType, ManualStarts.PlayNext, Nothing)
    End Function


    ''' <summary>
    ''' Start playback of the given item in the given way, by the operator's command.
    ''' </summary>
    ''' <param name="act">
    ''' Play action to start, or Nothing, if there is nothing to play, but we need to wait for a trigger
    ''' </param>
    ''' <param name="interruptType">How the start of this item influences the already playing items</param>
    ''' <param name="command">The operator's command; it decides whether the mark is used</param>
    ''' <param name="mark">
    ''' The usable "play from here" mark of the item (<see cref="ISoundProducer.UsablePlayFromPosition"/>) when the
    ''' command was given, read on the UI thread; Nothing for none
    ''' </param>
    ''' <returns>A list of individual start/stop actions to perform</returns>
    ''' <remarks>
    ''' When the command uses the mark (<see cref="IsMarkUsedBy"/>), a sound producer with a usable "play from here"
    ''' mark starts at the mark, and what its triggers would have started by then is caught up.
    ''' A start on the main line (or waiting) ends a pause, what is paused stops; a parallel start does not.
    ''' A manual restart (<see cref="IsRestartBy"/>) stops the parallels the item's previous pass started that still
    ''' play: they are triggered again from the new start.
    ''' An item no longer in the list (deleted after the command was given): "Next" starts the main item that now
    ''' follows its old place instead; any other command starts nothing. Either way what plays goes on.
    ''' "Next" for the main item started last that is no longer "Next" (and not the operator's choice) is a second
    ''' press given before the window saw the first: it is ignored, so a cross-fade is not cut.
    ''' </remarks>
    Public Function Play(
        act As IPlayerAction, interruptType As ExecutionTypes, command As ManualStarts, mark As TimeSpan?) As AudioActions

        If act IsNot Nothing AndAlso Not mActionList.Contains(act) AndAlso Not mGeneratedList.Contains(act) Then
            Dim follower = If(command = ManualStarts.PlayNext,
                              GetMainAfter(act, mActionList.ToList(), New HashSet(Of IPlayerAction)(mActionList)),
                              Nothing)
            Logger.Information($"Action '{GetName(act)}' is no longer in the list: started '{If(GetName(follower), "nothing")}'.")

            If follower Is Nothing Then Return New AudioActions()

            act = follower
        End If

        ' "Next" given twice for the same item: the second one came before the first was seen
        If command = ManualStarts.PlayNext AndAlso act IsNot Nothing AndAlso
           act Is mLastStartedMain AndAlso act IsNot PlaybackStatus.NextAction Then

            Logger.Information($"'Next' for '{GetName(act)}' ignored: it has just been started.")
            Return New AudioActions()
        End If

        Return Play(act, interruptType, If(IsMarkUsedBy(command), mark, Nothing), IsRestartBy(command))
    End Function


    ''' <summary>
    ''' Whether a start by the given command begins at the "play from here" mark.
    ''' </summary>
    ''' <remarks>The one place that decides it; a start by a trigger, a cross-fade or a clock never does.</remarks>
    Public Shared Function IsMarkUsedBy(command As ManualStarts) As Boolean
        Return command = ManualStarts.PlaySelected OrElse command = ManualStarts.PlayAgain
    End Function


    ''' <summary>
    ''' Whether a start by the given command is a manual restart: "Play again", a double-click on the item or its
    ''' "set active" command (also going back to an earlier item); not "Next", a parallel key or a trigger.
    ''' </summary>
    Public Shared Function IsRestartBy(command As ManualStarts) As Boolean
        Return command = ManualStarts.PlaySelected OrElse command = ManualStarts.PlayAgain
    End Function


    ''' <summary>
    ''' Start playback of the given item in the given way.
    ''' </summary>
    ''' <param name="usedMark">The usable mark of a producer where it starts, Nothing to start as usual</param>
    ''' <param name="isRestart">Whether it is a manual restart: the parallels of its previous pass are stopped</param>
    ''' <remarks>
    ''' A start on the main line during a pause (the operator's, or a time-of-day trigger's: no other trigger fires
    ''' while the clock stands) ends the pause: what is paused stops, the clock runs. A parallel start keeps the pause.
    ''' </remarks>
    Private Function Play(
        act As IPlayerAction, interruptType As ExecutionTypes, usedMark As TimeSpan?, isRestart As Boolean) As AudioActions

        Dim pauseEnd As New AudioActions()

        If PlaybackStatus.IsManuallyPaused AndAlso (act Is Nothing OrElse Not IsParallel(act)) Then
            PlaybackStatus.IsManuallyPaused = False
            StopPaused(pauseEnd)
        End If

        Dim playActions As AudioActions

        If Not PlaybackStatus.IsActive Then
            PlaybackStatus.Reset()
            SetActiveActions()
            PlaybackStatus.IsActive = True
            mLastWallTick = mTimeService.GetCurrentTime() - 1
            mLastPlayTick = -1
            mTickStep = TickInterval
        End If

        If act Is Nothing Then
            Logger.Information("Playlist started in waiting mode.")
            playActions = StartWaiting()
        ElseIf IsParallel(act) Then
            playActions = PlayParallel(act)
        Else
            playActions = PlayMain(act, interruptType)
        End If

        pauseEnd.Merge(playActions)
        playActions = pauseEnd

        Dim mark As TimeSpan? = Nothing

        ' An action that could not start is logged as passed over, not as started
        If act IsNot Nothing AndAlso playActions.GetStartingActions().Contains(act) Then
            Logger.Information($"Started {If(IsParallel(act), "parallel", "main")} action '{GetName(act)}'.")

            If isRestart Then
                StopParallelDependants(act, playActions)
            End If

            Dim startTime = PlaybackStatus.PlaylistTime
            mark = StartFromMark(act, usedMark, playActions)

            If mark.HasValue Then
                startTime -= (mark.Value - ValuesOf(act).StartPosition).TotalMilliseconds
            End If

            AnchorStart(act, startTime, playActions)
            mNotifications.ActionStarted(act)
        End If

        AddTriggers(playActions.GetStartingActions(), playActions)

        If mark.HasValue Then
            CatchUpSkipped(New HashSet(Of IPlayerAction) From {act}, playActions, mTickStep)
            ReportStartFromMark(act, mark.Value, playActions)
        End If

        playActions.Merge(GetTriggeredActions(mTickStep))

        VerifyPlayingStatus()

        Return playActions
    End Function


    ''' <summary>
    ''' The operator sets the action "Next" starts, also one before the current track.
    ''' </summary>
    ''' <remarks>
    ''' It stays until a main start or the operator changes it: an end does not, an edit only when the action is no
    ''' longer in the list or can no longer play.
    ''' </remarks>
    Public Sub SetNextAction(act As IPlayerAction)
        PlaybackStatus.NextAction = act
        mIsNextChosen = act IsNot Nothing
        OfferParallels()
    End Sub


    ''' <summary>
    ''' Stop playback of the given action without affecting other playing actions.
    ''' </summary>
    ''' <returns>A list of individual stop actions to perform</returns>
    Public Function StopSingle(act As IPlayerAction) As AudioActions
        Dim res = New AudioActions()

        res.Stopping.Add(act)
        SetAnchorState(act, AnchorStates.Stopped)
        mNotifications.ClearDependentNotification(act)
        mPlayingList.Remove(act)
        mRunningCues.Remove(act)
        mPausedCues.Remove(act)
        FadedOut(act, res)
        VerifyPlayingStatus()

        Return res
    End Function


    ''' <summary>
    ''' The operator's pause: everything that plays pauses where it is (main tracks, parallels, their effects and
    ''' the generated fades), and so do the text and slide actions of the main line that still run; the playlist clock
    ''' and the triggers stand.
    ''' </summary>
    ''' <returns>The actions to pause</returns>
    ''' <remarks>
    ''' <see cref="ResumeAll"/> continues them. A start on the main line meanwhile ends the pause instead
    ''' (<see cref="StopPaused"/>). Runs on the worker; the cues still running are those the library started and has
    ''' not heard end (<see cref="NotifyCueEnded"/>).
    ''' </remarks>
    Public Function PauseAll() As AudioActions
        PlaybackStatus.IsManuallyPaused = True

        Dim res = New AudioActions()

        For Each act In mPlayingList.Where(Function(a) Not IsPaused(a))
            mNotifications.ClearDependentNotification(act)
            res.Pausing.Add(act)
            SetAnchorState(act, AnchorStates.Paused)
        Next

        For Each act In mActionList.Where(AddressOf mRunningCues.Contains).ToList()
            res.Pausing.Add(act)
            SetAnchorState(act, AnchorStates.Paused)
            mRunningCues.Remove(act)
            mPausedCues.Add(act)
        Next

        Logger.Information($"Playback paused: {res.Pausing.Count} action(s).")

        Return res
    End Function


    ''' <summary>
    ''' Resume everything the operator's pause has paused, and the triggers that depend on it.
    ''' </summary>
    ''' <returns>A list of individual start actions to perform; none when not paused</returns>
    ''' <remarks>
    ''' What plays meanwhile (a parallel started during the pause) goes on as it is. A trigger after the clock, which
    ''' stood during the pause, is set again. The playback flags show the resumed actions playing from the next tick
    ''' on, once the UI thread has resumed them.
    ''' </remarks>
    Public Function ResumeAll() As AudioActions
        Dim res = New AudioActions()
        If Not PlaybackStatus.IsManuallyPaused Then Return res

        PlaybackStatus.IsManuallyPaused = False

        For Each act In mPlayingList.Where(AddressOf IsPaused)
            res.Resuming.Add(act)
            SetAnchorState(act, AnchorStates.Running)
        Next

        ResumeCues(res)
        Logger.Information($"Playback resumed: {res.Resuming.Count} action(s).")

        mLastPlayTick = Math.Min(mLastPlayTick, PlaybackStatus.PlaylistTime)
        ReconcileTriggers()

        Return res
    End Function


    ''' <summary>
    ''' Update positions, check notifications.
    ''' </summary>
    ''' <param name="timeStep">The time that has passed since the last tick [ms]</param>
    ''' <returns>Time since the playback has started</returns>
    ''' <remarks>
    ''' Shall be executed in the worker thread. Without a playing main producer the playlist clock moves by
    ''' <paramref name="timeStep"/>. A clock that has moved more than one <see cref="TickInterval"/> ahead of the
    ''' time step was moved by a seek this tick sees first: what the jump passed is caught up as after a seek.
    ''' </remarks>
    Public Function AdvancePlaylistTime(timeStep As Double) As TimerTickResult
        Dim statusBefore = GetStatusFlags()

        ' Update the PlayPosition property and send notifications.
        ' First for automations, then for audio, to make sure the automations are applied.
        Dim playingListCopy = mPlayingList.ToList()

        For Each act In playingListCopy.Where(Function(a) TryCast(a, ISoundProducer) Is Nothing)
            act.UpdatePlayPosition()
        Next

        ' The producers whose playback this tick has read, at the position it read
        Dim played As New HashSet(Of IPlayerAction)()

        For Each act In playingListCopy.Where(Function(a) TryCast(a, ISoundProducer) IsNot Nothing)
            Dim position = act.UpdatePlayPosition()

            ' Until its start is applied, the position belongs to an earlier run; one applied that gave none has ended
            ' (its end report is on the way): a seek meanwhile must not count from its last position
            If position.HasValue AndAlso mApplied.Contains(act) Then
                mPositions(act) = position.Value
                played.Add(act)
            ElseIf mApplied.Contains(act) Then
                mPositions.Remove(act)
            End If
        Next

        ' Update current time of the main line producer
        Dim timeBefore = PlaybackStatus.PlaylistTime
        PlaybackStatus.PlaylistTime = AdjustPlaybackTime(PlaybackStatus, timeStep, played)

        ' One tick is the time that has passed, at least the tick interval, and the clock's advance up to one interval
        ' more; a trigger passed by more than this tick was passed by a seek
        Dim tickTime = Math.Max(timeStep, TickInterval)
        Dim advance = PlaybackStatus.PlaylistTime - timeBefore
        mTickStep = Math.Max(tickTime, Math.Min(advance, tickTime + TickInterval))

        ' End the parallel effects that are done, then check what actions shall be performed now
        Dim actions = EndFinishedEffects()
        actions.Merge(GetTriggeredActions(mTickStep))
        VerifyPlayingStatus()

        Return New TimerTickResult With {
            .PlaybackTime = PlaybackStatus.PlaylistTime,
            .HasActions = Not actions.IsEmpty(),
            .IsStatusChanged = GetStatusFlags() <> statusBefore,
            .Actions = actions
        }
    End Function


    ''' <summary>
    ''' The playback of a certain sound has ended by itself: at its end, by a stopping effect, or by an error.
    ''' </summary>
    ''' <remarks>
    ''' An end more than a tick before the predicted one is an end cut short: its "after end" and "before end"
    ''' dependants count from the playlist time now; one whose moment has passed is caught up as after a seek.
    ''' </remarks>
    Public Function NotifyEndReached(act As ISoundProducer) As AudioActions
        Dim res As New AudioActions()

        ' The clock follows the main track still playing; "Next" stays: only a start or the operator changes it
        Dim nextAction = PlaybackStatus.NextAction

        If act Is PlaybackStatus.ActiveMainProducer Then
            Dim producers = From a In mPlayingList.OfType(Of ISoundProducer)()
                            Where a IsNot act AndAlso Not IsParallel(a) AndAlso Not IsPaused(a)
            PlaybackStatus.SetMainProducer(producers.LastOrDefault())

        ElseIf act Is PlaybackStatus.ActiveMainAction Then
            Dim actions = From a In mPlayingList
                          Where a IsNot act AndAlso Not IsParallel(a) AndAlso Not IsPaused(a)
            PlaybackStatus.SetMainAction(actions.LastOrDefault(), True)
        End If

        PlaybackStatus.NextAction = nextAction

        If Not mGeneratedList.Remove(act) Then
            res.Stopping.Add(act)
        End If

        mPlayingList.Remove(act)

        Dim anchor As TriggerReference = Nothing
        Dim isCut = False

        If mAnchors.TryGetValue(act, anchor) AndAlso anchor.State <> AnchorStates.Stopped Then
            anchor.UpdateEndTime()
            anchor.State = AnchorStates.Ended
            isCut = EndIfCutShort(anchor, PlaybackStatus.PlaylistTime, mTickStep)
        End If

        FadedOut(act, res)
        VerifyPlayingStatus()

        If isCut Then
            ReconcileTriggers(True)
        End If

        Return res
    End Function


    ''' <summary>
    ''' A started producer could not start after all (its file could not be opened): it stops with the effects generated
    ''' for it, its dependants get no triggers from it, and the main line goes on without it. "Next" passes over the
    ''' effect rows that act only on it, unless the operator has set "Next".
    ''' </summary>
    ''' <returns>The producer to stop (also when it is no longer playing here), with its generated effects</returns>
    ''' <remarks>Runs on the worker. A dependant its start has started already (without a delay) plays on.</remarks>
    Public Function NotifyStartFailed(act As ISoundProducer) As AudioActions
        Dim res As New AudioActions()
        res.Stopping.Add(act)

        If Not mPlayingList.Remove(act) Then Return res

        For Each generated In GetGeneratedOf(act)
            mGeneratedList.Remove(generated)

            If mPlayingList.Remove(generated) Then
                res.Stopping.Add(generated)
            End If
        Next

        mPassedOver.Add(act)
        SkipDependants(act)

        If act Is PlaybackStatus.ActiveMainProducer OrElse act Is PlaybackStatus.ActiveMainAction Then
            ContinueMainWithout(act)
        End If

        If Not mIsNextChosen Then
            PlaybackStatus.NextAction = PassOverIdleRows(PlaybackStatus.NextAction)
        End If

        VerifyPlayingStatus()

        Return res
    End Function


    ''' <summary>
    ''' Remove all notifications relying on the given item.
    ''' </summary>
    Public Sub ClearNotification(item As IPlayerAction)
        mNotifications.ClearNotification(item)
    End Sub


    ''' <summary>
    ''' The operator moved the play position of a producer: move the playlist clock along with the main producer,
    ''' recalculate every running end as now plus what is left to play, then set the triggers again.
    ''' </summary>
    ''' <param name="producer">The producer the operator moved</param>
    ''' <param name="position">Where the operator moved it, read on the thread that moved it</param>
    ''' <remarks>
    ''' Runs on the worker. The other producers count from the positions the last tick read.
    ''' A trigger passed by a seek forward stays pending, also one the seek of its reference moved before the last
    ''' tick; the next tick catches it up (<see cref="CatchUpSkipped"/>). One moved after the playlist clock by a seek
    ''' back is pending again. A seek of a start not yet applied belongs to the run before it: only the triggers are
    ''' set again.
    ''' </remarks>
    Public Sub RecalculateNotifications(producer As ISoundProducer, position As TimeSpan)
        If Not PlaybackStatus.IsActive Then Return

        If producer IsNot Nothing AndAlso HasPlayPosition(producer) Then
            mPositions(producer) = position
        End If

        Dim mainProducer = PlaybackStatus.ActiveMainProducer
        If mainProducer IsNot Nothing AndAlso HasPlayPosition(mainProducer) Then
            PlaybackStatus.PlaylistTime = GetStartTime(mainProducer) +
                                          mPositions(mainProducer).TotalMilliseconds -
                                          ValuesOf(mainProducer).StartPosition.TotalMilliseconds
        End If

        For Each anchor In mAnchors.Values.Where(Function(a) HasPlayPosition(a.Action))
            anchor.CalculateEndTime(PlaybackStatus.PlaylistTime, mPositions(anchor.Action))
        Next

        mLastPlayTick = Math.Min(mLastPlayTick, PlaybackStatus.PlaylistTime)
        ReconcileTriggers(True)
    End Sub


    ''' <summary>
    ''' The UI thread has applied these starts (<see cref="AudioActions.StartNumbers"/>): from now on the play position
    ''' of each producer belongs to that start, so the playlist clock and a seek may follow it.
    ''' </summary>
    ''' <returns>Whether the playback flags changed: the started items play now</returns>
    ''' <remarks>Runs on the worker. A report of a start that a newer start has replaced is ignored.</remarks>
    Public Function ActionsStarted(startNumbers As IReadOnlyDictionary(Of IPlayerAction, Integer)) As Boolean
        Dim statusBefore = GetStatusFlags()

        For Each pair In startNumbers
            Dim number As Integer
            If mStartNumbers.TryGetValue(pair.Key, number) AndAlso number = pair.Value Then
                mApplied.Add(pair.Key)
            End If
        Next

        VerifyPlayingStatus()

        Return GetStatusFlags() <> statusBefore
    End Function


    ''' <summary>
    ''' A text or slide action has ended by itself (its text hidden, its slide replaced): it no longer runs, so a
    ''' pause leaves it, a reset does not stop it and its trigger may start it again.
    ''' </summary>
    ''' <param name="startNumber">The number of the start that ended (<see cref="AudioActions.StartNumbers"/>)</param>
    ''' <remarks>
    ''' Runs on the worker. A report of a start that a newer start has replaced, or that a stop or reset has ended
    ''' already, is ignored. A pause given before the report came has not paused it. The playback flags follow at the
    ''' next tick.
    ''' </remarks>
    Public Sub NotifyCueEnded(act As IPlayerAction, startNumber As Integer)
        Dim number As Integer
        If Not mStartNumbers.TryGetValue(act, number) OrElse number <> startNumber OrElse Not IsCue(act) Then Return

        Dim wasRunning = IsRunning(act)
        mRunningCues.Remove(act)
        mPausedCues.Remove(act)
        mPlayingList.Remove(act)

        If Not wasRunning Then Return

        If IsPaused(act) Then
            SetAnchorState(act, AnchorStates.Running)
        End If

        Logger.Information($"Action '{GetName(act)}' has ended by itself.")
    End Sub

#End Region


#Region " Structural utility "

    ''' <summary>
    ''' Set IsPlaying and IsSounding from what the library holds playing.
    ''' </summary>
    ''' <remarks>
    ''' Main-line text and slide actions do not count. A start counts once the UI thread has reported it applied
    ''' (<see cref="ActionsStarted"/>), a resume from the next tick on, a text or slide parallel until it has ended by
    ''' itself (<see cref="NotifyCueEnded"/>, seen at the next tick).
    ''' </remarks>
    Private Sub VerifyPlayingStatus()
        PlaybackStatus.IsPlaying = mPlayingList.Any(AddressOf IsPlayingHere)
        PlaybackStatus.IsSounding = mPlayingList.OfType(Of ISoundProducer)().Any(AddressOf IsPlayingHere)
    End Sub


    ''' <summary>
    ''' Whether the action plays on the parallel line.
    ''' </summary>
    Private Function IsParallel(act As IPlayerAction) As Boolean
        Return ValuesOf(act).ExecutionType = ExecutionTypes.Parallel
    End Function


    ''' <summary>
    ''' Whether the action is neither a sound nor an effect (a text or slide action): it ends by itself, unheard by the
    ''' library until the UI thread reports it (<see cref="NotifyCueEnded"/>).
    ''' </summary>
    Public Shared Function IsCue(act As IPlayerAction) As Boolean
        Return TypeOf act IsNot ISoundProducer AndAlso TypeOf act IsNot ISoundAutomation
    End Function


    ''' <summary>
    ''' The name of an action for the log, Nothing for none.
    ''' </summary>
    Private Function GetName(act As IPlayerAction) As String
        If act Is Nothing Then Return Nothing

        Return ValuesOf(act).Name
    End Function


    ''' <summary>
    ''' Whether the action's reference is one of the given actions.
    ''' </summary>
    Private Function IsDependantOf(act As IPlayerAction, references As ICollection(Of IPlayerAction)) As Boolean
        Dim reference = ValuesOf(act).ReferenceAction

        Return reference IsNot Nothing AndAlso references.Contains(reference)
    End Function


    ''' <summary>
    ''' The generated effects of the given producer that the library holds, waiting or running.
    ''' </summary>
    Private Function GetGeneratedOf(producer As IPlayerAction) As List(Of IPlayerAction)
        Return mGeneratedList.Where(Function(g) ValuesOf(g).ReferenceAction Is producer).ToList()
    End Function


    ''' <summary>
    ''' The flags the window depends on (the transport buttons, the keep-awake request), as one value to compare.
    ''' </summary>
    Private Function GetStatusFlags() As Integer
        Return If(PlaybackStatus.IsActive, 1, 0) Or
               If(PlaybackStatus.IsPlaying, 2, 0) Or
               If(PlaybackStatus.IsManuallyPaused, 4, 0) Or
               If(PlaybackStatus.IsSounding, 8, 0)
    End Function

#End Region


#Region " Playback utility "

    ''' <summary>
    ''' Start waiting for the triggers.
    ''' </summary>
    Private Function StartWaiting() As AudioActions
        ' Do nothing, this is a placeholder
        Return New AudioActions()
    End Function


    ''' <summary>
    ''' Prepare for playing back a file or automation on the main line as defined by action.
    ''' </summary>
    ''' <param name="interruptType">
    ''' Defines intervention type. Can be:
    ''' - <see cref="ExecutionTypes.MainStopAll"/> (used for Again command)
    ''' - <see cref="ExecutionTypes.MainStopPrev"/> (used for double-click)
    ''' - <see cref="ExecutionTypes.MainContinuePrev"/> (meaning "goes as planned"),
    ''' but also action's <see cref="IPlayerAction.ExecutionType"/> is taken into account.
    ''' </param>
    ''' <remarks>
    ''' THe action is added to <see cref="mPlayingList"/>, if it is a producer or an automation, once.
    '''
    ''' If this is a sound producer, and we're interrupting from UI, stop
    ''' all sounds on the main line.
    '''
    ''' Any other item (an effect, text, PowerPoint) stops only what its own execution type says.
    '''
    ''' A producer that cannot start (<see cref="ISoundProducer.CheckCanStart"/>) still stops what its start stops; then
    ''' it is passed over with its dependants and "Next" plays the first action after it that is not an effect row acting
    ''' only on it.
    '''
    ''' A cross-fade start by its trigger or by "Next" does not stop the previous main tracks: each fades out by its
    ''' generated fade-out, which ends it (<see cref="FadeOutPrevious"/>); a double-click or "Play again" stops them at
    ''' once. Any later main track start ends a fade still running at once.
    ''' </remarks>
    ''' <param name="catchUpFrom">
    ''' When a catch-up starts it: the trigger time it is caught up from [playlist ms]; Nothing for a start now
    ''' </param>
    Private Function PlayMain(
        act As IPlayerAction, interruptType As ExecutionTypes, Optional catchUpFrom As Double? = Nothing) As AudioActions

        Dim res = New AudioActions()
        Dim values = ValuesOf(act)

        If Not values.CanExecute Then Return res

        Dim asProducer = TryCast(act, ISoundProducer)
        Dim isProducer = asProducer IsNot Nothing
        Dim interrupt = If(isProducer, interruptType, values.ExecutionType)
        Dim isCrossFade = isProducer AndAlso
                          values.ExecutionType = ExecutionTypes.MainCrossFade AndAlso
                          (interrupt = ExecutionTypes.MainContinuePrev OrElse interrupt = ExecutionTypes.MainCrossFade)

        ' A new main track ends a cross-fade that still runs: the track fading out stops at once
        If isProducer Then
            EndFadingOut(res)
        End If

        ' Check what to stop.
        ' A cross-fade start (by its trigger or by "Next") lets the previous main tracks fade out.
        ' The parallels that keep playing keep their dependants.
        Dim StopAllSoundsTypes = {ExecutionTypes.MainStopAll}
        Dim StopMainKeepParTypes = {ExecutionTypes.MainStopPrev, ExecutionTypes.MainCrossFade}

        If StopAllSoundsTypes.Contains(interrupt) OrElse StopAllSoundsTypes.Contains(values.ExecutionType) Then
            StopAllSounds(res)
            mNotifications.Clear()

        ElseIf isCrossFade Then
            FadeOutPrevious(asProducer, res, catchUpFrom)

        ElseIf StopMainKeepParTypes.Contains(interrupt) OrElse StopMainKeepParTypes.Contains(values.ExecutionType) Then
            StopMainSounds(res)

            For Each stopped In res.Stopping
                mNotifications.ClearDependentNotification(stopped)
            Next
        End If

        ' A producer that cannot start is passed over; what its start stopped stays stopped
        If isProducer AndAlso Not CanStart(asProducer, res) Then
            mNotifications.ActionStarted(act)
            mPassedOver.Add(act)
            SkipDependants(asProducer)
            ContinueMainWithout(asProducer)
            PlaybackStatus.NextAction = PassOverIdleRows(values.NextAction)
            mLastStartedMain = act
            mIsNextChosen = False
            mParallelOwner = act
            OfferParallels()

            Return res
        End If

        mPassedOver.Remove(act)

        ' Only add audio-related actions to the internal list; a text or slide action runs until it ends by itself
        Dim isAudio = isProducer OrElse TryCast(act, ISoundAutomation) IsNot Nothing
        If isAudio AndAlso Not mPlayingList.Contains(act) Then
            mPlayingList.Add(act)
        ElseIf Not isAudio Then
            mRunningCues.Add(act)
        End If

        ' Generate in-out effects
        If isProducer Then
            DropStaleGenerated(asProducer, res)
        End If

        If isProducer AndAlso values.ExecutionType = ExecutionTypes.MainCrossFade Then
            AddGenerated(asProducer, CreateFadeInEffect(asProducer), res)
        End If

        If isProducer AndAlso AddFadeOutEffects(asProducer, res) Then
            mNotifications.RemoveTriggeredNotifications()
        End If

        ' Update actions
        If isProducer Then
            res.StartingProducers.Add(asProducer)
            PlaybackStatus.SetMainProducer(asProducer)
        Else
            res.StartingNonProducers.Add(act)
            PlaybackStatus.SetMainAction(act, True)
        End If

        mLastStartedMain = act
        mIsNextChosen = False

        If TryCast(act, ISoundAutomation) Is Nothing Then
            mParallelOwner = act
            OfferParallels()
        End If

        Return res
    End Function


    ''' <summary>
    ''' Play a file in parallel with the main line.
    ''' </summary>
    ''' <remarks>
    ''' Add the action to <see cref="mPlayingList"/>, once.
    ''' </remarks>
    Private Function PlayParallel(act As IPlayerAction) As AudioActions
        Dim res = New AudioActions()

        ' Not playable, ignore
        If Not ValuesOf(act).CanExecute Then Return res

        Dim asProducer = TryCast(act, ISoundProducer)

        If asProducer IsNot Nothing AndAlso Not CanStart(asProducer, res) Then
            mNotifications.ActionStarted(act)
            mPassedOver.Add(act)
            SkipDependants(asProducer)

            Return res
        End If

        mPassedOver.Remove(act)

        If Not mPlayingList.Contains(act) Then
            mPlayingList.Add(act)
        End If

        If asProducer IsNot Nothing Then
            res.StartingProducers.Add(asProducer)
        Else
            res.StartingNonProducers.Add(act)
        End If

        Return res
    End Function


    ''' <summary>
    ''' Whether a producer can start now (<see cref="ISoundProducer.CheckCanStart"/>); one that cannot goes to the UI
    ''' thread with what its check found, to be marked and told.
    ''' </summary>
    Private Shared Function CanStart(producer As ISoundProducer, res As AudioActions) As Boolean
        Dim check = producer.CheckCanStart()
        If check = StartChecks.CanStart Then Return True

        res.CannotStart(producer) = check
        Return False
    End Function


    ''' <summary>
    ''' A producer with a usable "play from here" mark begins at the mark, when the command uses it.
    ''' </summary>
    ''' <param name="mark">The usable mark given with the command, or Nothing</param>
    ''' <returns>The mark it starts from, Nothing if it starts as usual</returns>
    ''' <remarks>
    ''' The caller moves the start time back by the skipped part: the action is anchored as if it had started at its
    ''' start position and then been moved to the mark. So the playlist clock goes on from now, the end is now plus
    ''' what is left after the mark; the triggers whose time the mark skipped are caught up by
    ''' <see cref="CatchUpSkipped"/>.
    ''' </remarks>
    Private Function StartFromMark(act As IPlayerAction, mark As TimeSpan?, playActions As AudioActions) As TimeSpan?
        Dim producer = TryCast(act, ISoundProducer)
        If producer Is Nothing OrElse Not mark.HasValue Then Return Nothing

        playActions.StartPositions(producer) = mark.Value
        Logger.Information($"Action '{GetName(act)}' starts from its mark at {mark.Value}.")

        Return mark
    End Function


    ''' <summary>
    ''' Tell the operator how a start from the mark went: the action plays from the mark, or the catch-up has cut it
    ''' at once (a cross-fade or a stopping effect whose time the mark skipped), so it does not play at all.
    ''' </summary>
    Private Sub ReportStartFromMark(act As IPlayerAction, mark As TimeSpan, playActions As AudioActions)
        Dim isPlaying = playActions.GetStartingActions().Contains(act)
        Dim message = If(isPlaying, CommandMessages.StartedFromMark, CommandMessages.EndedBeforeMark)

        If Not isPlaying Then
            Logger.Information($"Action '{GetName(act)}' has already ended by its mark at {mark}: not started.")
        End If

        InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogCommandExecuted(message, GetName(act), mark)
    End Sub


    ''' <summary>
    ''' Bring the show to where it would be now: every trigger whose time a start from the mark or a seek skipped
    ''' starts at once, as far along as it would be by now.
    ''' </summary>
    ''' <param name="chain">The action started from its mark, anchored already, or none; what is caught up joins it</param>
    ''' <param name="playActions">What the command or tick does so far; the catch-up is added to it</param>
    ''' <param name="tickStep">How far one tick moves the playlist clock past a trigger [ms]</param>
    ''' <remarks>
    ''' Skipped are the triggers of the chain whose time has passed (its dependants from start, before end and after
    ''' end) and the pending triggers on the playlist time that a seek has passed: by more than
    ''' <paramref name="tickStep"/>, or moved before the last tick. They are taken in their time order, so a later one
    ''' sees what an earlier one did: a cross-fade stops the marked action, which then does not start at all. A
    ''' trigger still in the future is set as usual. The clock triggers are not part of the chain: they are caught up
    ''' only when a seek has passed them. One passed by no more than <paramref name="tickStep"/> starts at its
    ''' beginning, as a tick would start it. An action this command stops (a dependant still playing from the
    ''' previous pass) is caught up like one that does not play.
    ''' </remarks>
    Private Sub CatchUpSkipped(chain As HashSet(Of IPlayerAction), playActions As AudioActions, tickStep As Double)
        Do
            Dim ofChain = mActionList.
                          Concat(mGeneratedList).
                          Where(Function(a) IsDependantOf(a, chain) AndAlso
                                            Not chain.Contains(a) AndAlso
                                            Not IsRunning(a)).
                          Select(Function(a) mNotifications.GetTriggerInfo(a, False)).
                          Where(Function(ni) ni IsNot Nothing AndAlso
                                             Not ni.IsAbsolute AndAlso
                                             ni.Trigger.Action IsNot Nothing AndAlso
                                             chain.Contains(ni.Trigger.Action) AndAlso
                                             ni.Position < PlaybackStatus.PlaylistTime).
                          OrderBy(Function(ni) ni.Position).
                          FirstOrDefault()
            Dim passed = mNotifications.GetPassedTriggers(
                Math.Max(PlaybackStatus.PlaylistTime - tickStep, mLastPlayTick)).FirstOrDefault()
            Dim isPassed = passed IsNot Nothing AndAlso (ofChain Is Nothing OrElse passed.Position <= ofChain.Position)
            Dim skipped = If(isPassed, passed, ofChain)
            If skipped Is Nothing Then Exit Do

            Dim startTime = skipped.Position

            If isPassed Then
                mNotifications.ClearNotification(skipped.Action)
                If Not IsTriggerUsable(skipped.Action) Then Continue Do
            End If

            ' Passed by no more than a tick: it starts as a tick starts it
            If PlaybackStatus.PlaylistTime - startTime <= tickStep Then
                startTime = PlaybackStatus.PlaylistTime
            End If

            chain.Add(skipped.Action)
            chain.UnionWith(CatchUp(skipped.Action, startTime, playActions))
        Loop
    End Sub


    ''' <summary>
    ''' Start an action whose trigger time a start from the mark or a seek skipped, as far along as it would be by now.
    ''' </summary>
    ''' <param name="act">The skipped action</param>
    ''' <param name="startTime">Its trigger time, in the past or now [playlist ms]</param>
    ''' <param name="playActions">What the command or tick does so far; this start is added to it</param>
    ''' <returns>The actions an ended effect stopped, besides <paramref name="act"/>: they belong to the chain</returns>
    ''' <remarks>
    ''' It starts as its trigger would have started it (a cross-fade stops the main line), anchored at its trigger
    ''' time. A file or an effect with a duration that would have ended by now is not started, it ends at once: its
    ''' dependants count from that end, and an effect that stops its targets has stopped them. An effect without a
    ''' duration holds its last value, so it starts however far along. Anything else (text, PowerPoint) starts
    ''' as usual: it has no position.
    ''' </remarks>
    Private Function CatchUp(
        act As IPlayerAction, startTime As Double, playActions As AudioActions) As IEnumerable(Of IPlayerAction)
        Dim ended As New List(Of IPlayerAction)()
        Dim values = ValuesOf(act)
        Dim res = If(IsParallel(act), PlayParallel(act), PlayMain(act, values.ExecutionType, startTime))
        playActions.Merge(res)

        If Not res.GetStartingActions().Contains(act) Then Return ended

        Dim offset = PlaybackStatus.PlaylistTime - startTime
        AnchorStart(act, startTime, playActions)
        mNotifications.ActionStarted(act)

        Dim length = GetPlayedLength(values)

        If length.HasValue AndAlso offset >= length.Value Then
            Logger.Information($"Action '{values.Name}' would have ended {offset - length.Value} ms ago: not started.")
            EndCaughtUp(act, playActions)
            ended.AddRange(StopTargetsOfEnded(act, startTime + length.Value, playActions))
        Else
            Logger.Information($"Action '{values.Name}' starts {offset} ms along, caught up.")
            SetCatchUpPosition(values, offset, playActions)
            RecordStartPosition(act, playActions)
        End If

        AddTriggers({act}, playActions)

        Return ended
    End Function


    ''' <summary>
    ''' How long an action plays after its start, if it ends by itself: a file with a known duration, its trimmed
    ''' part; an effect that stops its targets, its duration.
    ''' </summary>
    ''' <returns>Nothing if it does not end by itself (or is not audio)</returns>
    Private Shared Function GetPlayedLength(values As ActionValues) As Double?
        If Not values.HasDuration Then Return Nothing

        If TryCast(values.Action, ISoundProducer) IsNot Nothing Then
            Return (values.Duration - values.StopPosition - values.StartPosition).TotalMilliseconds
        End If

        If TryCast(values.Action, ISoundAutomation) IsNot Nothing Then
            Return values.Duration.TotalMilliseconds
        End If

        Return Nothing
    End Function


    ''' <summary>
    ''' Where a caught-up action begins: a file that far after its start position, an effect that far along; at no
    ''' offset, where it always begins.
    ''' </summary>
    Private Shared Sub SetCatchUpPosition(values As ActionValues, offset As Double, playActions As AudioActions)
        If offset <= 0 Then Return

        Dim act = values.Action
        Dim along = TimeSpan.FromMilliseconds(offset)

        If TryCast(act, ISoundProducer) IsNot Nothing Then
            playActions.StartPositions(act) = values.StartPosition + along
        ElseIf TryCast(act, ISoundAutomation) IsNot Nothing Then
            playActions.StartPositions(act) = along
        End If
    End Sub


    ''' <summary>
    ''' A caught-up action that would have ended by now ends at once, as <see cref="NotifyEndReached"/> ends it,
    ''' before it is started or while it plays.
    ''' </summary>
    ''' <param name="endTime">When a stopping effect ended it, before its own end [playlist ms]</param>
    ''' <remarks>
    ''' The actions started by this command are not playing yet: the main line falls back to those in
    ''' <see cref="mPlayingList"/>, whether playing yet or not.
    ''' </remarks>
    Private Sub EndCaughtUp(act As IPlayerAction, playActions As AudioActions, Optional endTime As Double? = Nothing)
        mPlayingList.Remove(act)

        If Not playActions.CancelStart(act) AndAlso Not mGeneratedList.Contains(act) Then
            playActions.Stopping.Add(act)
        End If

        mGeneratedList.Remove(act)

        ' As at a natural end: the clock follows the main track still playing, "Next" stays
        Dim nextAction = PlaybackStatus.NextAction

        If act Is PlaybackStatus.ActiveMainProducer Then
            PlaybackStatus.SetMainProducer(
                mPlayingList.OfType(Of ISoundProducer)().LastOrDefault(Function(a) Not IsParallel(a)))
        ElseIf act Is PlaybackStatus.ActiveMainAction Then
            PlaybackStatus.SetMainAction(mPlayingList.LastOrDefault(Function(a) Not IsParallel(a)), True)
        End If

        PlaybackStatus.NextAction = nextAction

        Dim anchor As TriggerReference = Nothing
        If mAnchors.TryGetValue(act, anchor) AndAlso anchor.State <> AnchorStates.Stopped Then
            anchor.UpdateEndTime()
            anchor.State = AnchorStates.Ended

            If endTime.HasValue Then
                EndIfCutShort(anchor, endTime.Value, 0)
            End If
        End If
    End Sub


    ''' <summary>
    ''' Whether an ended action stopped more than <paramref name="tolerance"/> before its predicted end; if so, its
    ''' anchor ends at <paramref name="endTime"/>, so the dependants count from the real end.
    ''' </summary>
    ''' <param name="endTime">When it ended [playlist ms]</param>
    ''' <param name="tolerance">How early a natural end may be reported (the clock of the last tick lags) [ms]</param>
    Private Shared Function EndIfCutShort(anchor As TriggerReference, endTime As Double, tolerance As Double) As Boolean
        If Not anchor.HasDuration OrElse anchor.EndTime - endTime <= tolerance Then Return False

        anchor.EndAt(endTime)

        Return True
    End Function


    ''' <summary>
    ''' An effect that stops its targets and would have ended by now has stopped them: those that were playing
    ''' when it ended end now.
    ''' </summary>
    ''' <param name="endTime">When the effect would have ended [playlist ms]</param>
    ''' <returns>The targets ended</returns>
    Private Function StopTargetsOfEnded(
        act As IPlayerAction, endTime As Double, playActions As AudioActions) As IEnumerable(Of IPlayerAction)
        Dim effect = TryCast(act, ISoundAutomation)
        If effect Is Nothing Then Return Enumerable.Empty(Of IPlayerAction)()

        Dim targets = ValuesOf(effect).Targets.
                      Where(Function(t) mPlayingList.Contains(t) AndAlso GetStartTime(t) <= endTime).
                      ToList()

        For Each target In targets
            Logger.Information($"Action '{GetName(target)}' would have been stopped by '{GetName(act)}' before the mark.")
            EndCaughtUp(target, playActions, endTime)
        Next

        Return targets
    End Function


    ''' <summary>
    ''' Adjust the playlist time as accurately as possible.
    ''' </summary>
    ''' <param name="status">Source of information</param>
    ''' <param name="defaultTimeStep">How much to add if there is no sound been played [milliseconds]</param>
    ''' <param name="played">The producers whose playback this tick has read (<see cref="mPositions"/>)</param>
    ''' <returns>New playlist time [milliseconds]</returns>
    ''' <remarks>
    ''' The clock follows the leading main track from its anchor (<see cref="GetStartTime"/>): a seek of the leader
    ''' moves the clock, a change of the leader does not. While the leader's start is not yet applied (its output may
    ''' still be opening) the clock waits for it: on wall time it would run ahead of the sound and then jump back.
    ''' It follows the position this tick read from the leader's playback, in one read on the player's thread: a
    ''' leader that has ended meanwhile (its position back at the start) gave none.
    ''' </remarks>
    Private Function AdjustPlaybackTime(
        status As PlaybackStatus, defaultTimeStep As Double, played As ICollection(Of IPlayerAction)) As Double

        With status
            If .ActiveMainProducer IsNot Nothing AndAlso IsStartPending(.ActiveMainProducer) Then
                Return .PlaylistTime

            ElseIf .ActiveMainProducer IsNot Nothing AndAlso played.Contains(.ActiveMainProducer) AndAlso
               Not IsPaused(.ActiveMainProducer) Then

                Dim duration = mPositions(.ActiveMainProducer).TotalMilliseconds -
                               ValuesOf(.ActiveMainProducer).StartPosition.TotalMilliseconds
                Return GetStartTime(.ActiveMainProducer) + duration

            ElseIf .IsActive AndAlso Not .IsManuallyPaused Then
                Return .PlaylistTime + defaultTimeStep

            Else
                Return .PlaylistTime
            End If
        End With
    End Function


    ''' <summary>
    ''' The playlist time at which the action's start position was (or would have been) played, as its anchor knows
    ''' it: a seek of any track moves the anchors of all that play along with the clock, so a producer that takes the
    ''' lead later goes on from the clock as it stands.
    ''' </summary>
    ''' <returns>The playlist time now for an action not started since the reset</returns>
    Private Function GetStartTime(act As IPlayerAction) As Double
        Dim anchor As TriggerReference = Nothing
        If mAnchors.TryGetValue(act, anchor) Then Return anchor.StartTime

        Return PlaybackStatus.PlaylistTime
    End Function


    ''' <summary>
    ''' Stop everything that plays here (<see cref="mPlayingList"/>) and the generated fades.
    ''' </summary>
    ''' <remarks>
    ''' A text or slide action on the main line is not here: a "Stop all" start leaves it alone, only a reset ends it
    ''' (<see cref="StopListedStillPlaying"/>).
    ''' </remarks>
    Private Sub StopAllSounds(res As AudioActions)
        For Each act In mPlayingList.ToList()
            res.Stopping.Add(act)
            SetAnchorState(act, AnchorStates.Stopped)
            mPlayingList.Remove(act)
        Next

        For Each act In mGeneratedList.ToList()
            mGeneratedList.Remove(act)
        Next
    End Sub


    ''' <summary>
    ''' Stop every text and slide action of the list still running (it stays playing after its start until it ends by
    ''' itself), so a new run can trigger each of them again.
    ''' </summary>
    ''' <remarks>
    ''' Only for a reset; also those the operator has paused. Stopping a slide action sends nothing to PowerPoint.
    ''' Anything else still playing that the library does not know is stopped by the UI thread
    ''' (<see cref="AudioActions.StopsAll"/>).
    ''' </remarks>
    Private Sub StopListedStillPlaying(res As AudioActions)
        Dim listed = mActionList.Where(Function(a) (mRunningCues.Contains(a) OrElse mPausedCues.Contains(a)) AndAlso
                                                   Not res.Stopping.Contains(a)).ToList()

        For Each act In listed
            res.Stopping.Add(act)
            SetAnchorState(act, AnchorStates.Stopped)
        Next
    End Sub


    Private Sub StopMainSounds(res As AudioActions)
        For Each mainAct In mPlayingList.Where(Function(a) Not IsParallel(a)).ToList()
            res.Stopping.Add(mainAct)
            SetAnchorState(mainAct, AnchorStates.Stopped)
            mPlayingList.Remove(mainAct)
        Next

        For Each act In mGeneratedList.ToList()
            mGeneratedList.Remove(act)
        Next
    End Sub


    ''' <summary>
    ''' An effect that ends with its targets (<see cref="ISoundAutomation.EndsWithTargets"/>) ends once none of them
    ''' plays or is paused here: it leaves the playing list and can be triggered again.
    ''' </summary>
    ''' <returns>The effects to stop</returns>
    ''' <remarks>
    ''' Decided from the library's own record (<see cref="mPlayingList"/> holds the started, playing and paused
    ''' actions) and the targets of the snapshot, not from the items, which the UI thread starts and stops meanwhile:
    ''' an effect starting with its targets is not ended before the UI thread has started them, a pause never ends it.
    ''' Parallel and main-line effects alike. A main-line effect that was the active main action hands that on to the
    ''' main action still playing; "Next" stays.
    ''' </remarks>
    Private Function EndFinishedEffects() As AudioActions
        Dim res As New AudioActions()
        Dim finished = mPlayingList.OfType(Of ISoundAutomation)().
                       Where(Function(e) e.EndsWithTargets AndAlso
                                         Not ValuesOf(e).Targets.Any(Function(t) mPlayingList.Contains(t))).
                       ToList()

        For Each effect In finished
            Logger.Information($"Effect '{GetName(effect)}' ended: its targets have stopped.")
            res.Stopping.Add(effect)
            mPlayingList.Remove(effect)
            mFadeCompanions.Remove(effect)
            SetAnchorState(effect, AnchorStates.Ended)

            If effect Is PlaybackStatus.ActiveMainAction Then
                Dim nextAction = PlaybackStatus.NextAction
                PlaybackStatus.SetMainAction(mPlayingList.LastOrDefault(Function(a) Not IsParallel(a)), True)
                PlaybackStatus.NextAction = nextAction
            End If
        Next

        Return res
    End Function


    ''' <summary>
    ''' A start on the main line during a pause ends it: what is paused here (tracks, parallels, effects) is finished
    ''' with and stops, so "Resume" has nothing left; its dependants get no more triggers from it. A paused text or
    ''' slide action of the main line goes on, as a main start leaves it.
    ''' </summary>
    Private Sub StopPaused(res As AudioActions)
        For Each act In mPlayingList.Where(AddressOf IsPaused).ToList()
            Logger.Information($"Paused action '{GetName(act)}' stopped: a main start ended the pause.")
            res.Stopping.Add(act)
            SetAnchorState(act, AnchorStates.Stopped)
            mNotifications.ClearDependentNotification(act)
            mPlayingList.Remove(act)
            mGeneratedList.Remove(act)
        Next

        ResumeCues(res)

        Dim producer = PlaybackStatus.ActiveMainProducer

        If producer IsNot Nothing AndAlso Not mPlayingList.Contains(producer) Then
            PlaybackStatus.SetMainProducer(Nothing)
        End If
    End Sub


    ''' <summary>
    ''' The text and slide actions of the main line paused by the operator go on, unless deleted meanwhile.
    ''' </summary>
    Private Sub ResumeCues(res As AudioActions)
        For Each act In mPausedCues.Where(Function(a) mActionList.Contains(a))
            res.Resuming.Add(act)
            SetAnchorState(act, AnchorStates.Running)
            mRunningCues.Add(act)
        Next

        mPausedCues.Clear()
    End Sub


    ''' <summary>
    ''' A cross-fade start lets the main tracks before it fade out: a track with a fade-out toward this start keeps
    ''' playing until the fade-out has ended it (a fade-out still waiting starts now); a track without one stops at once.
    ''' The main-line effects on a fading track run until it has ended; the other main-line rows stop at once.
    ''' </summary>
    ''' <param name="catchUpFrom">
    ''' For a catch-up, the time the cross-fade is caught up from: a waiting fade-out whose own time has passed is
    ''' caught up by itself; one still in the future is caught up from that time, as it would have started with the
    ''' cross-fade [playlist ms]
    ''' </param>
    Private Sub FadeOutPrevious(producer As ISoundProducer, res As AudioActions, catchUpFrom As Double?)
        Dim previous = mPlayingList.OfType(Of ISoundProducer)().
                       Where(Function(p) p IsNot producer AndAlso Not IsParallel(p)).
                       ToList()

        For Each prev In previous
            Dim fadeOuts = GetFadeOuts(prev)

            If fadeOuts.Any() Then
                Logger.Information($"Main action '{GetName(prev)}' fades out for the cross-fade of '{GetName(producer)}'.")
                mFadingOut.Add(prev)

                For Each fadeOut In fadeOuts.Where(Function(f) Not mPlayingList.Contains(f))
                    StartFadeOut(fadeOut, res, catchUpFrom)
                Next
            Else
                StopMainAction(prev, res)
            End If
        Next

        Dim rows = mPlayingList.Where(Function(a) Not IsParallel(a) AndAlso
                                                  TryCast(a, ISoundProducer) Is Nothing).ToList()

        For Each row In rows
            Dim effect = TryCast(row, ISoundAutomation)

            If effect IsNot Nothing AndAlso ValuesOf(effect).Targets.Any(Function(t) mFadingOut.Contains(t)) Then
                mFadeCompanions.Add(row)
            Else
                StopMainAction(row, res)
            End If
        Next
    End Sub


    ''' <summary>
    ''' A new main track ends a cross-fade still running at once: the tracks fading out, their fade-outs and the
    ''' effects on them stop.
    ''' </summary>
    Private Sub EndFadingOut(res As AudioActions)
        For Each prev In mFadingOut.Where(Function(p) mPlayingList.Contains(p)).ToList()
            Logger.Information($"Main action '{GetName(prev)}' was fading out: stopped by a new main start.")
            StopMainAction(prev, res)

            For Each fadeOut In GetFadeOuts(prev).Where(Function(f) mPlayingList.Contains(f))
                StopMainAction(fadeOut, res)
            Next
        Next

        For Each companion In mFadeCompanions.Where(Function(c) mPlayingList.Contains(c)).ToList()
            StopMainAction(companion, res)
        Next

        mFadingOut.Clear()
        mFadeCompanions.Clear()
    End Sub


    ''' <summary>
    ''' A track that was fading out has ended or was stopped: the effects that ran on it stop once none of their targets
    ''' plays.
    ''' </summary>
    Private Sub FadedOut(act As IPlayerAction, res As AudioActions)
        If Not mFadingOut.Remove(act) Then Return

        For Each companion In mFadeCompanions.ToList()
            Dim effect = TryCast(companion, ISoundAutomation)
            If ValuesOf(effect).Targets.Any(Function(t) t IsNot act AndAlso mPlayingList.Contains(t)) Then Continue For

            mFadeCompanions.Remove(companion)

            If mPlayingList.Contains(companion) Then
                StopMainAction(companion, res)
            End If
        Next
    End Sub


    ''' <summary>
    ''' The generated fade-outs of a main producer, waiting or running.
    ''' </summary>
    Private Function GetFadeOuts(producer As IPlayerAction) As List(Of ISoundAutomation)
        Return GetGeneratedOf(producer).
               OfType(Of ISoundAutomation)().
               Where(Function(g) ValuesOf(g).DelayType = DelayTypes.TimedBeforeEnd).
               ToList()
    End Function


    ''' <summary>
    ''' Start a waiting fade-out with the cross-fade: now, or for a catch-up as far along as it would be (one whose own
    ''' time has passed is left to the catch-up).
    ''' </summary>
    Private Sub StartFadeOut(fadeOut As ISoundAutomation, res As AudioActions, catchUpFrom As Double?)
        If Not catchUpFrom.HasValue Then
            StartGenerated(fadeOut, res)
            Return
        End If

        Dim trigger = mNotifications.GetTriggerInfo(fadeOut, False)
        If trigger Is Nothing OrElse trigger.Position < PlaybackStatus.PlaylistTime Then Return

        CatchUp(fadeOut, catchUpFrom.Value, res)
    End Sub


    ''' <summary>
    ''' Start a generated effect now, ahead of its trigger.
    ''' </summary>
    Private Sub StartGenerated(effect As ISoundAutomation, res As AudioActions)
        res.Merge(PlayParallel(effect))
        AnchorStart(effect, PlaybackStatus.PlaylistTime, res)
        mNotifications.ActionStarted(effect)
    End Sub


    ''' <summary>
    ''' Stop one playing action at once; its dependants get no more triggers from it.
    ''' </summary>
    Private Sub StopMainAction(act As IPlayerAction, res As AudioActions)
        res.Stopping.Add(act)
        SetAnchorState(act, AnchorStates.Stopped)
        mPlayingList.Remove(act)
        mNotifications.ClearDependentNotification(act)
    End Sub


    ''' <summary>
    ''' A manual restart stops the parallels that still play from the action's previous pass: its dependants and
    ''' theirs, on either line, that are parallel. They are triggered again from the new start.
    ''' </summary>
    ''' <remarks>The main-line dependants are left to the interrupt type of the start.</remarks>
    Private Sub StopParallelDependants(act As IPlayerAction, res As AudioActions)
        Dim chain As New HashSet(Of IPlayerAction) From {act}
        Dim found = chain.ToList()

        While found.Any()
            found = mActionList.Where(Function(a) IsDependantOf(a, chain) AndAlso Not chain.Contains(a)).ToList()
            chain.UnionWith(found)
        End While

        For Each dependant In mPlayingList.Where(Function(a) a IsNot act AndAlso
                                                             IsParallel(a) AndAlso
                                                             chain.Contains(a)).ToList()
            Logger.Information($"Parallel '{GetName(dependant)}' of the previous pass of '{GetName(act)}' stopped by the restart.")
            res.Stopping.Add(dependant)
            SetAnchorState(dependant, AnchorStates.Stopped)
            mNotifications.ClearDependentNotification(dependant)
            mPlayingList.Remove(dependant)
        Next
    End Sub


    ''' <summary>
    ''' Stop an action that was deleted from the playlist, playing or paused, with its generated effects.
    ''' </summary>
    ''' <remarks>A paused text or slide action of the main line is left as it is (not resumed).</remarks>
    Private Sub StopDeleted(act As IPlayerAction, res As AudioActions)
        If mPlayingList.Remove(act) OrElse mRunningCues.Remove(act) Then
            res.Stopping.Add(act)
        End If

        For Each generated In GetGeneratedOf(act)
            mGeneratedList.Remove(generated)

            If mPlayingList.Remove(generated) Then
                res.Stopping.Add(generated)
            End If
        Next

        SetAnchorState(act, AnchorStates.Stopped)
        mNotifications.ClearDependentNotification(act)
        PlaybackStatus.ForgetAction(act)
    End Sub


    ''' <summary>
    ''' A producer that could not start gives its dependants no trigger: its anchor (also one of an earlier start) counts
    ''' as stopped, and their pending triggers are dropped.
    ''' </summary>
    Private Sub SkipDependants(producer As ISoundProducer)
        Logger.Warning($"Action '{GetName(producer)}' cannot start: passed over with its dependants.")
        SetAnchorState(producer, AnchorStates.Stopped)
        mNotifications.ClearDependentNotification(producer)
    End Sub


    ''' <summary>
    ''' The main line goes on without a producer that could not start: the playlist clock follows the main producer
    ''' still playing (or runs on its own), "Play again" tries the producer again; "Next" stays as it is.
    ''' </summary>
    Private Sub ContinueMainWithout(producer As ISoundProducer)
        Dim nextAction = PlaybackStatus.NextAction
        Dim mainLine = mPlayingList.Where(Function(a) Not IsParallel(a)).ToList()

        If producer Is PlaybackStatus.ActiveMainAction Then
            PlaybackStatus.SetMainAction(mainLine.LastOrDefault(), True)
        End If

        PlaybackStatus.SetMainProducer(mainLine.OfType(Of ISoundProducer)().LastOrDefault())
        PlaybackStatus.LastMainProducer = producer
        PlaybackStatus.NextAction = nextAction
    End Sub


    ''' <summary>
    ''' After an edit, "Next" plays the first enabled main action after the one started last; if that one was
    ''' deleted, from the first of its old followers still in the list.
    ''' </summary>
    ''' <param name="list">The edited list</param>
    ''' <param name="kept">The same items, for a fast look-up</param>
    ''' <remarks>Before anything was started, the rule of <see cref="SetActiveActions"/> stays.</remarks>
    Private Sub SetNextAfterLastStarted(list As List(Of IPlayerAction), kept As HashSet(Of IPlayerAction))
        If mLastStartedMain Is Nothing Then Return

        PlaybackStatus.NextAction = GetMainAfter(mLastStartedMain, list, kept)
    End Sub


    ''' <summary>
    ''' The first enabled main action after the given one; if that one was deleted, from the first of its old followers
    ''' still in the list. Effect rows that act only on producers passed over are passed over too.
    ''' </summary>
    ''' <param name="list">The list as it is now</param>
    ''' <param name="kept">The same items, for a fast look-up</param>
    ''' <returns>Nothing when no main action follows</returns>
    ''' <remarks>
    ''' A deleted action keeps the values it had in the last snapshot that held it. The effect rows below a deleted (or
    ''' disabled) track act on the track above it, as the structure arranges them.
    ''' </remarks>
    Private Function GetMainAfter(
        act As IPlayerAction, list As List(Of IPlayerAction), kept As HashSet(Of IPlayerAction)) As IPlayerAction

        Dim fromIndex As Integer

        If kept.Contains(act) Then
            fromIndex = list.IndexOf(act) + 1
        Else
            ' A deleted action still refers to its old followers
            Dim follower = ValuesOf(act).NextAction
            While follower IsNot Nothing AndAlso Not kept.Contains(follower)
                follower = ValuesOf(follower).NextAction
            End While

            fromIndex = If(follower Is Nothing, list.Count, list.IndexOf(follower))
        End If

        Return PassOverIdleRows(list.Skip(fromIndex).FirstOrDefault(
            Function(a) Not IsParallel(a) AndAlso ValuesOf(a).IsEnabled AndAlso ValuesOf(a).CanExecute))
    End Function


    ''' <summary>
    ''' From the given main action on, the first one that is not an effect row acting only on producers that could not
    ''' start (<see cref="mPassedOver"/>); Nothing for none.
    ''' </summary>
    Private Function PassOverIdleRows(act As IPlayerAction) As IPlayerAction
        While act IsNot Nothing AndAlso ActsOnPassedOverOnly(act)
            act = ValuesOf(act).NextAction
        End While

        Return act
    End Function


    ''' <summary>
    ''' Whether the action is a main-line effect row with targets, none of which could start.
    ''' </summary>
    Private Function ActsOnPassedOverOnly(act As IPlayerAction) As Boolean
        Dim values = ValuesOf(act)

        Return TypeOf act Is ISoundAutomation AndAlso
               values.ExecutionType <> ExecutionTypes.Parallel AndAlso
               values.Targets.Count > 0 AndAlso
               values.Targets.All(Function(t) mPassedOver.Contains(t))
    End Function


    ''' <summary>
    ''' The first main producer after the given main action, Nothing for none.
    ''' </summary>
    ''' <remarks>
    ''' The main-line rows between them (effect rows, text and PowerPoint cues) are passed; comments, disabled rows and
    ''' parallels are never on the main line (<see cref="IPlayerAction.NextAction"/>).
    ''' </remarks>
    Private Function GetNextMainProducer(act As IPlayerAction) As ISoundProducer
        Dim follower = ValuesOf(act).NextAction

        While follower IsNot Nothing AndAlso TypeOf follower IsNot ISoundProducer
            follower = ValuesOf(follower).NextAction
        End While

        Return TryCast(follower, ISoundProducer)
    End Function


    ''' <summary>
    ''' The next main producer after the given one when it cross-fades into it, otherwise Nothing.
    ''' </summary>
    Private Function GetCrossFadeAfter(producer As ISoundProducer) As ISoundProducer
        Dim nextProducer = GetNextMainProducer(producer)
        If nextProducer Is Nothing OrElse ValuesOf(nextProducer).ExecutionType <> ExecutionTypes.MainCrossFade Then Return Nothing

        Return nextProducer
    End Function


    ''' <summary>
    ''' Generate the fade-outs of a main producer if the next main producer after it cross-fades.
    ''' </summary>
    ''' <returns>Whether fade-outs were generated</returns>
    Private Function AddFadeOutEffects(producer As ISoundProducer, res As AudioActions) As Boolean
        Dim crossFade = GetCrossFadeAfter(producer)
        If crossFade Is Nothing Then Return False

        For Each fadeOut In CreateFadeOutEffects(producer, ValuesOf(crossFade).DelayBefore)
            AddGenerated(producer, fadeOut, res)
        Next

        Return True
    End Function


    ''' <summary>
    ''' Hold a generated effect of the producer: the library takes its values once, they never change. The producer's
    ''' new list of generated effects goes to the UI thread.
    ''' </summary>
    Private Sub AddGenerated(producer As ISoundProducer, effect As IPlayerAction, res As AudioActions)
        mValues(effect) = ActionValues.Take(effect)
        mGeneratedList.Add(effect)
        SetGeneratedOf(producer, GetGeneratedEffects(producer).Concat({CType(effect, ISoundAutomation)}).ToList(), res)
    End Sub


    ''' <summary>
    ''' After an edit, add or drop the fade-outs not yet started where the main producer that now follows a playing main
    ''' producer has become or has stopped being a cross-fade.
    ''' </summary>
    ''' <remarks>A fade-out keeps its length: a cross-fade length changed by the edit applies from the next start.</remarks>
    Private Sub UpdateFadeOuts(res As AudioActions)
        Dim mainProducers = mPlayingList.OfType(Of ISoundProducer)().
                            Where(Function(p) Not IsParallel(p)).
                            ToList()

        For Each producer In mainProducers
            Dim fadeOuts = GetFadeOuts(producer)
            If fadeOuts.Any(Function(f) mPlayingList.Contains(f)) Then Continue For

            Dim isFadeWanted = GetCrossFadeAfter(producer) IsNot Nothing
            If isFadeWanted = fadeOuts.Any() Then Continue For

            DropGenerated(producer, fadeOuts, res)
            AddFadeOutEffects(producer, res)
        Next
    End Sub


    ''' <summary>
    ''' Drop the generated effects of the producers at rest: neither playing nor paused, and none of their generated
    ''' effects pending or running. Their next start makes new ones.
    ''' </summary>
    Private Sub DropGeneratedAtRest(res As AudioActions)
        For Each producer In mActionList.OfType(Of ISoundProducer)().Where(Function(p) Not mPlayingList.Contains(p))
            Dim generated = GetGeneratedEffects(producer).ToList()
            If generated.Count = 0 OrElse generated.Any(AddressOf IsGeneratedActive) Then Continue For

            DropGenerated(producer, generated, res)
        Next
    End Sub


    ''' <summary>
    ''' A starting producer drops the generated effects of an earlier start that neither wait nor run any more.
    ''' </summary>
    Private Sub DropStaleGenerated(producer As ISoundProducer, res As AudioActions)
        DropGenerated(producer, GetGeneratedEffects(producer).Where(Function(g) Not IsGeneratedActive(g)).ToList(), res)
    End Sub


    ''' <summary>
    ''' Whether a generated effect runs or waits for its trigger.
    ''' </summary>
    Private Function IsGeneratedActive(effect As ISoundAutomation) As Boolean
        Return mPlayingList.Contains(effect) OrElse mNotifications.IsPending(effect)
    End Function


    ''' <summary>
    ''' Take the given generated effects from the producer and from the library.
    ''' </summary>
    ''' <remarks>The producer gets a new list: whoever reads the old one meanwhile reads it whole.</remarks>
    Private Sub DropGenerated(producer As ISoundProducer, effects As List(Of ISoundAutomation), res As AudioActions)
        If effects.Count = 0 Then Return

        For Each effect In effects
            mGeneratedList.Remove(effect)
        Next

        SetGeneratedOf(producer, GetGeneratedEffects(producer).Except(effects).ToList(), res)
    End Sub


    ''' <summary>
    ''' The generated effects of a producer as the library made them; none before its first start.
    ''' </summary>
    Private Function GetGeneratedEffects(producer As ISoundProducer) As IReadOnlyList(Of ISoundAutomation)
        Dim generated As IReadOnlyList(Of ISoundAutomation) = Nothing
        If mGeneratedOf.TryGetValue(producer, generated) Then Return generated

        Return New List(Of ISoundAutomation)()
    End Function


    ''' <summary>
    ''' Keep a new list of the producer's generated effects and give it to the UI thread, which sets it on the producer
    ''' before anything of the batch starts.
    ''' </summary>
    Private Sub SetGeneratedOf(
        producer As ISoundProducer, generated As IReadOnlyList(Of ISoundAutomation), res As AudioActions)

        mGeneratedOf(producer) = generated
        res.GeneratedEffects(producer) = generated
    End Sub


    ''' <summary>
    ''' Create a fade-in effect for the given producer.
    ''' </summary>
    Private Function CreateFadeInEffect(asProducer As ISoundProducer) As IPlayerAction
        Dim fadeIn = mEffectGenerator.Generate(
            GeneratedVolumeAutomationTypes.FadeIn, asProducer, ValuesOf(asProducer).DelayBefore)

        Return fadeIn
    End Function


    ''' <summary>
    ''' Create the fade-out of a main-line producer toward the cross-fade that follows it.
    ''' </summary>
    ''' <remarks>One fade-out: a track still fading out from an earlier cross-fade gets none from this start.</remarks>
    Private Function CreateFadeOutEffects(ref As ISoundProducer, duration As TimeSpan) As IEnumerable(Of IPlayerAction)
        Return {mEffectGenerator.Generate(GeneratedVolumeAutomationTypes.FadeOut, ref, duration)}
    End Function

#End Region


#Region " Notification utility "

    ''' <summary>
    ''' Check notifications for the global and starting actions.
    ''' </summary>
    ''' <param name="starting">A list of actions to check for references</param>
    ''' <param name="playActions">What the command or tick does so far</param>
    ''' <remarks>
    ''' A list of potential triggers are all actions that have one of <paramref name="starting"/>
    ''' as a reference.
    '''
    ''' Global parallels and wall-clock dependent items
    ''' are also added to the list of potential triggers.
    '''
    ''' Potential, because those already in <paramref name="starting"/> shall not come twice,
    ''' and those already playing are not triggered, unless <paramref name="playActions"/> stops them.
    ''' </remarks>
    Private Sub AddTriggers(starting As ICollection(Of IPlayerAction), playActions As AudioActions)
        Dim triggerList = mActionList.
                          Concat(mGeneratedList).
                          Where(Function(a) starting IsNot Nothing AndAlso IsDependantOf(a, starting) OrElse
                                            ValuesOf(a).DelayReference = DelayReferences.WallClock OrElse
                                            ValuesOf(a).DelayReference = DelayReferences.MainClock).
                          Except(starting).
                          Where(Function(a) Not IsRunning(a)).
                          ToList()

        mNotifications.SetNotificationTriggers(mLastWallTick, mLastPlayTick, triggerList, playActions.Stopping)
    End Sub


    ''' <summary>
    ''' Set all triggers again from the anchors and the current playlist, as a fresh start in this state would.
    ''' </summary>
    ''' <param name="keepPassed">Whether a pending trigger now at or before the last tick stays pending (a seek)</param>
    ''' <remarks>
    ''' Runs on a pool thread, inside the library operation that called it.
    ''' A trigger at or before the last tick is not set: it has fired or its time has passed.
    ''' Does nothing while the playlist is not active: the last ticks are stale then.
    ''' </remarks>
    Private Sub ReconcileTriggers(Optional keepPassed As Boolean = False)
        If Not PlaybackStatus.IsActive Then Return

        For Each anchor In mAnchors.Values.Where(Function(a) a.State = AnchorStates.Running OrElse
                                                             a.State = AnchorStates.Paused)
            anchor.UpdateEndTime()
        Next

        Dim candidates = mActionList.
                         Concat(mGeneratedList).
                         Where(Function(a) Not IsRunning(a)).
                         ToList()

        mNotifications.ReplaceTriggers(mLastWallTick, mLastPlayTick, candidates, keepPassed)
    End Sub


    ''' <summary>
    ''' The anchor of a started action its dependants can be triggered from: running or ended by itself.
    ''' </summary>
    ''' <returns>Nothing if not started since the reset, paused, or stopped by a command</returns>
    Private Function GetAnchor(act As IPlayerAction) As TriggerReference
        Dim anchor As TriggerReference = Nothing
        If Not mAnchors.TryGetValue(act, anchor) Then Return Nothing

        Return If(anchor.State = AnchorStates.Running OrElse anchor.State = AnchorStates.Ended, anchor, Nothing)
    End Function


    ''' <summary>
    ''' Anchor a start of the action at the given time and number it, so the UI thread can report it applied.
    ''' </summary>
    ''' <param name="startTime">When its start position was (or would have been) played [playlist ms]</param>
    Private Sub AnchorStart(act As IPlayerAction, startTime As Double, playActions As AudioActions)
        mLastStartNumber += 1
        mAnchors(act) = New TriggerReference(ValuesOf(act), startTime)
        mStartNumbers(act) = mLastStartNumber
        mApplied.Remove(act)
        playActions.StartNumbers(act) = mLastStartNumber
        RecordStartPosition(act, playActions)
    End Sub


    ''' <summary>
    ''' A producer's play position is where its start begins (the mark, a catch-up, or its start position) until the
    ''' first tick after the UI thread has started it reads its playback.
    ''' </summary>
    Private Sub RecordStartPosition(act As IPlayerAction, playActions As AudioActions)
        If TryCast(act, ISoundProducer) Is Nothing Then Return

        Dim position As TimeSpan
        If Not playActions.StartPositions.TryGetValue(act, position) Then
            position = ValuesOf(act).StartPosition
        End If

        mPositions(act) = position
    End Sub


    ''' <summary>
    ''' Set the state of the anchor of a started action; does nothing if it has none.
    ''' </summary>
    Private Sub SetAnchorState(act As IPlayerAction, state As AnchorStates)
        Dim anchor As TriggerReference = Nothing
        If Not mAnchors.TryGetValue(act, anchor) Then Return

        anchor.State = state
    End Sub


    ''' <summary>
    ''' Whether the action was started and the UI thread has not yet reported that start applied.
    ''' </summary>
    Private Function IsStartPending(act As IPlayerAction) As Boolean
        Dim anchor As TriggerReference = Nothing
        If Not mAnchors.TryGetValue(act, anchor) Then Return False

        Return anchor.State = AnchorStates.Running AndAlso Not mApplied.Contains(act)
    End Function


    ''' <summary>
    ''' Whether the play position of a started producer can be trusted: it is paused, or it plays the start the UI
    ''' thread has reported applied.
    ''' </summary>
    ''' <remarks>
    ''' Right after the start it cannot: the position is set later, on the UI thread; until then a restarted producer
    ''' still shows the position of its previous run. The position is the one the library knows
    ''' (<see cref="mPositions"/>).
    ''' </remarks>
    Private Function HasPlayPosition(act As IPlayerAction) As Boolean
        Dim anchor As TriggerReference = Nothing
        If TryCast(act, ISoundProducer) Is Nothing OrElse Not mAnchors.TryGetValue(act, anchor) Then Return False
        If Not mPositions.ContainsKey(act) Then Return False

        Return anchor.State = AnchorStates.Paused OrElse
               (anchor.State = AnchorStates.Running AndAlso mApplied.Contains(act) AndAlso mPlayingList.Contains(act))
    End Function


    ''' <summary>
    ''' Whether the action is playing or paused, so it cannot be triggered: the library has started it and has not
    ''' stopped it or heard it end.
    ''' </summary>
    ''' <remarks>
    ''' An action the library has stopped is not running, also while the UI thread has not yet stopped it.
    ''' </remarks>
    Private Function IsRunning(act As IPlayerAction) As Boolean
        Return mPlayingList.Contains(act) OrElse mRunningCues.Contains(act) OrElse mPausedCues.Contains(act)
    End Function


    ''' <summary>
    ''' Whether an action the library holds playing (<see cref="mPlayingList"/>) plays now: the UI thread has started
    ''' it (<see cref="ActionsStarted"/>) and it is not paused.
    ''' </summary>
    Private Function IsPlayingHere(act As IPlayerAction) As Boolean
        Dim anchor As TriggerReference = Nothing

        Return mApplied.Contains(act) AndAlso
               mAnchors.TryGetValue(act, anchor) AndAlso
               anchor.State = AnchorStates.Running
    End Function


    ''' <summary>
    ''' Whether the action was paused by the operator and waits for "Resume".
    ''' </summary>
    Private Function IsPaused(act As IPlayerAction) As Boolean
        Dim anchor As TriggerReference = Nothing

        Return mAnchors.TryGetValue(act, anchor) AndAlso anchor.State = AnchorStates.Paused
    End Function


    ''' <summary>
    ''' Check which actions had to be started since the last check due to triggers.
    ''' </summary>
    ''' <param name="tickStep">How far one tick moves the playlist clock [ms]: a trigger passed by more is caught up</param>
    ''' <remarks>
    ''' While the operator pauses, the playlist clock stands: only the wall clock is checked, and a trigger that a seek
    ''' passes meanwhile is caught up after the resume.
    ''' </remarks>
    Private Function GetTriggeredActions(tickStep As Double) As AudioActions
        Dim actions = New AudioActions()
        Dim curTime = mTimeService.GetCurrentTime()
        Dim isPaused = PlaybackStatus.IsManuallyPaused
        Dim playTime = If(isPaused, mLastPlayTick, PlaybackStatus.PlaylistTime)

        If Not isPaused Then
            CatchUpSkipped(New HashSet(Of IPlayerAction)(), actions, tickStep)
        End If

        Do
            ' Iterative check:
            ' - Check the trigger list
            ' - Start what's needed
            ' - Starting may add to trigger list
            Dim notif = mNotifications.CheckNotifications(mLastWallTick, curTime, mLastPlayTick, playTime)
            If Not notif.Any() Then Exit Do

            ' One fired before it in this batch may have started it already (a cross-fade starts its fade-out)
            For Each newAction In notif.Where(Function(a) Not mPlayingList.Contains(a) AndAlso IsTriggerUsable(a))
                actions.Merge(Play(newAction))
            Next
        Loop

        mLastWallTick = curTime
        mLastPlayTick = playTime

        Return actions
    End Function


    ''' <summary>
    ''' Whether an action whose trigger has fired starts: not when it was disabled after the trigger was set or when it
    ''' is already playing (the operator is told).
    ''' </summary>
    ''' <remarks>
    ''' Playing as the library knows it: started and neither paused, stopped nor ended (a text or slide action until it
    ''' has ended by itself).
    ''' </remarks>
    Private Function IsTriggerUsable(act As IPlayerAction) As Boolean
        If Not ValuesOf(act).IsEnabled Then
            Logger.Information($"Trigger of '{GetName(act)}' ignored, the action is disabled.")
            Return False
        End If

        If (mPlayingList.Contains(act) AndAlso Not IsPaused(act)) OrElse mRunningCues.Contains(act) Then
            InterfaceMapper.GetImplementation(Of IMessageLog)().LogTriggerMessage(
                "'{0}' is already playing, its trigger is ignored", ValuesOf(act).Text)
            Return False
        End If

        Return True
    End Function

#End Region

End Class
