Imports System.IO
Imports System.Threading
Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave
Imports NextPlayer


<TestClass>
<TestCategory("Output mixer")>
Public Class TruePeakTest

#Region " Init and clean-up "

    <TestInitialize>
    Public Sub InitTest()
        SetupTestIo()
    End Sub


    <TestCleanup>
    Public Sub CleanupTest()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)
    End Sub

#End Region


#Region " Test utility "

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


    Private Shared Function CreateSource(samples As Single(), channels As Integer, Optional rate As Integer = 44100) As ISampleProvider
        Return New WaveFileReader(New MemoryStream(CreateWave(samples, channels, rate))).ToSampleProvider()
    End Function


    ''' <summary>
    ''' The quarter-rate sine: the samples are +-1, the curve between them peaks at sqrt(2).
    ''' </summary>
    Private Shared Function CreateQuarterRateSine() As Single()
        Return Enumerable.Range(0, 44100).Select(
            Function(n) CSng(Math.Sqrt(2) * Math.Sin(Math.PI / 2 * n + Math.PI / 4))).ToArray()
    End Function


    ''' <summary>
    ''' The samples with a raised-cosine fade of the given length at the start and at the end.
    ''' </summary>
    Private Shared Function FadeEdges(samples As Single(), frames As Integer) As Single()
        Dim result = CType(samples.Clone(), Single())

        For k = 0 To frames - 1
            Dim gain = CSng(0.5 - 0.5 * Math.Cos(Math.PI * k / frames))
            result(k) *= gain
            result(result.Length - 1 - k) *= gain
        Next

        Return result
    End Function


    Private Shared Function CreateSine(amplitude As Double, frames As Integer) As Single()
        Return Enumerable.Range(0, frames).Select(
            Function(n) CSng(amplitude * Math.Sin(2 * Math.PI * 100 * n / 44100))).ToArray()
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub TruePeakMeter_QuarterRateSine_PeakBetweenSamples()
        Dim result = TruePeakMeter.Measure(CreateSource(FadeEdges(CreateQuarterRateSine(), 441), 1))

        Assert.AreEqual(Math.Sqrt(2), result, Math.Sqrt(2) * 0.005)
        Assert.IsTrue(result > 1.3F)
    End Sub


    <TestMethod>
    Public Sub TruePeakMeter_LowSine_SamplePeak()
        Dim result = TruePeakMeter.Measure(CreateSource(CreateSine(0.5, 44100), 1))

        Assert.AreEqual(0.5, result, 0.5 * 0.001)
    End Sub


    <TestMethod>
    Public Sub TruePeakMeter_Silence_Zero()
        Dim result = TruePeakMeter.Measure(CreateSource(New Single(4409) {}, 1))

        Assert.AreEqual(0F, result)
    End Sub


    <TestMethod>
    Public Sub TruePeakMeter_Stereo_LouderChannel()
        Dim quiet = CreateSine(0.3, 44100)
        Dim loud = CreateSine(0.6, 44100)
        Dim samples = New Single(44100 * 2 - 1) {}

        For idx = 0 To 44099
            samples(idx * 2) = quiet(idx)
            samples(idx * 2 + 1) = loud(idx)
        Next

        Dim result = TruePeakMeter.Measure(CreateSource(samples, 2))

        Assert.AreEqual(0.6, result, 0.6 * 0.001)
    End Sub


    <TestMethod>
    Public Sub TruePeakMeter_ThreeFrames_Ok()
        Dim result = TruePeakMeter.Measure(CreateSource({0.5F, 0.5F, 0.5F}, 1))

        Assert.IsTrue(result >= 0.5F, $"Result {result}")
        Assert.IsTrue(result < 1F, $"Result {result}")
    End Sub


    <TestMethod>
    Public Sub TruePeakMeter_Cancelled_Throws()
        Dim source As New CancellationTokenSource()
        source.Cancel()
        Dim samples = CreateSource(CreateQuarterRateSine(), 1)

        Assert.ThrowsExactly(Of OperationCanceledException)(Sub() TruePeakMeter.Measure(samples, source.Token))
    End Sub


    <TestMethod>
    Public Sub TruePeakCache_Measure_PeakKept()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "0.5 x 44100"))
        Dim cache As New TruePeakCache()
        Dim peak As Single

        Assert.IsFalse(cache.TryGetPeak("a.wav", peak))
        Assert.IsTrue(cache.Measure("a.wav", New Date(2020, 1, 1)))
        Assert.IsTrue(cache.TryGetPeak("a.wav", peak))
        Assert.IsTrue(peak >= 0.5F, $"Peak {peak}")
        Assert.IsTrue(peak < 0.6F, $"Peak {peak}")
        Assert.IsTrue(cache.TryGetPeak("A.WAV", peak))
    End Sub


    <TestMethod>
    Public Sub TruePeakCache_Request_MeasuredInBackground()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "0.5 x 44100"))
        Dim cache As New TruePeakCache()
        Dim peak As Single

        cache.Request("a.wav", New Date(2020, 1, 1))

        Assert.IsTrue(SpinWait.SpinUntil(Function() cache.TryGetPeak("a.wav", peak), 5000))
        Assert.IsTrue(peak >= 0.5F, $"Peak {peak}")
    End Sub


    <TestMethod>
    Public Sub TruePeakCache_RequestOtherTimestamp_PeakForgotten()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "0.5 x 44100"))
        Dim cache As New TruePeakCache()
        Dim peak As Single
        Assert.IsTrue(cache.Measure("a.wav", New Date(2020, 1, 1)))
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider())

        cache.Request("a.wav", New Date(2020, 1, 2))

        Assert.IsFalse(cache.TryGetPeak("a.wav", peak))
        Thread.Sleep(200)
        Assert.IsFalse(cache.TryGetPeak("a.wav", peak))
    End Sub


    <TestMethod>
    Public Sub TruePeakCache_RequestSameTimestamp_Kept()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "0.5 x 44100"))
        Dim cache As New TruePeakCache()
        Dim peak As Single
        Assert.IsTrue(cache.Measure("a.wav", New Date(2020, 1, 1)))
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider())

        cache.Request("a.wav", New Date(2020, 1, 1))

        Assert.IsTrue(cache.TryGetPeak("a.wav", peak))
    End Sub


    <TestMethod>
    Public Sub TruePeakCache_UnreadableFile_NoPeak()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider())
        Dim cache As New TruePeakCache()
        Dim peak As Single

        Assert.IsFalse(cache.Measure("a.wav", New Date(2020, 1, 1)))
        Assert.IsFalse(cache.TryGetPeak("a.wav", peak))
    End Sub


    <TestMethod>
    Public Sub TruePeakCache_RequestMeasured_EndedCalled()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "0.5 x 44100"))
        Dim cache As New TruePeakCache()
        Dim peak As Single

        Using ended As New ManualResetEventSlim(False)
            cache.Request("a.wav", New Date(2020, 1, 1), Sub() ended.Set())

            Assert.IsTrue(ended.Wait(5000))
        End Using

        Assert.IsTrue(cache.TryGetPeak("a.wav", peak))
    End Sub


    <TestMethod>
    Public Sub TruePeakCache_RequestUnreadable_EndedCalled()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider())
        Dim cache As New TruePeakCache()
        Dim peak As Single

        Using ended As New ManualResetEventSlim(False)
            cache.Request("a.wav", New Date(2020, 1, 1), Sub() ended.Set())

            Assert.IsTrue(ended.Wait(5000))
        End Using

        Assert.IsFalse(cache.TryGetPeak("a.wav", peak))
    End Sub


    <TestMethod>
    Public Sub TruePeakCache_RequestKnown_EndedNotCalled()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "0.5 x 44100"))
        Dim cache As New TruePeakCache()
        Dim calls = 0

        Assert.IsTrue(cache.Measure("a.wav", New Date(2020, 1, 1)))

        cache.Request("a.wav", New Date(2020, 1, 1), Sub() Interlocked.Increment(calls))
        Thread.Sleep(200)

        Assert.AreEqual(0, Volatile.Read(calls))
    End Sub


    <TestMethod>
    Public Sub TruePeakCache_TwoRequestsSameFile_BothCalled()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "0.5 x 44100"))
        Dim cache As New TruePeakCache()
        Dim calls = 0

        cache.Request("a.wav", New Date(2020, 1, 1), Sub() Interlocked.Increment(calls))
        cache.Request("a.wav", New Date(2020, 1, 1), Sub() Interlocked.Increment(calls))

        Assert.IsTrue(SpinWait.SpinUntil(Function() Volatile.Read(calls) = 2, 5000))
    End Sub


    <TestMethod>
    <DataRow(1, 2)>
    <DataRow(4, 2)>
    <DataRow(11, 2)>
    <DataRow(12, 3)>
    <DataRow(32, 3)>
    Public Sub TruePeakCache_WorkerCount_TwoToThree(processors As Integer, expected As Integer)
        Assert.AreEqual(expected, TruePeakCache.GetWorkerCount(processors))
    End Sub


    <TestMethod>
    Public Sub TruePeakCache_TwoFilesRequested_MeasuredAtOnce()
        Dim inside = 0

        Using gate As New ManualResetEventSlim(False)
            Dim provider = New TestInputStreamProvider(1, "0.5 x 44100") With {
                .FileStreamHook =
                    Sub()
                        Interlocked.Increment(inside)
                        gate.Wait(5000)
                    End Sub}
            InterfaceMapper.SetInstance(Of IInputStreamProvider)(provider)
            Dim cache As New TruePeakCache(2)

            cache.Request("a.wav", New Date(2020, 1, 1))
            cache.Request("b.wav", New Date(2020, 1, 1))
            Dim isBothInside = SpinWait.SpinUntil(Function() Volatile.Read(inside) = 2, 5000)
            gate.Set()

            Assert.IsTrue(isBothInside)
            Assert.IsTrue(SpinWait.SpinUntil(Function() Not cache.IsMeasuring, 5000))
        End Using
    End Sub


    <TestMethod>
    Public Sub TruePeakCache_Request_MeasuringUntilEnded()
        Using gate As New ManualResetEventSlim(False)
            Dim provider = New TestInputStreamProvider(1, "0.5 x 44100") With {
                .FileStreamHook = Sub() gate.Wait(5000)}
            InterfaceMapper.SetInstance(Of IInputStreamProvider)(provider)
            Dim cache As New TruePeakCache(2)

            cache.Request("a.wav", New Date(2020, 1, 1))
            Dim wasMeasuring = cache.IsMeasuring
            gate.Set()

            Assert.IsTrue(wasMeasuring)
            Assert.IsTrue(SpinWait.SpinUntil(Function() Not cache.IsMeasuring, 5000))
        End Using
    End Sub


    <TestMethod>
    Public Sub TruePeakCache_ThreeFilesMeasured_EndedOnceAfterCallbacks()
        Dim calls = 0
        Dim callsAtEnd = -1
        Dim ends = 0

        Using done As New ManualResetEventSlim(False), gate As New ManualResetEventSlim(False)
            ' No measurement ends before all three are asked for
            InterfaceMapper.SetInstance(Of IInputStreamProvider)(
                New TestInputStreamProvider(1, "0.5 x 44100") With {.FileStreamHook = Sub() gate.Wait(5000)})
            Dim cache As New TruePeakCache(2)
            AddHandler cache.MeasurementsEnded,
                Sub(s, e)
                    callsAtEnd = Volatile.Read(calls)
                    Interlocked.Increment(ends)
                    done.Set()
                End Sub

            cache.Request("a.wav", New Date(2020, 1, 1), Sub() Interlocked.Increment(calls))
            cache.Request("b.wav", New Date(2020, 1, 1), Sub() Interlocked.Increment(calls))
            cache.Request("c.wav", New Date(2020, 1, 1), Sub() Interlocked.Increment(calls))
            gate.Set()

            Assert.IsTrue(done.Wait(5000))
            Thread.Sleep(200)
            Assert.AreEqual(3, callsAtEnd)
            Assert.AreEqual(1, Volatile.Read(ends))
            Assert.IsFalse(cache.IsMeasuring)
        End Using
    End Sub


    <TestMethod>
    Public Sub TruePeakCache_RequestKnown_NotMeasuring()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "0.5 x 44100"))
        Dim cache As New TruePeakCache(2)
        Assert.IsTrue(cache.Measure("a.wav", New Date(2020, 1, 1)))
        Dim ends = 0
        AddHandler cache.MeasurementsEnded, Sub(s, e) Interlocked.Increment(ends)

        cache.Request("a.wav", New Date(2020, 1, 1))

        Assert.IsFalse(cache.IsMeasuring)
        Thread.Sleep(200)
        Assert.AreEqual(0, Volatile.Read(ends))
    End Sub


    <TestMethod>
    Public Sub TruePeakCache_UnreadableRequestedAgain_EndedCalledAgain()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider())
        Dim cache As New TruePeakCache(2)

        Using first As New ManualResetEventSlim(False), second As New ManualResetEventSlim(False)
            cache.Request("a.wav", New Date(2020, 1, 1), Sub() first.Set())
            Assert.IsTrue(first.Wait(5000))

            cache.Request("a.wav", New Date(2020, 1, 1), Sub() second.Set())
            Assert.IsTrue(second.Wait(5000))
        End Using
    End Sub

#End Region

End Class
