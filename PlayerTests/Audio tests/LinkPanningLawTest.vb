Imports System.Globalization
Imports AudioChannelLibrary
Imports Common


<TestClass>
<TestCategory("Link panning law")>
Public Class LinkPanningLawTest

#Region " Init and clean-up "

    <ClassInitialize>
    Public Shared Sub InitClass(ctx As TestContext)
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub

#End Region


#Region " Test utility "

    Private Shared Function GetCoefficients(ticks As String, panning As Single) As Single()
        Dim storage As New TestAudioEnvironmentStorage("1:0:" & ticks)
        Dim lnk = storage.GetLinks(storage.LastLogicalChannel).Single()
        lnk.Link.GetMappingOrDefault(ticks.Length).Panning = panning

        Return CreatePanningInfo(ticks.Length, lnk, 0F).SourceToMono
    End Function


    Private Shared Function ParseGains(gains As String) As Single()
        Return gains.Split({" "c}, StringSplitOptions.RemoveEmptyEntries).
            Select(Function(s) Single.Parse(s, CultureInfo.InvariantCulture)).ToArray()
    End Function


    ''' <summary>
    ''' The gain of a source channel on an output (the first modifier) of the 2D generator.
    ''' </summary>
    Private Shared Function GetOutputGain(
        linkDef As String, outputX As Double(), model As PanningModels, nofSource As Integer, outputNr As Integer,
        Optional panning As Single = 0F, Optional disabledOutput As Integer = 0, Optional srcIdx As Integer = 0
    ) As Single

        Dim storage As New TestAudioEnvironmentStorage(linkDef)

        For idx = 0 To outputX.Length - 1
            storage.Physical.Channel(idx + 1).X = outputX(idx)
        Next

        If disabledOutput > 0 Then
            storage.Physical.Channel(disabledOutput).IsEnabled = False
        End If

        Dim factory As New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, nofSource)
        Dim g = factory.Create(New AudioPlaybackInfo With {.Volume = 1, .PanningModel = model, .Panning = panning})

        Return g.Generate(outputNr)(0).Volume(srcIdx)
    End Function


    ''' <summary>
    ''' The coefficient of a source channel on the only output of a 3D environment, the source at the origin.
    ''' </summary>
    Private Shared Function GetPositionGain(linkDef As String, nofSource As Integer, channel As Integer) As Single
        Dim storage As New TestAudioEnvironmentStorage(linkDef)
        storage.Physical.Channel(1).X = -1
        storage.Physical.Channel(1).Y = 1
        storage.Physical.Channel(1).Z = 0
        storage.SetRoom(New Room3D())

        Dim factory As New PositionCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, nofSource)
        Dim g = factory.Create(New AudioPlaybackInfo With {
            .Volume = 1, .PanningModel = PanningModels.Coordinates, .X = 0, .Y = 0, .Z = 0})

        Return g.Generate(1).Sum(Function(m) m.Volume(channel))
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    <DataRow("+", -1.0F, "1")>
    <DataRow("+", 0F, "1")>
    <DataRow("+", 0.3F, "1")>
    <DataRow("+", 1.0F, "1")>
    <DataRow("++", -1.0F, "1 0")>
    <DataRow("++", 0F, "0.7071 0.7071")>
    <DataRow("++", 0.3F, "0.5916 0.8062")>
    <DataRow("++", 1.0F, "0 1")>
    <DataRow("+++", -1.0F, "0.8165 0.5774 0")>
    <DataRow("+++", 0F, "0.5 0.7071 0.5")>
    <DataRow("+++", 0.3F, "0.4350 0.6778 0.5927")>
    <DataRow("+++", 1.0F, "0 0.5774 0.8165")>
    <DataRow("++++", -1.0F, "0.7071 0.5774 0.4082 0")>
    <DataRow("++++", 0F, "0.4330 0.5590 0.5590 0.4330")>
    <DataRow("++++", 0.3F, "0.3623 0.5062 0.6072 0.4937")>
    <DataRow("++++", 1.0F, "0 0.4082 0.5774 0.7071")>
    <DataRow("++++++", -1.0F, "0.5774 0.5164 0.4472 0.3651 0.2582 0")>
    <DataRow("++++++", 0F, "0.3450 0.4082 0.4629 0.4629 0.4082 0.3450")>
    <DataRow("++++++", 0.3F, "0.2922 0.3663 0.4277 0.4814 0.4553 0.3982")>
    <DataRow("++++++", 1.0F, "0 0.2582 0.3651 0.4472 0.5164 0.5774")>
    <DataRow("+-++", 0F, "0.5 0.7071 0.5")>
    Public Sub LinkPanning_TicksAndBalance_ConstantPower(ticks As String, panning As Single, expected As String)
        Dim exp = ParseGains(expected)

        Dim actual = GetCoefficients(ticks, panning)

        Dim ticked = Enumerable.Range(0, ticks.Length).Where(Function(idx) ticks(idx) = "+"c).ToArray()
        Assert.AreEqual(exp.Length, ticked.Length)

        For idx = 0 To ticked.Length - 1
            Assert.AreEqual(exp(idx), actual(ticked(idx)), 0.0001F, $"Ticked channel {idx + 1} of {ticks} at {panning}")
        Next

        For idx = 0 To ticks.Length - 1
            If ticks(idx) = "+"c Then Continue For

            Assert.AreEqual(0F, actual(idx))
        Next

        Assert.AreEqual(1.0, actual.Sum(Function(c) CDbl(c) * c), 0.0001)
    End Sub


    <TestMethod>
    Public Sub LinkPanning_FileAboveMaximumInputs_AllTickedConstantPower()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim lnk = storage.GetLinks(storage.LastLogicalChannel).Single()

        Dim centred = CreatePanningInfo(6, lnk, 0F).SourceToMono

        AssertGains("0.3450 0.4082 0.4629 0.4629 0.4082 0.3450", centred)

        Dim count = lnk.Link.MappingCollection.Count
        lnk.Link.GetOrCreateMapping(1).Panning = -1

        Dim left = CreatePanningInfo(6, lnk, 0F).SourceToMono

        AssertGains("0.5774 0.5164 0.4472 0.3651 0.2582 0", left)
        Assert.AreEqual(count, lnk.Link.MappingCollection.Count)
    End Sub


    <TestMethod>
    Public Sub TrimSample_NaN_Silence()
        Assert.AreEqual(0F, TrimSample(Single.NaN))
        Assert.AreEqual(1F, TrimSample(1.5F))
        Assert.AreEqual(-1F, TrimSample(-2F))
    End Sub


    <TestMethod>
    Public Sub OutputFactor_ThreeOutputs_CentreLouder()
        Dim x = {-1.0, 0.0, 1.0}

        Assert.AreEqual(0.7071F, GetOutputGain("1;1;1", x, PanningModels.ConstantPower, 1, 1), 0.0001F)
        Assert.AreEqual(1F, GetOutputGain("1;1;1", x, PanningModels.ConstantPower, 1, 2), 0.0001F)
        Assert.AreEqual(0.7071F, GetOutputGain("1;1;1", x, PanningModels.ConstantPower, 1, 3), 0.0001F)
    End Sub


    <TestMethod>
    Public Sub OutputFactor_DisabledOutput_NotInRange()
        Dim x = {-1.0, 0.0, 1.0}

        Assert.AreEqual(0.7071F, GetOutputGain("1;1;1", x, PanningModels.ConstantPower, 1, 1, disabledOutput:=3), 0.0001F)
        Assert.AreEqual(0.7071F, GetOutputGain("1;1;1", x, PanningModels.ConstantPower, 1, 2, disabledOutput:=3), 0.0001F)
        Assert.AreEqual(0F, GetOutputGain("1;1;1", x, PanningModels.ConstantPower, 1, 3, disabledOutput:=3), 0.0001F)
    End Sub


    <TestMethod>
    Public Sub OutputFactor_LinkWithoutTicks_NotInRange()
        Dim x = {-1.0, 0.0, 1.0}
        Const def = "1;1;1:0:-"

        Assert.AreEqual(0.7071F, GetOutputGain(def, x, PanningModels.ConstantPower, 1, 1), 0.0001F)
        Assert.AreEqual(0.7071F, GetOutputGain(def, x, PanningModels.ConstantPower, 1, 2), 0.0001F)
        Assert.AreEqual(0F, GetOutputGain(def, x, PanningModels.ConstantPower, 1, 3), 0.0001F)
    End Sub


    <TestMethod>
    Public Sub OutputFactor_FixedToChannels_SameOnEveryOutput()
        Dim x = {-1.0, 0.0, 1.0}

        For outputNr = 1 To 3
            Assert.AreEqual(1F, GetOutputGain("1;1;1", x, PanningModels.Fixed, 1, outputNr), 0.0001F, $"Output {outputNr}")
        Next
    End Sub


    <TestMethod>
    Public Sub OutputFactor_FixedToChannelsStereo_LinkLevelOnly()
        Dim x = {-1.0, 0.0, 1.0}

        For outputNr = 1 To 3
            For srcIdx = 0 To 1
                Assert.AreEqual(0.7071F, GetOutputGain("1;1;1", x, PanningModels.Fixed, 2, outputNr, srcIdx:=srcIdx), 0.0001F,
                                $"Output {outputNr}, channel {srcIdx + 1}")
            Next
        Next
    End Sub


    <TestMethod>
    Public Sub OutputFactor_FixedToChannelsBalanceIgnored()
        Dim x = {-1.0, 0.0, 1.0}

        For outputNr = 1 To 3
            Assert.AreEqual(1F, GetOutputGain("1;1;1", x, PanningModels.Fixed, 1, outputNr, 0.8F), 0.0001F, $"Output {outputNr}")
        Next
    End Sub


    <TestMethod>
    Public Sub Share3D_OneOfTwoTicked_FullLevel()
        Dim one = GetPositionGain("1:0:+-", 2, 0)
        Dim two = GetPositionGain("1:0:++", 2, 0)

        Assert.IsTrue(two > 0F)
        Assert.AreEqual(1.4142, one / two, 0.001)
        Assert.AreEqual(0F, GetPositionGain("1:0:+-", 2, 1))
    End Sub


    <TestMethod>
    Public Sub Share3D_TwoOfTwoTicked_ConstantPower()
        Dim mono = GetPositionGain("1:0:+", 1, 0)
        Dim two = GetPositionGain("1:0:++", 2, 0)

        Assert.IsTrue(mono > 0F)
        Assert.AreEqual(0.7071, two / mono, 0.001)
    End Sub

#End Region


#Region " Utility "

    Private Shared Sub AssertGains(expected As String, actual As Single())
        Dim exp = ParseGains(expected)

        Assert.AreEqual(exp.Length, actual.Length)

        For idx = 0 To exp.Length - 1
            Assert.AreEqual(exp(idx), actual(idx), 0.0001F, $"Channel {idx + 1}")
        Next
    End Sub

#End Region

End Class
