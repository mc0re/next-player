Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' Pending triggers after playlist edits: a real <see cref="PlayerActionCollection"/> played by the real
''' <see cref="AudioPlaybackLibrary"/> through <see cref="TestPlaybackDriver"/>.
''' </summary>
''' <remarks>
''' Standard set-up: the carrier "C" (1000 s) plays from 0 and keeps the playlist clock defined, the reference "R"
''' (10 s) plays from 1000, now is 1500 (<see cref="StartReference"/>). Relative to R: start + 2 s is 3000, end + 2 s
''' is 13000; relative to C: start + 2 s is 2000, end + 5 s is 1005000.
''' The pending triggers are read as the operator sees them: "name@playlist ms", "name@hh:mm:ss" for the time of day.
''' </remarks>
<TestClass>
<TestCategory("Playlist edit triggers")>
Public Class PlaylistEditTriggerTest

#Region " Fields "

    Private mLog As TestMessageLog


    Private mList As PlayerActionCollection


    Private mDriver As TestPlaybackDriver

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Initialize()
        InterfaceMapper.SetInstance(Of IEffectDurationConfiguration)(New TestEffectDurationConfiguration())
        InterfaceMapper.SetInstance(Of IEffectGenerator)(New EffectGenerator())
        InterfaceMapper.SetInstance(Of ILogger)(New LoggerConfiguration().CreateLogger())
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)

        Dim timeService As New TestTimeService()
        InterfaceMapper.SetInstance(Of ITimeService)(timeService)
        TestTimeService.CurrentTime = timeService.GetTime(2019, 10, 5, 12, 0, 0)
    End Sub

#End Region


