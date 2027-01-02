Imports System.IO
Imports System.Reflection
Imports System.Text
Imports System.Xml.Serialization
Imports AudioChannelLibrary
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' A file moved by panning effects: its effective position, the chain of effects, the playback info it gives its
''' player, and how the effect is saved.
''' </summary>
<TestClass>
<TestCategory("Panning effect")>
Public Class PanningEffectFileTest

#Region " Fields "

    Private mPlayer As TestAudioPlayer


    Private mTempFile As String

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

        mPlayer = New TestAudioPlayer()
        InterfaceMapper.SetInstance(Of IAudioPlayer)(mPlayer)
        InterfaceMapper.SetInstance(Of IAudioChannelStorage)(New TestAudioChannelStorage())
        mTempFile = Path.GetTempFileName()
    End Sub


    <TestCleanup>
    Public Sub CleanUp()
        IO.File.Delete(mTempFile)
    End Sub

#End Region


#Region " Effective position without an effect "

    <TestMethod>
    Public Sub File_PanningNoEffect_EffectivePositionIsOwn()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Balance = 0.3

        Assert.AreEqual(0.3, file.EffectivePosition.X, 0.0001)
        Assert.AreEqual(PositionAutomationModes.Balance, file.PositionMode)
    End Sub


    <TestMethod>
    Public Sub File_NewFromFileName_PanningAtCentre()
        Dim file As New PlayerActionFile("sound.wav")

        Assert.AreEqual(SoundPositionModes.Panning, file.SoundPositionMode)
        Assert.AreEqual(0.0, file.Balance, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_Deserialized_KeepsFixedDefault()
        Dim file As New PlayerActionFile()

        Assert.AreEqual(SoundPositionModes.FixedToChannels, file.SoundPositionMode)
    End Sub


    <TestMethod>
    Public Sub File_FixedNoEffect_EffectivePositionIsOwn()
        Dim file = CreateFile(SoundPositionModes.FixedToChannels)
        file.Balance = 0.3

        Assert.AreEqual(0.0, file.EffectivePosition.X, 0.0001)
        Assert.IsFalse(file.PositionMode.HasValue)
    End Sub


    <TestMethod>
    Public Sub File_CoordinatesNoEffect_EffectivePositionIsOwn()
        Dim file = CreateFile(SoundPositionModes.Coordinates)
        file.X = 0.1
        file.Y = 0.2
        file.Z = 0.3

        Assert.AreEqual(0.1, file.EffectivePosition.X, 0.0001)
        Assert.AreEqual(0.2, file.EffectivePosition.Y, 0.0001)
        Assert.AreEqual(0.3, file.EffectivePosition.Z, 0.0001)
        Assert.AreEqual(PositionAutomationModes.Coordinates, file.PositionMode)
    End Sub

#End Region


#Region " Chain of effects "

    <TestMethod>
    Public Sub File_ChainMultiply_NotCompounding()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Balance = 0.2
        Dim pan = CreatePan(EffectOperationTypes.ChainMultiply, Pt(0, 0.25F))
        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)

        Tick(file, 100, pan)

        Assert.AreEqual(0.45, file.EffectivePosition.X, 0.0001)

        Tick(file, 200, pan)

        Assert.AreEqual(0.45, file.EffectivePosition.X, 0.0001)

        Tick(file, 200, pan)

        Assert.AreEqual(0.45, file.EffectivePosition.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_AssignThenChain_AddedToPrevious()
        Dim file = CreateFile(SoundPositionModes.Panning)
        Dim first = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        Dim second = CreatePan(EffectOperationTypes.ChainMultiply, Pt(0, 0.25F))
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)

        Tick(file, 100, first, second)

        Assert.AreEqual(-0.25, file.EffectivePosition.X, 0.0001)

        Tick(file, 200, first, second)

        Assert.AreEqual(-0.25, file.EffectivePosition.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_LaterAssign_IgnoresPrevious()
        Dim file = CreateFile(SoundPositionModes.Panning)
        Dim first = CreatePan(EffectOperationTypes.ChainMultiply, Pt(0, 0.25F))
        Dim second = CreatePan(EffectOperationTypes.Assign, Pt(0, 0.75F))
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)

        Tick(file, 100, first, second)

        Assert.AreEqual(0.75, file.EffectivePosition.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_MultiplyThenChain_AddedToOffset()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Balance = 0.2
        Dim first = CreatePan(EffectOperationTypes.Multiply, Pt(0, 0.25F))
        Dim second = CreatePan(EffectOperationTypes.ChainMultiply, Pt(0, 0.25F))
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)

        Tick(file, 100, first, second)

        Assert.AreEqual(0.7, file.EffectivePosition.X, 0.0001)

        Tick(file, 200, first, second)

        Assert.AreEqual(0.7, file.EffectivePosition.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_ChainThenMultiply_OffsetFromOwn()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Balance = 0.2
        Dim first = CreatePan(EffectOperationTypes.ChainMultiply, Pt(0, 0.5F))
        Dim second = CreatePan(EffectOperationTypes.Multiply, Pt(0, 0.25F))
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)

        Tick(file, 100, first, second)

        Assert.AreEqual(0.45, file.EffectivePosition.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_MultiplyCoordinates_OffsetFromOwn()
        Dim file = CreateFile(SoundPositionModes.Coordinates)
        file.X = 0.1
        file.Y = 0.2
        file.Z = 0.3
        Dim pan = CreatePan(EffectOperationTypes.Multiply, Pt(0, 0.25F))
        pan.PositionMode = PositionAutomationModes.Coordinates
        pan.YPointList.Add(Pt(0, -0.5F))
        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)

        Tick(file, 100, pan)

        Assert.AreEqual(0.35, file.EffectivePosition.X, 0.0001)
        Assert.AreEqual(-0.3, file.EffectivePosition.Y, 0.0001)
        Assert.AreEqual(0.3, file.EffectivePosition.Z, 0.0001)

        Tick(file, 200, pan)

        Assert.AreEqual(0.35, file.EffectivePosition.X, 0.0001)
        Assert.AreEqual(-0.3, file.EffectivePosition.Y, 0.0001)
        Assert.AreEqual(0.3, file.EffectivePosition.Z, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_PanningEffectLast_VolumeEffectApplies()
        Dim file = CreateFile(SoundPositionModes.Panning)
        Dim volume As New PlayerActionEffect() With {.Name = "Level", .OperationType = EffectOperationTypes.Assign}
        volume.AutomationPointList.Add(Pt(0, 0.5F))
        Dim pan = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        Attach(file, volume, pan)
        StartFile(file)
        StartEffects(volume, pan)

        Tick(file, 100, volume, pan)

        Assert.AreEqual(0.5, file.EffectiveVolume, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_PanningAppliedOutOfListOrder_SameChain()
        Dim file = CreateFile(SoundPositionModes.Panning)
        Dim first = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        Dim second = CreatePan(EffectOperationTypes.ChainMultiply, Pt(0, 0.25F))
        Attach(file, first, second)
        StartFile(file)
        StartEffects(second, first)

        Tick(file, 100, second, first)
        Tick(file, 200, second, first)

        Assert.AreEqual(-0.25, file.EffectivePosition.X, 0.0001)
    End Sub

#End Region


#Region " Chain of volume effects "

    <TestMethod>
    Public Sub File_VolumeAssignThenChain_Multiplied()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Volume = 0.8F
        Dim first = CreateVolume(EffectOperationTypes.Assign, 0.3F)
        Dim second = CreateVolume(EffectOperationTypes.ChainMultiply, 0.5F)
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)

        Tick(file, 100, first, second)

        Assert.AreEqual(0.15, file.EffectiveVolume, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_VolumeMultiplyThenChain_Multiplied()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Volume = 0.8F
        Dim first = CreateVolume(EffectOperationTypes.Multiply, 0.5F)
        Dim second = CreateVolume(EffectOperationTypes.ChainMultiply, 0.5F)
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)

        Tick(file, 100, first, second)

        Assert.AreEqual(0.2, file.EffectiveVolume, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_VolumeChainThenAssign_AssignWins()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Volume = 0.8F
        Dim first = CreateVolume(EffectOperationTypes.ChainMultiply, 0.5F)
        Dim second = CreateVolume(EffectOperationTypes.Assign, 0.3F)
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)

        Tick(file, 100, first, second)

        Assert.AreEqual(0.3, file.EffectiveVolume, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_VolumeChainThenMultiply_FromSaved()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Volume = 0.8F
        Dim first = CreateVolume(EffectOperationTypes.ChainMultiply, 0.5F)
        Dim second = CreateVolume(EffectOperationTypes.Multiply, 0.25F)
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)

        Tick(file, 100, first, second)

        Assert.AreEqual(0.2, file.EffectiveVolume, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_VolumeChainSamePosition_NotCompounding()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Volume = 0.8F
        Dim first = CreateVolume(EffectOperationTypes.ChainMultiply, 0.5F)
        Dim second = CreateVolume(EffectOperationTypes.ChainMultiply, 0.5F)
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)

        Tick(file, 100, first, second)
        Tick(file, 100, first, second)

        Assert.AreEqual(0.2, file.EffectiveVolume, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_VolumeAppliedOutOfListOrder_SameChain()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Volume = 0.8F
        Dim first = CreateVolume(EffectOperationTypes.Assign, 0.3F)
        Dim second = CreateVolume(EffectOperationTypes.ChainMultiply, 0.5F)
        Attach(file, first, second)
        StartFile(file)
        StartEffects(second, first)

        Tick(file, 100, second, first)
        Tick(file, 200, second, first)

        Assert.AreEqual(0.15, file.EffectiveVolume, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_VolumeFirstEffectOnly_NoIntermediateValue()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Volume = 0.8F
        Dim first = CreateVolume(EffectOperationTypes.Assign, 0.3F)
        Dim second = CreateVolume(EffectOperationTypes.ChainMultiply, 0.5F)
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)
        Tick(file, 100, first, second)

        Tick(file, 200, first)

        Assert.AreEqual(0.15, file.EffectiveVolume, 0.0001)
    End Sub


    <TestMethod>
    Public Sub PlaybackInfo_VolumeChain_FinalValue()
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        file.Volume = 0.8F
        Dim first = CreateVolume(EffectOperationTypes.Assign, 0.3F)
        Dim second = CreateVolume(EffectOperationTypes.ChainMultiply, 0.5F)
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)

        Tick(file, 100, first, second)

        Assert.AreEqual(0.15, mPlayer.PlaybackInfo.Volume, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_UserEffectAndGeneratedFade_FadeOnTop()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Volume = 0.8F
        Dim level = CreateVolume(EffectOperationTypes.Assign, 0.5F)
        Attach(file, level)
        Dim fade = CType(New EffectGenerator().Generate(GeneratedVolumeAutomationTypes.FadeOut, file, TimeSpan.FromSeconds(2)), PlayerActionEffect)
        file.GeneratedEffects = {fade}
        StartFile(file)
        StartEffects(level, fade)

        Tick(file, 1000, level, fade)

        Assert.AreEqual(0.25, file.EffectiveVolume, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_GeneratedFadeAppliedFirst_FadeStillOnTop()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Volume = 0.8F
        Dim level = CreateVolume(EffectOperationTypes.Assign, 0.5F)
        Attach(file, level)
        Dim fade = CType(New EffectGenerator().Generate(GeneratedVolumeAutomationTypes.FadeOut, file, TimeSpan.FromSeconds(2)), PlayerActionEffect)
        file.GeneratedEffects = {fade}
        StartFile(file)
        StartEffects(fade, level)

        Tick(file, 1000, fade, level)
        Tick(file, 1000, fade, level)

        Assert.AreEqual(0.25, file.EffectiveVolume, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_LastVolumeEffectStopped_OthersStayApplied()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Volume = 0.8F
        Dim first = CreateVolume(EffectOperationTypes.Assign, 0.3F)
        Dim second = CreateVolume(EffectOperationTypes.ChainMultiply, 0.5F)
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)
        Tick(file, 100, first, second)

        second.Stop(False)

        Assert.AreEqual(0.3, file.EffectiveVolume, 0.0001)
    End Sub

#End Region


#Region " Offsets beyond -1..1 "

    <TestMethod>
    <DataRow(0.5, 0.8F, -0.5F, 0.8)>
    <DataRow(-0.5, -0.8F, 0.5F, -0.8)>
    Public Sub File_ChainedOffsetsLeaveRange_ComeBack(own As Double, first As Single, second As Single, expected As Double)
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        file.Balance = own
        Dim f = CreatePan(EffectOperationTypes.ChainMultiply, Pt(0, first))
        Dim s = CreatePan(EffectOperationTypes.ChainMultiply, Pt(0, second))
        Attach(file, f, s)
        StartFile(file)
        StartEffects(f, s)

        Tick(file, 100, f, s)

        Assert.AreEqual(expected, file.EffectivePosition.X, 0.0001)
        Assert.AreEqual(expected, mPlayer.PlaybackInfo.Panning, 0.0001)

        Tick(file, 200, f, s)

        Assert.AreEqual(expected, file.EffectivePosition.X, 0.0001)
        Assert.AreEqual(expected, mPlayer.PlaybackInfo.Panning, 0.0001)
    End Sub


    <TestMethod>
    <DataRow(0.5, 0.8F, 1.3, 1.0F)>
    <DataRow(-0.5, -0.8F, -1.3, -1.0F)>
    Public Sub PlaybackInfo_BalanceBeyondRange_LimitedAtOutput(own As Double, offset As Single, effective As Double, output As Single)
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        file.Balance = own
        Dim pan = CreatePan(EffectOperationTypes.Multiply, Pt(0, offset))
        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)

        Tick(file, 100, pan)

        Assert.AreEqual(effective, file.EffectivePosition.X, 0.0001)
        Assert.AreEqual(output, mPlayer.PlaybackInfo.Panning, 0.0001)
    End Sub


    <TestMethod>
    Public Sub PlaybackInfo_OwnBalanceBeyondRange_LimitedAtOutput()
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        file.Balance = 1.5

        StartFile(file)

        Assert.AreEqual(1.0F, mPlayer.PlaybackInfo.Panning, 0.0001)
        Assert.AreEqual(1.5, file.EffectivePosition.X, 0.0001)
    End Sub


    <TestMethod>
    <DataRow(0, EffectOperationTypes.Multiply, 0.5F, 0.8F, 1.3)>
    <DataRow(0, EffectOperationTypes.Multiply, -0.5F, -0.8F, -1.3)>
    <DataRow(0, EffectOperationTypes.ChainMultiply, 0.5F, 0.8F, 1.3)>
    <DataRow(0, EffectOperationTypes.ChainMultiply, -0.5F, -0.8F, -1.3)>
    <DataRow(1, EffectOperationTypes.Multiply, 0.5F, 0.8F, 1.3)>
    <DataRow(1, EffectOperationTypes.Multiply, -0.5F, -0.8F, -1.3)>
    <DataRow(1, EffectOperationTypes.ChainMultiply, 0.5F, 0.8F, 1.3)>
    <DataRow(1, EffectOperationTypes.ChainMultiply, -0.5F, -0.8F, -1.3)>
    <DataRow(2, EffectOperationTypes.Multiply, 0.5F, 0.8F, 1.3)>
    <DataRow(2, EffectOperationTypes.Multiply, -0.5F, -0.8F, -1.3)>
    <DataRow(2, EffectOperationTypes.ChainMultiply, 0.5F, 0.8F, 1.3)>
    <DataRow(2, EffectOperationTypes.ChainMultiply, -0.5F, -0.8F, -1.3)>
    Public Sub PlaybackInfo_CoordinateOffsetBeyondRange_NotLimited(axis As Integer, op As EffectOperationTypes, own As Single, offset As Single, expected As Double)
        Dim file = CreateFile(SoundPositionModes.Coordinates, True)
        file.X = own
        file.Y = own
        file.Z = own
        Dim pan = CreatePan(op)
        pan.PositionMode = PositionAutomationModes.Coordinates

        Select Case axis
            Case 0
                pan.AutomationPointList.Add(Pt(0, offset))
            Case 1
                pan.YPointList.Add(Pt(0, offset))
            Case Else
                pan.ZPointList.Add(Pt(0, offset))
        End Select

        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)

        Tick(file, 100, pan)

        Dim effective = {file.EffectivePosition.X, file.EffectivePosition.Y, file.EffectivePosition.Z}
        Dim output = {mPlayer.PlaybackInfo.X, mPlayer.PlaybackInfo.Y, mPlayer.PlaybackInfo.Z}

        For idx = 0 To 2
            Dim want = If(idx = axis, expected, CDbl(own))
            Assert.AreEqual(want, effective(idx), 0.0001)
            Assert.AreEqual(want, CDbl(output(idx)), 0.0001)
        Next
    End Sub


    <TestMethod>
    Public Sub File_ChainedCoordinateOffsets_NotLimited()
        Dim file = CreateFile(SoundPositionModes.Coordinates, True)
        file.X = 0.5
        Dim first = CreatePan(EffectOperationTypes.ChainMultiply, Pt(0, 0.8F))
        first.PositionMode = PositionAutomationModes.Coordinates
        Dim second = CreatePan(EffectOperationTypes.ChainMultiply, Pt(0, 0.5F))
        second.PositionMode = PositionAutomationModes.Coordinates
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)

        Tick(file, 100, first, second)

        Assert.AreEqual(1.8, file.EffectivePosition.X, 0.0001)
        Assert.AreEqual(1.8, mPlayer.PlaybackInfo.X, 0.0001)
    End Sub

