Imports AudioChannelLibrary
Imports Common


<TestClass>
<TestCategory("3D position coefficients")>
Public Class DistancePanningTest

#Region " Constants "

    Private Const Tolerance = 0.002

#End Region


#Region " Init and clean-up "

    <ClassInitialize>
    Public Shared Sub InitClass(ctx As TestContext)
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub

#End Region


#Region " Test utility "

    ''' <summary>
    ''' The outputs at the corners of the room: front left, front right, back left, back right.
    ''' </summary>
    Private Shared Function FourCorners() As IPoint3D()
        Return {
            Point3DHelper.Create(-1, 1, 0), Point3DHelper.Create(1, 1, 0),
            Point3DHelper.Create(-1, -1, 0), Point3DHelper.Create(1, -1, 0)
        }
    End Function


    ''' <summary>
    ''' An environment with one output at each of the positions, linked one to one unless a link definition is given.
    ''' </summary>
    Private Shared Function CreateEnvironment(
        positions As IPoint3D(), Optional room As Room3D = Nothing, Optional linkDef As String = Nothing
    ) As TestAudioEnvironmentStorage

        linkDef = If(linkDef, String.Join(";", Enumerable.Repeat("1", positions.Length)))
        Dim env As New TestAudioEnvironmentStorage(linkDef)

        For idx = 0 To positions.Length - 1
            env.Physical(idx).X = positions(idx).X
            env.Physical(idx).Y = positions(idx).Y
            env.Physical(idx).Z = positions(idx).Z
        Next

        env.SetRoom(If(room, New Room3D()))

        Return env
    End Function


    Private Shared Function CreateGenerator(
        env As TestAudioEnvironmentStorage, x As Double, y As Double, z As Double, Optional sourceChannels As Integer = 1
    ) As ICoefficientGenerator

        Dim factory As New PositionCoefficientGeneratorFactory(env.LastLogicalChannel, env, sourceChannels)
        Dim info As New AudioPlaybackInfo With {
            .PanningModel = PanningModels.Coordinates, .X = CSng(x), .Y = CSng(y), .Z = CSng(z), .Volume = 1
        }

        Return factory.Create(info)
    End Function


    ''' <summary>
    ''' The coefficient of a source channel on an output: the sum over the modifiers of the output.
    ''' </summary>
    Private Shared Function GetCoef(
        g As ICoefficientGenerator, env As TestAudioEnvironmentStorage, output As Integer, Optional channel As Integer = 0
    ) As Single
        Return g.Generate(env.Physical(output).Channel).Sum(Function(m) m.Volume(channel))
    End Function


    Private Shared Function GetCoefs(
        g As ICoefficientGenerator, env As TestAudioEnvironmentStorage, outputs As Integer, Optional channel As Integer = 0
    ) As Single()
        Return Enumerable.Range(0, outputs).Select(Function(idx) GetCoef(g, env, idx, channel)).ToArray()
    End Function


    Private Shared Function GetDelay(
        g As ICoefficientGenerator, env As TestAudioEnvironmentStorage, output As Integer, Optional modifier As Integer = 0
    ) As Single
        Return g.Generate(env.Physical(output).Channel)(modifier).Delay
    End Function


    Private Shared Function SumOfSquares(values As IEnumerable(Of Single)) As Double
        Return values.Sum(Function(v) CDbl(v) * v)
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub DistancePanning_CentreOfFourCorners_EqualGainsPowerOne()
        Dim env = CreateEnvironment(FourCorners())
        Dim g = CreateGenerator(env, 0, 0, 0)

        Dim gains = GetCoefs(g, env, 4)

        For Each gain In gains
            Assert.AreEqual(0.5, gain, 0.0001)
        Next

        Assert.AreEqual(1, SumOfSquares(gains), 0.0001)

        For idx = 0 To 3
            Assert.AreEqual(0, GetDelay(g, env, idx), 0.01)
        Next
    End Sub


    <TestMethod>
    <DataRow(0.0)>
    <DataRow(1.0)>
    Public Sub DistancePanning_AcrossFormerDiagonal_Continuous(z As Double)
        Dim env = CreateEnvironment(FourCorners())

        Dim before = GetCoefs(CreateGenerator(env, -0.41, 0.4, z), env, 4)
        Dim after = GetCoefs(CreateGenerator(env, -0.39, 0.4, z), env, 4)

        For idx = 0 To 3
            Assert.IsTrue(Math.Abs(before(idx) - after(idx)) < 0.02, $"Output {idx}: {before(idx)} / {after(idx)}")
            Assert.IsTrue(before(idx) > 0.15, $"Output {idx}: {before(idx)}")
            Assert.IsTrue(after(idx) > 0.15, $"Output {idx}: {after(idx)}")
        Next
    End Sub


    <TestMethod>
    <DataRow(0.0, 0.0, 0.5)>
    <DataRow(0.0, 0.0, 1.0)>
    <DataRow(0.3, -0.2, 0.7)>
    Public Sub DistancePanning_Height_PowerOne(x As Double, y As Double, z As Double)
        Dim env = CreateEnvironment(FourCorners())

        Dim gains = GetCoefs(CreateGenerator(env, x, y, z), env, 4)

        Assert.AreEqual(1, SumOfSquares(gains), 0.0001)
    End Sub


    <TestMethod>
    Public Sub DistancePanning_SourceAtOutput_FiniteAndDominant()
        Dim env = CreateEnvironment(FourCorners())

        Dim atOutput = GetCoefs(CreateGenerator(env, -1, 1, 0), env, 4)

        Assert.AreEqual(1.0, atOutput(0), Tolerance)
        Assert.AreEqual(0.0196, atOutput(1), Tolerance)
        Assert.AreEqual(0.0196, atOutput(2), Tolerance)
        Assert.AreEqual(0.0099, atOutput(3), Tolerance)

        Dim near = GetCoefs(CreateGenerator(env, -0.95, 0.95, 0), env, 4)

        Assert.AreEqual(atOutput(0), near(0), 0.01)
    End Sub


    <TestMethod>
    Public Sub DistancePanning_FrontWall_BackOutputsQuieter()
        Dim env = CreateEnvironment(FourCorners())

        Dim gains = GetCoefs(CreateGenerator(env, 0, 1, 0), env, 4)

        Assert.AreEqual(0.692, gains(0), Tolerance)
        Assert.AreEqual(0.692, gains(1), Tolerance)
        Assert.AreEqual(0.147, gains(2), Tolerance)
        Assert.AreEqual(0.147, gains(3), Tolerance)
    End Sub


    <TestMethod>
    Public Sub DistancePanning_FiveOutputs_PowerOneCentreWaits()
        Dim env = CreateEnvironment({
            Point3DHelper.Create(-1, 1, 0), Point3DHelper.Create(0, 1, 0), Point3DHelper.Create(1, 1, 0),
            Point3DHelper.Create(-1, -1, 0), Point3DHelper.Create(1, -1, 0)
        })
        Dim g = CreateGenerator(env, 0, 0, 0)

        Dim gains = GetCoefs(g, env, 5)

        Assert.AreEqual(0.359, gains(0), Tolerance)
        Assert.AreEqual(0.696, gains(1), Tolerance)
        Assert.AreEqual(0.359, gains(2), Tolerance)
        Assert.AreEqual(0.359, gains(3), Tolerance)
        Assert.AreEqual(0.359, gains(4), Tolerance)
        Assert.AreEqual(1, SumOfSquares(gains), 0.0001)

        Assert.AreEqual((Math.Sqrt(2) - 1) / 343 * 1000, GetDelay(g, env, 1), 0.01)

        For Each idx In {0, 2, 3, 4}
            Assert.AreEqual(0, GetDelay(g, env, idx), 0.01)
        Next
    End Sub


    <TestMethod>
    Public Sub DistancePanning_EightOutputs_HalfHeightEqual()
        Dim positions = FourCorners().Concat(FourCorners().Select(Function(p) Point3DHelper.Create(p.X, p.Y, 1))).ToArray()
        Dim env = CreateEnvironment(positions)
        Dim g = CreateGenerator(env, 0, 0, 0.5)

        For Each gain In GetCoefs(g, env, 8)
            Assert.AreEqual(1 / Math.Sqrt(8), gain, 0.0001)
        Next

        For idx = 0 To 3
            Assert.AreEqual((Math.Sqrt(3) - Math.Sqrt(2)) / 343 * 1000, GetDelay(g, env, idx), 0.01)
            Assert.AreEqual(0, GetDelay(g, env, idx + 4), 0.01)
        Next
    End Sub


    <TestMethod>
    Public Sub DistancePanning_OutsideRoom_QuieterAndLater()
        Dim env = CreateEnvironment(FourCorners())
        Dim g = CreateGenerator(env, 0, 2, 0)

        Dim gains = GetCoefs(g, env, 4)

        Assert.AreEqual(0.356, gains(0), Tolerance)
        Assert.AreEqual(0.356, gains(1), Tolerance)
        Assert.AreEqual(0.076, gains(2), Tolerance)
        Assert.AreEqual(0.076, gains(3), Tolerance)
        Assert.AreEqual(0.5145, Math.Sqrt(SumOfSquares(gains)), 0.001)

        For idx = 0 To 3
            Assert.AreEqual((2 - Math.Sqrt(2)) / 343 * 1000, GetDelay(g, env, idx), 0.01)
        Next
    End Sub


    <TestMethod>
    Public Sub DistancePanning_OutsideRoom_ContinuousAtWall()
        Dim env = CreateEnvironment(FourCorners())

        Dim onWall = GetCoefs(CreateGenerator(env, 0, 1, 0), env, 4)
        Dim outside = GetCoefs(CreateGenerator(env, 0, 1.001, 0), env, 4)

        For idx = 0 To 3
            Assert.AreEqual(onWall(idx), outside(idx), Tolerance)
        Next
    End Sub


    <TestMethod>
    Public Sub DistancePanning_Stereo_TwoPointsPerOutput()
        Dim env = CreateEnvironment(
            {Point3DHelper.Create(-1, 1, 0), Point3DHelper.Create(1, 1, 0)}, linkDef:="1:0:++|-1,+|-1;1:0:++|1,+|1")
        Dim g = CreateGenerator(env, 0, 1, 0, 2)

        Assert.AreEqual(2, g.Generate(env.Physical(0).Channel).Count)
        Assert.AreEqual(2, g.Generate(env.Physical(1).Channel).Count)

        Assert.AreEqual(0.662, GetCoef(g, env, 0, 0), Tolerance)
        Assert.AreEqual(0.249, GetCoef(g, env, 0, 1), Tolerance)
        Assert.AreEqual(0.249, GetCoef(g, env, 1, 0), Tolerance)
        Assert.AreEqual(0.662, GetCoef(g, env, 1, 1), Tolerance)

        Assert.AreEqual(0.5, SumOfSquares(GetCoefs(g, env, 2, 0)), 0.0001)
        Assert.AreEqual(0.5, SumOfSquares(GetCoefs(g, env, 2, 1)), 0.0001)
    End Sub


    <TestMethod>
    Public Sub DistancePanning_StereoAtSide_KeepsBothChannels()
        Dim env = CreateEnvironment(
            {Point3DHelper.Create(-1, 1, 0), Point3DHelper.Create(1, 1, 0)}, linkDef:="1:0:++|-1,+|-1;1:0:++|1,+|1")
        Dim g = CreateGenerator(env, -1, 1, 0, 2)

        Assert.AreEqual(0.707, GetCoef(g, env, 0, 0), Tolerance)
        Assert.AreEqual(0.707, GetCoef(g, env, 0, 1), Tolerance)
        Assert.AreEqual(0.007, GetCoef(g, env, 1, 0), Tolerance)
        Assert.AreEqual(0.023, GetCoef(g, env, 1, 1), Tolerance)

        For idx = 0 To 1
            Assert.AreEqual((Math.Sqrt(1.25 * 1.25 + 1) - Math.Sqrt(2)) / 343 * 1000, GetDelay(g, env, idx, 0), 0.01)
            Assert.AreEqual(0, GetDelay(g, env, idx, 1), 0.01)
        Next
    End Sub


    <TestMethod>
    <DataRow(-0.5)>
    <DataRow(0.0)>
    <DataRow(0.7)>
    Public Sub DistancePanning_StereoWidthZero_MonoMix(x As Double)
        Dim env = CreateEnvironment(
            {Point3DHelper.Create(-1, 1, 0), Point3DHelper.Create(1, 1, 0)},
            New Room3D With {.StereoWidth = 0}, "1:0:++|-1,+|-1;1:0:++|1,+|1")
        Dim stereo = CreateGenerator(env, x, 1, 0, 2)
        Dim mono = CreateGenerator(env, x, 1, 0, 1)

        For idx = 0 To 1
            Dim expected = GetCoef(mono, env, idx) / Math.Sqrt(2)

            Assert.AreEqual(expected, GetCoef(stereo, env, idx, 0), 0.0001)
            Assert.AreEqual(expected, GetCoef(stereo, env, idx, 1), 0.0001)
        Next
    End Sub


    <TestMethod>
    Public Sub DistancePanning_Mono_OneModifierPerOutput()
        Dim env = CreateEnvironment(FourCorners())
        Dim g = CreateGenerator(env, 0.2, 0.3, 0)

        For idx = 0 To 3
            Assert.AreEqual(1, g.Generate(env.Physical(idx).Channel).Count)
        Next
    End Sub


    <TestMethod>
    <DataRow(6.0, -1.0, 0.0, 0.642, 0.296, 0.642, 0.296)>
    <DataRow(12.0, -1.0, 0.0, 0.692, 0.147, 0.692, 0.147)>
    <DataRow(18.0, -1.0, 0.0, 0.704, 0.069, 0.704, 0.069)>
    <DataRow(6.0, -1.0, 1.0, 0.976, 0.137, 0.137, 0.097)>
    <DataRow(12.0, -1.0, 1.0, 1.0, 0.0196, 0.0196, 0.0099)>
    <DataRow(18.0, -1.0, 1.0, 1.0, 0.0027, 0.0027, 0.001)>
    <DataRow(6.0, 0.3, 0.3, 0.457, 0.667, 0.369, 0.457)>
    <DataRow(12.0, 0.3, 0.3, 0.379, 0.807, 0.247, 0.379)>
    <DataRow(18.0, 0.3, 0.3, 0.289, 0.9, 0.153, 0.289)>
    Public Sub DistancePanning_Falloff_FourCornerGains(
        falloff As Double, x As Double, y As Double, fl As Double, fr As Double, bl As Double, br As Double)

        Dim env = CreateEnvironment(FourCorners(), New Room3D With {.DistanceFalloff = falloff})

        Dim gains = GetCoefs(CreateGenerator(env, x, y, 0), env, 4)

        Assert.AreEqual(fl, gains(0), Tolerance)
        Assert.AreEqual(fr, gains(1), Tolerance)
        Assert.AreEqual(bl, gains(2), Tolerance)
        Assert.AreEqual(br, gains(3), Tolerance)
        Assert.AreEqual(1, SumOfSquares(gains), 0.0001)
    End Sub


    <TestMethod>
    <DataRow(6.0, 6.724)>
    <DataRow(12.0, 13.449)>
    <DataRow(18.0, 20.173)>
    Public Sub DistancePanning_LeftWall_SidesApartByFalloff(falloff As Double, expectedDb As Double)
        Dim env = CreateEnvironment(FourCorners(), New Room3D With {.DistanceFalloff = falloff})

        Dim gains = GetCoefs(CreateGenerator(env, -1, 0, 0), env, 4)

        Assert.AreEqual(expectedDb, 20 * Math.Log10(gains(0) / gains(1)), 0.01)
    End Sub


    <TestMethod>
    <DataRow(3.0)>
    <DataRow(6.0)>
    <DataRow(12.0)>
    <DataRow(18.0)>
    Public Sub DistancePanning_Falloff_PowerOne(falloff As Double)
        Dim env = CreateEnvironment(FourCorners(), New Room3D With {.DistanceFalloff = falloff})
        Dim positions = {
            New Double() {0.3, -0.2, 0.7}, New Double() {-1, 1, 0}, New Double() {0, 1, 0},
            New Double() {-0.41, 0.4, 1}, New Double() {0.95, -0.3, 0.2}
        }

        For Each pos In positions
            Dim gains = GetCoefs(CreateGenerator(env, pos(0), pos(1), pos(2)), env, 4)

            Assert.AreEqual(1, SumOfSquares(gains), 0.0001, $"Position {pos(0)}, {pos(1)}, {pos(2)}")
        Next
    End Sub


    <TestMethod>
    <DataRow(3.0)>
    <DataRow(18.0)>
    Public Sub DistancePanning_FalloffLimits_Continuous(falloff As Double)
        Dim env = CreateEnvironment(FourCorners(), New Room3D With {.DistanceFalloff = falloff})
        Dim starts = {
            New Double() {-0.4, 0.4, 0}, New Double() {-1, 1, 0}, New Double() {0, 1, 0}, New Double() {0.5, -1, 0}
        }

        For Each start In starts
            Dim a = GetCoefs(CreateGenerator(env, start(0), start(1), start(2)), env, 4)
            Dim b = GetCoefs(CreateGenerator(env, start(0) + 0.001, start(1), start(2)), env, 4)

            For idx = 0 To 3
                Assert.IsTrue(Math.Abs(a(idx) - b(idx)) < 0.005,
                              $"Output {idx} at {start(0)}, {start(1)}, {start(2)}: {a(idx)} / {b(idx)}")
            Next
        Next
    End Sub

#End Region

End Class
