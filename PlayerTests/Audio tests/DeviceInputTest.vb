Imports System.IO
Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave


<TestClass>
<TestCategory("Output mixer")>
Public Class DeviceInputTest

#Region " Helper class TestRun "

    ''' <summary>
    ''' The same links of one file read twice: by one input with one reader, and by one input per link, each with a
    ''' reader of its own (the chains of stage 2), each set in a mixer of its own.
    ''' </summary>
    Private NotInheritable Class TestRun

        Public ReadOnly Property OneReader As DeviceInput


        Public ReadOnly Property PerLink As New List(Of DeviceInput)()


        Public ReadOnly Property OneReaderMixer As DeviceMixer


        Public ReadOnly Property PerLinkMixer As DeviceMixer


        Public ReadOnly Property Infos As New List(Of AudioPlaybackInfo)()


        Public ReadOnly Property Channels As Integer


        Public Sub New(storage As TestAudioEnvironmentStorage, wave As Byte(), ParamArray modifiers As ChannelModifier()())
            Channels = storage.Physical.Count
            Dim format = WaveFormat.CreateIeeeFloatWaveFormat(44100, Channels)
            OneReaderMixer = New DeviceMixer(format)
            PerLinkMixer = New DeviceMixer(format)
            OneReader = New DeviceInput(format, "One reader", New WaveFileReader(New MemoryStream(wave)))

            For linkIdx = 0 To modifiers.Length - 1
                Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
                info.CoefficientGenerator = New TestCoefficientGenerator(modifiers(linkIdx))
                Infos.Add(info)

                OneReader.AddLink(info, storage.Physical(linkIdx), storage.Links(linkIdx))

                Dim own As New DeviceInput(format, $"Link {linkIdx}", New WaveFileReader(New MemoryStream(wave)))
                own.AddLink(info, storage.Physical(linkIdx), storage.Links(linkIdx))
                PerLink.Add(own)
            Next

            Start(OneReaderMixer, OneReader)

            For Each own In PerLink
                Start(PerLinkMixer, own)
            Next
        End Sub


        Public ReadOnly Property IsPerLinkEnded As Boolean
            Get
                Return PerLink.All(Function(i) i.IsEnded)
            End Get
        End Property


        Public Sub ForEachInput(act As Action(Of DeviceInput))
            act(OneReader)
            PerLink.ForEach(act)
        End Sub


        ''' <summary>
        ''' One read of both mixers; asserts that they give the same samples and returns them.
        ''' </summary>
        Public Function ReadBoth(frames As Integer, text As String) As Single()
            Dim oneReaderMix = ReadMix(OneReaderMixer, frames, Channels)
            Dim perLinkMix = ReadMix(PerLinkMixer, frames, Channels)

            For idx = 0 To oneReaderMix.Length - 1
                If oneReaderMix(idx) <> perLinkMix(idx) Then
                    Assert.Fail($"{text}, frame {idx \ Channels}, channel {idx Mod Channels}: {oneReaderMix(idx)}, expected {perLinkMix(idx)}")
                End If
            Next

            Return oneReaderMix
        End Function

    End Class

#End Region


#Region " Constants "

    ''' <summary>
    ''' Device reads of different sizes, taken in turn.
    ''' </summary>
    Private Shared ReadOnly sReadFrames As Integer() = {512, 441, 1024, 100, 4410, 333}

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub InitTest()
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        InterfaceMapper.SetInstance(Of ITestDataWriter)(Nothing)
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())
    End Sub


    <TestCleanup>
    Public Sub CleanupTest()
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestMonoOutputInterface)()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub

#End Region


