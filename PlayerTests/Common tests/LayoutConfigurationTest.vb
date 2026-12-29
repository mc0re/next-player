Imports System.IO
Imports System.Xml
Imports AudioChannelLibrary
Imports Common
Imports NextPlayer


<TestClass>
<TestCategory("Audio configuration")>
Public Class LayoutConfigurationTest

    <TestInitialize>
    Public Sub Setup()
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub


    <TestMethod>
    Public Sub LayoutConfiguration_ExportShorterOverLonger_Readable()
        Dim file = TempFile()

        Try
            Dim longer As New LayoutConfiguration With {.Room = New Room3D(), .Channels = CreateChannels(6)}
            longer.Export(file)
            Dim shorter As New LayoutConfiguration With {.Room = New Room3D(), .Channels = CreateChannels(1)}
            shorter.Export(file)

            Dim doc As New XmlDocument()
            doc.Load(file)

            Assert.AreEqual(1, LayoutConfiguration.Import(file).Channels.Count)
        Finally
            IO.File.Delete(file)
        End Try
    End Sub


    <TestMethod>
    Public Sub LayoutConfiguration_ImportExported_SameOutputsAndRoom()
        Dim file = TempFile()

        Try
            Dim channels = CreateChannels(2)
            channels(1).X = 0.5F
            Dim layout As New LayoutConfiguration With {.Room = New Room3D With {.XLeft = 3}, .Channels = channels}
            layout.Export(file)

            Dim imported = LayoutConfiguration.Import(file)

            Assert.AreEqual(2, imported.Channels.Count)
            Assert.AreEqual("Out 1", imported.Channels(0).Description)
            Assert.AreEqual("Out 2", imported.Channels(1).Description)
            Assert.AreEqual(0.5F, imported.Channels(1).X)
            Assert.AreEqual(3.0, imported.Room.XLeft)
            Assert.IsInstanceOfType(imported.Channels(0).AudioInterface, GetType(WaveOutAudioInterface))
        Finally
            IO.File.Delete(file)
        End Try
    End Sub


    <TestMethod>
    Public Sub LayoutConfiguration_ImportNoLayout_Throws()
        Dim file = TempFile()

        Try
            IO.File.WriteAllText(
                file,
                "<LayoutConfiguration xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"" xmlns:xsd=""http://www.w3.org/2001/XMLSchema"" />")

            Assert.ThrowsExactly(Of InvalidDataException)(Sub() LayoutConfiguration.Import(file))
        Finally
            IO.File.Delete(file)
        End Try
    End Sub


    <TestMethod>
    Public Sub LayoutConfiguration_ApplyTo_OutputsAndRoomReplacedLinksOfKeptNumbersStay()
        Dim storage As New AudioEnvironmentStorage()
        storage.AfterLoad()
        storage.Physical.CreateNewChannel()
        storage.Physical.CreateNewChannel()
        storage.Links.CreateNewLink(1, 2)
        storage.Links.CreateNewLink(1, 3)
        Dim layout As New LayoutConfiguration With {.Room = New Room3D With {.XLeft = 4}, .Channels = CreateChannels(2)}
        Dim envRoom As New Room3D()

        layout.ApplyTo(storage, envRoom)

        Assert.AreEqual("1 2", String.Join(" ", storage.Physical.Select(Function(ph) ph.Channel)))
        Assert.AreEqual("Out 1", storage.Physical.Channel(1).Description)
        Assert.AreEqual("Out 2", storage.Physical.Channel(2).Description)
        Assert.AreEqual("1>1 1>2", String.Join(" ", storage.Links.Select(Function(l) $"{l.Logical}>{l.Physical}")))
        Assert.AreEqual(4.0, envRoom.XLeft)
    End Sub


    Private Shared Function TempFile() As String
        Return Path.Combine(Path.GetTempPath(), $"layout-{Guid.NewGuid():N}.xml")
    End Function


    Private Shared Function CreateChannels(count As Integer) As ChannelCollection(Of AudioPhysicalChannel)
        Dim channels As New ChannelCollection(Of AudioPhysicalChannel)()

        For idx = 1 To count
            Dim ph = channels.CreateNewChannel()
            ph.AudioInterface = New WaveOutAudioInterface()
            ph.Description = "Out " & ph.Channel
        Next

        Return channels
    End Function

End Class
