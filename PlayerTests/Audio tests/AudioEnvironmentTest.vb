Imports System.ComponentModel
Imports System.IO
Imports System.Xml.Serialization
Imports AudioChannelLibrary
Imports Common
Imports PlayerActions
Imports TextChannelLibrary


<TestClass>
<TestCategory("Audio configuration")>
Public Class AudioEnvironmentTest

    Private Const OldEnvironmentXml =
        "<PlaylistEnvironmentConfiguration xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"">" &
        "<Name>Headset</Name><MachineId>A:B:C:D</MachineId><MachineName>OLD-PC</MachineName>" &
        "<AudioOutput><Physical>" &
        "<AudioPhysicalChannel><Channel>1</Channel><Description>Left</Description><IsEnabled>true</IsEnabled>" &
        "<AudioInterface xsi:type=""WaveOutAudioInterface""><Channels>2</Channels><DeviceNumber>-1</DeviceNumber></AudioInterface>" &
        "<DeviceChannel>1</DeviceChannel><Volume>1</Volume><Delay>0</Delay><ReversedPhase>false</ReversedPhase>" &
        "<X>-1</X><Y>0</Y><Z>0</Z></AudioPhysicalChannel>" &
        "<AudioPhysicalChannel><Channel>2</Channel><Description>Right</Description><IsEnabled>true</IsEnabled>" &
        "<AudioInterface xsi:type=""WaveOutAudioInterface""><Channels>2</Channels><DeviceNumber>-1</DeviceNumber></AudioInterface>" &
        "<DeviceChannel>2</DeviceChannel><Volume>1</Volume><Delay>0</Delay><ReversedPhase>false</ReversedPhase>" &
        "<X>1</X><Y>0</Y><Z>0</Z></AudioPhysicalChannel>" &
        "</Physical>" &
        "<Links><IsEnabled>true</IsEnabled><Logical>1</Logical><Physical>1</Physical><Volume>0.5</Volume><Delay>0</Delay>" &
        "<ReversedPhase>false</ReversedPhase><MappingCollection>" &
        "<AudioChannelLinkMapping><NofChannels>2</NofChannels><Panning>-1</Panning><MappingList>" &
        "<AudioChannelMappingItem><IsSet>true</IsSet></AudioChannelMappingItem>" &
        "<AudioChannelMappingItem><IsSet>true</IsSet></AudioChannelMappingItem></MappingList></AudioChannelLinkMapping>" &
        "<AudioChannelLinkMapping><NofChannels>1</NofChannels><Panning>-1</Panning><MappingList>" &
        "<AudioChannelMappingItem><IsSet>true</IsSet></AudioChannelMappingItem></MappingList></AudioChannelLinkMapping>" &
        "</MappingCollection></Links>" &
        "<Links><IsEnabled>true</IsEnabled><Logical>1</Logical><Physical>2</Physical><Volume>1</Volume><Delay>0</Delay>" &
        "<ReversedPhase>false</ReversedPhase></Links>" &
        "<Links><IsEnabled>true</IsEnabled><Logical>2</Logical><Physical>3</Physical><Volume>1</Volume><Delay>0</Delay>" &
        "<ReversedPhase>false</ReversedPhase></Links>" &
        "<Links><IsEnabled>true</IsEnabled><Logical>1</Logical><Physical>1</Physical><Volume>1</Volume><Delay>0</Delay>" &
        "<ReversedPhase>false</ReversedPhase></Links>" &
        "</AudioOutput>" &
        "<TextOutput><Physical /><Links><IsEnabled>true</IsEnabled><Logical>1</Logical><Physical>1</Physical></Links></TextOutput>" &
        "<Room><XLeft>2</XLeft><XRight>2</XRight><YFront>2</YFront><YBack>1</YBack><ZAbove>2</ZAbove><ZBelow>1</ZBelow>" &
        "<AudienceLeft>0</AudienceLeft><AudienceRight>0</AudienceRight><AudienceFront>0</AudienceFront>" &
        "<AudienceBack>0</AudienceBack></Room>" &
        "</PlaylistEnvironmentConfiguration>"


    Private mLog As TestMessageLog


    <TestInitialize>
    Public Sub Setup()
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
        InterfaceMapper.SetInstance(Of IConfiguration)(New TestConfiguration())
        InterfaceMapper.SetInstance(Of ISpeechSynthesizer)(New TestSpeechSynthesizer())
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        InterfaceMapper.SetType(Of ITextOutputInterface, RenderTextInterface)()
        SetupTestIo()
        ' Two outputs by default, as a stereo Wave Out device gives
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestStereoOutputInterface)()
    End Sub


    <TestCleanup>
    Public Sub Cleanup()
        AudioPhysicalChannel.StopAllTestSounds()
        ' Other tests expect no configuration (SkinEditorControlTest)
        InterfaceMapper.SetInstance(Of IConfiguration)(Nothing)
        InterfaceMapper.SetInstance(Of IVoiceConfiguration)(Nothing)
    End Sub


    <TestMethod>
    Public Sub Environment_New_DefaultOutputsAndLinks()
        Dim env = CreateEnvironment()

        Assert.AreEqual("1 2", Outputs(env.AudioOutput))
        Assert.AreEqual("1>1 1>2", Links(env.AudioOutput))
        Assert.AreEqual(-1.0F, env.AudioOutput.Links(0).GetOrCreateMapping(2).Panning)
        Assert.AreEqual(1.0F, env.AudioOutput.Links(1).GetOrCreateMapping(2).Panning)
    End Sub


    <TestMethod>
    Public Sub Environment_DeleteEveryLink_NoDefaultsBack()
        Dim env = CreateEnvironment()
        Dim st = env.AudioOutput

        For Each lnk In st.Links.ToList()
            st.Links.DeleteLink(lnk)
        Next

        Assert.AreEqual("", Links(st))
        Assert.AreEqual("1 2", Outputs(st))
    End Sub


    <TestMethod>
    Public Sub Environment_CreateExistingLink_NoDuplicate()
        Dim env = CreateEnvironment()
        Dim st = env.AudioOutput
        Dim existing = st.Links.GetLink(1, 1)

        Dim created = st.Links.CreateNewLink(1, 1)

        Assert.AreSame(existing, created)
        Assert.AreEqual("1>1 1>2", Links(st))
    End Sub


    <TestMethod>
    Public Sub Environment_LinkAfterDeletingAll_GeneratorsCreated()
        Dim env = CreateEnvironment()
        Dim st = env.AudioOutput

        For Each lnk In st.Links.ToList()
            st.Links.DeleteLink(lnk)
        Next

        st.Links.CreateNewLink(1, 1)

        Assert.AreEqual("1>1", Links(st))
        Assert.IsNotNull(New PanningCoefficientGeneratorFactory(1, st, 2).Create(New AudioPlaybackInfo()))
        Assert.IsNotNull(New PositionCoefficientGeneratorFactory(1, st, 2).Create(New AudioPlaybackInfo()))
    End Sub


    <TestMethod>
    Public Sub Environment_ListenerRebuildsGenerator_ClicksAddOneLink()
        Dim env = CreateEnvironment()
        Dim st = env.AudioOutput

        For Each lnk In st.Links.ToList()
            st.Links.DeleteLink(lnk)
        Next

        AddHandler CType(st, INotifyPropertyChanged).PropertyChanged,
            Sub(s, e) Call New PanningCoefficientGeneratorFactory(1, st, 2).Create(New AudioPlaybackInfo())

        For click = 1 To 3
            st.Links.CreateNewLink(1, 1)
        Next

        Assert.AreEqual("1>1", Links(st))
    End Sub


    <TestMethod>
    Public Sub Environment_DuplicateLinks_OnePerOutputUntilLoadRemovesThem()
        Dim st As New AudioEnvironmentStorage()
        st.Physical.CreateNewChannel()
        st.Physical.CreateNewChannel()
        st.Links.Add(New AudioChannelLink With {.Logical = 1, .Physical = 1})
        st.Links.Add(New AudioChannelLink With {.Logical = 1, .Physical = 1, .Volume = 0.5F})
        st.Links.Add(New AudioChannelLink With {.Logical = 1, .Physical = 2})

        Assert.AreEqual(2, st.GetLinks(1).Count)

        st.AfterLoad()

        Assert.AreEqual("1>1 1>2", Links(st))
        Assert.AreEqual(1.0F, st.Links(0).Volume)
        Assert.IsNotNull(New PanningCoefficientGeneratorFactory(1, st, 2).Create(New AudioPlaybackInfo()))
    End Sub


    <TestMethod>
    Public Sub Environment_DeleteEveryOutput_StaysEmpty()
        Dim env = CreateEnvironment()
        Dim st = env.AudioOutput

        For Each ph In st.Physical.ToList()
            st.Physical.RemoveChannel(ph.Channel)
        Next

        Assert.AreEqual("", Outputs(st))
        Assert.AreEqual("", Links(st))
    End Sub


    <TestMethod>
    Public Sub Environment_EmptiedAndMadeCurrentAgain_NoDefaultsBack()
        Dim env = CreateEnvironment()
        Dim st = env.AudioOutput

        For Each ph In st.Physical.ToList()
            st.Physical.RemoveChannel(ph.Channel)
        Next

        env.AfterLoad()

        Assert.AreEqual("", Outputs(st))
    End Sub


    <TestMethod>
    Public Sub Environment_DeleteOutput_ItsLinksGo()
        Dim env = CreateEnvironment()
        Dim st = env.AudioOutput
        st.Physical.CreateNewChannel()
        CType(st.Links.CreateNewLink(1, 3), AudioChannelLink).Volume = 0.2F

        st.Physical.RemoveChannel(3)
        Dim added = st.Physical.CreateNewChannel()

        Assert.AreEqual(3, added.Channel)
        Assert.AreEqual("1>1 1>2", Links(st))
        Assert.AreEqual("1 2", String.Join(" ", st.GetLinks(1).Select(Function(l) l.Physical.Channel)))
    End Sub


    <TestMethod>
    Public Sub Environment_OldFormat_LoadsCleaned()
        Dim env = Deserialize(OldEnvironmentXml)

        env.AfterLoad()

        Assert.AreEqual("1 2", Outputs(env.AudioOutput))
        Assert.AreEqual("Left", env.AudioOutput.Physical.Channel(1).Description)
        Assert.AreEqual(-1, CType(env.AudioOutput.Physical.Channel(1).AudioInterface, WaveOutAudioInterface).DeviceNumber)
        Assert.AreEqual("1>1 1>2", Links(env.AudioOutput))
        Assert.AreEqual(0.5F, env.AudioOutput.Links(0).Volume)
        Assert.AreEqual(-1.0F, env.AudioOutput.Links(0).GetMappingOrDefault(6).Panning)
        Assert.AreEqual("1", String.Join(" ", env.TextOutput.Physical.Select(Function(ph) ph.Channel)))
        Assert.AreEqual(1, env.TextOutput.Links.Count)
        Assert.AreEqual(2.0, env.Room.XLeft)
    End Sub


    <TestMethod>
    Public Sub Environment_OldWaveOutNumberWithoutName_DeviceNamedOnce()
        Dim xml = OldEnvironmentXml.Replace("<DeviceNumber>-1</DeviceNumber>", "<DeviceNumber>0</DeviceNumber>")

        Dim env = Deserialize(xml)
        env.AfterLoad()

        Dim name = New WaveOutAudioInterface With {.DeviceNumber = 0}.DeviceName
        Dim expected = If(name Is Nothing,
                          New String() {},
                          {$"Physical channel 'Left' uses device '{name}'.", $"Physical channel 'Right' uses device '{name}'."})
        CollectionAssert.AreEqual(expected, mLog.Informations.ToArray())

        env.AudioOutput.AfterLoad()

        CollectionAssert.AreEqual(expected, mLog.Informations.ToArray())
    End Sub


    <TestMethod>
    Public Sub Environment_WaveOutWithSavedName_NoDeviceMessage()
        Dim xml = OldEnvironmentXml.Replace(
            "<DeviceNumber>-1</DeviceNumber>", "<DeviceNumber>0</DeviceNumber><DeviceName>USB Audio</DeviceName>")

        Dim env = Deserialize(xml)
        env.AfterLoad()

        Assert.AreEqual(0, mLog.Informations.Count)
    End Sub


    <TestMethod>
    Public Sub Environment_XmlRoundTrip_SameXmlAndDefaultMappings()
        Dim env = CreateEnvironment()
        env.AudioOutput.Physical.Channel(2).AudioInterface = New WaveOutAudioInterface With {
            .DeviceNumber = 50, .DeviceName = "USB Audio"}

        Dim xml = Serialize(env)
        Dim loaded = Deserialize(xml)
        loaded.AfterLoad()

        Assert.AreEqual(xml, Serialize(loaded))
        Assert.AreEqual("USB Audio", CType(loaded.AudioOutput.Physical.Channel(2).AudioInterface, WaveOutAudioInterface).DeviceName)

        For idx = 0 To env.AudioOutput.Links.Count - 1
            Dim fresh = env.AudioOutput.Links(idx)
            Dim again = loaded.AudioOutput.Links(idx)
            Assert.AreEqual(fresh.GetMappingOrDefault(6).Panning, again.GetMappingOrDefault(6).Panning, $"link {idx}, 6 channels")

            fresh.MaxInputs = 4
            again.MaxInputs = 4
            Assert.AreEqual(Pannings(fresh), Pannings(again), $"link {idx}, 4 inputs")
        Next
    End Sub


    <TestMethod>
    Public Sub Environment_ClickedLink_CentrePanning()
        Dim env = CreateEnvironment()
        env.AudioOutput.Physical.CreateNewChannel()

        Dim clicked = CType(env.AudioOutput.Links.CreateNewLink(1, 3), AudioChannelLink)

        Assert.AreEqual("2:0 1:0", Pannings(clicked))
    End Sub


    <TestMethod>
    Public Sub Environment_ClickedLinkOneOutput_Centre()
        Dim env = CreateEnvironment()
        DeleteLinks(env.AudioOutput)

        Dim clicked = CType(env.AudioOutput.Links.CreateNewLink(1, 2), AudioChannelLink)

        Assert.AreEqual(0F, clicked.GetOrCreateMapping(1).Panning, 0.0001F)
        Assert.AreEqual(0F, clicked.GetOrCreateMapping(2).Panning, 0.0001F)
    End Sub


    <TestMethod>
    Public Sub Environment_ClickedLinkTwoOutputs_OutputPlace()
        Dim env = CreateEnvironment()
        env.AudioOutput.Links.DeleteLink(env.AudioOutput.Links.GetLink(1, 2))

        Dim clicked = CType(env.AudioOutput.Links.CreateNewLink(1, 2), AudioChannelLink)

        Assert.AreEqual(1F, clicked.GetOrCreateMapping(1).Panning, 0.0001F)
        Assert.AreEqual(1F, clicked.GetOrCreateMapping(2).Panning, 0.0001F)
    End Sub


    <TestMethod>
    Public Sub Environment_ClickedLinkTwoOutputsLeft_OutputPlace()
        Dim env = CreateEnvironment()
        env.AudioOutput.Links.DeleteLink(env.AudioOutput.Links.GetLink(1, 1))

        Dim clicked = CType(env.AudioOutput.Links.CreateNewLink(1, 1), AudioChannelLink)

        Assert.AreEqual(-1F, clicked.GetOrCreateMapping(1).Panning, 0.0001F)
        Assert.AreEqual(-1F, clicked.GetOrCreateMapping(2).Panning, 0.0001F)
    End Sub


    <TestMethod>
    Public Sub Environment_ClickedLinkThreeOutputs_OutputPlace()
        Dim env = CreateEnvironment()
        Dim third = env.AudioOutput.Physical.CreateNewChannel()
        third.X = 0.5

        Dim clicked = CType(env.AudioOutput.Links.CreateNewLink(1, 3), AudioChannelLink)

        Assert.AreEqual(0.5F, clicked.GetOrCreateMapping(1).Panning, 0.0001F)
        Assert.AreEqual(0.5F, clicked.GetOrCreateMapping(2).Panning, 0.0001F)
        Assert.AreEqual(-1F, env.AudioOutput.Links(0).GetOrCreateMapping(1).Panning, 0.0001F)
        Assert.AreEqual(1F, env.AudioOutput.Links(1).GetOrCreateMapping(2).Panning, 0.0001F)

        third.X = -1

        Assert.AreEqual(0.5F, clicked.GetOrCreateMapping(1).Panning, 0.0001F)
        Assert.AreEqual(0.5F, clicked.GetOrCreateMapping(2).Panning, 0.0001F)
    End Sub


    <TestMethod>
    Public Sub Environment_ClickedLinkEqualX_Centre()
        Dim env = CreateEnvironment()
        env.AudioOutput.Physical.Channel(1).X = 0.3
        env.AudioOutput.Physical.Channel(2).X = 0.3
        env.AudioOutput.Physical.CreateNewChannel().X = 0.3

        Dim clicked = CType(env.AudioOutput.Links.CreateNewLink(1, 3), AudioChannelLink)

        Assert.AreEqual(0F, clicked.GetOrCreateMapping(1).Panning, 0.0001F)
        Assert.AreEqual(0F, clicked.GetOrCreateMapping(2).Panning, 0.0001F)
    End Sub


    <TestMethod>
    Public Sub Environment_ClickedLinkDisabledOutput_NotCounted()
        Dim env = CreateEnvironment()
        env.AudioOutput.Physical.Channel(2).IsEnabled = False
        env.AudioOutput.Physical.CreateNewChannel().X = 0

        Dim clicked = CType(env.AudioOutput.Links.CreateNewLink(1, 3), AudioChannelLink)

        Assert.AreEqual(1F, clicked.GetOrCreateMapping(1).Panning, 0.0001F)
        Assert.AreEqual(1F, clicked.GetOrCreateMapping(2).Panning, 0.0001F)
    End Sub


    <TestMethod>
    Public Sub Environment_NewThreeChannelDevice_LinksSpread()
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestTripleOutputInterface)()

        Dim env = CreateEnvironment()

        Assert.AreEqual("1>1 1>2 1>3", Links(env.AudioOutput))
        Assert.AreEqual(-1F, env.AudioOutput.Links(0).GetOrCreateMapping(2).Panning, 0.0001F)
        Assert.AreEqual(0F, env.AudioOutput.Links(1).GetOrCreateMapping(2).Panning, 0.0001F)
        Assert.AreEqual(1F, env.AudioOutput.Links(2).GetOrCreateMapping(2).Panning, 0.0001F)
    End Sub


    <TestMethod>
    Public Sub Environment_Clone_IndependentOutputsAndLinks()
        Dim env = CreateEnvironment()
        Dim cl = env.Clone()
        Dim original = env.AudioOutput.Links(0)
        Dim copy = cl.AudioOutput.Links(0)

        Assert.AreNotSame(env.AudioOutput.Physical.Channel(1).AudioInterface, cl.AudioOutput.Physical.Channel(1).AudioInterface)
        Assert.AreNotSame(original.MappingCollection, copy.MappingCollection)
        Assert.AreNotSame(original.MappingCollection(0), copy.MappingCollection(0))
        Assert.AreNotSame(original.MappingCollection(0).MappingList, copy.MappingCollection(0).MappingList)
        Assert.AreNotSame(env.TextOutput.Physical.Channel(1).TextInterface, cl.TextOutput.Physical.Channel(1).TextInterface)

        cl.AudioOutput.Physical.Channel(1).AudioInterface.Channels = 7
        copy.MappingCollection(0).MappingList(0).IsSet = False
        copy.MappingCollection(0).Panning = 0.25F
        cl.AfterLoad()
        copy.MaxInputs = 4

        Assert.AreEqual(2, env.AudioOutput.Physical.Channel(1).AudioInterface.Channels)
        Assert.IsTrue(original.MappingCollection(0).MappingList(0).IsSet)
        Assert.AreEqual(-1.0F, original.MappingCollection(0).Panning)
        Assert.AreEqual(2, original.MappingCollection.Count)
        Assert.AreEqual("2:-1 1:-1", Pannings(original))
        Assert.AreEqual(4, copy.MappingCollection.Count)
    End Sub


    <TestMethod>
    Public Sub Link_MaxInputsListenerThrows_NextSetWorks()
        Dim env = CreateEnvironment()
        Dim lnk = env.AudioOutput.Links(0)
        Dim isThrowing = True
        AddHandler CType(lnk, INotifyPropertyChanged).PropertyChanged,
            Sub(s, e)
                If isThrowing Then Throw New InvalidOperationException("listener")
            End Sub

        Assert.ThrowsExactly(Of InvalidOperationException)(Sub() lnk.MaxInputs = 4)
        isThrowing = False
        lnk.MaxInputs = 6

        Assert.AreEqual(6, lnk.MaxInputs)
        Assert.AreEqual(6, lnk.MappingCollection.Count)
    End Sub


    <TestMethod>
    Public Sub Playlist_DeleteLogicalChannel_LinksGoInEveryEnvironment()
        Dim list = PlayerActionCollection.CreateEmpty()
        Dim show As New PlaylistEnvironmentConfiguration With {.Name = "Show"}
        show.AudioOutput.Physical.CreateNewChannel()
        list.EnvironmentList.Add(show)
        Dim logical = list.AudioLogicalChannels.CreateNewChannel()
        list.CurrentEnvironment.AudioOutput.Links.CreateNewLink(logical.Channel, 1)
        show.AudioOutput.Links.CreateNewLink(logical.Channel, 1)

        list.AudioLogicalChannels.RemoveChannel(logical.Channel)

        Assert.AreEqual("1>1 1>2", Links(list.CurrentEnvironment.AudioOutput))
        Assert.AreEqual("", Links(show.AudioOutput))
    End Sub


    <TestMethod>
    Public Sub Playlist_LoadDuplicateEnvironmentsAndInvalidLinks_Cleaned()
        Dim list As New PlayerActionCollection()
        Dim first = CreateSavedEnvironment("Full room", "First")
        Dim second = CreateSavedEnvironment("Full room", "Second")
        Dim other = CreateSavedEnvironment("Full room", "Other")
        other.MachineId = "AAAA:BBBB:CCCC:DDDD"
        other.MachineName = "OTHER-PC"
        other.AudioOutput.Links.Add(New AudioChannelLink With {.Logical = 1, .Physical = 5})
        other.AudioOutput.Links.Add(New AudioChannelLink With {.Logical = 3, .Physical = 1})
        list.EnvironmentList.Add(first)
        list.EnvironmentList.Add(second)
        list.EnvironmentList.Add(other)
        Dim fileName = Path.Combine(Path.GetTempPath(), $"environments-{Guid.NewGuid():N}.tpl")

        Try
            Using strm = File.Create(fileName)
                list.Save(strm, fileName)
            End Using

            Dim loaded = PlayerActionCollection.LoadFromFile(fileName)

            Assert.IsNotNull(loaded, String.Join("; ", mLog.FileErrors))
            Dim rooms = loaded.EnvironmentList.Where(Function(e) e.Name = "Full room").ToList()
            Assert.AreEqual(2, rooms.Count)
            Assert.AreEqual("First", rooms(0).AudioOutput.Physical.Channel(1).Description)
            Assert.AreEqual("OTHER-PC", rooms(1).MachineName)
            Assert.AreEqual("1>1", Links(rooms(1).AudioOutput))
        Finally
            File.Delete(fileName)
        End Try
    End Sub


    <TestMethod>
    Public Sub Playlist_LoadWithoutCurrentEnvironment_OwnEnvironmentChosen()
        Dim config As New TestConfiguration With {.EnvironmentName = "Show A"}
        InterfaceMapper.SetInstance(Of IConfiguration)(config)

        Dim loaded = SaveAndLoad(
            OnOtherComputer(CreateSavedEnvironment("Tour", "Other")), CreateSavedEnvironment("Hall", "Own hall"))

        Assert.AreEqual("Hall", loaded.EnvironmentName)
        Assert.AreEqual("Hall", config.EnvironmentName)
        Assert.AreEqual("Own hall", loaded.CurrentEnvironment.AudioOutput.Physical.Channel(1).Description)
        Assert.AreEqual("Tour, Hall", Names(loaded))
        Assert.AreEqual("Tour, Hall", String.Join(", ", config.LoadedEnvironmentNames))
    End Sub


    <TestMethod>
    Public Sub Playlist_LoadWithCurrentEnvironment_FirstChosen()
        Dim config As New TestConfiguration With {.EnvironmentName = "Show"}
        InterfaceMapper.SetInstance(Of IConfiguration)(config)

        Dim loaded = SaveAndLoad(
            CreateSavedEnvironment("Default", "Own default"), CreateSavedEnvironment("Show", "Own show"))

        Assert.AreEqual("Default", loaded.EnvironmentName)
        Assert.AreEqual("Default", config.EnvironmentName)
        Assert.AreEqual("Own default", loaded.CurrentEnvironment.AudioOutput.Physical.Channel(1).Description)
        Assert.AreEqual("Default, Show", Names(loaded))
    End Sub


    <TestMethod>
    Public Sub Playlist_LoadOwnEnvironmentAfterOthers_FirstOwnChosen()
        Dim config As New TestConfiguration With {.EnvironmentName = "Show"}
        InterfaceMapper.SetInstance(Of IConfiguration)(config)

        Dim loaded = SaveAndLoad(
            OnOtherComputer(CreateSavedEnvironment("Tour", "Other tour")),
            CreateSavedEnvironment("Hall", "Own hall"),
            CreateSavedEnvironment("Show", "Own show"))

        Assert.AreEqual("Hall", loaded.EnvironmentName)
        Assert.AreEqual("Own hall", loaded.CurrentEnvironment.AudioOutput.Physical.Channel(1).Description)
    End Sub


    <TestMethod>
    Public Sub Playlist_EnvironmentMovedSavedAndLoaded_NewFirstOpens()
        Dim config As New TestConfiguration With {.EnvironmentName = "Default"}
        InterfaceMapper.SetInstance(Of IConfiguration)(config)
        Dim first = SaveAndLoad(
            CreateSavedEnvironment("Default", "Own default"), CreateSavedEnvironment("Show", "Own show"))
        Dim fileName = Path.Combine(Path.GetTempPath(), $"environments-{Guid.NewGuid():N}.tpl")

        Try
            Using strm = File.Create(fileName)
                first.Save(strm, fileName)
            End Using

            Assert.IsFalse(first.IsSaveNeeded)

            first.EnvironmentList.MoveName("Show", -1)

            Assert.IsTrue(first.IsSaveNeeded)

            Using strm = File.Create(fileName)
                first.Save(strm, fileName)
            End Using

            Dim loaded = PlayerActionCollection.LoadFromFile(fileName)

            Assert.IsNotNull(loaded, String.Join("; ", mLog.FileErrors))
            Assert.AreEqual("Show, Default", Names(loaded))
            Assert.AreEqual("Show", loaded.EnvironmentName)
            Assert.AreEqual("Show", config.EnvironmentName)
        Finally
            File.Delete(fileName)
        End Try
    End Sub


    <TestMethod>
    Public Sub Playlist_LoadCurrentOnlyForOtherComputer_OwnEnvironmentChosen()
        Dim config As New TestConfiguration With {.EnvironmentName = "Show"}
        InterfaceMapper.SetInstance(Of IConfiguration)(config)

        Dim loaded = SaveAndLoad(
            OnOtherComputer(CreateSavedEnvironment("Show", "Other show")), CreateSavedEnvironment("Default", "Own default"))

        Assert.AreEqual("Default", loaded.EnvironmentName)
        Assert.AreEqual("Default", config.EnvironmentName)
        Assert.AreEqual("Own default", loaded.CurrentEnvironment.AudioOutput.Physical.Channel(1).Description)
        Assert.AreEqual("Show, Default", Names(loaded))
    End Sub


    <TestMethod>
    Public Sub Playlist_LoadNoneForThisComputer_FirstNameAddedForIt()
        Dim config As New TestConfiguration With {.EnvironmentName = "Show"}
        InterfaceMapper.SetInstance(Of IConfiguration)(config)

        Dim loaded = SaveAndLoad(
            OnOtherComputer(CreateSavedEnvironment("Hall", "Other hall")),
            OnOtherComputer(CreateSavedEnvironment("Show", "Other show")))

        Assert.AreEqual("Hall", loaded.EnvironmentName)
        Assert.AreEqual("Hall", config.EnvironmentName)
        Assert.AreEqual("Hall, Show, Hall", Names(loaded))
        Assert.AreEqual(System.Environment.MachineName, loaded.CurrentEnvironment.MachineName)
    End Sub


    <TestMethod>
    Public Sub Playlist_LoadSecondPlaylist_OnlyItsOwnEnvironments()
        Dim config As New TestConfiguration With {.EnvironmentName = "Default"}
        InterfaceMapper.SetInstance(Of IConfiguration)(config)

        Dim first = SaveAndLoad(
            CreateSavedEnvironment("Default", "A default"), CreateSavedEnvironment("Show A", "A show"))
        CType(first, IPlaylist).EnvironmentName = "Show A"
        config.EnvironmentName = "Show A"

        Dim second = SaveAndLoad(CreateSavedEnvironment("Default", "B default"))

        Assert.AreEqual("Default", second.EnvironmentName)
        Assert.AreEqual("Default", config.EnvironmentName)
        Assert.AreEqual("B default", second.CurrentEnvironment.AudioOutput.Physical.Channel(1).Description)
        Assert.AreEqual("Default", Names(second))
        Assert.AreEqual("Default, Show A", Names(first))
        Assert.AreEqual("Show A", first.EnvironmentName)
    End Sub


    <TestMethod>
    Public Sub Playlist_LogicalChannelWithoutLink_WarnedOnce()
        Dim list = PlayerActionCollection.CreateEmpty()
        Dim st = list.CurrentEnvironment.AudioOutput
        Assert.AreEqual(0, mLog.Warnings.Count, String.Join("; ", mLog.Warnings))

        Dim logical = list.AudioLogicalChannels.CreateNewChannel()
        st.Links(0).Volume = 0.5F

        Assert.AreEqual(1, mLog.Warnings.Count)
        StringAssert.Contains(mLog.Warnings(0), $"Logical channel {logical.Channel}")

        Dim lnk = st.Links.CreateNewLink(logical.Channel, 1)
        st.Links.DeleteLink(lnk)

        Assert.AreEqual(2, mLog.Warnings.Count)
        Assert.AreEqual(0, mLog.AudioErrors.Count, String.Join("; ", mLog.AudioErrors))
    End Sub


    <TestMethod>
    Public Sub Playlist_EnvironmentWithoutOutputs_Warned()
        Dim list = PlayerActionCollection.CreateEmpty()
        Dim st = list.CurrentEnvironment.AudioOutput

        For Each ph In st.Physical.ToList()
            st.Physical.RemoveChannel(ph.Channel)
        Next

        Assert.AreEqual(1, mLog.Warnings.Count, String.Join("; ", mLog.Warnings))
        StringAssert.Contains(mLog.Warnings(0), "has no physical channels")
        Assert.AreEqual(0, mLog.AudioErrors.Count, String.Join("; ", mLog.AudioErrors))
    End Sub


    <TestMethod>
    Public Sub Playlist_VoiceFeedbackNoChannel_InformationOncePerEnvironment()
        InterfaceMapper.SetInstance(Of IVoiceConfiguration)(New TestVoiceConfiguration With {.IsVoiceControlEnabled = True})
        Dim list = PlayerActionCollection.CreateEmpty()
        list.AudioLogicalChannels.CreateNewChannel()

        CType(list, IPlaylist).EnvironmentName = "Show"

        Dim expected = "Voice feedback is not spoken: no feedback channel is chosen (Settings, Voice control)."
        CollectionAssert.AreEqual({expected, expected}, mLog.Informations)
    End Sub


    <TestMethod>
    Public Sub Playlist_VoiceFeedbackChannelMissing_OneWarning()
        InterfaceMapper.SetInstance(Of IVoiceConfiguration)(
            New TestVoiceConfiguration With {.IsVoiceControlEnabled = True, .VoiceControlFeedbackChannel = 9})
        Dim list = PlayerActionCollection.CreateEmpty()
        list.AudioLogicalChannels.CreateNewChannel()

        Dim warnings = mLog.Warnings.Where(Function(w) w.StartsWith("Voice feedback")).ToList()
        CollectionAssert.AreEqual(
            {"Voice feedback channel 9 is not in this playlist: the feedback is not spoken."}, warnings)
    End Sub


    <TestMethod>
    Public Sub Playlist_VoiceFeedbackNoOutputs_Warned()
        Dim voice As New TestVoiceConfiguration With {.IsVoiceControlEnabled = True}
        InterfaceMapper.SetInstance(Of IVoiceConfiguration)(voice)
        Dim list = PlayerActionCollection.CreateEmpty()

        voice.VoiceControlFeedbackChannel = 2
        Dim added = list.AudioLogicalChannels.CreateNewChannel()

        Assert.AreEqual(2, added.Channel)
        Dim warnings = mLog.Warnings.Where(Function(w) w.StartsWith("Voice feedback")).ToList()
        CollectionAssert.AreEqual(
            {$"Voice feedback channel 2 '{added.Description}' has no physical channel in environment 'Default': " &
             "the feedback is not spoken."},
            warnings)
    End Sub


    <TestMethod>
    Public Sub Playlist_VoiceFeedbackVoiceControlOff_NoNotice()
        InterfaceMapper.SetInstance(Of IVoiceConfiguration)(New TestVoiceConfiguration With {.IsVoiceControlEnabled = False})
        Dim list = PlayerActionCollection.CreateEmpty()
        list.AudioLogicalChannels.CreateNewChannel()

        Assert.AreEqual(0, mLog.Informations.Count)
        Assert.AreEqual(0, mLog.Warnings.Where(Function(w) w.StartsWith("Voice feedback")).Count())
    End Sub


    <TestMethod>
    Public Sub Playlist_VoiceFeedbackPlays_NoNotice()
        InterfaceMapper.SetInstance(Of IVoiceConfiguration)(
            New TestVoiceConfiguration With {.IsVoiceControlEnabled = True, .VoiceControlFeedbackChannel = 1})
        Dim list = PlayerActionCollection.CreateEmpty()
        list.AudioLogicalChannels.CreateNewChannel()

        Assert.AreEqual(0, mLog.Informations.Count)
        Assert.AreEqual(0, mLog.Warnings.Where(Function(w) w.StartsWith("Voice feedback")).Count())
    End Sub


    <TestMethod>
    Public Sub TestTone_OutputDeleted_StoppedWithTheOthers()
        Dim hosts As New OutputDeviceHosts()
        InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(hosts)

        Try
            Dim env = CreateEnvironment()
            Dim st = env.AudioOutput
            Dim ph = st.Physical.Channel(1)
            ph.PlayTestSound()
            Assert.IsTrue(ph.IsActive)

            st.Physical.RemoveChannel(1)
            st.StopAllTests()

            Assert.IsFalse(ph.IsActive)
        Finally
            AudioPhysicalChannel.StopAllTestSounds()
            hosts.CloseAll()
            InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(Nothing)
        End Try
    End Sub


    <TestMethod>
    Public Sub TestTone_EnvironmentSwitched_Stopped()
        Dim hosts As New OutputDeviceHosts()
        InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(hosts)

        Try
            Dim list = PlayerActionCollection.CreateEmpty()
            Dim ph = list.CurrentEnvironment.AudioOutput.Physical.Channel(1)
            ph.PlayTestSound()
            Assert.IsTrue(ph.IsActive)

            CType(list, IPlaylist).EnvironmentName = "Show"

            Assert.AreEqual("Show", list.EnvironmentName)
            Assert.IsFalse(ph.IsActive)
        Finally
            AudioPhysicalChannel.StopAllTestSounds()
            hosts.CloseAll()
            InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(Nothing)
        End Try
    End Sub


    <TestMethod>
    Public Sub Playlist_CopyCurrentEnvironment_EverythingCopiedAndCurrent()
        Dim list = PlayerActionCollection.CreateEmpty()
        Dim original = list.CurrentEnvironment
        Dim st = original.AudioOutput
        st.Physical.Channel(1).Description = "Stage left"
        st.Physical.CreateNewChannel().Description = "Sub"
        st.Links(0).Volume = 0.4F
        st.Links(0).GetOrCreateMapping(2).MappingList(1).IsSet = False
        st.Links(0).GetOrCreateMapping(2).Panning = -0.5F
        original.Room.XLeft = 7
        original.Room.StereoWidth = 1.5
        original.Room.DistanceFalloff = 9
        original.TextOutput.Physical.Channel(1).Description = "Screen"

        list.CloneCurrentEnvironment("Default Copy")
        CType(list, IPlaylist).EnvironmentName = "Default Copy"

        Dim copy = list.CurrentEnvironment
        Assert.AreNotSame(original, copy)
        Assert.AreEqual("Default Copy", copy.Name)
        Assert.AreEqual("Default", original.Name)
        Assert.AreEqual("1 2 3", Outputs(copy.AudioOutput))
        Assert.AreEqual("Stage left", copy.AudioOutput.Physical.Channel(1).Description)
        Assert.AreEqual("1>1 1>2", Links(copy.AudioOutput))
        Assert.AreEqual(0.4F, copy.AudioOutput.Links(0).Volume)
        Assert.IsFalse(copy.AudioOutput.Links(0).GetOrCreateMapping(2).MappingList(1).IsSet)
        Assert.AreEqual(-0.5F, copy.AudioOutput.Links(0).GetOrCreateMapping(2).Panning)
        Assert.AreEqual(7.0, copy.Room.XLeft)
        Assert.AreEqual(1.5, copy.Room.StereoWidth)
        Assert.AreEqual(9.0, copy.Room.DistanceFalloff)
        Assert.AreEqual("Screen", copy.TextOutput.Physical.Channel(1).Description)
        Assert.AreEqual(Serialize(original), Serialize(copy).Replace("<Name>Default Copy</Name>", "<Name>Default</Name>"))
    End Sub


    <TestMethod>
    Public Sub Playlist_CopyCurrentEnvironmentChanged_OriginalUntouched()
        Dim list = PlayerActionCollection.CreateEmpty()
        Dim original = list.CurrentEnvironment
        Dim before = Serialize(original)
        list.CloneCurrentEnvironment("Default Copy")
        CType(list, IPlaylist).EnvironmentName = "Default Copy"
        Dim copy = list.CurrentEnvironment

        copy.AudioOutput.Physical.Channel(1).Description = "Changed"
        copy.AudioOutput.Physical.Channel(1).AudioInterface.Channels = 7
        copy.AudioOutput.Links(0).Volume = 0.1F
        copy.AudioOutput.Links(0).GetOrCreateMapping(2).MappingList(0).IsSet = False
        copy.AudioOutput.Links(0).GetOrCreateMapping(2).Panning = 0.5F
        copy.AudioOutput.Physical.RemoveChannel(2)
        copy.Room.XLeft = 3
        copy.Room.StereoWidth = 2
        copy.TextOutput.Physical.Channel(1).Description = "Changed"

        Assert.AreEqual(before, Serialize(original))
        Assert.AreEqual("1 2", Outputs(original.AudioOutput))
        Assert.AreEqual("1>1 1>2", Links(original.AudioOutput))
        Assert.AreEqual(2, list.EnvironmentList.Count)
    End Sub


    <TestMethod>
    Public Sub Playlist_CopyCurrentEnvironment_TestToneStopped()
        Dim hosts As New OutputDeviceHosts()
        InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(hosts)

        Try
            Dim list = PlayerActionCollection.CreateEmpty()
            Dim ph = list.CurrentEnvironment.AudioOutput.Physical.Channel(1)
            ph.PlayTestSound()
            Assert.IsTrue(ph.IsActive)

            list.CloneCurrentEnvironment("Default Copy")
            CType(list, IPlaylist).EnvironmentName = "Default Copy"

            Assert.IsFalse(ph.IsActive)
        Finally
            AudioPhysicalChannel.StopAllTestSounds()
            hosts.CloseAll()
            InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(Nothing)
        End Try
    End Sub


    <TestMethod>
    Public Sub EnvironmentList_AddForOtherMachine_CopyForThatMachine()
        Dim envs As New PlaylistEnvironmentConfigurationCollection()
        Dim source = CreateEnvironment()
        source.Name = "Show"
        source.AudioOutput.Physical.Channel(1).Description = "Stage left"
        envs.Add(source)

        Dim added = envs.AddFor("Show", "AAAA:BBBB:CCCC:DDDD", "OTHER-PC")
        Dim again = envs.AddFor("Show", "AAAA:BBBB:CCCC:DDDD", "OTHER-PC")

        Assert.AreSame(added, again)
        Assert.AreEqual(2, envs.Count)
        Assert.AreEqual("OTHER-PC", added.MachineName)
        Assert.AreEqual("Stage left", added.AudioOutput.Physical.Channel(1).Description)
        Assert.AreNotSame(source.AudioOutput.Physical.Channel(1), added.AudioOutput.Physical.Channel(1))
        Assert.AreSame(source, envs.Find("Show", source.MachineId, source.MachineName))
        Assert.AreSame(added, envs.Find("Show", "AAAA:BBBB:CCCC:DDDD", "OTHER-PC"))
    End Sub


    <TestMethod>
    Public Sub EnvironmentList_AddForUnknownName_NewEnvironmentOfThatName()
        Dim envs As New PlaylistEnvironmentConfigurationCollection()

        Dim added = envs.AddFor("Tour", "AAAA:BBBB:CCCC:DDDD", "OTHER-PC")

        Assert.AreEqual("Tour", added.Name)
        Assert.AreEqual("OTHER-PC", added.MachineName)
    End Sub


    <TestMethod>
    Public Sub EnvironmentList_GetNames_OrderOfFirstEntries()
        Dim envs = CreateNamedList("A", "B", "A", "C")

        CollectionAssert.AreEqual({"A", "B", "C"}, envs.GetNames())
    End Sub


    <TestMethod>
    Public Sub EnvironmentList_MoveName_EntriesOfEveryComputerMoved()
        Dim envs = CreateNamedList("A", "B", "A", "C")

        Dim moved = envs.MoveName("C", -2)

        Assert.IsTrue(moved)
        Assert.AreEqual("C, A, A, B", Names(envs))
        Assert.AreNotEqual("OTHER-PC", envs(1).MachineName)
        Assert.AreEqual("OTHER-PC", envs(2).MachineName)
    End Sub


    <TestMethod>
    <DataRow("A", -1)>
    <DataRow("C", 1)>
    <DataRow("X", 1)>
    <DataRow("B", 0)>
    Public Sub EnvironmentList_MoveNameOutOfList_NothingChanged(envName As String, offset As Integer)
        Dim envs = CreateNamedList("A", "B", "C")
        Dim changes = 0
        AddHandler envs.ListChanged, Sub(s, e) changes += 1

        Dim moved = envs.MoveName(envName, offset)

        Assert.IsFalse(moved)
        Assert.AreEqual("A, B, C", Names(envs))
        Assert.AreEqual(0, changes)
    End Sub


    Private Shared Function CreateEnvironment() As PlaylistEnvironmentConfiguration
        Dim env As New PlaylistEnvironmentConfiguration()
        env.AfterLoad()

        Return env
    End Function


    ''' <remarks>The playlist's serializer knows the real output interfaces only.</remarks>
    Private Shared Function CreateSavedEnvironment(name As String, description As String) As PlaylistEnvironmentConfiguration
        Dim env As New PlaylistEnvironmentConfiguration With {.Name = name}
        Dim ph = env.AudioOutput.Physical.CreateNewChannel()
        ph.AudioInterface = New WaveOutAudioInterface()
        ph.Description = description
        env.AudioOutput.Links.CreateNewLink(1, 1)

        Return env
    End Function


    Private Function SaveAndLoad(ParamArray envs As PlaylistEnvironmentConfiguration()) As PlayerActionCollection
        Dim list As New PlayerActionCollection()

        For Each env In envs
            list.EnvironmentList.Add(env)
        Next

        Dim fileName = Path.Combine(Path.GetTempPath(), $"environments-{Guid.NewGuid():N}.tpl")

        Try
            Using strm = File.Create(fileName)
                list.Save(strm, fileName)
            End Using

            Dim loaded = PlayerActionCollection.LoadFromFile(fileName)
            Assert.IsNotNull(loaded, String.Join("; ", mLog.FileErrors))

            Return loaded
        Finally
            File.Delete(fileName)
        End Try
    End Function


    Private Shared Function OnOtherComputer(env As PlaylistEnvironmentConfiguration) As PlaylistEnvironmentConfiguration
        env.MachineId = "AAAA:BBBB:CCCC:DDDD"
        env.MachineName = "OTHER-PC"

        Return env
    End Function


    Private Shared Function Names(list As PlayerActionCollection) As String
        Return Names(list.EnvironmentList)
    End Function


    Private Shared Function Names(envs As PlaylistEnvironmentConfigurationCollection) As String
        Return String.Join(", ", envs.Select(Function(e) e.Name))
    End Function


    ''' <remarks>A name that comes again is the environment of that name for the other computer.</remarks>
    Private Shared Function CreateNamedList(ParamArray envNames As String()) As PlaylistEnvironmentConfigurationCollection
        Dim envs As New PlaylistEnvironmentConfigurationCollection()

        For Each envName In envNames
            Dim env As New PlaylistEnvironmentConfiguration With {.Name = envName}

            If envs.Any(Function(e) e.Name = envName) Then
                OnOtherComputer(env)
            End If

            envs.Add(env)
        Next

        Return envs
    End Function


    Private Shared Sub DeleteLinks(st As AudioEnvironmentStorage)
        For Each lnk In st.Links.ToList()
            st.Links.DeleteLink(lnk)
        Next
    End Sub


    Private Shared Function Outputs(st As AudioEnvironmentStorage) As String
        Return String.Join(" ", st.Physical.Select(Function(ph) ph.Channel))
    End Function


    Private Shared Function Links(st As AudioEnvironmentStorage) As String
        Return String.Join(" ", st.Links.Select(Function(lnk) $"{lnk.Logical}>{lnk.Physical}"))
    End Function


    Private Shared Function Pannings(lnk As AudioChannelLink) As String
        Return String.Join(" ", lnk.MappingCollection.Select(Function(m) $"{m.NofChannels}:{m.Panning}"))
    End Function


    Private Shared Function Serializer() As XmlSerializer
        Return New XmlSerializer(
            GetType(PlaylistEnvironmentConfiguration),
            {GetType(RenderTextInterface), GetType(TestMonoOutputInterface), GetType(TestStereoOutputInterface)})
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