#End Region


#Region " Saved values "

    <TestMethod>
    Public Sub File_EffectMoves_SavedValuesUnchanged()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Balance = 0.3
        Dim list = CreateSavedList(file)
        Dim pan = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)

        Assert.AreEqual(-0.5, file.EffectivePosition.X, 0.0001)
        Assert.AreEqual(0.3, file.Balance, 0.0001)
        Assert.IsFalse(file.IsSaveNeeded)
        Assert.IsFalse(list.IsSaveNeeded)
    End Sub


    <TestMethod>
    Public Sub File_EffectMovesCoordinates_SavedValuesUnchanged()
        Dim file = CreateFile(SoundPositionModes.Coordinates)
        file.X = 0.1
        file.Y = 0.2
        file.Z = 0.3
        Dim list = CreateSavedList(file)
        Dim pan = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        pan.PositionMode = PositionAutomationModes.Coordinates
        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)

        Assert.AreEqual(-0.5, file.EffectivePosition.X, 0.0001)
        Assert.AreEqual(0.1, file.X, 0.0001)
        Assert.AreEqual(0.2, file.Y, 0.0001)
        Assert.AreEqual(0.3, file.Z, 0.0001)
        Assert.IsFalse(file.IsSaveNeeded)
        Assert.IsFalse(list.IsSaveNeeded)
    End Sub


    <TestMethod>
    Public Sub File_SoundPositionModeChanged_EffectivePositionReset()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Balance = 0.3
        file.X = 0.1
        file.Y = 0.2
        file.Z = 0.4
        Dim pan = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)
        Assert.AreEqual(-0.5, file.EffectivePosition.X, 0.0001)

        file.SoundPositionMode = SoundPositionModes.Coordinates

        Assert.AreEqual(0.1, file.EffectivePosition.X, 0.0001)
        Assert.AreEqual(0.2, file.EffectivePosition.Y, 0.0001)
        Assert.AreEqual(0.4, file.EffectivePosition.Z, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_PrepareStart_EffectivePositionReset()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Balance = 0.3
        Dim pan = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)
        Assert.AreEqual(-0.5, file.EffectivePosition.X, 0.0001)
        file.Stop(False)

        file.PrepareStart()

        Assert.AreEqual(0.3, file.EffectivePosition.X, 0.0001)
    End Sub

