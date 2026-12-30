Imports System.IO
Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave


<TestClass>
<TestCategory("Output mixer")>
Public Class InputSourceTest

#Region " Constants "

    ''' <summary>
    ''' The rate of the test sources: a delay of 1000 ms is 1000 frames.
    ''' </summary>
    Private Const Rate As Integer = 1000

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub InitTest()
        SetupTestIo()
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestMonoOutputInterface)()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())
    End Sub

#End Region


#Region " Test utility "

    ''' <summary>
    ''' A mono source at <see cref="Rate"/> whose frame n has the value n + 1.
    ''' </summary>
    Private Shared Function CreateRamp(frames As Integer) As InputSource
        Dim samples = Enumerable.Range(1, frames).Select(Function(v) CSng(v)).ToArray()
        Dim bytes = New Byte(samples.Length * 4 - 1) {}
        Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length)
        Dim reader As New RawSourceWaveStream(New MemoryStream(bytes), WaveFormat.CreateIeeeFloatWaveFormat(Rate, 1))

        Return New InputSource(reader, reader.ToSampleProvider(), Rate, "Ramp", True)
    End Function


    ''' <summary>
    ''' The value of the history <paramref name="delay"/> frames before frame <paramref name="frameIdx"/> of the current
    ''' read.
    ''' </summary>
    Private Shared Function ReadDelayed(source As InputSource, frameIdx As Integer, delay As Integer) As Single
        Return source.History(source.ReadFrame + frameIdx - delay)
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub InputSource_NotRead_HistoryZeros()
        Dim source = CreateRamp(100)
        source.Prepare(10)

        For delay = 1 To source.MaxDelayFrames
            Assert.AreEqual(0F, ReadDelayed(source, 0, delay), $"Delay {delay}")
        Next
    End Sub


    <TestMethod>
    Public Sub InputSource_Read_FramesFromReadFrame()
        Dim source = CreateRamp(100)
        source.Prepare(10)

        Assert.AreEqual(10, source.Read(10, False, {}))

        For frameIdx = 0 To 9
            Assert.AreEqual(CSng(frameIdx + 1), ReadDelayed(source, frameIdx, 0))
        Next
    End Sub


    <TestMethod>
    Public Sub InputSource_SecondRead_FollowsFirst()
        Dim source = CreateRamp(100)
        source.Prepare(10)
        source.Read(10, False, {})

        source.Read(10, False, {})

        For frameIdx = 0 To 9
            Assert.AreEqual(CSng(frameIdx + 11), ReadDelayed(source, frameIdx, 0))
            Assert.AreEqual(CSng(frameIdx + 1), ReadDelayed(source, frameIdx, 10))
        Next
    End Sub


    <TestMethod>
    Public Sub InputSource_DelayBeforeStart_Zero()
        Dim source = CreateRamp(100)
        source.Prepare(10)
        source.Read(10, False, {})

        For frameIdx = 0 To 9
            Dim expected = If(frameIdx < 4, 0F, CSng(frameIdx - 3))
            Assert.AreEqual(expected, ReadDelayed(source, frameIdx, 4), $"Frame {frameIdx}")
        Next
    End Sub


    <TestMethod>
    Public Sub InputSource_ManyReads_MaxDelayKept()
        Dim source = CreateRamp(5000)
        source.Prepare(12)

        For readIdx = 0 To 99
            source.Read(10, False, {})
        Next

        source.Read(10, False, {})

        ' Frame 1000 of the source is read now: the whole delay is held
        For delay = 0 To source.MaxDelayFrames
            Assert.AreEqual(CSng(1001 - delay), ReadDelayed(source, 0, delay), $"Delay {delay}")
        Next
    End Sub


    <TestMethod>
    Public Sub InputSource_DelayedPlayback_EveryFrameOnce()
        Const Delay = 882
        Dim source = CreateRamp(4000)
        source.Prepare(10)
        Dim expected = 1 - Delay

        ' Several slides of the history to the front of its buffer
        For readIdx = 0 To 299
            Dim frames = source.Read(10, False, {})

            For frameIdx = 0 To frames - 1
                Assert.AreEqual(CSng(Math.Max(0, expected)), ReadDelayed(source, frameIdx, Delay), $"Read {readIdx}")
                expected += 1
            Next
        Next

        Assert.AreEqual(3001 - Delay, expected)
    End Sub


    <TestMethod>
    Public Sub InputSource_SteadyReads_SameBuffer()
        Dim source = CreateRamp(100000)
        source.Prepare(10)
        Dim history = source.History

        For readIdx = 0 To 999
            source.Read(10, False, {})
        Next

        Assert.AreSame(history, source.History)
    End Sub


    <TestMethod>
    Public Sub InputSource_ReadLargerThanBuffer_HistoryMoved()
        Dim source = CreateRamp(20000)
        source.Prepare(10)
        source.Read(1500, False, {})
        Dim history = source.History

        source.Read(7000, False, {})

        Assert.AreNotSame(history, source.History)

        For delay = 0 To source.MaxDelayFrames
            Assert.AreEqual(CSng(1501 - delay), ReadDelayed(source, 0, delay), $"Delay {delay}")
        Next
    End Sub


    <TestMethod>
    Public Sub InputSource_SourceEnds_LongestDelayPlayedOut()
        Dim source = CreateRamp(15)
        source.Prepare(10)
        Dim info As New AudioPlaybackInfo With {.Volume = 1, .PanningModel = PanningModels.Fixed}
        info.CoefficientGenerator = New TestCoefficientGenerator(New ChannelModifier(12, {1.0F}))
        Dim storage As New TestAudioEnvironmentStorage("1")
        Dim writer As New LinkWriter(info, storage.Physical(0), storage.Links(0), Rate, 1, True)

        Assert.AreEqual(10, source.Read(10, False, {writer}))
        Assert.AreEqual(10, source.Read(10, False, {writer}))
        Assert.AreEqual(7, source.Read(10, False, {writer}))
        Assert.AreEqual(0, source.Read(10, False, {writer}))
    End Sub

#End Region

End Class
