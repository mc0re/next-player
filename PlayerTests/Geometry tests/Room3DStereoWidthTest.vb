Imports System.IO
Imports System.Xml.Serialization
Imports Common


<TestClass>
Public Class Room3DStereoWidthTest

#Region " Test utility "

    Private Shared Function Serialize(room As Room3D) As String
        Dim writer As New StringWriter()
        Dim serializer As New XmlSerializer(GetType(Room3D))
        serializer.Serialize(writer, room)

        Return writer.ToString()
    End Function


    Private Shared Function Deserialize(xml As String) As Room3D
        Dim serializer As New XmlSerializer(GetType(Room3D))

        Using reader As New StringReader(xml)
            Return CType(serializer.Deserialize(reader), Room3D)
        End Using
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub Room3D_LoadedWithoutStereoWidth_Default()
        Dim room = Deserialize("<Room3D><XLeft>2</XLeft></Room3D>")

        Assert.AreEqual(Room3D.DefaultStereoWidth, room.StereoWidth)
        Assert.AreEqual(2.0, room.XLeft)
    End Sub


    <TestMethod>
    Public Sub Room3D_StereoWidth_RoundTrip()
        Dim xml = Serialize(New Room3D With {.StereoWidth = 1.25})

        StringAssert.Contains(xml, "<StereoWidth>1.25</StereoWidth>")
        Assert.AreEqual(1.25, Deserialize(xml).StereoWidth)
    End Sub


    <TestMethod>
    Public Sub Room3D_DefaultStereoWidth_NotWritten()
        Assert.IsFalse(Serialize(New Room3D()).Contains("StereoWidth"))
    End Sub


    <TestMethod>
    Public Sub Room3D_NegativeStereoWidth_Zero()
        Dim room As New Room3D With {.StereoWidth = -1}

        Assert.AreEqual(0.0, room.StereoWidth)
    End Sub


    <TestMethod>
    Public Sub Room3D_GetAudienceCentre_MiddleOfArea()
        Dim room As New Room3D With {.AudienceLeft = 1, .AudienceRight = 3, .AudienceFront = 2, .AudienceBack = 4}

        Dim centre = room.GetAudienceCentre()

        Assert.AreEqual(1, centre.X, 0.0001)
        Assert.AreEqual(-1, centre.Y, 0.0001)
        Assert.AreEqual(0, centre.Z, 0.0001)
    End Sub

#End Region

End Class
