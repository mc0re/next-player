Imports System.Threading
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' The real <see cref="AudioManager"/> with the real library, run on the test thread: <see cref="TestOperationQueue"/>
''' as its worker, <see cref="TestTickSource"/> as its timer, <see cref="TestSynchronizationContext"/> as the UI thread.
''' </summary>
<TestClass>
<TestCategory("Audio manager")>
Public Class AudioManagerQueueTest

#Region " Fields "

    Private mLog As TestMessageLog


    Private mErrors As TestUnexpectedErrorReport


    Private mContext As TestSynchronizationContext


    Private mPreviousContext As SynchronizationContext


    Private mQueue As TestOperationQueue


    Private mTicks As TestTickSource


    Private mList As PlayerActionCollection


    Private mManager As AudioManager


    Private ReadOnly mEvents As New List(Of String)()


    Private mOffContextCount As Integer


    Private mLastState As PlaylistState

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Initialize()
        InterfaceMapper.SetInstance(Of IEffectDurationConfiguration)(New TestEffectDurationConfiguration())
        InterfaceMapper.SetInstance(Of IEffectGenerator)(New EffectGenerator())
        InterfaceMapper.SetInstance(Of ILogger)(New LoggerConfiguration().CreateLogger())
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
        mErrors = New TestUnexpectedErrorReport()
        InterfaceMapper.SetInstance(Of IUnexpectedErrorReport)(mErrors)

        Dim timeService As New TestTimeService()
        InterfaceMapper.SetInstance(Of ITimeService)(timeService)
        TestTimeService.CurrentTime = timeService.GetTime(2019, 10, 5, 12, 0, 0)

        mPreviousContext = SynchronizationContext.Current
        mContext = New TestSynchronizationContext()
        SynchronizationContext.SetSynchronizationContext(mContext)
        mQueue = New TestOperationQueue()
        mTicks = New TestTickSource(100)
    End Sub


    <TestCleanup>
    Public Sub CleanUp()
        mManager?.Dispose()
        SynchronizationContext.SetSynchronizationContext(mPreviousContext)
    End Sub

#End Region


