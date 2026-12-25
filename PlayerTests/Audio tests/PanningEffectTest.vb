Imports System.ComponentModel
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' The panning effect on its targets: the curves, the operations, the modes, start and stop, and its playback through
''' the real library.
''' </summary>
<TestClass>
<TestCategory("Panning effect")>
Public Class PanningEffectTest

#Region " Fields "

    Private mList As PlayerActionCollection


    Private mDriver As TestPlaybackDriver


    Private mPan As PlayerActionPanningAutomation

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Initialize()
        InterfaceMapper.SetInstance(Of IEffectDurationConfiguration)(New TestEffectDurationConfiguration())
        InterfaceMapper.SetInstance(Of IEffectGenerator)(New EffectGenerator())
        InterfaceMapper.SetInstance(Of ILogger)(New LoggerConfiguration().CreateLogger())
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())

        Dim timeService As New TestTimeService()
        InterfaceMapper.SetInstance(Of ITimeService)(timeService)
        TestTimeService.CurrentTime = timeService.GetTime(2019, 10, 5, 12, 0, 0)
    End Sub

#End Region


#Region " Curves and operations "

    <TestMethod>
    Public Sub PanningEffect_Assign_CurveValue()
        Dim target = CreateTarget()
        Dim pan = CreatePan(target, Pt(0, -1), Pt(1000, 1))
        Start(pan)

        Tick(target, pan, 250)

        Assert.AreEqual(-0.5, target.LastEffectivePosition.Value.X, 0.0001)
        Assert.AreEqual(-0.5, pan.EffectivePosition.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_AssignTarget_OwnPositionIgnored()
        Dim target = CreateTarget()
        target.OwnPosition = New SoundPosition(0.5)
        Dim pan = CreatePan(target, Pt(0, -0.5F))
        Start(pan)

        Tick(target, pan, 100)

        Assert.AreEqual(-0.5, target.LastEffectivePosition.Value.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_Multiply_AddedToOwnPosition()
        Dim target = CreateTarget()
        target.OwnPosition = New SoundPosition(0.5)
        Dim pan = CreatePan(target, Pt(0, 0.25F))
        pan.OperationType = EffectOperationTypes.Multiply
        Start(pan)

        Tick(target, pan, 100)

        Assert.AreEqual(0.75, target.LastEffectivePosition.Value.X, 0.0001)

        Tick(target, pan, 200)

        Assert.AreEqual(0.75, target.LastEffectivePosition.Value.X, 0.0001)
    End Sub


    <TestMethod>
    <DataRow(0.8, 0.5F, 1.3)>
    <DataRow(-0.8, -0.5F, -1.3)>
    Public Sub PanningEffect_OffsetBeyondRange_NotClamped(ownX As Double, curveY As Single, expected As Double)
        Dim target = CreateTarget()
        target.OwnPosition = New SoundPosition(ownX)
        Dim pan = CreatePan(target, Pt(0, curveY))
        pan.OperationType = EffectOperationTypes.Multiply
        Start(pan)

        Tick(target, pan, 100)

        Assert.AreEqual(expected, target.LastEffectivePosition.Value.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_Bypass_OwnPosition()
        Dim target = CreateTarget()
        Dim pan = CreatePan(target, Pt(0, -0.5F))
        pan.OperationType = EffectOperationTypes.Bypass
        Start(pan)

        Tick(target, pan, 100)

        Assert.IsFalse(target.LastEffectivePosition.HasValue)
        Assert.IsTrue(target.EffectivePositionCount > 0)
    End Sub

#End Region


#Region " Stop and end "

    <TestMethod>
    Public Sub PanningEffect_Stopped_TargetBackToOwn()
        Dim target = CreateTarget()
        Dim pan = CreatePan(target, Pt(0, -1), Pt(1000, 1))
        Start(pan)
        Tick(target, pan, 250)
        Assert.IsTrue(target.LastEffectivePosition.HasValue)

        pan.Stop(False)

        Assert.IsFalse(target.LastEffectivePosition.HasValue)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_Paused_TargetKeepsPosition()
        Dim target = CreateTarget()
        Dim pan = CreatePan(target, Pt(0, -1), Pt(1000, 1))
        Start(pan)
        Tick(target, pan, 250)

        pan.Stop(True)

        Assert.AreEqual(-0.5, target.LastEffectivePosition.Value.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_PastCurveEnd_HoldsLastValue()
        Dim target = CreateTarget()
        Dim pan = CreatePan(target, Pt(0, -1), Pt(1000, 1))
        pan.HasDuration = False
        Start(pan)

        Tick(target, pan, 5000)

        Assert.AreEqual(1.0, target.LastEffectivePosition.Value.X, 0.0001)
        Assert.IsTrue(pan.IsPlaying)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_StopAfterReached_TargetEndsAndOwn()
        Dim target = CreateTarget()
        Dim pan = CreatePan(target, Pt(0, -1), Pt(1000, 1))
        pan.HasDuration = True
        pan.Duration = TimeSpan.FromMilliseconds(1000)
        Start(pan)

        Tick(target, pan, 1000)

        Assert.IsFalse(target.IsPlaying)
        Assert.IsFalse(pan.IsPlaying)
    End Sub

#End Region


#Region " Start along the curve "

    <TestMethod>
    Public Sub PanningEffect_PrepareStartAt_StartsAlongItsCurve()
        Dim target = CreatePlayingTarget(20)
        Dim pan = CreatePan(target, Pt(0, -1), Pt(10000, 1))

        pan.PrepareStartAt(TimeSpan.FromSeconds(5))
        pan.Start()

        Assert.AreEqual(TimeSpan.FromSeconds(5), pan.PlayPosition)
        Assert.AreEqual(0.0, target.LastEffectivePosition.Value.X, 0.0001)

        Tick(target, pan, 21000)

        Assert.AreEqual(TimeSpan.FromSeconds(6), pan.PlayPosition)
        Assert.AreEqual(0.2, target.LastEffectivePosition.Value.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_StartAfterStartAlongItsCurve_StartsAtBeginning()
        Dim target = CreatePlayingTarget(20)
        Dim pan = CreatePan(target, Pt(0, -1), Pt(10000, 1))
        pan.PrepareStartAt(TimeSpan.FromSeconds(5))
        pan.Start()
        pan.Stop(False)

        pan.PrepareStart()
        pan.Start()

        Assert.AreEqual(TimeSpan.Zero, pan.PlayPosition)
        Assert.AreEqual(-1.0, target.LastEffectivePosition.Value.X, 0.0001)
    End Sub

#End Region


#Region " Modes "

    <TestMethod>
    Public Sub PanningEffect_OtherModeTarget_NotMoved()
        Dim target = CreateTarget()
        target.PositionMode = PositionAutomationModes.Coordinates
        Dim pan = CreatePan(target, Pt(0, -0.5F))
        Start(pan)

        Tick(target, pan, 100)

        Assert.AreEqual(0, target.EffectivePositionCount)
        Assert.IsTrue(pan.HasUnaffectedTargets)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_FixedTarget_NotMoved()
        Dim target = CreateTarget()
        target.PositionMode = Nothing
        Dim pan = CreatePan(target, Pt(0, -0.5F))
        Start(pan)

        Tick(target, pan, 100)

        Assert.AreEqual(0, target.EffectivePositionCount)
        Assert.IsTrue(pan.HasUnaffectedTargets)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_SameModeTarget_NoUnaffectedTargets()
        Dim target = CreateTarget()
        Dim pan = CreatePan(target, Pt(0, -0.5F))

        Assert.IsFalse(pan.HasUnaffectedTargets)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_Coordinates_ThreeAxes()
        Dim target = CreateTarget()
        target.PositionMode = PositionAutomationModes.Coordinates
        target.OwnPosition = New SoundPosition(0.1, 0.2, 0.3)
        Dim pan = CreatePan(target, Pt(0, -1), Pt(1000, 1))
        pan.PositionMode = PositionAutomationModes.Coordinates
        pan.YPointList.Add(Pt(0, 0.5F))
        Start(pan)

        Tick(target, pan, 250)

        Assert.AreEqual(-0.5, target.LastEffectivePosition.Value.X, 0.0001)
        Assert.AreEqual(0.5, target.LastEffectivePosition.Value.Y, 0.0001)
        Assert.AreEqual(0.3, target.LastEffectivePosition.Value.Z, 0.0001)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_BalanceMode_YAndZCurvesIgnored()
        Dim target = CreateTarget()
        target.OwnPosition = New SoundPosition(0, 0.2, 0.3)
        Dim pan = CreatePan(target, Pt(0, -0.5F))
        pan.YPointList.Add(Pt(0, 1))
        pan.ZPointList.Add(Pt(0, 1))
        Start(pan)

        Tick(target, pan, 100)

        Assert.AreEqual(0.2, target.LastEffectivePosition.Value.Y, 0.0001)
        Assert.AreEqual(0.3, target.LastEffectivePosition.Value.Z, 0.0001)
        Assert.AreEqual(0.0, pan.EffectivePosition.Y, 0.0001)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_ModeSwitchedWhilePlaying_OldTargetsBackToOwn()
        Dim target = CreateTarget()
        Dim pan = CreatePan(target, Pt(0, -0.5F))
        Start(pan)
        Tick(target, pan, 100)
        Assert.IsTrue(target.LastEffectivePosition.HasValue)

        pan.PositionMode = PositionAutomationModes.Coordinates

        Assert.IsFalse(target.LastEffectivePosition.HasValue)
        Assert.IsTrue(pan.HasUnaffectedTargets)
    End Sub

#End Region


#Region " Model "

    <TestMethod>
    Public Sub PanningEffect_RelativeVolume_PointsUnchanged()
        Dim pan = CreatePan(Nothing, Pt(0, 0.25F), Pt(1000, 0.75F))
        Dim sel As New PlayerActionComment()

        Dim up As New RelativeVolume(sel, New PlayerAction() {sel, pan})
        up.StepUp(0.05F)
        Dim down As New RelativeVolume(sel, New PlayerAction() {sel, pan})
        down.StepDown(0.05F)

        Assert.AreEqual(0.25F, pan.AutomationPointList(0).Y)
        Assert.AreEqual(0.75F, pan.AutomationPointList(1).Y)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_CreateDefault_LeftToRight()
        Dim pan = PlayerActionPanningAutomation.CreateDefault(TimeSpan.FromSeconds(4))

        Assert.AreEqual("Pan left to right", pan.Name)
        Assert.AreEqual(EffectOperationTypes.Assign, pan.OperationType)
        Assert.AreEqual(PositionAutomationModes.Balance, pan.PositionMode)
        Assert.AreEqual(ExecutionTypes.MainContinuePrev, pan.ExecutionType)
        Assert.IsFalse(pan.HasDuration)
        Assert.AreEqual(TimeSpan.FromSeconds(4), pan.Duration)
        Assert.AreEqual(2, pan.AutomationPointList.Count)
        Assert.AreEqual(0.0, pan.AutomationPointList(0).X)
        Assert.AreEqual(-1.0F, pan.AutomationPointList(0).Y)
        Assert.AreEqual(4000.0, pan.AutomationPointList(1).X)
        Assert.AreEqual(1.0F, pan.AutomationPointList(1).Y)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_PointBelowMinusOne_Clamped()
        Dim pan As New PlayerActionPanningAutomation()
        Dim volume As New PlayerActionEffect()

        pan.AutomationPointList.Add(New AutomationPoint(0, -2))
        pan.AutomationPointList.Add(New AutomationPoint(1000, 2))
        volume.AutomationPointList.Add(New AutomationPoint(0, -0.5F))

        Assert.AreEqual(-1.0F, pan.AutomationPointList(0).Y)
        Assert.AreEqual(1.0F, pan.AutomationPointList(1).Y)
        Assert.AreEqual(0.0F, volume.AutomationPointList(0).Y)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_CreateDefault_ConfiguredDuration()
        Dim pan = PlayerActionPanningAutomation.CreateDefault()

        Assert.AreEqual(TimeSpan.FromSeconds(1), pan.Duration)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_TargetListChanged_HasUnaffectedTargetsNotified()
        Dim pan As New PlayerActionPanningAutomation()
        Dim names As New List(Of String)()
        AddHandler pan.PropertyChanged, Sub(sender As Object, args As PropertyChangedEventArgs) names.Add(args.PropertyName)

        pan.TargetList.Add(CreateTarget())

        CollectionAssert.Contains(names, "HasUnaffectedTargets")
    End Sub

#End Region


#Region " Playback through the library "

    <TestMethod>
    Public Sub PanningEffect_ResumeHalfDone_GoesOn()
        CreatePlaylist("PA:300")
        Play("A")
        AdvanceTo(6000)
        AdvanceTo(7000)
        Assert.AreEqual(0.0, mPan.EffectivePosition.X, 0.0001)

        mDriver.PauseAll()
        mDriver.Tick(100)
        mDriver.ResumeMain()

        Assert.AreEqual(TimeSpan.FromSeconds(1), mPan.PlayPosition)
        Assert.AreEqual(0.0, mPan.EffectivePosition.X, 0.0001)

        AdvanceTo(7500)

        Assert.AreEqual(TimeSpan.FromSeconds(1.5), mPan.PlayPosition)
        Assert.AreEqual(0.5, mPan.EffectivePosition.X, 0.0001)
        Assert.AreEqual(0.5, Producer("A").LastEffectivePosition.Value.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub PanningEffect_ResumeFinished_StaysAtLastValue()
        CreatePlaylist("PA:300")
        Play("A")
        AdvanceTo(6000)
        AdvanceTo(60000)
        Assert.AreEqual(1.0, mPan.EffectivePosition.X, 0.0001)

        mDriver.PauseAll()
        mDriver.Tick(100)
        mDriver.ResumeMain()

        Assert.AreEqual(TimeSpan.FromSeconds(54), mPan.PlayPosition)
        Assert.AreEqual(1.0, mPan.EffectivePosition.X, 0.0001)

        AdvanceTo(61000)

        Assert.AreEqual(1.0, mPan.EffectivePosition.X, 0.0001)
    End Sub

#End Region


#Region " Utility "

    Private Shared Function Pt(timeMs As Double, y As Single) As AutomationPoint
        Return New AutomationPoint(timeMs, y)
    End Function


    ''' <summary>
    ''' A balance effect on the target (when given) with the points as the balance curve, not started.
    ''' </summary>
    Private Shared Function CreatePan(target As ISoundProducer, ParamArray points() As AutomationPoint) As PlayerActionPanningAutomation
        Dim pan As New PlayerActionPanningAutomation() With {.Name = "Pan"}

        For Each point In points
            pan.AutomationPointList.Add(point)
        Next

        If target IsNot Nothing Then
            pan.TargetList.Add(target)
        End If

        Return pan
    End Function


    Private Shared Sub Start(pan As PlayerActionPanningAutomation)
        pan.PrepareStart()
        pan.Start()
    End Sub


    ''' <summary>
    ''' The target plays on to the given position [ms], the effect sees it.
    ''' </summary>
    Private Shared Sub Tick(target As TestPlayerProducer, pan As PlayerActionPanningAutomation, positionMs As Double)
        target.Progress(TimeSpan.FromMilliseconds(positionMs))
        pan.UpdatePlayPosition()
    End Sub


    Private Shared Function CreateTarget() As TestPlayerProducer
        Dim target As New TestPlayerProducer With {
            .Name = "A", .HasDuration = True, .Duration = TimeSpan.FromSeconds(60)
        }
        target.PrepareStart()
        target.Start()
        Return target
    End Function


    ''' <summary>
    ''' A playing producer at the given play position [s].
    ''' </summary>
    Private Shared Function CreatePlayingTarget(positionSec As Double) As TestPlayerProducer
        Dim target As New TestPlayerProducer() With {
            .Name = "Rain", .HasDuration = True, .Duration = TimeSpan.FromSeconds(60)
        }

        target.PrepareStartAt(TimeSpan.FromSeconds(positionSec))
        Return target
    End Function


    Private Sub CreatePlaylist(def As String)
        mList = TestPlaylistUtility.CreateCollection(def)
        AddPan()
        mDriver = New TestPlaybackDriver(mList)
    End Sub


    Private Function Item(name As String) As PlayerAction
        Return mList.Items.Single(Function(a) a.Name = name)
    End Function


    Private Function Producer(name As String) As TestPlayerProducer
        Return CType(Item(name), TestPlayerProducer)
    End Function


    Private Sub Play(name As String)
        mDriver.Play(Item(name), ExecutionTypes.MainContinuePrev)
    End Sub


    Private Sub AdvanceTo(playlistTime As Double)
        mDriver.AdvanceTo(playlistTime)
    End Sub


    ''' <summary>
    ''' A pan from the left to the right over two seconds, five seconds after the start of the last producer.
    ''' </summary>
    Private Function CreatePanEffect() As PlayerActionPanningAutomation
        Dim pan = CreatePan(Nothing, Pt(0, -1), Pt(2000, 1))
        pan.ExecutionType = ExecutionTypes.MainContinuePrev
        pan.DelayType = DelayTypes.TimedFromStart
        pan.DelayReference = DelayReferences.LastProducer
        pan.DelayBefore = TimeSpan.FromSeconds(5)
        pan.HasDuration = False
        Return pan
    End Function


    ''' <summary>
    ''' Add the pan to the list, and the producer "A" as its target. Call before the driver is created.
    ''' </summary>
    Private Sub AddPan()
        mPan = CreatePanEffect()
        mList.Items.Add(mPan)
        mPan.TargetList.Add(Producer("A"))
    End Sub

#End Region

End Class