#End Region


#Region " Playback info "

    <TestMethod>
    Public Sub PlaybackInfo_FixedFileWithEffect_NotMoved()
        Dim file = CreateFile(SoundPositionModes.FixedToChannels, True)
        Dim pan = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        Attach(file, pan)
        StartFile(file)

        StartEffects(pan)

        Assert.AreEqual(PanningModels.Fixed, mPlayer.PlaybackInfo.PanningModel)
        Assert.AreEqual(0.0, file.EffectivePosition.X, 0.0001)
        Assert.IsTrue(pan.HasUnaffectedTargets)
    End Sub


    <TestMethod>
    Public Sub PlaybackInfo_FixedFileWithoutEffect_Fixed()
        Dim file = CreateFile(SoundPositionModes.FixedToChannels, True)
        file.Balance = 0.7

        StartFile(file)

        Assert.AreEqual(PanningModels.Fixed, mPlayer.PlaybackInfo.PanningModel)
        Assert.AreEqual(0.0F, mPlayer.PlaybackInfo.Panning)
    End Sub


    <TestMethod>
    Public Sub PlaybackInfo_SwitchedToFixedWhilePlaying_Centred()
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        file.Balance = 0.7
        StartFile(file)
        Assert.AreEqual(0.7F, mPlayer.PlaybackInfo.Panning, 0.0001)

        file.SoundPositionMode = SoundPositionModes.FixedToChannels

        Assert.AreEqual(PanningModels.Fixed, mPlayer.PlaybackInfo.PanningModel)
        Assert.AreEqual(0.0F, mPlayer.PlaybackInfo.Panning)
    End Sub


    <TestMethod>
    Public Sub PlaybackInfo_PannedFileEffectStopped_SavedBalance()
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        file.Balance = 0.3
        Dim pan = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)
        Assert.AreEqual(-0.5F, mPlayer.PlaybackInfo.Panning)

        pan.Stop(False)

        Assert.AreEqual(0.3F, mPlayer.PlaybackInfo.Panning)
        Assert.AreEqual(PanningModels.ConstantPower, mPlayer.PlaybackInfo.PanningModel)
    End Sub


    <TestMethod>
    Public Sub PlaybackInfo_CoordinatesFile3DEffect_EffectiveCoordinates()
        Dim file = CreateFile(SoundPositionModes.Coordinates, True)
        file.X = 0.1
        file.Y = 0.2
        file.Z = 0.3
        Dim pan = CreatePan(EffectOperationTypes.Assign, Pt(0, 1))
        pan.PositionMode = PositionAutomationModes.Coordinates
        pan.YPointList.Add(Pt(0, -1))
        Attach(file, pan)
        StartFile(file)

        StartEffects(pan)

        Assert.AreEqual(1.0F, mPlayer.PlaybackInfo.X)
        Assert.AreEqual(-1.0F, mPlayer.PlaybackInfo.Y)
        Assert.AreEqual(0.3F, mPlayer.PlaybackInfo.Z)
        Assert.AreEqual(PanningModels.Coordinates, mPlayer.PlaybackInfo.PanningModel)
    End Sub


    <TestMethod>
    Public Sub PlaybackInfo_FileRestarted_OwnPosition()
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        file.Balance = 0.3
        Dim pan = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)
        Assert.AreEqual(-0.5F, mPlayer.PlaybackInfo.Panning)
        pan.Stop(True)
        file.Stop(False)

        file.PrepareStart()

        Assert.AreEqual(0.3F, mPlayer.PlaybackInfo.Panning)
    End Sub