#Region " Operations "

    <TestMethod>
    Public Sub Operations_PlayThenReset_Stopped()
        CreateManager("PA PB")
        Play("A")
        RunInTurn()

        mManager.Play(Item("B"), ExecutionTypes.MainStopPrev, ManualStarts.PlayNext)
        mManager.Reset()
        RunInTurn()

        Assert.IsFalse(Item("A").IsPlaying)
        Assert.IsFalse(Item("B").IsPlaying)
        Assert.IsFalse(mManager.IsActive)
        Assert.IsFalse(mTicks.IsRunning)
    End Sub


    <TestMethod>
    Public Sub Operations_ResetThenPlay_Playing()
        CreateManager("PA PB")
        Play("A")
        RunInTurn()

        mManager.Reset()
        mManager.Play(Item("B"), ExecutionTypes.MainStopPrev, ManualStarts.PlayNext)
        RunInTurn()

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.IsFalse(Item("A").IsPlaying)
        Assert.IsTrue(mManager.IsActive)
    End Sub


    <TestMethod>
    Public Sub Operations_Burst_RunInOrder()
        CreateManager("PA:100 PB:100")
        Play("A")
        RunInTurn()
        mEvents.Clear()

        mTicks.Fire()
        mTicks.Fire()
        mTicks.Fire()
        mManager.Play(Item("B"), ExecutionTypes.MainStopPrev, ManualStarts.PlayNext)
        Producer("A").PlayPosition = TimeSpan.FromSeconds(5)
        mManager.PauseAll()
        mManager.ResumeAll()
        mManager.Reset()
        mManager.Play(Item("A"), ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)

        Assert.AreEqual(7, mQueue.Count)
        RunInTurn()

        CollectionAssert.AreEqual(
            {"Ended A", "Started B", "Ended B", "Started B", "Ended B", "Started A"}, Transport())
        Assert.IsTrue(Item("A").IsPlaying)
        Assert.IsFalse(Item("B").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Operation_Throws_NextRunsAndErrorShown()
        Dim generator As New TestFailingEffectGenerator()
        InterfaceMapper.SetInstance(Of IEffectGenerator)(generator)
        CreateManager("PC:1000 pR:10 pS PX")
        Play("C")
        RunInTurn()
        generator.IsFailing = True
        Item("X").ExecutionType = ExecutionTypes.MainCrossFade

        RunInTurn()

        generator.IsFailing = False
        Assert.AreEqual(1, mLog.AudioErrors.Count)
        Assert.IsTrue(mLog.AudioErrors(0).StartsWith("Playback operation failed: "))

        Play("S")
        RunInTurn()

        Assert.IsTrue(Item("S").IsPlaying)
        CollectionAssert.Contains(Transport(), "Started S")
    End Sub


    <TestMethod>
    Public Sub Operation_ThrowsAfterStatusChange_StatusStoredAndReported()
        CreateManager("PA")
        Dim failing As New TestFailingProducer With {
            .Name = "F",
            .ExecutionType = ExecutionTypes.MainContinuePrev,
            .HasDuration = True,
            .Duration = TimeSpan.FromSeconds(10)}
        mList.Items.Add(failing)
        RunInTurn()
        Assert.IsFalse(mManager.IsActive)

        failing.IsFailing = True
        mEvents.Clear()
        mManager.Play(failing, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()
        failing.IsFailing = False

        Assert.AreEqual(1, mLog.AudioErrors.Count)
        Assert.IsTrue(mManager.IsActive)
        CollectionAssert.Contains(mEvents, "State")
    End Sub

#End Region


#Region " Ticks "

    <TestMethod>
    Public Sub Ticks_FiredWhileOneWaits_OneOperation()
        CreateManager("PA")
        mManager.StartWaiting()
        RunInTurn()
        Dim before = mEvents.Last(Function(e) e.StartsWith("Time "))
        Dim start = CLng(before.Substring(5))
        mEvents.Clear()

        For i = 1 To 5
            mTicks.Fire()
        Next

        Assert.AreEqual(1, mQueue.Count)
        RunInTurn()

        Dim times = mEvents.Where(Function(e) e.StartsWith("Time ")).ToList()
        Assert.AreEqual(1, times.Count)
        Assert.AreEqual($"Time {start + 500}", times(0))
    End Sub


    <TestMethod>
    Public Sub Clock_NoMainFile_FollowsMeasuredTime()
        CreateManager("PA")
        mManager.StartWaiting()
        RunInTurn()

        For i = 1 To 10
            mTicks.Fire(109)
            RunInTurn()
        Next

        Assert.AreEqual("Time 1090", mEvents.Last(Function(e) e.StartsWith("Time ")))
    End Sub


    <TestMethod>
    Public Sub Clock_MainStartNotApplied_Holds()
        CreateManager("PA PB")
        Play("A")

        ' The start runs, the UI thread has not yet applied and reported it
        Assert.IsTrue(mQueue.RunNext())
        mTicks.Fire(600)
        Assert.IsTrue(mQueue.RunNext())
        mContext.RunAll()
        Dim held = mEvents.Where(Function(e) e.StartsWith("Time ")).ToList()

        Assert.AreEqual("Time 0", held.LastOrDefault(), String.Join(", ", mEvents))

        ' Applied and reported: the clock follows the producer
        RunInTurn()
        Producer("A").Progress(TimeSpan.FromMilliseconds(300))
        mTicks.Fire(100)
        RunInTurn()

        Assert.AreEqual("Time 300", mEvents.Last(Function(e) e.StartsWith("Time ")))
    End Sub


    <TestMethod>
    Public Sub Clock_OperationsWithoutTicks_ClockStands()
        CreateManager("PA pX:10")
        mManager.StartWaiting()
        RunInTurn()

        For i = 1 To 3
            mTicks.Fire()
        Next

        RunInTurn()
        Play("X")
        RunInTurn()
        mManager.StopSingle(Item("X"))
        RunInTurn()

        Assert.AreEqual("Time 300", mEvents.Last(Function(e) e.StartsWith("Time ")))
    End Sub

#End Region


#Region " Ends "

    <TestMethod>
    Public Sub End_OfRunRestartedMeanwhile_Ignored()
        CreateManager("PA PB")
        Play("A")
        RunInTurn()
        mManager.Play(Item("A"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Producer("A").ReachEnd()
        RunInTurn()

        Assert.IsTrue(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Cue_EndsByItself_PauseLeavesIt()
        CreateManager("PA:60")
        mList.Items.Add(New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.Manual
        })
        Play("A")
        RunInTurn()
        Play("T")
        RunInTurn()

        Item("T").Stop(False)
        mManager.PauseAll()
        RunInTurn()

        Assert.IsFalse(Item("T").IsPaused)
        Assert.IsTrue(Item("A").IsPaused)
        Assert.AreEqual(1, mEvents.Where(Function(e) e = "Ended T").Count())
        Assert.IsFalse(Item("T").IsActive)
    End Sub


    <TestMethod>
    Public Sub Cue_EndsAfterLibraryPausedIt_NotPausedNorResumed()
        CreateManager("PA:60")
        mList.Items.Add(New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.Manual
        })
        Play("A")
        RunInTurn()
        Play("T")
        RunInTurn()

        mManager.PauseAll()
        mQueue.RunNext()
        Item("T").Stop(False)
        RunInTurn()
        mManager.ResumeAll()
        RunInTurn()

        Assert.IsFalse(Item("T").IsPaused)
        Assert.IsFalse(Item("T").IsPlaying)
        Assert.IsTrue(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Cue_EndedBeforePauseThenMainStart_NotStartedAgain()
        CreateManager("PA:60 PB:60")
        mList.Items.Insert(1, New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.Manual
        })
        Dim starts = 0
        CType(Item("T"), TestPlayerCue).StartHook = Sub() starts += 1
        Play("A")
        RunInTurn()
        Play("T")
        RunInTurn()

        mManager.PauseAll()
        mQueue.RunNext()
        mManager.Play(Item("B"), ExecutionTypes.MainContinuePrev, ManualStarts.PlaySelected)
        Item("T").Stop(False)
        RunInTurn()

        Assert.AreEqual(1, starts)
        Assert.IsFalse(Item("T").IsPlaying)
        Assert.IsTrue(Item("B").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Cue_PausedThenStartedByHand_StartedOnce()
        CreateManager("PA:60")
        mList.Items.Add(New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.Manual
        })
        Dim starts = 0
        CType(Item("T"), TestPlayerCue).StartHook = Sub() starts += 1
        Play("A")
        RunInTurn()
        Play("T")
        RunInTurn()

        mManager.PauseAll()
        RunInTurn()
        mManager.Play(Item("T"), ExecutionTypes.MainContinuePrev, ManualStarts.PlaySelected)
        RunInTurn()

        Assert.AreEqual(2, starts)
        Assert.IsTrue(Item("T").IsPlaying)
        Assert.IsFalse(Item("T").IsPaused)
    End Sub


    <TestMethod>
    Public Sub Cue_EndsInsideItsStart_EndedReportedNotActive()
        CreateManager("PA:60")
        mList.Items.Add(New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.Manual
        })
        CType(Item("T"), TestPlayerCue).StartHook = Sub() Item("T").Stop(False)
        Play("A")
        RunInTurn()
        Play("T")
        RunInTurn()

        CollectionAssert.AreEqual({"Started T", "Ended T"}, Transport().Where(Function(e) e.EndsWith(" T")).ToList())
        Assert.IsFalse(Item("T").IsActive)
        Assert.IsFalse(Item("T").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Cue_EndsLater_EndedReportedOnce()
        CreateManager("PA:60")
        mList.Items.Add(New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.Manual
        })
        Play("A")
        RunInTurn()
        Play("T")
        RunInTurn()

        Item("T").Stop(False)
        RunInTurn()

        Assert.AreEqual(1, mEvents.Where(Function(e) e = "Ended T").Count())
        Assert.IsFalse(Item("T").IsActive)
    End Sub


    <TestMethod>
    Public Sub Cue_EndsInsideItsStart_StartedAgainAtOnce()
        CreateManager("PA:60")
        mList.Items.Add(New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.Parallel, .DelayType = DelayTypes.Manual
        })
        Dim starts = 0
        CType(Item("T"), TestPlayerCue).StartHook =
            Sub()
                starts += 1
                Item("T").Stop(False)
            End Sub
        Play("A")
        RunInTurn()
        Play("T")
        RunInTurn()
        Play("T")
        RunInTurn()

        Assert.AreEqual(2, starts)
        Assert.AreEqual(2, mEvents.Where(Function(e) e = "Ended T").Count())
    End Sub


    <TestMethod>
    Public Sub MissingSource_PassedOver_ReportedOnApply()
        CreateManager("PA:60")
        Producer("A").IsSourceMissing = True
        Play("A")
        RunInTurn()

        Assert.AreEqual(StartChecks.SourceMissing, Producer("A").ReportedCheck)
        Assert.IsFalse(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub CrossFade_Started_GeneratedFadesSetAndDropped()
        CreateManager("PA:60 PB:60")
        Item("B").ExecutionType = ExecutionTypes.MainCrossFade
        Item("B").DelayBefore = TimeSpan.FromSeconds(2)
        Play("A")
        RunInTurn()

        Dim whilePlaying = Producer("A").GeneratedEffects.Count
        mManager.Reset()
        RunInTurn()

        Assert.AreEqual(1, whilePlaying)
        Assert.AreEqual(0, Producer("A").GeneratedEffects.Count)
    End Sub


    <TestMethod>
    Public Sub Reset_ItemPlayingUnknownToManager_Stopped()
        CreateManager("PA:60 PB:60")
        Play("A")
        RunInTurn()
        Producer("B").PrepareStart()
        Producer("B").Start()

        mManager.Reset()
        RunInTurn()

        Assert.IsFalse(Item("B").IsPlaying)
        CollectionAssert.Contains(mEvents, "Ended B")
    End Sub


    <TestMethod>
    Public Sub Cue_EndsInsideItsStart_ResetDoesNotStopIt()
        CreateManager("PA:60")
        mList.Items.Add(New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.Manual
        })
        CType(Item("T"), TestPlayerCue).StartHook = Sub() Item("T").Stop(False)
        Play("A")
        RunInTurn()
        Play("T")
        RunInTurn()
        mEvents.Clear()

        mManager.Reset()
        RunInTurn()

        CollectionAssert.Contains(mEvents, "Ended A")
        CollectionAssert.DoesNotContain(mEvents, "Ended T")
    End Sub


    <TestMethod>
    Public Sub Cue_ResumedThenEndsByItself_ResetDoesNotStopIt()
        CreateManager("PA:60")
        mList.Items.Add(New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.Manual
        })
        Play("A")
        RunInTurn()
        Play("T")
        RunInTurn()

        mManager.PauseAll()
        RunInTurn()
        mManager.ResumeAll()
        RunInTurn()
        Item("T").Stop(False)
        RunInTurn()
        mEvents.Clear()

        mManager.Reset()
        RunInTurn()

        CollectionAssert.DoesNotContain(mEvents, "Ended T")
    End Sub

