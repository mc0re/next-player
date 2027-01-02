Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' Operator commands during playback: pause with a parallel, resume, starts from the list, restarts, seeks seen first
''' by a tick: the real library through <see cref="TestPlaybackDriver"/>.
''' </summary>
<TestClass>
<TestCategory("Playback controls")>
Public Class PlaybackControlsTest

#Region " Fields "

    Private mLog As TestMessageLog


    Private mList As PlayerActionCollection


    Private mDriver As TestPlaybackDriver


    Private mFade As PlayerActionEffect

#End Region


#Region " Status read-only property "

    Private ReadOnly Property Status As PlaybackStatus
        Get
            Return mDriver.Library.PlaybackStatus
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Initialize()
        InterfaceMapper.SetInstance(Of IEffectDurationConfiguration)(New TestEffectDurationConfiguration())
        InterfaceMapper.SetInstance(Of IEffectGenerator)(New EffectGenerator())
        InterfaceMapper.SetInstance(Of ILogger)(New LoggerConfiguration().CreateLogger())
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)

        Dim timeService As New TestTimeService()
        InterfaceMapper.SetInstance(Of ITimeService)(timeService)
        TestTimeService.CurrentTime = timeService.GetTime(2019, 10, 5, 12, 0, 0)
    End Sub

#End Region