#End Region


#Region " Serialization "

    <TestMethod>
    Public Sub Save_PanningEffect_RoundTrip()
        Dim list As New PlayerActionCollection()
        list.Items.Add(New PlayerActionFile() With {.Name = "Rain", .FileToPlay = "rain.wav"})
        Dim pan = CreatePan(EffectOperationTypes.Multiply, Pt(0, -1), Pt(3000, 1))
        pan.Name = "Pass by"
        pan.PositionMode = PositionAutomationModes.Coordinates
        pan.HasDuration = True
        pan.Duration = TimeSpan.FromSeconds(3)
        pan.YPointList.Add(Pt(0, 0))
        pan.ZPointList.Add(Pt(0, -0.5F))
        pan.ZPointList.Add(Pt(3000, 0.5F))
        list.Items.Add(pan)

        Dim xml = Serialize(list)
        Dim loaded = Deserialize(xml)

        Dim copy = TryCast(loaded.Items(1), PlayerActionPanningAutomation)
        Assert.IsNotNull(copy)
        Assert.AreEqual("Pass by", copy.Name)
        Assert.AreEqual(PositionAutomationModes.Coordinates, copy.PositionMode)
        Assert.AreEqual(EffectOperationTypes.Multiply, copy.OperationType)
        Assert.IsTrue(copy.HasDuration)
        Assert.AreEqual(TimeSpan.FromSeconds(3), copy.Duration)
        AssertSamePoints(pan.AutomationPointList, copy.AutomationPointList)
        AssertSamePoints(pan.YPointList, copy.YPointList)
        AssertSamePoints(pan.ZPointList, copy.ZPointList)
        Assert.AreEqual(-1.0F, copy.AutomationPointList(0).Y)
        Assert.AreEqual(-0.5F, copy.ZPointList(0).Y)
        StringAssert.Contains(xml, "PlayerActionPanningAutomation")
        StringAssert.Contains(xml, "<PositionMode>Coordinates</PositionMode>")
        StringAssert.Contains(xml, "<YPointList>")
        StringAssert.Contains(xml, "<ZPointList>")
    End Sub


    <TestMethod>
    <DataRow(PositionAutomationModes.Balance)>
    <DataRow(PositionAutomationModes.Coordinates)>
    Public Sub Save_MultiplyEffectReloaded_OffsetFromOwn(mode As PositionAutomationModes)
        Dim list As New PlayerActionCollection()
        list.Items.Add(New PlayerActionFile() With {.Name = "Rain", .FileToPlay = "rain.wav"})
        Dim coordinates = mode = PositionAutomationModes.Coordinates
        Dim pan = CreatePan(EffectOperationTypes.Multiply, Pt(0, 0.25F))
        pan.PositionMode = mode

        If coordinates Then
            pan.YPointList.Add(Pt(0, -0.5F))
        End If

        list.Items.Add(pan)

        Dim loaded = Deserialize(Serialize(list))

        Dim copy = TryCast(loaded.Items(1), PlayerActionPanningAutomation)
        Assert.IsNotNull(copy)
        Dim file = CreateFile(If(coordinates, SoundPositionModes.Coordinates, SoundPositionModes.Panning))

        If coordinates Then
            file.X = 0.2
            file.Y = 0.2
            file.Z = 0.2
        Else
            file.Balance = 0.2
        End If

        Attach(file, copy)
        StartFile(file)
        StartEffects(copy)

        Tick(file, 100, copy)

        Assert.AreEqual(EffectOperationTypes.Multiply, copy.OperationType)
        Assert.AreEqual(mode, copy.PositionMode)
        Assert.AreEqual(0.45, file.EffectivePosition.X, 0.0001)

        If coordinates Then
            Assert.AreEqual(-0.3, file.EffectivePosition.Y, 0.0001)
            Assert.AreEqual(0.2, file.EffectivePosition.Z, 0.0001)
        End If
    End Sub


    <TestMethod>
    Public Sub Save_NoPanningEffect_NoNewElements()
        Dim list As New PlayerActionCollection()
        list.Items.Add(New PlayerActionFile() With {.Name = "Rain", .FileToPlay = "rain.wav"})
        Dim volume As New PlayerActionEffect() With {.Name = "Level"}
        volume.AutomationPointList.Add(Pt(0, 0.5F))
        list.Items.Add(volume)

        Dim xml = Serialize(list)

        For Each name In {"<PositionMode>", "YPointList", "ZPointList", "EffectivePosition", "OwnPosition"}
            Assert.IsFalse(xml.Contains(name), name)
        Next
    End Sub

