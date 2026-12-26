Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' Starts from the "play from here" mark: a real <see cref="PlayerActionCollection"/> played by the real
''' <see cref="AudioPlaybackLibrary"/> through <see cref="TestPlaybackDriver"/>.
''' </summary>
''' <remarks>
''' Only a manual start by a command other than "Next" uses the mark; what the mark skipped is caught up. The pending
''' triggers are read as the operator sees them: "name@playlist ms".
''' </remarks>
<TestClass>
<TestCategory("Play from mark")>
Public Class PlayFromMarkPlaybackTest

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


#Region " Manual start "

    <TestMethod>
    <DataRow(ManualStarts.PlayNext, False)>
    <DataRow(ManualStarts.PlaySelected, True)>
    <DataRow(ManualStarts.PlayAgain, True)>
    <DataRow(ManualStarts.PlayParallel, False)>
    Public Sub IsMarkUsedBy_Command_AsDecided(command As ManualStarts, expected As Boolean)
        Assert.AreEqual(expected, AudioPlaybackLibrary.IsMarkUsedBy(command))
    End Sub


    <TestMethod>
    Public Sub PlayNext_Mark_StartsAtStartPosition()
        CreatePlaylist("PA:60 PB")
        Producer("A").StartPosition = TimeSpan.FromSeconds(5)
        SetMark("A", 20)

        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)

        Assert.AreEqual(TimeSpan.FromSeconds(5), Producer("A").PlayPosition)
        Assert.AreEqual(0, mLog.Commands.Count)
    End Sub


    <TestMethod>
    Public Sub PlayNext_MarkWithSkippedDependant_DependantInStep()
        CreatePlaylist("PA:60 PB:20-S5")
        SetMark("A", 20)

        mDriver.Play(Item("A"), ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)

        Assert.AreEqual("B@5000", Pending())
        Assert.IsFalse(Item("B").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_Mark_PlaylistClockGoesOnFromNow()
        CreatePlaylist("PC:1000 PA:60")
        Play("C")
        AdvanceTo(5000)
        SetMark("A", 20)

        Play("A")
        AdvanceTo(6000)

        Assert.AreEqual(6000, mDriver.Library.PlaybackStatus.PlaylistTime, 0.001)
        Assert.AreEqual(TimeSpan.FromSeconds(21), Producer("A").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_Mark_Reported()
        CreatePlaylist("PA:60")
        SetMark("A", 20)

        Play("A")

        CollectionAssert.AreEqual({"StartedFromMark A 00:00:20"}, mLog.Commands)
    End Sub


    <TestMethod>
    Public Sub PlaySelected_MarkedParallel_StartsAtMark()
        CreatePlaylist("PC:1000 pP:60")
        Play("C")
        AdvanceTo(1500)
        SetMark("P", 20)

        Play("P")

        Assert.AreEqual(TimeSpan.FromSeconds(20), Producer("P").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub PlayParallel_Mark_StartsAtStartPosition()
        CreatePlaylist("PC:1000 pP:60")
        Play("C")
        AdvanceTo(1500)
        SetMark("P", 20)

        mDriver.Play(Item("P"), ExecutionTypes.Parallel, ManualStarts.PlayParallel)

        Assert.IsTrue(Item("P").IsPlaying)
        Assert.AreEqual(TimeSpan.Zero, Producer("P").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub PlaySelected_Mark_StartsAtMark()
        CreatePlaylist("PC:1000 PA:60")
        Play("C")
        AdvanceTo(1500)
        SetMark("A", 20)

        mDriver.Play(Item("A"), ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Assert.AreEqual(TimeSpan.FromSeconds(20), Producer("A").PlayPosition)
        CollectionAssert.Contains(mDriver.Stopped, "C")
    End Sub


    <TestMethod>
    Public Sub PlayAgain_Mark_StartsAtMarkAgain()
        CreatePlaylist("PA:60")
        SetMark("A", 20)
        Play("A")
        AdvanceTo(5000)

        mDriver.Restart(Item("A"), ExecutionTypes.MainStopPrev)

        Assert.AreEqual(TimeSpan.FromSeconds(20), Producer("A").PlayPosition)
        Assert.AreEqual(2, mDriver.Started.Where(Function(n) n = "A").Count())
    End Sub


    <TestMethod>
    Public Sub StartFromMark_MarkRemoved_StartsAtStartPosition()
        CreatePlaylist("PA:60")
        Producer("A").StartPosition = TimeSpan.FromSeconds(5)
        SetMark("A", 20)
        Producer("A").PlayFromPosition = Nothing

        Play("A")

        Assert.AreEqual(TimeSpan.FromSeconds(5), Producer("A").PlayPosition)
        Assert.AreEqual(0, mLog.Commands.Count)
    End Sub


    <TestMethod>
    <DataRow(10, 30, 0)>
    <DataRow(50, 0, 20)>
    <DataRow(70, 0, 0)>
    Public Sub StartFromMark_MarkOutsidePlayedPart_StartsAtStartPosition(markSec As Integer, startSec As Integer, stopSec As Integer)
        CreatePlaylist("PA:60")
        Producer("A").StartPosition = TimeSpan.FromSeconds(startSec)
        Producer("A").StopPosition = TimeSpan.FromSeconds(stopSec)
        SetMark("A", markSec)

        Play("A")

        Assert.AreEqual(TimeSpan.FromSeconds(startSec), Producer("A").PlayPosition)
        Assert.AreEqual(0, mLog.Commands.Count)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_MarkAtStartPosition_StartsThereAndReported()
        CreatePlaylist("PA:60")
        Producer("A").StartPosition = TimeSpan.FromSeconds(5)
        SetMark("A", 5)

        Play("A")

        Assert.AreEqual(TimeSpan.FromSeconds(5), Producer("A").PlayPosition)
        CollectionAssert.Contains(mLog.Commands, "StartedFromMark A 00:00:05")
    End Sub


    <TestMethod>
    Public Sub StartFromMark_MarkAfterStartPosition_ClockGoesOnFromNow()
        CreatePlaylist("PA:60")
        Producer("A").StartPosition = TimeSpan.FromSeconds(5)
        SetMark("A", 20)

        Play("A")
        AdvanceTo(1000)

        Assert.AreEqual(TimeSpan.FromSeconds(21), Producer("A").PlayPosition)
        Assert.AreEqual(1000, mDriver.Library.PlaybackStatus.PlaylistTime, 0.001)
    End Sub


    <TestMethod>
    Public Sub PlaySelected_MarkOnMissingFile_NotReported()
        Dim file As New PlayerActionFile() With {
            .Name = "Laughter", .ExecutionType = ExecutionTypes.MainContinuePrev,
            .HasDuration = True, .Duration = TimeSpan.FromSeconds(60), .IsLoadingFailed = True
        }
        mList = New PlayerActionCollection()
        mList.Items.Add(file)
        mDriver = New TestPlaybackDriver(mList)
        file.PlayFromPosition = TimeSpan.Zero

        mDriver.Play(file, ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)

        Assert.IsFalse(mLog.Commands.Any(Function(c) c.StartsWith("StartedFromMark", StringComparison.Ordinal)), String.Join("; ", mLog.Commands))
    End Sub

#End Region


#Region " Automatic start "

    <TestMethod>
    Public Sub Trigger_MarkedDependant_StartsAtStartPosition()
        CreatePlaylist("PA:10 PB:30-E2")
        SetMark("B", 10)
        Play("A")
        AdvanceTo(10000)
        mDriver.ReachEnd(Producer("A"))

        AdvanceTo(12500)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.Zero, Producer("B").PlayPosition)
        Assert.AreEqual(0, mLog.Commands.Count)
    End Sub


    <TestMethod>
    Public Sub CrossFade_MarkedNext_StartsAtStartPosition()
        CreatePlaylist("PA:20 PB:30-B5")
        Item("B").ExecutionType = ExecutionTypes.MainCrossFade
        SetMark("B", 10)
        Play("A")

        AdvanceTo(15500)

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.Zero, Producer("B").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub PlaylistClockTrigger_MarkedParallel_StartsAtStartPosition()
        CreatePlaylist("pG:30-p5 PA:100")
        SetMark("G", 10)
        Play("A")

        AdvanceTo(5500)

        Assert.IsTrue(Item("G").IsPlaying)
        Assert.AreEqual(TimeSpan.Zero, Producer("G").PlayPosition)
    End Sub

#End Region


#Region " Stop and pause "

    <TestMethod>
    Public Sub Stop_StartedFromMark_PositionAtStartPosition()
        CreatePlaylist("PA:60")
        Producer("A").StartPosition = TimeSpan.FromSeconds(5)
        SetMark("A", 20)
        Play("A")
        AdvanceTo(3000)

        mDriver.StopSingle(Item("A"))

        Assert.AreEqual(TimeSpan.FromSeconds(5), Producer("A").PlayPosition)
        Assert.IsTrue(Producer("A").PlayFromPosition.HasValue)
    End Sub


    <TestMethod>
    Public Sub Pause_StartedFromMark_ResumesWhereItWas()
        CreatePlaylist("PA:60")
        SetMark("A", 20)
        Play("A")
        AdvanceTo(3000)

        mDriver.PauseAll()
        mDriver.ResumeAll()

        Assert.AreEqual(TimeSpan.FromSeconds(23), Producer("A").PlayPosition)
    End Sub

#End Region


#Region " Triggers of the dependants "

    <TestMethod>
    Public Sub StartFromMark_AfterEndDependant_FromRemainingTime()
        CreatePlaylist("PA:60 PB-E2")
        SetMark("A", 20)

        Play("A")

        Assert.AreEqual("B@42000", Pending())
    End Sub


    <TestMethod>
    Public Sub StartFromMark_BeforeEndDependant_FromRemainingTime()
        CreatePlaylist("PA:60 PB-B5")
        SetMark("A", 20)

        Play("A")

        Assert.AreEqual("B@35000", Pending())
    End Sub


    <TestMethod>
    Public Sub StartFromMark_FromStartDependantAfterMark_InStepWithFile()
        CreatePlaylist("PA:60 PB-S25")
        SetMark("A", 20)

        Play("A")

        Assert.AreEqual("B@5000", Pending())
    End Sub


    <TestMethod>
    Public Sub StartFromMark_FromStartDependantSkipped_StartsCaughtUp()
        CreatePlaylist("PA:60 PB:20-S5")
        SetMark("A", 20)

        Play("A")

        Assert.AreEqual("", Pending())
        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(15), Producer("B").PlayPosition)
        Assert.AreEqual(TimeSpan.FromSeconds(20), Producer("A").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_FromStartDependantCaughtUp_ReportedOnce()
        CreatePlaylist("PA:60 PB:20-S5")
        SetMark("A", 20)

        Play("A")

        CollectionAssert.AreEqual({"StartedFromMark A 00:00:20"}, mLog.Commands)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_FromStartDependantCaughtUp_PlaylistClockGoesOnFromNow()
        CreatePlaylist("PA:60 PB:20-S5")
        SetMark("A", 20)
        Play("A")

        AdvanceTo(1000)

        Assert.AreSame(Of Object)(Item("B"), mDriver.Library.PlaybackStatus.ActiveMainProducer)
        Assert.AreEqual(1000, mDriver.Library.PlaybackStatus.PlaylistTime, 0.001)
        Assert.AreEqual(TimeSpan.FromSeconds(16), Producer("B").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_FromStartDependantCaughtUp_NotArmedByEdit()
        CreatePlaylist("PA:60 PB:20-S5 PC")
        SetMark("A", 20)
        Play("A")
        AdvanceTo(1000)

        mList.Items.Insert(3, TestPlaylistUtility.CreatePlayerAction("EZ", TimeSpan.FromSeconds(10)))
        mDriver.EditsDone()

        Assert.AreEqual("", Pending())
        Assert.AreEqual(1, mDriver.Started.Where(Function(n) n = "B").Count())
    End Sub


    <TestMethod>
    Public Sub StartFromMark_FromStartDependantEnded_NotStarted()
        CreatePlaylist("PA:60 PB:5-S5")
        SetMark("A", 20)

        Play("A")

        CollectionAssert.AreEqual({"A"}, mDriver.Started)
        Assert.IsFalse(Item("B").IsPlaying)
        Assert.AreSame(Of Object)(Item("A"), mDriver.Library.PlaybackStatus.ActiveMainProducer)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_EndedDependant_AfterEndDependantCaughtUp()
        CreatePlaylist("PA:60 PB:5-S5 PC:10-E2")
        SetMark("A", 20)

        Play("A")

        CollectionAssert.AreEqual({"A", "C"}, mDriver.Started)
        Assert.AreEqual(TimeSpan.FromSeconds(8), Producer("C").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_EndedDependant_AfterEndDependantPending()
        CreatePlaylist("PA:60 PB:5-S5 PC-E30")
        SetMark("A", 20)

        Play("A")

        Assert.AreEqual("C@20000", Pending())
        Assert.IsFalse(Item("C").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_ChainFromStart_CaughtUp()
        CreatePlaylist("PA:60 PB:40-S5 PC:30-s5")
        SetMark("A", 20)

        Play("A")

        Assert.AreEqual(TimeSpan.FromSeconds(15), Producer("B").PlayPosition)
        Assert.AreEqual(TimeSpan.FromSeconds(10), Producer("C").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_ChainBeforeEnd_CaughtUp()
        CreatePlaylist("PA:60 PB:20-S5 PC:30-B10")
        SetMark("A", 20)

        Play("A")

        Assert.AreEqual(TimeSpan.FromSeconds(5), Producer("C").PlayPosition)
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub StartFromMark_ChainFutureTrigger_InStep()
        CreatePlaylist("PA:60 PB:40-S5 PC:30-s25")
        SetMark("A", 20)

        Play("A")

        Assert.AreEqual(TimeSpan.FromSeconds(15), Producer("B").PlayPosition)
        Assert.AreEqual("C@10000", Pending())
    End Sub


    <TestMethod>
    Public Sub StartFromMark_SkippedEffect_StartsAlongItsCurve()
        CreatePlaylist("PA:60 EF:10-S5")
        Item("F").HasDuration = False
        SetMark("A", 20)

        Play("A")

        CollectionAssert.AreEquivalent({"A", "F"}, mDriver.Started)
        Assert.AreEqual(TimeSpan.FromSeconds(15), Effect("F").StartedAt)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_SkippedStopEffectRunning_StartsAlongItsCurve()
        CreatePlaylist("PA:60 EF:30-S5")
        Effect("F").TargetList.Add(Producer("A"))
        mDriver.TargetsChanged()
        SetMark("A", 20)

        Play("A")

        Assert.AreEqual(TimeSpan.FromSeconds(15), Effect("F").StartedAt)
        Assert.IsTrue(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_SkippedStopEffectEnded_TargetStopped()
        CreatePlaylist("PA:60 EF:10-S5")
        Effect("F").TargetList.Add(Producer("A"))
        mDriver.TargetsChanged()
        SetMark("A", 20)

        Play("A")

        Assert.AreEqual(0, mDriver.Started.Count, String.Join(" ", mDriver.Started))
        Assert.AreEqual(0, mDriver.Stopped.Count, String.Join(" ", mDriver.Stopped))
        Assert.IsFalse(Item("A").IsPlaying)
        Assert.IsNull(mDriver.Library.PlaybackStatus.ActiveMainProducer)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_SkippedStopEffectEnded_ReportedAsEnded()
        CreatePlaylist("PA:60 EF:10-S5")
        Effect("F").TargetList.Add(Producer("A"))
        mDriver.TargetsChanged()
        SetMark("A", 20)

        Play("A")

        CollectionAssert.AreEqual({"EndedBeforeMark A 00:00:20"}, mLog.Commands)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_SkippedStopEffectEnded_PlayingTargetStopped()
        CreatePlaylist("pG:100 PA:60 EF:10-S5")
        Effect("F").TargetList.Add(Producer("G"))
        mDriver.TargetsChanged()
        Play("G")
        AdvanceTo(10000)
        SetMark("A", 20)

        Play("A")

        CollectionAssert.Contains(mDriver.Stopped, "G")
        Assert.IsFalse(Item("G").IsPlaying)
        Assert.IsTrue(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_SkippedNonAudioDependant_Started()
        CreatePlaylist("PA:60")
        mList.Items.Add(New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.TimedFromStart,
            .DelayReference = DelayReferences.LastProducer, .DelayBefore = TimeSpan.FromSeconds(5)
        })
        mDriver = New TestPlaybackDriver(mList)
        SetMark("A", 20)

        Play("A")

        CollectionAssert.AreEquivalent({"A", "T"}, mDriver.Started)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_PlaylistClockDependant_NotCaughtUp()
        CreatePlaylist("pG:30-p5 PA:60")
        SetMark("A", 20)

        Play("A")

        Assert.AreEqual("G@5000", Pending())
        Assert.IsFalse(Item("G").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_WallClockDependant_NotCaughtUp()
        CreatePlaylist("pG:30-w43205 PA:60")
        SetMark("A", 20)

        Play("A")

        Assert.AreEqual("G@12:00:05", Pending())
        Assert.IsFalse(Item("G").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_SeekForward_AfterEndMoves()
        CreatePlaylist("PA:60 PB-E2")
        SetMark("A", 20)
        Play("A")
        AdvanceTo(1000)

        mDriver.Seek(Producer("A"), 40000)

        Assert.AreEqual(20000, mDriver.Library.PlaybackStatus.PlaylistTime, 0.001)
        Assert.AreEqual("B@42000", Pending())
    End Sub


    <TestMethod>
    Public Sub StartFromMark_AfterEndDependant_StartsWhenMarkedItemEnds()
        CreatePlaylist("PA:60 PB:10-E0")
        SetMark("A", 50)
        Play("A")

        AdvanceTo(10000)
        mDriver.ReachEnd(Producer("A"))
        AdvanceTo(10500)

        Assert.IsTrue(Item("B").IsPlaying)
    End Sub

#End Region


#Region " Cross-fade successor "

    <TestMethod>
    Public Sub CrossFadeExample_NoMark_CrossFadesSevenSecondsAfterStart()
        CreateCrossFadeExample()

        Play("Love")
        Assert.AreEqual("Creature@7000 Auto fade out@36228", Pending())
        AdvanceTo(7500)

        CollectionAssert.Contains(mDriver.Started, "Fade")
        Assert.IsTrue(Item("Creature").IsPlaying)
        Assert.IsTrue(Item("Love").IsPlaying)
        CollectionAssert.Contains(mDriver.Started, "Auto fade out")
    End Sub


    <TestMethod>
    Public Sub CrossFadeExample_MarkAfterCrossFadeTime_SuccessorCaughtUp()
        CreateCrossFadeExample()
        SetMark("Love", 30)

        Play("Love")

        Assert.IsTrue(Item("Creature").IsPlaying)
        Assert.AreEqual(TimeSpan.FromMilliseconds(36775 + 23000), Producer("Creature").PlayPosition)
        CollectionAssert.AreEquivalent({"Creature", "Auto fade in"}, mDriver.Started)
        Assert.IsFalse(Item("Love").IsPlaying)
        Assert.AreEqual(0, mDriver.Stopped.Count, String.Join(" ", mDriver.Stopped))
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub CrossFadeExample_MarkAfterCrossFadeTime_StateOfTheShow()
        CreateCrossFadeExample()
        SetMark("Love", 30)

        Play("Love")
        AdvanceTo(1000)

        Dim status = mDriver.Library.PlaybackStatus
        Assert.AreSame(Of Object)(Item("Creature"), status.ActiveMainProducer)
        Assert.AreSame(Of Object)(Item("Creature").NextAction, status.NextAction)
        Assert.AreEqual(1000, status.PlaylistTime, 0.001)
        Assert.AreEqual(TimeSpan.FromMilliseconds(36775 + 24000), Producer("Creature").PlayPosition)
    End Sub


    <TestMethod>
    Public Sub CrossFadeExample_MarkAfterCrossFadeTime_ReportedAsEnded()
        CreateCrossFadeExample()
        SetMark("Love", 30)

        Play("Love")

        CollectionAssert.AreEqual({"EndedBeforeMark Love 00:00:30"}, mLog.Commands)
    End Sub


    <TestMethod>
    Public Sub CrossFadeExample_MarkBeforeCrossFadeTime_ReportedOnce()
        CreateCrossFadeExample()
        SetMark("Love", 5)

        Play("Love")

        CollectionAssert.AreEqual({"StartedFromMark Love 00:00:05"}, mLog.Commands)
    End Sub


    <TestMethod>
    Public Sub CrossFadeExample_MarkBeforeCrossFadeTime_EffectCaughtUp()
        CreateCrossFadeExample()
        SetMark("Love", 5)

        Play("Love")

        CollectionAssert.AreEquivalent({"Love", "Fade"}, mDriver.Started)
        Assert.AreEqual(TimeSpan.FromSeconds(5), Effect("Fade").StartedAt)
    End Sub


    <TestMethod>
    Public Sub CrossFadeExample_MarkBeforeCrossFadeTime_CrossFadesInStep()
        CreateCrossFadeExample()
        SetMark("Love", 5)

        Play("Love")
        Assert.AreEqual("Creature@2000 Auto fade out@31228", Pending())
        AdvanceTo(1500)
        Assert.IsFalse(Item("Creature").IsPlaying)
        AdvanceTo(2500)

        Assert.IsTrue(Item("Creature").IsPlaying)
        Assert.AreEqual(TimeSpan.FromMilliseconds(36775), Producer("Creature").PlayPosition)
        Assert.IsTrue(Item("Love").IsPlaying)
        CollectionAssert.Contains(mDriver.Started, "Auto fade out")
    End Sub


    <TestMethod>
    Public Sub StartFromMark_BeforeEndCrossFade_InStepWithFile()
        CreatePlaylist("PA:60 PB:30-B5")
        Item("B").ExecutionType = ExecutionTypes.MainCrossFade
        SetMark("A", 20)

        Play("A")
        Assert.AreEqual("B@35000 Auto fade out@35000", Pending())
        AdvanceTo(35500)

        Assert.IsTrue(Item("B").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub StartFromMark_MarkInBeforeEndCrossFadeWindow_SuccessorCaughtUp()
        CreatePlaylist("PA:60 PB:30-B5")
        Item("B").ExecutionType = ExecutionTypes.MainCrossFade
        SetMark("A", 58)

        Play("A")

        Assert.IsTrue(Item("B").IsPlaying)
        Assert.AreEqual(TimeSpan.FromSeconds(3), Producer("B").PlayPosition)
        Assert.IsTrue(Item("A").IsPlaying)
        CollectionAssert.AreEquivalent({"A", "B", "Auto fade in", "Auto fade out"}, mDriver.Started)
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub StartFromMark_MarkInBeforeEndCrossFadeWindow_PreviousEndsWithFade()
        CreatePlaylist("PA:60 PB:30-B5")
        Item("B").ExecutionType = ExecutionTypes.MainCrossFade
        SetMark("A", 58)
        Play("A")

        AdvanceTo(2000)

        Assert.IsFalse(Item("A").IsPlaying)
        Assert.IsTrue(Item("B").IsPlaying)
    End Sub

#End Region


#Region " Utility "

    Private Sub CreatePlaylist(def As String)
        mList = TestPlaylistUtility.CreateCollection(def)
        mDriver = New TestPlaybackDriver(mList)
    End Sub


    ''' <summary>
    ''' "Love letters" with its "Fade effect", a parallel and the cross-fade into "Undiscovered creature", with the
    ''' values "All features example.tpl" had earlier: the cross-fade starts 7 s after the start of "Love letters".
    ''' </summary>
    Private Sub CreateCrossFadeExample()
        mList = TestPlaylistUtility.CreateCollection("PLove:208 EFade:1-S0 pChime:4 PCreature:182")
        Item("Fade").HasDuration = False

        With Producer("Love")
            .ExecutionType = ExecutionTypes.MainStopPrev
            .Duration = TimeSpan.FromMilliseconds(208065)
            .StopPosition = TimeSpan.FromMilliseconds(164837)
        End With

        ' The cross-fade sets its own delay type: the file's value comes after it, as when the playlist is loaded
        With Producer("Creature")
            .ExecutionType = ExecutionTypes.MainCrossFade
            .DelayType = DelayTypes.TimedFromStart
            .DelayReference = DelayReferences.LastProducer
            .DelayBefore = TimeSpan.FromSeconds(7)
            .Duration = TimeSpan.FromMilliseconds(182126)
            .StartPosition = TimeSpan.FromMilliseconds(36775)
            .StopPosition = TimeSpan.FromMilliseconds(19311)
        End With

        mDriver = New TestPlaybackDriver(mList)
    End Sub


    Private Function Item(name As String) As PlayerAction
        Return mList.Items.Single(Function(a) a.Name = name)
    End Function


    Private Function Producer(name As String) As TestPlayerProducer
        Return CType(Item(name), TestPlayerProducer)
    End Function


    ''' <summary>
    ''' Set the "play from here" mark of a producer [s].
    ''' </summary>
    Private Sub SetMark(name As String, seconds As Double)
        Producer(name).PlayFromPosition = TimeSpan.FromSeconds(seconds)
    End Sub


    Private Function Effect(name As String) As TestPlayerEffect
        Return CType(Item(name), TestPlayerEffect)
    End Function


    ''' <summary>
    ''' Start the item by hand as the selected one, the command that uses the mark.
    ''' </summary>
    Private Sub Play(name As String)
        Dim act = Item(name)

        If act.ExecutionType = ExecutionTypes.Parallel Then
            mDriver.Play(act, ExecutionTypes.Parallel, ManualStarts.PlaySelected)
        Else
            mDriver.Play(act, ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)
        End If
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
