Imports System.Collections.Specialized
Imports System.ComponentModel
Imports AudioPlayerLibrary
Imports PlayerActions


''' <summary>
''' Plays a <see cref="PlayerActionCollection"/> with the real <see cref="AudioPlaybackLibrary"/> the way
''' <see cref="AudioManager"/> does, but on the calling thread and in a fixed order: no thread pool, no timer.
''' </summary>
''' <remarks>
''' Time moves only in <see cref="AdvanceTo"/>: every playing <see cref="TestPlayerProducer"/> moves its
''' play position and the wall clock (<see cref="TestTimeService"/>) follows; then one tick runs.
''' Do not advance while the playback is paused.
''' </remarks>
Friend Class TestPlaybackDriver

#Region " Fields "

    Private ReadOnly mList As PlayerActionCollection


    ''' <summary>
    ''' Every producer ever started, also those deleted from the list since.
    ''' </summary>
    Private ReadOnly mProducers As New List(Of TestPlayerProducer)()


    ''' <summary>
    ''' Whether a list change asks for a reconcile at the end of the burst (<see cref="EditsDone"/>).
    ''' </summary>
    Private mIsChangePending As Boolean


    ''' <summary>
    ''' Producers whose start failed during <see cref="Process"/>; the library hears of them after its tick, as
    ''' <see cref="AudioManager"/> posts them.
    ''' </summary>
    Private ReadOnly mFailedStarts As New List(Of ISoundProducer)()


    ''' <summary>
    ''' Producers that ended during a library call or a <see cref="Process"/>; the library hears of them afterwards, as
    ''' <see cref="AudioManager"/> gives an end to the library as an operation of its own.
    ''' </summary>
    Private ReadOnly mEnded As New List(Of ISoundProducer)()


    ''' <summary>
    ''' Text and slide items that stopped playing by themselves, with the number of their start; the library hears of
    ''' them before the next tick or after the current call, as <see cref="AudioManager"/> posts them.
    ''' </summary>
    Private ReadOnly mCueEnds As New List(Of Tuple(Of IPlayerAction, Integer))()


    ''' <summary>
    ''' The text and slide items started or resumed, with the handler that notes their end.
    ''' </summary>
    Private ReadOnly mCueWatches As New Dictionary(Of IPlayerAction, PropertyChangedEventHandler)()


    ''' <summary>
    ''' The number of the last start of each text and slide item.
    ''' </summary>
    Private ReadOnly mCueStarts As New Dictionary(Of IPlayerAction, Integer)()

#End Region


#Region " PlaylistTime read-only property "

    Private mPlaylistTime As Double


    ''' <summary>
    ''' The playlist time the test has let run to [ms].
    ''' </summary>
    Public ReadOnly Property PlaylistTime As Double
        Get
            Return mPlaylistTime
        End Get
    End Property

#End Region


