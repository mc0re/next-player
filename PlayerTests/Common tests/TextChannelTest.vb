Imports System.IO
Imports System.Xml.Serialization
Imports AudioChannelLibrary
Imports Common
Imports PlayerActions
Imports TextChannelLibrary


<TestClass>
<TestCategory("Text channels")>
Public Class TextChannelTest

    Private mRenderers As TestTextRendererFactory


    <TestInitialize>
    Public Sub Setup()
        mRenderers = New TestTextRendererFactory()
        InterfaceMapper.SetInstance(Of ITextRendererFactory)(mRenderers)
        InterfaceMapper.SetInstance(Of ISpeechSynthesizer)(New TestSpeechSynthesizer())
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())
        InterfaceMapper.SetType(Of ITextOutputInterface, RenderTextInterface)()
        SetupTestIo()
    End Sub


    <TestMethod>
    Public Sub TextPhysicalChannel_New_TextWindowOutput()
        Dim ph As New TextPhysicalChannel()

        Assert.AreEqual("Text output", ph.Description)
        Assert.IsTrue(ph.IsEnabled)
        Assert.IsInstanceOfType(ph.TextInterface, GetType(RenderTextInterface))
        Assert.AreEqual(GetType(RenderTextInterface), ph.TextInterfaceType.ImplementingType)
    End Sub


    <TestMethod>
    Public Sub TextEnvironmentStorage_AfterLoadEmpty_DefaultOutputAndLink()
        Dim st As New TextEnvironmentStorage()

        st.AfterLoad()

        Assert.AreEqual("1", Outputs(st))
        Assert.AreEqual("1>1", Links(st))
    End Sub


    <TestMethod>
    Public Sub TextEnvironmentStorage_AfterLoadNoOutputWithLink_DefaultOutputLinkKept()
        Dim st As New TextEnvironmentStorage()
        st.Links.Add(New TextChannelLink With {.Logical = 1, .Physical = 1})

        st.AfterLoad()

        Assert.AreEqual("1", Outputs(st))
        Assert.AreEqual("1>1", Links(st))
    End Sub


    <TestMethod>
    Public Sub TextEnvironmentStorage_AfterLoadWithOutputs_Unchanged()
        Dim st = CreateStorage(2)
        st.Links.CreateNewLink(1, 1)
        st.Links.CreateNewLink(2, 2)

        st.AfterLoad()

        Assert.AreEqual("1 2", Outputs(st))
        Assert.AreEqual("1>1 2>2", Links(st))
    End Sub


    <TestMethod>
    Public Sub TextLogicalChannel_ShowText_EnabledLinkAndOutputOnly()
        Dim st = CreateStorage(4)
        st.Links.CreateNewLink(1, 1)
        st.Links.CreateNewLink(1, 2).IsEnabled = False
        st.Links.CreateNewLink(1, 3)
        st.Links.CreateNewLink(2, 4)
        st.Physical.Channel(3).IsEnabled = False
        Dim logical As New TextLogicalChannel With {.Channel = 1}

        logical.ShowText("Hello")

        Assert.AreEqual("Hello", mRenderers.ShownText(1))
        Assert.IsNull(mRenderers.ShownText(2))
        Assert.IsNull(mRenderers.ShownText(3))
        Assert.IsNull(mRenderers.ShownText(4))
        Assert.IsTrue(logical.IsActive)

        logical.HideText()

        Assert.IsNull(mRenderers.ShownText(1))
        Assert.IsFalse(logical.IsActive)
    End Sub


    <TestMethod>
    Public Sub TextLogicalChannel_LinkWithoutOutput_Skipped()
        Dim st = CreateStorage(1)
        st.Links.CreateNewLink(1, 1)
        st.Links.CreateNewLink(1, 5)
        Dim logical As New TextLogicalChannel With {.Channel = 1}

        logical.ShowText("Hello")

        Assert.AreEqual("Hello", mRenderers.ShownText(1))
        Assert.AreEqual(1, mRenderers.Renderers.Count)
    End Sub


    <TestMethod>
    Public Sub TextLogicalChannel_SetPosition_ScrollsShownText()
        Dim st = CreateStorage(1)
        st.Links.CreateNewLink(1, 1)
        Dim logical As New TextLogicalChannel With {.Channel = 1}
        logical.ShowText("Hello")

        logical.SetPosition(0.25)

        Assert.AreEqual(0.25, mRenderers.Renderers(1).ScrollPosition)
    End Sub


    <TestMethod>
    Public Sub TextEnvironmentStorage_HideAll_EveryOutputHidden()
        Dim st = CreateStorage(2)
        st.Links.CreateNewLink(1, 1)
        st.Links.CreateNewLink(1, 2)
        Dim logical As New TextLogicalChannel With {.Channel = 1}
        logical.ShowText("Hello")

        st.HideAll()

        Assert.IsNull(mRenderers.ShownText(1))
        Assert.IsNull(mRenderers.ShownText(2))
    End Sub


    <TestMethod>
    Public Sub PlaylistEnvironment_AfterLoad_DefaultTextOutput()
        Dim env As New PlaylistEnvironmentConfiguration()

        env.AfterLoad()

        Assert.AreEqual("1", Outputs(env.TextOutput))
        Assert.AreEqual("1>1", Links(env.TextOutput))
    End Sub


    <TestMethod>
    Public Sub PlaylistEnvironment_XmlRoundTrip_TextOutputsKept()
        Dim env As New PlaylistEnvironmentConfiguration()
        env.AfterLoad()
        Dim second = env.TextOutput.Physical.CreateNewChannel()
        second.Description = "Prompter"
        second.IsEnabled = False
        With CType(second.TextInterface, RenderTextInterface)
            .Left = 100
            .Top = 50
            .Width = 640
            .Height = 120
            .FontSize = 32
            .IsDynamic = False
            .ScrollMode = ScrollModes.Vertical
        End With
        env.TextOutput.Links.CreateNewLink(2, 2).IsEnabled = False

        Dim xml = Serialize(env)
        Dim loaded = Deserialize(xml)
        loaded.AfterLoad()

        Assert.AreEqual("1 2", Outputs(loaded.TextOutput))
        Assert.AreEqual("1>1 2>2", Links(loaded.TextOutput))
        Dim ph = loaded.TextOutput.Physical.Channel(2)
        Assert.AreEqual("Prompter", ph.Description)
        Assert.IsFalse(ph.IsEnabled)
        Dim intf = CType(ph.TextInterface, RenderTextInterface)
        Assert.AreEqual(100.0, intf.Left)
        Assert.AreEqual(50.0, intf.Top)
        Assert.AreEqual(640.0, intf.Width)
        Assert.AreEqual(120.0, intf.Height)
        Assert.AreEqual(32.0, intf.FontSize)
        Assert.IsFalse(intf.IsDynamic)
        Assert.AreEqual(ScrollModes.Vertical, intf.ScrollMode)
        Assert.IsFalse(loaded.TextOutput.Links.GetLink(2, 2).IsEnabled)
        Assert.AreEqual(xml, Serialize(loaded))
    End Sub


    <TestMethod>
    Public Sub PlaylistEnvironment_Clone_TextOutputsCopied()
        Dim env As New PlaylistEnvironmentConfiguration()
        env.AfterLoad()
        CType(env.TextOutput.Physical.Channel(1).TextInterface, RenderTextInterface).Left = 77
        env.TextOutput.Physical.CreateNewChannel().Description = "Second"
        env.TextOutput.Links.CreateNewLink(1, 2)

        Dim cl = env.Clone()

        Assert.AreEqual("1 2", Outputs(cl.TextOutput))
        Assert.AreEqual("1>1 1>2", Links(cl.TextOutput))
        Assert.AreEqual("Second", cl.TextOutput.Physical.Channel(2).Description)
        Assert.AreEqual(77.0, CType(cl.TextOutput.Physical.Channel(1).TextInterface, RenderTextInterface).Left)
        Assert.AreNotSame(env.TextOutput.Physical.Channel(1), cl.TextOutput.Physical.Channel(1))
        Assert.AreNotSame(env.TextOutput.Links(0), cl.TextOutput.Links(0))
    End Sub


    <TestMethod>
    Public Sub PlaylistEnvironment_Clone_OwnTextWindowSettings()
        Dim env As New PlaylistEnvironmentConfiguration()
        env.AfterLoad()
        Dim original = CType(env.TextOutput.Physical.Channel(1).TextInterface, RenderTextInterface)

        Dim cl = env.Clone()
        Dim copy = CType(cl.TextOutput.Physical.Channel(1).TextInterface, RenderTextInterface)
        copy.Left = 300

        Assert.AreNotSame(original, copy)
        Assert.AreEqual(0.0, original.Left)
        env.TextOutput.Links.CreateNewLink(1, 1)
        InterfaceMapper.SetInstance(Of ITextEnvironmentStorage)(env.TextOutput)
        Dim logical As New TextLogicalChannel With {.Channel = 1}
        logical.ShowText("Hello")
        Assert.AreEqual("Hello", mRenderers.ShownText(1))
    End Sub


    <TestMethod>
    Public Sub PlaylistEnvironment_DeleteLastTextOutput_NotRecreated()
        Dim env As New PlaylistEnvironmentConfiguration()
        env.AfterLoad()

        env.TextOutput.Physical.RemoveChannel(1)

        Assert.AreEqual("", Outputs(env.TextOutput))
        Assert.AreEqual("", Links(env.TextOutput))
    End Sub


    <TestMethod>
    Public Sub PlaylistEnvironment_DeleteLastTextLink_NotRecreated()
        Dim env As New PlaylistEnvironmentConfiguration()
        env.AfterLoad()

        env.TextOutput.Links.DeleteLink(env.TextOutput.Links(0))

        Assert.AreEqual("1", Outputs(env.TextOutput))
        Assert.AreEqual("", Links(env.TextOutput))
    End Sub


    <TestMethod>
    Public Sub TextEnvironmentStorage_DeleteOutput_ItsLinksGo()
        Dim st = CreateStorage(2)
        st.Links.CreateNewLink(1, 1)
        st.Links.CreateNewLink(1, 2)

        st.Physical.RemoveChannel(2)
        st.Physical.CreateNewChannel()
        Dim logical As New TextLogicalChannel With {.Channel = 1}
        logical.ShowText("Hello")

        Assert.AreEqual("1>1", Links(st))
        Assert.IsNull(mRenderers.ShownText(2))
    End Sub


    <TestMethod>
    Public Sub Playlist_DeleteTextLogicalChannel_LinksGo()
        InterfaceMapper.SetInstance(Of IConfiguration)(New TestConfiguration())
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        Dim list = PlayerActionCollection.CreateEmpty()
        Dim logical = list.TextLogicalChannels.CreateNewChannel()
        list.CurrentEnvironment.TextOutput.Links.CreateNewLink(logical.Channel, 1)

        list.TextLogicalChannels.RemoveChannel(logical.Channel)

        Assert.AreEqual("1>1", Links(list.CurrentEnvironment.TextOutput))
    End Sub


    <TestMethod>
    Public Sub Playlist_TextShown_NoSavedChangeRaised()
        InterfaceMapper.SetInstance(Of IConfiguration)(New TestConfiguration())
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        Dim list = PlayerActionCollection.CreateEmpty()
        Dim logical = list.TextLogicalChannels.CreateNewChannel()
        list.CurrentEnvironment.TextOutput.Links.CreateNewLink(logical.Channel, 1)
        Dim names As New List(Of String)()
        AddHandler list.PropertyChanged, Sub(sender, args) names.Add(args.PropertyName)

        logical.ShowText("Hello")
        list.CurrentEnvironment.TextOutput.Physical(0).IsActive = True

        Assert.AreEqual("Hello", mRenderers.ShownText(1))
        Assert.AreEqual(0, names.Count, String.Join(", ", names))
    End Sub


    <TestMethod>
    Public Sub Playlist_TextChannelsRenamed_SavedChangesRaised()
        InterfaceMapper.SetInstance(Of IConfiguration)(New TestConfiguration())
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        Dim list = PlayerActionCollection.CreateEmpty()
        Dim logical = list.TextLogicalChannels.CreateNewChannel()
        list.CurrentEnvironment.TextOutput.Links.CreateNewLink(logical.Channel, 1)
        Dim names As New List(Of String)()
        AddHandler list.PropertyChanged, Sub(sender, args) names.Add(args.PropertyName)

        logical.Description = "Stage"
        list.CurrentEnvironment.TextOutput.Physical(0).Description = "Screen"

        CollectionAssert.Contains(names, NameOf(PlayerActionCollection.TextLogicalChannels))
        CollectionAssert.Contains(names, NameOf(PlayerActionCollection.EnvironmentList))
    End Sub


    <TestCleanup>
    Public Sub Cleanup()
        ' Other tests expect no configuration (SkinEditorControlTest)
        InterfaceMapper.SetInstance(Of IConfiguration)(Nothing)
    End Sub


    Private Shared Function CreateStorage(outputs As Integer) As TextEnvironmentStorage
        Dim st As New TextEnvironmentStorage()

        For idx = 1 To outputs
            st.Physical.CreateNewChannel()
        Next

        InterfaceMapper.SetInstance(Of ITextEnvironmentStorage)(st)

        Return st
    End Function


    Private Shared Function Outputs(st As TextEnvironmentStorage) As String
        Return String.Join(" ", st.Physical.Select(Function(ph) ph.Channel))
    End Function


    Private Shared Function Links(st As TextEnvironmentStorage) As String
        Return String.Join(" ", st.Links.Select(Function(lnk) $"{lnk.Logical}>{lnk.Physical}"))
    End Function


    Private Shared Function Serializer() As XmlSerializer
        Return New XmlSerializer(
            GetType(PlaylistEnvironmentConfiguration),
            {GetType(RenderTextInterface), GetType(TestMonoOutputInterface)})
    End Function


    Private Shared Function Serialize(env As PlaylistEnvironmentConfiguration) As String
        Using writer As New StringWriter()
            Serializer().Serialize(writer, env)
            Return writer.ToString()
        End Using
    End Function


    Private Shared Function Deserialize(xml As String) As PlaylistEnvironmentConfiguration
        Using reader As New StringReader(xml)
            Return CType(Serializer().Deserialize(reader), PlaylistEnvironmentConfiguration)
        End Using
    End Function

End Class
