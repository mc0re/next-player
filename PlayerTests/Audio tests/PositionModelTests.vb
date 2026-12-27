Imports AudioChannelLibrary
Imports Common


<TestClass>
<TestCategory("3D position coefficients")>
Public Class PositionModelTests

#Region " Fields "

    Private Shared mFactory As ICoefficientGeneratorFactory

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
    ''' Create audio setup for testing.
    ''' </summary>
    ''' <param name="room"></param>
    ''' <param name="source">Virtual source's coordinates</param>
    ''' <param name="volume">Virtual source's volume</param>
    ''' <returns>
    ''' A <see cref="PositionCoefficientGenerator"/> instance.
    ''' </returns>
    Private Shared Function CreateGenerator(
        room As Room3D,
        channels As IPoint3D(),
        source As IPoint3D,
        Optional volume As Single = 1.0F
    ) As ICoefficientGenerator

        Dim linkDef = String.Join(";", Enumerable.Repeat("1", channels.Length))
        Dim env As New TestAudioEnvironmentStorage(linkDef)

        For chIdx = 0 To channels.Length - 1
            Dim ph = env.Physical(chIdx)
            ph.X = channels(chIdx).X
            ph.Y = channels(chIdx).Y
            ph.Z = channels(chIdx).Z
        Next

        env.SetRoom(room)
        mFactory = New PositionCoefficientGeneratorFactory(env.LastLogicalChannel, env, 1)

        Dim pl As New AudioPlaybackInfo With {
            .PanningModel = PanningModels.Coordinates,
            .X = CSng(source.X), .Y = CSng(source.Y), .Z = CSng(source.Z),
            .Volume = volume
        }

        Return mFactory.Create(pl)
    End Function


    Private Shared Function MoveSource(
        source As IPoint3D, Optional volume As Single = 1.0F
    ) As ICoefficientGenerator

        Dim pl As New AudioPlaybackInfo With {
            .PanningModel = PanningModels.Coordinates,
            .X = CSng(source.X), .Y = CSng(source.Y), .Z = CSng(source.Z),
            .Volume = volume
        }

        Return mFactory.Create(pl)
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub PositionCoef_1ChAt0_SrcAt0_Ok()
        Dim room As New Room3D()
        Dim g = CreateGenerator(room, {Point3DHelper.Create(0, 0, 0)}, Point3DHelper.Create(0, 0, 0))
        Dim c = g.Generate(1)
        Assert.AreEqual(1, c(0).Volume(0), VolumePrecision)
    End Sub


    <TestMethod>
    Public Sub PositionCoef_1ChAt1_SrcAt1_Ok()
        Dim room As New Room3D()
        Dim g = CreateGenerator(room, {Point3DHelper.Create(1, 0, 0)}, Point3DHelper.Create(1, 0, 0))
        Dim c = g.Generate(1)
        Assert.AreEqual(1, c(0).Volume(0), VolumePrecision)
    End Sub


    <TestMethod>
    Public Sub PositionCoef_3ChBelowSrc_SrcAt1_Ok()
        Dim room As New Room3D With {.DistanceFalloff = 6}
        Dim g = CreateGenerator(room,
                                {
                                    Point3DHelper.Create(-1, 0, 0.5),
                                    Point3DHelper.Create(1, -1, 0.5),
                                    Point3DHelper.Create(1, 1, 0.5)
                                }, Point3DHelper.Create(0, 0, 1))
        Dim c1 = g.Generate(1)
        Assert.AreEqual(0.6844, c1(0).Volume(0), VolumePrecision)
        Dim c2 = g.Generate(2)
        Assert.AreEqual(0.5156, c2(0).Volume(0), VolumePrecision)
        Dim c3 = g.Generate(3)
        Assert.AreEqual(0.5156, c3(0).Volume(0), VolumePrecision)
    End Sub


    <TestMethod>
    Public Sub PositionCoef_2Ch_MovesSmoothly()
        Dim room As New Room3D With {.DistanceFalloff = 6}
        Dim g = CreateGenerator(room,
                                {
                                    Point3DHelper.Create(-0.8, 0.5, 0.5),
                                    Point3DHelper.Create(0.8, 0.5, 0.5)
                                }, Point3DHelper.Create(-0.9, 0.5, 0.5))
        Dim a1 = g.Generate(1)
        Assert.AreEqual(0.994, a1(0).Volume(0), 0.001)
        Dim a2 = g.Generate(2)
        Assert.AreEqual(0.1098, a2(0).Volume(0), 0.001)

        g = MoveSource(Point3DHelper.Create(-0.8, 0.5, 0.5))
        Dim b1 = g.Generate(1)
        Assert.AreEqual(0.9951, b1(0).Volume(0), 0.001)
        Dim b2 = g.Generate(2)
        Assert.AreEqual(0.099, b2(0).Volume(0), 0.001)

        g = MoveSource(Point3DHelper.Create(-0.7, 0.5, 0.5))
        Dim c1 = g.Generate(1)
        Assert.AreEqual(0.9923, c1(0).Volume(0), 0.001)
        Dim c2 = g.Generate(2)
        Assert.AreEqual(0.1241, c2(0).Volume(0), 0.001)

        g = MoveSource(Point3DHelper.Create(0.9, 0.5, 0.5))
        Dim d1 = g.Generate(1)
        Assert.AreEqual(0.1098, d1(0).Volume(0), 0.001)
        Dim d2 = g.Generate(2)
        Assert.AreEqual(0.994, d2(0).Volume(0), 0.001)
    End Sub

#End Region

End Class
