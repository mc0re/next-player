Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' Triggers and effects on a loaded machine: ticks that come late, a reader that falls behind the wall clock, an end
''' reported between ticks. A real <see cref="PlayerActionCollection"/> played by the real
''' <see cref="AudioPlaybackLibrary"/> through <see cref="TestPlaybackDriver"/>.
''' </summary>
''' <remarks>
''' The playlist clock and the effects follow the play position of the sound, not the wall clock or the number of
''' ticks: a trigger timed after the end of its reference fires that long after the end, however late it comes.
''' </remarks>
<TestClass>
<TestCategory("Late ticks")>
Public Class LateTickPlaybackTest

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
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        InterfaceMapper.SetInstance(Of ILogger)(New LoggerConfiguration().CreateLogger())
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)

        Dim timeService As New TestTimeService()
        InterfaceMapper.SetInstance(Of ITimeService)(timeService)
        TestTimeService.CurrentTime = timeService.GetTime(2019, 10, 5, 12, 0, 0)
    End Sub

#End Region


#Region " Triggers "

    <TestMethod>
    <DataRow(False)>
    <DataRow(True)>
    Public Sub Trigger_ReferenceReadSlowerThanWallClock_FiresAfterItsEnd(isTickFirst As Boolean)
        CreatePlaylist("PA:2 pB:2-S3")
        mDriver.IsTickFirst = isTickFirst
        Play("A")
        Run(1000, 0)
        Run(1000, 500)
        Run(1000, 1000)
        Run(1000, 1500)
        Run(1000, 2000)
        Assert.AreEqual("B@3000", Pending())
        CollectionAssert.DoesNotContain(mDriver.Started, "B")

        mDriver.ReachEnd(Producer("A"))
        Run(500)
        Assert.AreEqual("B@3000", Pending())
        Run(500)

        CollectionAssert.Contains(mDriver.Started, "B")
        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual("", Pending())
        Assert.AreEqual(0, mLog.TriggerMessages.Count, String.Join("; ", mLog.TriggerMessages))
    End Sub


    <TestMethod>
    <DataRow(False)>
    <DataRow(True)>
    Public Sub Trigger_ReferenceEndsBetweenLongTicks_Fires(isTickFirst As Boolean)
        CreatePlaylist("PA:2 pB:2-S3")
        mDriver.IsTickFirst = isTickFirst
        Play("A")
        Run(1900, 1900)
        mDriver.ReachEnd(Producer("A"))

        Run(5000)

        CollectionAssert.Contains(mDriver.Started, "B")
        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub Trigger_EndReportedBeforeClockCaughtUp_FromStartKept()
        CreatePlaylist("PA:2 pB:2-S3")
        Play("A")
        Run(500, 500)
        Run(500, 1000)

        mDriver.ReachEnd(Producer("A"))
        Assert.AreEqual("B@3000", Pending())
        Run(1500)
        CollectionAssert.DoesNotContain(mDriver.Started, "B")
        Run(500)

        CollectionAssert.Contains(mDriver.Started, "B")
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub Trigger_EndReportedBeforeClockCaughtUp_AfterEndFromRealEnd()
        CreatePlaylist("PA:2 pC:2-E1")
        Assert.AreSame(Item("A"), Item("C").ReferenceAction)
        Play("A")
        Run(500, 500)
        Run(500, 1000)

        mDriver.ReachEnd(Producer("A"))
        Assert.AreEqual("C@2000", Pending())
        Run(1000)

        CollectionAssert.Contains(mDriver.Started, "C")
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub Clock_EndBetweenStateAndPositionReads_KeepsPosition()
        mList = TestPlaylistUtility.CreateCollection("pB:2-S3")
        Dim ending As New TestEndingProducer With {
            .Name = "A", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.Manual,
            .HasDuration = True, .Duration = TimeSpan.FromSeconds(2)
        }
        mList.Items.Insert(0, ending)
        mList.ArrangeStructure()
        mDriver = New TestPlaybackDriver(mList)
        Assert.AreSame(ending, Item("B").ReferenceAction)
        Play("A")
        Run(1000, 1000)
        Run(900, 1900)

        ending.IsEndingAtNextRead = True
        Run(100, 2000)

        Assert.AreEqual(2000.0, mDriver.Library.PlaybackStatus.PlaylistTime, 0.001)
        Run(1000)
        CollectionAssert.Contains(mDriver.Started, "B")
    End Sub

#End Region


#Region " Effects "

    <TestMethod>
    Public Sub Effect_ManyTicksAtOnePosition_FollowsTarget()
        Dim target = CreateTarget()
        Dim fade = CreateFade(target)
        target.Progress(TimeSpan.FromSeconds(1))

        For i = 1 To 10
            fade.UpdatePlayPosition()
        Next

        Assert.AreEqual(TimeSpan.FromSeconds(1), fade.PlayPosition)
        Assert.AreEqual(0.65, target.LastEffectiveVolume.Value, 0.001)
    End Sub


    <TestMethod>
    Public Sub Effect_OneLateTick_FollowsTarget()
        Dim target = CreateTarget()
        Dim fade = CreateFade(target)
        target.Progress(TimeSpan.FromSeconds(1.5))

        fade.UpdatePlayPosition()

        Assert.AreEqual(TimeSpan.FromSeconds(1.5), fade.PlayPosition)
        Assert.AreEqual(0.475, target.LastEffectiveVolume.Value, 0.001)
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


    ''' <summary>
    ''' Start the item as the "Next" command does.
    ''' </summary>
    Private Sub Play(name As String)
        Dim act = Item(name)
        Dim interrupt = If(
            act.ExecutionType = ExecutionTypes.Parallel, ExecutionTypes.Parallel, ExecutionTypes.MainContinuePrev)

        mDriver.Play(act, interrupt)
    End Sub


    ''' <summary>
    ''' Let the wall clock run, with one tick at its end; the main producer "A" has read up to the given position.
    ''' </summary>
    ''' <param name="position">Where A's reader is [ms]; negative: A is not moved (it has ended)</param>
    Private Sub Run(wallMs As Double, Optional position As Double = -1)
        If position >= 0 Then
            Producer("A").Progress(TimeSpan.FromMilliseconds(position))
        End If

        TestTimeService.CurrentTime += wallMs
        mDriver.Tick(wallMs)
    End Sub


    ''' <summary>
    ''' The pending triggers as the operator sees them (<see cref="TestMessageLog.PendingTriggers"/>).
    ''' </summary>
    Private Function Pending() As String
        Return mLog.PendingTriggers
    End Function


    ''' <summary>
    ''' A playing producer of 60 s at its start.
    ''' </summary>
    Private Shared Function CreateTarget() As TestPlayerProducer
        Dim target As New TestPlayerProducer With {
            .Name = "A", .HasDuration = True, .Duration = TimeSpan.FromSeconds(60)
        }
        target.PrepareStart()
        target.Start()
        Return target
    End Function


    ''' <summary>
    ''' A volume effect from 1 to 0.3 in 2 s on the target, started.
    ''' </summary>
    Private Shared Function CreateFade(target As TestPlayerProducer) As PlayerActionEffect
        Dim fade As New PlayerActionEffect(GeneratedVolumeAutomationTypes.FadeIn, TimeSpan.FromSeconds(2)) With {
            .Name = "F",
            .HasDuration = False
        }
        fade.AutomationPointList = New AutomationPointCollection() From {
            New AutomationPoint(0, 1), New AutomationPoint(2000, 0.3F)
        }
        fade.TargetList.Add(target)
        fade.PrepareStart()
        fade.Start()
        Return fade
    End Function

#End Region

End Class
