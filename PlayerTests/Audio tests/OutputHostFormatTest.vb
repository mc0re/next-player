Imports System.IO
Imports System.Xml.Serialization
Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave


<TestClass>
<TestCategory("Output mixer")>
Public Class OutputHostFormatTest

#Region " Constants "

    ''' <summary>
    ''' An endpoint ID of the Windows form that no device has.
    ''' </summary>
    Private Const MissingEndpointId As String = "{0.0.0.00000000}.{6f1b5c2e-0000-4000-8000-000000000000}"

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub InitTest()
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig With {.VolumeBlendMilliseconds = 0})
        InterfaceMapper.SetInstance(Of ITestDataWriter)(Nothing)
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())
    End Sub


    <TestCleanup>
    Public Sub CleanupTest()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub

#End Region


#Region " Test utility "

    Private Shared Function CreateMixer(format As WaveFormat) As DeviceMixer
        Return New DeviceMixer(format)
    End Function


    ''' <summary>
    ''' The default render endpoint; Nothing when there is none or the Windows audio service does not answer.
    ''' </summary>
    Private Shared Function FindDefaultEndpointId() As String
        Try
            Return EndpointLookup.GetDefaultEndpointId()
        Catch ex As Runtime.InteropServices.COMException
            Return Nothing
        End Try
    End Function


    Private Shared Function Serialize(Of T)(value As T) As String
        Dim serializer As New XmlSerializer(GetType(T))

        Using writer As New StringWriter()
            serializer.Serialize(writer, value)
            Return writer.ToString()
        End Using
    End Function


    Private Shared Function Deserialize(Of T)(xml As String) As T
        Dim serializer As New XmlSerializer(GetType(T))

        Using reader As New StringReader(xml)
            Return CType(serializer.Deserialize(reader), T)
        End Using
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub CreateHostFormat_TwoChannels_PlainIeeeFloat()
        Dim format = AudioOutputInterfaceBase.CreateHostFormat(48000, 2, 3)

        Assert.IsNull(TryCast(format, WaveFormatExtensible))
        Assert.AreEqual(WaveFormatEncoding.IeeeFloat, format.Encoding)
        Assert.AreEqual(48000, format.SampleRate)
        Assert.AreEqual(2, format.Channels)
        Assert.AreEqual(32, format.BitsPerSample)
    End Sub


    <TestMethod>
    Public Sub CreateHostFormat_SixChannels_ExtensibleFloatWithMask()
        Dim format = AudioOutputInterfaceBase.CreateHostFormat(48000, 6, &H60F)
        Dim extensible = TryCast(format, WaveFormatExtensible)

        Assert.IsNotNull(extensible)
        Assert.AreEqual(NAudio.Dmo.AudioMediaSubtypes.MEDIASUBTYPE_IEEE_FLOAT, extensible.SubFormat)
        Assert.AreEqual(48000, format.SampleRate)
        Assert.AreEqual(6, format.Channels)
        Assert.AreEqual(32, format.BitsPerSample)
        Assert.AreEqual(24, format.BlockAlign)
        Assert.AreEqual(&H60F, EndpointLookup.GetChannelMask(format))
    End Sub


    <TestMethod>
    <DataRow(3, &H7)>
    <DataRow(4, &HF)>
    Public Sub CreateHostFormat_MaskZero_FirstSpeakers(channels As Integer, mask As Integer)
        Dim format = AudioOutputInterfaceBase.CreateHostFormat(44100, channels, 0)

        Assert.IsNotNull(TryCast(format, WaveFormatExtensible))
        Assert.AreEqual(channels, format.Channels)
        Assert.AreEqual(mask, EndpointLookup.GetChannelMask(format))
    End Sub


    <TestMethod>
    Public Sub GetChannelMask_PlainFormat_Zero()
        Assert.AreEqual(0, EndpointLookup.GetChannelMask(WaveFormat.CreateIeeeFloatWaveFormat(48000, 2)))
    End Sub


    <TestMethod>
    Public Sub DeviceMixer_SixChannelExtensibleFloat_Accepted()
        Dim mixer = CreateMixer(AudioOutputInterfaceBase.CreateHostFormat(48000, 6, &H60F))
        Dim buffer = New Single(6 * 100 - 1) {}

        Assert.AreEqual(buffer.Length, mixer.Read(buffer, 0, buffer.Length))
        Assert.AreEqual(6, mixer.WaveFormat.Channels)
    End Sub


    <TestMethod>
    Public Sub DeviceMixer_ExtensiblePcm_Throws()
        Assert.ThrowsExactly(Of ArgumentException)(Sub() CreateMixer(New WaveFormatExtensible(48000, 16, 6)))
    End Sub


    <TestMethod>
    Public Sub DeviceMixer_IsFloatFormat_FloatOnly()
        Assert.IsTrue(DeviceMixer.IsFloatFormat(WaveFormat.CreateIeeeFloatWaveFormat(48000, 2)))
        Assert.IsTrue(DeviceMixer.IsFloatFormat(New WaveFormatExtensible(48000, 32, 6)))
        Assert.IsFalse(DeviceMixer.IsFloatFormat(New WaveFormatExtensible(48000, 16, 6)))
        Assert.IsFalse(DeviceMixer.IsFloatFormat(New WaveFormat(48000, 32, 2)))
    End Sub


    <TestMethod>
    Public Sub DeviceMixer_SixChannels_DeviceChannelFiveInColumnFour()
        Dim format = AudioOutputInterfaceBase.CreateHostFormat(44100, 6, &H60F)
        Dim storage As New TestAudioEnvironmentStorage("1")
        storage.Physical(0).AudioInterface = New TestStereoOutputInterface With {.Channels = 6}
        storage.Physical(0).DeviceChannel = 5
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        info.CoefficientGenerator = New TestCoefficientGenerator(New ChannelModifier(0F, {1.0F}))
        Dim mixInput As New DeviceInput(format, "Test", New TestInputStream(1, "0.5 x 10000"))
        mixInput.AddLink(info, storage.Physical(0), storage.Links(0))
        Dim mixer = CreateMixer(format)
        mixInput.Prepare(4410)
        mixer.Add(mixInput)
        mixInput.Play()

        Dim buffer = New Single(441 * 6 - 1) {}
        mixer.Read(buffer, 0, buffer.Length)

        For frameIdx = 0 To 440
            For channel = 0 To 5
                Assert.AreEqual(If(channel = 4, 0.5F, 0F), buffer(frameIdx * 6 + channel), $"Frame {frameIdx}, channel {channel}")
            Next
        Next
    End Sub


    <TestMethod>
    Public Sub GetHostFormat_NoEndpoint_Fallback()
        Dim output As New TestStereoOutputInterface()

        Dim format = output.GetHostFormat(Nothing)

        Assert.AreEqual(44100, format.SampleRate)
        Assert.AreEqual(2, format.Channels)
        Assert.AreEqual(WaveFormatEncoding.IeeeFloat, format.Encoding)
    End Sub


    <TestMethod>
    Public Sub GetHostFormat_UnknownEndpoint_Fallback()
        Dim output As New TestEndpointOutputInterface With {.EndpointId = MissingEndpointId}

        Dim format = output.GetHostFormat(Nothing)

        Assert.AreEqual(1, output.LookupCount)
        Assert.AreEqual(44100, format.SampleRate)
        Assert.AreEqual(2, format.Channels)
        Assert.AreEqual(WaveFormatEncoding.IeeeFloat, format.Encoding)
    End Sub


    <TestMethod>
    Public Sub GetHostFormat_LookupThrows_Fallback()
        Dim output As New TestEndpointOutputInterface With {.IsLookupFailing = True}

        Dim format = output.GetHostFormat(Nothing)

        Assert.AreEqual(44100, format.SampleRate)
        Assert.AreEqual(2, format.Channels)
        Assert.AreEqual(WaveFormatEncoding.IeeeFloat, format.Encoding)
    End Sub


    <TestMethod>
    Public Sub GetMixFormat_NothingOrUnknown_Nothing()
        Assert.IsNull(EndpointLookup.GetMixFormat(Nothing))
        Assert.IsNull(EndpointLookup.GetMixFormat(String.Empty))
        Assert.IsNull(EndpointLookup.GetMixFormat(MissingEndpointId))
    End Sub


    <TestMethod>
    Public Sub WaveOutAudioInterface_Default_200InTwoBuffers()
        Assert.AreEqual(200, WaveOutAudioInterface.DefaultBufferMilliseconds)
        Assert.AreEqual(2, WaveOutAudioInterface.GetNumberOfBuffers(200))
    End Sub


    <TestMethod>
    <DataRow(100, 3)>
    <DataRow(200, 2)>
    <DataRow(150, 2)>
    Public Sub WaveOutAudioInterface_GetNumberOfBuffers_Table(bufferMs As Integer, buffers As Integer)
        Assert.AreEqual(buffers, WaveOutAudioInterface.GetNumberOfBuffers(bufferMs))
    End Sub


    <TestMethod>
    Public Sub WaveOutAudioInterface_BufferChoices_100And200()
        CollectionAssert.AreEqual({100, 200}, WaveOutAudioInterface.GetBufferChoices().ToArray())
    End Sub


    <TestMethod>
    Public Sub WaveOutAudioInterface_BufferNotOffered_Default()
        Try
            WaveOutAudioInterface.BufferMilliseconds = 150
            Assert.AreEqual(200, WaveOutAudioInterface.BufferMilliseconds)

            WaveOutAudioInterface.BufferMilliseconds = 100
            Assert.AreEqual(100, WaveOutAudioInterface.BufferMilliseconds)

        Finally
            WaveOutAudioInterface.BufferMilliseconds = WaveOutAudioInterface.DefaultBufferMilliseconds
        End Try
    End Sub


    <TestMethod>
    Public Sub WasapiAudioInterface_New_Latency50()
        Dim output As New WasapiAudioInterface()

        Assert.AreEqual(50, output.Latency)
    End Sub


    <TestMethod>
    Public Sub DirectSoundAudioInterface_New_Latency50()
        Dim output As New DirectSoundAudioInterface()

        Assert.AreEqual(50, output.Latency)
    End Sub


    <TestMethod>
    Public Sub WaveOutAudioInterface_OldXmlWithoutLatency_Loads()
        Dim xml = "<WaveOutAudioInterface><Channels>4</Channels><DeviceNumber>50</DeviceNumber>" &
                  "<DeviceName>Gone</DeviceName></WaveOutAudioInterface>"

        Dim loaded = Deserialize(Of WaveOutAudioInterface)(xml)

        Assert.AreEqual(4, loaded.Channels)
        Assert.AreEqual(50, loaded.DeviceNumber)
        Assert.AreEqual("Gone", loaded.DeviceName)
    End Sub


    <TestMethod>
    Public Sub WaveOutAudioInterface_SavedLatency_IgnoredAndLoads()
        Dim xml = "<WaveOutAudioInterface><Channels>4</Channels><DeviceNumber>50</DeviceNumber>" &
                  "<DeviceName>Gone</DeviceName><Latency>100</Latency></WaveOutAudioInterface>"

        Dim loaded = Deserialize(Of WaveOutAudioInterface)(xml)

        Assert.AreEqual(4, loaded.Channels)
        Assert.AreEqual(50, loaded.DeviceNumber)
        Assert.AreEqual("Gone", loaded.DeviceName)
    End Sub


    <TestMethod>
    Public Sub WaveOutAudioInterface_Serialized_NoLatency()
        Dim xml = Serialize(New WaveOutAudioInterface With {.DeviceNumber = 50, .DeviceName = "Gone"})

        Dim names = XDocument.Parse(xml).Root.Elements().Select(Function(e) e.Name.LocalName).ToArray()

        CollectionAssert.AreEqual({"Channels", "DeviceNumber", "DeviceName"}, names)
    End Sub


    <TestMethod>
    Public Sub WasapiAudioInterface_SavedLatency100_Kept()
        Dim xml = "<WasapiAudioInterface><Channels>2</Channels><Latency>100</Latency></WasapiAudioInterface>"

        Dim loaded = Deserialize(Of WasapiAudioInterface)(xml)

        Assert.AreEqual(100, loaded.Latency)
    End Sub


    <TestMethod>
    <DataRow(100, 3)>
    <DataRow(200, 2)>
    Public Sub WaveOutAudioInterface_CreatePlayer_BufferOfSetting(bufferMs As Integer, buffers As Integer)
        If WaveOut.DeviceCount = 0 Then Assert.Inconclusive("No Wave Out device on this machine.")

        Try
            WaveOutAudioInterface.BufferMilliseconds = bufferMs
            Dim output As New WaveOutAudioInterface()

            Using player = output.CreatePlayer()
                Dim eventPlayer = TryCast(player, WaveOutEvent)

                Assert.IsNotNull(eventPlayer)
                Assert.AreEqual(bufferMs, eventPlayer.DesiredLatency)
                Assert.AreEqual(buffers, eventPlayer.NumberOfBuffers)
                Assert.AreEqual(-1, eventPlayer.DeviceNumber)
            End Using

        Finally
            WaveOutAudioInterface.BufferMilliseconds = WaveOutAudioInterface.DefaultBufferMilliseconds
        End Try
    End Sub


    <TestMethod>
    Public Sub WasapiAudioInterface_MissingDevice_ChannelsKept()
        Dim output As New WasapiAudioInterface With {.Channels = 6}

        output.DeviceId = MissingEndpointId

        Assert.AreEqual(6, output.Channels)
    End Sub


    <TestMethod>
    Public Sub DirectSoundAudioInterface_UnknownDevice_ChannelsKept()
        Dim output As New DirectSoundAudioInterface With {.Channels = 6}

        output.DeviceGuid = Guid.NewGuid()

        Assert.AreEqual(6, output.Channels)
    End Sub


    <TestMethod>
    Public Sub WasapiAudioInterface_DefaultEndpoint_ChannelsOfMixFormat()
        Dim id = FindDefaultEndpointId()
        If id Is Nothing Then Assert.Inconclusive("No default render endpoint on this machine.")

        Dim mix = EndpointLookup.GetMixFormat(id)
        If mix Is Nothing Then Assert.Inconclusive("The mix format of the default render endpoint cannot be read.")

        Dim output As New WasapiAudioInterface With {.Channels = 7}

        output.DeviceId = id

        Assert.AreEqual(mix.Channels, output.Channels)
    End Sub

#End Region

End Class
