Imports System.Globalization
Imports System.Threading
Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave


<TestClass>
<TestCategory("Output mixer")>
Public Class DeviceMixerTest

#Region " Fields "

    Private mStorage As TestAudioEnvironmentStorage

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub InitTest()
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(
            New TestConfig With {.VolumeBlendMilliseconds = 0, .StopFadeMilliseconds = 30})
        InterfaceMapper.SetInstance(Of ITestDataWriter)(Nothing)
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestStereoOutputInterface)()

        mStorage = New TestAudioEnvironmentStorage("1;1")
        mStorage.Physical(1).DeviceChannel = 2
    End Sub


    <TestCleanup>
    Public Sub CleanupTest()
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestMonoOutputInterface)()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub

#End Region


#Region " Test utility "

    Private Shared Function CreateMixer() As DeviceMixer
        Return New DeviceMixer(WaveFormat.CreateIeeeFloatWaveFormat(44100, 2))
    End Function


    Private Shared Function NewInput() As DeviceInput
        Return New DeviceInput(WaveFormat.CreateIeeeFloatWaveFormat(44100, 2), "Test")
    End Function


    Private Function AddLink(
        input As DeviceInput, samples As String, outputIdx As Integer, gain As Single, Optional delayMs As Single = 0
    ) As VolumeProvider
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        info.CoefficientGenerator = New TestCoefficientGenerator(New ChannelModifier(delayMs, {gain}))

        Return input.AddLink(
            New TestInputStream(1, samples), info, mStorage.Physical(outputIdx), mStorage.Links(outputIdx))
    End Function


    Private Shared Sub Start(mixer As DeviceMixer, input As DeviceInput)
        input.Prepare(4410)
        mixer.Add(input)
        input.Play()
    End Sub


    Private Shared Function ReadMix(mixer As DeviceMixer, frames As Integer) As Single()
        Dim buffer = New Single(frames * 2 - 1) {}
        Assert.AreEqual(buffer.Length, mixer.Read(buffer, 0, buffer.Length))

        Return buffer
    End Function


    Private Shared Sub FillBytes(bytes As Byte())
        For idx = 0 To bytes.Length - 1
            bytes(idx) = 255
        Next
    End Sub

