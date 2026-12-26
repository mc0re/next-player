Imports System.Reflection
Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave


<TestClass>
<TestCategory("Audio output")>
Public Class AudioOutputTest

#Region " Constants "

    ''' <summary>
    ''' Frames of one read: 100 ms at 44.1 kHz.
    ''' </summary>
    Private Const ReadFrames = 4410

#End Region


#Region " Fields "

    Private mLog As TestMessageLog

#End Region


#Region " Init and clean-up "

    <ClassInitialize>
    Public Shared Sub InitClass(ctx As TestContext)
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub


    <TestInitialize>
    Public Sub InitTest()
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestMonoOutputInterface)()

        ' The writer of the panning tests clears what it collects
        InterfaceMapper.SetInstance(Of ITestDataWriter)(Nothing)
    End Sub


    <TestCleanup>
    Public Sub CleanupTest()
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestMonoOutputInterface)()
    End Sub

#End Region


#Region " Test utility "

    ''' <summary>
    ''' A mono source of the given number of samples of value 1.
    ''' </summary>
    Private Shared Function CreateSource(samples As Integer) As ISampleProvider
        Return New TestInputStream(1, $"1 x {samples}").ToSampleProvider()
    End Function


    ''' <summary>
    ''' A provider for the given link of the environment, with its own generator (fixed panning, volume 1).
    ''' </summary>
    Private Shared Function CreateProvider(
        storage As TestAudioEnvironmentStorage, linkIdx As Integer, source As ISampleProvider,
        Optional info As AudioPlaybackInfo = Nothing
    ) As VolumeProvider
        info = If(info, New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed})
        Dim factory As New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, source.WaveFormat.Channels)
        info.CoefficientGenerator = factory.Create(info)
        Dim lnk = storage.GetLinks(storage.LastLogicalChannel).ElementAt(linkIdx)

        Return New VolumeProvider(source, info, lnk.Physical, lnk.Link)
    End Function


    ''' <summary>
    ''' One read of <see cref="ReadFrames"/> frames.
    ''' </summary>
    Private Shared Function ReadOnce(provider As VolumeProvider) As Single()
        Dim buf = New Single(ReadFrames * provider.WaveFormat.Channels - 1) {}
        Dim cnt = provider.Read(buf, 0, buf.Length)

        Return buf.Take(cnt).ToArray()
    End Function


    ''' <summary>
    ''' Read the provider to its end.
    ''' </summary>
    Private Shared Function ReadAll(provider As VolumeProvider) As List(Of Single)
        Dim res As New List(Of Single)()
        Dim chunk = ReadOnce(provider)

        While chunk.Length > 0
            res.AddRange(chunk)
            chunk = ReadOnce(provider)
        End While

        Return res
    End Function


    ''' <summary>
    ''' The number of handlers of the PropertyChanged event of the given object.
    ''' </summary>
    Private Shared Function CountHandlers(obj As PropertyChangedHelper) As Integer
        Dim field = GetType(PropertyChangedHelper).GetField(
            "PropertyChangedEvent", BindingFlags.Instance Or BindingFlags.NonPublic)
        Dim handlers = CType(field.GetValue(obj), [Delegate])

        Return If(handlers Is Nothing, 0, handlers.GetInvocationList().Length)
    End Function


    ''' <summary>
    ''' Assert a ramp of one read from <paramref name="fromValue"/> to <paramref name="toValue"/>.
    ''' </summary>
    Private Shared Sub AssertRamp(chunk As Single(), fromValue As Single, toValue As Single)
        Assert.AreEqual(ReadFrames, chunk.Length)
        Assert.AreEqual(fromValue, chunk(0), 0.01, "Start of the ramp")
        Assert.AreEqual((fromValue + toValue) / 2, chunk(ReadFrames \ 2), 0.01, "Middle of the ramp")
        Assert.AreEqual(toValue, chunk(ReadFrames - 1), 0.01, "End of the ramp")
    End Sub

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub VolumeProvider_DelayAboveBuffer_LimitedAndReported()
        Dim storage As New TestAudioEnvironmentStorage("1:1500")
        Dim provider = CreateProvider(storage, 0, CreateSource(88200))

        Dim output = ReadAll(provider)

        ' Limited to 1000 ms: the source starts after 44100 frames and is played out to its end
        Assert.AreEqual(44100, output.FindIndex(Function(s) s <> 0))
        Assert.AreEqual(88200 + 44100, output.Count)
        Assert.AreEqual(1, mLog.AudioErrors.Count)
        StringAssert.Contains(mLog.AudioErrors(0), "1500")
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_DelayedEnd_PlayedOut()
        Dim storage As New TestAudioEnvironmentStorage("1:10")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames))

        Dim output = ReadAll(provider)

        ' 10 ms = 441 frames
        Assert.AreEqual(441, output.FindIndex(Function(s) s <> 0))
        Assert.AreEqual(ReadFrames + 441, output.Count)
        Assert.AreEqual(1, output.Last(), 0.0001)
        Assert.AreEqual(0, mLog.AudioErrors.Count)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_DeviceChannelMissing_Reported()
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestStereoOutputInterface)()
        Dim storage As New TestAudioEnvironmentStorage("1")
        storage.Physical(0).DeviceChannel = 3

        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames))
        Dim output = ReadAll(provider)

        Assert.IsTrue(output.All(Function(s) s = 0))
        Assert.AreEqual(1, mLog.AudioErrors.Count)
        StringAssert.Contains(mLog.AudioErrors(0), "device channel 3")
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_Mute_Ramps()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 5), info)

        Assert.IsTrue(ReadOnce(provider).All(Function(s) Math.Abs(s - 1) < 0.0001))
        info.IsMuted = True
        AssertRamp(ReadOnce(provider), 1, 0)
        Assert.IsTrue(ReadOnce(provider).All(Function(s) s = 0))
        info.IsMuted = False
        AssertRamp(ReadOnce(provider), 0, 1)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_NotRead_LevelZero()
        Dim storage As New TestAudioEnvironmentStorage("1")
        CreateProvider(storage, 0, CreateSource(ReadFrames))

        Dim level = storage.Physical(0).LevelMeter.ReadAndReset()

        Assert.AreEqual(0F, level.Peak)
        Assert.AreEqual(0F, level.Rms)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_Read_LevelOfWrittenSamples()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 2))
        ReadOnce(provider)

        Dim level = storage.Physical(0).LevelMeter.ReadAndReset()

        Assert.AreEqual(1, level.Peak, 0.0001)
        Assert.AreEqual(1, level.Rms, 0.0001)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_VolumeHalved_LevelFollows()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 5), info)
        Dim meter = storage.Physical(0).LevelMeter
        ReadOnce(provider)
        Dim full = meter.ReadAndReset()

        ' As the player does: a volume change brings a new coefficient generator
        info.Volume = 0.5F
        info.CoefficientGenerator = New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, 1).Create(info)
        ReadOnce(provider)
        meter.ReadAndReset()
        ReadOnce(provider)
        Dim half = meter.ReadAndReset()

        Assert.AreEqual(full.Peak / 2, half.Peak, 0.0001)
        Assert.AreEqual(full.Rms / 2, half.Rms, 0.0001)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_Muted_SilenceMeasured()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 5), info)
        Dim meter = storage.Physical(0).LevelMeter
        ReadOnce(provider)
        meter.ReadAndReset()

        info.IsMuted = True
        ReadOnce(provider)
        meter.ReadAndReset()
        ReadOnce(provider)
        Dim level = meter.ReadAndReset()

        Assert.AreEqual(0F, level.Peak)
        Assert.AreEqual(0F, level.Rms)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_LinkDisabled_Ramps()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 3))

        Assert.IsTrue(ReadOnce(provider).All(Function(s) Math.Abs(s - 1) < 0.0001))
        storage.Links(0).IsEnabled = False
        AssertRamp(ReadOnce(provider), 1, 0)
        Assert.IsTrue(ReadOnce(provider).All(Function(s) s = 0))
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_NewGenerator_AllOutputsUpdated()
        Dim storage As New TestAudioEnvironmentStorage("1;1")
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        Dim first = CreateProvider(storage, 0, CreateSource(ReadFrames * 3), info)
        Dim second = CreateProvider(storage, 1, CreateSource(ReadFrames * 3), info)
        ReadOnce(first)
        ReadOnce(second)

        ' As NAudioPlayer does after a change of the environment
        storage.Links(1).Volume = 0.5
        Dim factory As New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, 1)
        info.CoefficientGenerator = factory.Create(info)

        ReadOnce(first)
        ReadOnce(second)
        Assert.AreEqual(1, ReadOnce(first).Last(), 0.0001)
        Assert.AreEqual(0.5, ReadOnce(second).Last(), 0.0001)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_Detach_NoHandlersLeft()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        Dim linkBefore = CountHandlers(storage.Links(0))
        Dim physicalBefore = CountHandlers(storage.Physical(0))
        Dim infoBefore = CountHandlers(info)

        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames), info)
        provider.Detach()

        Assert.AreEqual(linkBefore, CountHandlers(storage.Links(0)))
        Assert.AreEqual(physicalBefore, CountHandlers(storage.Physical(0)))
        Assert.AreEqual(infoBefore, CountHandlers(info))
    End Sub


    <TestMethod>
    Public Sub PanningInfo_MoreSourceChannelsThanMapped_LinkUnchanged()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim lnk = storage.GetLinks(storage.LastLogicalChannel).Single()
        Dim mappingCount = lnk.Link.MappingCollection.Count

        Dim info = CreatePanningInfo(3, lnk, 0F)

        Assert.AreEqual(3, info.EnabledMap.SourceCount)
        Assert.AreEqual(mappingCount, lnk.Link.MappingCollection.Count, "A mapping was added to the settings.")
    End Sub


    <TestMethod>
    Public Sub AudioPhysicalChannel_TestToneFails_Reported()
        Dim channel As New AudioPhysicalChannel()
        channel.AudioInterface = New TestFailingOutputInterface With {.ThrowOnPlay = True}

        channel.PlayTestSound()

        Assert.IsFalse(channel.IsActive)
        Assert.AreEqual(1, mLog.AudioErrors.Count)
        StringAssert.Contains(mLog.AudioErrors(0), "Device error in Play")
    End Sub


    <TestMethod>
    Public Sub AudioPhysicalChannel_TestToneStopFails_Reported()
        Dim output As New TestFailingOutputInterface With {.ThrowOnStop = True}
        Dim channel As New AudioPhysicalChannel()
        channel.AudioInterface = output

        channel.PlayTestSound()
        channel.StopTestSound()

        Assert.IsFalse(channel.IsActive)
        Assert.AreEqual(1, mLog.AudioErrors.Count)
        StringAssert.Contains(mLog.AudioErrors(0), "Device error in Stop")
    End Sub

#End Region

End Class
