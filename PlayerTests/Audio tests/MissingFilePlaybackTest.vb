Imports System.IO
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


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
    Public Sub PlayerActionFile_CheckCanStartMissing_FalseAndMarked()
        Dim file = CreateMissingFile()

        Assert.IsFalse(file.CheckCanStart())

        Assert.IsTrue(file.IsLoadingFailed)
        CollectionAssert.AreEqual({"File not found: rain.wav"}, mLog.FileErrors)
    End Sub

#End Region


#Region " Utility "

    Private Sub CreatePlaylist(def As String)
        mList = TestPlaylistUtility.CreateCollection(def)
        mDriver = New TestPlaybackDriver(mList)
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
