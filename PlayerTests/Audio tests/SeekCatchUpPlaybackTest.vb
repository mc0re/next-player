Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' Seeks forward over pending triggers: a real <see cref="PlayerActionCollection"/> played by the real
''' <see cref="AudioPlaybackLibrary"/> through <see cref="TestPlaybackDriver"/>.
''' </summary>
''' <remarks>
''' A trigger a seek has passed by more than a tick starts at once, as far along as it would be without the seek.
''' </remarks>
<TestClass>
<TestCategory("Seek catch-up")>
Public Class SeekCatchUpPlaybackTest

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


#Region " Seek over a trigger "

    <TestMethod>
    Public Sub Seek_OverTrigger_StartsAtOvershoot()
        CreatePlaylist("PA:60 PB:20-S5")
        Play("A")
        AdvanceTo(1000)

        Seek("A", 20000)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(15), Producer("B").PlayPosition)
        Assert.AreEqual(TimeSpan.FromSeconds(20), Producer("A").PlayPosition)
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub Seek_OverTrigger_NoMessage()
        CreatePlaylist("PA:60 PB:20-S5")
        Play("A")
        AdvanceTo(1000)

        Seek("A", 20000)

        Assert.AreEqual(0, mLog.Commands.Count, String.Join("; ", mLog.Commands))
        Assert.AreEqual(0, mLog.TriggerMessages.Count, String.Join("; ", mLog.TriggerMessages))
    End Sub


    <TestMethod>
    <DataRow(5050.0, 0.0)>
    <DataRow(5150.0, 150.0)>
    Public Sub Seek_OverTriggerByTick_StartsAtOvershootOnlyPastTick(seekTo As Double, expectedMs As Double)
        CreatePlaylist("PA:60 PB:20-S5")
        Play("A")
        AdvanceTo(4900)

        Seek("A", seekTo, 100)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromMilliseconds(expectedMs), Producer("B").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub Seek_ParallelOverTrigger_CaughtUpNotDropped()
        CreatePlaylist("PC:1000 pR:10 pD:20-S5")
        Play("C")
        AdvanceTo(1000)
        Play("R")
        AdvanceTo(1500)

        Seek("R", 8000)

        Assert.IsTrue(Item("D").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(3), Producer("D").PlayPosition)
        Assert.AreEqual("", Pending())
        Assert.AreEqual(0, mLog.TriggerMessages.Count, String.Join("; ", mLog.TriggerMessages))
    End Sub

#End Region


#Region " Chains and ends "

    <TestMethod>
    Public Sub Seek_OverChainedTriggers_BothCaughtUp()
        CreatePlaylist("PA:60 PB:40-S5 PC:30-s5")
        Play("A")
        AdvanceTo(1000)

        Seek("A", 20000)

        Assert.AreEqual(TimeSpan.FromSeconds(15), Producer("B").PlayPosition)
        Assert.AreEqual(TimeSpan.FromSeconds(10), Producer("C").PlayPosition)
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub Seek_OverTriggerOfEndedItem_NotStartedAfterEndCaughtUp()
        CreatePlaylist("PA:60 PB:5-S5 PC:10-E2")
        Play("A")
        AdvanceTo(1000)

        Seek("A", 20000)

        CollectionAssert.AreEqual({"A", "C"}, mDriver.Started)
        Assert.IsFalse(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(8), Producer("C").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub Seek_OverCrossFade_SuccessorCaughtUpPreviousStopped()
        mList = TestPlaylistUtility.CreateCollection("PA:60 PB:30")

        ' The cross-fade sets its own delay type: the file's value comes after it
        With Producer("B")
            .ExecutionType = ExecutionTypes.MainCrossFade
            .DelayType = DelayTypes.TimedFromStart
            .DelayReference = DelayReferences.LastProducer
            .DelayBefore = TimeSpan.FromSeconds(7)
        End With

        mDriver = New TestPlaybackDriver(mList)
        Play("A")
        AdvanceTo(1000)

        Seek("A", 30000)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(23), Producer("B").PlayPosition)
        Assert.IsFalse(Item("A").IsPlaying)
        CollectionAssert.Contains(mDriver.Stopped, "A")
        Assert.AreSame(Of Object)(Item("B"), mDriver.Library.PlaybackStatus.ActiveMainProducer)
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub Seek_OverEndedStopEffect_TargetStopped()
        CreatePlaylist("PA:60 EF:10-S5")
        Effect("F").TargetList.Add(Producer("A"))
        mDriver.TargetsChanged()
        Play("A")
        AdvanceTo(1000)

        Seek("A", 20000)

        CollectionAssert.AreEqual({"A"}, mDriver.Started)
        CollectionAssert.Contains(mDriver.Stopped, "A")
        Assert.IsFalse(Item("A").IsPlaying)
        Assert.IsNull(mDriver.Library.PlaybackStatus.ActiveMainProducer)
    End Sub

#End Region


#Region " Effects and cues "

    <TestMethod>
    Public Sub Seek_OverRunningStopEffect_EffectAlongItsCurve()
        CreatePlaylist("PA:60 EF:30-S5")
        Effect("F").TargetList.Add(Producer("A"))
        Play("A")
        AdvanceTo(1000)

        Seek("A", 20000)

        Assert.AreEqual(TimeSpan.FromSeconds(15), Effect("F").StartedAt)
        Assert.IsTrue(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Seek_OverEffect_StartsAlongItsCurve()
        CreatePlaylist("PA:60 EF:10-S5")
        Item("F").HasDuration = False
        Play("A")
        AdvanceTo(1000)

        Seek("A", 20000)

        CollectionAssert.Contains(mDriver.Started, "F")
        Assert.AreEqual(TimeSpan.FromSeconds(15), Effect("F").StartedAt)
    End Sub


    <TestMethod>
    Public Sub Seek_OverCue_StartedWithoutPosition()
        CreatePlaylist("PA:60")
        mList.Items.Add(New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.TimedFromStart,
            .DelayReference = DelayReferences.LastProducer, .DelayBefore = TimeSpan.FromSeconds(5)
        })
        mDriver = New TestPlaybackDriver(mList)
        Play("A")
        AdvanceTo(1000)

        Seek("A", 20000)

        CollectionAssert.AreEqual({"A", "T"}, mDriver.Started)
        Assert.AreEqual(TimeSpan.Zero, Item("T").PlayPosition)
        Assert.AreEqual(TimeSpan.FromSeconds(20), Producer("A").PlayPosition)
    End Sub

#End Region


#Region " Pause "

    <TestMethod>
    Public Sub PauseSeekResume_OverTrigger_StartsAtOvershootOnResume()
        CreatePlaylist("PA:60 PB:20-S5")
        Play("A")
        AdvanceTo(1000)
        mDriver.PauseAll()

        Seek("A", 20000)

        CollectionAssert.DoesNotContain(mDriver.Started, "B")

        mDriver.ResumeMain()

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(15), Producer("B").PlayPosition)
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


    Private Sub Seek(name As String, position As Double, Optional tickStep As Double = 0)
        mDriver.Seek(Producer(name), position, tickStep)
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
