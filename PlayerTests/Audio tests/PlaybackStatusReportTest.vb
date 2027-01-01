Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' Reports of the playback status that the transport buttons depend on: once per change, not on every tick.
''' </summary>
<TestClass>
<TestCategory("Audio library")>
Public Class PlaybackStatusReportTest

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
    Public Sub Play_File_PlayingReportedOnce()
        CreatePlaylist("PA:60")
        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev)

        mDriver.AdvanceTo(1000)
        mDriver.AdvanceTo(2000)
        mDriver.AdvanceTo(3000)

        CollectionAssert.AreEqual({"Active Playing"}, mDriver.StatusReports)
    End Sub


    <TestMethod>
    Public Sub PauseAll_Playing_PausedReportedOnce()
        CreatePlaylist("PA:60")
        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(1000)

        mDriver.PauseAll()
        mDriver.Tick(0)
        mDriver.Tick(0)

        CollectionAssert.AreEqual({"Active Playing", "Active Paused"}, mDriver.StatusReports)
    End Sub


    <TestMethod>
    Public Sub ResumeAll_Paused_PlayingReportedOnce()
        CreatePlaylist("PA:60")
        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(1000)
        mDriver.PauseAll()

        mDriver.ResumeAll()
        mDriver.AdvanceTo(2000)
        mDriver.AdvanceTo(3000)

        CollectionAssert.AreEqual({"Active Playing", "Active Paused", "Active Playing"}, mDriver.StatusReports)
    End Sub


    <TestMethod>
    Public Sub ReachEnd_Playing_NotPlayingWithoutTickReport()
        CreatePlaylist("PA:60")
        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev)
        mDriver.AdvanceTo(1000)

        mDriver.ReachEnd(Producer("A"))
        mDriver.AdvanceTo(2000)

        Assert.IsFalse(mDriver.Library.PlaybackStatus.IsPlaying)
        CollectionAssert.AreEqual({"Active Playing"}, mDriver.StatusReports)
    End Sub


    <TestMethod>
    Public Sub ActionsStarted_StartedAfterFirstTick_PlayingReportedWithIt()
        CreatePlaylist("PA:60")
        Dim actions = mDriver.Library.Play(Item("A"), ExecutionTypes.MainContinuePrev)
        Dim first = mDriver.Library.AdvancePlaylistTime(0)
        Producer("A").PrepareStart()
        Producer("A").Start()
        Dim second = mDriver.Library.AdvancePlaylistTime(100)
        Dim isChanged = mDriver.Library.ActionsStarted(actions.StartNumbers)
        Dim third = mDriver.Library.AdvancePlaylistTime(100)

        Assert.IsFalse(first.IsStatusChanged)
        Assert.IsFalse(second.IsStatusChanged)
        Assert.IsTrue(isChanged)
        Assert.IsTrue(mDriver.Library.PlaybackStatus.IsPlaying)
        Assert.IsFalse(third.IsStatusChanged)
    End Sub

#End Region


#Region " Utility "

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
