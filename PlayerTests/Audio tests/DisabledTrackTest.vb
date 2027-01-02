Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' The rows that refer to a disabled or deleted track: out of play by their reference, or disabled for real; the real
''' library through <see cref="TestPlaybackDriver"/>.
''' </summary>
<TestClass>
<TestCategory("Playlist handling")>
Public Class DisabledTrackTest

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


#Region " Out of play by the reference "

    <TestMethod>
    Public Sub DisabledTrack_EffectRowsStartingWithIt_NotStarted()
        CreateEffectRowsPlaylist("PF:60 PL:20 EA-S EB-S PU:30", "A", "B")
        Item("L").IsEnabled = False
        mDriver.EditsDone()

        Play("F")
        AdvanceTo(5000)

        CollectionAssert.AreEqual({"F"}, mDriver.Started)
        Assert.AreEqual("", Pending())
    End Sub


    <TestMethod>
    Public Sub DisabledTrackEnabledAgain_EffectRowsBack()
        CreateEffectRowsPlaylist("PF:60 PL:20 EA EB PU:30", "A", "B")
        Item("L").IsEnabled = False
        mDriver.EditsDone()
        Item("L").IsEnabled = True
        mDriver.EditsDone()

        Assert.IsFalse(Item("A").IsDisabledByReference)
        CollectionAssert.AreEqual({Item("L")}, Effect("A").TargetList.ToList())

        Play("F")

        Assert.AreSame(Of Object)(Item("L"), Status.NextAction)
    End Sub


    <TestMethod>
    Public Sub DisabledTrack_ParallelsBelow_OutOfPlayOthersNumbered()
        CreatePlaylist("PF:60 PL:20 pX pY PU:30 pZ")
        Item("L").IsEnabled = False

        mList.ArrangeStructure()

        Assert.IsTrue(Item("X").IsDisabledByReference)
        Assert.IsTrue(Item("Y").IsDisabledByReference)
        Assert.IsFalse(Item("Z").IsDisabledByReference)
        Assert.AreEqual(0, Item("F").Parallels.Count)
        CollectionAssert.AreEqual({Item("Z")}, Item("U").Parallels.ToList())
        Assert.IsFalse(Item("X").HasParallelIndex)
        Assert.AreEqual(1, Item("Z").ParallelIndex)
    End Sub


    <TestMethod>
    Public Sub DisabledTrack_AfterEndChain_FollowsTrackAbove()
        CreatePlaylist("PA:10 PB:10 PC:5-E PD:5-E PU:30")
        Item("B").IsEnabled = False
        mDriver.EditsDone()

        Play("A")

        Assert.AreSame(Of Object)(Item("C"), Status.NextAction)

        AdvanceTo(10000)
        mDriver.ReachEnd(Producer("A"))
        AdvanceTo(12000)

        CollectionAssert.AreEqual({"A", "C"}, mDriver.Started)
        Assert.IsFalse(Item("C").IsDisabledByReference)
        Assert.IsFalse(Item("D").IsDisabledByReference)
    End Sub


    <TestMethod>
    Public Sub DisabledTrack_CrossFadeFollower_FadesFromTrackAbove()
        CreateEffectRowsPlaylist("PA:60 PB:20 PX:30-B5 EY pZ PU", "Y")
        Item("X").ExecutionType = ExecutionTypes.MainCrossFade
        mList.ArrangeStructure()
        Item("B").IsEnabled = False
        mDriver.EditsDone()

        Play("A")

        Assert.IsFalse(Item("X").IsDisabledByReference)
        Assert.IsFalse(Item("Y").IsDisabledByReference)
        Assert.IsFalse(Item("Z").IsDisabledByReference)
        Assert.AreSame(Of Object)(Item("X"), Status.NextAction)
        CollectionAssert.AreEqual({Item("X")}, Effect("Y").TargetList.ToList())
        CollectionAssert.AreEqual({Item("Z")}, Item("X").Parallels.ToList())
        Assert.AreEqual(1, Item("Z").ParallelIndex)

        AdvanceTo(50000)

        Assert.AreEqual(1, Producer("A").GeneratedEffects.Count)

        AdvanceTo(56000)

        Assert.IsTrue(Item("X").IsPlaying)
        Assert.IsTrue(Item("A").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub DisabledTrack_CueBelow_FollowsTrackAbove()
        mList = TestPlaylistUtility.CreateCollection("PF:60 PL:20 PU:30")
        mList.Items.Insert(2, New TestPlayerCue With {
            .Name = "T", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.TimedFromStart,
            .DelayReference = DelayReferences.LastProducer, .DelayBefore = TimeSpan.FromSeconds(2)
        })
        mDriver = New TestPlaybackDriver(mList)
        Item("L").IsEnabled = False
        mDriver.EditsDone()

        Assert.IsFalse(Item("T").IsDisabledByReference)
        Assert.AreSame(Of Object)(Item("F"), Item("T").ReferenceAction)

        Play("F")
        AdvanceTo(3000)

        CollectionAssert.AreEqual({"F", "T"}, mDriver.Started)
    End Sub


    <TestMethod>
    Public Sub DisabledTrack_TrackStartingFromIt_KeepsItsEffectRowsAndParallels()
        CreateEffectRowsPlaylist("PF:60 PL:20 PU:30-S2 EA pZ", "A")
        Item("L").IsEnabled = False

        mList.ArrangeStructure()

        Assert.IsFalse(Item("U").IsDisabledByReference)
        Assert.IsFalse(Item("A").IsDisabledByReference)
        Assert.IsFalse(Item("Z").IsDisabledByReference)
        Assert.AreSame(Of Object)(Item("F"), Item("U").ReferenceAction)
        CollectionAssert.AreEqual({Item("U")}, Effect("A").TargetList.ToList())
        CollectionAssert.AreEqual({Item("Z")}, Item("U").Parallels.ToList())
        Assert.AreEqual(1, Item("Z").ParallelIndex)
    End Sub


    <TestMethod>
    Public Sub DisabledParallelTrack_ParallelsChainedToIt_OutOfPlay()
        CreatePlaylist("PF:60 pR:10 pD:10-E pK:10-E pM")
        Item("R").IsEnabled = False

        mList.ArrangeStructure()

        Assert.IsTrue(Item("D").IsDisabledByReference)
        Assert.IsTrue(Item("K").IsDisabledByReference)
        Assert.IsFalse(Item("M").IsDisabledByReference)
        Assert.IsFalse(Item("F").IsDisabledByReference)
        CollectionAssert.AreEqual({Item("M")}, Item("F").Parallels.ToList())
        Assert.AreEqual(1, Item("M").ParallelIndex)
    End Sub


    <TestMethod>
    Public Sub DisabledParallelTrack_EffectsOnCutParallels_OutOfPlay()
        CreatePlaylist("PF:60 pR:10 pD:10-E eY pM eW")
        Effect("Y").EffectTargetParallel = EffectTargets.Last
        Effect("W").EffectTargetParallel = EffectTargets.Last
        Item("R").IsEnabled = False

        mList.ArrangeStructure()

        Assert.IsTrue(Item("D").IsDisabledByReference)
        Assert.IsTrue(Item("Y").IsDisabledByReference)
        Assert.IsFalse(Item("M").IsDisabledByReference)
        Assert.IsFalse(Item("W").IsDisabledByReference)
        CollectionAssert.AreEqual({Item("M")}, Effect("W").TargetList.ToList())
        Assert.AreEqual(0, Effect("Y").TargetList.Count)
    End Sub


    <TestMethod>
    Public Sub DisabledTrack_EffectOnWholeLine_OutOfPlayNotOnTrackAbove()
        CreatePlaylist("PF:60 PL:20 EA PU:30")
        Effect("A").HasDuration = False
        Effect("A").EffectTargetMain = EffectTargets.All
        Item("L").IsEnabled = False

        mList.ArrangeStructure()

        Assert.IsTrue(Item("A").IsDisabledByReference)
        Assert.AreEqual(0, Effect("A").TargetList.Count)
        Assert.AreEqual(0, Producer("F").Effects.Count)
    End Sub


    <TestMethod>
    Public Sub DisabledTrack_ManualTrackBelow_StaysInPlay()
        CreatePlaylist("PF:60 PL:20 PU:30")
        Item("L").IsEnabled = False

        mList.ArrangeStructure()

        Assert.IsFalse(Item("U").IsDisabledByReference)
        Assert.AreSame(Of Object)(Item("U"), Item("F").NextAction)
    End Sub


    <TestMethod>
    Public Sub DisabledTrack_PlaylistClockParallelBelow_OutOfPlay()
        CreatePlaylist("PF:60 PL:20 pK:5-p25")
        Item("L").IsEnabled = False
        mDriver.EditsDone()

        Play("F")
        AdvanceTo(30000)

        Assert.IsFalse(Item("K").IsPlaying)
        Assert.IsTrue(Item("K").IsDisabledByReference)
    End Sub


    <TestMethod>
    Public Sub DisabledEffectRow_RowStartingFromIt_FollowsRowAbove()
        CreatePlaylist("PF:60 EA EB-s2")
        Item("A").IsEnabled = False

        mList.ArrangeStructure()

        Assert.IsFalse(Item("B").IsDisabledByReference)
        Assert.AreSame(Of Object)(Item("F"), Item("B").ReferenceAction)
    End Sub


    <TestMethod>
    Public Sub DisabledByReference_StartedByHand_Plays()
        CreatePlaylist("PF:60 PL:20 pX:10-E PU")
        Item("L").IsEnabled = False
        mDriver.EditsDone()
        Play("F")

        Assert.IsTrue(Item("X").IsDisabledByReference)

        mDriver.Play(Item("X"), ExecutionTypes.Parallel, ManualStarts.PlaySelected)

        Assert.IsTrue(Item("X").IsPlaying)
    End Sub


    <TestMethod>
    Public Sub DisabledFirstTrack_ParallelsBelow_NotGlobal()
        CreatePlaylist("pG PL:20 pX PU:30")
        Item("L").IsEnabled = False

        mList.ArrangeStructure()

        CollectionAssert.AreEqual({"G"}, mList.GlobalParallelList.Select(Function(a) a.Name).ToList())
        Assert.IsTrue(Item("X").IsDisabledByReference)
    End Sub


    <TestMethod>
    Public Sub ActionValues_DisabledByReference_NotEnabled()
        Dim act As New TestPlayerProducer With {.Name = "A", .IsDisabledByReference = True}

        Assert.IsFalse(ActionValues.Take(act).IsEnabled)
        Assert.IsTrue(act.IsEnabled)
    End Sub

#End Region


#Region " Deleted tracks "

    <TestMethod>
    Public Sub DeletedTrack_NothingReferring_NoMessage()
        CreatePlaylist("PF PL PU")

        Dim disabled = mList.Delete({Item("L")})

        Assert.AreEqual(0, disabled.Count)
        Assert.AreEqual(0, mLog.Informations.Count)
        Assert.AreEqual("F U", String.Join(" ", mList.Items.Select(Function(a) a.Name)))
    End Sub


    <TestMethod>
    Public Sub DeletedTwoTracks_OneMessage()
        CreateEffectRowsPlaylist("PF PL EA PM EB PU", "A", "B")

        mList.Delete({Item("L"), Item("M")})

        Assert.IsFalse(Item("A").IsEnabled)
        Assert.IsFalse(Item("B").IsEnabled)
        CollectionAssert.AreEqual({"Disabled 2 rows that referred to the deleted tracks."}, mLog.Informations)
    End Sub


    <TestMethod>
    Public Sub DeletedTrack_OneRow_SingularMessage()
        CreateEffectRowsPlaylist("PF PL EA PU", "A")

        mList.Delete({Item("L")})

        CollectionAssert.AreEqual({"Disabled 1 row that referred to 'L'."}, mLog.Informations)
    End Sub


    <TestMethod>
    Public Sub DeletedTrackAlreadyDisabled_ReferringRowsDisabledForReal()
        CreateEffectRowsPlaylist("PF PL EA PU", "A")
        Item("L").IsEnabled = False
        mList.ArrangeStructure()

        mList.Delete({Item("L")})

        Assert.IsFalse(Item("A").IsEnabled)
        Assert.IsFalse(Item("A").IsDisabledByReference)
    End Sub


    <TestMethod>
    Public Sub DeletedTrack_RowsOfAnotherDisabledTrack_StayEnabled()
        CreateEffectRowsPlaylist("PF PL EA PD EB PU", "A", "B")
        Item("D").IsEnabled = False
        mList.ArrangeStructure()

        mList.Delete({Item("L")})

        Assert.IsFalse(Item("A").IsEnabled)
        Assert.IsTrue(Item("B").IsEnabled)
        Assert.IsTrue(Item("B").IsDisabledByReference)
    End Sub


    <TestMethod>
    Public Sub DeletedTrack_TrackBelowStartingFromIt_StaysEnabled()
        CreateEffectRowsPlaylist("PF PL PU:30-E EA", "A")

        Dim disabled = mList.Delete({Item("L")})

        Assert.AreEqual(0, disabled.Count)
        Assert.IsTrue(Item("U").IsEnabled)
        Assert.IsTrue(Item("A").IsEnabled)
        Assert.AreEqual(0, mLog.Informations.Count)
        Assert.AreSame(Of Object)(Item("F"), Item("U").ReferenceAction)
    End Sub


    <TestMethod>
    Public Sub MovedTrack_NothingDisabled()
        CreateEffectRowsPlaylist("PF PL EA PU", "A")
        Dim moved = Item("L")

        mList.Items.RemoveAt(1)
        mList.Items.Insert(3, moved)

        Assert.IsTrue(Item("A").IsEnabled)
        Assert.AreEqual(0, mLog.Informations.Count)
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
