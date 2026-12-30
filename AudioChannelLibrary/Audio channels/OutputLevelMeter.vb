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

#Region " Constants "

    ''' <summary>
    ''' How long <see cref="IsClipped"/> stays True after the last clipped sample (ms): as long as the level bar holds its
    ''' peak mark (LevelBarBallistics.HoldSeconds), so one clipped buffer is seen.
    ''' </summary>
    Public Const ClipHoldMilliseconds As Integer = 1500

#End Region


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


    ''' <summary>
    ''' When samples above full scale were counted last (<see cref="Stopwatch.GetTimestamp"/>); 0: not since the last
    ''' <see cref="ResetClipping"/>.
    ''' </summary>
    Private mLastClipTimestamp As Long


    ''' <summary>
    ''' The inputs of the device's mix at the last read that clipped; Nothing: none since the last
    ''' <see cref="ResetClipping"/>.
    ''' </summary>
    <NonSerialized>
    Private mLastClipInputs As DeviceInput()

#End Region


#Region " Properties "

    ''' <summary>
    ''' The number of samples the device mixer had to clamp to full scale since the last <see cref="ResetClipping"/>.
    ''' </summary>
    ''' <remarks>
    ''' Any thread. Counted only for outputs that play through a device mixer (<see cref="DeviceMixer"/>); an output
    ''' on a stream of its own clamps without counting. The message list warns once per output and show from it.
    ''' </remarks>
    Public ReadOnly Property ClippedSamples As Long
        Get
            Return Interlocked.Read(mClippedSamples)
        End Get
    End Property


    ''' <summary>
    ''' Whether samples above full scale were counted within the last <see cref="ClipHoldMilliseconds"/>: True while the
    ''' output clips, False again by itself.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Public ReadOnly Property IsClipped As Boolean
        Get
            Return IsClippedAt(Stopwatch.GetTimestamp())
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


#Disable Warning BC40028 ' Parameter type is not CLS-compliant
    ''' <summary>
    ''' Count samples that were above full scale before the clamp.
    ''' </summary>
    ''' <param name="inputs">
    ''' The inputs of the mix of the read that clipped, for the names of what was playing; Nothing: not known
    ''' </param>
    ''' <remarks>Any thread, usually the audio thread of a device mixer. Allocates nothing.</remarks>
    Public Sub AddClipped(count As Integer, Optional inputs As DeviceInput() = Nothing)
        If count <= 0 Then Return

        Interlocked.Add(mClippedSamples, count)
        Interlocked.Exchange(mLastClipTimestamp, Stopwatch.GetTimestamp())

        If inputs IsNot Nothing Then
            Volatile.Write(mLastClipInputs, inputs)
        End If
    End Sub
#Enable Warning BC40028 ' Parameter type is not CLS-compliant


    ''' <summary>
    ''' Forget the clipped samples counted so far.
    ''' </summary>
    ''' <remarks>Any thread; called when a show starts or ends.</remarks>
    Public Sub ResetClipping()
        Interlocked.Exchange(mClippedSamples, 0)
        Interlocked.Exchange(mLastClipTimestamp, 0)
        Volatile.Write(mLastClipInputs, Nothing)
    End Sub


    ''' <summary>
    ''' The names of what played on this output in the last read that clipped, in the order they joined the mix.
    ''' </summary>
    ''' <remarks>Any thread but the audio thread; allocates.</remarks>
    Friend Function GetClipSourceNames() As List(Of String)
        Dim inputs = Volatile.Read(mLastClipInputs)
        If inputs Is Nothing Then Return New List(Of String)()

        Return inputs.Where(Function(i) i.IsStarted AndAlso i.GetMeters().Any(Function(m) m.Meter Is Me)).
                      Select(Function(i) i.Name).
                      Distinct().
                      ToList()
    End Function


    ''' <summary>
    ''' Whether samples above full scale were counted within <see cref="ClipHoldMilliseconds"/> before the time.
    ''' </summary>
    ''' <param name="timestamp">A time of <see cref="Stopwatch.GetTimestamp"/></param>
    Friend Function IsClippedAt(timestamp As Long) As Boolean
        Dim last = Interlocked.Read(mLastClipTimestamp)
        If last = 0 Then Return False

        Return timestamp - last < Stopwatch.Frequency * ClipHoldMilliseconds \ 1000
    End Function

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