#End Region


#Region " Pause, resume and opening "

    <TestMethod>
    Public Sub File_Resume_PlayerPositionKept()
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        file.PrepareStart()
        file.Start()
        mPlayer.Position = TimeSpan.FromSeconds(5)
        file.UpdatePlayPosition()
        file.Stop(True)
        mPlayer.Position = TimeSpan.FromMilliseconds(5030)

        file.Start()

        Assert.AreEqual(TimeSpan.FromMilliseconds(5030), mPlayer.Position)
    End Sub


    <TestMethod>
    Public Sub File_PreparedStart_PlayerAtStartPosition()
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        file.StartPosition = TimeSpan.FromSeconds(2)
        file.PrepareStart()
        mPlayer.Position = TimeSpan.Zero

        file.Start()

        Assert.AreEqual(TimeSpan.FromSeconds(2), mPlayer.Position)
    End Sub


    <TestMethod>
    Public Sub File_Opening_PositionNotRead()
        mPlayer.IsOpenDeferred = True
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        file.PrepareStart()
        file.Start()
        Dim count = mPlayer.ExecuteCount
        mPlayer.Position = TimeSpan.FromSeconds(3)

        file.UpdatePlayPosition()

        Assert.AreEqual(count, mPlayer.ExecuteCount)
        Assert.AreEqual(TimeSpan.Zero, file.PlayPosition)

        mPlayer.CompleteOpen()
        file.UpdatePlayPosition()

        Assert.AreEqual(TimeSpan.FromSeconds(3), file.PlayPosition)
    End Sub


    <TestMethod>
    Public Sub File_Start_PlayerNotWaitedFor()
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        file.PrepareStart()
        Dim count = mPlayer.ExecuteCount

        file.Start()

        Assert.AreEqual(count, mPlayer.ExecuteCount)
        Assert.AreEqual(file.StartPosition, mPlayer.Position)
    End Sub

