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
    ''' The outputs at the corners of a room of 8 x 8 m, on the floor: front left, front right, back left, back right.
    ''' </summary>
    Private Shared Function BigCorners() As IPoint3D()
        Return {
            Point3DHelper.Create(-4, 4, 0), Point3DHelper.Create(4, 4, 0),
            Point3DHelper.Create(-4, -4, 0), Point3DHelper.Create(4, -4, 0)
        }
    End Function


    ''' <summary>
    ''' A room of 8 x 8 x 3 m with an audience area reaching <paramref name="audience"/> m from the centre each way.
    ''' </summary>
    Private Shared Function BigRoom(audience As Double) As Room3D
        Return New Room3D With {
            .XLeft = 4, .XRight = 4, .YFront = 4, .YBack = 4, .ZAbove = 3, .ZBelow = 0,
            .AudienceLeft = audience, .AudienceRight = audience, .AudienceFront = audience, .AudienceBack = audience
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


    Private Shared Function GetDelay(g As ICoefficientGenerator, env As TestAudioEnvironmentStorage, output As Integer) As Single
        Return g.Generate(env.Physical(output).Channel)(0).Delay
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

        For idx = 0 To 1
            Assert.AreEqual((2 - Math.Sqrt(2)) / 343 * 1000, GetDelay(g, env, idx), 0.01)
        Next

        For idx = 2 To 3
            Assert.AreEqual((2 + Math.Sqrt(10) - 2 * Math.Sqrt(2)) / 343 * 1000, GetDelay(g, env, idx), 0.01)
        Next
    End Sub


    <TestMethod>
    Public Sub DistancePanning_OutsideRoom_ContinuousAtWall()
        Dim env = CreateEnvironment(FourCorners())
        Dim gOnWall = CreateGenerator(env, 0, 1, 0)
        Dim gOutside = CreateGenerator(env, 0, 1.001, 0)

        Dim onWall = GetCoefs(gOnWall, env, 4)
        Dim outside = GetCoefs(gOutside, env, 4)

        For idx = 0 To 3
            Assert.AreEqual(onWall(idx), outside(idx), Tolerance)
        Next

        For idx = 0 To 3
            Assert.AreEqual(GetDelay(gOnWall, env, idx), GetDelay(gOutside, env, idx), 0.01)
        Next
    End Sub


    <TestMethod>
    Public Sub DistancePanning_Stereo_OneModifierPerOutput()
        Dim env = CreateEnvironment(
            {Point3DHelper.Create(-1, 1, 0), Point3DHelper.Create(1, 1, 0)}, linkDef:="1:0:++|-1,+|-1;1:0:++|1,+|1")
        Dim g = CreateGenerator(env, 0, 1, 0, 2)

        Assert.AreEqual(1, g.Generate(env.Physical(0).Channel).Count)
        Assert.AreEqual(1, g.Generate(env.Physical(1).Channel).Count)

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

        Assert.AreEqual(1, g.Generate(env.Physical(0).Channel).Count)
        Assert.AreEqual(0, GetDelay(g, env, 0), 0.01)
        Assert.AreEqual(2 / 343 * 1000, GetDelay(g, env, 1), 0.01)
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
            Assert.AreEqual(GetDelay(mono, env, idx), GetDelay(stereo, env, idx), 0.0001)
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


    <TestMethod>
    <DataRow(0.25, 0.375, 0.0, 0.0, 0.0, 0.0, 0.0)>
    <DataRow(0.0, 0.75, 0.0, 0.0, 0.0, 5.742, 5.742)>
    <DataRow(-0.75, 0.75, 0.0, 0.0, 9.661, 9.661, 14.491)>
    <DataRow(0.0, 0.75, 1.0, 0.0, 0.0, 5.107, 5.107)>
    <DataRow(0.0, 1.0, 0.0, 0.0, 0.0, 14.415, 14.415)>
    <DataRow(-1.0, 1.0, 0.0, 0.0, 23.324, 23.324, 32.985)>
    <DataRow(0.0, 1.5, 0.0, 1.0, 1.0, 19.363, 19.363)>
    Public Sub DistancePanning_DelayZones_Delays(
        x As Double, y As Double, z As Double, fl As Double, fr As Double, bl As Double, br As Double)

        Dim env = CreateEnvironment(BigCorners(), BigRoom(2))

        Dim g = CreateGenerator(env, x, y, z)

        Assert.AreEqual(fl, GetDelay(g, env, 0), 0.01)
        Assert.AreEqual(fr, GetDelay(g, env, 1), 0.01)
        Assert.AreEqual(bl, GetDelay(g, env, 2), 0.01)
        Assert.AreEqual(br, GetDelay(g, env, 3), 0.01)
    End Sub


    <TestMethod>
    <DataRow(0.0, 1.0)>
    <DataRow(-1.0, 1.0)>
    Public Sub DistancePanning_SweepFromCentre_DelaysContinuous(dx As Double, dy As Double)
        Dim env = CreateEnvironment(BigCorners(), BigRoom(2))
        Dim previous = Enumerable.Range(0, 4).Select(Function(idx) GetDelay(CreateGenerator(env, 0, 0, 0), env, idx)).ToArray()

        For k = 1 To 600
            Dim g = CreateGenerator(env, k * dx * 0.0025, k * dy * 0.0025, 0)

            For idx = 0 To 3
                Dim delay = GetDelay(g, env, idx)

                Assert.IsTrue(Math.Abs(delay - previous(idx)) < 0.3, $"Step {k}, output {idx}: {previous(idx)} / {delay}")
                previous(idx) = delay
            Next
        Next
    End Sub


    <TestMethod>
    <DataRow(1.0, 0.0)>
    <DataRow(1.0, 1.0)>
    <DataRow(0.3, -1.0)>
    Public Sub DistancePanning_SourceShare_GrowsAlongRay(dx As Double, dy As Double)
        Dim room = BigRoom(2)
        Dim outline = DistancePanning.GetFloorOutline(BigCorners())
        Dim len = Math.Sqrt(dx * dx + dy * dy)
        Dim previous = 0.0

        For k = 0 To 800
            Dim point = Point3DHelper.Create(k * 0.01 * dx / len, k * 0.01 * dy / len, 0)
            Dim share = DistancePanning.GetSourceShare(point, room, outline)

            If k = 0 Then Assert.AreEqual(0, share, 0.0001)
            If k = 800 Then Assert.AreEqual(1, share, 0.0001)

            Assert.IsTrue(share >= previous - 0.000000000001, $"Step {k}: {previous} / {share}")
            Assert.IsTrue(share - previous <= 0.011, $"Step {k}: {previous} / {share}")
            previous = share
        Next
    End Sub


    <TestMethod>
    Public Sub DistancePanning_FloorOutline_Corners()
        Assert.AreEqual(1, DistancePanning.GetFloorOutline({Point3DHelper.Create(0, 1, 0)}).Count)
        Assert.AreEqual(2, DistancePanning.GetFloorOutline({Point3DHelper.Create(-1, 1, 0), Point3DHelper.Create(1, 1, 0)}).Count)
        Assert.AreEqual(2, DistancePanning.GetFloorOutline({
            Point3DHelper.Create(-1, 1, 0), Point3DHelper.Create(0, 1, 0), Point3DHelper.Create(1, 1, 0)
        }).Count)
        Assert.AreEqual(4, DistancePanning.GetFloorOutline(FourCorners()).Count)
        Assert.AreEqual(4, DistancePanning.GetFloorOutline(FourCorners().Append(Point3DHelper.Create(0, 0, 0)).ToArray()).Count)

        Dim twoHeights = FourCorners().Concat(FourCorners().Select(Function(p) Point3DHelper.Create(p.X, p.Y, 1))).ToArray()

        Assert.AreEqual(4, DistancePanning.GetFloorOutline(twoHeights).Count)
    End Sub


    <TestMethod>
    Public Sub DistancePanning_OutlineWithoutArea_ShareByDistance()
        Dim room = BigRoom(2)
        Dim outline = DistancePanning.GetFloorOutline({Point3DHelper.Create(-4, 4, 2), Point3DHelper.Create(4, 4, 2)})

        Assert.AreEqual(0, DistancePanning.GetSourceShare(Point3DHelper.Create(0, 1, 0), room, outline), 0.0001)
        Assert.AreEqual(0.5, DistancePanning.GetSourceShare(Point3DHelper.Create(0, 2.5, 0), room, outline), 0.0001)
        Assert.AreEqual(1, DistancePanning.GetSourceShare(Point3DHelper.Create(0, 3, 0), room, outline), 0.0001)
        Assert.AreEqual(1, DistancePanning.GetSourceShare(Point3DHelper.Create(0, 4, 0), room, outline), 0.0001)
    End Sub


    <TestMethod>
    <DataRow(0.0, 0.0, 0.0, 0.0, 0.0)>
    <DataRow(0.0025, 0.0, 0.0, 0.0, 0.0)>
    <DataRow(0.5, 3.993, 0.0, 3.993, 0.0)>
    <DataRow(1.0, 14.415, 0.0, 14.415, 0.0)>
    Public Sub DistancePanning_AudiencePoint_Delays(x As Double, fl As Double, fr As Double, bl As Double, br As Double)
        Dim env = CreateEnvironment(BigCorners(), BigRoom(0))

        Dim g = CreateGenerator(env, x, 0, 0)

        Assert.AreEqual(fl, GetDelay(g, env, 0), 0.01)
        Assert.AreEqual(fr, GetDelay(g, env, 1), 0.01)
        Assert.AreEqual(bl, GetDelay(g, env, 2), 0.01)
        Assert.AreEqual(br, GetDelay(g, env, 3), 0.01)
    End Sub


    <TestMethod>
    <DataRow(1.0, 0.0, 0.0, 0.0, 0.0)>
    <DataRow(1.25, 0.0, 0.0, 0.0, 0.0)>
    <DataRow(1.375, 8.798, 0.0, 8.798, 0.0)>
    <DataRow(1.5, 19.363, 1.0, 19.363, 1.0)>
    Public Sub DistancePanning_AudienceBeyondOutline_Delays(x As Double, fl As Double, fr As Double, bl As Double, br As Double)
        Dim env = CreateEnvironment(BigCorners(), BigRoom(5))

        Dim g = CreateGenerator(env, x, 0, 0)

        Assert.AreEqual(fl, GetDelay(g, env, 0), 0.01)
        Assert.AreEqual(fr, GetDelay(g, env, 1), 0.01)
        Assert.AreEqual(bl, GetDelay(g, env, 2), 0.01)
        Assert.AreEqual(br, GetDelay(g, env, 3), 0.01)
    End Sub


    <TestMethod>
    <DataRow(2, 0.4375, 0.0, 0.0, 0.0, 0.0, 0.0)>
    <DataRow(2, 0.0, 0.75, 0.0, 0.0, 5.742, 5.742)>
    <DataRow(2, 0.0, 1.0, 0.0, 0.0, 14.415, 14.415)>
    <DataRow(2, 0.0, 1.5, 1.0, 1.0, 19.363, 19.363)>
    <DataRow(4, 0.4375, 0.0, 0.0, 0.0, 0.0, 0.0)>
    <DataRow(4, -0.75, 0.75, 0.0, 9.661, 9.661, 14.491)>
    <DataRow(4, 0.0, 1.5, 1.0, 1.0, 19.363, 19.363)>
    Public Sub DistancePanning_MultiChannelDelayZones_DelaysOfCentre(
        channels As Integer, x As Double, y As Double, fl As Double, fr As Double, bl As Double, br As Double)

        Dim room = BigRoom(2)
        room.StereoWidth = 2
        Dim env = CreateEnvironment(BigCorners(), room)

        Dim g = CreateGenerator(env, x, y, 0, channels)
        Dim mono = CreateGenerator(env, x, y, 0)

        For idx = 0 To 3
            Assert.AreEqual(1, g.Generate(env.Physical(idx).Channel).Count)
            Assert.AreEqual(GetDelay(mono, env, idx), GetDelay(g, env, idx), 0.0001)
        Next

        Assert.AreEqual(fl, GetDelay(g, env, 0), 0.01)
        Assert.AreEqual(fr, GetDelay(g, env, 1), 0.01)
        Assert.AreEqual(bl, GetDelay(g, env, 2), 0.01)
        Assert.AreEqual(br, GetDelay(g, env, 3), 0.01)
    End Sub


    <TestMethod>
    <DataRow(2)>
    <DataRow(4)>
    Public Sub DistancePanning_MultiChannel_LevelsOfEachPoint(channels As Integer)
        Dim env = CreateEnvironment(FourCorners())
        Dim g = CreateGenerator(env, 0.2, 0.3, 0, channels)

        For ch = 0 To channels - 1
            ' The default room reaches 1 m each way: relative coordinates are metres
            Dim offset = Room3D.DefaultStereoWidth * (ch / (channels - 1.0) - 0.5)
            Dim mono = CreateGenerator(env, 0.2 + offset, 0.3, 0)

            For idx = 0 To 3
                Assert.AreEqual(GetCoef(mono, env, idx) / Math.Sqrt(channels), GetCoef(g, env, idx, ch), 0.0001,
                                $"Channel {ch}, output {idx}")
            Next
        Next
    End Sub


    <TestMethod>
    Public Sub DistancePanning_StereoMoved_BlendPairsTheOneModifier()
        Dim env = CreateEnvironment(BigCorners(), BigRoom(2))
        Dim inAudience = CreateGenerator(env, 0.25, 0.375, 0, 2).Generate(env.Physical(2).Channel)
        Dim onWall = CreateGenerator(env, 0, 1, 0, 2).Generate(env.Physical(2).Channel)

        Dim halfway = onWall.Transition(inAudience, 0.5F)

        Assert.AreEqual(1, halfway.Count)
        Assert.AreEqual((inAudience(0).Delay + onWall(0).Delay) / 2, halfway(0).Delay, 0.0001)

        For ch = 0 To 1
            Assert.AreEqual((inAudience(0).Volume(ch) + onWall(0).Volume(ch)) / 2, halfway(0).Volume(ch), 0.0001)
        Next
    End Sub

#End Region

End Class