#End Region


#Region " Failed starts "

    <TestMethod>
    Public Sub Start_SourceMissing_NothingStarted()
        CreateManager("PA PB")
        Producer("A").IsSourceMissing = True
        Play("A")

        RunInTurn()

        Assert.AreEqual(0, Transport().Count)
        Assert.IsFalse(mManager.IsPlaying)
        Assert.IsTrue(mManager.IsActive)
        Assert.AreSame(Of Object)(Item("B"), mLastState.NextAction)
    End Sub


    <TestMethod>
    Public Sub Start_OpenFails_StoppedAndDependantNotStarted()
        CreateManager("PA PB-E")
        Producer("A").IsOpenFailing = True
        Play("A")

        RunInTurn()

        Assert.IsFalse(Item("A").IsPlaying)
        Assert.IsFalse(Item("B").IsPlaying)
        Assert.IsFalse(mManager.IsPlaying)
        CollectionAssert.AreEqual({"Started A", "Ended A"}, Transport())
    End Sub


    <TestMethod>
    Public Sub Start_OpenFails_NotCountedAsUnexpected()
        CreateManager("PA PB-E")
        Producer("A").IsOpenFailing = True
        Play("A")

        RunInTurn()

        Assert.AreEqual(0, mErrors.Reports.Count)
    End Sub


    <TestMethod>
    Public Sub Start_SourceMissing_NotCountedAsUnexpected()
        CreateManager("PA PB")
        Producer("A").IsSourceMissing = True
        Play("A")

        RunInTurn()

        Assert.AreEqual(0, mErrors.Reports.Count)
    End Sub

