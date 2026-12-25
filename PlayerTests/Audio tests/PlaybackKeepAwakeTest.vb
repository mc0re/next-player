Imports System.Threading
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' <see cref="PlaybackKeepAwake"/> on the real <see cref="AudioManager"/> run on the test thread:
''' <see cref="TestOperationQueue"/> as its worker, <see cref="TestTickSource"/> as its timer,
''' <see cref="TestSynchronizationContext"/> as the UI thread, <see cref="TestPowerRequest"/> as Windows.
''' </summary>
<TestClass>
<TestCategory("Audio manager")>
Public Class PlaybackKeepAwakeTest

#Region " Fields "

    Private mContext As TestSynchronizationContext


    Private mPreviousContext As SynchronizationContext


    Private mQueue As TestOperationQueue


    Private mTicks As TestTickSource


    Private mList As PlayerActionCollection


    Private mManager As AudioManager


    Private mRequest As TestPowerRequest


    Private mKeepAwake As PlaybackKeepAwake

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Initialize()
        InterfaceMapper.SetInstance(Of IEffectDurationConfiguration)(New TestEffectDurationConfiguration())
        InterfaceMapper.SetInstance(Of IEffectGenerator)(New EffectGenerator())
        InterfaceMapper.SetInstance(Of ILogger)(New LoggerConfiguration().CreateLogger())
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())

        Dim timeService As New TestTimeService()
        InterfaceMapper.SetInstance(Of ITimeService)(timeService)
        TestTimeService.CurrentTime = timeService.GetTime(2019, 10, 5, 12, 0, 0)

        mPreviousContext = SynchronizationContext.Current
        mContext = New TestSynchronizationContext()
        SynchronizationContext.SetSynchronizationContext(mContext)
        mQueue = New TestOperationQueue()
        mTicks = New TestTickSource(100)
        mRequest = New TestPowerRequest()
    End Sub


    <TestCleanup>
    Public Sub CleanUp()
        mManager?.Dispose()
        SynchronizationContext.SetSynchronizationContext(mPreviousContext)
    End Sub

#End Region


#Region " Decision "

    <TestMethod>
    <DataRow(False, False, False, False)>
    <DataRow(True, False, False, True)>
    <DataRow(True, True, False, False)>
    <DataRow(False, True, False, False)>
    <DataRow(True, False, True, True)>
    <DataRow(True, True, True, True)>
    Public Sub IsAwakeNeeded_States_Expected(
        isActive As Boolean, isManuallyPaused As Boolean, isSounding As Boolean, expected As Boolean)

        Assert.AreEqual(expected, PlaybackKeepAwake.IsAwakeNeeded(isActive, isManuallyPaused, isSounding))
    End Sub

#End Region


#Region " Playback "

    <TestMethod>
    Public Sub Play_File_HeldOnce()
        CreateManager("PA")
        Play("A")
        RunInTurn()

        Assert.IsTrue(mRequest.IsHeld)

        FireTicks(5)

        Assert.IsTrue(mRequest.IsHeld)
        Assert.AreEqual(1, mRequest.HoldCalls)
        Assert.AreEqual(0, mRequest.ReleaseCalls)
    End Sub


    <TestMethod>
    Public Sub Play_File_HeldBeforeFirstTick()
        CreateManager("PA")
        Play("A")
        mContext.RunAll()
        mQueue.RunNext()
        mContext.RunAll()

        Assert.IsFalse(mManager.IsPlaying)
        Assert.IsTrue(mRequest.IsHeld)
    End Sub


    <TestMethod>
    Public Sub Play_PauseResumeReset_ReleasedHeldReleased()
        CreateManager("PA")
        Play("A")
        RunInTurn()

        Assert.IsTrue(mRequest.IsHeld)

        mManager.PauseAll()
        RunInTurn()

        Assert.IsFalse(mRequest.IsHeld)

        mManager.ResumeMain()
        RunInTurn()
        FireTicks(1)

        Assert.IsTrue(mRequest.IsHeld)

        mManager.Reset()
        RunInTurn()

        Assert.IsFalse(mRequest.IsHeld)
        Assert.AreEqual(2, mRequest.HoldCalls)
        Assert.AreEqual(2, mRequest.ReleaseCalls)
    End Sub


    <TestMethod>
    Public Sub Play_DelayAfterEnd_HeldThroughout()
        CreateManager("PA:1 PB:1-E1")
        Play("A")
        RunInTurn()

        Assert.IsTrue(mRequest.IsHeld)

        Producer("A").ReachEnd()
        RunInTurn()

        Assert.IsFalse(mManager.IsPlaying)
        Assert.IsTrue(mRequest.IsHeld)

        For i = 1 To 100
            FireTicks(1)

            If Item("B").IsPlaying Then Exit For
        Next

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.IsTrue(mRequest.IsHeld)
        Assert.AreEqual(1, mRequest.HoldCalls)

        Producer("B").ReachEnd()
        RunInTurn()
        FireTicks(3)

        Assert.IsTrue(mRequest.IsHeld)
        Assert.AreEqual(1, mRequest.HoldCalls)
        Assert.AreEqual(0, mRequest.ReleaseCalls)
    End Sub


    <TestMethod>
    Public Sub Play_TriggeredStart_NeverReleased()
        CreateManager("PA:1 PB:1-E1")
        Play("A")
        RunInTurn()
        Producer("A").ReachEnd()
        RunInTurn()

        For i = 1 To 100
            FireTicks(1)

            Assert.IsTrue(mRequest.IsHeld, $"released at tick {i}")

            If Item("B").IsPlaying Then Exit For
        Next

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(0, mRequest.ReleaseCalls)
    End Sub


    <TestMethod>
    Public Sub Play_Parallel_Held()
        CreateManager("PA pR")
        Play("R")
        RunInTurn()
        FireTicks(1)

        Assert.IsTrue(mRequest.IsHeld)
    End Sub


    <TestMethod>
    Public Sub Play_CueOnly_Held()
        CreateManager("PA")
        mList.Items.Add(New TestPlayerCue With {.Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev})
        RunInTurn()

        mManager.Play(Item("T"), ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        RunInTurn()
        FireTicks(3)

        Assert.IsTrue(mRequest.IsHeld)
        Assert.AreEqual(1, mRequest.HoldCalls)
    End Sub


    <TestMethod>
    Public Sub Play_LastSoundEnded_HeldUntilReset()
        CreateManager("PA PB")
        Play("A")
        RunInTurn()

        Producer("A").ReachEnd()
        RunInTurn()
        FireTicks(3)

        Assert.IsFalse(mManager.IsPlaying)
        Assert.IsTrue(mRequest.IsHeld)

        mManager.Reset()
        RunInTurn()

        Assert.IsFalse(mRequest.IsHeld)
        Assert.AreEqual(1, mRequest.ReleaseCalls)
    End Sub


    <TestMethod>
    Public Sub StartWaiting_Held()
        CreateManager("PA")
        mManager.StartWaiting()
        RunInTurn()

        Assert.IsTrue(mRequest.IsHeld)
    End Sub


    <TestMethod>
    Public Sub Pause_ClockStands_Released()
        CreateManager("PA:100")
        Play("A")
        RunInTurn()
        FireTicks(2)

        mManager.PauseAll()
        RunInTurn()
        FireTicks(3)

        Assert.IsFalse(mRequest.IsHeld)
        Assert.AreEqual(1, mRequest.ReleaseCalls)
    End Sub


    <TestMethod>
    Public Sub Pause_ParallelStartedDuringPause_Held()
        CreateManager("pX:30 PA:100")
        Play("A")
        RunInTurn()
        mManager.PauseAll()
        RunInTurn()
        Assert.IsFalse(mRequest.IsHeld)

        Play("X")
        RunInTurn()
        FireTicks(1)

        Assert.IsTrue(mRequest.IsHeld)
    End Sub


    <TestMethod>
    Public Sub Pause_ParallelEndsDuringPause_Released()
        CreateManager("pX:30 PA:100")
        Play("A")
        RunInTurn()
        mManager.PauseAll()
        RunInTurn()
        Play("X")
        RunInTurn()
        FireTicks(1)

        Producer("X").ReachEnd()
        RunInTurn()

        Assert.IsFalse(mRequest.IsHeld)
    End Sub


    <TestMethod>
    Public Sub Pause_ParallelEndedThenResume_Held()
        CreateManager("pX:30 PA:100")
        Play("A")
        RunInTurn()
        mManager.PauseAll()
        RunInTurn()
        Play("X")
        RunInTurn()
        FireTicks(1)
        Producer("X").ReachEnd()
        RunInTurn()

        mManager.ResumeMain()
        RunInTurn()
        FireTicks(1)

        Assert.IsTrue(mRequest.IsHeld)
        Assert.AreEqual(3, mRequest.HoldCalls)
        Assert.AreEqual(2, mRequest.ReleaseCalls)
    End Sub


    <TestMethod>
    Public Sub Pause_ParallelTimeOfDayDuringPause_Held()
        CreateManager("PA:100 pW:20-w43210")
        Play("A")
        RunInTurn()
        mManager.PauseAll()
        RunInTurn()

        TestTimeService.CurrentTime += 11000
        FireTicks(2)

        Assert.IsTrue(Item("W").IsPlaying)
        Assert.IsTrue(mRequest.IsHeld)
    End Sub


    <TestMethod>
    Public Sub Pause_ParallelCueDuringPause_Released()
        CreateManager("PA")
        mList.Items.Add(New TestPlayerCue With {.Name = "T", .ExecutionType = ExecutionTypes.Parallel})
        RunInTurn()
        Play("A")
        RunInTurn()
        mManager.PauseAll()
        RunInTurn()

        mManager.Play(Item("T"), ExecutionTypes.Parallel, ManualStarts.PlayParallel)
        RunInTurn()
        FireTicks(2)

        Assert.IsTrue(Item("T").IsPlaying)
        Assert.IsFalse(mRequest.IsHeld)
    End Sub

#End Region


#Region " Request "

    <TestMethod>
    Public Sub Hold_Refused_NotHeldAndRetried()
        mRequest.IsRefusing = True
        CreateManager("PA")
        Play("A")
        RunInTurn()
        FireTicks(1)

        Assert.IsFalse(mRequest.IsHeld)
        Assert.IsTrue(mRequest.HoldCalls >= 1)

        mRequest.IsRefusing = False
        mKeepAwake.Update(mManager)

        Assert.IsTrue(mRequest.IsHeld)
    End Sub


    <TestMethod>
    Public Sub Dispose_Held_ReleasedAndUpdatesIgnored()
        CreateManager("PA")
        Play("A")
        RunInTurn()

        Assert.IsTrue(mRequest.IsHeld)

        mKeepAwake.Dispose()

        Assert.IsFalse(mRequest.IsHeld)
        Assert.AreEqual(1, mRequest.ReleaseCalls)

        mKeepAwake.Update(mManager)
        FireTicks(2)

        Assert.IsFalse(mRequest.IsHeld)
        Assert.AreEqual(1, mRequest.HoldCalls)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Create the playlist and the manager, connect the events as the window does and run the first operations.
    ''' </summary>
    Private Sub CreateManager(def As String)
        mList = TestPlaylistUtility.CreateCollection(def)
        mKeepAwake = New PlaybackKeepAwake(mRequest)
        mManager = New AudioManager(mList, mQueue, mTicks)
        AddHandler mManager.PlaybackStarted, AddressOf PlaybackStartedHandler
        AddHandler mManager.PlaybackEnded, AddressOf PlaybackEndedHandler
        AddHandler mManager.StateChanged, AddressOf StateChangedHandler
        mManager.SetPlaylist(mList)
        RunInTurn()
    End Sub


    Private Sub PlaybackStartedHandler(sender As IAudioManager, action As IPlayerAction)
        action.IsActive = True
    End Sub


    Private Sub PlaybackEndedHandler(sender As IAudioManager, action As IPlayerAction)
        action.IsActive = False
    End Sub


    Private Sub StateChangedHandler(sender As IAudioManager, state As PlaylistState)
        mKeepAwake.Update(sender)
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
    ''' Fire the timer <paramref name="count"/> times, running the operations after each tick.
    ''' </summary>
    Private Sub FireTicks(count As Integer)
        For i = 1 To count
            mTicks.Fire()
            RunInTurn()
        Next
    End Sub


    Private Function Item(name As String) As PlayerAction
        Return mList.Items.Single(Function(a) a.Name = name)
    End Function


    Private Function Producer(name As String) As TestPlayerProducer
        Return CType(Item(name), TestPlayerProducer)
    End Function


    ''' <summary>
    ''' Start the item by hand; the operation is only posted.
    ''' </summary>
    Private Sub Play(name As String)
        Dim act = Item(name)
        Dim parallel = act.ExecutionType = ExecutionTypes.Parallel
        Dim interrupt = If(parallel, ExecutionTypes.Parallel, ExecutionTypes.MainContinuePrev)

        mManager.Play(act, interrupt, If(parallel, ManualStarts.PlayParallel, ManualStarts.PlayNext))
    End Sub

#End Region

End Class