#Region " Pause and resume "

    <TestMethod>
    Public Sub Pause_ParallelStarted_StaysPaused()
        CreatePlaylist("pX:5 PA:60 PB:20-S30")
        Play("A")
        AdvanceTo(10000)
        mDriver.PauseAll()

        PlayParallel("X")

        Assert.IsTrue(Status.IsManuallyPaused)
        Assert.IsFalse(Item("A").IsPlaying)
        Assert.IsTrue(Item("X").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Pause_ParallelStarted_ClockStands()
        CreatePlaylist("pX:5 PA:60 PB:20-S30")
        Play("A")
        AdvanceTo(10000)
        mDriver.PauseAll()
        PlayParallel("X")

        AdvanceTo(13000)

        Assert.AreEqual(10000.0, Status.PlaylistTime)
    End Sub


    <TestMethod>
    Public Sub Pause_ParallelEndedLongBeforeResume_DependantStarts()
        CreatePlaylist("pX:5 PA:60 PB:20-S30")
        Play("A")
        AdvanceTo(10000)
        mDriver.PauseAll()
        PlayParallel("X")
        AdvanceTo(15000)
        mDriver.ReachEnd(Producer("X"))
        AdvanceTo(40000)

        mDriver.ResumeAll()

        Assert.IsTrue(Item("A").IsPlaying)
        Assert.AreEqual("B@30000", Pending())

        AdvanceTo(60500)

        Assert.IsTrue(Item("B").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Pause_TimeOfDayMainStart_PauseEnded()
        CreatePlaylist("PA:60 PW:20-w43210")
        Play("A")
        AdvanceTo(5000)
        mDriver.PauseAll()

        AdvanceTo(11000)

        Assert.IsTrue(Item("W").IsPlaying)
        Assert.IsFalse(Status.IsManuallyPaused)
        Assert.IsFalse(Item("A").IsPlaying)
        Assert.IsFalse(Item("A").IsPaused)
        CollectionAssert.Contains(mDriver.Stopped, "A")
        Assert.AreEqual("Active Playing", mDriver.StatusReports.Last())
    End Sub


    <TestMethod>
    Public Sub Pause_TimeOfDayMainStart_ClockRuns()
        CreatePlaylist("PA:60 PW:20-w43210")
        Play("A")
        AdvanceTo(5000)
        mDriver.PauseAll()
        AdvanceTo(11000)

        AdvanceTo(13000)

        Assert.AreSame(Of Object)(Item("W"), Status.ActiveMainProducer)
        Assert.AreEqual(7000.0, Status.PlaylistTime, 0.001)
        Assert.AreEqual(0, mDriver.Library.ResumeAll().Resuming.Count)
    End Sub


    <TestMethod>
    Public Sub Pause_TimeOfDayParallelStart_StaysPaused()
        CreatePlaylist("PA:60 pW:20-w43210")
        Play("A")
        AdvanceTo(5000)
        mDriver.PauseAll()

        AdvanceTo(11000)

        Assert.IsTrue(Item("W").IsPlaying)
        Assert.IsTrue(Status.IsManuallyPaused)
        Assert.IsTrue(Item("A").IsPaused)

        mDriver.ResumeAll()

        Assert.IsTrue(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Next_DuringPause_PausedMainStopped()
        CreatePlaylist("PA:60 PB:30")
        Play("A")
        AdvanceTo(10000)
        mDriver.PauseAll()

        Play("B")

        CollectionAssert.Contains(mDriver.Stopped, "A")
        Assert.IsFalse(Item("A").IsPaused)
        Assert.IsFalse(Item("A").IsPlaying)
        Assert.IsTrue(Item("B").IsPlaying)
        Assert.IsFalse(Status.IsManuallyPaused)
        Assert.AreEqual(0, mDriver.Library.ResumeAll().Resuming.Count)
    End Sub


    <TestMethod>
    Public Sub Next_DuringPause_ClockFollowsNewItem()
        CreatePlaylist("PA:60 PB:30")
        Play("A")
        AdvanceTo(10000)
        mDriver.PauseAll()
        AdvanceTo(12000)

        Play("B")
        AdvanceTo(15000)

        Assert.AreEqual(13000.0, Status.PlaylistTime, 0.001)
        Assert.AreSame(Of Object)(Item("B"), Status.ActiveMainProducer)
    End Sub


    <TestMethod>
    Public Sub Next_DuringPause_PausedMainDependantDropped()
        CreatePlaylist("PA:60 pX:5-S30 PB:30")
        Play("A")
        AdvanceTo(10000)
        mDriver.PauseAll()

        Play("B")
        AdvanceTo(40000)

        Assert.IsFalse(Item("X").IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Started, "X")
    End Sub


    <TestMethod>
    Public Sub Next_DuringPause_ParallelStartedDuringPausePlaysOn()
        CreatePlaylist("pX:30 PA:60 PB:30")
        Play("A")
        AdvanceTo(10000)
        mDriver.PauseAll()
        PlayParallel("X")

        Play("B")

        Assert.IsTrue(Item("X").IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "X")
    End Sub


    <TestMethod>
    Public Sub StartWaiting_DuringPause_PausedMainStopped()
        CreatePlaylist("PA:60")
        Play("A")
        AdvanceTo(10000)
        mDriver.PauseAll()

        mDriver.Play(Nothing, ExecutionTypes.MainStopAll)

        Assert.IsFalse(Item("A").IsPaused)
        Assert.IsFalse(Status.IsManuallyPaused)
        CollectionAssert.Contains(mDriver.Stopped, "A")
    End Sub


    <TestMethod>
    Public Sub Resume_Twice_SecondResumesNothing()
        CreatePlaylist("PA:60 EF-S2")
        Effect("F").HasDuration = False
        Effect("F").TargetList.Add(Producer("A"))
        Play("A")
        AdvanceTo(5000)
        mDriver.PauseAll()
        mDriver.ResumeAll()

        Dim second = mDriver.Library.ResumeAll()

        Assert.AreEqual(0, second.Resuming.Count)
        Assert.IsTrue(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Resume_ParallelStartedDuringPause_NotResumed()
        CreatePlaylist("pX:5 PA:60")
        Play("A")
        AdvanceTo(1000)
        mDriver.PauseAll()
        PlayParallel("X")

        Dim res = mDriver.Library.ResumeAll()

        CollectionAssert.AreEqual({"A"}, res.Resuming.Select(Function(a) a.Name).ToList())
    End Sub


    <TestMethod>
    Public Sub PlayParallel_PausedParallel_StartsAgainPauseKept()
        CreatePlaylist("pX:30 PA:60")
        Play("A")
        AdvanceTo(1000)
        PlayParallel("X")
        AdvanceTo(5000)
        mDriver.PauseAll()
        Assert.IsTrue(Item("X").IsPaused)

        PlayParallel("X")

        Assert.IsTrue(Item("X").IsPlaying)
        Assert.IsFalse(Item("X").IsPaused)
        Assert.AreEqual(TimeSpan.Zero, Item("X").PlayPosition)
        Assert.IsTrue(Status.IsManuallyPaused)
        Assert.IsTrue(Item("A").IsPaused)
    End Sub


    <TestMethod>
    Public Sub Resume_PausedParallelStartedAgain_NotResumed()
        CreatePlaylist("pX:30 PA:60")
        Play("A")
        AdvanceTo(1000)
        PlayParallel("X")
        AdvanceTo(5000)
        mDriver.PauseAll()
        PlayParallel("X")

        Dim res = mDriver.Library.ResumeAll()

        CollectionAssert.AreEqual({"A"}, res.Resuming.Select(Function(a) a.Name).ToList())
    End Sub


    <TestMethod>
    <DataRow(False)>
    <DataRow(True)>
    Public Sub Pause_ParallelWithEffect_PausedWhereTheyAre(tickFirst As Boolean)
        Dim fade = CreateParallelFadeExample()
        mDriver.IsTickFirst = tickFirst
        PlayParallelFadeExample()

        mDriver.PauseAll()
        AdvanceTo(10000)

        Assert.IsTrue(Item("X").IsPaused)
        Assert.IsTrue(fade.IsPaused)
        Assert.IsFalse(Item("X").IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "X")
        CollectionAssert.DoesNotContain(mDriver.Stopped, "V")
        Assert.AreEqual(TimeSpan.FromSeconds(2), Item("X").PlayPosition)
        Assert.AreEqual(TimeSpan.FromSeconds(1), fade.PlayPosition)
        Assert.AreEqual(0.65, fade.EffectiveVolume, 0.001)
    End Sub


    <TestMethod>
    <DataRow(False)>
    <DataRow(True)>
    Public Sub Resume_ParallelWithEffect_GoOnWhereTheyWere(tickFirst As Boolean)
        Dim fade = CreateParallelFadeExample()
        mDriver.IsTickFirst = tickFirst
        PlayParallelFadeExample()
        mDriver.PauseAll()
        AdvanceTo(10000)

        mDriver.ResumeAll()
        AdvanceTo(10500)

        Assert.IsTrue(Item("A").IsPlaying)
        Assert.IsTrue(Item("X").IsPlaying)
        Assert.IsTrue(fade.IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(4.5), Item("A").PlayPosition)
        Assert.AreEqual(TimeSpan.FromSeconds(2.5), Item("X").PlayPosition)
        Assert.AreEqual(TimeSpan.FromSeconds(1.5), fade.PlayPosition)
        Assert.AreEqual(0.475, fade.EffectiveVolume, 0.001)
        Assert.AreEqual(1, mDriver.Started.Where(Function(n) n = "X").Count())
        Assert.AreEqual(1, mDriver.Started.Where(Function(n) n = "V").Count())
    End Sub


    <TestMethod>
    Public Sub Reset_PausedParallelWithEffect_AllEnded()
        CreateParallelFadeExample()
        PlayParallelFadeExample()
        mDriver.PauseAll()

        mDriver.Reset()

        For Each name In {"A", "F", "G", "X", "V"}
            Assert.IsFalse(Item(name).IsPlaying, name)
            Assert.IsFalse(Item(name).IsPaused, name)
        Next

        Assert.IsFalse(Status.IsManuallyPaused)
        Assert.AreEqual(0, mDriver.Library.ResumeAll().Resuming.Count)
    End Sub


    <TestMethod>
    <DataRow(False)>
    <DataRow(True)>
    Public Sub Next_DuringPause_PausedParallelAndEffectStopped(tickFirst As Boolean)
        Dim fade = CreateParallelFadeExample("PB:30")
        mDriver.IsTickFirst = tickFirst
        PlayParallelFadeExample()
        mDriver.PauseAll()

        Play("B")

        CollectionAssert.Contains(mDriver.Stopped, "X")
        CollectionAssert.Contains(mDriver.Stopped, "V")
        Assert.IsFalse(Item("X").IsPaused)
        Assert.IsFalse(fade.IsPaused)
        Assert.IsTrue(Item("B").IsPlaying)
        Assert.IsFalse(Status.IsManuallyPaused)
    End Sub


    <TestMethod>
    Public Sub Pause_MainLineCuePlaying_PausedThenResumed()
        CreateListWithCue(DelayTypes.Manual)
        Play("A")
        Play("T")

        mDriver.PauseAll()

        Assert.IsTrue(Item("T").IsPaused)
        Assert.IsFalse(Item("T").IsPlaying)

        mDriver.ResumeAll()

        Assert.IsTrue(Item("T").IsPlaying)
        Assert.IsFalse(Item("T").IsPaused)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "T")
        Assert.AreEqual(1, mDriver.Started.Where(Function(n) n = "T").Count())
    End Sub


    <TestMethod>
    Public Sub PlaySelected_DuringPause_MainLineCueGoesOn()
        CreateListWithCue(DelayTypes.Manual)
        Play("A")
        Play("T")
        AdvanceTo(2000)
        mDriver.PauseAll()

        mDriver.Play(Item("A"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Assert.IsTrue(Item("T").IsPlaying)
        Assert.IsFalse(Item("T").IsPaused)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "T")
        Assert.IsFalse(Status.IsManuallyPaused)
    End Sub


    <TestMethod>
    Public Sub PlaySelected_PausedMainLineCue_StartsAfreshNotResumed()
        CreateListWithCue(DelayTypes.Manual)
        Play("A")
        Play("T")
        mDriver.PauseAll()

        Dim res = mDriver.Library.Play(Item("T"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected, Nothing)

        CollectionAssert.Contains(res.StartingNonProducers, Item("T"))
        CollectionAssert.DoesNotContain(res.Resuming, Item("T"))
    End Sub

#End Region


#Region " Reset and stop-all "

    <TestMethod>
    Public Sub Reset_CuePlaying_Stopped()
        CreateListWithCue(DelayTypes.Manual)
        Play("A")
        Play("T")
        Assert.IsTrue(Item("T").IsPlaying)

        mDriver.Reset()

        Assert.IsFalse(Item("T").IsPlaying)
        CollectionAssert.Contains(mDriver.Stopped, "T")
    End Sub


    <TestMethod>
    Public Sub Reset_PausedMainLineCue_Stopped()
        CreateListWithCue(DelayTypes.Manual)
        Play("A")
        Play("T")
        mDriver.PauseAll()

        mDriver.Reset()

        CollectionAssert.Contains(mDriver.Stopped, "T")
        Assert.IsFalse(Item("T").IsPaused)
        Assert.IsFalse(Item("T").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Reset_TriggeredCue_FiresInSecondRun()
        CreateListWithCue(DelayTypes.TimedAfterEnd)
        Play("A")
        AdvanceTo(10000)
        mDriver.ReachEnd(Producer("A"))
        Assert.IsTrue(Item("T").IsPlaying)

        mDriver.Reset()
        Play("A")
        AdvanceTo(20000)
        mDriver.ReachEnd(Producer("A"))

        Assert.IsTrue(Item("T").IsPlaying)
        Assert.AreEqual(2, mDriver.Started.Where(Function(n) n = "T").Count())
    End Sub


    <TestMethod>
    Public Sub StopAll_CuePlaying_KeepsPlaying()
        CreateListWithCue(DelayTypes.Manual)
        Play("A")
        Play("T")

        mDriver.Play(Item("A"), ExecutionTypes.MainStopAll, ManualStarts.PlaySelected)

        Assert.IsTrue(Item("T").IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "T")
    End Sub


    <TestMethod>
    Public Sub StopAllItem_CuePlaying_KeepsPlaying()
        CreateListWithCue(DelayTypes.Manual)
        Play("A")
        Play("T")
        Item("A").ExecutionType = ExecutionTypes.MainStopAll
        mDriver.EditsDone()

        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev, ManualStarts.PlaySelected)

        Assert.IsTrue(Item("T").IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "T")
        CollectionAssert.Contains(mDriver.Stopped, "A")
    End Sub

#End Region


#Region " Ends cut short "

    <TestMethod>
    Public Sub CutShort_AfterEndDependant_StartsAtRealEnd()
        CreatePlaylist("PA:60 PB:10-E")
        Play("A")
        AdvanceTo(29000)
        AdvanceTo(30000)

        mDriver.ReachEnd(Producer("A"))

        Assert.IsTrue(Item("B").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub CutShort_AfterEndWithDelay_CountsFromRealEnd()
        CreatePlaylist("PA:60 PB:10-E5")
        Play("A")
        AdvanceTo(29000)
        AdvanceTo(30000)

        mDriver.ReachEnd(Producer("A"))

        Assert.AreEqual("B@35000", Pending())

        AdvanceTo(35100)

        Assert.IsTrue(Item("B").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub CutShort_BeforeEndDependantPassed_CaughtUp()
        CreatePlaylist("PA:60 PB:20-B10")
        Play("A")
        AdvanceTo(29000)
        AdvanceTo(30000)

        mDriver.ReachEnd(Producer("A"))

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(10), Producer("B").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub NaturalEnd_AfterEndWithDelay_CountsFromPredictedEnd()
        CreatePlaylist("PA:60 PB:10-E5")
        Play("A")
        AdvanceTo(59000)
        AdvanceTo(59950)

        mDriver.ReachEnd(Producer("A"))

        Assert.AreEqual("B@65000", Pending())
    End Sub


    <TestMethod>
    Public Sub StopSingle_AfterEndDependant_NotStarted()
        CreatePlaylist("PA:60 PB:10-E")
        Play("A")
        AdvanceTo(29000)
        AdvanceTo(30000)

        mDriver.StopSingle(Item("A"))
        AdvanceTo(70000)

        Assert.IsFalse(Item("B").IsPlaying)
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub PlayFromMark_StopEffectSkipped_AfterEndDependantFromStopTime()
        CreatePlaylist("PA:60 EF:5-S10 PB:60-E")
        Effect("F").TargetList.Add(Producer("A"))
        mDriver.TargetsChanged()
        Producer("A").PlayFromPosition = TimeSpan.FromSeconds(30)

        mDriver.Play(Item("A"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Assert.IsFalse(Item("A").IsPlaying)
        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(15), Producer("B").PlayPosition)
    End Sub

#End Region


#Region " Parallel effects "

    <TestMethod>
    Public Sub ParallelEffect_TargetEnded_TriggeredAgain()
        Dim fade = CreateListWithParallelFade("X")
        Play("A")
        AdvanceTo(2000)
        AdvanceTo(3000)
        Assert.IsTrue(fade.IsPlaying)
        AdvanceTo(12000)
        mDriver.ReachEnd(Producer("X"))
        AdvanceTo(12100)

        PlayParallel("X")
        AdvanceTo(13000)
        AdvanceTo(13200)

        Assert.AreEqual(2, mDriver.Started.Where(Function(n) n = "F").Count())
        Assert.IsTrue(fade.IsPlaying)
    End Sub


    <TestMethod>
    Public Sub ParallelEffect_TargetEnded_Stopped()
        Dim fade = CreateListWithParallelFade("X")
        Play("A")
        AdvanceTo(2000)
        AdvanceTo(3000)
        AdvanceTo(12000)

        mDriver.ReachEnd(Producer("X"))
        AdvanceTo(12100)

        CollectionAssert.Contains(mDriver.Stopped, "F")
        Assert.IsFalse(fade.IsPlaying)
        Assert.IsFalse(fade.IsPaused)
    End Sub


    <TestMethod>
    Public Sub ParallelEffect_TargetPlaying_HoldsOn()
        Dim fade = CreateListWithParallelFade("X")
        Play("A")
        AdvanceTo(2000)
        AdvanceTo(3000)

        AdvanceTo(11000)

        Assert.IsTrue(fade.IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "F")
        Assert.AreEqual(0.3, Producer("X").LastEffectiveVolume.Value, 0.001)
    End Sub


#End Region


#Region " Parallel offer "

    <TestMethod>
    Public Sub Arrange_GlobalAndLocals_GlobalsNumberedFirst()
        CreatePlaylist("pG PA pX pY PB pZ")

        Assert.AreEqual("G1 X2 Y3 Z2", Numbered("G", "X", "Y", "Z"))
    End Sub


    <TestMethod>
    Public Sub GetGlobalParallels_Called_ChangesNoItem()
        CreatePlaylist("pG PA pX")
        Item("G").ParallelIndex = 7

        PlaylistStructureLibrary.GetGlobalParallels(mList.Items.Cast(Of IPlayerAction)().ToList())

        Assert.AreEqual(7, Item("G").ParallelIndex)
    End Sub


    <TestMethod>
    Public Sub Offer_BeforeStart_GlobalsThenFirstTrackParallels()
        CreatePlaylist("pG PA pX pY PB pZ")

        Assert.AreEqual("G X Y", Offered())
    End Sub


    <TestMethod>
    Public Sub Offer_FirstTrackStarted_ItsParallels()
        CreatePlaylist("pG PA pX pY PB pZ")

        Play("A")

        Assert.AreEqual("G X Y", Offered())
    End Sub


    <TestMethod>
    Public Sub Offer_NextTrackStarted_ItsParallels()
        CreatePlaylist("pG PA pX pY PB pZ")
        Play("A")

        Play("B")

        Assert.AreEqual("G Z", Offered())
    End Sub


    <TestMethod>
    Public Sub Offer_EditDuringSecondTrack_StaysWithIt()
        CreatePlaylist("pG PA pX pY PB pZ")
        Play("A")
        Play("B")

        mList.Items.Remove(Item("Y"))
        mDriver.EditsDone()

        Assert.AreEqual("G Z", Offered())
    End Sub


    <TestMethod>
    Public Sub Offer_CurrentTrackDeleted_NextTrackParallels()
        CreatePlaylist("pG PA pX PB pY PC pZ")
        Play("A")
        Play("B")

        mList.Items.Remove(Item("B"))
        mDriver.EditsDone()

        Assert.AreEqual("G Z", Offered())
    End Sub


    <TestMethod>
    Public Sub Offer_Reset_FirstTrackAgain()
        CreatePlaylist("pG PA pX pY PB pZ")
        Play("A")
        Play("B")

        mDriver.Reset()

        Assert.AreEqual("G X Y", Offered())
    End Sub


    <TestMethod>
    Public Sub Offer_EffectRowStarted_TrackKeepsOffer()
        CreatePlaylist("pG PA pX EF")
        Effect("F").HasDuration = False
        Play("A")

        mDriver.Play(Item("F"), ExecutionTypes.MainContinuePrev, ManualStarts.PlaySelected)

        Assert.AreEqual("G X", Offered())
    End Sub


    <TestMethod>
    Public Sub Offer_SecondTrack_NumbersArePositions()
        CreatePlaylist("pG PA pX pY PB pZ")
        Play("A")
        Play("B")

        Dim offered = Status.ActiveParallels.Where(Function(a) a.DelayType = DelayTypes.Manual).ToList()

        CollectionAssert.AreEqual({1, 2}, offered.Select(Function(a) a.ParallelIndex).ToList())
    End Sub


    <TestMethod>
    Public Sub Offer_BeforeStartEffectRowsBetween_ParallelsBelowThem()
        CreateEffectRowsOfferList()

        Assert.AreEqual("G X Y", Offered())
    End Sub


    <TestMethod>
    Public Sub Offer_TrackWithEffectRowsStarted_ParallelsBelowThem()
        CreateEffectRowsOfferList()

        Play("A")

        CollectionAssert.IsSubsetOf({"F", "H"}, mDriver.Started)
        Assert.AreEqual("G X Y", Offered())
    End Sub


    <TestMethod>
    Public Sub Offer_EffectRowsBetween_NumbersArePositions()
        CreateEffectRowsOfferList()
        Play("A")

        Dim offered = Status.ActiveParallels.Where(Function(a) a.DelayType = DelayTypes.Manual).ToList()

        CollectionAssert.AreEqual({1, 2, 3}, offered.Select(Function(a) a.ParallelIndex).ToList())
        Assert.AreEqual("G1 X2 Y3 Z2", Numbered("G", "X", "Y", "Z"))
    End Sub


    <TestMethod>
    Public Sub Offer_NextTrackAfterEffectRows_ItsParallels()
        CreateEffectRowsOfferList()
        Play("A")

        Play("B")

        Assert.AreEqual("G Z", Offered())
    End Sub

#End Region


#Region " Generated effects and edits "

    <TestMethod>
    Public Sub Edit_FadeOutPending_Kept()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(5000)

        AddParallelAtEnd()

        Assert.AreEqual(1, Producer("A").GeneratedEffects.Count)
    End Sub


    <TestMethod>
    Public Sub PlayNext_SameItemAgainDuringCrossFade_Ignored()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(10000)
        AdvanceTo(15000)
        AdvanceTo(16000)
        Assert.IsTrue(Item("B").IsPlaying)

        mDriver.Play(Item("B"), ExecutionTypes.MainContinuePrev)

        Assert.IsTrue(Item("A").IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "A")
        CollectionAssert.DoesNotContain(mDriver.Stopped, "B")
    End Sub


    <TestMethod>
    Public Sub PlayNext_ChosenAgainByOperator_Restarted()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(10000)
        AdvanceTo(15000)
        AdvanceTo(16000)
        mDriver.Library.SetNextAction(Item("B"))

        mDriver.Play(Item("B"), ExecutionTypes.MainContinuePrev)

        Assert.AreEqual(2, mDriver.Started.Where(Function(n) n = "B").Count())
    End Sub


    <TestMethod>
    Public Sub Edit_FadeInRunning_Kept()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(10000)
        AdvanceTo(15000)
        AdvanceTo(16000)
        Assert.IsTrue(Item("B").IsPlaying)

        AddParallelAtEnd()

        Assert.AreEqual(1, Producer("B").GeneratedEffects.Count)
    End Sub


    <TestMethod>
    Public Sub Edit_ProducerAtRest_GeneratedCleared()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(5000)
        mDriver.StopSingle(Item("A"))

        AddParallelAtEnd()

        Assert.AreEqual(0, Producer("A").GeneratedEffects.Count)
    End Sub


    <TestMethod>
    Public Sub Edit_ProducerAtRest_ListReadBeforeKeptWhole()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(5000)
        mDriver.StopSingle(Item("A"))
        Dim before = Producer("A").GeneratedEffects

        AddParallelAtEnd()

        Assert.AreEqual(1, before.Count)
        Assert.AreNotSame(before, Producer("A").GeneratedEffects)
    End Sub


    <TestMethod>
    Public Sub CrossFadeLength_EditedWhileFadeOutPending_KeptUntilNextStart()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(500)

        Edit("B", Sub(a) a.DelayBefore = TimeSpan.FromSeconds(3))

        StringAssert.Contains(Pending(), "Auto fade out@15000")
    End Sub


    <TestMethod>
    Public Sub CrossFadeLength_Edited_NewLengthFromNextStart()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(500)
        Edit("B", Sub(a) a.DelayBefore = TimeSpan.FromSeconds(3))

        mDriver.Restart(Item("A"), ExecutionTypes.MainStopPrev)

        StringAssert.Contains(Pending(), "Auto fade out@17500")
        Assert.AreEqual(1, Producer("A").GeneratedEffects.Count)
    End Sub


    <TestMethod>
    Public Sub FileEffectiveVolume_GeneratedFadeAfterArrange_StillCounted()
        Dim file As New PlayerActionFile() With {
            .Name = "Rain", .HasDuration = True, .Duration = TimeSpan.FromSeconds(60),
            .AbsFileToPlay = IO.Path.Combine(IO.Path.GetTempPath(), "no-such-folder", "rain.wav")
        }
        mList = New PlayerActionCollection()
        mList.Items.Add(file)
        Dim fade = CType(New EffectGenerator().Generate(GeneratedVolumeAutomationTypes.FadeOut, file, TimeSpan.FromSeconds(2)), PlayerActionEffect)
        file.GeneratedEffects = {fade}
        file.PrepareStart()
        file.Start()
        fade.PrepareStart()
        fade.Start()
        file.PlayPosition = TimeSpan.FromSeconds(1)
        fade.UpdatePlayPosition()

        mList.ArrangeStructure()

        Assert.AreEqual(0.5, file.EffectiveVolume, 0.001)
    End Sub


    <TestMethod>
    Public Sub VolumeEffect_AddedByHand_NamedAfterItsShape()
        Dim effect As New PlayerActionEffect(GeneratedVolumeAutomationTypes.FadeOut)

        Assert.AreEqual("Fade out", effect.Name)
    End Sub


    <TestMethod>
    Public Sub VolumeEffect_Generated_NamedAuto()
        Dim target = CreateTarget()
        Dim generator As New EffectGenerator()

        Dim fadeOut = generator.Generate(GeneratedVolumeAutomationTypes.FadeOut, target, TimeSpan.FromSeconds(2))
        Dim fadeIn = generator.Generate(GeneratedVolumeAutomationTypes.FadeIn, target, TimeSpan.FromSeconds(2))

        Assert.AreEqual("Auto fade out", fadeOut.Name)
        Assert.AreEqual("Auto fade in", fadeIn.Name)
    End Sub

#End Region


#Region " Cross-fade "

    <TestMethod>
    Public Sub CrossFade_Start_PreviousFadesOn()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(10000)

        AdvanceTo(15000)
        AdvanceTo(17500)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.IsTrue(Item("A").IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "A")
        Assert.AreEqual(0.5, Producer("A").LastEffectiveVolume.Value, 0.001)
    End Sub


    <TestMethod>
    Public Sub CrossFade_FadeOutEnds_PreviousStopped()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(10000)
        AdvanceTo(15000)
        AdvanceTo(17500)

        AdvanceTo(20000)

        Assert.IsFalse(Item("A").IsPlaying)
        Assert.IsTrue(Item("B").IsPlaying)
        Assert.IsFalse(Status.IsManuallyPaused)
    End Sub


    <TestMethod>
    Public Sub CrossFade_PreviousAfterEndDependant_StartsAtFadeEnd()
        mList = TestPlaylistUtility.CreateCollection("PA:20 pX:5-E PB:30-B5")
        Item("B").ExecutionType = ExecutionTypes.MainCrossFade
        Item("B").DelayType = DelayTypes.TimedBeforeEnd
        Item("B").DelayBefore = TimeSpan.FromSeconds(5)
        mDriver = New TestPlaybackDriver(mList)
        Play("A")
        AdvanceTo(10000)
        AdvanceTo(15000)

        AdvanceTo(20000)
        AdvanceTo(20100)

        Assert.IsTrue(Item("X").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub CrossFade_TriggeredWithFadeOut_FadeOutStartedOnce()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(10000)

        AdvanceTo(15000)

        Assert.AreEqual(1, mDriver.Started.Where(Function(n) n = "Auto fade out").Count())
    End Sub


    <TestMethod>
    Public Sub CrossFade_NextDuringFade_PreviousStoppedAtOnce()
        mList = TestPlaylistUtility.CreateCollection("PA:20 PB:30-B5 PC:10")
        Item("B").ExecutionType = ExecutionTypes.MainCrossFade
        Item("B").DelayType = DelayTypes.TimedBeforeEnd
        Item("B").DelayBefore = TimeSpan.FromSeconds(5)
        mDriver = New TestPlaybackDriver(mList)
        Play("A")
        AdvanceTo(10000)
        AdvanceTo(15000)
        AdvanceTo(16000)

        Play("C")

        Assert.IsFalse(Item("A").IsPlaying)
        CollectionAssert.Contains(mDriver.Stopped, "A")
        Assert.IsTrue(Item("B").IsPlaying)
        Assert.IsTrue(Item("C").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub CrossFade_PauseDuringFade_BothPausedFadeKept()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(10000)
        AdvanceTo(15000)
        AdvanceTo(16000)

        mDriver.PauseAll()

        Assert.IsTrue(Item("A").IsPaused)
        Assert.IsTrue(Item("B").IsPaused)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "Auto fade out")
        CollectionAssert.DoesNotContain(mDriver.Stopped, "Auto fade in")
    End Sub


    <TestMethod>
    Public Sub CrossFade_ResumeAfterPause_FadeEndsPrevious()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(10000)
        AdvanceTo(15000)
        AdvanceTo(16000)
        mDriver.PauseAll()
        AdvanceTo(17000)

        mDriver.ResumeAll()
        AdvanceTo(19000)

        Assert.IsTrue(Item("A").IsPlaying)

        AdvanceTo(21000)

        Assert.IsFalse(Item("A").IsPlaying)
        Assert.IsTrue(Item("B").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub CrossFade_StartedEarlyByNext_FadeStartsNow()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(5000)

        Play("B")

        Assert.IsTrue(Item("A").IsPlaying)
        CollectionAssert.Contains(mDriver.Started, "Auto fade out")

        AdvanceTo(7000)
        AdvanceTo(10000)

        Assert.IsFalse(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub CrossFade_DoubleClick_PreviousStoppedAtOnce()
        CreateCrossFadeList()
        Play("A")
        AdvanceTo(5000)

        mDriver.Play(Item("B"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Assert.IsFalse(Item("A").IsPlaying)
        CollectionAssert.Contains(mDriver.Stopped, "A")
    End Sub


    <TestMethod>
    Public Sub CrossFade_EffectRowWithoutTargetsBetween_PreviousFadesOut()
        mList = TestPlaylistUtility.CreateCollection("PA:20 EF PB:30-B5")
        Effect("F").HasDuration = False
        Item("B").ExecutionType = ExecutionTypes.MainCrossFade
        Item("B").DelayType = DelayTypes.TimedBeforeEnd
        Item("B").DelayBefore = TimeSpan.FromSeconds(5)
        mDriver = New TestPlaybackDriver(mList)
        Play("A")
        AdvanceTo(10000)

        AdvanceTo(15000)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.IsTrue(Item("A").IsPlaying)
        CollectionAssert.Contains(mDriver.Started, "Auto fade out")
    End Sub


    <TestMethod>
    Public Sub CrossFade_EffectRowsBetween_PreviousFadesOut()
        CreateEffectRowsList("PB:30-B5", DelayTypes.TimedBeforeEnd)
        Play("A")
        AdvanceTo(10000)
        AdvanceTo(15000)

        AdvanceTo(17500)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.IsTrue(Item("A").IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "A")
        Assert.AreEqual(0.5, Producer("A").LastEffectiveVolume.Value, 0.001)
    End Sub


    <TestMethod>
    Public Sub CrossFade_FromStartAfterEffectRows_PreviousFadesOut()
        CreateEffectRowsList("PB:30", DelayTypes.TimedFromStart)
        Play("A")

        AdvanceTo(7000)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.IsTrue(Item("A").IsPlaying)
        Assert.IsTrue(Item("F").IsPlaying)
        Assert.IsTrue(Item("G").IsPlaying)
        CollectionAssert.Contains(mDriver.Started, "Auto fade out")
    End Sub


    <TestMethod>
    Public Sub CrossFade_FromStartAfterEffectRows_PreviousAndRowsEndWithFade()
        CreateEffectRowsList("PB:30", DelayTypes.TimedFromStart)
        Play("A")
        AdvanceTo(7000)

        AdvanceTo(14000)
        AdvanceTo(14100)

        Assert.IsFalse(Item("A").IsPlaying)
        Assert.IsFalse(Item("F").IsPlaying)
        Assert.IsFalse(Item("G").IsPlaying)
        Assert.IsTrue(Item("B").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub CrossFade_NextAfterEffectRows_PreviousFadesOut()
        CreateEffectRowsList("PB:30", DelayTypes.TimedFromStart)
        Play("A")
        AdvanceTo(3000)

        Play("B")

        Assert.IsTrue(Item("A").IsPlaying)
        CollectionAssert.Contains(mDriver.Started, "Auto fade out")
    End Sub


    <TestMethod>
    Public Sub CrossFade_CueBetween_PreviousFadesOut()
        CreateCrossFadeList()
        mList.Items.Insert(1, New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev,
            .DelayType = DelayTypes.TimedFromStart, .DelayReference = DelayReferences.LastProducer
        })
        mDriver = New TestPlaybackDriver(mList)
        Play("A")
        AdvanceTo(10000)

        AdvanceTo(15000)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.IsTrue(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub CrossFade_TrackBetween_FirstStoppedAtOnce()
        mList = TestPlaylistUtility.CreateCollection("PA:60 PC:20 PB:30-B5")
        Item("B").ExecutionType = ExecutionTypes.MainCrossFade
        Item("B").DelayType = DelayTypes.TimedBeforeEnd
        Item("B").DelayBefore = TimeSpan.FromSeconds(5)
        mDriver = New TestPlaybackDriver(mList)
        Play("A")
        AdvanceTo(1000)
        Play("C")
        AdvanceTo(10000)

        AdvanceTo(16000)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.IsTrue(Item("C").IsPlaying)
        Assert.IsFalse(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Edit_FollowerAfterEffectRowsMadeCrossFade_FadeOutAdded()
        CreateEffectRowsList("PB:30", DelayTypes.Manual)
        Play("A")
        AdvanceTo(1000)

        Edit("B", Sub(a)
                      a.ExecutionType = ExecutionTypes.MainCrossFade
                      a.DelayType = DelayTypes.TimedBeforeEnd
                      a.DelayBefore = TimeSpan.FromSeconds(5)
                  End Sub)

        StringAssert.Contains(Pending(), "Auto fade out@15000")
    End Sub


    <TestMethod>
    Public Sub CrossFade_NextTrackCrossFadesToo_OneFadeOutEach()
        mList = TestPlaylistUtility.CreateCollection("PA:20 PB:30-B5 PC:10-B5")
        For Each name In {"B", "C"}
            Item(name).ExecutionType = ExecutionTypes.MainCrossFade
            Item(name).DelayType = DelayTypes.TimedBeforeEnd
            Item(name).DelayBefore = TimeSpan.FromSeconds(5)
        Next
        mDriver = New TestPlaybackDriver(mList)
        Play("A")
        AdvanceTo(10000)

        AdvanceTo(15000)

        Assert.AreEqual(1, Producer("B").GeneratedEffects.Where(Function(g) g.DelayType = DelayTypes.TimedBeforeEnd).Count())
    End Sub

#End Region


#Region " Clock across a change of the leading track "

    <TestMethod>
    Public Sub Clock_LeaderSeekedThenEnds_NoStepBack()
        CreatePlaylist("PA:60 PB:20 PC:10")
        Play("A")
        AdvanceTo(5000)
        Play("B")
        AdvanceTo(8000)
        mDriver.Seek(Producer("B"), 13000)
        Assert.AreEqual(18000.0, Status.PlaylistTime, 0.001)
        AdvanceTo(25000)

        mDriver.ReachEnd(Producer("B"))

        Assert.AreSame(Of Object)(Item("A"), Status.ActiveMainProducer)
        Assert.AreEqual(25000.0, Status.PlaylistTime, 0.001)

        AdvanceTo(26000)

        Assert.AreEqual(26000.0, Status.PlaylistTime, 0.001)
    End Sub


    <TestMethod>
    Public Sub Clock_LeaderSeekedThenEnds_DependantOfNewLeaderOnTime()
        CreatePlaylist("PA:60 pD:5-S40 PB:20")
        Play("A")
        AdvanceTo(5000)
        Play("B")
        AdvanceTo(8000)
        mDriver.Seek(Producer("B"), 13000)
        AdvanceTo(25000)
        mDriver.ReachEnd(Producer("B"))

        AdvanceTo(49900)

        Assert.IsFalse(Item("D").IsPlaying)

        AdvanceTo(50000)

        Assert.IsTrue(Item("D").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(40), Producer("A").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub Clock_NonLeaderSeekedThenLeads_NoJump()
        CreatePlaylist("PA:60 PB:20 PC:10")
        Play("A")
        AdvanceTo(5000)
        Play("B")
        AdvanceTo(8000)
        mDriver.Seek(Producer("A"), 30000)
        Assert.AreEqual(8000.0, Status.PlaylistTime, 0.001)

        ' The driver's own time moved with the seek of a main track: B plays 17 more seconds to its end
        AdvanceTo(47000)
        mDriver.ReachEnd(Producer("B"))

        Assert.AreSame(Of Object)(Item("A"), Status.ActiveMainProducer)
        Assert.AreEqual(25000.0, Status.PlaylistTime, 0.001)
    End Sub


    <TestMethod>
    Public Sub Clock_LeaderSeekedThenFailsToOpenNext_NoStepBack()
        CreatePlaylist("PA:60 PB:20 PC:10")
        Producer("C").IsOpenFailing = True
        Play("A")
        AdvanceTo(5000)
        Play("B")
        AdvanceTo(8000)
        mDriver.Seek(Producer("B"), 13000)
        AdvanceTo(20000)
        mDriver.StopSingle(Item("B"))

        Play("C")
        AdvanceTo(21000)

        Assert.AreSame(Of Object)(Item("A"), Status.ActiveMainProducer)
        Assert.AreEqual(21000.0, Status.PlaylistTime, 0.001)
    End Sub

#End Region


#Region " Main-line effects "

    <TestMethod>
    Public Sub MainEffect_TargetEnded_EndsNotPaused()
        CreatePlaylist("PA:20", withFade:=True)
        Play("A")
        AdvanceTo(5000)
        AdvanceTo(6000)
        Assert.IsTrue(mFade.IsPlaying)
        AdvanceTo(20000)

        mDriver.ReachEnd(Producer("A"))
        AdvanceTo(20100)

        CollectionAssert.Contains(mDriver.Stopped, "F")
        Assert.IsFalse(mFade.IsPlaying)
        Assert.IsFalse(mFade.IsPaused)
        Assert.AreEqual(TimeSpan.Zero, mFade.PlayPosition)
    End Sub


    <TestMethod>
    Public Sub MainEffect_TargetEnded_TriggeredAgain()
        CreatePlaylist("PA:20", withFade:=True)
        Play("A")
        AdvanceTo(5000)
        AdvanceTo(20000)
        mDriver.ReachEnd(Producer("A"))
        AdvanceTo(20100)

        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev)
        AdvanceTo(25100)

        Assert.AreEqual(2, mDriver.Started.Where(Function(n) n = "F").Count())
        Assert.IsTrue(mFade.IsPlaying)
    End Sub


    <TestMethod>
    Public Sub MainEffect_PausedWithTarget_ResumesWhereItWas()
        CreatePlaylist("PA:20", withFade:=True)
        Play("A")
        AdvanceTo(5000)
        AdvanceTo(6000)
        mDriver.PauseAll()
        AdvanceTo(8000)

        Assert.IsTrue(mFade.IsPaused)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "F")

        mDriver.ResumeAll()
        AdvanceTo(8500)

        Assert.IsTrue(mFade.IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(1.5), mFade.PlayPosition)
        Assert.AreEqual(0.475, mFade.EffectiveVolume, 0.001)
    End Sub


    <TestMethod>
    Public Sub MainEffect_PausedThenNextDuringPause_Ends()
        mList = TestPlaylistUtility.CreateCollection("PA:20")
        AddFade()
        mList.Items.Add(TestPlaylistUtility.CreatePlayerAction("PB:10", TimeSpan.FromSeconds(10)))
        mDriver = New TestPlaybackDriver(mList)
        Play("A")
        AdvanceTo(5000)
        AdvanceTo(6000)
        mDriver.PauseAll()

        Play("B")

        CollectionAssert.Contains(mDriver.Stopped, "F")
        Assert.IsFalse(mFade.IsPaused)
        Assert.IsFalse(mFade.IsPlaying)
    End Sub


    <TestMethod>
    Public Sub MainEffect_OneOfTwoTargetsStillPlaying_HoldsOn()
        CreatePlaylist("PA:20 PB:10", withFade:=True)
        CollectionAssert.AreEquivalent({Item("A"), Item("B")}, mFade.TargetList.Cast(Of PlayerAction)().ToList())
        Play("A")
        AdvanceTo(1000)
        Play("B")
        AdvanceTo(5000)
        AdvanceTo(6000)
        Assert.IsTrue(mFade.IsPlaying)
        AdvanceTo(11000)

        mDriver.ReachEnd(Producer("B"))
        AdvanceTo(11100)

        Assert.IsTrue(mFade.IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "F")

        AdvanceTo(20000)
        mDriver.ReachEnd(Producer("A"))
        AdvanceTo(20100)

        CollectionAssert.Contains(mDriver.Stopped, "F")
    End Sub

#End Region


#Region " Time of day "

    <TestMethod>
    Public Sub TimeOfDay_SetBeforeMidnightForAfter_FiresTonight()
        SetClock(20, 0, 0)
        CreatePlaylist("PA:20000 PW:20-w900")
        Play("A")

        StringAssert.Contains(Pending(), "W@00:15:00")

        AdvanceTo(15299000)

        Assert.IsFalse(Item("W").IsPlaying)

        AdvanceTo(15301000)

        Assert.IsTrue(Item("W").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub TimeOfDay_JustPassed_FiresTomorrow()
        SetClock(19, 31, 0)
        CreatePlaylist("PA:200000 PW:20-w70200")
        Play("A")

        StringAssert.Contains(Pending(), "W@19:30:00")

        AdvanceTo(86339000)

        Assert.IsFalse(Item("W").IsPlaying)

        AdvanceTo(86341000)

        Assert.IsTrue(Item("W").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub TimeOfDay_SessionOvernight_FiresOncePerRun()
        SetClock(20, 0, 0)
        CreatePlaylist("PA:200000 PW:20-w75600")
        Play("A")
        AdvanceTo(3601000)
        Assert.IsTrue(Item("W").IsPlaying)
        mDriver.ReachEnd(Producer("W"))

        AdvanceTo(3601000 + 86400000)

        Assert.AreEqual(1, mDriver.Started.Where(Function(n) n = "W").Count())
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub TimeOfDay_EditAfterFired_NotArmedAgain()
        SetClock(20, 0, 0)
        CreatePlaylist("PA:200000 PW:20-w75600")
        Play("A")
        AdvanceTo(3601000)
        mDriver.ReachEnd(Producer("W"))
        AdvanceTo(3661000)

        AddParallelAtEnd()

        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub TimeOfDay_PauseAndResumeBeforeIt_SameTarget()
        SetClock(20, 0, 0)
        CreatePlaylist("PA:200000 PW:20-w75600")
        Play("A")
        AdvanceTo(600000)
        mDriver.PauseAll()
        AdvanceTo(1200000)

        mDriver.ResumeAll()

        StringAssert.Contains(Pending(), "W@21:00:00")

        AdvanceTo(3601000)

        Assert.IsTrue(Item("W").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub TimeOfDay_TimeEditedBeforeIt_NextOccurrenceOfNewTime()
        SetClock(20, 0, 0)
        CreatePlaylist("PA:200000 PW:20-w75600")
        Play("A")
        AdvanceTo(1800000)

        Edit("W", Sub(a) a.DelayBefore = TimeSpan.FromSeconds(74700))

        StringAssert.Contains(Pending(), "W@20:45:00")

        AdvanceTo(2701000)

        Assert.IsTrue(Item("W").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub TimeOfDay_ResetAfterFired_NextRunTomorrow()
        SetClock(20, 0, 0)
        CreatePlaylist("PA:200000 PW:20-w75600")
        Play("A")
        AdvanceTo(3601000)
        mDriver.ReachEnd(Producer("W"))
        AdvanceTo(3900000)

        mDriver.Reset()
        Play("A")
        AdvanceTo(3901000)

        Assert.IsFalse(Item("W").IsPlaying)
        StringAssert.Contains(Pending(), "W@21:00:00")
    End Sub


    <TestMethod>
    Public Sub TimeOfDay_StartFromMarkAfterIt_NotCaughtUp()
        SetClock(20, 0, 0)
        CreatePlaylist("PA:600 PW:20-w68400")
        Producer("A").PlayFromPosition = TimeSpan.FromSeconds(300)

        mDriver.Play(Item("A"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Assert.IsFalse(Item("W").IsPlaying)
        StringAssert.Contains(Pending(), "W@19:00:00")
    End Sub

#End Region


#Region " Next after an end "

    <TestMethod>
    Public Sub End_ShorterOverlappingTrack_NextStays()
        CreatePlaylist("PA:60 PB:10 PC:10")
        Play("A")
        AdvanceTo(5000)
        Play("B")
        Assert.AreSame(Of Object)(Item("C"), Status.NextAction)
        AdvanceTo(15000)

        mDriver.ReachEnd(Producer("B"))

        Assert.AreSame(Of Object)(Item("C"), Status.NextAction)
        Assert.AreSame(Of Object)(Item("A"), Status.ActiveMainProducer)
    End Sub


    <TestMethod>
    Public Sub End_NextSetBackward_Kept()
        CreatePlaylist("PA:60 PB:10 PC:10")
        Play("A")
        AdvanceTo(5000)
        Play("B")
        Status.NextAction = Item("A")
        AdvanceTo(15000)

        mDriver.ReachEnd(Producer("B"))

        Assert.AreSame(Of Object)(Item("A"), Status.NextAction)
    End Sub


    <TestMethod>
    Public Sub CatchUpEnd_OverlappingTrackSkippedByMark_NextStays()
        CreatePlaylist("PA:60 PB:10-S2 PC:10")
        Producer("A").PlayFromPosition = TimeSpan.FromSeconds(30)

        mDriver.Play(Item("A"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Assert.IsFalse(Item("B").IsPlaying)
        Assert.AreSame(Of Object)(Item("C"), Status.NextAction)
    End Sub


    <TestMethod>
    Public Sub SetNextAction_Backward_KeptAcrossEnd()
        CreatePlaylist("PA:60 PB:10 PC:10")
        Play("A")
        AdvanceTo(5000)
        Play("B")
        mDriver.Library.SetNextAction(Item("A"))
        AdvanceTo(15000)

        mDriver.ReachEnd(Producer("B"))

        Assert.AreSame(Of Object)(Item("A"), Status.NextAction)
    End Sub


    <TestMethod>
    Public Sub SetNextAction_UnrelatedEdit_Kept()
        CreatePlaylist("PA:60 PB:10 PC:10 PD:10")
        Play("A")
        mDriver.Library.SetNextAction(Item("C"))

        mList.Items.Add(TestPlaylistUtility.CreatePlayerAction("pZ", TimeSpan.FromSeconds(10)))
        mDriver.EditsDone()

        Assert.AreSame(Of Object)(Item("C"), Status.NextAction)
    End Sub


    <TestMethod>
    Public Sub SetNextAction_ChosenItemDeleted_FollowsLastStarted()
        CreatePlaylist("PA:60 PB:10 PC:10 PD:10")
        Play("A")
        mDriver.Library.SetNextAction(Item("C"))

        mList.Items.Remove(Item("C"))
        mDriver.EditsDone()

        Assert.AreSame(Of Object)(Item("B"), Status.NextAction)
    End Sub


    <TestMethod>
    Public Sub SetNextAction_ThenStart_NextFollowsStartedItem()
        CreatePlaylist("PA:60 PB:10 PC:10")
        Play("A")
        mDriver.Library.SetNextAction(Item("C"))

        Play("C")

        Assert.IsNull(Status.NextAction)
    End Sub

#End Region


#Region " Deleted items "

    <TestMethod>
    Public Sub PlayNext_DeletedItem_FollowerStarts()
        CreatePlaylist("PA:60 PB:30 PC:30")
        Play("A")
        AdvanceTo(5000)
        Dim deleted = Item("B")
        mList.Items.Remove(deleted)
        mDriver.EditsDone()

        mDriver.Play(deleted, ExecutionTypes.MainContinuePrev)

        Assert.IsFalse(deleted.IsPlaying)
        Assert.IsTrue(Item("C").IsPlaying)
        Assert.IsTrue(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub PlayNext_DeletedLastItem_NothingStarts()
        CreatePlaylist("PA:60 PB:30")
        Play("A")
        AdvanceTo(5000)
        Dim deleted = Item("B")
        mList.Items.Remove(deleted)
        mDriver.EditsDone()

        mDriver.Play(deleted, ExecutionTypes.MainContinuePrev)

        CollectionAssert.AreEqual({"A"}, mDriver.Started)
        Assert.IsTrue(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub PlaySelected_DeletedItem_NothingStarts()
        CreatePlaylist("PA:60 PB:30 PC:30")
        Play("A")
        AdvanceTo(5000)
        Dim deleted = Item("B")
        mList.Items.Remove(deleted)
        mDriver.EditsDone()

        mDriver.Play(deleted, ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        CollectionAssert.AreEqual({"A"}, mDriver.Started)
        Assert.AreEqual(0, mDriver.Stopped.Count)
        Assert.IsTrue(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub PlayParallel_DeletedItem_NothingStarts()
        CreatePlaylist("PA:60 pX:30")
        Play("A")
        AdvanceTo(5000)
        Dim deleted = Item("X")
        mList.Items.Remove(deleted)
        mDriver.EditsDone()

        mDriver.Play(deleted, ExecutionTypes.Parallel, ManualStarts.PlayParallel)

        Assert.IsFalse(deleted.IsPlaying)
        CollectionAssert.AreEqual({"A"}, mDriver.Started)
    End Sub

#End Region


#Region " Starts by the operator "

    <TestMethod>
    Public Sub PlaySelected_EffectRow_MainPlaysOn()
        CreatePlaylist("PA:60 EF")
        Effect("F").HasDuration = False
        Effect("F").TargetList.Add(Producer("A"))
        Play("A")
        AdvanceTo(5000)

        mDriver.Play(Item("F"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Assert.IsTrue(Item("A").IsPlaying)
        Assert.IsTrue(Item("F").IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "A")
    End Sub


    <TestMethod>
    Public Sub PlaySelected_CueRow_MainPlaysOn()
        mList = TestPlaylistUtility.CreateCollection("PA:60")
        mList.Items.Add(New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.Manual
        })
        mDriver = New TestPlaybackDriver(mList)
        Play("A")
        AdvanceTo(5000)

        mDriver.Play(Item("T"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Assert.IsTrue(Item("A").IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "A")
    End Sub


    <TestMethod>
    Public Sub PlaySelected_EffectRowStoppingByOwnType_MainStopped()
        mList = TestPlaylistUtility.CreateCollection("PA:60 EF")
        Effect("F").ExecutionType = ExecutionTypes.MainStopPrev
        mDriver = New TestPlaybackDriver(mList)
        Effect("F").HasDuration = False
        Effect("F").TargetList.Add(Producer("A"))
        Play("A")
        AdvanceTo(5000)

        mDriver.Play(Item("F"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Assert.IsFalse(Item("A").IsPlaying)
        CollectionAssert.Contains(mDriver.Stopped, "A")
    End Sub


    <TestMethod>
    Public Sub PlaySelected_ParallelPlaying_OneEntry()
        CreatePlaylist("pX:5 PA:60")
        Play("A")
        PlayParallel("X")
        AdvanceTo(1000)
        mDriver.Play(Item("X"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)
        AdvanceTo(3000)
        mDriver.ReachEnd(Producer("X"))

        Dim res = mDriver.Library.PauseAll()

        CollectionAssert.DoesNotContain(res.Stopping.Select(Function(a) a.Name).ToList(), "X")
    End Sub

#End Region


#Region " Restarts "

    <TestMethod>
    Public Sub Restart_DependantStillPlaying_TriggeredAgain()
        CreatePlaylist("PA:60 PB:40-S5")
        Play("A")
        AdvanceTo(8000)
        Assert.IsTrue(Item("B").IsPlaying)

        mDriver.Restart(Item("A"), ExecutionTypes.MainStopPrev)

        Assert.AreEqual("B@13000", Pending())

        AdvanceTo(13100)

        Assert.IsTrue(Item("B").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub PlayAgainFromMark_DependantStillPlaying_CaughtUp()
        CreatePlaylist("PA:60 PB:40-S5")
        Producer("A").PlayFromPosition = TimeSpan.FromSeconds(30)
        mDriver.Play(Item("A"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)
        AdvanceTo(3000)

        mDriver.Restart(Item("A"), ExecutionTypes.MainStopPrev)

        Assert.AreEqual(TimeSpan.FromSeconds(30), Producer("A").PlayPosition)
        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(25), Producer("B").PlayPosition)
        CollectionAssert.Contains(mDriver.Stopped, "B")
    End Sub


    <TestMethod>
    Public Sub PlayFromMark_ChainDependantWithinTick_StartsAtBeginning()
        CreatePlaylist("PA:60 PB:40-S5")
        mDriver.Library.TickInterval = 100
        Producer("A").PlayFromPosition = TimeSpan.FromMilliseconds(5010)

        mDriver.Play(Item("A"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.Zero, Producer("B").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub PlayFromMark_ChainDependantPastTick_StartsAtOvershoot()
        CreatePlaylist("PA:60 PB:40-S5")
        mDriver.Library.TickInterval = 100
        Producer("A").PlayFromPosition = TimeSpan.FromMilliseconds(5150)

        mDriver.Play(Item("A"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromMilliseconds(150), Producer("B").PlayPosition)
    End Sub


    <TestMethod>
    <DataRow(ManualStarts.PlayNext, False)>
    <DataRow(ManualStarts.PlaySelected, True)>
    <DataRow(ManualStarts.PlayAgain, True)>
    <DataRow(ManualStarts.PlayParallel, False)>
    Public Sub IsRestartBy_Command_AsDecided(command As ManualStarts, expected As Boolean)
        Assert.AreEqual(expected, AudioPlaybackLibrary.IsRestartBy(command))
    End Sub


    <TestMethod>
    Public Sub Restart_ParallelDependantPlaying_TriggeredAgain()
        CreatePlaylist("PA:60 pX:40-S5")
        Play("A")
        AdvanceTo(8000)
        Assert.IsTrue(Item("X").IsPlaying)

        mDriver.Restart(Item("A"), ExecutionTypes.MainStopPrev)

        Assert.IsFalse(Item("X").IsPlaying)
        CollectionAssert.Contains(mDriver.Stopped, "X")
        Assert.AreEqual("X@13000", Pending())

        AdvanceTo(13100)

        Assert.IsTrue(Item("X").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub PlaySelected_EarlierItemParallelDependantPlaying_TriggeredAgain()
        CreatePlaylist("PA:60 pX:40-S5 PB:60")
        Play("A")
        AdvanceTo(8000)
        Play("B")
        AdvanceTo(9000)

        mDriver.Play(Item("A"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Assert.IsTrue(Item("A").IsPlaying)
        Assert.IsFalse(Item("X").IsPlaying)
        Assert.AreEqual("X@14000", Pending())
    End Sub


    <TestMethod>
    Public Sub PlaySelected_EarlierItemTickFirst_ClockKeptDependantTriggeredAgain()
        CreatePlaylist("PA:60 pX:40-S5 PB:60")
        mDriver.IsTickFirst = True
        Play("A")
        AdvanceTo(8000)
        Play("B")
        AdvanceTo(9000)

        mDriver.Play(Item("A"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Assert.AreEqual(9000, mDriver.Library.PlaybackStatus.PlaylistTime, 1)
        Assert.IsFalse(Item("X").IsPlaying)
        Assert.AreEqual("X@14000", Pending())
    End Sub


    <TestMethod>
    Public Sub Restart_ParallelChainPlaying_AllTriggeredAgain()
        CreatePlaylist("PA:60 pX:40-S5 pY:40-s1")
        Play("A")
        AdvanceTo(5000)
        AdvanceTo(8000)
        Assert.IsTrue(Item("Y").IsPlaying)

        mDriver.Restart(Item("A"), ExecutionTypes.MainStopPrev)

        Assert.IsFalse(Item("X").IsPlaying)
        Assert.IsFalse(Item("Y").IsPlaying)

        AdvanceTo(13000)
        AdvanceTo(14100)

        Assert.IsTrue(Item("X").IsPlaying)
        Assert.IsTrue(Item("Y").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub PlayAgainFromMark_ParallelDependantPlaying_CaughtUp()
        CreatePlaylist("PA:60 pX:40-S5")
        Producer("A").PlayFromPosition = TimeSpan.FromSeconds(30)
        mDriver.Play(Item("A"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)
        AdvanceTo(3000)
        Assert.AreEqual(TimeSpan.FromSeconds(28), Producer("X").PlayPosition)

        mDriver.Restart(Item("A"), ExecutionTypes.MainStopPrev)

        CollectionAssert.Contains(mDriver.Stopped, "X")
        Assert.IsTrue(Item("X").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(25), Producer("X").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub PlayNext_SameItemParallelDependantPlaying_PlaysOn()
        CreatePlaylist("PA:60 pX:40-S5")
        Play("A")
        AdvanceTo(8000)

        mDriver.Play(Item("A"), ExecutionTypes.MainStopPrev, ManualStarts.PlayNext)

        Assert.IsTrue(Item("X").IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "X")
    End Sub

#End Region


#Region " Seeks "

    <TestMethod>
    Public Sub Seek_SeenFirstByTick_StartsAtOvershoot()
        CreatePlaylist("PA:60 PB:20-S5")
        Play("A")
        AdvanceTo(1000)

        Producer("A").Progress(TimeSpan.FromSeconds(20))
        mDriver.Tick(100)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(15), Producer("B").PlayPosition)

        mDriver.Library.RecalculateNotifications(Producer("A"), Producer("A").PlayPosition)
        mDriver.Tick(100)

        Assert.AreEqual(TimeSpan.FromSeconds(15), Producer("B").PlayPosition)
        Assert.AreEqual(1, mDriver.Started.Where(Function(n) n = "B").Count())
    End Sub


    <TestMethod>
    Public Sub Tick_ClockAheadWithinInterval_StartsAtBeginning()
        CreatePlaylist("PA:60 PB:20-S5")
        mDriver.Library.TickInterval = 100
        Play("A")
        AdvanceTo(4900)
        Producer("A").Progress(TimeSpan.FromMilliseconds(5080))

        mDriver.Tick(10)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.Zero, Producer("B").PlayPosition)
    End Sub

#End Region


#Region " Seeks while paused "

    <TestMethod>
    Public Sub Pause_Main_PausedAtPosition()
        CreatePlaylist("PA:60")
        Play("A")
        AdvanceTo(10000)

        mDriver.PauseAll()

        Assert.IsTrue(Item("A").IsPaused)
        Assert.AreEqual(TimeSpan.FromSeconds(10), Item("A").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub Pause_Resume_NotPaused()
        CreatePlaylist("PA:60")
        Play("A")
        AdvanceTo(10000)
        mDriver.PauseAll()

        mDriver.ResumeAll()

        Assert.IsFalse(Item("A").IsPaused)
        Assert.IsTrue(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Pause_StopSingle_NotPaused()
        CreatePlaylist("PA:60")
        Play("A")
        AdvanceTo(10000)
        mDriver.PauseAll()

        mDriver.StopSingle(Item("A"))

        Assert.IsFalse(Item("A").IsPaused)
        Assert.IsFalse(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub PausedSeek_Forward_ClockFollowsNothingStarts()
        CreatePlaylist("PA:60 pK:10-p30")
        Play("A")
        AdvanceTo(10000)
        mDriver.PauseAll()

        mDriver.Seek(Producer("A"), 35000)
        AdvanceTo(36000)

        Assert.AreEqual(35000.0, Status.PlaylistTime, 0.001)
        Assert.IsFalse(Item("K").IsPlaying)
        Assert.IsTrue(Item("A").IsPaused)
    End Sub


    <TestMethod>
    Public Sub PausedSeek_OverClockItem_CaughtUpAtResume()
        CreatePlaylist("PA:60 pK:10-p30")
        Play("A")
        AdvanceTo(10000)
        mDriver.PauseAll()
        mDriver.Seek(Producer("A"), 35000)
        AdvanceTo(36000)

        mDriver.ResumeAll()

        Assert.IsTrue(Item("K").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(5), Producer("K").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub PausedSeek_OverDependant_CaughtUpAtResume()
        CreatePlaylist("PA:60 PB:20-S20")
        Play("A")
        AdvanceTo(10000)
        mDriver.PauseAll()
        mDriver.Seek(Producer("A"), 30000)
        AdvanceTo(31000)
        Assert.IsFalse(Item("B").IsPlaying)

        mDriver.ResumeAll()

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(10), Producer("B").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub PausedSeek_Resume_GoesOnFromSeek()
        CreatePlaylist("PA:60")
        Play("A")
        AdvanceTo(10000)
        mDriver.PauseAll()
        mDriver.Seek(Producer("A"), 30000)
        AdvanceTo(31000)

        mDriver.ResumeAll()
        AdvanceTo(32000)

        Assert.AreEqual(TimeSpan.FromSeconds(31), Producer("A").PlayPosition)
        Assert.AreEqual(31000.0, Status.PlaylistTime, 0.001)
    End Sub


    <TestMethod>
    Public Sub PausedSeek_BackBeforeClockItem_ParallelGoesOnWhereItWas()
        CreatePlaylist("PA:60 pK:10-p20")
        Play("A")
        AdvanceTo(20000)
        AdvanceTo(25000)
        Assert.IsTrue(Item("K").IsPlaying)
        mDriver.PauseAll()

        mDriver.Seek(Producer("A"), 15000)
        AdvanceTo(16000)

        Assert.IsTrue(Item("K").IsPaused)
        Assert.AreEqual("", Pending())

        mDriver.ResumeAll()
        AdvanceTo(16500)

        Assert.IsTrue(Item("K").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(5.5), Item("K").PlayPosition)
        Assert.AreEqual(1, mDriver.Started.Where(Function(n) n = "K").Count())
    End Sub

#End Region


#Region " Effects "

    <TestMethod>
    Public Sub Resume_FinishedEffect_StaysAtLastValue()
        CreatePlaylist("PA:300", withFade:=True)
        Play("A")
        AdvanceTo(6000)
        AdvanceTo(60000)
        Assert.AreEqual(0.3, mFade.EffectiveVolume, 0.001)

        mDriver.PauseAll()
        mDriver.Tick(100)
        mDriver.ResumeAll()

        Assert.AreEqual(TimeSpan.FromSeconds(54), mFade.PlayPosition)
        Assert.AreEqual(0.3, mFade.EffectiveVolume, 0.001)

        AdvanceTo(61000)

        Assert.AreEqual(0.3, mFade.EffectiveVolume, 0.001)
    End Sub


    <TestMethod>
    Public Sub Resume_HalfDoneEffect_GoesOn()
        CreatePlaylist("PA:300", withFade:=True)
        Play("A")
        AdvanceTo(6000)
        AdvanceTo(7000)
        Assert.AreEqual(0.65, mFade.EffectiveVolume, 0.001)

        mDriver.PauseAll()
        mDriver.Tick(100)
        mDriver.ResumeAll()

        Assert.AreEqual(TimeSpan.FromSeconds(1), mFade.PlayPosition)
        Assert.AreEqual(0.65, mFade.EffectiveVolume, 0.001)

        AdvanceTo(7500)

        Assert.AreEqual(TimeSpan.FromSeconds(1.5), mFade.PlayPosition)
        Assert.AreEqual(0.475, mFade.EffectiveVolume, 0.001)
    End Sub


    <TestMethod>
    Public Sub Effect_SecondRunTickFirst_KeepsPlaying()
        CreatePlaylist("PA:300", withFade:=True)
        mDriver.IsTickFirst = True
        Play("A")
        AdvanceTo(6000)
        mDriver.StopSingle(mFade)

        mDriver.Play(mFade, ExecutionTypes.MainContinuePrev, ManualStarts.PlaySelected)
        AdvanceTo(6100)

        Assert.IsTrue(mFade.IsPlaying)
        Assert.AreEqual(1, mDriver.Stopped.Where(Function(n) n = "F").Count())
    End Sub


    <TestMethod>
    Public Sub Effect_TargetPausedTickFirst_Kept()
        CreatePlaylist("PA:300", withFade:=True)
        mDriver.IsTickFirst = True
        Play("A")
        AdvanceTo(6000)

        mDriver.PauseAll()
        mDriver.Tick(100)
        mDriver.ResumeAll()

        Assert.IsTrue(mFade.IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "F")
    End Sub


    <TestMethod>
    Public Sub Effect_TargetEnded_EffectEnded()
        CreatePlaylist("PA:300", withFade:=True)
        Play("A")
        AdvanceTo(6000)

        mDriver.ReachEnd(Producer("A"))

        CollectionAssert.Contains(mDriver.Stopped, "F")
    End Sub


    <TestMethod>
    Public Sub Effect_StartedWithoutPlayingTarget_EndedAtOnce()
        CreatePlaylist("PA:300", withFade:=True)

        mDriver.Play(mFade, ExecutionTypes.MainContinuePrev)

        CollectionAssert.Contains(mDriver.Stopped, "F")
    End Sub


    <TestMethod>
    Public Sub Resume_EffectOnFile_ChainAppliedAtOnce()
        Dim file As New PlayerActionFile("C:\Missing\A.wav") With {
            .Name = "A", .HasDuration = True, .Duration = TimeSpan.FromSeconds(60)
        }
        Dim fade = CreateFade()
        fade.TargetList.Add(file)
        file.Effects.Add(fade)
        file.PrepareStart()
        file.Start()
        fade.PrepareStart()
        fade.Start()
        file.PlayPosition = TimeSpan.FromSeconds(1)
        fade.UpdatePlayPosition()
        Assert.AreEqual(0.65, file.EffectiveVolume, 0.001)
        file.Stop(True)
        fade.Stop(True)

        file.Start()
        fade.Start()

        Assert.AreEqual(0.65, file.EffectiveVolume, 0.001)
    End Sub


    <TestMethod>
    Public Sub Effect_NoTargetPlayingAtTick_StaysPlaying()
        Dim target = CreateTarget()
        Dim fade = CreateFade()
        fade.TargetList.Add(target)
        fade.PrepareStart()
        fade.Start()
        target.Stop(True)

        fade.UpdatePlayPosition()

        Assert.IsTrue(fade.IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Arrange_Unchanged_TargetAndEffectListsKept()
        mList = TestPlaylistUtility.CreateCollection("PA:60")
        Dim fade = CreateFade()
        mList.Items.Add(fade)
        mList.ArrangeStructure()
        Dim targets = fade.TargetList
        Dim effects = Producer("A").Effects
        Dim changes = 0
        AddHandler CType(targets, Specialized.INotifyCollectionChanged).CollectionChanged, Sub(s, e) changes += 1
        Assert.AreEqual(1, targets.Count)

        mList.ArrangeStructure()

        Assert.AreEqual(0, changes)
        Assert.AreSame(targets, fade.TargetList)
        Assert.AreSame(effects, Producer("A").Effects)
    End Sub


    <TestMethod>
    Public Sub Arrange_TargetAdded_ListReplacedOldKeptWhole()
        mList = TestPlaylistUtility.CreateCollection("PA:60")
        Dim fade = CreateFade()
        mList.Items.Add(fade)
        mList.ArrangeStructure()
        Dim targets = fade.TargetList

        mList.Items.Insert(1, TestPlaylistUtility.CreatePlayerAction("PB:60", TimeSpan.FromSeconds(60)))

        Assert.AreEqual(1, targets.Count)
        Assert.AreEqual(2, fade.TargetList.Count)
    End Sub


    <TestMethod>
    Public Sub Effect_ResumeAfterStop_NotStarted()
        Dim target = CreateTarget()
        Dim fade = CreateFade()
        fade.TargetList.Add(target)
        fade.PrepareStart()
        fade.Start()
        fade.Stop(False)

        fade.Start()

        Assert.IsFalse(fade.IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Effect_PrepareStartAfterStop_Started()
        Dim target = CreateTarget()
        Dim fade = CreateFade()
        fade.TargetList.Add(target)
        fade.PrepareStart()
        fade.Start()
        fade.Stop(False)
        fade.PrepareStart()

        fade.Start()

        Assert.IsTrue(fade.IsPlaying)
    End Sub


    <TestMethod>
    Public Sub PanningAutomation_Apply_VolumeUntouched()
        Dim target = CreateTarget()
        target.Volume = 0.8F

        Dim pan As New PlayerActionPanningAutomation()
        pan.AutomationPointList = New AutomationPointCollection() From {
            New AutomationPoint(0, 0.0F), New AutomationPoint(1000, 1.0F)
        }
        pan.TargetList.Add(target)
        pan.PrepareStart()
        pan.Start()

        target.Progress(TimeSpan.FromMilliseconds(500))
        pan.UpdatePlayPosition()
        target.Progress(TimeSpan.FromMilliseconds(600))
        pan.UpdatePlayPosition()

        Assert.IsFalse(target.LastEffectiveVolume.HasValue)
        Assert.AreEqual(0.6, target.LastEffectivePosition.Value.X, 0.000001)
        Assert.AreEqual(0.6, pan.EffectivePosition.X, 0.000001)
    End Sub

#End Region


#Region " Utility "

    Private Sub CreatePlaylist(def As String, Optional withFade As Boolean = False)
        mList = TestPlaylistUtility.CreateCollection(def)

        If withFade Then
            AddFade()
        End If

        mDriver = New TestPlaybackDriver(mList)
    End Sub


    ''' <summary>
    ''' Set the wall clock to the given time of the test's day. Call before the playlist is created.
    ''' </summary>
    Private Shared Sub SetClock(hour As Integer, minute As Integer, second As Integer)
        TestTimeService.CurrentTime = New TestTimeService().GetTime(2019, 10, 5, hour, minute, second)
    End Sub


    ''' <summary>
    ''' A file A of twenty seconds and B cross-fading into it five seconds before its end.
    ''' </summary>
    Private Sub CreateCrossFadeList()
        mList = TestPlaylistUtility.CreateCollection("PA:20 PB:30-B5")
        Item("B").ExecutionType = ExecutionTypes.MainCrossFade
        Item("B").DelayType = DelayTypes.TimedBeforeEnd
        Item("B").DelayBefore = TimeSpan.FromSeconds(5)
        mDriver = New TestPlaybackDriver(mList)
    End Sub


    ''' <summary>
    ''' The example's shape: a file A of twenty seconds and its effect rows F and G starting with it, then the given
    ''' items; B cross-fades into A seven seconds after its start or five seconds before its end (not for a manual type).
    ''' </summary>
    Private Sub CreateEffectRowsList(rest As String, crossFadeType As DelayTypes)
        mList = TestPlaylistUtility.CreateCollection("PA:20 EF-S EG-S " & rest)
        SetEffectRows("F", "G")

        If crossFadeType <> DelayTypes.Manual Then
            Item("B").ExecutionType = ExecutionTypes.MainCrossFade
            Item("B").DelayType = crossFadeType
            Item("B").DelayReference = DelayReferences.LastProducer
            Item("B").DelayBefore = TimeSpan.FromSeconds(If(crossFadeType = DelayTypes.TimedFromStart, 7, 5))
        End If

        mList.ArrangeStructure()
        mDriver = New TestPlaybackDriver(mList)
    End Sub


    ''' <summary>
    ''' Make the given effects effect rows as in the example: no duration, acting on the main producer above them.
    ''' </summary>
    Private Sub SetEffectRows(ParamArray names() As String)
        For Each name In names
            Effect(name).HasDuration = False
            Effect(name).EffectTargetMain = EffectTargets.Last
        Next

        mList.ArrangeStructure()
    End Sub


    ''' <summary>
    ''' A global parallel G, a file A with its effect rows F and H starting with it, below them the parallels X and Y
    ''' of A, then B with its parallel Z.
    ''' </summary>
    Private Sub CreateEffectRowsOfferList()
        mList = TestPlaylistUtility.CreateCollection("pG PA:20 EF-S EH-S pX pY PB pZ")
        SetEffectRows("F", "H")
        mDriver = New TestPlaybackDriver(mList)
    End Sub


    ''' <summary>
    ''' A structure edit that changes nothing for A and B: a manual parallel added at the end.
    ''' </summary>
    Private Sub AddParallelAtEnd()
        mList.Items.Add(TestPlaylistUtility.CreatePlayerAction("pZ", TimeSpan.FromSeconds(10)))
        mDriver.EditsDone()
    End Sub


    ''' <summary>
    ''' Change an item as the editor does, then hand the edit to the library.
    ''' </summary>
    Private Sub Edit(name As String, change As Action(Of PlayerAction))
        change(Item(name))
        mDriver.EditsDone()
    End Sub


    ''' <summary>
    ''' The names of the manual parallels on offer, in their order.
    ''' </summary>
    Private Function Offered() As String
        Return String.Join(" ", Status.ActiveParallels.
                                Where(Function(a) a IsNot Nothing AndAlso a.DelayType = DelayTypes.Manual).
                                Select(Function(a) a.Name))
    End Function


    ''' <summary>
    ''' The given items with their parallel numbers, "G1 X2".
    ''' </summary>
    Private Function Numbered(ParamArray names() As String) As String
        Return String.Join(" ", names.Select(Function(n) $"{n}{Item(n).ParallelIndex}"))
    End Function


    ''' <summary>
    ''' A file A, a parallel X of ten seconds two seconds after A's start, and the fade F as a parallel effect one
    ''' second after X's start, acting on the given producer.
    ''' </summary>
    Private Function CreateListWithParallelFade(targetName As String) As PlayerActionEffect
        mList = TestPlaylistUtility.CreateCollection("PA:60 pX:10-S2")
        Dim fade = CreateFade()
        fade.ExecutionType = ExecutionTypes.Parallel
        fade.DelayReference = DelayReferences.LastAction
        fade.DelayBefore = TimeSpan.FromSeconds(1)
        mList.Items.Add(fade)
        fade.TargetList.Clear()
        fade.TargetList.Add(Producer(targetName))
        mDriver = New TestPlaybackDriver(mList)

        Return fade
    End Function


    ''' <summary>
    ''' The example's shape: a file A of sixty seconds, its effect rows F and G starting with it, its parallel X of
    ''' twenty seconds two seconds after A's start, and on X the parallel fade V one second after X's start; then the
    ''' given items.
    ''' </summary>
    Private Function CreateParallelFadeExample(Optional rest As String = "") As PlayerActionEffect
        mList = TestPlaylistUtility.CreateCollection(("PA:60 EF-S EG-S pX:20-S2 " & rest).Trim())
        SetEffectRows("F", "G")

        Dim fade = CreateFade()
        fade.Name = "V"
        fade.ExecutionType = ExecutionTypes.Parallel
        fade.DelayReference = DelayReferences.LastAction
        fade.DelayBefore = TimeSpan.FromSeconds(1)
        mList.Items.Insert(mList.Items.IndexOf(Item("X")) + 1, fade)
        fade.TargetList.Clear()
        fade.TargetList.Add(Producer("X"))
        mDriver = New TestPlaybackDriver(mList)

        Return fade
    End Function


    ''' <summary>
    ''' Play A and let it run four seconds: X plays two seconds, its fade V one second (volume 0.65).
    ''' </summary>
    Private Sub PlayParallelFadeExample()
        Play("A")
        AdvanceTo(2000)
        AdvanceTo(3000)
        AdvanceTo(4000)
    End Sub


    ''' <summary>
    ''' A file A of ten seconds and after it a cue T (as a slide action: it stays playing after its start).
    ''' </summary>
    Private Sub CreateListWithCue(delayType As DelayTypes)
        mList = TestPlaylistUtility.CreateCollection("PA:10")
        mList.Items.Add(New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev,
            .DelayType = delayType, .DelayReference = DelayReferences.LastProducer
        })
        mDriver = New TestPlaybackDriver(mList)
    End Sub


    Private Function Item(name As String) As PlayerAction
        Return mList.Items.Single(Function(a) a.Name = name)
    End Function


    Private Function Producer(name As String) As TestPlayerProducer
        Return CType(Item(name), TestPlayerProducer)
    End Function


    Private Function Effect(name As String) As TestPlayerEffect
        Return CType(Item(name), TestPlayerEffect)
    End Function


    ''' <summary>
    ''' Start the item as the "Next" command does.
    ''' </summary>
    Private Sub Play(name As String)
        Dim act = Item(name)
        Dim interrupt = If(
            act.ExecutionType = ExecutionTypes.Parallel, ExecutionTypes.Parallel, ExecutionTypes.MainContinuePrev)

        mDriver.Play(act, interrupt)
    End Sub


    Private Sub PlayParallel(name As String)
        mDriver.Play(Item(name), ExecutionTypes.Parallel, ManualStarts.PlayParallel)
    End Sub


    Private Sub AdvanceTo(playlistTime As Double)
        mDriver.AdvanceTo(playlistTime)
    End Sub


    ''' <summary>
    ''' The pending triggers as the operator sees them (<see cref="TestMessageLog.PendingTriggers"/>).
    ''' </summary>
    Private Function Pending() As String
        Return mLog.PendingTriggers
    End Function


    ''' <summary>
    ''' A fade-out to 0.3 over two seconds, five seconds after the start of the last producer.
    ''' </summary>
    Private Function CreateFade() As PlayerActionEffect
        Dim fade As New PlayerActionEffect(GeneratedVolumeAutomationTypes.FadeIn, TimeSpan.FromSeconds(2)) With {
            .Name = "F"
        }
        fade.AutomationPointList = New AutomationPointCollection() From {
            New AutomationPoint(0, 1), New AutomationPoint(2000, 0.3F)
        }
        fade.ExecutionType = ExecutionTypes.MainContinuePrev
        fade.DelayType = DelayTypes.TimedFromStart
        fade.DelayReference = DelayReferences.LastProducer
        fade.DelayBefore = TimeSpan.FromSeconds(5)
        fade.HasDuration = False
        Return fade
    End Function


    ''' <summary>
    ''' Add the fade to the list, and the producer "A" as its target. Call before the driver is created.
    ''' </summary>
    Private Function AddFade() As PlayerActionEffect
        mFade = CreateFade()
        mList.Items.Add(mFade)

        If Not mFade.TargetList.Contains(Producer("A")) Then
            mFade.TargetList.Add(Producer("A"))
        End If

        Return mFade
    End Function


    Private Function CreateTarget() As TestPlayerProducer
        Dim target As New TestPlayerProducer With {
            .Name = "A", .HasDuration = True, .Duration = TimeSpan.FromSeconds(60)
        }
        target.PrepareStart()
        target.Start()
        Return target
    End Function

#End Region

End Class