#End Region


#Region " Failure reports "

    <TestMethod>
    Public Sub Tick_ThrowsEveryTime_ReportedOnceNextCommandWorks()
        CreateManager("PA PB")
        Dim failing = AddFailingProducer()
        mManager.Play(failing, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()
        failing.IsFailing = True

        For i = 1 To 5
            mTicks.Fire()
            RunInTurn()
        Next

        Assert.AreEqual(1, mLog.AudioErrors.Count)

        Play("B")
        RunInTurn()

        Assert.IsTrue(Item("B").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Tick_FailsAgainAfterGoodTick_ReportedAgain()
        CreateManager("PA PB")
        Dim failing = AddFailingProducer()
        mManager.Play(failing, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()
        failing.IsFailing = True
        mTicks.Fire()
        RunInTurn()
        failing.IsFailing = False
        mTicks.Fire()
        RunInTurn()
        failing.IsFailing = True

        mTicks.Fire()
        RunInTurn()

        Assert.AreEqual(2, mLog.AudioErrors.Count)
    End Sub


    <TestMethod>
    Public Sub Batch_StopThrows_ReportedRestartStillStarts()
        CreateManager("PA PB")
        Dim failing = AddFailingProducer()
        mManager.Play(failing, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()
        failing.IsStopFailing = True
        mEvents.Clear()

        mManager.Restart(failing, ExecutionTypes.MainStopPrev, ManualStarts.PlayAgain)
        RunInTurn()
        failing.IsStopFailing = False

        Assert.AreEqual(1, mLog.AudioErrors.Count)
        CollectionAssert.Contains(Transport(), "Started F")
    End Sub


    <TestMethod>
    Public Sub Batch_PrepareThrows_PassedOverClockRuns()
        CreateManager("PA PB")
        Dim failing = AddFailingProducer()
        failing.IsPrepareFailing = True

        mManager.Play(failing, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()
        failing.IsPrepareFailing = False
        mEvents.Clear()
        mTicks.Fire()
        RunInTurn()

        Assert.IsFalse(failing.IsPlaying)
        Assert.AreEqual(1, mLog.AudioErrors.Count)
        CollectionAssert.DoesNotContain(mEvents, "Time 0")
        Assert.IsTrue(mEvents.Any(Function(e) e.StartsWith("Time ")))
    End Sub


    <TestMethod>
    Public Sub Batch_StopThrows_EndStillRaised()
        CreateManager("PA PB")
        Dim failing = AddFailingProducer()
        mManager.Play(failing, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()
        failing.IsStopFailing = True
        mEvents.Clear()

        mManager.StopSingle(failing)
        RunInTurn()
        failing.IsStopFailing = False

        CollectionAssert.Contains(Transport(), "Ended F")
    End Sub


    <TestMethod>
    Public Sub Command_ThrowsTwice_ReportedTwice()
        CreateManager("PA PB")
        Dim failing = AddFailingProducer()
        failing.IsFailing = True

        mManager.Play(failing, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()
        mManager.Play(failing, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()

        Assert.AreEqual(2, mLog.AudioErrors.Count)
    End Sub


    <TestMethod>
    Public Sub Command_Throws_ReportedNextCommandWorks()
        CreateManager("PA PB")
        Dim failing = AddFailingProducer()
        failing.IsFailing = True

        mManager.Play(failing, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()

        Assert.AreEqual(1, mLog.AudioErrors.Count)
        Assert.IsTrue(mLog.AudioErrors(0).StartsWith("Playback operation failed: "))

        Play("B")
        RunInTurn()

        Assert.IsTrue(Item("B").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Command_Throws_CountedAsUnexpected()
        CreateManager("PA PB")
        Dim failing = AddFailingProducer()
        failing.IsFailing = True

        mManager.Play(failing, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()

        Assert.AreEqual(1, mErrors.Reports.Count)
        Assert.AreEqual(NameOf(AudioManager), mErrors.Reports.Single().Source)
    End Sub


    <TestMethod>
    Public Sub Tick_ThrowsEveryTime_EveryFailureCounted()
        CreateManager("PA PB")
        Dim failing = AddFailingProducer()
        mManager.Play(failing, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()
        failing.IsFailing = True

        For i = 1 To 5
            mTicks.Fire()
            RunInTurn()
        Next

        Assert.AreEqual(5, mErrors.Reports.Count)
        Assert.AreEqual(1, mLog.AudioErrors.Count)
    End Sub


    <TestMethod>
    Public Sub Batch_StopThrows_CountedAsUnexpected()
        CreateManager("PA PB")
        Dim failing = AddFailingProducer()
        mManager.Play(failing, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()
        failing.IsStopFailing = True
        mEvents.Clear()

        mManager.Restart(failing, ExecutionTypes.MainStopPrev, ManualStarts.PlayAgain)
        RunInTurn()
        failing.IsStopFailing = False

        Assert.AreEqual(1, mErrors.Reports.Count)
    End Sub


    <TestMethod>
    Public Sub Command_ThrowsNoReportRegistered_ShownOnly()
        InterfaceMapper.SetInstance(Of IUnexpectedErrorReport)(Nothing)
        CreateManager("PA PB")
        Dim failing = AddFailingProducer()
        failing.IsFailing = True

        mManager.Play(failing, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()

        Assert.AreEqual(1, mLog.AudioErrors.Count)
        Assert.AreEqual(0, mErrors.Reports.Count)
    End Sub

#End Region


#Region " Next action "

    <TestMethod>
    Public Sub SetNextAction_Backward_ReportedAndKeptAcrossEnd()
        CreateManager("PA:60 PB:10 PC")
        Play("A")
        RunInTurn()
        Play("B")
        RunInTurn()

        mManager.SetNextAction(Item("A"))
        RunInTurn()

        Assert.AreSame(Of Object)(Item("A"), mLastState.NextAction)

        Producer("B").ReachEnd()
        RunInTurn()

        Assert.AreSame(Of Object)(Item("A"), mLastState.NextAction)
    End Sub

#End Region


#Region " Parallel offer "

    <TestMethod>
    Public Sub State_ManualParallels_GlobalsThenCurrentTrack()
        CreateManager("pG PA pX PB pZ")
        Play("A")
        RunInTurn()

        Assert.AreEqual("G X", ManualParallelNames())

        Play("B")
        RunInTurn()

        Assert.AreEqual("G Z", ManualParallelNames())
    End Sub


    <TestMethod>
    Public Sub State_DisabledParallel_NotOfferedNumbersArePositions()
        CreateManager("pG PA pX pY pW")
        Item("X").IsEnabled = False
        RunInTurn()

        Play("A")
        RunInTurn()

        Assert.AreEqual("G Y W", ManualParallelNames())
        CollectionAssert.AreEqual({1, 2, 3}, mLastState.ManualParallels.Select(Function(a) a.ParallelIndex).ToList())
    End Sub


    <TestMethod>
    Public Sub State_ParallelsBelowEffectRow_OfferedNumbersArePositions()
        CreateManager("pG PA EF pX pY PB")

        Play("A")
        RunInTurn()

        Assert.AreEqual("G X Y", ManualParallelNames())
        CollectionAssert.AreEqual({1, 2, 3}, mLastState.ManualParallels.Select(Function(a) a.ParallelIndex).ToList())
    End Sub


    <TestMethod>
    Public Sub State_DisabledTrack_ItsParallelsNotOffered()
        CreateManager("pG PA PL pX PB pZ")
        Item("L").IsEnabled = False
        RunInTurn()

        Play("A")
        RunInTurn()

        Assert.AreEqual("G", ManualParallelNames())

        Play("B")
        RunInTurn()

        Assert.AreEqual("G Z", ManualParallelNames())
    End Sub


    <TestMethod>
    Public Sub State_OfferingTrackDeleted_NextTrackOffersItsParallels()
        CreateManager("pG PL EA pX PB pZ")
        Play("L")
        RunInTurn()

        Assert.AreEqual("G X", ManualParallelNames())

        mList.Delete({Item("L")})
        RunInTurn()

        Assert.AreEqual("G Z", ManualParallelNames())
    End Sub

#End Region


#Region " Deleted items "

    <TestMethod>
    Public Sub PlayNext_DeletedBeforeSnapshot_FollowerStarts()
        CreateManager("PA PB PC")
        Play("A")
        RunInTurn()
        Dim deleted = Item("B")

        mList.Items.Remove(deleted)
        mManager.Play(deleted, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()

        Assert.IsFalse(deleted.IsPlaying)
        Assert.IsTrue(Item("C").IsPlaying)
        Assert.IsTrue(Item("A").IsPlaying)
        CollectionAssert.DoesNotContain(Transport(), "Started B")
    End Sub

#End Region


#Region " Late ticks "

    <TestMethod>
    Public Sub Tick_AfterReset_StartsNothing()
        CreateManager("PA PB-S2")
        Play("A")
        RunInTurn()
        mManager.Reset()
        RunInTurn()
        Assert.IsFalse(mTicks.IsRunning)

        mEvents.Clear()
        mTicks.Fire()
        RunInTurn()

        Assert.IsFalse(mTicks.IsRunning)
        Assert.IsFalse(mManager.IsActive)
        Assert.AreEqual(0, Transport().Count)
        Assert.AreEqual(0, mLog.AudioErrors.Count)
    End Sub


    <TestMethod>
    Public Sub Tick_AfterDispose_Ignored()
        CreateManager("PA")
        Play("A")
        RunInTurn()

        mManager.Dispose()
        mTicks.Fire()

        Assert.AreEqual(0, mQueue.Count)
        Assert.AreEqual(0, mContext.Count)
    End Sub

#End Region


#Region " Seek "

    <TestMethod>
    Public Sub Seek_OverTrigger_DependantPreparedAtOvershoot()
        CreateManager("PA:100 PB:20-S2")
        Play("A")
        RunInTurn()

        Producer("A").PlayPosition = TimeSpan.FromSeconds(10)
        RunInTurn()
        mTicks.Fire()
        RunInTurn()

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(8), Producer("B").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub Seek_PausedOverTrigger_DependantStartsAtResume()
        CreateManager("PA:100 PB:20-S2")
        Play("A")
        RunInTurn()
        mManager.PauseAll()
        RunInTurn()

        Producer("A").PlayPosition = TimeSpan.FromSeconds(10)
        RunInTurn()
        mTicks.Fire()
        RunInTurn()

        Assert.IsFalse(Item("B").IsPlaying)
        Assert.IsTrue(Item("A").IsPaused)

        mManager.ResumeAll()
        RunInTurn()

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(8), Producer("B").PlayPosition)
        Assert.AreEqual(TimeSpan.FromSeconds(10), Producer("A").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub Pause_TimeOfDayMainStart_PauseEndedAndPlaying()
        CreateManager("PA:60 PW:20-w43210")
        Play("A")
        RunInTurn()
        mManager.PauseAll()
        RunInTurn()

        TestTimeService.CurrentTime += 11000
        mTicks.Fire()
        RunInTurn()

        Assert.IsTrue(Item("W").IsPlaying)
        Assert.IsFalse(Item("A").IsPaused)
        Assert.IsFalse(mManager.IsManuallyPaused)
        Assert.IsTrue(mManager.IsPlaying)
        Assert.IsTrue(mManager.IsActive)
    End Sub

#End Region


#Region " Events and status "

    <TestMethod>
    Public Sub Events_AfterOperations_OnCreatorsContext()
        CreateManager("PA")
        Play("A")
        mTicks.Fire()
        mManager.PauseAll()

        mQueue.RunAll()

        Assert.AreEqual(0, mEvents.Count)

        RunInTurn()

        Assert.AreEqual(0, mOffContextCount)
        CollectionAssert.Contains(mEvents, "Started A")
        CollectionAssert.Contains(mEvents, "Ended A")
        Assert.IsTrue(mEvents.Any(Function(e) e = "State"))
        Assert.IsTrue(mEvents.Any(Function(e) e.StartsWith("Time ")))
    End Sub


    <TestMethod>
    Public Sub Status_OperationsQueued_LastStoredStatus()
        CreateManager("PA")
        Play("A")
        RunInTurn()
        Assert.IsTrue(mManager.IsPlaying)

        mManager.PauseAll()

        Assert.IsTrue(mManager.IsPlaying)
        Assert.IsFalse(mManager.IsManuallyPaused)

        RunInTurn()

        Assert.IsTrue(mManager.IsManuallyPaused)
        Assert.IsTrue(mManager.IsActive)
    End Sub


    <TestMethod>
    Public Sub State_ActiveParallelsHoldNothing_NoErrorAndSkipped()
        CreateManager("PC:1000 pR:10 PX")
        Play("C")
        RunInTurn()

        Item("C").Parallels.Add(Nothing)
        Item("R").DelayBefore = TimeSpan.FromSeconds(1)
        RunInTurn()

        Assert.AreEqual(0, mLog.AudioErrors.Count, String.Join("; ", mLog.AudioErrors))
        CollectionAssert.DoesNotContain(mLastState.ManualParallels.ToList(), Nothing)
        CollectionAssert.Contains(mLastState.ManualParallels.ToList(), Item("R"))
    End Sub

#End Region


#Region " Playlist edits "

    <TestMethod>
    Public Sub SetPlaylist_EditRightAfter_LibraryHasEdit()
        CreateManager("PA")
        Dim fresh As New PlayerActionCollection()
        mManager.SetPlaylist(fresh)
        Dim x = TestPlaylistUtility.CreatePlayerAction("PX", TimeSpan.FromSeconds(10))
        fresh.Items.Add(x)

        RunInTurn()

        Assert.AreSame(Of Object)(x, mLastState.NextAction)
    End Sub


    <TestMethod>
    Public Sub Edit_MovePlaying_KeepsPlaying()
        CreateManager("PA PB PC")
        Play("A")
        RunInTurn()
        mEvents.Clear()

        Dim a = Item("A")

        mList.Items.RemoveAt(0)
        mList.Items.Insert(1, a)

        Assert.AreEqual(1, mContext.Count)
        RunInTurn()

        Assert.IsTrue(Item("A").IsPlaying)
        Assert.AreEqual(0, Transport().Count)
    End Sub


    <TestMethod>
    Public Sub Edit_DeletePlaying_StoppedOnce()
        CreateManager("PA PB PC")
        Play("A")
        RunInTurn()
        mEvents.Clear()
        Dim a = Item("A")

        mList.Items.Remove(a)
        RunInTurn()

        Assert.IsFalse(a.IsPlaying)
        CollectionAssert.AreEqual({"Ended A"}, Transport())
        Assert.AreEqual(0, mOffContextCount)
    End Sub


    <TestMethod>
    Public Sub Play_NewItemNewerSnapshotTakenFirst_Started()
        CreateManager("PA")
        Dim x = TestPlaylistUtility.CreatePlayerAction("PX", TimeSpan.FromSeconds(10))
        mList.Items.Add(x)

        mManager.Play(x, ExecutionTypes.MainContinuePrev, ManualStarts.PlaySelected)
        x.Duration = TimeSpan.FromSeconds(20)
        mContext.RunAll()
        RunInTurn()

        Assert.IsTrue(x.IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Edit_DuringTick_SeenAfterIt()
        CreateManager("PA:60 PB-S5")
        Play("A")
        RunInTurn()
        Assert.AreEqual("B@5000", mLog.PendingTriggers)
        mTicks.Fire()
        Item("B").DelayBefore = TimeSpan.FromSeconds(8)

        mQueue.RunNext()
        Assert.AreEqual("B@5000", mLog.PendingTriggers)
        RunInTurn()

        Assert.AreEqual("B@8000", mLog.PendingTriggers)
    End Sub

#End Region


#Region " Dispose "

    <TestMethod>
    Public Sub Dispose_OperationsQueued_QueuedRunLaterIgnored()
        CreateManager("PA PB")
        Play("A")

        mManager.Dispose()

        Assert.IsTrue(mTicks.IsDisposed)
        Assert.IsTrue(mQueue.IsDisposed)
        Assert.AreEqual(1, mQueue.Count)

        Play("B")

        Assert.AreEqual(1, mQueue.Count)
        RunInTurn()

        CollectionAssert.Contains(Transport(), "Started A")
        CollectionAssert.DoesNotContain(Transport(), "Started B")
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Create the playlist and the manager, connect the events as the window does and run the first operations.
    ''' </summary>
    Private Sub CreateManager(def As String)
        mList = TestPlaylistUtility.CreateCollection(def)
        mManager = New AudioManager(mList, mQueue, mTicks)
        AddHandler mManager.PlaybackStarted, AddressOf PlaybackStartedHandler
        AddHandler mManager.PlaybackEnded, AddressOf PlaybackEndedHandler
        AddHandler mManager.StateChanged, AddressOf StateChangedHandler
        AddHandler mManager.PlaybackTimeChanged, AddressOf PlaybackTimeChangedHandler
        mManager.SetPlaylist(mList)
        RunInTurn()
        mEvents.Clear()
    End Sub


    Private Sub PlaybackStartedHandler(sender As IAudioManager, action As IPlayerAction)
        action.IsActive = True
        Record($"Started {action.Name}")
    End Sub


    Private Sub PlaybackEndedHandler(sender As IAudioManager, action As IPlayerAction)
        action.IsActive = False
        Record($"Ended {action.Name}")
    End Sub


    Private Sub StateChangedHandler(sender As IAudioManager, state As PlaylistState)
        mLastState = state
        Record("State")
    End Sub


    Private Sub PlaybackTimeChangedHandler(sender As IAudioManager, time As TimeSpan)
        Record($"Time {CLng(time.TotalMilliseconds)}")
    End Sub


    ''' <summary>
    ''' Note an event; count it when it is not raised on the test's UI context while it runs callbacks.
    ''' </summary>
    Private Sub Record(text As String)
        If SynchronizationContext.Current IsNot mContext OrElse Not mContext.IsRunning Then
            mOffContextCount += 1
        End If

        mEvents.Add(text)
    End Sub


    ''' <summary>
    ''' Run the operations one at a time, each followed by what it posted to the UI thread.
    ''' </summary>
    Private Sub RunInTurn()
        mContext.RunAll()

        While mQueue.RunNext()
            mContext.RunAll()
        End While
    End Sub


    ''' <summary>
    ''' The starts and ends of actions in the order they were raised.
    ''' </summary>
    Private Function Transport() As List(Of String)
        Return mEvents.Where(Function(e) e.StartsWith("Started ") OrElse e.StartsWith("Ended ")).ToList()
    End Function


    Private Function Item(name As String) As PlayerAction
        Return mList.Items.Single(Function(a) a.Name = name)
    End Function


    Private Function Producer(name As String) As TestPlayerProducer
        Return CType(Item(name), TestPlayerProducer)
    End Function


    ''' <summary>
    ''' A main producer F whose start check and position update throw on demand, added to the list and given to the
    ''' library.
    ''' </summary>
    Private Function AddFailingProducer() As TestFailingProducer
        Dim failing As New TestFailingProducer With {
            .Name = "F", .ExecutionType = ExecutionTypes.MainContinuePrev,
            .HasDuration = True, .Duration = TimeSpan.FromSeconds(60)
        }
        mList.Items.Add(failing)
        RunInTurn()

        Return failing
    End Function


    ''' <summary>
    ''' The names of the parallels on offer in the last state, in their order.
    ''' </summary>
    Private Function ManualParallelNames() As String
        Return String.Join(" ", mLastState.ManualParallels.Select(Function(a) a.Name))
    End Function


    ''' <summary>
    ''' Start the item by hand, as <see cref="PlaylistEditTriggerTest"/> does; the operation is only posted.
    ''' </summary>
    Private Sub Play(name As String)
        Dim act = Item(name)
        Dim parallel = act.ExecutionType = ExecutionTypes.Parallel
        Dim interrupt = If(parallel, ExecutionTypes.Parallel, ExecutionTypes.MainContinuePrev)

        mManager.Play(act, interrupt, If(parallel, ManualStarts.PlayParallel, ManualStarts.PlayNext))
    End Sub

#End Region

End Class
