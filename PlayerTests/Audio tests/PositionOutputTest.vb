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
    Public Sub PositionCoef_PathDifference_DelayInMilliseconds()
        Dim env = CreateEnvironment()
        Dim factory As New PositionCoefficientGeneratorFactory(env.LastLogicalChannel, env, 1)

        ' Source at (-2.5; 4.5; 2) m; its projection onto the audience is (-2.5; 3; 0), 2.5 m away.
        ' The outputs are 3.2016 m and 7.0887 m from the projection: the nearer one waits for the farther one.
        Dim g = factory.Create(CreateInfo(-0.5F, 0.75F, 0.5F))

        Assert.AreEqual((7.0887 - 3.2016) / 343 * 1000, g.Generate(1).Single().Delay, 0.01)
        Assert.AreEqual(0, g.Generate(2).Single().Delay, 0.01)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_PositionDelay_InFrames()
        Dim env = CreateEnvironment()
        Dim info = CreateInfo(-0.5F, 0.75F, 0.5F)
        info.CoefficientGenerator = New PositionCoefficientGeneratorFactory(env.LastLogicalChannel, env, 1).Create(info)
        Dim lnk = env.GetLinks(env.LastLogicalChannel).First()
        Dim provider As New VolumeProvider(New TestInputStream(1, "1 x 4410").ToSampleProvider(), info, lnk.Physical, lnk.Link)

        Dim buf = New Single(4409) {}
        provider.Read(buf, 0, buf.Length)

        ' 11.333 ms at 44.1 kHz
        Assert.AreEqual(500, Array.FindIndex(buf, Function(s) s <> 0))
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