#Region " Without edits "

    <TestMethod>
    Public Sub Trigger_ReferencePlaying_Pending()
        StartReference("PC:1000 PR:10 PD-S2")

        Assert.AreEqual("D@3000", Pending())
    End Sub


    <TestMethod>
    Public Sub Trigger_TimePasses_DependantStarts()
        StartReference("PC:1000 PR:10 PD-S2")

        AdvanceTo(2900)
        Assert.IsFalse(Item("D").IsPlaying)

        AdvanceTo(3100)
        Assert.IsTrue(Item("D").IsPlaying)
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub Trigger_ReferenceEnded_StartsAfterEnd()
        EndReference("PC:1000 PR:10 PD-E5")
        Assert.AreEqual("D@16000", Pending())

        AdvanceTo(16500)

        Assert.IsTrue(Item("D").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub PlayNext_ParallelReferenceKeepsPlaying_TriggerKept()
        CreatePlaylist("PA:100 pP:60 pQ-E PN:100")
        Play("A")
        AdvanceTo(1000)
        Play("P")
        Assert.AreEqual("Q@61000", Pending())
        AdvanceTo(10000)

        mDriver.Play(Item("N"), ExecutionTypes.MainStopPrev)

        Assert.IsTrue(Item("P").IsPlaying)
        Assert.AreEqual("Q@61000", Pending())
    End Sub


    <TestMethod>
    Public Sub Trigger_ReferenceWithStartPosition_BeforeEndFromStartPosition()
        CreatePlaylist("PA:100 PB-B5")
        Producer("A").StartPosition = TimeSpan.FromSeconds(30)

        Play("A")

        Assert.AreEqual("B@65000", Pending())
    End Sub


    <TestMethod>
    Public Sub Trigger_PlaylistClockDue_StartsAndLaterTriggersToo()
        CreatePlaylist("pG-p5 PA:100 PB-S8")
        Play("A")
        Assert.AreEqual("G@5000 B@8000", Pending())

        AdvanceTo(6000)
        AdvanceTo(9000)

        Assert.IsTrue(Item("G").IsPlaying)
        Assert.IsTrue(Item("B").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Trigger_DisabledPlaylistClockItem_NoTrigger()
        CreatePlaylist("pG-p5 PA:100")
        Item("G").IsEnabled = False

        Play("A")

        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub PauseAll_TimeOfDayTriggerPending_Paused()
        StartCarrier("PC:1000 PK-w46800")

        mDriver.PauseAll()

        Assert.IsFalse(Item("C").IsPlaying)
        Assert.AreEqual("K@13:00:00", Pending())
    End Sub


    <TestMethod>
    Public Sub StopSingle_PlaylistClockTriggerPending_Stopped()
        StartCarrier("PC:1000 PK-p600")

        mDriver.StopSingle(Item("C"))

        Assert.IsFalse(Item("C").IsPlaying)
        Assert.AreEqual("K@600000", Pending())
    End Sub


    <TestMethod>
    Public Sub PauseAll_ThenResume_BeforeEndKept()
        CreatePlaylist("PA:100 PB-B5")
        Play("A")
        AdvanceTo(10000)

        mDriver.PauseAll()
        mDriver.ResumeAll()

        Assert.AreEqual("B@95000", Pending())
    End Sub

#End Region


#Region " Move "

    <TestMethod>
    Public Sub MoveUp_ReferencePlaying_TriggerFollowsNewReference()
        StartReference("PC:1000 PR:10 PD-S2")

        MoveUp("D")

        Assert.AreEqual("D@2000", Pending())
    End Sub


    <TestMethod>
    Public Sub MoveUp_NewReferenceInPast_TriggerDropped()
        StartReference("PC:1000 PR:10 PD-S2")
        AdvanceTo(2500)

        MoveUp("D")

        Assert.AreEqual("", Pending())
        AdvanceTo(3500)
        Assert.IsFalse(Item("D").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub MoveUp_ReferenceNotStarted_TriggerFromNewReference()
        StartCarrier("PC:1000 PR:10 PD-S2")
        Assert.AreEqual("", Pending())

        MoveUp("D")

        Assert.AreEqual("D@2000", Pending())
    End Sub


    <TestMethod>
    Public Sub MoveUp_ReferenceEnded_TriggerFollowsNewReference()
        EndReference("PC:1000 PR:10 PD-E5")

        MoveUp("D")

        Assert.AreEqual("D@1005000", Pending())
    End Sub


    <TestMethod>
    Public Sub MoveUp_ParallelReferencePlaying_TriggerFollowsNewReference()
        StartReference("PC:1000 pR:10 pD-S2")

        MoveUp("D")

        Assert.AreEqual("D@2000", Pending())
    End Sub


    <TestMethod>
    Public Sub MoveDown_BelowNotStartedProducer_TriggerDropped()
        StartReference("PC:1000 PR:10 PD-S2 PX")

        MoveDown("D")

        Assert.AreEqual("", Pending())
        AdvanceTo(3500)
        Assert.IsFalse(Item("D").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub MoveDown_BelowEffect_TriggerKept()
        StartReference("PC:1000 PR:10 PD-S2 EX")

        MoveDown("D")

        Assert.AreEqual("D@3000", Pending())
    End Sub


    <TestMethod>
    Public Sub MoveDown_ActionAboveBecomesEffect_TriggerDropped()
        StartReference("PC:1000 PR:10 PD-s2 EX")
        Assert.AreEqual("D@3000", Pending())

        MoveDown("D")

        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub MoveDown_ReferenceBelowDependant_TriggerFollowsNewReference()
        StartReference("PC:1000 PR:10 PD-S2")

        MoveDown("R")

        Assert.AreEqual("D@2000", Pending())
    End Sub


    <TestMethod>
    Public Sub MoveUp_PlayingReference_KeepsPlayingAndTrigger()
        StartReference("PC:1000 EX PR:10 PD-E2")

        MoveUp("R")

        Assert.IsTrue(Item("R").IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "R")
        Assert.AreEqual("D@13000", Pending())
    End Sub


    <TestMethod>
    Public Sub MoveDown_PlayingReference_KeepsPlayingAndTrigger()
        StartReference("PC:1000 PR:10 EX PD-E2")

        MoveDown("R")

        Assert.IsTrue(Item("R").IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "R")
        Assert.AreEqual("D@13000", Pending())
    End Sub


    <TestMethod>
    Public Sub MoveDown_ClockItem_TriggerKept()
        StartCarrier("PC:1000 PK-p60 PX")
        Assert.AreEqual("K@60000", Pending())

        MoveDown("K")

        Assert.AreEqual("K@60000", Pending())
    End Sub

#End Region


#Region " Add "

    <TestMethod>
    Public Sub AddProducerAbove_ReferencePlaying_TriggerDropped()
        StartReference("PC:1000 PR:10 PD-S2")

        Insert(2, "PN")

        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub AddEffectAbove_ReferencePlaying_TriggerKept()
        StartReference("PC:1000 PR:10 PD-S2")

        Insert(2, "EN")

        Assert.AreEqual("D@3000", Pending())
    End Sub


    <TestMethod>
    Public Sub AddProducerAbove_ReferenceEnded_TriggerDropped()
        EndReference("PC:1000 PR:10 PD-E5")

        Insert(2, "PN")

        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub AddUnrelated_ReferenceEnded_TriggerKept()
        EndReference("PC:1000 PR:10 PD-E5")

        Insert(3, "EZ")

        Assert.AreEqual("D@16000", Pending())
    End Sub


    <TestMethod>
    Public Sub AddDependant_ReferencePlaying_TriggerSet()
        StartReference("PC:1000 PR:10 PX")

        Insert(2, "PN-S4")

        Assert.AreEqual("N@5000", Pending())
    End Sub


    <TestMethod>
    Public Sub AddDependant_TimeInPast_NoTrigger()
        StartReference("PC:1000 PR:10 PX")

        Insert(2, "PN-S0")

        Assert.AreEqual("", Pending())
        AdvanceTo(2000)
        Assert.IsFalse(Item("N").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub AddSeveral_ReferencePlaying_TriggersSet()
        StartReference("PC:1000 PR:10 PX")

        mList.Items.Insert(2, TestPlaylistUtility.CreatePlayerAction("EN1-S4", TimeSpan.FromSeconds(10)))
        mList.Items.Insert(3, TestPlaylistUtility.CreatePlayerAction("EN2-S6", TimeSpan.FromSeconds(10)))
        mDriver.EditsDone()

        Assert.AreEqual("N1@5000 N2@7000", Pending())
    End Sub


    <TestMethod>
    Public Sub AddClockItem_PlaylistActive_TriggerSet()
        StartCarrier("PC:1000")

        Insert(1, "PK-p60")

        Assert.AreEqual("K@60000", Pending())
    End Sub


    <TestMethod>
    Public Sub AddTimeOfDayItem_PlaylistActive_TriggerSet()
        StartCarrier("PC:1000")

        Insert(1, "PK-w43800")

        Assert.AreEqual("K@12:10:00", Pending())
    End Sub


    <TestMethod>
    Public Sub Edit_ZeroDelayDependantJustStarted_StartsOnce()
        CreatePlaylist("PC:1000 PR:10 PD-S0")
        Play("C")
        AdvanceTo(1000)
        Play("R")

        Insert(3, "EZ")
        AdvanceTo(2000)

        Assert.AreEqual(1, mDriver.Started.Where(Function(n) n = "D").Count())
    End Sub


    <TestMethod>
    Public Sub Edit_LaterMainPlaying_NextActionKept()
        StartReference("PC:1000 PR:10 PN PZ")
        Assert.AreSame(Item("N"), mDriver.Library.PlaybackStatus.NextAction)

        Edit("Z", Sub(a) a.DelayBefore = TimeSpan.FromSeconds(1))

        Assert.AreSame(Item("N"), mDriver.Library.PlaybackStatus.NextAction)
    End Sub


    <TestMethod>
    Public Sub Edit_NothingActive_NothingPending()
        CreatePlaylist("PC:1000 PR:10 PD-S2")

        MoveUp("D")
        Edit("D", Sub(a) a.DelayBefore = TimeSpan.FromSeconds(4))
        Insert(1, "PN-S1")

        Assert.AreEqual("", Pending())
    End Sub

#End Region


#Region " Delete "

    <TestMethod>
    Public Sub DeleteItem_TriggerPending_TriggerRemoved()
        StartReference("PC:1000 PR:10 PD-S2")
        Dim deleted = Item("D")

        Delete("D")

        Assert.AreEqual("", Pending())
        AdvanceTo(3500)
        Assert.IsFalse(deleted.IsPlaying)
    End Sub


    <TestMethod>
    Public Sub DeleteItem_ReferenceEnded_TriggerRemoved()
        EndReference("PC:1000 PR:10 PD-E5")
        Assert.AreEqual("D@16000", Pending())

        Delete("D")

        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub DeleteItem_ClockTriggerPending_TriggerRemoved()
        StartCarrier("PC:1000 PK-p60")
        Assert.AreEqual("K@60000", Pending())

        Delete("K")

        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub DeleteSeveral_TriggersPending_TriggersRemoved()
        StartReference("PC:1000 PR:10 ED-S2 EE-S3")
        Assert.AreEqual("D@3000 E@4000", Pending())

        mList.Items.Remove(Item("D"))
        mList.Items.Remove(Item("E"))
        mDriver.EditsDone()

        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub DeleteReference_Playing_Stopped()
        StartReference("PC:1000 PR:10 PD-S2")
        Dim deleted = Item("R")

        Delete("R")

        CollectionAssert.Contains(mDriver.Stopped, "R")
        Assert.IsFalse(deleted.IsPlaying)
    End Sub


    <TestMethod>
    Public Sub DeleteReference_Playing_NoLongerActive()
        StartReference("PC:1000 PR:10 PD-S2")
        Dim deleted = Item("R")

        Delete("R")

        Assert.AreNotSame(Of Object)(deleted, mDriver.Library.PlaybackStatus.ActiveMainAction)
        Assert.AreNotSame(Of Object)(deleted, mDriver.Library.PlaybackStatus.ActiveMainProducer)
    End Sub


    <TestMethod>
    Public Sub DeleteReference_Playing_TriggerFollowsNewReference()
        StartReference("PC:1000 PR:10 PD-S4")
        Assert.AreEqual("D@5000", Pending())

        Delete("R")

        Assert.AreEqual("D@4000", Pending())
    End Sub


    <TestMethod>
    Public Sub DeleteReference_NothingAbove_TriggerRemoved()
        CreatePlaylist("PR:10 PD-S2")
        Play("R")
        AdvanceTo(500)
        Assert.AreEqual("D@2000", Pending())

        Delete("R")

        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub DeleteReference_Ended_TriggerFollowsNewReference()
        EndReference("PC:1000 PR:10 PD-E5")

        Delete("R")

        Assert.AreEqual("D@1005000", Pending())
    End Sub


    <TestMethod>
    Public Sub DeleteReference_NotStarted_TriggerFromNewReference()
        StartCarrier("PC:1000 PR:10 PD-S2")

        Delete("R")

        Assert.AreEqual("D@2000", Pending())
    End Sub


    <TestMethod>
    Public Sub DeleteReference_ParallelPlaying_Stopped()
        StartReference("PC:1000 pR:10 pD-S2")
        Dim deleted = Item("R")

        Delete("R")

        CollectionAssert.Contains(mDriver.Stopped, "R")
        Assert.IsFalse(deleted.IsPlaying)
    End Sub


    <TestMethod>
    Public Sub DeleteReference_ParallelPlaying_TriggerFollowsNewReference()
        StartReference("PC:1000 pR:10 pD-S2")

        Delete("R")

        Assert.AreEqual("D@2000", Pending())
    End Sub


    <TestMethod>
    Public Sub DeleteItem_Paused_Stopped()
        StartReference("PC:1000 PR:10")
        mDriver.PauseAll()

        Delete("R")

        CollectionAssert.Contains(mDriver.Stopped, "R")
    End Sub


    <TestMethod>
    Public Sub DeleteLastMainItem_NextActionCleared()
        CreatePlaylist("PC:1000 PR:10")
        Play("C")

        Delete("R")

        Assert.IsNull(mDriver.Library.PlaybackStatus.NextAction)
    End Sub


    <TestMethod>
    Public Sub DeleteReference_Playing_NextIsItsFollower()
        StartReference("PC:1000 PX PR:10 PY")

        Delete("R")

        Assert.AreSame(Item("Y"), mDriver.Library.PlaybackStatus.NextAction)
    End Sub


    <TestMethod>
    Public Sub DeletePlaying_StructureChangedDuringReconcile_StoppedByNextReconcile()
        StartReference("PC:1000 pR:10 pS PX")
        Dim parallels As New TestFailingList(Item("C").Parallels)
        Item("C").Parallels = parallels

        mList.Items.Remove(Item("R"))
        parallels.IsFailing = True
        Assert.ThrowsExactly(Of InvalidOperationException)(Sub() mDriver.EditsDone())
        parallels.IsFailing = False
        Insert(2, "EZ")

        CollectionAssert.Contains(mDriver.Stopped, "R")
    End Sub

#End Region


#Region " Enable and disable "

    <TestMethod>
    Public Sub DisableItem_TriggerPending_TriggerRemoved()
        StartReference("PC:1000 PR:10 PD-S2")

        Edit("D", Sub(a) a.IsEnabled = False)

        Assert.AreEqual("", Pending())
        AdvanceTo(3500)
        Assert.IsFalse(Item("D").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub EnableItem_ReferencePlaying_TriggerRestored()
        StartReference("PC:1000 PR:10 PD-S2")
        Edit("D", Sub(a) a.IsEnabled = False)

        Edit("D", Sub(a) a.IsEnabled = True)

        Assert.AreEqual("D@3000", Pending())
    End Sub


    <TestMethod>
    Public Sub EnableItem_ReferenceEnded_TriggerRestored()
        EndReference("PC:1000 PR:10 PD-E5")
        Edit("D", Sub(a) a.IsEnabled = False)
        Assert.AreEqual("", Pending())

        Edit("D", Sub(a) a.IsEnabled = True)

        Assert.AreEqual("D@16000", Pending())
    End Sub


    <TestMethod>
    Public Sub DisableItem_ReferenceNotStarted_NotStartedByReference()
        StartCarrier("PC:1000 PR:10 PD-S2")

        Edit("D", Sub(a) a.IsEnabled = False)
        Play("R")

        Assert.AreEqual("", Pending())
        AdvanceTo(4000)
        Assert.IsFalse(Item("D").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub DisableItem_TimeOfDayReference_NotStarted()
        CreatePlaylist("PC:1000 PK-w43205")

        Edit("K", Sub(a) a.IsEnabled = False)
        Play("C")

        Assert.AreEqual("", Pending())
        AdvanceTo(6000)
        Assert.IsFalse(Item("K").IsPlaying)
    End Sub



    <TestMethod>
    Public Sub EnableReference_Playing_TriggerFollowsReference()
        StartReference("PC:1000 PR:10 PD-S2")
        Edit("R", Sub(a) a.IsEnabled = False)

        Edit("R", Sub(a) a.IsEnabled = True)

        Assert.AreEqual("D@3000", Pending())
    End Sub


    <TestMethod>
    Public Sub DisableReference_Ended_TriggerFollowsNewReference()
        EndReference("PC:1000 PR:10 PD-E5")

        Edit("R", Sub(a) a.IsEnabled = False)

        Assert.AreEqual("D@1005000", Pending())
        Assert.IsFalse(Item("D").IsDisabledByReference)
    End Sub


    <TestMethod>
    Public Sub DisableReference_NotStarted_TriggerFromNewReference()
        StartCarrier("PC:1000 PR:10 PD-S2")

        Edit("R", Sub(a) a.IsEnabled = False)

        Assert.AreEqual("D@2000", Pending())
        Assert.IsFalse(Item("D").IsDisabledByReference)
    End Sub


    <TestMethod>
    Public Sub DisableClockItem_TriggerPending_TriggerRemoved()
        StartCarrier("PC:1000 PK-p60")

        Edit("K", Sub(a) a.IsEnabled = False)

        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub EnableClockItem_PlaylistActive_TriggerSet()
        StartCarrier("PC:1000 PK-p60")
        Edit("K", Sub(a) a.IsEnabled = False)

        Edit("K", Sub(a) a.IsEnabled = True)

        Assert.AreEqual("K@60000", Pending())
    End Sub

#End Region


#Region " Delay type, reference and delay "

    <TestMethod>
    Public Sub ChangeDelayType_ToAfterEnd_NewTrigger()
        StartReference("PC:1000 PR:10 PD-S2")

        Edit("D", Sub(a) a.DelayType = DelayTypes.TimedAfterEnd)

        Assert.AreEqual("D@13000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayType_ToBeforeEnd_NewTrigger()
        StartReference("PC:1000 PR:10 PD-S2")

        Edit("D", Sub(a) a.DelayType = DelayTypes.TimedBeforeEnd)

        Assert.AreEqual("D@9000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayType_ToManual_TriggerRemoved()
        StartReference("PC:1000 PR:10 PD-S2")

        Edit("D", Sub(a) a.DelayType = DelayTypes.Manual)

        Assert.AreEqual("", Pending())
        AdvanceTo(3500)
        Assert.IsFalse(Item("D").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub ChangeDelayType_FromManual_NewTrigger()
        StartReference("PC:1000 PR:10 PD-m2")
        Assert.AreEqual("", Pending())

        Edit("D", Sub(a) a.DelayType = DelayTypes.TimedFromStart)

        Assert.AreEqual("D@3000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayType_NewTimeInPast_TriggerDropped()
        StartReference("PC:1000 PR:10 PD-E2")
        AdvanceTo(9500)
        Assert.AreEqual("D@13000", Pending())

        Edit("D", Sub(a) a.DelayType = DelayTypes.TimedBeforeEnd)

        Assert.AreEqual("", Pending())
        AdvanceTo(10000)
        Assert.IsFalse(Item("D").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub ChangeDelayType_ReferenceEnded_NewTrigger()
        EndReference("PC:1000 PR:10 PD-E15")
        Assert.AreEqual("D@26000", Pending())

        Edit("D", Sub(a) a.DelayType = DelayTypes.TimedFromStart)

        Assert.AreEqual("D@16000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayReference_ToProducerAbove_NewTrigger()
        StartReference("PC:1000 PR:10 EX PD-s2")
        Play("X")
        Assert.AreEqual("D@3500", Pending())

        Edit("D", Sub(a) a.DelayReference = DelayReferences.LastProducer)

        Assert.AreEqual("D@3000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayReference_ToActionAbove_NewTrigger()
        StartReference("PC:1000 PR:10 EX PD-S2")
        Play("X")
        Assert.AreEqual("D@3000", Pending())

        Edit("D", Sub(a) a.DelayReference = DelayReferences.LastAction)

        Assert.AreEqual("D@3500", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayReference_ToPlaylistClock_NewTrigger()
        StartReference("PC:1000 PR:10 PD-S5")
        Assert.AreEqual("D@6000", Pending())

        Edit("D", Sub(a) a.DelayReference = DelayReferences.MainClock)

        Assert.AreEqual("D@5000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayReference_ToTimeOfDay_NewTrigger()
        StartReference("PC:1000 PR:10 PD-S5")

        Edit("D", Sub(a)
                      a.DelayBefore = New TimeSpan(12, 10, 0)
                      a.DelayReference = DelayReferences.WallClock
                  End Sub)

        Assert.AreEqual("D@12:10:00", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayReference_ClockTimeInPast_TriggerDropped()
        StartReference("PC:1000 PR:10 PD-S1")
        Assert.AreEqual("D@2000", Pending())

        Edit("D", Sub(a) a.DelayReference = DelayReferences.MainClock)

        Assert.AreEqual("", Pending())
        AdvanceTo(2500)
        Assert.IsFalse(Item("D").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_ReferencePlaying_NewTrigger()
        StartReference("PC:1000 PR:10 PD-S2")

        Edit("D", Sub(a) a.DelayBefore = TimeSpan.FromSeconds(4))

        Assert.AreEqual("D@5000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_ReferencePlaying_StartsAtNewTime()
        StartReference("PC:1000 PR:10 PD-S2")

        Edit("D", Sub(a) a.DelayBefore = TimeSpan.FromSeconds(4))

        AdvanceTo(4000)
        Assert.IsFalse(Item("D").IsPlaying)
        AdvanceTo(5500)
        Assert.IsTrue(Item("D").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_NewTimeInPast_TriggerDropped()
        StartReference("PC:1000 PR:10 PD-S2")

        Edit("D", Sub(a) a.DelayBefore = TimeSpan.FromMilliseconds(200))

        Assert.AreEqual("", Pending())
        AdvanceTo(3500)
        Assert.IsFalse(Item("D").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_NewTimeInPast_OneMessage()
        StartReference("PC:1000 PR:10 PD-S2")
        Dim before = mLog.TriggerMessages.Count

        Edit("D", Sub(a) a.DelayBefore = TimeSpan.FromMilliseconds(200))

        Assert.AreEqual(before + 1, mLog.TriggerMessages.Count)
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_ReferenceEnded_NewTrigger()
        EndReference("PC:1000 PR:10 PD-E5")

        Edit("D", Sub(a) a.DelayBefore = TimeSpan.FromSeconds(7))

        Assert.AreEqual("D@18000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_ParallelReferencePlaying_NewTrigger()
        StartReference("PC:1000 pR:10 pD-S2")

        Edit("D", Sub(a) a.DelayBefore = TimeSpan.FromSeconds(4))

        Assert.AreEqual("D@5000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_PlaylistClock_NewTrigger()
        StartCarrier("PC:1000 PK-p60")

        Edit("K", Sub(a) a.DelayBefore = TimeSpan.FromSeconds(90))

        Assert.AreEqual("K@90000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_TimeOfDay_NewTrigger()
        StartCarrier("PC:1000 PK-w43800")
        Assert.AreEqual("K@12:10:00", Pending())

        Edit("K", Sub(a) a.DelayBefore = New TimeSpan(12, 20, 0))

        Assert.AreEqual("K@12:20:00", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_TimeOfDayInPast_Tomorrow()
        StartCarrier("PC:1000 PK-w43800")

        Edit("K", Sub(a) a.DelayBefore = New TimeSpan(11, 50, 0))

        Assert.AreEqual("K@11:50:00", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_OtherItem_TriggersKept()
        StartReference("PC:1000 PR:10 PD-S2 PK-p60")
        Assert.AreEqual("D@3000 K@60000", Pending())

        Edit("K", Sub(a) a.DelayBefore = TimeSpan.FromSeconds(90))

        Assert.AreEqual("D@3000 K@90000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_Paused_TriggerAfterResume()
        StartReference("PC:1000 PR:10 PD-S2")
        mDriver.PauseAll()

        Edit("D", Sub(a) a.DelayBefore = TimeSpan.FromSeconds(4))
        mDriver.ResumeAll()

        Assert.AreEqual("D@5000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_NotYetGiven_TickUsesSnapshot()
        CreatePlaylist("PA:60 PB-S5")
        Play("A")
        Item("B").DelayBefore = TimeSpan.FromSeconds(8)

        AdvanceTo(6000)

        Assert.IsTrue(Item("B").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_GivenBetweenTicks_NextTickUsesIt()
        CreatePlaylist("PA:60 PB-S5")
        Play("A")
        AdvanceTo(1000)
        Item("B").DelayBefore = TimeSpan.FromSeconds(8)
        mDriver.EditsDone()

        AdvanceTo(6000)
        Assert.IsFalse(Item("B").IsPlaying)
        AdvanceTo(9000)

        Assert.IsTrue(Item("B").IsPlaying)
    End Sub

#End Region


#Region " Start position, stop position and duration "

    <TestMethod>
    Public Sub ChangeStopPosition_ReferencePlaying_AfterEndMoves()
        StartReference("PC:1000 PR:10 PD-E2")

        SetStopPosition("R", 3)

        Assert.AreEqual("D@10000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeStopPosition_ReferencePlaying_BeforeEndMoves()
        StartReference("PC:1000 PR:10 PD-B2")
        Assert.AreEqual("D@9000", Pending())

        SetStopPosition("R", 3)

        Assert.AreEqual("D@6000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeStopPosition_ReferencePlaying_FromStartKept()
        StartReference("PC:1000 PR:10 PD-S2")

        SetStopPosition("R", 3)

        Assert.AreEqual("D@3000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeStopPosition_BeforeEndInPast_TriggerDropped()
        StartReference("PC:1000 PR:10 PD-B2")

        SetStopPosition("R", 8)

        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeStopPosition_ParallelReferencePlaying_AfterEndMoves()
        StartReference("PC:1000 pR:10 pD-E2")

        SetStopPosition("R", 3)

        Assert.AreEqual("D@10000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeStartPosition_ReferencePlaying_TriggersKept()
        StartReference("PC:1000 PR:10 PD-E2")

        Producer("R").StartPosition = TimeSpan.FromSeconds(3)
        mDriver.EditsDone()

        Assert.AreEqual("D@13000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDuration_KnownAfterStart_BeforeEndSet()
        CreatePlaylist("PC:1000 PR:10 PD-B5")
        Item("R").HasDuration = False
        Play("C")
        AdvanceTo(1000)
        Play("R")
        AdvanceTo(1500)
        Assert.AreEqual("", Pending())

        Edit("R", Sub(a) a.HasDuration = True)

        Assert.AreEqual("D@6000", Pending())
    End Sub

#End Region


#Region " Seek "

    <TestMethod>
    Public Sub Seek_ParallelReferencePlaying_AfterEndMoves()
        StartReference("PC:1000 pR:10 pD-E2")

        Seek("R", 5500)

        Assert.AreEqual("D@8000", Pending())
    End Sub


    <TestMethod>
    Public Sub Seek_ParallelReferencePlaying_BeforeEndMoves()
        StartReference("PC:1000 pR:10 pD-B2")
        Assert.AreEqual("D@9000", Pending())

        Seek("R", 5500)

        Assert.AreEqual("D@4000", Pending())
    End Sub


    <TestMethod>
    Public Sub Seek_ParallelReferenceBackward_AfterEndMoves()
        StartReference("PC:1000 pR:10 pD-E2")

        Seek("R", 0)

        Assert.AreEqual("D@13500", Pending())
    End Sub


    <TestMethod>
    Public Sub Seek_ParallelReferencePlaying_DependantStartsAtNewTime()
        StartReference("PC:1000 pR:10 pD-E2")

        Seek("R", 5500)

        AdvanceTo(7500)
        Assert.IsFalse(Item("D").IsPlaying)
        AdvanceTo(8500)
        Assert.IsTrue(Item("D").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Seek_MainForward_AfterEndKept()
        StartReference("PC:1000 PR:10 PD-E2")

        Seek("R", 5500)

        Assert.AreEqual("D@13000", Pending())
    End Sub


    <TestMethod>
    Public Sub Seek_MainBackward_AfterEndKept()
        StartReference("PC:1000 PR:10 PD-E2")

        Seek("R", 0)

        Assert.AreEqual("D@13000", Pending())
    End Sub


    <TestMethod>
    Public Sub Seek_MainWhileParallelReferencePlays_AfterEndMoves()
        CreatePlaylist("PM:100 pR:10 pD-E2")
        Play("M")
        AdvanceTo(1000)
        Play("R")
        AdvanceTo(1500)
        Assert.AreEqual("D@13000", Pending())

        Seek("M", 6500)

        Assert.AreEqual("D@18000", Pending())
    End Sub


    <TestMethod>
    Public Sub Seek_WhilePaused_AfterEndMovesOnResume()
        StartReference("PC:1000 PD-E5 PR:10")
        Assert.AreEqual("D@1005000", Pending())
        mDriver.PauseAll()

        Seek("C", 501500)
        mDriver.ResumeAll()

        Assert.AreEqual("D@505000", Pending())
    End Sub


    <TestMethod>
    Public Sub Seek_MainWhileParallelReferencePlays_FromStartFollowsParallel()
        CreatePlaylist("PM:100 pP:60 pQ-S30")
        Play("M")
        AdvanceTo(10000)
        Play("P")
        AdvanceTo(12000)
        Assert.AreEqual("Q@40000", Pending())

        Seek("M", 60000)

        Assert.AreEqual("Q@88000", Pending())
        Assert.IsFalse(Item("Q").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Seek_ParallelReferenceForward_FromStartMoves()
        StartReference("PC:1000 pR:10 pD-S5")
        Assert.AreEqual("D@6000", Pending())

        Seek("R", 4000)

        Assert.AreEqual("D@2500", Pending())
    End Sub


    <TestMethod>
    Public Sub TimeOfDayTrigger_EditsAndSeek_Kept()
        StartReference("PC:1000 PR:10 PD-S2 PK-w43800")
        Assert.AreEqual("D@3000 K@12:10:00", Pending())

        MoveUp("D")
        Insert(1, "EN")
        Seek("R", 200)
        SetStopPosition("R", 1)
        Delete("D")

        StringAssert.EndsWith(Pending(), "K@12:10:00")
    End Sub

#End Region


#Region " Seek over and back, disabled reference "

    <TestMethod>
    Public Sub Seek_ForwardOverTrigger_StartsAtOnce()
        StartReference("PC:1000 PR:10 PD-S2")

        Seek("R", 4000)

        Assert.IsTrue(Item("D").IsPlaying)
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub Seek_BackBeforeFiredTrigger_PendingAgain()
        StartReference("PC:1000 PR:10 ED:1-S2")
        AdvanceTo(3500)
        mDriver.StopSingle(Item("D"))

        Seek("R", 500)

        Assert.AreEqual("D@3000", Pending())
    End Sub


    <TestMethod>
    Public Sub Seek_BackBeforeFiredTrigger_FiresAgain()
        StartReference("PC:1000 PR:10 ED:1-S2")
        AdvanceTo(3500)
        mDriver.StopSingle(Item("D"))

        Seek("R", 500)
        AdvanceTo(3500)

        Assert.AreEqual(2, mDriver.Started.Where(Function(n) n = "D").Count())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_FiredTriggerIntoFuture_PendingAgain()
        StartReference("PC:1000 PR:10 ED:1-S2")
        AdvanceTo(3500)
        mDriver.StopSingle(Item("D"))

        Edit("D", Sub(a) a.DelayBefore = TimeSpan.FromSeconds(4))

        Assert.AreEqual("D@5000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeDelayBefore_FiredTriggerIntoFuture_FiresAgain()
        StartReference("PC:1000 PR:10 ED:1-S2")
        AdvanceTo(3500)
        mDriver.StopSingle(Item("D"))

        Edit("D", Sub(a) a.DelayBefore = TimeSpan.FromSeconds(4))
        AdvanceTo(5500)

        Assert.AreEqual(2, mDriver.Started.Where(Function(n) n = "D").Count())
    End Sub


    <TestMethod>
    Public Sub DisableReference_Playing_KeepsPlaying()
        StartReference("PC:1000 PR:10 PD-S2")

        Edit("R", Sub(a) a.IsEnabled = False)

        Assert.IsTrue(Item("R").IsPlaying)
        CollectionAssert.DoesNotContain(mDriver.Stopped, "R")
    End Sub


    <TestMethod>
    Public Sub DisableReference_Playing_TriggerFollowsNewReference()
        StartReference("PC:1000 PR:10 PD-S2")

        Edit("R", Sub(a) a.IsEnabled = False)

        Assert.AreEqual("D@2000", Pending())
        Assert.IsTrue(Item("R").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub DisableReference_ParallelPlaying_DependantOutOfPlay()
        StartReference("PC:1000 pR:10 pD-S2")

        Edit("R", Sub(a) a.IsEnabled = False)

        Assert.AreEqual("", Pending())
    End Sub

#End Region


#Region " Cross-fade "

    <TestMethod>
    Public Sub ChangeExecutionType_NextToCrossFade_FadeOutSet()
        CreatePlaylist("PR:10 PB")
        Play("R")
        AdvanceTo(500)

        Edit("B", Sub(a) a.ExecutionType = ExecutionTypes.MainCrossFade)

        Assert.AreEqual("B@9000 Auto fade out@9000", Pending())
    End Sub


    <TestMethod>
    Public Sub ChangeExecutionType_NextFromCrossFade_FadeOutRemoved()
        CreatePlaylist("PR:10 PB")
        Item("B").ExecutionType = ExecutionTypes.MainCrossFade
        Play("R")
        AdvanceTo(500)
        Assert.AreEqual("B@9000 Auto fade out@9000", Pending())

        Edit("B", Sub(a) a.ExecutionType = ExecutionTypes.MainContinuePrev)

        Assert.AreEqual("B@9000", Pending())
    End Sub

#End Region


#Region " Started by hand before its trigger "

    <TestMethod>
    Public Sub PlayNext_OwnTriggerPendingReferenceEnded_TriggerCleared()
        CreatePlaylist("PA:10 PB:2-E5 PC")
        Play("A")
        AdvanceTo(10000)
        mDriver.ReachEnd(Producer("A"))
        AdvanceTo(12000)
        Assert.AreEqual("B@15000", Pending())

        Play("B")

        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub PlayNext_OwnTriggerPendingReferenceEnded_StartsOnce()
        CreatePlaylist("PA:10 PB:2-E5 PC")
        Play("A")
        AdvanceTo(10000)
        mDriver.ReachEnd(Producer("A"))
        AdvanceTo(12000)

        Play("B")
        AdvanceTo(14000)
        mDriver.ReachEnd(Producer("B"))
        AdvanceTo(16000)

        Assert.AreEqual(1, mDriver.Started.Where(Function(n) n = "B").Count())
    End Sub


    <TestMethod>
    Public Sub PlayByHand_BeforeOwnTrigger_NoMessage()
        CreatePlaylist("PA:10 PB:30-E5")
        Play("A")
        AdvanceTo(5000)
        Dim before = mLog.TriggerMessages.Count

        Play("B")
        AdvanceTo(10000)
        mDriver.ReachEnd(Producer("A"))
        AdvanceTo(16000)

        Assert.AreEqual(before, mLog.TriggerMessages.Count)
        Assert.AreEqual(1, mDriver.Started.Where(Function(n) n = "B").Count())
    End Sub


    <TestMethod>
    Public Sub PlayByHand_EditBeforeOwnTrigger_NotArmedAgain()
        CreatePlaylist("PA:10 PB:2-E5 PC")
        Play("A")
        AdvanceTo(10000)
        mDriver.ReachEnd(Producer("A"))
        AdvanceTo(12000)
        Play("B")
        AdvanceTo(14000)
        mDriver.ReachEnd(Producer("B"))
        AdvanceTo(14500)

        Insert(3, "EZ")

        Assert.AreEqual("", Pending())
        AdvanceTo(16000)
        Assert.AreEqual(1, mDriver.Started.Where(Function(n) n = "B").Count())
    End Sub


    <TestMethod>
    Public Sub PlayByHand_ReferenceStartedAgain_TriggerSet()
        CreatePlaylist("PA:10 PB:2-E5 PC")
        Play("A")
        AdvanceTo(10000)
        mDriver.ReachEnd(Producer("A"))
        AdvanceTo(12000)
        Play("B")
        AdvanceTo(14000)
        mDriver.ReachEnd(Producer("B"))
        AdvanceTo(14500)

        Play("A")

        Assert.AreEqual("B@29500", Pending())
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Create the playlist (<see cref="TestPlaylistUtility.CreateCollection"/>) and give it to the library.
    ''' </summary>
    Private Sub CreatePlaylist(def As String)
        mList = TestPlaylistUtility.CreateCollection(def)
        mDriver = New TestPlaybackDriver(mList)
    End Sub


    ''' <summary>
    ''' The carrier "C" plays from 0; now is 1500.
    ''' </summary>
    Private Sub StartCarrier(def As String)
        CreatePlaylist(def)
        Play("C")
        AdvanceTo(1500)
    End Sub


    ''' <summary>
    ''' The carrier "C" plays from 0, the reference "R" from 1000; now is 1500.
    ''' </summary>
    Private Sub StartReference(def As String)
        CreatePlaylist(def)
        Play("C")
        AdvanceTo(1000)
        Play("R")
        AdvanceTo(1500)
    End Sub


    ''' <summary>
    ''' The carrier "C" plays from 0, the reference "R" (10 s) played from 1000 to its end at 11000; now is 12000.
    ''' </summary>
    Private Sub EndReference(def As String)
        StartReference(def)
        AdvanceTo(11000)
        mDriver.ReachEnd(Producer("R"))
        AdvanceTo(12000)
    End Sub


    Private Function Item(name As String) As PlayerAction
        Return mList.Items.Single(Function(a) a.Name = name)
    End Function


    Private Function Producer(name As String) As TestPlayerProducer
        Return CType(Item(name), TestPlayerProducer)
    End Function


    ''' <summary>
    ''' Start the item by hand: a main item as the Next button does, a parallel one as its button does.
    ''' </summary>
    Private Sub Play(name As String)
        Dim act = Item(name)
        Dim interrupt = If(act.ExecutionType = ExecutionTypes.Parallel, ExecutionTypes.Parallel, ExecutionTypes.MainContinuePrev)

        mDriver.Play(act, interrupt)
    End Sub


    Private Sub AdvanceTo(playlistTime As Double)
        mDriver.AdvanceTo(playlistTime)
    End Sub


    Private Sub Seek(name As String, position As Double)
        mDriver.Seek(Producer(name), position)
    End Sub


    ''' <summary>
    ''' Move the item one row up, as the Up button does.
    ''' </summary>
    Private Sub MoveUp(name As String)
        Dim act = Item(name)
        Dim idx = mList.Items.IndexOf(act)

        mList.Items.RemoveAt(idx)
        mList.Items.Insert(idx - 1, act)
        mDriver.EditsDone()
    End Sub


    ''' <summary>
    ''' Move the item one row down, as the Down button does.
    ''' </summary>
    Private Sub MoveDown(name As String)
        Dim act = Item(name)
        Dim idx = mList.Items.IndexOf(act)

        mList.Items.RemoveAt(idx)
        mList.Items.Insert(idx + 1, act)
        mDriver.EditsDone()
    End Sub


    ''' <summary>
    ''' Insert a new item (<see cref="TestPlaylistUtility.CreatePlayerAction"/>, 10 s) at the given row.
    ''' </summary>
    Private Sub Insert(index As Integer, itemDef As String)
        mList.Items.Insert(index, TestPlaylistUtility.CreatePlayerAction(itemDef, TimeSpan.FromSeconds(10)))
        mDriver.EditsDone()
    End Sub


    Private Sub Delete(name As String)
        mList.Items.Remove(Item(name))
        mDriver.EditsDone()
    End Sub


    ''' <summary>
    ''' Change item properties, as the action editor does.
    ''' </summary>
    Private Sub Edit(name As String, change As Action(Of PlayerAction))
        change(Item(name))
        mDriver.EditsDone()
    End Sub


    ''' <summary>
    ''' Set the stop position of a producer [s from its end].
    ''' </summary>
    Private Sub SetStopPosition(name As String, seconds As Double)
        Producer(name).StopPosition = TimeSpan.FromSeconds(seconds)
        mDriver.EditsDone()
    End Sub


    ''' <summary>
    ''' The pending triggers as the operator sees them (<see cref="TestMessageLog.PendingTriggers"/>).
    ''' </summary>
    Private Function Pending() As String
        Return mLog.PendingTriggers
    End Function

#End Region

End Class
