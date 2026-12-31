Imports System.IO
Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave


<TestClass>
<TestCategory("Output mixer")>
Public Class VolumeCeilingTest

#Region " Helper class TestRun "

    ''' <summary>
    ''' One quarter-rate sine file on one mono output through one link, started in a mixer of its own.
    ''' </summary>
    Private NotInheritable Class TestRun

        Public ReadOnly Property Storage As TestAudioEnvironmentStorage


        Public ReadOnly Property Mixer As DeviceMixer


        Public ReadOnly Property Input As DeviceInput


        Public ReadOnly Property Info As AudioPlaybackInfo


        Public ReadOnly Property Factory As PanningCoefficientGeneratorFactory


        Public Sub New(deviceRate As Integer, volume As Single, truePeak As Single)
            InterfaceMapper.SetType(Of IAudioOutputInterface, TestMonoOutputInterface)()
            Storage = New TestAudioEnvironmentStorage("1")
            Dim format = WaveFormat.CreateIeeeFloatWaveFormat(deviceRate, 1)
            Mixer = New DeviceMixer(format)
            Input = New DeviceInput(format, "Ceiling", New WaveFileReader(New MemoryStream(CreateWave())), True, truePeak)
            Info = New AudioPlaybackInfo With {.Volume = volume, .PanningModel = PanningModels.Fixed}
            Factory = New PanningCoefficientGeneratorFactory(Storage.LastLogicalChannel, Storage, 1)
            Info.CoefficientGenerator = Factory.Create(Info)
            Input.AddLink(Info, Storage.Physical(0), Storage.Links(0))
            Storage.Physical(0).LevelMeter.ResetClipping()

            Input.Prepare(4410)
            Mixer.Add(Input)
            Input.Play()
        End Sub


        Public ReadOnly Property ClippedSamples As Long
            Get
                Return Storage.Physical(0).LevelMeter.ClippedSamples
            End Get
        End Property


        Public Function Read(reads As Integer) As List(Of Single)
            Dim result As New List(Of Single)()
            Dim readIdx = 0

            Do While Not Input.IsEnded AndAlso readIdx < reads
                result.AddRange(ReadMix(Mixer))
                readIdx += 1
            Loop

            Return result
        End Function


        Public Function ReadToEnd() As List(Of Single)
            Return Read(1000)
        End Function

    End Class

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
        OutputDeviceHosts.KeepResampledBelowClipping = True
        OutputDeviceHosts.ResamplingQuality = ResamplingQualities.High
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestMonoOutputInterface)()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub

#End Region


#Region " Test utility "

    ''' <summary>
    ''' The quarter-rate sine: the samples are +-1, the curve between them peaks at sqrt(2).
    ''' </summary>
    Private Shared Function CreateSamples() As Single()
        Return Enumerable.Range(0, 44100).Select(
            Function(n) CSng(Math.Sqrt(2) * Math.Sin(Math.PI / 2 * n + Math.PI / 4))).ToArray()
    End Function


    Private Shared Function CreateWave() As Byte()
        Dim samples = CreateSamples()

        Using stream As New MemoryStream()
            Using writer As New WaveFileWriter(
                New NAudio.Utils.IgnoreDisposeStream(stream), WaveFormat.CreateIeeeFloatWaveFormat(44100, 1))
                writer.WriteSamples(samples, 0, samples.Length)
            End Using

            Return stream.ToArray()
        End Using
    End Function


    Private Shared Function MeasurePeak() As Single
        Return TruePeakMeter.Measure(New WaveFileReader(New MemoryStream(CreateWave())).ToSampleProvider())
    End Function


    Private Shared Function ReadMix(mixer As DeviceMixer) As Single()
        Dim buffer = New Single(479) {}
        Assert.AreEqual(buffer.Length, mixer.Read(buffer, 0, buffer.Length))

        Return buffer
    End Function


    Private Shared Function CreateRun(deviceRate As Integer, volume As Single, Optional isCeilingOn As Boolean = True) As TestRun
        OutputDeviceHosts.KeepResampledBelowClipping = isCeilingOn

        Return New TestRun(deviceRate, volume, MeasurePeak())
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub DeviceInput_Resampled_CeilingBelowOneOverPeak()
        Dim run As New TestRun(48000, 1, 1.25F)

        Assert.AreEqual(1 / (1.25F * DeviceInput.ResampledPeakMargin), run.Input.VolumeCeiling, 0.000001F)
    End Sub


    <TestMethod>
    Public Sub DeviceInput_NotResampled_NoCeiling()
        Dim run As New TestRun(44100, 1, 1.25F)

        Assert.AreEqual(Single.PositiveInfinity, run.Input.VolumeCeiling)
    End Sub


    <TestMethod>
    Public Sub DeviceInput_SettingOff_NoCeiling()
        OutputDeviceHosts.KeepResampledBelowClipping = False
        Dim run As New TestRun(48000, 1, 1.25F)

        Assert.AreEqual(Single.PositiveInfinity, run.Input.VolumeCeiling)
    End Sub


    <TestMethod>
    Public Sub DeviceInput_PeakUnknown_NoCeiling()
        Dim run As New TestRun(48000, 1, 0)

        Assert.AreEqual(Single.PositiveInfinity, run.Input.VolumeCeiling)
    End Sub


    <TestMethod>
    <DataRow(ResamplingQualities.High)>
    <DataRow(ResamplingQualities.Fast)>
    Public Sub Mix_QuarterRateSineResampled_CeilingOn_NoClippedSamples(quality As ResamplingQualities)
        OutputDeviceHosts.ResamplingQuality = quality
        Dim run = CreateRun(48000, 1)

        Dim mix = run.ReadToEnd()

        Assert.IsTrue(run.Input.IsEnded)
        Assert.AreEqual(0L, run.ClippedSamples)
        Assert.IsTrue(mix.Max(Function(s) Math.Abs(s)) > 0.95F, $"Largest sample {mix.Max(Function(s) Math.Abs(s))}")
    End Sub


    <TestMethod>
    <DataRow(ResamplingQualities.High)>
    <DataRow(ResamplingQualities.Fast)>
    Public Sub Mix_QuarterRateSineResampled_CeilingOff_ClippedSamples(quality As ResamplingQualities)
        OutputDeviceHosts.ResamplingQuality = quality
        Dim run = CreateRun(48000, 1, False)

        run.ReadToEnd()

        Assert.IsTrue(run.ClippedSamples > 0, $"Clipped samples {run.ClippedSamples}")
    End Sub


    <TestMethod>
    Public Sub Mix_VolumeBelowCeiling_SamplesUnchanged()
        Dim expected = CreateRun(48000, 0.5F, False).ReadToEnd()
        Dim actual = CreateRun(48000, 0.5F).ReadToEnd()

        Assert.AreEqual(expected.Count, actual.Count)

        For idx = 0 To expected.Count - 1
            Assert.AreEqual(expected(idx), actual(idx), $"Sample {idx}")
        Next
    End Sub


    <TestMethod>
    Public Sub Mix_VolumeAboveCeiling_SameAsVolumeAtCeiling()
        Dim runA = CreateRun(48000, 1)
        Dim runB = CreateRun(48000, runA.Input.VolumeCeiling, False)

        Dim expected = runB.ReadToEnd()
        Dim actual = runA.ReadToEnd()

        Assert.AreEqual(expected.Count, actual.Count)

        For idx = 0 To expected.Count - 1
            Assert.AreEqual(expected(idx), actual(idx), 0.000001F, $"Sample {idx}")
        Next
    End Sub


    <TestMethod>
    Public Sub Mix_NotResampled_SamplesUnchanged()
        Dim expected = CreateRun(44100, 1, False).ReadToEnd()
        Dim actual = CreateRun(44100, 1).ReadToEnd()

        Assert.AreEqual(expected.Count, actual.Count)

        For idx = 0 To expected.Count - 1
            Assert.AreEqual(expected(idx), actual(idx), $"Sample {idx}")
        Next
    End Sub


    <TestMethod>
    <DataRow(True, False)>
    <DataRow(False, True)>
    Public Sub Mix_EffectRaisesVolumeAboveCeiling_ClippedOnlyWithoutCeiling(isCeilingOn As Boolean, expectClipped As Boolean)
        Dim run = CreateRun(48000, 0.5F, isCeilingOn)
        run.Read(10)

        run.Info.GlideMilliseconds = 100
        run.Info.Volume = 1
        run.Info.CoefficientGenerator = run.Factory.Create(run.Info)
        run.ReadToEnd()

        If expectClipped Then
            Assert.IsTrue(run.ClippedSamples > 0, $"Clipped samples {run.ClippedSamples}")
        Else
            Assert.AreEqual(0L, run.ClippedSamples)
        End If
    End Sub

#End Region

End Class
