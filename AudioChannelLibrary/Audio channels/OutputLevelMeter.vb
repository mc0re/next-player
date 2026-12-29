Imports System.Threading


''' <summary>
''' The level of the samples played on one physical channel since the last read: the peak and the mean square.
''' </summary>
''' <remarks>
''' The sample providers of everything that plays on the channel (files, the test tone, the voice feedback) add to it
''' on their playback threads, several at once, without locks and without allocation. With several sources at once
''' the peak is the largest of their samples and the RMS that of all their samples together, not of the mix the
''' device makes; with one source both are exact. An output on a device mixer (<see cref="DeviceMixer"/>) gets the
''' level of the mix of its device channel instead, after the clamp, and the count of the clamped samples.
''' </remarks>
<Serializable>
<CLSCompliant(True)>
Public Class OutputLevelMeter

#Region " Fields "

    ''' <summary>
    ''' The largest magnitude of a sample since the last read.
    ''' </summary>
    Private mPeak As Double


    ''' <summary>
    ''' The sum of the squares of the samples since the last read.
    ''' </summary>
    Private mSumOfSquares As Double


    ''' <summary>
    ''' The number of samples since the last read.
    ''' </summary>
    Private mSampleCount As Long


    ''' <summary>
    ''' The largest magnitude of a sample since the last read of the display peak.
    ''' </summary>
    Private mDisplayPeak As Double


    ''' <summary>
    ''' The number of samples above full scale since the last <see cref="ResetClipping"/>.
    ''' </summary>
    Private mClippedSamples As Long

#End Region


#Region " Properties "

    ''' <summary>
    ''' The number of samples the device mixer had to clamp to full scale since the last <see cref="ResetClipping"/>.
    ''' </summary>
    ''' <remarks>
    ''' Any thread. Counted only for outputs that play through a device mixer (<see cref="DeviceMixer"/>); an output
    ''' on a stream of its own clamps without counting.
    ''' </remarks>
    Public ReadOnly Property ClippedSamples As Long
        Get
            Return Interlocked.Read(mClippedSamples)
        End Get
    End Property


    ''' <summary>
    ''' Whether anything was clipped since the last <see cref="ResetClipping"/>.
    ''' </summary>
    Public ReadOnly Property IsClipped As Boolean
        Get
            Return ClippedSamples > 0
        End Get
    End Property

#End Region


#Region " API "

    ''' <summary>
    ''' Add what one read of a sample provider has written for the channel.
    ''' </summary>
    ''' <param name="peak">The largest magnitude of its samples</param>
    ''' <param name="sumOfSquares">The sum of the squares of its samples</param>
    ''' <param name="sampleCount">The number of its samples; nothing is added for none</param>
    ''' <remarks>
    ''' Any thread, usually a playback thread; several threads at once. Allocates nothing. A value that is not a
    ''' number is left out.
    ''' </remarks>
    Public Sub Add(peak As Single, sumOfSquares As Double, sampleCount As Integer)
        If sampleCount <= 0 OrElse Single.IsNaN(peak) OrElse Double.IsNaN(sumOfSquares) Then Return

        RaiseTo(mPeak, peak)
        RaiseTo(mDisplayPeak, peak)

        Dim seenSum = Volatile.Read(mSumOfSquares)

        Do
            Dim found = Interlocked.CompareExchange(mSumOfSquares, seenSum + sumOfSquares, seenSum)
            If found = seenSum Then Exit Do

            seenSum = found
        Loop

        Interlocked.Add(mSampleCount, sampleCount)
    End Sub


    ''' <summary>
    ''' The level since the last read; the meter starts again from silence.
    ''' </summary>
    ''' <returns>Zero for both when nothing was played meanwhile</returns>
    ''' <remarks>
    ''' Any thread. Meant for one reader at a time: a second reader takes away what the first one would have seen.
    ''' </remarks>
    Public Function ReadAndReset() As OutputLevel
        Dim count = Interlocked.Exchange(mSampleCount, 0)
        Dim sum = Interlocked.Exchange(mSumOfSquares, 0)
        Dim peak = Interlocked.Exchange(mPeak, 0)
        Dim rms = If(count > 0, Math.Sqrt(Math.Max(0, sum) / count), 0)

        Return New OutputLevel(CSng(peak), CSng(rms))
    End Function


    ''' <summary>
    ''' The peak since the last read of this value, for a level shown on screen; it starts again from silence.
    ''' </summary>
    ''' <returns>Zero when nothing was played meanwhile</returns>
    ''' <remarks>
    ''' Any thread. Independent of <see cref="ReadAndReset"/>: the two readers do not take from each other. Meant for
    ''' one display at a time.
    ''' </remarks>
    Public Function ReadDisplayPeak() As Single
        Return CSng(Interlocked.Exchange(mDisplayPeak, 0))
    End Function


    ''' <summary>
    ''' Count samples that were above full scale before the clamp.
    ''' </summary>
    ''' <remarks>Any thread, usually the audio thread of a device mixer. Allocates nothing.</remarks>
    Public Sub AddClipped(count As Integer)
        If count <= 0 Then Return

        Interlocked.Add(mClippedSamples, count)
    End Sub


    ''' <summary>
    ''' Forget the clipped samples counted so far.
    ''' </summary>
    ''' <remarks>Any thread; called when a show starts or ends.</remarks>
    Public Sub ResetClipping()
        Interlocked.Exchange(mClippedSamples, 0)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Raise the field to the value when the value is larger.
    ''' </summary>
    ''' <remarks>Any thread, several at once.</remarks>
    Private Shared Sub RaiseTo(ByRef field As Double, value As Single)
        Dim seen = Volatile.Read(field)

        While value > seen
            Dim found = Interlocked.CompareExchange(field, value, seen)
            If found = seen Then Exit While

            seen = found
        End While
    End Sub

#End Region

End Class
