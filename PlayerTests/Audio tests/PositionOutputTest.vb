Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave
Imports RoomDivisionLibrary


<TestClass>
<TestCategory("3D position coefficients")>
Public Class PositionOutputTest

#Region " Init and clean-up "

    <ClassInitialize>
    Public Shared Sub InitClass(ctx As TestContext)
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub


    <TestInitialize>
    Public Sub InitTest()
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestMonoOutputInterface)()

        ' The writer of the panning tests clears what it collects
        InterfaceMapper.SetInstance(Of ITestDataWriter)(Nothing)
    End Sub

#End Region


#Region " Test utility "

    ''' <summary>
    ''' A room of 10 x 12 x 4 m with an audience of 6 x 6 m, two outputs 2 m high on the stage, at X = -4 and 4.
    ''' </summary>
    Private Shared Function CreateEnvironment() As TestAudioEnvironmentStorage
        Dim env As New TestAudioEnvironmentStorage("1;1")
        env.Physical(0).X = -4
        env.Physical(0).Y = 5
        env.Physical(0).Z = 2
        env.Physical(1).X = 4
        env.Physical(1).Y = 5
        env.Physical(1).Z = 2

        env.SetRoom(New Room3D With {
            .XLeft = 5, .XRight = 5, .YFront = 6, .YBack = 6, .ZAbove = 4, .ZBelow = 0,
            .AudienceLeft = 3, .AudienceRight = 3, .AudienceFront = 3, .AudienceBack = 3
        })

        Return env
    End Function


    ''' <summary>
    ''' The environment of <see cref="CreateEnvironment"/> with the audience off-centre: its centre is at (1; 0; 0).
    ''' </summary>
    Private Shared Function CreateOffCentreEnvironment() As TestAudioEnvironmentStorage
        Dim env = CreateEnvironment()
        env.SetRoom(New Room3D With {
            .XLeft = 5, .XRight = 5, .YFront = 6, .YBack = 6, .ZAbove = 4, .ZBelow = 0,
            .AudienceLeft = 1, .AudienceRight = 3, .AudienceFront = 3, .AudienceBack = 3
        })

        Return env
    End Function


    Private Shared Function CreateInfo(x As Single, y As Single, z As Single) As AudioPlaybackInfo
        Return New AudioPlaybackInfo With {
            .PanningModel = PanningModels.Coordinates, .X = x, .Y = y, .Z = z, .Volume = 1
        }
    End Function


    ''' <summary>
    ''' The sum of the volumes of all outputs for a source at the given relative position.
    ''' </summary>
    Private Shared Function GetTotalVolume(env As TestAudioEnvironmentStorage, x As Single, y As Single, z As Single) As Single
        Dim factory As New PositionCoefficientGeneratorFactory(env.LastLogicalChannel, env, 1)
        Dim g = factory.Create(CreateInfo(x, y, z))

        Return {1, 2}.SelectMany(Function(ch) g.Generate(ch)).Sum(Function(m) m.Volume(0))
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    <DataRow(-1.0F, 0.5F, 0.5F)>
    <DataRow(1.0F, 0.5F, 0.5F)>
    <DataRow(0.0F, 1.0F, 0.5F)>
    <DataRow(0.0F, -1.0F, 0.5F)>
    <DataRow(1.0F, 1.0F, 1.0F)>
    Public Sub PositionCoef_SourceOnWall_Audible(x As Single, y As Single, z As Single)
        Dim env = CreateEnvironment()

        Assert.IsTrue(GetTotalVolume(env, x, y, z) > 0.01)
    End Sub


    <TestMethod>
    <DataRow(0.0F, -0.9F, 0.5F)>
    <DataRow(-0.5F, -0.6F, 0.0F)>
    Public Sub PositionCoef_SourceBehindAudience_Audible(x As Single, y As Single, z As Single)
        Dim env = CreateEnvironment()

        Assert.IsTrue(GetTotalVolume(env, x, y, z) > 0.01)
    End Sub


    <TestMethod>
    Public Sub PositionCoef_DelayToAudienceCentre_NearerOutputWaits()
        Dim env = CreateOffCentreEnvironment()
        Dim factory As New PositionCoefficientGeneratorFactory(env.LastLogicalChannel, env, 1)

        ' A source in the audience area: output 1 is Sqrt(54) m from its centre, output 2 Sqrt(38) m: the nearer one waits.
        Dim g = factory.Create(CreateInfo(0.2F, 0.25F, 0.5F))

        Assert.AreEqual(0, g.Generate(1).Single().Delay, 0.01)
        Assert.AreEqual((Math.Sqrt(54) - Math.Sqrt(38)) / 343 * 1000, g.Generate(2).Single().Delay, 0.01)
    End Sub


    <TestMethod>
    Public Sub PositionCoef_SourceOnStage_NearestOutputFirst()
        Dim env = CreateOffCentreEnvironment()
        Dim factory As New PositionCoefficientGeneratorFactory(env.LastLogicalChannel, env, 1)

        Dim g = factory.Create(CreateInfo(-0.5F, 0.75F, 0.5F))

        Assert.AreEqual(0, g.Generate(1).Single().Delay, 0.01)
        Assert.AreEqual(14.397, g.Generate(2).Single().Delay, 0.01)
    End Sub


    <TestMethod>
    <DataRow(1.5F, 0.5F, 0.5F)>
    <DataRow(-1.5F, 0.5F, 0.5F)>
    <DataRow(0.0F, 1.5F, 0.5F)>
    <DataRow(0.0F, -1.5F, 0.5F)>
    <DataRow(0.5F, 0.5F, 2.0F)>
    <DataRow(2.0F, 2.0F, 0.5F)>
    Public Sub PositionCoef_SourceOutsideRoom_Audible(x As Single, y As Single, z As Single)
        Dim env = CreateEnvironment()

        Assert.IsTrue(GetTotalVolume(env, x, y, z) > 0.01)
    End Sub


    <TestMethod>
    Public Sub PositionCoef_SourceFartherOutside_Quieter()
        Dim env = CreateEnvironment()

        Dim onWall = GetTotalVolume(env, 1, 0.5F, 0.5F)
        Dim near = GetTotalVolume(env, 1.5F, 0.5F, 0.5F)
        Dim far = GetTotalVolume(env, 3, 0.5F, 0.5F)

        Assert.IsTrue(onWall > near)
        Assert.IsTrue(near > far)
        Assert.IsTrue(far > 0)
    End Sub


    <TestMethod>
    <DataRow(1.5F, 2, 1)>
    <DataRow(-1.5F, 1, 2)>
    Public Sub PositionCoef_SourceOutsideSide_ThatSideLouder(x As Single, playing As Integer, silent As Integer)
        Dim env = CreateEnvironment()
        Dim factory As New PositionCoefficientGeneratorFactory(env.LastLogicalChannel, env, 1)

        Dim g = factory.Create(CreateInfo(x, 0.5F, 0.5F))
        Dim quiet = g.Generate(silent).Sum(Function(m) m.Volume(0))

        Assert.IsTrue(quiet > 0)
        Assert.IsTrue(g.Generate(playing).Sum(Function(m) m.Volume(0)) > 3 * quiet)
    End Sub


    <TestMethod>
    Public Sub PositionCoef_SourceFartherOutside_LaterDelay()
        Dim env = CreateEnvironment()
        Dim factory As New PositionCoefficientGeneratorFactory(env.LastLogicalChannel, env, 1)

        Dim onWall = factory.Create(CreateInfo(1, 0.5F, 0.5F)).Generate(2).Single().Delay
        Dim near = factory.Create(CreateInfo(1.5F, 0.5F, 0.5F)).Generate(2).Single().Delay
        Dim far = factory.Create(CreateInfo(3, 0.5F, 0.5F)).Generate(2).Single().Delay

        Assert.AreEqual(0, onWall, 0.01)
        Assert.IsTrue(onWall < near)
        Assert.IsTrue(near < far)
    End Sub


    <TestMethod>
    <DataRow(7.0, 0.0, 1.0, 5.0, 0.0, 1.0)>
    <DataRow(-7.0, -8.0, 5.0, -5.0, -6.0, 4.0)>
    <DataRow(1.0, 2.0, -1.0, 1.0, 2.0, 0.0)>
    <DataRow(1.0, 2.0, 3.0, 1.0, 2.0, 3.0)>
    Public Sub Room3D_LimitToRoom_NearestPointInside(x As Double, y As Double, z As Double, ex As Double, ey As Double, ez As Double)
        Dim room As New Room3D With {.XLeft = 5, .XRight = 5, .YFront = 6, .YBack = 6, .ZAbove = 4, .ZBelow = 0}

        Dim p = room.LimitToRoom(Point3DHelper.Create(x, y, z))

        Assert.AreEqual(ex, p.X, 0.0001)
        Assert.AreEqual(ey, p.Y, 0.0001)
        Assert.AreEqual(ez, p.Z, 0.0001)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_PositionDelay_InFrames()
        Dim env = CreateOffCentreEnvironment()
        Dim info = CreateInfo(0.2F, 0.25F, 0.5F)
        info.CoefficientGenerator = New PositionCoefficientGeneratorFactory(env.LastLogicalChannel, env, 1).Create(info)
        Dim lnk = env.GetLinks(env.LastLogicalChannel).ElementAt(1)
        Dim provider As New TestLinkProvider(New TestInputStream(1, "1 x 4410").ToSampleProvider(), info, lnk.Physical, lnk.Link)

        Dim buf = New Single(4409) {}
        provider.Read(buf, 0, buf.Length)

        ' 3.452 ms at 44.1 kHz
        Assert.AreEqual(152,Array.FindIndex(buf, Function(s) s <> 0))
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_StereoAlikeOnBothChannels_OneTapOfSummedGains()
        Dim env = CreateOffCentreEnvironment()
        Dim info = CreateInfo(-0.5F, 0.75F, 0.5F)
        Dim generator = New PositionCoefficientGeneratorFactory(env.LastLogicalChannel, env, 2).Create(info)
        info.CoefficientGenerator = generator
        Dim lnk = env.GetLinks(env.LastLogicalChannel).ElementAt(1)
        Dim modif = generator.Generate(lnk.Physical.Channel).Single()

        ' The same impulse on both channels, after the start blend of the first read
        Dim provider As New TestLinkProvider(
            New TestInputStream(2, "0,0 x 4500; 1,1; 0,0 x 4500").ToSampleProvider(), info, lnk.Physical, lnk.Link)
        Dim buf = New Single(4409) {}
        provider.Read(buf, 0, buf.Length)
        provider.Read(buf, 0, buf.Length)

        Dim taps = Enumerable.Range(0, buf.Length).Where(Function(idx) buf(idx) <> 0).ToList()

        Assert.AreEqual(1, taps.Count)
        Assert.AreEqual(4500 + CInt(Math.Round(modif.Delay * 44.1)) - 4410, taps(0))
        Assert.AreEqual(modif.Volume(0) + modif.Volume(1), buf(taps(0)), 0.0001)
    End Sub


    <TestMethod>
    <DataRow(4.0, 0.0)>
    <DataRow(-4.0, 3.0)>
    <DataRow(0.0, -3.0)>
    Public Sub Room2D_PointOnWall_InsideRoom(x As Double, y As Double)
        Dim room As New Room2D(4, 4, 3, 3, 2, 2, 2, 2)
        Dim layout As New Room2DLayouter(Of Integer)()
        layout.PrepareLayout(room, {Point2DHelper.Create(0, 1, {1})})

        TestAssert.AreEqual({1}, layout.GetReferences(Point2DHelper.Create(x, y)))
    End Sub

#End Region

End Class
