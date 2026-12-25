Imports AudioChannelLibrary
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' The relative volume commands: one step between the selected action and all the other actions.
''' </summary>
<TestClass>
<TestCategory("Relative volume")>
Public Class RelativeVolumeTest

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

        InterfaceMapper.SetInstance(Of IAudioPlayer)(New TestAudioPlayer())
        InterfaceMapper.SetInstance(Of IAudioChannelStorage)(New TestAudioChannelStorage())
    End Sub

#End Region


#Region " Relative up "

    <TestMethod>
    Public Sub RelativeVolume_UpBelowMaximum_OnlySelectedRaised()
        Dim sel = CreateFile(0.5F)
        Dim other1 = CreateFile(0.8F)
        Dim other2 = CreateFile(0.3F)

        Dim relative = StepUp(sel, other1, other2)

        Assert.AreEqual(0.525F, sel.Volume, 0.00001F)
        Assert.AreEqual(0.8F, other1.Volume)
        Assert.AreEqual(0.3F, other2.Volume)
        Assert.AreEqual(1.0, relative.OthersFactor)
        Assert.AreEqual(1.05, relative.SelectedFactor, 0.000001)
    End Sub


    <TestMethod>
    Public Sub RelativeVolume_UpAtMaximum_OthersLowered()
        Dim sel = CreateFile(1.0F)
        Dim other1 = CreateFile(0.8F)
        Dim other2 = CreateFile(0.3F)

        Dim relative = StepUp(sel, other1, other2)

        Assert.AreEqual(1.0F, sel.Volume, 0.00001F)
        Assert.AreEqual(0.7619F, other1.Volume, 0.00001F)
        Assert.AreEqual(0.2857F, other2.Volume, 0.00001F)
        Assert.AreEqual(1.0, relative.SelectedFactor)
    End Sub


    <TestMethod>
    Public Sub RelativeVolume_UpSplit_RatiosExact()
        Dim sel = CreateFile(0.98F)
        Dim other1 = CreateFile(0.8F)
        Dim other2 = CreateFile(0.4F)

        StepUp(sel, other1, other2)

        Assert.AreEqual(1.0F, sel.Volume, 0.00001F)
        Assert.AreEqual(0.7775F, other1.Volume, 0.00001F)
        Assert.AreEqual(0.3887F, other2.Volume, 0.00001F)
        Assert.AreEqual(1.05, (1 / other1.Volume) / (0.98 / 0.8), 0.0002)
        Assert.AreEqual(2.0, other1.Volume / other2.Volume, 0.0005)
    End Sub


    <TestMethod>
    Public Sub RelativeVolume_LowVolumeUp_Raised()
        Dim sel = CreateFile(0.1F)
        Dim other = CreateFile(0.8F)

        StepUp(sel, other)

        Assert.AreEqual(0.105F, sel.Volume, 0.00001F)
    End Sub

#End Region


#Region " Relative down "

    <TestMethod>
    Public Sub RelativeVolume_DownBelowMaximum_OthersRaised()
        Dim sel = CreateFile(0.5F)
        Dim other1 = CreateFile(0.8F)
        Dim other2 = CreateFile(0.3F)

        Dim relative = StepDown(sel, other1, other2)

        Assert.AreEqual(0.5F, sel.Volume)
        Assert.AreEqual(0.84F, other1.Volume, 0.00001F)
        Assert.AreEqual(0.315F, other2.Volume, 0.00001F)
        Assert.AreEqual(1.0, relative.SelectedFactor)
    End Sub


    <TestMethod>
    Public Sub RelativeVolume_DownOtherAtMaximum_SelectedLowered()
        Dim sel = CreateFile(0.5F)
        Dim other1 = CreateFile(1.0F)
        Dim other2 = CreateFile(0.3F)

        Dim relative = StepDown(sel, other1, other2)

        Assert.AreEqual(1.0F, other1.Volume)
        Assert.AreEqual(0.3F, other2.Volume)
        Assert.AreEqual(0.4762F, sel.Volume, 0.00001F)
        Assert.AreEqual(1.0, relative.OthersFactor)
    End Sub


    <TestMethod>
    Public Sub RelativeVolume_DownSplit_RatiosExact()
        Dim sel = CreateFile(0.5F)
        Dim other1 = CreateFile(0.98F)
        Dim other2 = CreateFile(0.49F)

        StepDown(sel, other1, other2)

        Assert.AreEqual(1.0F, other1.Volume, 0.00001F)
        Assert.AreEqual(0.5F, other2.Volume, 0.00001F)
        Assert.AreEqual(0.4859F, sel.Volume, 0.00001F)
    End Sub

#End Region


#Region " Exact steps "

    <TestMethod>
    Public Sub RelativeVolume_UpThenDown_AllOneStepHigher()
        Dim sel = CreateFile(0.5F)
        Dim other1 = CreateFile(0.8F)
        Dim other2 = CreateFile(0.3F)

        StepUp(sel, other1, other2)
        StepDown(sel, other1, other2)

        Assert.AreEqual(0.525F, sel.Volume, 0.00001F)
        Assert.AreEqual(0.84F, other1.Volume, 0.00001F)
        Assert.AreEqual(0.315F, other2.Volume, 0.00001F)
    End Sub


    <TestMethod>
    Public Sub RelativeVolume_DownThenUp_AllOneStepHigher()
        Dim sel = CreateFile(0.5F)
        Dim other1 = CreateFile(0.8F)
        Dim other2 = CreateFile(0.3F)

        StepDown(sel, other1, other2)
        StepUp(sel, other1, other2)

        Assert.AreEqual(0.525F, sel.Volume, 0.00001F)
        Assert.AreEqual(0.84F, other1.Volume, 0.00001F)
        Assert.AreEqual(0.315F, other2.Volume, 0.00001F)
    End Sub


    <TestMethod>
    Public Sub RelativeVolume_UpAtMaximumThenDown_Restored()
        Dim sel = CreateFile(1.0F)
        Dim other1 = CreateFile(0.8F)
        Dim other2 = CreateFile(0.3F)

        StepUp(sel, other1, other2)
        StepDown(sel, other1, other2)

        Assert.AreEqual(1.0F, sel.Volume)
        Assert.AreEqual(0.8F, other1.Volume)
        Assert.AreEqual(0.3F, other2.Volume)
    End Sub


    <TestMethod>
    Public Sub RelativeVolume_DownAtMaximumThenUp_Restored()
        Dim sel = CreateFile(0.5F)
        Dim other1 = CreateFile(1.0F)
        Dim other2 = CreateFile(0.3F)

        StepDown(sel, other1, other2)
        StepUp(sel, other1, other2)

        Assert.AreEqual(0.5F, sel.Volume)
        Assert.AreEqual(1.0F, other1.Volume)
        Assert.AreEqual(0.3F, other2.Volume)
    End Sub


    <TestMethod>
    Public Sub RelativeVolume_TwentyPairs_NoDrift()
        Dim sel = CreateFile(0.5F)
        Dim a = CreateFile(0.8F)
        Dim b = CreateFile(0.4F)
        Dim selBefore = 0.0F
        Dim aBefore = 0.0F
        Dim bBefore = 0.0F

        For pair = 1 To 20
            StepUp(sel, a, b)
            StepDown(sel, a, b)

            Assert.AreEqual(1.0, (sel.Volume / a.Volume) / 0.625, 0.002)
            Assert.AreEqual(1.0, (a.Volume / b.Volume) / 2, 0.002)

            If pair = 19 Then
                selBefore = sel.Volume
                aBefore = a.Volume
                bBefore = b.Volume
            End If
        Next

        Assert.AreEqual(selBefore, sel.Volume)
        Assert.AreEqual(aBefore, a.Volume)
        Assert.AreEqual(bBefore, b.Volume)
    End Sub

#End Region


#Region " Others "

    <TestMethod>
    Public Sub RelativeVolume_OthersAtZero_StayZero()
        Dim sel = CreateFile(1.0F)
        Dim zero = CreateFile(0.0F)
        Dim other = CreateFile(0.8F)

        StepUp(sel, zero, other)

        Assert.AreEqual(0.0F, zero.Volume)
        Assert.AreEqual(0.7619F, other.Volume, 0.00001F)

        Dim sel2 = CreateFile(0.5F)
        Dim zero2 = CreateFile(0.0F)
        Dim other2 = CreateFile(0.8F)

        StepDown(sel2, zero2, other2)

        Assert.AreEqual(0.0F, zero2.Volume)
        Assert.AreEqual(0.84F, other2.Volume, 0.00001F)
    End Sub


    <TestMethod>
    Public Sub RelativeVolume_OtherAtPrecision_NotLoweredBelow()
        Dim sel = CreateFile(1.0F)
        Dim other1 = CreateFile(0.01F)
        Dim other2 = CreateFile(0.005F)

        StepUp(sel, other1, other2)

        Assert.AreEqual(0.01F, other1.Volume)
        Assert.AreEqual(0.005F, other2.Volume)
    End Sub


    <TestMethod>
    Public Sub RelativeVolume_SetEffectPoints_Scaled()
        Dim sel = CreateFile(1.0F)
        Dim effect = CreateEffect(EffectOperationTypes.Assign, 0.0F, 0.5F, 1.0F)

        StepUp(sel, effect)

        Assert.AreEqual(0.0F, Points(effect)(0), 0.00001F)
        Assert.AreEqual(0.4762F, Points(effect)(1), 0.00001F)
        Assert.AreEqual(0.9524F, Points(effect)(2), 0.00001F)

        StepDown(sel, effect)

        Assert.AreEqual(0.0F, Points(effect)(0))
        Assert.AreEqual(0.5F, Points(effect)(1))
        Assert.AreEqual(1.0F, Points(effect)(2))
    End Sub


    <TestMethod>
    Public Sub RelativeVolume_ApplyEffectPoints_Unchanged()
        Dim sel = CreateFile(1.0F)
        Dim multiply = CreateEffect(EffectOperationTypes.Multiply, 0.5F, 0.8F)
        Dim chain = CreateEffect(EffectOperationTypes.ChainMultiply, 0.5F, 0.8F)
        Dim other = CreateFile(0.8F)

        StepUp(sel, multiply, chain, other)

        Assert.AreEqual(0.5F, Points(multiply)(0))
        Assert.AreEqual(0.8F, Points(multiply)(1))
        Assert.AreEqual(0.5F, Points(chain)(0))
        Assert.AreEqual(0.8F, Points(chain)(1))
        Assert.AreEqual(0.7619F, other.Volume, 0.00001F)

        Dim sel2 = CreateFile(0.5F)
        Dim multiply2 = CreateEffect(EffectOperationTypes.Multiply, 1.0F, 1.0F)
        Dim other2 = CreateFile(0.8F)

        StepDown(sel2, multiply2, other2)

        Assert.AreEqual(0.84F, other2.Volume, 0.00001F)
        Assert.AreEqual(0.5F, sel2.Volume)
        Assert.AreEqual(1.0F, Points(multiply2)(0))
        Assert.AreEqual(1.0F, Points(multiply2)(1))
    End Sub


    <TestMethod>
    Public Sub RelativeVolume_SetEffectOnSelected_Unchanged()
        Dim sel = CreateFile(1.0F)
        Dim effect = CreateEffect(EffectOperationTypes.Assign, 0.5F, 1.0F)
        effect.TargetList.Add(sel)
        Dim other = CreateFile(0.8F)

        StepUp(sel, effect, other)

        Assert.AreEqual(0.5F, Points(effect)(0))
        Assert.AreEqual(1.0F, Points(effect)(1))
        Assert.AreEqual(0.7619F, other.Volume, 0.00001F)

        Dim sel2 = CreateFile(0.5F)
        Dim effect2 = CreateEffect(EffectOperationTypes.Assign, 0.5F, 1.0F)
        effect2.TargetList.Add(sel2)
        Dim other2 = CreateFile(0.8F)

        StepDown(sel2, effect2, other2)

        Assert.AreEqual(0.84F, other2.Volume, 0.00001F)
        Assert.AreEqual(0.5F, sel2.Volume)
        Assert.AreEqual(0.5F, Points(effect2)(0))
        Assert.AreEqual(1.0F, Points(effect2)(1))
    End Sub


    <TestMethod>
    Public Sub RelativeVolume_SelectedWithoutVolume_OthersLowered()
        Dim sel As New PlayerActionComment()
        Dim other = CreateFile(0.8F)

        Dim relative = StepUp(sel, other)

        Assert.AreEqual(0.7619F, other.Volume, 0.00001F)
        Assert.AreEqual(1.0, relative.SelectedFactor)
        Assert.AreEqual(1 / 1.05, relative.OthersFactor, 0.000001)
    End Sub

#End Region


#Region " Utility "

    Private Const StepSize = 0.05F


    Private Shared Function CreateFile(volume As Single) As PlayerActionFile
        Return New PlayerActionFile("sound.wav") With {.Volume = volume}
    End Function


    Private Shared Function CreateEffect(op As EffectOperationTypes, ParamArray ys() As Single) As PlayerActionEffect
        Dim effect As New PlayerActionEffect() With {.OperationType = op}

        For i = 0 To ys.Length - 1
            effect.AutomationPointList.Add(New AutomationPoint(i * 1000, ys(i)))
        Next

        Return effect
    End Function


    Private Shared Function StepUp(selected As PlayerAction, ParamArray others() As PlayerAction) As RelativeVolume
        Dim actions = New PlayerAction() {selected}.Concat(others).ToList()
        Dim relative As New RelativeVolume(selected, actions)
        relative.StepUp(StepSize)
        Return relative
    End Function


    Private Shared Function StepDown(selected As PlayerAction, ParamArray others() As PlayerAction) As RelativeVolume
        Dim actions = New PlayerAction() {selected}.Concat(others).ToList()
        Dim relative As New RelativeVolume(selected, actions)
        relative.StepDown(StepSize)
        Return relative
    End Function


    Private Shared Function Points(effect As PlayerActionEffect) As Single()
        Return effect.AutomationPointList.Select(Function(p) p.Y).ToArray()
    End Function

#End Region

End Class
