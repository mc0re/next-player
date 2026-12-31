Imports System.Threading
Imports NAudio.Wave


''' <summary>
''' Measures the true peak of a source: the largest absolute value of the curve between its samples, over all its
''' channels, by 8x oversampling.
''' </summary>
''' <remarks>
''' Any thread; a measurement reads the whole source once. Each point between two samples is a Kaiser-windowed sinc of
''' <see cref="Taps"/> samples, every phase normalised to unit gain; the samples themselves count as they are. A group of
''' points whose samples cannot give more than the peak found so far is skipped. Silence is taken before the first and
''' after the last sample.
''' </remarks>
Public NotInheritable Class TruePeakMeter

#Region " Constants "

    ''' <summary>
    ''' The points per sample interval (the sample and seven between it and the next).
    ''' </summary>
    Public Const Oversampling As Integer = 8


    ''' <summary>
    ''' The length of the interpolation filter in source samples.
    ''' </summary>
    Public Const Taps As Integer = 16


    Private Const HalfTaps As Integer = Taps \ 2


    ''' <summary>
    ''' The shape of the Kaiser window.
    ''' </summary>
    Private Const KaiserBeta As Double = 8


    ''' <summary>
    ''' The points checked together against the bound of their samples.
    ''' </summary>
    Private Const GroupFrames As Integer = 32


    ''' <summary>
    ''' The source frames read at a time.
    ''' </summary>
    Private Const ChunkFrames As Integer = 4096

#End Region


#Region " Fields "

    ''' <summary>
    ''' The filter of each phase (index = eighths of a sample after sample n): <see cref="Taps"/> coefficients for the
    ''' samples n - (<see cref="HalfTaps"/> - 1) to n + <see cref="HalfTaps"/>.
    ''' </summary>
    Private Shared ReadOnly sPhases As Single()() = CreatePhases()


    ''' <summary>
    ''' The largest sum of absolute coefficients of a phase between the samples: no point exceeds the largest sample of
    ''' its window times this.
    ''' </summary>
    Private Shared ReadOnly sGain As Single = sPhases.Skip(1).Max(Function(p) p.Sum(Function(c) Math.Abs(c)))

#End Region


#Region " Init and clean-up "

    Private Sub New()
        ' Shared members only
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The true peak of the source, read to its end.
    ''' </summary>
    ''' <returns>The largest absolute value of a sample or a point between samples, of any channel; 0 for silence</returns>
    ''' <remarks>Throws <see cref="OperationCanceledException"/> when <paramref name="token"/> is cancelled.</remarks>
    Public Shared Function Measure(source As ISampleProvider, Optional token As CancellationToken = Nothing) As Single
        If source Is Nothing Then Throw New ArgumentNullException(NameOf(source))

        Dim channels = source.WaveFormat.Channels
        Dim readBuffer = New Single(ChunkFrames * channels - 1) {}

        ' Per channel: the frames kept for the next points, the new chunk, the silence after the end
        Dim history = New Single(channels - 1)() {}

        For chIdx = 0 To channels - 1
            history(chIdx) = New Single(Taps + ChunkFrames + HalfTaps - 1) {}
        Next

        Dim peak = 0F
        ' Silence before the start: the first sample is at HalfTaps - 1, where the first point is
        Dim filled = HalfTaps - 1
        Dim isEnded = False

        Do While Not isEnded
            token.ThrowIfCancellationRequested()

            Dim samples = source.Read(readBuffer, 0, readBuffer.Length)
            isEnded = samples <= 0
            Dim frames = If(isEnded, 0, samples \ channels)

            For chIdx = 0 To channels - 1
                Dim x = history(chIdx)

                For frameIdx = 0 To frames - 1
                    Dim value = readBuffer(frameIdx * channels + chIdx)
                    x(filled + frameIdx) = value
                    peak = Math.Max(peak, Math.Abs(value))
                Next

                If isEnded Then
                    Array.Clear(x, filled, HalfTaps)
                End If
            Next

            filled += If(isEnded, HalfTaps, frames)

            ' The points whose window lies within the filled frames; none yet after a very short read
            Dim endPoint = filled - HalfTaps
            If endPoint <= HalfTaps - 1 Then Continue Do

            For chIdx = 0 To channels - 1
                peak = MeasurePoints(history(chIdx), HalfTaps - 1, endPoint, peak)
            Next

            ' Keep the window of the next point at the front
            Dim keepFrom = endPoint - (HalfTaps - 1)
            Dim keepFrames = filled - keepFrom

            For chIdx = 0 To channels - 1
                Array.Copy(history(chIdx), keepFrom, history(chIdx), 0, keepFrames)
            Next

            filled = keepFrames
        Loop

        Return peak
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' The peak of the points between the samples <paramref name="firstPoint"/> to <paramref name="endPoint"/> - 1 of
    ''' one channel and the given peak.
    ''' </summary>
    Private Shared Function MeasurePoints(x As Single(), firstPoint As Integer, endPoint As Integer, peak As Single) As Single
        Dim groupStart = firstPoint

        Do While groupStart < endPoint
            Dim groupEnd = Math.Min(endPoint, groupStart + GroupFrames)
            Dim windowMax = 0F

            For sampleIdx = groupStart - (HalfTaps - 1) To groupEnd + HalfTaps - 1
                windowMax = Math.Max(windowMax, Math.Abs(x(sampleIdx)))
            Next

            If windowMax * sGain > peak Then
                For pointIdx = groupStart To groupEnd - 1
                    Dim start = pointIdx - (HalfTaps - 1)

                    For phaseIdx = 1 To Oversampling - 1
                        Dim filter = sPhases(phaseIdx)
                        Dim value = 0F

                        For tapIdx = 0 To Taps - 1
                            value += x(start + tapIdx) * filter(tapIdx)
                        Next

                        peak = Math.Max(peak, Math.Abs(value))
                    Next
                Next
            End If

            groupStart = groupEnd
        Loop

        Return peak
    End Function


    ''' <summary>
    ''' The interpolation filter of every phase, each normalised to unit gain.
    ''' </summary>
    Private Shared Function CreatePhases() As Single()()
        Dim res = New Single(Oversampling - 1)() {}

        For phaseIdx = 0 To Oversampling - 1
            Dim coef = New Double(Taps - 1) {}

            For tapIdx = 0 To Taps - 1
                Dim t = CDbl(phaseIdx) / Oversampling - (tapIdx - (HalfTaps - 1))
                coef(tapIdx) = Sinc(t) * Kaiser(t / HalfTaps)
            Next

            Dim sum = coef.Sum()
            res(phaseIdx) = coef.Select(Function(c) CSng(c / sum)).ToArray()
        Next

        Return res
    End Function


    Private Shared Function Sinc(t As Double) As Double
        If Math.Abs(t) < 0.000000000001 Then Return 1

        Return Math.Sin(Math.PI * t) / (Math.PI * t)
    End Function


    ''' <summary>
    ''' The Kaiser window at <paramref name="r"/> (-1 to 1 over the filter); 0 outside.
    ''' </summary>
    Private Shared Function Kaiser(r As Double) As Double
        If Math.Abs(r) >= 1 Then Return 0

        Return BesselI0(KaiserBeta * Math.Sqrt(1 - r * r)) / BesselI0(KaiserBeta)
    End Function


    ''' <summary>
    ''' The modified Bessel function of the first kind, order 0 (its series).
    ''' </summary>
    Private Shared Function BesselI0(x As Double) As Double
        Dim sum = 1.0
        Dim term = 1.0

        For k = 1 To 50
            term *= (x / 2 / k) * (x / 2 / k)
            sum += term
        Next

        Return sum
    End Function

#End Region

End Class
