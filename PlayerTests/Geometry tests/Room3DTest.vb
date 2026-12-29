Imports Common


<TestClass>
<TestCategory("Room")>
Public Class Room3DTest

    <TestMethod>
    Public Sub Room3D_XLeftChanged_HandlerSeesNewSizeAndPlane()
        Dim room As New Room3D()
        Dim oldPlane = room.XLeftPlane
        Dim oldSize = room.RoomSize
        Dim seenSize As Double
        Dim seenPlane As IPlane3D = Nothing
        AddHandler room.PropertyChanged,
            Sub(s, e)
                seenSize = room.RoomSize
                seenPlane = room.XLeftPlane
            End Sub

        room.XLeft = 5

        Assert.AreEqual(Math.Sqrt(27), seenSize, 0.000000001)
        Assert.AreNotSame(oldPlane, seenPlane)
    End Sub


    <TestMethod>
    Public Sub Room3D_AudienceSidesSet_FourAudiencePoints()
        Dim room As New Room3D()
        Assert.AreEqual(1, room.AudiencePoints.Count)

        room.SetAudienceSides(1)

        Assert.AreEqual(4, room.AudiencePoints.Count)
    End Sub


    <TestMethod>
    Public Sub Room3D_AudienceChanged_HandlerSeesNewPoints()
        Dim room As New Room3D()
        Dim before = room.AudiencePoints
        Dim seenCount As Integer
        AddHandler room.PropertyChanged, Sub(s, e) seenCount = room.AudiencePoints.Count

        room.AudienceLeft = 1

        Assert.AreEqual(2, seenCount)
    End Sub


    <TestMethod>
    Public Sub Room3D_SameValue_NoEvent()
        Dim room As New Room3D()
        Dim count = 0
        AddHandler room.PropertyChanged, Sub(s, e) count += 1

        room.XLeft = 1
        room.AudienceLeft = 0

        Assert.AreEqual(0, count)
    End Sub


    <TestMethod>
    Public Sub Room3D_CopyFrom_AllValues()
        Dim other As New Room3D With {
            .XLeft = 2, .XRight = 3, .YFront = 4, .YBack = 5, .ZAbove = 6, .ZBelow = 0.5,
            .AudienceLeft = 0.1, .AudienceRight = 0.2, .AudienceFront = 0.3, .AudienceBack = 0.4,
            .StereoWidth = 1.5, .DistanceFalloff = 6}
        Dim room As New Room3D()

        room.CopyFrom(other)

        Assert.AreEqual(2.0, room.XLeft)
        Assert.AreEqual(3.0, room.XRight)
        Assert.AreEqual(4.0, room.YFront)
        Assert.AreEqual(5.0, room.YBack)
        Assert.AreEqual(6.0, room.ZAbove)
        Assert.AreEqual(0.5, room.ZBelow)
        Assert.AreEqual(0.1, room.AudienceLeft)
        Assert.AreEqual(0.2, room.AudienceRight)
        Assert.AreEqual(0.3, room.AudienceFront)
        Assert.AreEqual(0.4, room.AudienceBack)
        Assert.AreEqual(1.5, room.StereoWidth)
        Assert.AreEqual(6.0, room.DistanceFalloff)
    End Sub

End Class
