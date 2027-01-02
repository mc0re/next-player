Imports System.Threading.Tasks
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' The library reads no value of a playlist item on its worker: the UI thread takes a snapshot and the library
''' reads that.
''' </summary>
''' <remarks>
''' The items of <see cref="TestAction"/> record a read of the values the UI thread owns from another thread.
''' The library calls run on a pool thread, the snapshots and the edits on the test thread.
''' </remarks>
<TestClass>
<TestCategory("Audio library notifications")>
Public Class PlaybackSnapshotThreadTest

#Region " Fields "

    Private mLog As TestMessageLog


    Private mLib As AudioPlaybackLibrary


    Private mList As List(Of IPlayerAction)


    ''' <summary>
    ''' Every item of the playlist as created, also those an edit deletes later.
    ''' </summary>
    Private mGuarded As List(Of TestAction)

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


#Region " Tests "

    <TestMethod>
    Public Sub Guard_ReadOnOtherThread_Recorded()
        CreatePlaylist("PA PB-S2")

        OnWorker(
            Sub()
                Dim unused = mList(1).ReferenceAction
            End Sub)

        StringAssert.Contains(Violations(), "B.ReferenceAction")
    End Sub


    <TestMethod>
    Public Sub Playback_EveryOperation_NoItemValueReadOnWorker()
        CreatePlaylist("PA PB-S2 pC-E1 PD")
        OnWorker(Function() mLib.Play(mList(0), ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext, Nothing))
        TestTimeService.CurrentTime += 3000
        OnWorker(Function() mLib.AdvancePlaylistTime(3000).Actions)
        Edit(Sub() mList(1).DelayBefore = TimeSpan.FromSeconds(5))
        OnWorker(Function() mLib.PauseAll())
        OnWorker(Function() mLib.ResumeAll())
        Dim seeked = CType(mList(0), ISoundProducer)
        Dim position = seeked.PlayPosition
        OnWorker(Sub() mLib.RecalculateNotifications(seeked, position))
        OnWorker(Function() mLib.NotifyEndReached(CType(mList(0), ISoundProducer)))
        OnWorker(Function() mLib.Play(mList(3), ExecutionTypes.MainContinuePrev, ManualStarts.PlaySelected, Nothing))
        Edit(Sub() mList.RemoveAt(2))
        OnWorker(Function() mLib.Reset())

        Assert.AreEqual("", Violations())
    End Sub


    <TestMethod>
    Public Sub Restart_ItemDeletedBeforeCommand_NoItemValueReadOnWorker()
        CreatePlaylist("PA PB")
        OnWorker(Function() mLib.Play(mList(0), ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext, Nothing))
        Dim deleted = mList(0)
        Edit(Sub() mList.RemoveAt(0))
        OnWorker(Function() mLib.Play(deleted, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext, Nothing))

        Assert.AreEqual("", Violations())
        Assert.IsTrue(mList(0).IsPlaying)
    End Sub


    <TestMethod>
    Public Sub CrossFade_GeneratedFades_SetOnOwnerThread()
        CreatePlaylist("PA PB-S2")
        Edit(Sub() CType(mList(1), TestAction).ExecutionType = ExecutionTypes.MainCrossFade)
        OnWorker(Function() mLib.Play(mList(0), ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext, Nothing))
        TestTimeService.CurrentTime += 3000
        OnWorker(Function() mLib.AdvancePlaylistTime(3000).Actions)
        Dim generated = CType(mList(0), ISoundProducer).GeneratedEffects.Count
        OnWorker(Function() mLib.Reset())

        Assert.AreEqual("", Violations())
        Assert.AreEqual(1, generated)
        Assert.AreEqual(0, CType(mList(0), ISoundProducer).GeneratedEffects.Count)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Create the playlist, guard its items for the test thread and give the library a snapshot on the worker.
    ''' </summary>
    Private Sub CreatePlaylist(def As String)
        mList = TestPlaylistUtility.CreatePlaylist(def)
        PlaylistStructureLibrary.ArrangeStructure(mList)

        mGuarded = mList.Cast(Of TestAction)().ToList()

        For Each a In mGuarded
            a.Guard()
        Next

        Dim snapshot = PlaylistSnapshot.Take(mList)
        OnWorker(Function() mLib.SetPlaylist(snapshot))
    End Sub


    ''' <summary>
    ''' Run the library call on a pool thread, then apply the actions on the test thread, as the audio manager does.
    ''' </summary>
    Private Function OnWorker(operation As Func(Of AudioActions)) As AudioActions
        Dim actions = Task.Run(operation).Result

        For Each pair In actions.GeneratedEffects
            pair.Key.GeneratedEffects = pair.Value
        Next

        For Each pair In actions.CannotStart
            pair.Key.ReportCannotStart(pair.Value)
        Next

        For Each act In actions.Pausing
            act.Stop(True)
        Next

        For Each act In actions.Stopping
            act.Stop(False)
        Next

        For Each act In actions.StartingProducers
            act.PrepareStart()
            act.Start()
        Next

        For Each act In actions.StartingNonProducers
            act.PrepareStart()
            act.Start()
        Next

        For Each act In actions.Resuming
            act.Start()
        Next

        Return actions
    End Function


    Private Sub OnWorker(operation As Action)
        Task.Run(operation).Wait()
    End Sub


    ''' <summary>
    ''' Change the list on the test thread and give the library a snapshot of the result on the worker.
    ''' </summary>
    Private Sub Edit(change As Action)
        change()
        PlaylistStructureLibrary.ArrangeStructure(mList)
        Dim snapshot = PlaylistSnapshot.Take(mList)
        OnWorker(Function() mLib.PlaylistChanged(snapshot))
    End Sub


    Private Function Violations() As String
        Return String.Join("; ", mGuarded.SelectMany(Function(a) a.Violations))
    End Function

#End Region

End Class
