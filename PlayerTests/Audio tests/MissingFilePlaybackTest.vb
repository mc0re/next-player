Imports System.IO
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog
Imports Serilog.Sinks.InMemory


''' <summary>
''' A file that cannot be started: passed over with its dependants while the show goes on; the real library through
''' <see cref="TestPlaybackDriver"/>.
''' </summary>
<TestClass>
<TestCategory("Missing files")>
Public Class MissingFilePlaybackTest

#Region " Fields "

    Private mLog As TestMessageLog


    Private mList As PlayerActionCollection


    Private mDriver As TestPlaybackDriver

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


#Region " Missing source "

    <TestMethod>
    Public Sub MissingMain_AfterEndDependant_NotStarted()
        CreatePlaylist("PA:10 PB:10-E PC:5-E")
        Producer("B").IsSourceMissing = True
        Play("A")
        AdvanceTo(10000)
        mDriver.ReachEnd(Producer("A"))

        AdvanceTo(30000)

        CollectionAssert.AreEqual({"A"}, mDriver.Started)
        Assert.IsFalse(Item("B").IsPlaying)
        Assert.IsFalse(Item("C").IsPlaying)
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub MissingMain_AfterStartDependants_NotStarted()
        CreatePlaylist("PA:10 PB:10-E pX:5-S pY:5-S2")
        Producer("B").IsSourceMissing = True
        Play("A")
        AdvanceTo(10000)
        mDriver.ReachEnd(Producer("A"))

        AdvanceTo(15000)

        CollectionAssert.AreEqual({"A"}, mDriver.Started)
        Assert.IsFalse(Item("X").IsPlaying)
        Assert.IsFalse(Item("Y").IsPlaying)
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub MissingMain_PlaylistClockItemLater_Starts()
        CreatePlaylist("PA:10 PB:10-E pK:5-p25")
        Producer("B").IsSourceMissing = True
        Play("A")
        AdvanceTo(10000)
        mDriver.ReachEnd(Producer("A"))
        AdvanceTo(20000)

        AdvanceTo(26000)

        Assert.IsTrue(Item("K").IsPlaying)
        Assert.AreEqual(26000.0, Status.PlaylistTime, 0.001)
    End Sub


    <TestMethod>
    Public Sub MissingMain_Triggered_NextIsFollowing()
        CreatePlaylist("PA:10 PB:10-E PC:5-E")
        Producer("B").IsSourceMissing = True
        Play("A")
        AdvanceTo(10000)

        mDriver.ReachEnd(Producer("A"))

        Assert.AreSame(Of Object)(Item("C"), Status.NextAction)
    End Sub


    <TestMethod>
    Public Sub MissingMain_Started_NotPlaying()
        CreatePlaylist("PA:10 PB")
        Producer("A").IsSourceMissing = True

        Play("A")

        Assert.IsFalse(Status.IsPlaying)
        Assert.IsFalse(Item("A").IsPlaying)
        Assert.IsNull(Status.ActiveMainProducer)
        Assert.IsTrue(Status.IsActive)

        AdvanceTo(5000)

        Assert.AreEqual(5000.0, Status.PlaylistTime, 0.001)
        Assert.IsFalse(Status.IsPlaying)
    End Sub


    <TestMethod>
    Public Sub MissingMain_Started_LoggedAsPassedOverOnly()
        Dim sink As New InMemorySink()
        InterfaceMapper.SetInstance(Of ILogger)(New LoggerConfiguration().WriteTo.Sink(sink).CreateLogger())
        CreatePlaylist("PA:10 PB")
        Producer("A").IsSourceMissing = True

        Play("A")

        Dim lines = sink.LogEvents.Select(Function(e) e.RenderMessage()).ToList()
        CollectionAssert.DoesNotContain(lines, "Started main action 'A'.")
        CollectionAssert.Contains(lines, "Action 'A' cannot start: passed over with its dependants.")
    End Sub


    <TestMethod>
    Public Sub MissingParallel_Started_LoggedAsPassedOverOnly()
        Dim sink As New InMemorySink()
        InterfaceMapper.SetInstance(Of ILogger)(New LoggerConfiguration().WriteTo.Sink(sink).CreateLogger())
        CreatePlaylist("PA:10 pX:5")
        Producer("X").IsSourceMissing = True
        Play("A")

        mDriver.Play(Item("X"), ExecutionTypes.Parallel, ManualStarts.PlayParallel)

        Dim lines = sink.LogEvents.Select(Function(e) e.RenderMessage()).ToList()
        CollectionAssert.Contains(lines, "Started main action 'A'.")
        CollectionAssert.DoesNotContain(lines, "Started parallel action 'X'.")
    End Sub


    <TestMethod>
    Public Sub MissingMain_StopPrev_PreviousStopped()
        CreatePlaylist("PA:60 PB:10 PC:10")
        Producer("B").IsSourceMissing = True
        Play("A")
        AdvanceTo(5000)

        mDriver.Play(Item("B"), ExecutionTypes.MainStopPrev)

        CollectionAssert.AreEqual({"A"}, mDriver.Stopped)
        CollectionAssert.AreEqual({"A"}, mDriver.Started)
        Assert.IsFalse(Status.IsPlaying)
        Assert.AreSame(Of Object)(Item("C"), Status.NextAction)
    End Sub


    <TestMethod>
    Public Sub MissingMain_ContinuePrev_PreviousPlaysOn()
        CreatePlaylist("PA:60 PB:10 PC:10")
        Producer("B").IsSourceMissing = True
        Play("A")
        AdvanceTo(5000)

        Play("B")

        Assert.IsTrue(Item("A").IsPlaying)
        Assert.AreSame(Of Object)(Item("A"), Status.ActiveMainProducer)
        Assert.AreSame(Of Object)(Item("C"), Status.NextAction)

        AdvanceTo(8000)

        Assert.AreEqual(8000.0, Status.PlaylistTime, 0.001)
    End Sub


    <TestMethod>
    Public Sub MissingParallel_Started_DependantNotStarted()
        CreatePlaylist("PA:10 pX:5-S2 pY:5-e")
        Producer("X").IsSourceMissing = True
        Play("A")
        AdvanceTo(3000)

        AdvanceTo(9000)

        CollectionAssert.AreEqual({"A"}, mDriver.Started)
        Assert.IsFalse(Item("X").IsPlaying)
        Assert.IsTrue(Status.IsPlaying)
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub MissingMainFile_Started_OneMessage()
        Dim file As New PlayerActionFile() With {
            .Name = "Rain", .ExecutionType = ExecutionTypes.MainContinuePrev,
            .HasDuration = True, .Duration = TimeSpan.FromSeconds(60),
            .AbsFileToPlay = Path.Combine(Path.GetTempPath(), "no-such-folder", "rain.wav")
        }
        mList = New PlayerActionCollection()
        mList.Items.Add(file)
        mDriver = New TestPlaybackDriver(mList)

        mDriver.Play(file, ExecutionTypes.MainStopPrev)

        CollectionAssert.AreEqual({"File not found: rain.wav"}, mLog.FileErrors)
        Assert.IsFalse(file.IsPlaying)
        Assert.IsTrue(file.IsLoadingFailed)
        Assert.IsFalse(Status.IsPlaying)
    End Sub