#End Region


#Region " Glide of effect updates "

    <TestMethod>
    Public Sub PlaybackInfo_PanEffectUpdate_GlidesOverEffectStep()
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        Dim pan = CreatePan(EffectOperationTypes.Assign, Pt(0, -1), Pt(1000, 1))
        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)

        Tick(file, 500, pan)

        Assert.AreEqual(100, mPlayer.PlaybackInfo.GlideMilliseconds)
        Assert.AreEqual(0.0F, mPlayer.PlaybackInfo.Panning, 0.0001)
    End Sub


    <TestMethod>
    Public Sub PlaybackInfo_VolumeEffectUpdate_GlidesOverEffectStep()
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        Dim level = CreateVolume(EffectOperationTypes.Assign, 0.3F)
        Attach(file, level)
        StartFile(file)
        StartEffects(level)

        Tick(file, 100, level)

        Assert.AreEqual(100, mPlayer.PlaybackInfo.GlideMilliseconds)
        Assert.AreEqual(0.3F, mPlayer.PlaybackInfo.Volume, 0.0001)
    End Sub


    <TestMethod>
    Public Sub PlaybackInfo_OwnBalanceChangedDuringEffect_NoGlide()
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        Dim pan = CreatePan(EffectOperationTypes.Assign, Pt(0, -1), Pt(1000, 1))
        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)
        Tick(file, 500, pan)

        file.Balance = 0.3

        Assert.AreEqual(0, mPlayer.PlaybackInfo.GlideMilliseconds)
    End Sub


    <TestMethod>
    Public Sub PlaybackInfo_OwnVolumeChanged_NoGlide()
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        StartFile(file)

        file.Volume = 0.5F

        Assert.AreEqual(0, mPlayer.PlaybackInfo.GlideMilliseconds)
        Assert.AreEqual(0.5F, mPlayer.PlaybackInfo.Volume, 0.0001)
    End Sub


    <TestMethod>
    Public Sub PlaybackInfo_EffectStepFromConfiguration_Used()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig With {.EffectStepMilliseconds = 40})
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        Dim level = CreateVolume(EffectOperationTypes.Assign, 0.3F)
        Attach(file, level)
        StartFile(file)
        StartEffects(level)

        Tick(file, 100, level)

        Assert.AreEqual(40, mPlayer.PlaybackInfo.GlideMilliseconds)
    End Sub

