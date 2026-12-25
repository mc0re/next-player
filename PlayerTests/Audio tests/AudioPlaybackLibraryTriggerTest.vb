Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' Triggers set and kept by <see cref="AudioPlaybackLibrary"/> on start, pause, resume and stop, without edits.
''' </summary>
''' <remarks>
''' The library is called directly on the test thread; the part the audio manager posts back
''' (<see cref="IPlayerAction.PrepareStart"/>, <see cref="IPlayerAction.Stop"/>) is done by the helpers.
''' The playlist clock stays at 0.
''' </remarks>
<TestClass>
<TestCategory("Audio library notifications")>
Public Class AudioPlaybackLibraryTriggerTest

#Region " Fields "

    Private mLog As TestMessageLog


    Private mLib As AudioPlaybackLibrary


    Private mList As List(Of IPlayerAction)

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

        mLib = New AudioPlaybackLibrary()
    End Sub

#End Region


#Region " Clock triggers "

    <TestMethod>
    Public Sub PauseAll_ClockTriggerPending_ClockTriggerKept()
        Dim list = SetPlaylist("PA PK-p")
        Play(list(0))
        Assert.AreEqual("K@3600000", mLog.PendingTriggers)

        PauseAll()

        Assert.AreEqual("K@3600000", mLog.PendingTriggers)
    End Sub


    <TestMethod>
    Public Sub StopSingle_ClockTriggerPending_ClockTriggerKept()
        Dim list = SetPlaylist("PA PK-p")
        Play(list(0))

        mLib.StopSingle(list(0))

        Assert.AreEqual("K@3600000", mLog.PendingTriggers)
    End Sub


    <TestMethod>
    Public Sub Play_DisabledTimeOfDayItem_NoTrigger()
        Dim list = SetPlaylist("PA PK-w")
        list(1).DelayBefore = New TimeSpan(12, 10, 0)
        list(1).IsEnabled = False
        PlaylistStructureLibrary.ArrangeStructure(list)

        Play(list(0))

        Assert.AreEqual("", mLog.PendingTriggers)
    End Sub

#End Region


#Region " Action triggers "

    <TestMethod>
    Public Sub Play_DisabledDependant_NoTrigger()
        Dim list = SetPlaylist("PA PB-S1")
        list(1).IsEnabled = False
        PlaylistStructureLibrary.ArrangeStructure(list)

        Play(list(0))

        Assert.AreEqual("", mLog.PendingTriggers)
    End Sub


    <TestMethod>
    Public Sub ResumeMain_DependantOfResumed_TriggerRestored()
        Dim list = SetPlaylist("PA PB-S5")
        Play(list(0))
        Assert.AreEqual("B@5000", mLog.PendingTriggers)
        PauseAll()

        ResumeMain()

        Assert.AreEqual("B@5000", mLog.PendingTriggers)
    End Sub


    <TestMethod>
    Public Sub Play_ReferenceWithStartPosition_AfterEndFromStartPosition()
        Dim list = SetPlaylist("PA PB-E1")
        CType(list(0), TestAction).StartPosition = TimeSpan.FromSeconds(3)

        Play(list(0))

        Assert.AreEqual("B@8000", mLog.PendingTriggers)
    End Sub


    <TestMethod>
    Public Sub Play_ReferenceWithStartPosition_BeforeEndFromStartPosition()
        Dim list = SetPlaylist("PA PB-E1")
        CType(list(0), TestAction).StartPosition = TimeSpan.FromSeconds(3)
        list(1).DelayType = DelayTypes.TimedBeforeEnd

        Play(list(0))

        Assert.AreEqual("B@6000", mLog.PendingTriggers)
    End Sub


    <TestMethod>
    Public Sub Play_ReferenceWithStopPosition_AfterEndBeforeStop()
        Dim list = SetPlaylist("PA PB-E1")
        CType(list(0), TestAction).StopPosition = TimeSpan.FromSeconds(2)

        Play(list(0))

        Assert.AreEqual("B@9000", mLog.PendingTriggers)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Create a playlist (<see cref="TestPlaylistUtility.CreatePlaylist"/>) and give it to the library.
    ''' </summary>
    Private Function SetPlaylist(def As String) As List(Of IPlayerAction)
        mList = TestPlaylistUtility.CreatePlaylist(def)
        PlaylistStructureLibrary.ArrangeStructure(mList)
        mLib.SetPlaylist(mList)

        Return mList
    End Function


    ''' <summary>
    ''' Start the item by hand, as the audio manager does: the items as the test has set them up are given to the
    ''' library before the first start.
    ''' </summary>
    Private Sub Play(act As IPlayerAction)
        If Not mLib.PlaybackStatus.IsActive Then
            mLib.PlaylistChanged(PlaylistSnapshot.Take(mList))
        End If

        Dim res = mLib.Play(act, ExecutionTypes.MainContinuePrev)

        For Each started In res.GetStartingActions()
            started.PrepareStart()
            started.Start()
        Next
    End Sub


    ''' <summary>
    ''' The Stop button: pause the main line, as the audio manager does.
    ''' </summary>
    Private Sub PauseAll()
        Dim res = mLib.PauseAll()

        For Each paused In res.Pausing
            paused.Stop(True)
        Next
    End Sub


    ''' <summary>
    ''' The Resume button, as the audio manager does.
    ''' </summary>
    Private Sub ResumeMain()
        Dim res = mLib.ResumeMain()

        For Each resumed In res.Resuming
            resumed.Start()
        Next
    End Sub

#End Region

End Class