#Region " Properties "

    Public ReadOnly Property Library As New AudioPlaybackLibrary()


    ''' <summary>
    ''' Names of the items started so far, in order.
    ''' </summary>
    Public ReadOnly Property Started As New List(Of String)()


    ''' <summary>
    ''' Names of the items stopped so far (not paused), in order.
    ''' </summary>
    Public ReadOnly Property Stopped As New List(Of String)()


    ''' <summary>
    ''' The status after each tick or report of the starts that changed it (<see cref="TimerTickResult.IsStatusChanged"/>,
    ''' <see cref="AudioPlaybackLibrary.ActionsStarted"/>), as <see cref="AudioManager"/> reports it: "Active",
    ''' "Playing", "Paused" for the flags that are set.
    ''' </summary>
    Public ReadOnly Property StatusReports As New List(Of String)()


    ''' <summary>
    ''' Names of the items resumed so far, in order.
    ''' </summary>
    Public ReadOnly Property Resumed As New List(Of String)()


    ''' <summary>
    ''' The number of the last start of each item applied (<see cref="AudioActions.StartNumbers"/>).
    ''' </summary>
    Public ReadOnly Property StartNumbers As New Dictionary(Of IPlayerAction, Integer)()


    ''' <summary>
    ''' Whether the tick that follows a call runs before its actions are applied: the order the real worker often
    ''' takes, since <see cref="AudioManager"/> queues that tick at once while the UI thread applies the batch later.
    ''' False (the default): the actions are applied first.
    ''' </summary>
    Public Property IsTickFirst As Boolean

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Give the list to the library, as <see cref="AudioManager.SetPlaylist"/> does.
    ''' </summary>
    Public Sub New(list As PlayerActionCollection)
        mList = list
        AddHandler mList.CollectionChanged, AddressOf CollectionChangedHandler
        Process(Library.SetPlaylist(Snapshot()), False)
    End Sub

#End Region


#Region " Playback API "

    ''' <summary>
    ''' A start by the operator's command, "Next" unless given.
    ''' </summary>
    ''' <remarks>As <see cref="AudioManager.Play"/>: an edit not yet given to the library is given first.</remarks>
    Public Sub Play(act As IPlayerAction, interrupt As ExecutionTypes, Optional command As ManualStarts = ManualStarts.PlayNext)
        EditsDone()
        Process(Library.Play(act, interrupt, command, GetMark(act)))
    End Sub


    ''' <summary>
    ''' As <see cref="AudioManager.Restart"/> ("Again"): stop the item, then start it by hand.
    ''' </summary>
    Public Sub Restart(act As IPlayerAction, interrupt As ExecutionTypes)
        EditsDone()
        Process(Library.StopSingle(act))
        Process(Library.Play(act, interrupt, ManualStarts.PlayAgain, GetMark(act)))
    End Sub


    Public Sub StopSingle(act As IPlayerAction)
        Process(Library.StopSingle(act))
    End Sub


    ''' <summary>
    ''' As <see cref="AudioManager.Reset"/>: stop everything, without a tick.
    ''' </summary>
    Public Sub Reset()
        Process(Library.Reset(), False)
    End Sub


    Public Sub PauseAll()
        Process(Library.PauseAll())
    End Sub


    Public Sub ResumeAll()
        Process(Library.ResumeAll())
    End Sub


    ''' <summary>
    ''' Let the playlist clock run to the given time [ms].
    ''' </summary>
    Public Sub AdvanceTo(playlistTime As Double)
        Dim delta = playlistTime - mPlaylistTime

        For Each prod In mProducers.Where(Function(p) p.IsPlaying).ToList()
            prod.Progress(prod.PlayPosition + TimeSpan.FromMilliseconds(delta))
        Next

        mPlaylistTime = playlistTime
        TestTimeService.CurrentTime += delta
        Tick(delta)
    End Sub


    ''' <summary>
    ''' The producer reaches its end by itself.
    ''' </summary>
    Public Sub ReachEnd(prod As TestPlayerProducer)
        prod.ReachEnd()
        ProcessEnds()
    End Sub


    ''' <summary>
    ''' The operator moves the play position of a playing producer [ms]; the next tick follows.
    ''' </summary>
    ''' <param name="tickStep">The time step of that tick [ms]: a trigger passed by no more is not caught up</param>
    ''' <remarks>A main producer drives the playlist clock, which jumps along; the tick does not move it.</remarks>
    Public Sub Seek(prod As TestPlayerProducer, position As Double, Optional tickStep As Double = 0)
        If prod.ExecutionType <> ExecutionTypes.Parallel Then
            mPlaylistTime += position - prod.PlayPosition.TotalMilliseconds
        End If

        prod.PlayPosition = TimeSpan.FromMilliseconds(position)
        Tick(tickStep)
    End Sub


    ''' <summary>
    ''' A tick of the playback timer.
    ''' </summary>
    ''' <remarks>
    ''' An end raised meanwhile (an effect that stops its targets) is passed to the library after the tick; a text or
    ''' slide item that has ended by itself since the last call, before it.
    ''' </remarks>
    Public Sub Tick(stepMs As Double)
        ProcessCueEnds()
        Dim res = Library.AdvancePlaylistTime(stepMs)

        If res.IsStatusChanged Then
            StatusReports.Add(DescribeStatus())
        End If

        If res.HasActions Then
            Process(res.Actions)
        End If

        ProcessEnds()
    End Sub

#End Region


#Region " Edit API "

    ''' <summary>
    ''' The UI command that edited the list has finished: the end of a burst of list and item changes.
    ''' </summary>
    ''' <remarks>
    ''' As the call <see cref="AudioManager"/> posts once per burst: if a change of the burst can affect the
    ''' triggers or the structure, the library gets a snapshot of the list, and the returned actions are processed
    ''' without a tick.
    ''' </remarks>
    Public Sub EditsDone()
        If Not mIsChangePending Then Return

        mIsChangePending = False
        Process(Library.PlaylistChanged(Snapshot()), False)
    End Sub


    ''' <summary>
    ''' The test has set the targets of an effect by hand: give the library a snapshot, as the edit that arranges the
    ''' structure would (a change of the targets raises no list event).
    ''' </summary>
    Public Sub TargetsChanged()
        mIsChangePending = True
        EditsDone()
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' As <see cref="AudioManager"/>.ActionListChangedHandler: note the change, the library is called once per
    ''' burst (<see cref="EditsDone"/>).
    ''' </summary>
    Private Sub CollectionChangedHandler(sender As Object, args As NotifyCollectionChangedEventArgs)
        Dim pargs = CType(args, PlayerNotifyCollectionChangedEventArgs)
        If Not PlayerActionCollection.CanAffectTriggers(pargs) AndAlso
           Not PlayerActionCollection.CanAffectStructure(pargs) Then Return

        mIsChangePending = True
    End Sub


    ''' <summary>
    ''' As <see cref="AudioManager"/>: recalculate after a seek with the position read here, the timer ticks later.
    ''' </summary>
    Private Sub PositionChangedHandler(sender As ISoundProducer)
        Library.RecalculateNotifications(sender, sender.PlayPosition)
    End Sub


    Private Sub EndReachedHandler(sender As ISoundProducer)
        mEnded.Add(sender)
    End Sub


    Private Sub StartFailedHandler(sender As ISoundProducer)
        mFailedStarts.Add(sender)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' What <see cref="AudioManager"/>.ProcessActions does, in one of the two orders the real worker takes: apply,
    ''' tick, report the starts; or, when <see cref="IsTickFirst"/>, tick, apply, report. The manager queues its
    ''' immediate tick before the report of the starts, so the report never comes before that tick. A failed start and
    ''' an end raised meanwhile are passed to the library after that.
    ''' </summary>
    Private Sub Process(actions As AudioActions, Optional withTick As Boolean = True)
        If withTick AndAlso IsTickFirst Then
            Tick(0)
        End If

        For Each pair In actions.GeneratedEffects
            pair.Key.GeneratedEffects = pair.Value
        Next

        For Each pair In actions.CannotStart
            pair.Key.ReportCannotStart(pair.Value)
        Next

        ' As the manager: a cue that has ended by itself before the pause is not paused
        For Each act In actions.Pausing
            If UnwatchCue(act) OrElse act.IsPlaying OrElse Not AudioPlaybackLibrary.IsCue(act) Then
                act.Stop(True)
            End If
        Next

        Dim stopping = actions.Stopping.ToList()

        ' As the manager: a reset also stops what still plays without the library knowing it
        If actions.StopsAll Then
            stopping.AddRange(mList.Items.Cast(Of IPlayerAction)().Where(Function(a) a.IsPlaying AndAlso
                                                                                     Not stopping.Contains(a)).ToList())
        End If

        For Each act In stopping
            UnwatchCue(act)
            act.Stop(False)
            Stopped.Add(act.Name)
        Next

        For Each act In actions.StartingProducers
            Dim position As TimeSpan
            Watch(act)

            If actions.StartPositions.TryGetValue(act, position) Then
                act.PrepareStartAt(position)
            Else
                act.PrepareStart()
            End If
        Next

        For Each act In actions.StartingNonProducers
            Dim position As TimeSpan
            Dim effect = TryCast(act, ISoundAutomation)

            If effect IsNot Nothing AndAlso actions.StartPositions.TryGetValue(act, position) Then
                effect.PrepareStartAt(position)
            Else
                act.PrepareStart()
            End If

            act.Start()
            Started.Add(act.Name)

            Dim number As Integer
            If AudioPlaybackLibrary.IsCue(act) AndAlso actions.StartNumbers.TryGetValue(act, number) Then
                mCueStarts(act) = number
                WatchCue(act, number)
            End If
        Next

        For Each act In actions.StartingProducers
            act.Start()
            Started.Add(act.Name)
        Next

        For Each act In actions.Resuming.Where(AddressOf AudioManager.IsResumable)
            act.Start()
            Resumed.Add(act.Name)

            Dim number As Integer
            If mCueStarts.TryGetValue(act, number) Then
                WatchCue(act, number)
            End If
        Next

        If withTick AndAlso Not IsTickFirst Then
            Tick(0)
        End If

        For Each pair In actions.StartNumbers
            StartNumbers(pair.Key) = pair.Value
        Next

        If actions.StartNumbers.Any() AndAlso Library.ActionsStarted(actions.StartNumbers) Then
            StatusReports.Add(DescribeStatus())
        End If

        Dim failed = mFailedStarts.ToList()
        mFailedStarts.Clear()

        For Each prod In failed
            Process(Library.NotifyStartFailed(prod))
        Next

        ProcessEnds()
    End Sub


    ''' <summary>
    ''' Give the ends noted meanwhile to the library, one after the other.
    ''' </summary>
    Private Sub ProcessEnds()
        ProcessCueEnds()

        Dim ended = mEnded.ToList()
        mEnded.Clear()

        For Each prod In ended
            Process(Library.NotifyEndReached(prod))
        Next
    End Sub


    ''' <summary>
    ''' Give the text and slide items that have ended by themselves to the library.
    ''' </summary>
    Private Sub ProcessCueEnds()
        Dim ended = mCueEnds.ToList()
        mCueEnds.Clear()

        For Each cueEnd In ended
            Library.NotifyCueEnded(cueEnd.Item1, cueEnd.Item2)
        Next
    End Sub


    ''' <summary>
    ''' As <see cref="AudioManager"/>: note when a text or slide item started or resumed stops playing by itself.
    ''' </summary>
    Private Sub WatchCue(act As IPlayerAction, number As Integer)
        UnwatchCue(act)

        If Not act.IsPlaying Then
            mCueEnds.Add(Tuple.Create(act, number))
            Return
        End If

        Dim notifying = TryCast(act, INotifyPropertyChanged)
        If notifying Is Nothing Then Return

        Dim handler As PropertyChangedEventHandler =
            Sub(sender, args)
                If args.PropertyName <> NameOf(IPlayerAction.IsPlaying) OrElse act.IsPlaying Then Return

                UnwatchCue(act)
                mCueEnds.Add(Tuple.Create(act, number))
            End Sub

        mCueWatches(act) = handler
        AddHandler notifying.PropertyChanged, handler
    End Sub


    ''' <summary>
    ''' Stop noting the end of a text or slide item: the library stops or pauses it.
    ''' </summary>
    ''' <returns>Whether it was watched</returns>
    Private Function UnwatchCue(act As IPlayerAction) As Boolean
        Dim handler As PropertyChangedEventHandler = Nothing
        If Not mCueWatches.TryGetValue(act, handler) Then Return False

        mCueWatches.Remove(act)
        RemoveHandler CType(act, INotifyPropertyChanged).PropertyChanged, handler
        Return True
    End Function


    ''' <summary>
    ''' The list as <see cref="AudioManager"/> passes it: a copy with the values of the items, taken after the edit.
    ''' </summary>
    Private Function Snapshot() As PlaylistSnapshot
        Return PlaylistSnapshot.Take(mList.Items.Cast(Of IPlayerAction)())
    End Function


    ''' <summary>
    ''' The "play from here" mark of an item as <see cref="AudioManager.Play"/> reads it with the command.
    ''' </summary>
    Private Shared Function GetMark(act As IPlayerAction) As TimeSpan?
        Return TryCast(act, ISoundProducer)?.UsablePlayFromPosition
    End Function


    ''' <summary>
    ''' The status flags that are set, as <see cref="StatusReports"/> lists them.
    ''' </summary>
    Private Function DescribeStatus() As String
        Dim status = Library.PlaybackStatus
        Dim flags = {If(status.IsActive, "Active", ""), If(status.IsPlaying, "Playing", ""), If(status.IsManuallyPaused, "Paused", "")}
        Return String.Join(" ", flags.Where(Function(f) f <> ""))
    End Function


    ''' <summary>
    ''' Listen to a producer's seeks, end and failed start, once.
    ''' </summary>
    Private Sub Watch(act As ISoundProducer)
        Dim prod = TryCast(act, TestPlayerProducer)
        If prod Is Nothing OrElse mProducers.Contains(prod) Then Return

        mProducers.Add(prod)
        AddHandler prod.PositionChanged, AddressOf PositionChangedHandler
        AddHandler prod.EndReached, AddressOf EndReachedHandler
        AddHandler prod.StartFailed, AddressOf StartFailedHandler
    End Sub

#End Region

End Class
