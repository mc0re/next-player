Imports System.Reflection
Imports System.Threading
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


    ''' <summary>
    ''' Frames of a fade of a pause or a resume: 30 ms at 44.1 kHz.
    ''' </summary>
    Private Const FadeFrames = 1323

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
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub

#End Region


#Region " Test utility "

    ''' <summary>
    ''' The blend and fade lengths the providers created from now on use; <see cref="CleanupTest"/> restores the defaults.
    ''' </summary>
    Private Shared Sub UseConfig(blendMilliseconds As Integer, Optional fadeMilliseconds As Integer = 30)
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(
            New TestConfig With {.VolumeBlendMilliseconds = blendMilliseconds, .StopFadeMilliseconds = fadeMilliseconds})
    End Sub


    ''' <summary>
    ''' The number of inputs in the mix of the output's device; -1 before the device exists.
    ''' </summary>
    Private Shared Function CountInputs(output As TestFailingOutputInterface) As Integer
        Dim player As TestFailingWavePlayer

        SyncLock output.Players
            player = output.Players.FirstOrDefault()
        End SyncLock

        Dim mixer = TryCast(player?.Provider, DeviceMixer)

        Return If(mixer Is Nothing, -1, mixer.Inputs.Count)
    End Function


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
        Optional info As AudioPlaybackInfo = Nothing, Optional heldReads As Integer = DeviceMixer.DefaultHeldReads
    ) As TestLinkProvider
        info = If(info, New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed})
        Dim factory As New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, source.WaveFormat.Channels)
        info.CoefficientGenerator = factory.Create(info)
        Dim lnk = storage.GetLinks(storage.LastLogicalChannel).ElementAt(linkIdx)

        Return New TestLinkProvider(source, info, lnk.Physical, lnk.Link, heldReads)
    End Function


    ''' <summary>
    ''' A provider for link 0 of the environment that mixes the modifiers of the given generator.
    ''' </summary>
    Private Shared Function CreateMixProvider(
        storage As TestAudioEnvironmentStorage, source As ISampleProvider, generator As ICoefficientGenerator
    ) As TestLinkProvider
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        info.CoefficientGenerator = generator
        Dim lnk = storage.GetLinks(storage.LastLogicalChannel).ElementAt(0)

        Return New TestLinkProvider(source, info, lnk.Physical, lnk.Link)
    End Function


    ''' <summary>
    ''' One read of <see cref="ReadFrames"/> frames.
    ''' </summary>
    Private Shared Function ReadOnce(provider As TestLinkProvider) As Single()
        Dim buf = New Single(ReadFrames * provider.WaveFormat.Channels - 1) {}
        Dim cnt = provider.Read(buf, 0, buf.Length)

        Return buf.Take(cnt).ToArray()
    End Function


    ''' <summary>
    ''' Read the provider to its end.
    ''' </summary>
    Private Shared Function ReadAll(provider As TestLinkProvider) As List(Of Single)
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


    ''' <summary>
    ''' The largest difference between two neighbouring samples.
    ''' </summary>
    Private Shared Function MaxStep(chunk As Single()) As Single
        Dim res = 0F

        For idx = 1 To chunk.Length - 1
            res = Math.Max(res, Math.Abs(chunk(idx) - chunk(idx - 1)))
        Next

        Return res
    End Function


    ''' <summary>
    ''' The frames the source has given so far.
    ''' </summary>
    Private Shared Function Consumed(stream As TestInputStream) As Long
        Return stream.Position \ stream.WaveFormat.BlockAlign
    End Function


    ''' <summary>
    ''' A provider on a stream of the given number of frames of value 1, read through two plain reads (the start and
    ''' a plateau).
    ''' </summary>
    Private Shared Function CreateStartedProvider(
        storage As TestAudioEnvironmentStorage, stream As TestInputStream
    ) As TestLinkProvider
        Dim provider = CreateProvider(storage, 0, stream.ToSampleProvider())
        ReadOnce(provider)
        ReadOnce(provider)

        Return provider
    End Function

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
        ReadOnce(provider)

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
        storage.Physical(0).LevelMeter.ReadAndReset()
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
        meter.ReadAndReset()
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
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 4))
        ReadOnce(provider)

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
    Public Sub VolumeProvider_FirstRead_RisesFromSilence()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 3))

        AssertRamp(ReadOnce(provider), 0, 1)

        Assert.IsTrue(ReadOnce(provider).All(Function(s) Math.Abs(s - 1) < 0.0001))
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_FirstReadLowVolume_RisesToThatVolume()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim info As New AudioPlaybackInfo With {.Volume = 0.25F, .PanningModel = PanningModels.Fixed}
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 3), info)

        AssertRamp(ReadOnce(provider), 0, 0.25F)

        Assert.IsTrue(ReadOnce(provider).All(Function(s) Math.Abs(s - 0.25) < 0.0001))
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_FirstReadVolumeZero_Silent()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim info As New AudioPlaybackInfo With {.Volume = 0, .PanningModel = PanningModels.Fixed}
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 3), info)

        Assert.IsTrue(ReadOnce(provider).All(Function(s) s = 0))
        Assert.IsTrue(ReadOnce(provider).All(Function(s) s = 0))
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_Pause_FadesWithoutStep()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 10))
        ReadOnce(provider)
        ReadOnce(provider)

        provider.Pause()
        Dim chunk = ReadOnce(provider)

        Assert.AreEqual(ReadFrames, chunk.Length)
        Assert.IsTrue(chunk(0) > 0.99F, $"First sample {chunk(0)}")
        Assert.IsTrue(MaxStep(chunk) <= 0.002F, $"Largest step {MaxStep(chunk)}")

        For idx = FadeFrames + 1 To chunk.Length - 1
            Assert.AreEqual(0F, chunk(idx), $"Sample {idx}")
        Next

        For idx = 1 To chunk.Length - 1
            Assert.IsTrue(chunk(idx) <= chunk(idx - 1) + 0.000001F, $"Sample {idx} rises")
        Next
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_Pause_SourceHeldWhereFadeEnded()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim stream As New TestInputStream(1, $"1 x {ReadFrames * 10}")
        Dim provider = CreateStartedProvider(storage, stream)

        provider.Pause()
        ReadOnce(provider)
        Dim silent1 = ReadOnce(provider)
        Dim silent2 = ReadOnce(provider)

        Assert.AreEqual(ReadFrames, silent1.Length)
        Assert.AreEqual(ReadFrames, silent2.Length)
        Assert.IsTrue(silent1.All(Function(s) s = 0))
        Assert.IsTrue(silent2.All(Function(s) s = 0))
        Assert.AreEqual(2 * ReadFrames + FadeFrames, Consumed(stream), 1)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_Resume_FadesInWithoutStep()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim stream As New TestInputStream(1, $"1 x {ReadFrames * 10}")
        Dim provider = CreateStartedProvider(storage, stream)
        provider.Pause()
        ReadOnce(provider)
        ReadOnce(provider)
        ReadOnce(provider)
        Dim held = Consumed(stream)

        provider.Resume()
        Dim chunk = ReadOnce(provider)

        Assert.AreEqual(ReadFrames, chunk.Length)
        Assert.IsTrue(chunk(0) < 0.01F, $"First sample {chunk(0)}")
        Assert.IsTrue(MaxStep(chunk) <= 0.002F, $"Largest step {MaxStep(chunk)}")

        For idx = FadeFrames + 1 To chunk.Length - 1
            Assert.AreEqual(1F, chunk(idx), 0.0001, $"Sample {idx}")
        Next

        Assert.AreEqual(held + ReadFrames, Consumed(stream), 1)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_PauseBeforeFirstRead_SilentSourceUnread()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim stream As New TestInputStream(1, $"1 x {ReadFrames * 10}")
        Dim provider = CreateProvider(storage, 0, stream.ToSampleProvider())

        provider.Pause()
        Dim chunk = ReadOnce(provider)

        Assert.AreEqual(ReadFrames, chunk.Length)
        Assert.IsTrue(chunk.All(Function(s) s = 0))
        Assert.AreEqual(0L, Consumed(stream))
        Assert.IsTrue(provider.IsFadedOut)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_NeverRead_FadedOut()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames))

        Assert.IsTrue(provider.IsFadedOut)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_Pause_FadedOutAfterTwoSilentReads()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 10))
        ReadOnce(provider)
        ReadOnce(provider)

        provider.Pause()
        Assert.IsFalse(provider.IsFadedOut, "After Pause")

        ReadOnce(provider)
        Assert.IsFalse(provider.IsFadedOut, "After the fade")

        ReadOnce(provider)
        Assert.IsFalse(provider.IsFadedOut, "After one silent read")

        ReadOnce(provider)
        Assert.IsTrue(provider.IsFadedOut, "After two silent reads")

        provider.Resume()
        Assert.IsFalse(provider.IsFadedOut, "After Resume")
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_PauseThreeHeldReads_FadedOutAfterThreeSilentReads()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 10), heldReads:=3)
        ReadOnce(provider)
        ReadOnce(provider)

        provider.Pause()
        Assert.IsFalse(provider.IsFadedOut, "After Pause")

        ReadOnce(provider)
        Assert.IsFalse(provider.IsFadedOut, "After the fade")

        ReadOnce(provider)
        Assert.IsFalse(provider.IsFadedOut, "After one silent read")

        ReadOnce(provider)
        Assert.IsFalse(provider.IsFadedOut, "After two silent reads")

        ReadOnce(provider)
        Assert.IsTrue(provider.IsFadedOut, "After three silent reads")
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_PausedReadIntoWaveBuffer_AllSilent()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 10))
        ReadOnce(provider)
        ReadOnce(provider)
        provider.Pause()
        Dim wb As New WaveBuffer(New Byte(ReadFrames * 4 - 1) {})

        For readIdx = 1 To 3
            For idx = 0 To ReadFrames - 1
                wb.FloatBuffer(idx) = 0.5F
            Next

            provider.Read(wb.FloatBuffer, 0, ReadFrames)
        Next

        For idx = 0 To ReadFrames - 1
            Assert.AreEqual(0F, wb.FloatBuffer(idx), $"Sample {idx}")
        Next
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_Blend50ms_RampOf2205Frames()
        UseConfig(50)
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 3))

        Dim chunk = ReadOnce(provider)

        Assert.AreEqual(ReadFrames, chunk.Length)
        Assert.IsTrue(chunk(0) < 0.01F, $"First sample {chunk(0)}")
        Assert.AreEqual(0.5, chunk(1102), 0.01)

        For idx = 2205 To chunk.Length - 1
            Assert.AreEqual(1F, chunk(idx), 0.0001, $"Sample {idx}")
        Next
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_Blend300ms_RampOverThreeReads()
        UseConfig(300)
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 6))

        Dim first = ReadOnce(provider)
        Dim second = ReadOnce(provider)
        Dim third = ReadOnce(provider)
        Dim fourth = ReadOnce(provider)

        Assert.AreEqual(4410 / 13230.0, first.Last(), 0.01)
        Assert.AreEqual(8820 / 13230.0, second.Last(), 0.01)
        Assert.AreEqual(1, third.Last(), 0.01)
        Assert.IsTrue(fourth.All(Function(s) Math.Abs(s - 1) < 0.0001))
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_BlendZero_FullAtOnce()
        UseConfig(0)
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 3))

        Dim chunk = ReadOnce(provider)

        Assert.AreEqual(ReadFrames, chunk.Length)
        Assert.IsTrue(chunk.All(Function(s) Math.Abs(s - 1) < 0.0001))
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_Blend300msChangeMidBlend_NoStep()
        UseConfig(300)
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 12), info)
        Dim all As New List(Of Single)()
        all.AddRange(ReadOnce(provider))

        info.Volume = 0.5F
        info.CoefficientGenerator = New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, 1).Create(info)
        all.AddRange(ReadOnce(provider))
        all.AddRange(ReadOnce(provider))

        Assert.IsTrue(MaxStep(all.ToArray()) <= 0.001F, $"Largest step {MaxStep(all.ToArray())}")

        Dim last As Single() = Nothing

        For readIdx = 1 To 4
            last = ReadOnce(provider)
        Next

        Assert.AreEqual(0.5, last.Last(), 0.01)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_GlideShorterThanTwoReads_RampOverTwoReads()
        UseConfig(30)
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 12), info)
        Dim first = ReadOnce(provider)

        info.GlideMilliseconds = 100
        info.Volume = 0.5F
        info.CoefficientGenerator = New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, 1).Create(info)
        Dim second = ReadOnce(provider)
        Dim third = ReadOnce(provider)
        Dim fourth = ReadOnce(provider)

        Assert.AreEqual(0.75, second.Last(), 0.01)
        Assert.AreEqual(0.5, third.Last(), 0.01)
        Assert.IsTrue(fourth.All(Function(s) Math.Abs(s - 0.5F) <= 0.0001F))

        Dim all As New List(Of Single) From {first.Last()}
        all.AddRange(second)
        all.AddRange(third)
        all.AddRange(fourth)
        Assert.IsTrue(MaxStep(all.ToArray()) <= 0.001F, $"Largest step {MaxStep(all.ToArray())}")
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_GlideThreeHeldReads_RampOverThreeReads()
        UseConfig(30)
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 12), info, heldReads:=3)
        Dim first = ReadOnce(provider)

        info.GlideMilliseconds = 100
        info.Volume = 0.5F
        info.CoefficientGenerator = New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, 1).Create(info)
        Dim second = ReadOnce(provider)
        Dim third = ReadOnce(provider)
        Dim fourth = ReadOnce(provider)
        Dim fifth = ReadOnce(provider)

        Assert.AreEqual(1 - 0.5 * 4410 / 13230, second.Last(), 0.01)
        Assert.AreEqual(1 - 0.5 * 8820 / 13230, third.Last(), 0.01)
        Assert.AreEqual(0.5, fourth.Last(), 0.01)
        Assert.IsTrue(fifth.All(Function(s) Math.Abs(s - 0.5F) <= 0.0001F))

        Dim all As New List(Of Single) From {first.Last()}
        all.AddRange(second)
        all.AddRange(third)
        all.AddRange(fourth)
        all.AddRange(fifth)
        Assert.IsTrue(MaxStep(all.ToArray()) <= 0.001F, $"Largest step {MaxStep(all.ToArray())}")
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_Glide300ms_RampOverGlide()
        UseConfig(30)
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 12), info)
        Dim first = ReadOnce(provider)

        info.GlideMilliseconds = 300
        info.Volume = 0.5F
        info.CoefficientGenerator = New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, 1).Create(info)
        Dim second = ReadOnce(provider)
        Dim third = ReadOnce(provider)
        Dim fourth = ReadOnce(provider)

        Assert.AreEqual(1 - 0.5 * 4410 / 13230, second.Last(), 0.01)
        Assert.AreEqual(0.5, fourth.Last(), 0.01)

        Dim all As New List(Of Single) From {first.Last()}
        all.AddRange(second)
        all.AddRange(third)
        all.AddRange(fourth)
        Assert.IsTrue(MaxStep(all.ToArray()) <= 0.001F, $"Largest step {MaxStep(all.ToArray())}")
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_ChangeWithoutGlide_ConfiguredBlend()
        UseConfig(50)
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 12), info)
        ReadOnce(provider)

        info.GlideMilliseconds = 0
        info.Volume = 0.5F
        info.CoefficientGenerator = New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, 1).Create(info)
        Dim second = ReadOnce(provider)

        For idx = 2205 To second.Length - 1
            Assert.AreEqual(0.5, second(idx), 0.0001, $"Sample {idx}")
        Next
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_GlideThenManualChange_ConfiguredBlend()
        UseConfig(30)
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 12), info)
        ReadOnce(provider)

        info.GlideMilliseconds = 100
        info.Volume = 0.5F
        info.CoefficientGenerator = New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, 1).Create(info)
        ReadOnce(provider)
        ReadOnce(provider)

        info.GlideMilliseconds = 0
        info.Volume = 1
        info.CoefficientGenerator = New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, 1).Create(info)
        Dim next4 = ReadOnce(provider)

        For idx = 1323 To next4.Length - 1
            Assert.AreEqual(1, next4(idx), 0.0001, $"Sample {idx}")
        Next
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_Fade100ms_SilentAfter4410Frames()
        UseConfig(100, 100)
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 10))
        ReadOnce(provider)
        ReadOnce(provider)

        provider.Pause()
        Dim chunk = ReadOnce(provider)
        Dim silent = ReadOnce(provider)

        Assert.AreEqual(ReadFrames, chunk.Length)
        Assert.IsTrue(chunk(0) > 0.99F, $"First sample {chunk(0)}")
        Assert.AreEqual(0.5, chunk(2205), 0.02)
        Assert.IsTrue(silent.All(Function(s) s = 0))
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_FadeZero_SilentAtOnce()
        UseConfig(100, 0)
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim stream As New TestInputStream(1, $"1 x {ReadFrames * 10}")
        Dim provider = CreateStartedProvider(storage, stream)

        provider.Pause()
        Dim chunk = ReadOnce(provider)

        Assert.AreEqual(ReadFrames, chunk.Length)
        Assert.IsTrue(chunk.All(Function(s) s = 0))
        Assert.AreEqual(CLng(2 * ReadFrames + 1), Consumed(stream))
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_SourceEndsInRead_DelayFollowsInSameRead()
        Dim storage As New TestAudioEnvironmentStorage("1:10")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames + 1000))

        Assert.AreEqual(ReadFrames, ReadOnce(provider).Length)

        Dim second = ReadOnce(provider)

        ' 1000 source frames and the 441 delayed frames
        Assert.AreEqual(1441, second.Length)
        Assert.IsTrue(second.All(Function(s) Math.Abs(s - 1) < 0.0001))
        Assert.AreEqual(0, ReadOnce(provider).Length)
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_SourceEndsDuringFade_SilenceGoesOn()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim provider = CreateProvider(storage, 0, CreateSource(ReadFrames * 2 + 500))
        ReadOnce(provider)
        ReadOnce(provider)

        provider.Pause()
        Dim chunk = ReadOnce(provider)
        Dim next1 = ReadOnce(provider)

        Assert.AreEqual(ReadFrames, chunk.Length)

        For idx = 500 To chunk.Length - 1
            Assert.AreEqual(0F, chunk(idx), $"Sample {idx}")
        Next

        Assert.AreEqual(ReadFrames, next1.Length)
        Assert.IsTrue(next1.All(Function(s) s = 0))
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
        Dim hosts As New OutputDeviceHosts()
        InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(hosts)

        Try
            Dim channel As New AudioPhysicalChannel()
            channel.AudioInterface = New TestFailingOutputInterface With {.ThrowOnPlay = True}

            channel.PlayTestSound()

            Assert.IsTrue(SpinWait.SpinUntil(Function() mLog.AudioErrors.Count > 0, 5000), "No message.")
            Assert.IsTrue(SpinWait.SpinUntil(Function() Not channel.IsActive, 5000), "The tone still shows as playing.")
            Assert.AreEqual(1, mLog.AudioErrors.Count)
            StringAssert.Contains(mLog.AudioErrors(0), "Device error in Play")
        Finally
            hosts.CloseAll()
            InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(Nothing)
        End Try
    End Sub


    <TestMethod>
    Public Sub AudioPhysicalChannel_TestToneDeviceStopFails_LoggedReleased()
        Dim notes As New List(Of String)()
        Dim hosts As New OutputDeviceHosts(
            Sub(ex, message)
                SyncLock notes
                    notes.Add(message)
                End SyncLock
            End Sub)
        InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(hosts)

        Try
            Dim output As New TestFailingOutputInterface With {.ThrowOnStop = True}
            Dim channel As New AudioPhysicalChannel()
            channel.AudioInterface = output

            channel.PlayTestSound()
            Assert.IsTrue(SpinWait.SpinUntil(Function() CountInputs(output) = 1, 5000), "The tone is not in the mix.")
            channel.StopTestSound()

            Assert.IsFalse(channel.IsActive)

            ' The tone fades out and leaves the mix only when the device is read
            Dim bytes = New Byte(441 * 4 * 2 - 1) {}

            For readIdx = 1 To 200
                output.Players(0).Provider.Read(bytes, 0, bytes.Length)
                Thread.Sleep(1)

                If CountInputs(output) = 0 Then Exit For
            Next

            Assert.IsTrue(SpinWait.SpinUntil(Function() output.Players(0).IsDisposed, 5000), "The device stays open.")
            Assert.AreEqual(0, mLog.AudioErrors.Count)

            SyncLock notes
                Assert.IsTrue(notes.Any(Function(n) n.Contains("Stopping the output device of")), String.Join("; ", notes))
            End SyncLock
        Finally
            hosts.CloseAll()
            InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(Nothing)
        End Try
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_TwoModifiers_Added()
        UseConfig(0)
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim generator As New TestCoefficientGenerator(New ChannelModifier(0, {0.25F}), New ChannelModifier(0, {0.5F}))
        Dim provider = CreateMixProvider(storage, CreateSource(ReadFrames * 2), generator)

        Assert.IsTrue(ReadOnce(provider).All(Function(s) Math.Abs(s - 0.75) < 0.0001))
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_TwoModifiersDelayed_EachAtItsDelay()
        UseConfig(0)
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim generator As New TestCoefficientGenerator(New ChannelModifier(0, {0.25F}), New ChannelModifier(10, {0.5F}))
        Dim provider = CreateMixProvider(storage, CreateSource(ReadFrames * 2), generator)

        Dim chunk = ReadOnce(provider)

        For idx = 0 To 440
            Assert.AreEqual(0.25, chunk(idx), 0.0001, $"Sample {idx}")
        Next

        For idx = 441 To chunk.Length - 1
            Assert.AreEqual(0.75, chunk(idx), 0.0001, $"Sample {idx}")
        Next
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_TwoModifiersStart_BlendsFromSilence()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim generator As New TestCoefficientGenerator(New ChannelModifier(0, {0.25F}), New ChannelModifier(0, {0.5F}))
        Dim provider = CreateMixProvider(storage, CreateSource(ReadFrames * 3), generator)

        AssertRamp(ReadOnce(provider), 0, 0.75F)

        Assert.IsTrue(ReadOnce(provider).All(Function(s) Math.Abs(s - 0.75) < 0.0001))
    End Sub


    <TestMethod>
    Public Sub VolumeProvider_TwoModifiersPause_FadesToSilence()
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim generator As New TestCoefficientGenerator(New ChannelModifier(0, {0.25F}), New ChannelModifier(0, {0.5F}))
        Dim provider = CreateMixProvider(storage, CreateSource(ReadFrames * 10), generator)
        ReadOnce(provider)
        ReadOnce(provider)

        provider.Pause()
        Dim chunk = ReadOnce(provider)

        Assert.IsTrue(chunk(0) > 0.7F, $"First sample {chunk(0)}")
        Assert.AreEqual(0F, chunk(chunk.Length - 1))
    End Sub


    <TestMethod>
    <DataRow(1000.0)>
    <DataRow(5000.0)>
    <DataRow(10000.0)>
    Public Sub VolumeProvider_MovingDelay_NoSampleSteps(frequency As Double)
        UseConfig(30)
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim source As New SampleProviders.SignalGenerator(44100, 1) With {
            .Type = SampleProviders.SignalGeneratorType.Sin, .Frequency = frequency, .Gain = 0.5
        }
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        info.CoefficientGenerator = New TestCoefficientGenerator(New ChannelModifier(10, {1.0F}))
        Dim lnk = storage.GetLinks(storage.LastLogicalChannel).ElementAt(0)
        Dim provider As New TestLinkProvider(source, info, lnk.Physical, lnk.Link)
        ReadOnce(provider)

        Dim all As New List(Of Single)()

        For stepIdx = 1 To 8
            info.GlideMilliseconds = 100
            info.CoefficientGenerator = New TestCoefficientGenerator(New ChannelModifier(10 + 0.5F * stepIdx, {1.0F}))
            all.AddRange(ReadOnce(provider))
        Next

        all.AddRange(ReadOnce(provider))
        all.AddRange(ReadOnce(provider))

        ' A sine fulfils y(n + 1) - 2 cos(w) y(n) + y(n - 1) = 0; a skipped or repeated sample breaks it
        Dim w = 2 * Math.PI * frequency / 44100
        Dim worst = Enumerable.Range(1, all.Count - 2).
            Max(Function(n) Math.Abs(all(n + 1) - 2 * Math.Cos(w) * all(n) + all(n - 1))) / 0.5

        Assert.IsTrue(worst < 0.05, $"Largest residual {worst:0.00000}")
    End Sub


    <TestMethod>
    Public Sub ChannelModifierCollection_ToWholeFrames_Rounded()
        Dim coll As New ChannelModifierCollection()
        coll.Add(New ChannelModifier(10.01F, {0.5F, 0.25F}))

        Dim res = coll.ToWholeFrames(44100)

        Assert.AreEqual(1, res.Count)
        Assert.AreEqual(10.0, res(0).Delay, 0.0001)
        Assert.AreEqual(0.5F, res(0).Volume(0))
        Assert.AreEqual(0.25F, res(0).Volume(1))
    End Sub


    <TestMethod>
    Public Sub ChannelModifierCollection_ToWholeFrames_WholeFramesSameInstance()
        Dim coll As New ChannelModifierCollection()
        coll.Add(New ChannelModifier(10, {1.0F}))
        coll.Add(New ChannelModifier(0, {1.0F}))

        Assert.AreSame(coll, coll.ToWholeFrames(44100))
    End Sub

#End Region

End Class