#Region " Test utility "

    ''' <summary>
    ''' Three outputs on the three channels of one device.
    ''' </summary>
    Private Shared Function CreateStorage() As TestAudioEnvironmentStorage
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestTripleOutputInterface)()
        Dim storage As New TestAudioEnvironmentStorage("1;1;1")

        For idx = 0 To 2
            storage.Physical(idx).DeviceChannel = idx + 1
        Next

        Return storage
    End Function


    ''' <summary>
    ''' Noise, the same for the same length: any frame offset changes every sample.
    ''' </summary>
    Private Shared Function CreateNoise(frames As Integer, channels As Integer) As Single()
        Dim random As New Random(17)
        Dim samples = New Single(frames * channels - 1) {}

        For idx = 0 To samples.Length - 1
            samples(idx) = CSng(random.NextDouble() - 0.5)
        Next

        Return samples
    End Function


    ''' <summary>
    ''' A float WAV file of the samples.
    ''' </summary>
    Private Shared Function CreateWave(samples As Single(), channels As Integer, Optional rate As Integer = 44100) As Byte()
        Using stream As New MemoryStream()
            Using writer As New WaveFileWriter(
                New NAudio.Utils.IgnoreDisposeStream(stream), WaveFormat.CreateIeeeFloatWaveFormat(rate, channels))
                writer.WriteSamples(samples, 0, samples.Length)
            End Using

            Return stream.ToArray()
        End Using
    End Function


    Private Shared Function CreateNoiseWave(frames As Integer, channels As Integer, Optional rate As Integer = 44100) As Byte()
        Return CreateWave(CreateNoise(frames, channels), channels, rate)
    End Function


    Private Shared Sub Start(mixer As DeviceMixer, input As DeviceInput)
        input.Prepare(4410)
        mixer.Add(input)
        input.Play()
    End Sub


    Private Shared Function ReadMix(mixer As DeviceMixer, frames As Integer, channels As Integer) As Single()
        Dim buffer = New Single(frames * channels - 1) {}
        Assert.AreEqual(buffer.Length, mixer.Read(buffer, 0, buffer.Length))

        Return buffer
    End Function


    Private Shared Function Modifier(delay As Single, left As Single, right As Single) As ChannelModifier
        Return New ChannelModifier(delay, {left, right})
    End Function


    ''' <summary>
    ''' The links of most tests: no delay, 7.5 ms (rounded to 331 frames), and two modifiers at 20 and 35 ms.
    ''' </summary>
    Private Shared Function CreateRun(storage As TestAudioEnvironmentStorage, wave As Byte()) As TestRun
        Return New TestRun(
            storage, wave,
            {Modifier(0, 0.5F, 0.25F)},
            {Modifier(7.5F, 0.3F, 0.6F)},
            {Modifier(20, 1, 0), Modifier(35, 0.2F, 0.2F)})
    End Function


    ''' <summary>
    ''' Mix a stereo file on two outputs, a resampled mono file and a tone for 1000 reads of 10 ms, with a gliding effect
    ''' on the stereo file, a pause, a resume and seeks; the reads from the 100th on that allocated.
    ''' </summary>
    ''' <returns>Per allocating read: its bytes and the garbage collections during it</returns>
    Private Shared Function MeasureSteadyReads() As Dictionary(Of Integer, String)
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestStereoOutputInterface)()
        Dim storage As New TestAudioEnvironmentStorage("1;1:10")
        storage.Physical(1).DeviceChannel = 2
        Dim format = WaveFormat.CreateIeeeFloatWaveFormat(48000, 2)
        Dim mixer As New DeviceMixer(format)

        ' A stereo file on both outputs, a resampled mono file, a test tone; a gliding effect on the stereo file
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        info.CoefficientGenerator = New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, 2).Create(info)
        Dim fileInput As New DeviceInput(
            format, "Stereo", New WaveFileReader(New MemoryStream(CreateNoiseWave(48000 * 12, 2, 48000))))
        fileInput.AddLink(info, storage.Physical(0), storage.Links(0))
        fileInput.AddLink(info, storage.Physical(1), storage.Links(1))

        Dim monoInfo As New AudioPlaybackInfo With {.Volume = 0.5F, .PanningModel = PanningModels.Fixed}
        monoInfo.CoefficientGenerator =
            New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, 1).Create(monoInfo)
        Dim resampledInput As New DeviceInput(
            format, "Mono", New WaveFileReader(New MemoryStream(CreateNoiseWave(44100 * 12, 1))))
        resampledInput.AddLink(monoInfo, storage.Physical(0), storage.Links(0))

        Dim toneInput As New DeviceInput(format, "Tone", New SampleProviders.SignalGenerator(48000, 1) With {.Gain = 0.1})
        toneInput.AddLink(monoInfo, storage.Physical(1), storage.Links(1))

        For Each mixInput In {fileInput, resampledInput, toneInput}
            Start(mixer, mixInput)
        Next

        Dim buffer = New Single(480 * 2 - 1) {}
        Dim reads As New Dictionary(Of Integer, String)()

        For readIdx = 0 To 999
            ' The player changes the coefficients on another thread: here they are left out of the count
            If readIdx Mod 10 = 5 Then
                info.GlideMilliseconds = 100
                info.Volume = If(readIdx Mod 20 = 5, 0.5F, 1)
                info.CoefficientGenerator =
                    New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, 2).Create(info)
            End If

            Select Case readIdx
                Case 400
                    fileInput.Pause()
                Case 450
                    fileInput.Play()
                Case 500
                    fileInput.Seek(TimeSpan.FromSeconds(1))
                Case 600
                    resampledInput.Seek(TimeSpan.FromSeconds(2))
            End Select

            Dim collections = GC.CollectionCount(0)
            Dim before = GC.GetAllocatedBytesForCurrentThread()
            mixer.Read(buffer, 0, buffer.Length)
            Dim delta = GC.GetAllocatedBytesForCurrentThread() - before
            collections = GC.CollectionCount(0) - collections

            ' The first reads size the buffers; NAudio's resampler takes a new input buffer after a reset (a seek)
            If readIdx = 600 Then
                Assert.IsTrue(delta < 4096, $"The seek of the resampled input took {delta} bytes.")
            ElseIf readIdx >= 100 AndAlso delta <> 0 Then
                reads(readIdx) = $"{delta} bytes, {collections} collection(s)"
            End If
        Next

        Assert.IsTrue(buffer.Any(Function(s) s <> 0), "Nothing sounds.")
        Assert.IsFalse(fileInput.IsEnded OrElse resampledInput.IsEnded OrElse toneInput.IsEnded)

        Return reads
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub DeviceInput_ThreeLinksOneReader_SameSamplesAsReaderPerLink()
        Dim run = CreateRun(CreateStorage(), CreateNoiseWave(44100 * 3, 2))
        Dim nonZero = 0

        For readIdx = 0 To 59
            ' An effect glides the second link to another delay and other gains
            If readIdx = 20 Then
                run.Infos(1).GlideMilliseconds = 200
                run.Infos(1).CoefficientGenerator = New TestCoefficientGenerator(Modifier(9, 0.6F, 0.1F))
            End If

            Dim mix = run.ReadBoth(sReadFrames(readIdx Mod sReadFrames.Length), $"Read {readIdx}")
            nonZero += mix.Count(Function(s) s <> 0)
        Next

        Assert.IsTrue(nonZero > 100000, $"Only {nonZero} samples sound.")
        Assert.AreEqual(3, run.OneReader.LinkCount)
    End Sub


    <TestMethod>
    Public Sub DeviceInput_PauseResumeSeekStop_SameSamplesAsReaderPerLink()
        Dim run = CreateRun(CreateStorage(), CreateNoiseWave(44100 * 3, 2))
        Dim readIdx = 0

        Do While Not run.OneReader.IsEnded AndAlso readIdx < 200
            Select Case readIdx
                Case 10
                    run.ForEachInput(Sub(i) i.Pause())
                Case 14
                    run.ForEachInput(Sub(i) i.Play())
                Case 20
                    run.ForEachInput(Sub(i) i.Seek(TimeSpan.FromSeconds(0.5)))
                Case 30
                    run.ForEachInput(Sub(i) i.Stop())
            End Select

            run.ReadBoth(sReadFrames(readIdx Mod sReadFrames.Length), $"Read {readIdx}")
            Assert.AreEqual(run.IsPerLinkEnded, run.OneReader.IsEnded, $"Ended at read {readIdx}")
            readIdx += 1
        Loop

        Assert.IsTrue(run.OneReader.IsEnded, "The stopped input has not ended.")
        Assert.IsTrue(readIdx > 30, $"Ended at read {readIdx}, before the stop.")
    End Sub


    <TestMethod>
    Public Sub DeviceInput_EndWithLongestDelay_DrainsThenEnds()
        Dim run = New TestRun(
            CreateStorage(), CreateNoiseWave(2000, 2),
            {Modifier(0, 1, 0)},
            {Modifier(10, 1, 0)},
            {Modifier(300, 1, 0)})
        Dim columns = Enumerable.Range(0, 3).Select(Function(c) New List(Of Single)()).ToList()

        Do While Not run.OneReader.IsEnded AndAlso columns(0).Count < 44100
            Dim mix = run.ReadBoth(441, $"Frame {columns(0).Count}")

            For idx = 0 To mix.Length - 1
                columns(idx Mod 3).Add(mix(idx))
            Next
        Loop

        Assert.IsTrue(run.OneReader.IsEnded, "Not ended.")
        Assert.IsTrue(run.IsPerLinkEnded, "The inputs per link have not ended.")

        ' 2000 frames and the 300 ms of the longest delay: the read with frame 15230 ends it
        Assert.AreEqual(15435, columns(0).Count)
        Assert.AreEqual(1999, columns(0).FindLastIndex(Function(s) s <> 0))
        Assert.AreEqual(1999 + 441, columns(1).FindLastIndex(Function(s) s <> 0))
        Assert.AreEqual(13230, columns(2).FindIndex(Function(s) s <> 0))
        Assert.AreEqual(1999 + 13230, columns(2).FindLastIndex(Function(s) s <> 0))
    End Sub


    <TestMethod>
    Public Sub DeviceInput_Stop_AllLinksFadeInStep()
        Dim samples = Enumerable.Repeat(0.5F, 200000).ToArray()
        Dim run = New TestRun(
            CreateStorage(), CreateWave(samples, 2),
            {Modifier(0, 1, 0)},
            {Modifier(5, 0.5F, 0)},
            {Modifier(0, 0.25F, 0)})
        run.ReadBoth(4410, "Start")
        run.ReadBoth(4410, "Plateau")

        run.OneReader.Stop()
        Dim fade = ReadMix(run.OneReaderMixer, 4410, 3)

        For frameIdx = 0 To 4409
            Assert.AreEqual(fade(frameIdx * 3) * 0.5F, fade(frameIdx * 3 + 1), 0.000001F, $"Frame {frameIdx}")
            Assert.AreEqual(fade(frameIdx * 3) * 0.25F, fade(frameIdx * 3 + 2), 0.000001F, $"Frame {frameIdx}")
        Next

        Assert.IsTrue(fade(0) > 0.49F, $"First sample {fade(0)}")
        Assert.AreEqual(0F, fade(4409 * 3))
        Assert.IsFalse(run.OneReader.IsEnded, "Ended before two silent reads.")

        ReadMix(run.OneReaderMixer, 4410, 3)
        ReadMix(run.OneReaderMixer, 4410, 3)

        Assert.IsTrue(run.OneReader.IsEnded, "Not ended after two silent reads.")
    End Sub


    <TestMethod>
    Public Sub DeviceInput_LinkDisabledWhilePlaying_OnlyItsChannelBlendsOut()
        Dim wave = CreateNoiseWave(44100 * 2, 2)
        Dim storage = CreateStorage()
        Dim run = CreateRun(storage, wave)
        Dim reference = CreateRun(CreateStorage(), wave)
        run.ReadBoth(4410, "Start")
        reference.ReadBoth(4410, "Start")

        storage.Links(1).IsEnabled = False
        Dim changed = ReadMix(run.OneReaderMixer, 4410, 3)
        Dim unchanged = ReadMix(reference.OneReaderMixer, 4410, 3)
        Dim after = ReadMix(run.OneReaderMixer, 4410, 3)

        For frameIdx = 0 To 4409
            Assert.AreEqual(unchanged(frameIdx * 3), changed(frameIdx * 3), $"Column 0, frame {frameIdx}")
            Assert.AreEqual(unchanged(frameIdx * 3 + 2), changed(frameIdx * 3 + 2), $"Column 2, frame {frameIdx}")
            Assert.AreEqual(0F, after(frameIdx * 3 + 1), $"Column 1 after the blend, frame {frameIdx}")
        Next

        ' The blend starts from what was heard
        Assert.AreEqual(unchanged(1), changed(1), "Column 1 stopped with a step.")
        Assert.IsTrue(Math.Abs(changed(1)) > 0, "Column 1 was silent.")
    End Sub


    <TestMethod>
    Public Sub DeviceInput_LinkRemovedWhilePlaying_ItsChannelBlendsOut()
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestStereoOutputInterface)()
        Dim storage As New TestAudioEnvironmentStorage("1;1")
        storage.Physical(1).DeviceChannel = 2
        Dim format = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2)
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        info.CoefficientGenerator = New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, 1).Create(info)
        Dim mixer As New DeviceMixer(format)
        Dim input As New DeviceInput(format, "Test", New TestInputStream(1, "0.5 x 100000"))
        input.AddLink(info, storage.Physical(0), storage.Links(0))
        input.AddLink(info, storage.Physical(1), storage.Links(1))
        Start(mixer, input)
        ReadMix(mixer, 4410, 2)
        Dim before = ReadMix(mixer, 4410, 2)

        ' As the player does after a change of the environment
        storage.Links.Remove(storage.Links(1))
        info.CoefficientGenerator = New PanningCoefficientGeneratorFactory(storage.LastLogicalChannel, storage, 1).Create(info)
        ReadMix(mixer, 4410, 2)
        Dim after = ReadMix(mixer, 4410, 2)

        Assert.IsTrue(before(1) > 0.1F, $"Column 1 before: {before(1)}")
        Assert.IsTrue(after.Where(Function(s, idx) idx Mod 2 = 1).All(Function(s) s = 0), "Column 1 still sounds.")
        Assert.IsTrue(after.Where(Function(s, idx) idx Mod 2 = 0).All(Function(s) s > 0.1F), "Column 0 is silent.")
        Assert.IsFalse(input.IsEnded)
    End Sub


    <TestMethod>
    Public Sub DeviceInput_Resampled_OneResamplerForAllLinks()
        Dim storage = CreateStorage()
        Dim format = WaveFormat.CreateIeeeFloatWaveFormat(48000, 3)
        Dim input As New DeviceInput(format, "Test", New WaveFileReader(New MemoryStream(CreateNoiseWave(44100, 2))))
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        info.CoefficientGenerator = New TestCoefficientGenerator(Modifier(0, 1, 0))

        For linkIdx = 0 To 2
            input.AddLink(info, storage.Physical(linkIdx), storage.Links(linkIdx))
        Next

        Dim mixer As New DeviceMixer(format)
        Start(mixer, input)

        ReadMix(mixer, 4800, 3)
        Dim mix = ReadMix(mixer, 4800, 3)

        Assert.AreEqual(44100, input.ResampledRate)

        For frameIdx = 0 To 4799
            Assert.AreEqual(mix(frameIdx * 3), mix(frameIdx * 3 + 1), $"Frame {frameIdx}")
            Assert.AreEqual(mix(frameIdx * 3), mix(frameIdx * 3 + 2), $"Frame {frameIdx}")
        Next

        Assert.IsTrue(mix.Any(Function(s) Math.Abs(s) > 0.1F))
    End Sub


    <TestMethod>
    Public Sub DeviceInput_ReadsLargerThanPrepared_DelaysExact()
        Dim noise = CreateNoise(44100 * 2, 2)
        Dim run = New TestRun(
            CreateStorage(), CreateWave(noise, 2),
            {Modifier(0, 1, 0)},
            {Modifier(500, 1, 0)},
            {Modifier(1000, 1, 0)})
        Dim delays = {0, 22050, 44100}
        Dim frame = 0

        ' Prepared for 4410 frames: the long reads slide the history or take a larger buffer
        For Each frames In {4410, 20000, 512, 30000, 441, 50000, 1000}
            Dim mix = run.ReadBoth(frames, $"Read of {frames}")

            For frameIdx = 0 To frames - 1
                ' After the start blend
                If frame + frameIdx < 4410 Then Continue For

                For column = 0 To 2
                    Dim sourceFrame = frame + frameIdx - delays(column)
                    Dim expected = If(sourceFrame >= 0 AndAlso sourceFrame < 88200, noise(sourceFrame * 2), 0F)

                    If mix(frameIdx * 3 + column) <> expected Then
                        Assert.Fail($"Frame {frame + frameIdx}, column {column}: {mix(frameIdx * 3 + column)}, expected {expected}")
                    End If
                Next
            Next

            frame += frames
        Next
    End Sub


    <TestMethod>
    Public Sub DeviceInput_SteadyMixerReads_AllocateNothing()
        ' One read with bytes that an identical second run does not repeat is not the mix's (seen once on CI, never
        ' locally); an allocation of the mix comes back at the same read, a periodic one in many reads
        Dim first = MeasureSteadyReads()
        Dim second = MeasureSteadyReads()
        Dim repeated = first.Keys.Intersect(second.Keys).ToList()
        Dim describe = Function(reads As Dictionary(Of Integer, String)) _
            String.Join(", ", reads.Take(20).Select(Function(r) $"{r.Key}: {r.Value}"))

        Assert.IsTrue(
            first.Count <= 1 AndAlso second.Count <= 1 AndAlso repeated.Count = 0,
            $"Bytes per read: {describe(first)}; in the second run: {describe(second)}")
    End Sub

#End Region

End Class