#End Region


    <TestMethod>
    Public Sub DeviceMixer_TwoInputs_SumsSampleExact()
        Dim mixer = CreateMixer()
        Dim inputA = NewInput()
        AddLink(inputA, "0.25 x 10000", 0, 1)
        Dim inputB = NewInput()
        AddLink(inputB, "0.5 x 10000", 0, 0.5F)
        Start(mixer, inputA)
        Start(mixer, inputB)

        Dim buffer = ReadMix(mixer, 4410)

        For frameIdx = 0 To 4409
            Assert.AreEqual(0.5F, buffer(frameIdx * 2), $"Frame {frameIdx}")
            Assert.AreEqual(0F, buffer(frameIdx * 2 + 1), $"Frame {frameIdx}")
        Next
    End Sub


    <TestMethod>
    Public Sub DeviceMixer_TwoLinks_RoutedToTheirChannels()
        Dim mixer = CreateMixer()
        Dim input = NewInput()
        AddLink(input, "0.5 x 10000", 0, 0.5F)
        AddLink(input, "0.5 x 10000", 1, 1)
        Start(mixer, input)

        Dim buffer = ReadMix(mixer, 4410)

        For frameIdx = 0 To 4409
            Assert.AreEqual(0.25F, buffer(frameIdx * 2), $"Frame {frameIdx}")
            Assert.AreEqual(0.5F, buffer(frameIdx * 2 + 1), $"Frame {frameIdx}")
        Next
    End Sub


    <TestMethod>
    <DataRow(64)>
    <DataRow(100)>
    <DataRow(441)>
    <DataRow(512)>
    <DataRow(1024)>
    <DataRow(4410)>
    Public Sub DeviceMixer_TwoChannelsOfOneInput_StartInTheSameFrame(readFrames As Integer)
        Dim mixer = CreateMixer()
        Dim input = NewInput()
        AddLink(input, "0 x 1000; 0.5 x 20000", 0, 1)
        AddLink(input, "0 x 1000; 0.5 x 20000", 1, 1)
        Start(mixer, input)

        Dim left As New List(Of Single)()
        Dim right As New List(Of Single)()

        Do While left.Count < 3000
            Dim buffer = ReadMix(mixer, readFrames)

            For frameIdx = 0 To readFrames - 1
                left.Add(buffer(frameIdx * 2))
                right.Add(buffer(frameIdx * 2 + 1))
            Next
        Loop

        Assert.AreEqual(1000, left.FindIndex(Function(v) v <> 0F), "Channel 0")
        Assert.AreEqual(1000, right.FindIndex(Function(v) v <> 0F), "Channel 1")
    End Sub


    <TestMethod>
    Public Sub DeviceMixer_InputAddedBetweenReads_StartsInNextRead()
        Dim mixer = CreateMixer()
        Dim silence = ReadMix(mixer, 512)

        Assert.IsTrue(silence.All(Function(v) v = 0F))

        Dim input = NewInput()
        AddLink(input, "0.5 x 10000", 0, 1)
        AddLink(input, "0.5 x 10000", 1, 1)
        Start(mixer, input)

        Dim buffer = ReadMix(mixer, 512)

        Assert.AreEqual(0.5F, buffer(0))
        Assert.AreEqual(0.5F, buffer(1))
    End Sub


    <TestMethod>
    Public Sub DeviceMixer_ChannelDelays_ExactToTheFrame()
        Dim mixer = CreateMixer()
        Dim input = NewInput()
        AddLink(input, "0 x 100; 1; 0 x 20000", 0, 1, 0)
        AddLink(input, "0 x 100; 1; 0 x 20000", 1, 1, 10)
        Start(mixer, input)

        Dim buffer = ReadMix(mixer, 4410)

        For channel = 0 To 1
            Dim column = channel
            Dim nonZero = Enumerable.Range(0, 4410).Where(Function(f) buffer(f * 2 + column) <> 0F).ToList()
            Dim expectedIdx = If(channel = 0, 100, 541)

            Assert.AreEqual(1, nonZero.Count, $"Channel {channel}")
            Assert.AreEqual(expectedIdx, nonZero(0), $"Channel {channel}")
            Assert.AreEqual(1F, buffer(nonZero(0) * 2 + channel), $"Channel {channel}")
        Next
    End Sub


    <TestMethod>
    Public Sub DeviceMixer_InputStopped_EndsAfterFadeWithoutStep()
        Dim mixer = CreateMixer()
        Dim ended As New AutoResetEvent(False)
        AddHandler mixer.InputEnded, Sub(sender, endedInput) ended.Set()

        Dim input = NewInput()
        AddLink(input, "0.5 x 400000", 0, 1)
        Start(mixer, input)
        ReadMix(mixer, 4410)

        input.Stop()

        Dim collected As New List(Of Single)()
        Dim blocks = 0

        Do While Not input.IsEnded AndAlso blocks < 50
            Dim buffer = ReadMix(mixer, 441)

            For frameIdx = 0 To 440
                collected.Add(buffer(frameIdx * 2))
            Next

            blocks += 1
        Loop

        Assert.IsTrue(input.IsEnded, "The input has not ended")

        For idx = 1 To collected.Count - 1
            Assert.IsTrue(Math.Abs(collected(idx) - collected(idx - 1)) <= 0.002F, $"Step at {idx}")
        Next

        Assert.AreEqual(0F, collected(collected.Count - 1))
        Assert.IsTrue(ended.WaitOne(5000), "InputEnded was not raised")
        Assert.IsTrue(mixer.Remove(input))
        Assert.IsTrue(ReadMix(mixer, 441).All(Function(v) v = 0F))
    End Sub


    <TestMethod>
    <DataRow(0.75F, 1.0F)>
    <DataRow(-0.75F, -1.0F)>
    Public Sub DeviceMixer_Overs_CountedAndClamped(value As Single, expected As Single)
        Dim mixer = CreateMixer()
        Dim text = $"{value.ToString(CultureInfo.InvariantCulture)} x 10000"
        Dim inputA = NewInput()
        AddLink(inputA, text, 0, 1)
        Dim inputB = NewInput()
        AddLink(inputB, text, 0, 1)
        Start(mixer, inputA)
        Start(mixer, inputB)

        Dim buffer = ReadMix(mixer, 100)

        For frameIdx = 0 To 99
            Assert.AreEqual(expected, buffer(frameIdx * 2), $"Frame {frameIdx}")
        Next

        Assert.AreEqual(100L, mStorage.Physical(0).LevelMeter.ClippedSamples)
        Assert.AreEqual(0L, mStorage.Physical(1).LevelMeter.ClippedSamples)
    End Sub


    <TestMethod>
    Public Sub DeviceMixer_NaN_WritesZero()
        Dim mixer = CreateMixer()
        Dim input = NewInput()
        AddLink(input, "0.5 x 10000", 0, Single.NaN)
        Start(mixer, input)

        Dim buffer = ReadMix(mixer, 100)

        Assert.IsTrue(buffer.All(Function(v) v = 0F AndAlso Not Single.IsNaN(v)))
        Assert.AreEqual(0L, mStorage.Physical(0).LevelMeter.ClippedSamples)
    End Sub


    <TestMethod>
    Public Sub DeviceMixer_Meters_PerDeviceChannel()
        Dim mixer = CreateMixer()
        Dim inputA = NewInput()
        AddLink(inputA, "0.25 x 10000", 0, 1)
        Dim inputB = NewInput()
        AddLink(inputB, "0.5 x 10000", 1, 1)
        Start(mixer, inputA)
        Start(mixer, inputB)

        ReadMix(mixer, 441)

        Dim level0 = mStorage.Physical(0).LevelMeter.ReadAndReset()
        Dim level1 = mStorage.Physical(1).LevelMeter.ReadAndReset()

        Assert.AreEqual(0.25F, level0.Peak, 0.000001F)
        Assert.AreEqual(0.25F, level0.Rms, 0.000001F)
        Assert.AreEqual(0.5F, level1.Peak, 0.000001F)
        Assert.AreEqual(0.5F, level1.Rms, 0.000001F)
    End Sub


    <TestMethod>
    Public Sub DeviceMixer_ByteBuffer_WrittenEveryFrame()
        Dim mixer = CreateMixer()
        Dim bytes = New Byte(4410 * 8 - 1) {}
        FillBytes(bytes)

        Assert.AreEqual(bytes.Length, CType(mixer, IWaveProvider).Read(bytes, 0, bytes.Length))

        For idx = 0 To 4410 * 2 - 1
            Assert.AreEqual(0F, BitConverter.ToSingle(bytes, idx * 4), $"Float {idx}")
        Next

        Dim input = NewInput()
        AddLink(input, "0.5 x 10000", 0, 1)
        Start(mixer, input)
        FillBytes(bytes)

        Assert.AreEqual(bytes.Length, CType(mixer, IWaveProvider).Read(bytes, 0, bytes.Length))

        For idx = 0 To 4410 * 2 - 1
            Assert.AreEqual(If(idx Mod 2 = 0, 0.5F, 0F), BitConverter.ToSingle(bytes, idx * 4), $"Float {idx}")
        Next
    End Sub


    <TestMethod>
    Public Sub DeviceMixer_SeekWhilePlaying_AppliedAtNextRead()
        Dim mixer = CreateMixer()
        Dim input = NewInput()
        AddLink(input, "0.1 x 44100; 0.9 x 44100", 0, 1)
        Start(mixer, input)

        Assert.AreEqual(0.1F, ReadMix(mixer, 100)(0))

        input.Seek(TimeSpan.FromSeconds(1))

        Assert.AreEqual(TimeSpan.FromSeconds(1).Ticks, input.PendingSeekTicks)
        Assert.AreEqual(0.9F, ReadMix(mixer, 100)(0))
        Assert.AreEqual(-1L, input.PendingSeekTicks)
    End Sub


    <TestMethod>
    Public Sub DeviceMixer_Paused_SilentAndResumes()
        Dim mixer = CreateMixer()
        Dim input = NewInput()
        AddLink(input, "0.5 x 400000", 0, 1)
        Start(mixer, input)
        ReadMix(mixer, 4410)

        input.Pause()
        ReadMix(mixer, 4410)

        Assert.IsTrue(ReadMix(mixer, 4410).All(Function(v) v = 0F))
        Assert.IsFalse(input.IsEnded)

        input.Play()
        ReadMix(mixer, 4410)

        Assert.AreEqual(0.5F, ReadMix(mixer, 4410)(4409 * 2))
    End Sub

End Class
