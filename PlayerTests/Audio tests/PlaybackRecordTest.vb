Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' The library answers from its own record of what plays: text and slide actions that end by themselves, the
''' positions the ticks read, the reports the UI thread gets.
''' </summary>
<TestClass>
<TestCategory("Audio library")>
Public Class PlaybackRecordTest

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


#Region " Tests "

    <TestMethod>
    <DataRow(False)>
    <DataRow(True)>
    Public Sub CueEndedByItself_PauseAll_NotPaused(isTickFirst As Boolean)
        CreateListWithCue(ExecutionTypes.MainContinuePrev, DelayTypes.Manual)
        mDriver.IsTickFirst = isTickFirst
        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(1000)
        mDriver.Play(Item("T"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(2000)

        Item("T").Stop(False)
        mDriver.AdvanceTo(3000)
        mDriver.PauseAll()

        Assert.IsFalse(Item("T").IsPaused)
        Assert.IsTrue(Item("A").IsPaused)
    End Sub


    <TestMethod>
    Public Sub CueEndedByItself_Reset_NotStoppedAgain()
        CreateListWithCue(ExecutionTypes.MainContinuePrev, DelayTypes.Manual)
        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(1000)
        mDriver.Play(Item("T"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(2000)
        Item("T").Stop(False)
        mDriver.AdvanceTo(3000)

        mDriver.Stopped.Clear()
        mDriver.Reset()

        CollectionAssert.Contains(mDriver.Stopped, "A")
        CollectionAssert.DoesNotContain(mDriver.Stopped, "T")
    End Sub


    <TestMethod>
    <DataRow(False)>
    <DataRow(True)>
    Public Sub CueEndedByItself_ReferenceRestarted_TriggeredAgain(isTickFirst As Boolean)
        CreateListWithCue(ExecutionTypes.MainContinuePrev, DelayTypes.TimedFromStart)
        mDriver.IsTickFirst = isTickFirst
        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(1000)
        mDriver.AdvanceTo(2000)
        Item("T").Stop(False)
        mDriver.AdvanceTo(3000)

        mDriver.Restart(Item("A"), ExecutionTypes.MainStopPrev)
        mDriver.AdvanceTo(4000)
        mDriver.AdvanceTo(5000)

        Assert.AreEqual(2, mDriver.Started.Where(Function(n) n = "T").Count())
        Assert.IsTrue(Item("T").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub CueEndReportOfEarlierStart_Ignored()
        CreateListWithCue(ExecutionTypes.MainContinuePrev, DelayTypes.Manual)
        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(1000)
        mDriver.Play(Item("T"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(2000)
        Dim first = mDriver.StartNumbers(Item("T"))

        mDriver.Restart(Item("T"), ExecutionTypes.MainContinuePrev)
        mDriver.Library.NotifyCueEnded(Item("T"), first)
        mDriver.PauseAll()

        Assert.AreNotEqual(first, mDriver.StartNumbers(Item("T")))
        Assert.IsTrue(Item("T").IsPaused)
    End Sub


    <TestMethod>
    Public Sub CueEndedBeforePause_ReportAfterIt_NotResumed()
        CreateListWithCue(ExecutionTypes.MainContinuePrev, DelayTypes.Manual)
        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(1000)
        mDriver.Play(Item("T"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(2000)

        Item("T").Stop(False)
        mDriver.PauseAll()
        Dim isPaused = Item("T").IsPaused
        mDriver.ResumeAll()

        Assert.IsFalse(isPaused)
        Assert.IsFalse(Item("T").IsPlaying)
        Assert.IsFalse(Item("T").IsPaused)
        Assert.IsTrue(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    <DataRow(False)>
    <DataRow(True)>
    Public Sub ParallelCueEnded_NotPlayingFromNextTick(isTickFirst As Boolean)
        CreateListWithCue(ExecutionTypes.Parallel, DelayTypes.Manual)
        mDriver.IsTickFirst = isTickFirst
        mDriver.Play(Item("T"), ExecutionTypes.Parallel, ManualStarts.PlayParallel)
        mDriver.AdvanceTo(1000)
        Dim wasPlaying = mDriver.Library.PlaybackStatus.IsPlaying

        Item("T").Stop(False)
        mDriver.AdvanceTo(2000)

        Assert.IsTrue(wasPlaying)
        Assert.IsFalse(mDriver.Library.PlaybackStatus.IsPlaying)
        Assert.AreEqual("Active", mDriver.StatusReports.Last())
    End Sub


    <TestMethod>
    Public Sub MissingSource_PassedOver_ReportedOnApply()
        CreatePlaylist("PA:60")
        Producer("A").IsSourceMissing = True

        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev)

        Assert.AreEqual(StartChecks.SourceMissing, Producer("A").ReportedCheck)
        Assert.IsFalse(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Reset_ItemPlayingUnknownToLibrary_Stopped()
        CreatePlaylist("PA:60 PB:60")
        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(1000)
        Producer("B").PrepareStart()
        Producer("B").Start()

        mDriver.Reset()

        Assert.IsFalse(Item("B").IsPlaying)
        CollectionAssert.Contains(mDriver.Stopped, "B")
    End Sub


    <TestMethod>
    Public Sub Seek_MainEndedBeforeItsReport_ClockKept()
        CreatePlaylist("PA:10 pB:60")
        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(1000)
        mDriver.Play(Item("B"), ExecutionTypes.Parallel, ManualStarts.PlayParallel)
        mDriver.AdvanceTo(5000)

        Producer("A").ReachEnd()
        Producer("B").PlayPosition = TimeSpan.FromSeconds(3)

        Assert.AreEqual(5000.0, mDriver.Library.PlaybackStatus.PlaylistTime, 0.001)
    End Sub


    <TestMethod>
    Public Sub Seek_AfterTickWithoutLeaderPosition_ClockNotBack()
        CreatePlaylist("PA:10 pB:60")
        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(1000)
        mDriver.Play(Item("B"), ExecutionTypes.Parallel, ManualStarts.PlayParallel)
        mDriver.AdvanceTo(5000)

        Producer("A").ReachEnd()
        mDriver.Library.AdvancePlaylistTime(100)
        Dim clock = mDriver.Library.PlaybackStatus.PlaylistTime
        Producer("B").PlayPosition = TimeSpan.FromSeconds(3)

        Assert.AreEqual(5100.0, clock, 0.001)
        Assert.AreEqual(clock, mDriver.Library.PlaybackStatus.PlaylistTime, 0.001)
    End Sub

#End Region


#Region " Utility "

    Private Sub CreateListWithCue(cueExecution As ExecutionTypes, cueDelayType As DelayTypes)
        mList = TestPlaylistUtility.CreateCollection("PA:60")
        mList.Items.Add(New TestPlayerCue With {
            .Name = "T", .ExecutionType = cueExecution, .DelayType = cueDelayType,
            .DelayReference = DelayReferences.LastProducer, .DelayBefore = TimeSpan.FromSeconds(1)
        })
        mDriver = New TestPlaybackDriver(mList)
    End Sub


    Private Sub CreatePlaylist(def As String)
        mList = TestPlaylistUtility.CreateCollection(def)
        mDriver = New TestPlaybackDriver(mList)
    End Sub


    Private Function Item(name As String) As PlayerAction
        Return mList.Items.Single(Function(a) a.Name = name)
    End Function


    Private Function Producer(name As String) As TestPlayerProducer
        Return CType(Item(name), TestPlayerProducer)
    End Function

#End Region

End Class
