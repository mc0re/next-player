Imports System.IO
Imports System.Xml.Serialization
Imports AudioChannelLibrary
Imports Common


<TestClass>
<TestCategory("Audio physical channel")>
Public Class AudioPhysicalChannelTests

#Region " Init and clean-up "

    <ClassInitialize>
    Public Shared Sub InitClass(ctx As TestContext)
        SetupTestIo()
    End Sub

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub AudioPhysicalChannel_LoadNonDefaultInterface_KeepsSettings()
        Dim channel As New AudioPhysicalChannel()
        channel.AudioInterfaceType = GetTypeInfo("Test stereo")
        channel.AudioInterface.Channels = 5

        Dim loaded = RoundTrip(channel)

        Assert.IsInstanceOfType(loaded.AudioInterface, GetType(TestStereoOutputInterface))
        Assert.AreEqual(5, loaded.AudioInterface.Channels)
        Assert.AreEqual("Test stereo", loaded.AudioInterfaceType.Name)
    End Sub


    <TestMethod>
    Public Sub AudioPhysicalChannel_LoadDefaultInterface_KeepsSettings()
        Dim channel As New AudioPhysicalChannel()
        channel.AudioInterface.Channels = 4

        Dim loaded = RoundTrip(channel)

        Assert.IsInstanceOfType(loaded.AudioInterface, GetType(TestMonoOutputInterface))
        Assert.AreEqual(4, loaded.AudioInterface.Channels)
        Assert.AreEqual("Test mono", loaded.AudioInterfaceType.Name)
    End Sub


    <TestMethod>
    Public Sub AudioPhysicalChannel_SetInterface_KeepsInstance()
        Dim channel As New AudioPhysicalChannel()
        Dim iface As New TestTripleOutputInterface With {.Channels = 7}
        channel.AudioInterface = iface

        Assert.AreSame(iface, channel.AudioInterface)
        Assert.AreEqual(7, channel.AudioInterface.Channels)
        Assert.AreEqual("Test triple", channel.AudioInterfaceType.Name)
    End Sub


    <TestMethod>
    Public Sub AudioPhysicalChannel_ChangeType_CreatesNewInstance()
        Dim channel As New AudioPhysicalChannel()
        channel.AudioInterface.Channels = 4
        Dim old = channel.AudioInterface

        channel.AudioInterfaceType = GetTypeInfo("Test triple")

        Assert.AreNotSame(old, channel.AudioInterface)
        Assert.IsInstanceOfType(channel.AudioInterface, GetType(TestTripleOutputInterface))
        Assert.AreEqual(3, channel.AudioInterface.Channels)
    End Sub


    <TestMethod>
    Public Sub AudioPhysicalChannel_ChangeTypeAfterLoad_CreatesNewInstance()
        Dim channel As New AudioPhysicalChannel()
        channel.AudioInterfaceType = GetTypeInfo("Test stereo")
        channel.AudioInterface.Channels = 5
        Dim loaded = RoundTrip(channel)

        loaded.AudioInterfaceType = GetTypeInfo("Test mono")

        Assert.IsInstanceOfType(loaded.AudioInterface, GetType(TestMonoOutputInterface))
        Assert.AreEqual(1, loaded.AudioInterface.Channels)
    End Sub


    <TestMethod>
    Public Sub AudioPhysicalChannel_SetSameType_KeepsInstance()
        Dim channel As New AudioPhysicalChannel()
        channel.AudioInterface.Channels = 4
        Dim old = channel.AudioInterface

        channel.AudioInterfaceType = New TypeImplementationInfo With {
            .Name = "Test mono", .ImplementingType = GetType(TestMonoOutputInterface)}

        Assert.AreSame(old, channel.AudioInterface)
        Assert.AreEqual(4, channel.AudioInterface.Channels)
    End Sub

#End Region


#Region " Utility "

    Private Shared Function GetTypeInfo(name As String) As TypeImplementationInfo
        Return AudioPhysicalChannel.AudioInterfaceTypeList.Single(Function(t) t.Name = name)
    End Function


    Private Shared Function RoundTrip(channel As AudioPhysicalChannel) As AudioPhysicalChannel
        Dim extra = {GetType(TestMonoOutputInterface), GetType(TestStereoOutputInterface), GetType(TestTripleOutputInterface)}
        Dim serializer As New XmlSerializer(GetType(AudioPhysicalChannel), extra)

        Using writer As New StringWriter()
            serializer.Serialize(writer, channel)

            Using reader As New StringReader(writer.ToString())
                Return CType(serializer.Deserialize(reader), AudioPhysicalChannel)
            End Using
        End Using
    End Function

#End Region

End Class