#End Region


#Region " Effect leaving the chain "

    <TestMethod>
    Public Sub File_EffectModeSwitchedWhilePlaying_OwnPosition()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Balance = 0.3
        Dim pan = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)
        Assert.AreEqual(-0.5, file.EffectivePosition.X, 0.0001)

        pan.PositionMode = PositionAutomationModes.Coordinates

        Assert.AreEqual(0.3, file.EffectivePosition.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_FirstEffectModeSwitched_OtherStays()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Balance = 0.3
        Dim first = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        Dim second = CreatePan(EffectOperationTypes.ChainMultiply, Pt(0, 0.25F))
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)
        Tick(file, 100, first, second)
        Assert.AreEqual(-0.25, file.EffectivePosition.X, 0.0001)

        first.PositionMode = PositionAutomationModes.Coordinates

        Assert.AreEqual(0.55, file.EffectivePosition.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_EffectRemovedWhilePlaying_OwnPosition()
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        file.Balance = 0.3
        Dim pan = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)
        Assert.AreEqual(-0.5F, mPlayer.PlaybackInfo.Panning)

        file.Effects = New List(Of ISoundAutomation)()

        Assert.AreEqual(0.3, file.EffectivePosition.X, 0.0001)
        Assert.AreEqual(0.3F, mPlayer.PlaybackInfo.Panning, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_RemovedEffectReportsLate_OwnPositionKept()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Balance = 0.3
        Dim pan = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        Attach(file, pan)
        StartFile(file)
        StartEffects(pan)
        Assert.AreEqual(-0.5, file.EffectivePosition.X, 0.0001)
        file.Effects = New List(Of ISoundAutomation)()

        Tick(file, 200, pan)

        Assert.AreEqual(0.3, file.EffectivePosition.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub File_OneOfTwoEffectsRemoved_OtherStays()
        Dim file = CreateFile(SoundPositionModes.Panning)
        file.Balance = 0.3
        Dim first = CreatePan(EffectOperationTypes.Assign, Pt(0, -0.5F))
        Dim second = CreatePan(EffectOperationTypes.ChainMultiply, Pt(0, 0.25F))
        Attach(file, first, second)
        StartFile(file)
        StartEffects(first, second)
        Tick(file, 100, first, second)
        Assert.AreEqual(-0.25, file.EffectivePosition.X, 0.0001)

        file.Effects = New List(Of ISoundAutomation) From {second}

        Assert.AreEqual(0.55, file.EffectivePosition.X, 0.0001)
    End Sub


    <TestMethod>
    Public Sub PlaybackInfo_NaNBalance_Centre()
        Dim file = CreateFile(SoundPositionModes.Panning, True)
        file.Balance = Double.NaN

        StartFile(file)

        Assert.AreEqual(0F, mPlayer.PlaybackInfo.Panning)
    End Sub

#End Region


#Region " Utility "

    Private Shared Function Pt(timeMs As Double, y As Single) As AutomationPoint
        Return New AutomationPoint(timeMs, y)
    End Function


    ''' <summary>
    ''' A file of the given mode; with a real file to play (and so a player) when asked, else without a player.
    ''' </summary>
    Private Function CreateFile(mode As SoundPositionModes, Optional hasPlayer As Boolean = False) As PlayerActionFile
        Return New PlayerActionFile() With {
            .Name = "Rain",
            .HasDuration = True,
            .Duration = TimeSpan.FromSeconds(60),
            .SoundPositionMode = mode,
            .AbsFileToPlay = If(hasPlayer, mTempFile, Path.Combine(Path.GetTempPath(), "no-such-folder", "rain.wav"))
        }
    End Function


    ''' <summary>
    ''' A balance effect with the points as its curve, not started.
    ''' </summary>
    Private Shared Function CreatePan(op As EffectOperationTypes, ParamArray points() As AutomationPoint) As PlayerActionPanningAutomation
        Dim pan As New PlayerActionPanningAutomation() With {.Name = "Pan", .OperationType = op}

        For Each point In points
            pan.AutomationPointList.Add(point)
        Next

        Return pan
    End Function


    ''' <summary>
    ''' A volume effect holding the given value, not started.
    ''' </summary>
    Private Shared Function CreateVolume(op As EffectOperationTypes, value As Single) As PlayerActionEffect
        Dim effect As New PlayerActionEffect() With {.Name = "Level", .OperationType = op}
        effect.AutomationPointList.Add(Pt(0, value))

        Return effect
    End Function


    ''' <summary>
    ''' The effects act on the file, in the given order.
    ''' </summary>
    Private Shared Sub Attach(file As PlayerActionFile, ParamArray effects() As ISoundAutomation)
        For Each effect In effects
            file.Effects.Add(effect)
            effect.TargetList.Add(file)
        Next
    End Sub


    Private Shared Sub StartFile(file As PlayerActionFile)
        file.PrepareStart()
        file.Start()
    End Sub


    Private Shared Sub StartEffects(ParamArray effects() As PlayerAction)
        For Each effect In effects
            effect.PrepareStart()
            effect.Start()
        Next
    End Sub


    ''' <summary>
    ''' The file plays on to the given position [ms], the effects follow in the chain order.
    ''' </summary>
    Private Shared Sub Tick(file As PlayerActionFile, positionMs As Double, ParamArray effects() As PlayerAction)
        file.PlayPosition = TimeSpan.FromMilliseconds(positionMs)

        For Each effect In effects
            effect.UpdatePlayPosition()
        Next
    End Sub


    ''' <summary>
    ''' A list with the file, saved: nothing is left to save.
    ''' </summary>
    Private Shared Function CreateSavedList(file As PlayerActionFile) As PlayerActionCollection
        Dim list As New PlayerActionCollection()
        list.Items.Add(file)

        Using strm As New MemoryStream()
            list.Save(strm, Path.Combine(Path.GetTempPath(), "panning-effect.tpl"))
        End Using

        Assert.IsFalse(list.IsSaveNeeded)
        Return list
    End Function


    Private Shared Function Serialize(list As PlayerActionCollection) As String
        Using strm As New MemoryStream()
            list.Save(strm)
            Return Encoding.UTF8.GetString(strm.ToArray())
        End Using
    End Function


    ''' <remarks>The serializer is the collection's own: it knows every action type.</remarks>
    Private Shared Function Deserialize(xml As String) As PlayerActionCollection
        Dim field = GetType(PlayerActionCollection).GetField(
            "Serializer", BindingFlags.NonPublic Or BindingFlags.Static)
        Dim serializer = CType(field.GetValue(Nothing), XmlSerializer)

        Using strm As New MemoryStream(Encoding.UTF8.GetBytes(xml))
            Return CType(serializer.Deserialize(strm), PlayerActionCollection)
        End Using
    End Function


    Private Shared Sub AssertSamePoints(expected As AutomationPointCollection, actual As AutomationPointCollection)
        Assert.AreEqual(expected.Count, actual.Count)

        For idx = 0 To expected.Count - 1
            Assert.AreEqual(expected(idx).X, actual(idx).X, 0.0001)
            Assert.AreEqual(expected(idx).Y, actual(idx).Y, 0.0001)
        Next
    End Sub

#End Region

End Class
