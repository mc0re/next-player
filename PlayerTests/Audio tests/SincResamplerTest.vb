Imports AudioChannelLibrary
Imports NAudio.Wave
Imports NAudio.Wave.SampleProviders


<TestClass>
<TestCategory("Output mixer")>
Public Class SincResamplerTest

#Region " Test utility "

    Private Shared Function ReadAll(provider As ISampleProvider, blockFrames As Integer) As List(Of Single)
        Dim result As New List(Of Single)()
        Dim buffer = New Single(blockFrames * provider.WaveFormat.Channels - 1) {}
        Dim count = provider.Read(buffer, 0, buffer.Length)

        Do While count > 0
            For idx = 0 To count - 1
                result.Add(buffer(idx))
            Next

            count = provider.Read(buffer, 0, buffer.Length)
        Loop

        Return result
    End Function


    ''' <summary>
    ''' The gain in dB of the sine of the given frequency in channel 0, against an amplitude of 0.5.
    ''' </summary>
    Private Shared Function FitGainDb(samples As List(Of Single), channels As Integer, rate As Integer, frequency As Double) As Double
        Dim frameCount = samples.Count \ channels
        Dim omega = 2 * Math.PI * frequency / rate
        Dim ss = 0.0
        Dim cc = 0.0
        Dim sc = 0.0
        Dim ys = 0.0
        Dim yc = 0.0

        For frameIdx = rate \ 5 To frameCount - rate \ 5
            Dim sinValue = Math.Sin(omega * frameIdx)
            Dim cosValue = Math.Cos(omega * frameIdx)
            Dim y = CDbl(samples(frameIdx * channels))

            ss += sinValue * sinValue
            cc += cosValue * cosValue
            sc += sinValue * cosValue
            ys += y * sinValue
            yc += y * cosValue
        Next

        Dim det = ss * cc - sc * sc
        Dim a = (ys * cc - yc * sc) / det
        Dim b = (yc * ss - ys * sc) / det

        Return 20 * Math.Log10(Math.Sqrt(a * a + b * b) / 0.5)
    End Function

#End Region


    <TestMethod>
    <DataRow(44100, 48000, 1000.0)>
    <DataRow(44100, 48000, 10000.0)>
    <DataRow(44100, 48000, 18000.0)>
    <DataRow(48000, 44100, 1000.0)>
    <DataRow(48000, 44100, 10000.0)>
    <DataRow(48000, 44100, 18000.0)>
    Public Sub SincResampler_Sine_GainWithinTenthDb(inRate As Integer, outRate As Integer, frequency As Double)
        Dim source = New SignalGenerator(inRate, 2) With {
            .Frequency = frequency, .Gain = 0.5, .Type = SignalGeneratorType.Sin
        }.Take(TimeSpan.FromSeconds(2))
        Dim resampler As New SincResampler(source, outRate)

        Dim samples = ReadAll(resampler, 512)
        Dim gain = FitGainDb(samples, 2, outRate, frequency)

        Assert.IsTrue(Math.Abs(gain) < 0.1, $"Gain {gain} dB")
    End Sub


    <TestMethod>
    Public Sub SincResampler_TenSeconds_NoDrift()
        Dim source = New SignalGenerator(44100, 1) With {
            .Frequency = 1000, .Gain = 0.5, .Type = SignalGeneratorType.Sin
        }.Take(TimeSpan.FromSeconds(10))
        Dim resampler As New SincResampler(source, 48000)
        Dim buffer = New Single(511) {}
        Dim counts As New List(Of Integer)()
        Dim count = resampler.Read(buffer, 0, buffer.Length)

        Do While count > 0
            counts.Add(count)
            count = resampler.Read(buffer, 0, buffer.Length)
        Loop

        For idx = 0 To counts.Count - 3
            Assert.AreEqual(512, counts(idx), $"Read {idx}")
        Next

        Dim total = counts.Sum()

        Assert.IsTrue(total <= 480000 AndAlso total >= 480000 - SincResampler.HighQualityTaps, $"Total {total}")
    End Sub


    <TestMethod>
    Public Sub SincResampler_Quality_FilterLength()
        Dim source = New SignalGenerator(44100, 1).Take(TimeSpan.FromSeconds(1))

        Dim fast As New SincResampler(source, 48000, ResamplingQualities.Fast)
        Dim standard As New SincResampler(source, 48000)

        Assert.AreEqual(SincResampler.FastTaps, fast.Taps)
        Assert.AreEqual(16, fast.Taps)
        Assert.AreEqual(SincResampler.HighQualityTaps, standard.Taps)
        Assert.AreEqual(64, standard.Taps)
    End Sub


    <TestMethod>
    <DataRow(44100, 48000, 1000.0, -0.1, 0.1)>
    <DataRow(44100, 48000, 10000.0, -0.5, 0.5)>
    <DataRow(44100, 48000, 20000.0, -4.0, -1.0)>
    <DataRow(48000, 44100, 1000.0, -0.1, 0.1)>
    <DataRow(48000, 44100, 10000.0, -0.5, 0.5)>
    Public Sub SincResampler_FastSine_GainInBounds(
        inRate As Integer, outRate As Integer, frequency As Double, minDb As Double, maxDb As Double)

        Dim source = New SignalGenerator(inRate, 2) With {
            .Frequency = frequency, .Gain = 0.5, .Type = SignalGeneratorType.Sin
        }.Take(TimeSpan.FromSeconds(2))
        Dim resampler As New SincResampler(source, outRate, ResamplingQualities.Fast)

        Dim samples = ReadAll(resampler, 512)
        Dim gain = FitGainDb(samples, 2, outRate, frequency)

        Assert.IsTrue(gain >= minDb AndAlso gain <= maxDb, $"Gain {gain} dB")
    End Sub


    <TestMethod>
    Public Sub SincResampler_FastTenSeconds_NoDrift()
        Dim source = New SignalGenerator(44100, 1) With {
            .Frequency = 1000, .Gain = 0.5, .Type = SignalGeneratorType.Sin
        }.Take(TimeSpan.FromSeconds(10))
        Dim resampler As New SincResampler(source, 48000, ResamplingQualities.Fast)
        Dim buffer = New Single(511) {}
        Dim counts As New List(Of Integer)()
        Dim count = resampler.Read(buffer, 0, buffer.Length)

        Do While count > 0
            counts.Add(count)
            count = resampler.Read(buffer, 0, buffer.Length)
        Loop

        For idx = 0 To counts.Count - 3
            Assert.AreEqual(512, counts(idx), $"Read {idx}")
        Next

        Dim total = counts.Sum()

        Assert.IsTrue(total <= 480000 AndAlso total >= 480000 - SincResampler.FastTaps, $"Total {total}")
    End Sub

End Class