#End Region


#Region " Effect rows of a track that cannot start "

    <TestMethod>
    Public Sub MissingMain_OwnEffectRowsWithIt_NextPassesThem()
        CreateEffectRowsPlaylist("PF:60 PL:20 EA-S EB-S PU:30", "A", "B")
        Producer("L").IsSourceMissing = True
        Play("F")
        AdvanceTo(2000)

        mDriver.Play(Item("L"), ExecutionTypes.MainStopPrev)

        Assert.AreSame(Of Object)(Item("U"), Status.NextAction)
        CollectionAssert.AreEqual({"F"}, mDriver.Started)
    End Sub


    <TestMethod>
    Public Sub MissingMain_OwnManualEffectRows_NextPassesThem()
        CreateEffectRowsPlaylist("PF:60 PL:20 EA EB PU:30", "A", "B")
        Producer("L").IsSourceMissing = True
        Play("F")

        Play("L")

        Assert.AreSame(Of Object)(Item("U"), Status.NextAction)
    End Sub


    <TestMethod>
    Public Sub MissingMain_EffectRowOnPlayingTrackToo_NextIsThatRow()
        mList = TestPlaylistUtility.CreateCollection("PF:60 PL:20 EA PU:30")
        Effect("A").HasDuration = False
        Effect("A").EffectTargetMain = EffectTargets.All
        mList.ArrangeStructure()
        mDriver = New TestPlaybackDriver(mList)
        Producer("L").IsSourceMissing = True
        Play("F")

        Play("L")

        Assert.AreSame(Of Object)(Item("A"), Status.NextAction)
    End Sub


    <TestMethod>
    Public Sub MissingMain_EditAfterPassOver_NextStillPastEffectRows()
        CreateEffectRowsPlaylist("PF:60 PL:20 EA EB PU:30", "A", "B")
        Producer("L").IsSourceMissing = True
        Play("F")
        Play("L")

        AddParallelAtEnd()

        Assert.AreSame(Of Object)(Item("U"), Status.NextAction)
    End Sub


    <TestMethod>
    Public Sub MissingMain_FoundAndRestartedThenEdit_EffectRowsNextAgain()
        CreateEffectRowsPlaylist("PF:60 PL:20 EA EB PU:30", "A", "B")
        Producer("L").IsSourceMissing = True
        Play("F")
        Play("L")
        Producer("L").IsSourceMissing = False
        mDriver.Play(Item("L"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        AddParallelAtEnd()

        Assert.IsTrue(Item("L").IsPlaying)
        Assert.AreSame(Of Object)(Item("A"), Status.NextAction)
    End Sub


    <TestMethod>
    Public Sub FailedOpen_OwnManualEffectRows_NextPassesThem()
        CreateEffectRowsPlaylist("PF:60 PL:20 EA EB PU:30", "A", "B")
        Producer("L").IsOpenFailing = True
        Play("F")

        Play("L")

        Assert.IsFalse(Item("L").IsPlaying)
        Assert.AreSame(Of Object)(Item("U"), Status.NextAction)
    End Sub


    <TestMethod>
    Public Sub DisabledTrack_EffectRowsBelow_OutOfPlayAndPassedByNext()
        CreateEffectRowsPlaylist("PF:60 PL:20 EA EB PU:30", "A", "B")
        Item("L").IsEnabled = False
        mDriver.EditsDone()

        Play("F")

        Assert.AreSame(Of Object)(Item("U"), Status.NextAction)
        Assert.IsTrue(Item("A").IsDisabledByReference)
        Assert.IsTrue(Item("B").IsDisabledByReference)
        Assert.IsTrue(Item("A").IsEnabled)
        Assert.IsTrue(Item("B").IsEnabled)
        Assert.AreEqual(0, Effect("A").TargetList.Count)
        Assert.AreEqual(0, Producer("F").Effects.Count)
    End Sub


    <TestMethod>
    Public Sub DeletedTrack_ReferringRowsDisabled_NextStartsTheTrackAfter()
        CreateEffectRowsPlaylist("PF:60 PL:20 EA EB pX PU:30", "A", "B")
        Play("F")
        Dim deleted = Item("L")

        Dim disabled = mList.Delete({deleted})
        mDriver.EditsDone()

        CollectionAssert.AreEqual({"A", "B", "X"}, disabled.Select(Function(a) a.Name).ToList())
        Assert.IsFalse(Item("A").IsEnabled)
        Assert.IsFalse(Item("B").IsEnabled)
        Assert.IsFalse(Item("X").IsEnabled)
        Assert.IsTrue(Item("U").IsEnabled)
        CollectionAssert.AreEqual({"Disabled 3 rows that referred to 'L'."}, mLog.Informations)
        Assert.AreSame(Of Object)(Item("U"), Status.NextAction)

        mDriver.Play(deleted, ExecutionTypes.MainContinuePrev)

        CollectionAssert.AreEqual({"F", "U"}, mDriver.Started)
    End Sub

#End Region


#Region " Failed open "

    <TestMethod>
    Public Sub FailedOpen_AfterEndDependant_NotStarted()
        CreatePlaylist("PA:10 PB:10-E PC:5-E")
        Producer("B").IsOpenFailing = True
        Play("A")
        AdvanceTo(10000)
        mDriver.ReachEnd(Producer("A"))

        AdvanceTo(30000)

        Assert.IsFalse(Item("B").IsPlaying)
        Assert.IsFalse(Item("C").IsPlaying)
        Assert.IsFalse(Status.IsPlaying)
        CollectionAssert.Contains(mDriver.Stopped, "B")
        Assert.AreEqual("", Pending())
        Assert.AreSame(Of Object)(Item("C"), Status.NextAction)
    End Sub


    <TestMethod>
    Public Sub FailedOpen_DelayedDependant_NotStarted()
        CreatePlaylist("PA:10 pX:5-S3")
        Producer("A").IsOpenFailing = True
        Play("A")

        AdvanceTo(5000)

        Assert.IsFalse(Item("X").IsPlaying)
        CollectionAssert.AreEqual({"A"}, mDriver.Started)
        Assert.AreEqual("", Pending())
        Assert.AreEqual(5000.0, Status.PlaylistTime, 0.001)
    End Sub

#End Region


#Region " Player action file "

    <TestMethod>
    Public Sub PlayerActionFile_StartWithoutFile_StartFailedAndMessage()
        Dim file = CreateMissingFile()
        Dim count = 0
        AddHandler file.StartFailed, Sub(s) count += 1

        file.PrepareStart()
        file.Start()

        Assert.AreEqual(1, count)
        CollectionAssert.AreEqual({"File not found: rain.wav"}, mLog.FileErrors)
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_CheckCanStartMissing_SourceMissingNotMarked()
        Dim file = CreateMissingFile()

        Assert.AreEqual(StartChecks.SourceMissing, file.CheckCanStart())

        Assert.IsFalse(file.IsLoadingFailed)
        Assert.AreEqual(0, mLog.FileErrors.Count)
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_ReportCannotStartMissing_MarkedAndMessage()
        Dim file = CreateMissingFile()

        file.ReportCannotStart(StartChecks.SourceMissing)

        Assert.IsTrue(file.IsLoadingFailed)
        CollectionAssert.AreEqual({"File not found: rain.wav"}, mLog.FileErrors)
    End Sub

#End Region


#Region " Utility "

    Private Sub CreatePlaylist(def As String)
        mList = TestPlaylistUtility.CreateCollection(def)
        mDriver = New TestPlaybackDriver(mList)
    End Sub


    ''' <summary>
    ''' The example's shape: the given effects are effect rows without a duration, acting on the main producer above
    ''' them.
    ''' </summary>
    Private Sub CreateEffectRowsPlaylist(def As String, ParamArray effects() As String)
        mList = TestPlaylistUtility.CreateCollection(def)

        For Each name In effects
            Effect(name).HasDuration = False
            Effect(name).EffectTargetMain = EffectTargets.Last
        Next

        mList.ArrangeStructure()
        mDriver = New TestPlaybackDriver(mList)
    End Sub


    ''' <summary>
    ''' A structure edit that changes nothing for the others: a manual parallel added at the end.
    ''' </summary>
    Private Sub AddParallelAtEnd()
        mList.Items.Add(TestPlaylistUtility.CreatePlayerAction("pZ", TimeSpan.FromSeconds(10)))
        mDriver.EditsDone()
    End Sub


    Private Function CreateMissingFile() As PlayerActionFile
        Return New PlayerActionFile() With {
            .Name = "Rain", .ExecutionType = ExecutionTypes.MainContinuePrev,
            .HasDuration = True, .Duration = TimeSpan.FromSeconds(60),
            .AbsFileToPlay = Path.Combine(Path.GetTempPath(), "no-such-folder", "rain.wav")
        }
    End Function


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


    Private Sub AdvanceTo(playlistTime As Double)
        mDriver.AdvanceTo(playlistTime)
    End Sub


    ''' <summary>
    ''' The pending triggers as the operator sees them (<see cref="TestMessageLog.PendingTriggers"/>).
    ''' </summary>
    Private Function Pending() As String
        Return mLog.PendingTriggers
    End Function

#End Region

End Class
