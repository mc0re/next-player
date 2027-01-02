Imports System.Windows
Imports NextPlayer


<TestClass>
<TestCategory("Waveform")>
Public Class WaveformSummaryTest

#Region " Tests "

    <TestMethod>
    Public Sub WaveformSummary_FewSamples_SameAsEverySample()
        Dim samples = MakeSignal(20000)
        Dim sut = CreateSummary(samples, samples.Length)

        Assert.AreEqual(1, sut.BlockSize)
        CollectionAssert.AreEqual(GetReferencePoints(samples, 600), sut.GetPoints(600))
    End Sub


    <TestMethod>
    Public Sub WaveformSummary_FewerSamplesThanHalfWidth_LineAsEverySample()
        Dim samples = MakeSignal(100)
        Dim sut = CreateSummary(samples, samples.Length)

        CollectionAssert.AreEqual(GetReferencePoints(samples, 600), sut.GetPoints(600))
    End Sub


    <TestMethod>
    Public Sub WaveformSummary_ManySamples_CloseToEverySample()
        Dim samples = MakeSignal(3000000)
        Dim sut = CreateSummary(samples, 50000)

        Assert.AreEqual(64, sut.BlockSize)
        Assert.AreEqual(3000000L, sut.SampleCount)
        Assert.AreEqual(samples.Max(Function(s) Math.Abs(s)), sut.MaxSample)

        Dim expected = GetReferencePoints(samples, 600)
        Dim actual = sut.GetPoints(600)
        Assert.AreEqual(expected.Count, actual.Count)

        Dim largest = 0.0

        For i = 0 To expected.Count - 1
            Assert.AreEqual(expected(i).X, actual(i).X, $"X of point {i}")
            largest = Math.Max(largest, Math.Abs(expected(i).Y - actual(i).Y))
        Next

        Console.WriteLine($"Largest dY: {largest}")
        Assert.IsTrue(largest <= 0.01, $"Largest dY: {largest}")
    End Sub


    <TestMethod>
    Public Sub WaveformSummary_AddedInPieces_SameAsAtOnce()
        Dim samples = MakeSignal(200000)
        Dim atOnce = CreateSummary(samples, samples.Length)

        Dim inPieces As New WaveformSummary()
        Dim start = 0

        While start < samples.Length
            Dim count = Math.Min(777, samples.Length - start)
            Dim piece(count - 1) As Single
            Array.Copy(samples, start, piece, 0, count)
            inPieces.Add(piece, count)
            start += count
        End While

        inPieces.Complete()

        CollectionAssert.AreEqual(atOnce.GetPoints(600), inPieces.GetPoints(600))
    End Sub


    <TestMethod>
    Public Sub WaveformSummary_Empty_NoPoints()
        Dim sut As New WaveformSummary()
        sut.Complete()

        Assert.AreEqual(0, sut.GetPoints(600).Count)
        Assert.AreEqual(0L, sut.SampleCount)
    End Sub


    <TestMethod>
    Public Sub WaveformSummary_Completed_SizeOfBlocksUsed()
        Dim sut = CreateSummary(MakeSignal(1000), 1000)

        Assert.AreEqual(16000L, sut.Size)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' A summary of the samples added in buffers of the size given.
    ''' </summary>
    Private Shared Function CreateSummary(samples As Single(), bufferSize As Integer) As WaveformSummary
        Dim summary As New WaveformSummary()
        Dim buffer(bufferSize - 1) As Single
        Dim start = 0

        While start < samples.Length
            Dim count = Math.Min(bufferSize, samples.Length - start)
            Array.Copy(samples, start, buffer, 0, count)
            summary.Add(buffer, count)
            start += count
        End While

        summary.Complete()

        Return summary
    End Function


    ''' <summary>
    ''' The points drawn from every sample (how the waveform was drawn before the summary).
    ''' </summary>
    Private Shared Function GetReferencePoints(samples As Single(), outWidth As Integer) As List(Of Point)
        Dim inWidth = CLng(samples.Length)
        Dim pts As New List(Of Point)()

        If inWidth * 2 < outWidth Then
            ' Show as line
            Dim inX = -1L

            For Each value In samples
                inX += 1
                Dim outX = CInt(inX / inWidth * outWidth)
                pts.Add(New Point(outX, value))
            Next
        Else
            ' Show as area between positive and negative lines
            Dim posValuesSum(outWidth) As Double
            Dim posValuesCnt(outWidth) As Integer
            Dim negValuesSum(outWidth) As Double
            Dim negValuesCnt(outWidth) As Integer

            Dim inX = -1L

            For Each value In samples
                inX += 1
                Dim outX = CInt(inX / inWidth * outWidth)

                If value > 0 Then
                    posValuesSum(outX) += value
                    posValuesCnt(outX) += 1
                ElseIf value < 0 Then
                    negValuesSum(outX) += value
                    negValuesCnt(outX) += 1
                Else ' value = 0
                    posValuesCnt(outX) += 1
                    negValuesCnt(outX) += 1
                End If
            Next

            pts.Add(New Point(0, 0))

            For posX = 0 To outWidth - 1
                If posValuesCnt(posX) = 0 Then Continue For
                pts.Add(New Point(posX, posValuesSum(posX) / posValuesCnt(posX)))
            Next

            For negX = outWidth - 1 To 0 Step -1
                If negValuesCnt(negX) = 0 Then Continue For
                pts.Add(New Point(negX, negValuesSum(negX) / negValuesCnt(negX)))
            Next

            pts.Add(New Point(0, 0))
        End If

        Return pts
    End Function


    ''' <summary>
    ''' A tone with a slow swell, every 7th sample zero, and deterministic noise in every fifth 10000 samples.
    ''' </summary>
    Private Shared Function MakeSignal(count As Integer) As Single()
        Dim samples(count - 1) As Single
        Dim seed = 12345UI

        For i = 0 To count - 1
            Dim t = i / 44100.0
            Dim v = (0.15 + 0.7 * Math.Abs(Math.Sin(Math.PI * t / 9))) * Math.Sin(2 * Math.PI * 220 * t)

            If (i \ 10000) Mod 5 = 0 Then
                seed = CUInt((CULng(seed) * 1664525UL + 1013904223UL) And &HFFFFFFFFUL)
                v += (seed / 4294967296.0 - 0.5) * 0.2
            End If

            If i Mod 7 = 0 Then v = 0

            samples(i) = CSng(v)
        Next

        Return samples
    End Function

#End Region

End Class
