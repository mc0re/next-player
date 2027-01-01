Imports System.Threading
Imports Common
Imports NAudio.Wave


''' <summary>
''' The one stream of an output device: sums every input (<see cref="DeviceInput"/>) channel by channel, measures each
''' device channel into the meters of the outputs on it, counts and clamps what is above full scale, and always fills
''' the device's buffer (silence between sounds).
''' </summary>
''' <remarks>
''' Read on the device's audio thread without a lock: inputs are added and removed on other threads by publishing new
''' immutable arrays (the inputs and the meters of their outputs, each meter once). Allocates nothing on the audio
''' thread once its buffers have the size of the device's reads, except a pool work item when an input ends.
''' </remarks>
Public NotInheritable Class DeviceMixer
    Implements ISampleProvider, IWaveProvider

#Region " InputEnded event "

    ''' <summary>
    ''' An input has ended (played out, or stopped and faded out); it is no longer read.
    ''' </summary>
    ''' <remarks>Raised on a pool thread, once per input.</remarks>
    Public Event InputEnded(sender As DeviceMixer, input As DeviceInput)

#End Region


#Region " Helper class MeterTable "

    ''' <summary>
    ''' The meters of the outputs the inputs play on, each once, with the device channel it measures.
    ''' </summary>
    ''' <remarks>Immutable: built off the audio thread, read on it.</remarks>
    Private NotInheritable Class MeterTable

        Public ReadOnly Property Meters As OutputLevelMeter()


        Public ReadOnly Property Channels As Integer()


        Public Sub New(inputs As IEnumerable(Of DeviceInput), deviceChannels As Integer)
            Dim pairs = inputs.SelectMany(Function(i) i.GetMeters()).
                               Where(Function(m) m.Channel >= 0 AndAlso m.Channel < deviceChannels).
                               Distinct().
                               ToArray()

            Meters = pairs.Select(Function(m) m.Meter).ToArray()
            Channels = pairs.Select(Function(m) m.Channel).ToArray()
        End Sub

    End Class

#End Region


#Region " Constants "

    Private Shared ReadOnly sNoInputs As DeviceInput() = {}


    ''' <summary>
    ''' The longest <see cref="Remove"/> waits for a read in progress (ms): a device that hangs in a read must not hang
    ''' the caller.
    ''' </summary>
    Private Const ReadWaitMilliseconds As Integer = 200


    ''' <summary>
    ''' How many of its reads a device holds queued unless it says otherwise: two buffers, or the two halves of one.
    ''' </summary>
    Public Const DefaultHeldReads As Integer = 2

#End Region


#Region " Fields "

    Private ReadOnly mChannels As Integer


    ''' <summary>
    ''' The inputs; replaced as a whole, never changed in place.
    ''' </summary>
    Private mInputs As DeviceInput() = sNoInputs


    ''' <summary>
    ''' The meters of the outputs the inputs play on, each once, with its device channel; replaced with
    ''' <see cref="mInputs"/>.
    ''' </summary>
    Private mMeters As New MeterTable(sNoInputs, 0)


    ''' <summary>
    ''' One change of the inputs at a time; the audio thread reads without it.
    ''' </summary>
    Private ReadOnly mChangeLock As New Object()


    ''' <summary>
    ''' The sum of the inputs before the clamp; grows only.
    ''' </summary>
    Private mMix As Single() = {}


    ''' <summary>
    ''' Per device channel: the peak, the sum of squares and the number of clamped samples of the current read.
    ''' </summary>
    Private ReadOnly mPeaks As Single()


    Private ReadOnly mSumsOfSquares As Double()


    Private ReadOnly mClipped As Integer()


    ''' <summary>
    ''' Odd while a read runs; counts up with every start and end of a read.
    ''' </summary>
    Private mReadSequence As Integer


    ''' <summary>
    ''' The device buffer last seen as bytes, and the float view of it.
    ''' </summary>
    Private mByteBuffer As Byte()


    Private mFloatView As WaveBuffer


    Private ReadOnly mEndCallback As WaitCallback = AddressOf RaiseInputEnded


    Private ReadOnly mTestWriter As ITestDataWriter


    ''' <summary>
    ''' The output under which <see cref="mTestWriter"/> records the device's stream while a sound plays (the frames the
    ''' sounds wrote; the silence between sounds is left out).
    ''' </summary>
    Private ReadOnly mRecordChannel As IChannel

#End Region


#Region " MaxReadFrames read-only property "

    Private mMaxReadFrames As Integer


    ''' <summary>
    ''' The largest read of the device so far, in frames.
    ''' </summary>
    Public ReadOnly Property MaxReadFrames As Integer
        Get
            Return Volatile.Read(mMaxReadFrames)
        End Get
    End Property

#End Region


#Region " HeldReads property "

    Private mHeldReads As Integer = DefaultHeldReads


    ''' <summary>
    ''' How many of its largest reads the device may hold queued and read back to back; at least <see cref="DefaultHeldReads"/>.
    ''' </summary>
    ''' <remarks>Set by the host when it opens the device, before inputs are attached; read on any thread.</remarks>
    Public Property HeldReads As Integer
        Get
            Return Volatile.Read(mHeldReads)
        End Get
        Set(value As Integer)
            Volatile.Write(mHeldReads, Math.Max(DefaultHeldReads, value))
        End Set
    End Property

#End Region


#Region " IsMeasured property "

    Private mIsMeasured As Boolean = True


    ''' <summary>
    ''' Whether the mix is measured into the meters of its outputs; False for a missing device (nothing is heard, so no
    ''' level is shown and no clipping reported).
    ''' </summary>
    ''' <remarks>Set by the host when it opens the device, before inputs are attached; read on the audio thread.</remarks>
    Public Property IsMeasured As Boolean
        Get
            Return Volatile.Read(mIsMeasured)
        End Get
        Set(value As Boolean)
            Volatile.Write(mIsMeasured, value)
        End Set
    End Property

#End Region


#Region " Properties "

    ''' <summary>
    ''' The device's format: IEEE float, its rate and all its channels.
    ''' </summary>
    Public ReadOnly Property WaveFormat As WaveFormat Implements ISampleProvider.WaveFormat, IWaveProvider.WaveFormat


    ''' <summary>
    ''' The inputs now in the mix, ended ones not yet removed included.
    ''' </summary>
    Public ReadOnly Property Inputs As IReadOnlyList(Of DeviceInput)
        Get
            Return Volatile.Read(mInputs)
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' A mixer for a device of the given format.
    ''' </summary>
    ''' <param name="recordChannel">
    ''' The output under which a registered <see cref="ITestDataWriter"/> records the device's stream; Nothing: none
    ''' </param>
    Public Sub New(format As WaveFormat, Optional recordChannel As IChannel = Nothing)
        If format Is Nothing Then Throw New ArgumentNullException(NameOf(format))
        If Not IsFloatFormat(format) Then Throw New ArgumentException("Not 32-bit IEEE float.", NameOf(format))

        WaveFormat = format
        mChannels = format.Channels
        mPeaks = New Single(mChannels - 1) {}
        mSumsOfSquares = New Double(mChannels - 1) {}
        mClipped = New Integer(mChannels - 1) {}
        mRecordChannel = recordChannel
        mTestWriter = If(recordChannel Is Nothing, Nothing, InterfaceMapper.GetImplementation(Of ITestDataWriter)(True))
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Add an input; it is read from the next read on, once it is started.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Public Sub Add(input As DeviceInput)
        If input Is Nothing Then Throw New ArgumentNullException(NameOf(input))

        SyncLock mChangeLock
            Dim seen = mInputs
            If Array.IndexOf(seen, input) >= 0 Then Return

            Dim changed = New DeviceInput(seen.Length) {}
            Array.Copy(seen, changed, seen.Length)
            changed(seen.Length) = input
            SetInputs(changed)
        End SyncLock
    End Sub


    ''' <summary>
    ''' Remove an input and wait until a read that may still use it has ended.
    ''' </summary>
    ''' <returns>False when the input was not in the mix</returns>
    ''' <remarks>Any thread but the audio thread. A removed input that still sounds stops with a step.</remarks>
    Public Function Remove(input As DeviceInput) As Boolean
        SyncLock mChangeLock
            Dim seen = mInputs
            If Array.IndexOf(seen, input) < 0 Then Return False

            SetInputs(seen.Where(Function(i) i IsNot input).ToArray())
        End SyncLock

        WaitForRead()
        Return True
    End Function

#End Region


#Region " ISampleProvider implementation "

    ''' <summary>
    ''' Mix the inputs into the device's buffer.
    ''' </summary>
    ''' <returns>Always <paramref name="count"/>: between sounds the device gets silence</returns>
    ''' <remarks>
    ''' Audio thread. The buffer may be a byte array seen as floats (NAudio's <see cref="WaveBuffer"/>): it is written
    ''' sample by sample from <paramref name="offset"/>, never cleared as a whole.
    ''' </remarks>
    Public Function Read(buffer As Single(), offset As Integer, count As Integer) As Integer Implements ISampleProvider.Read
        Interlocked.Increment(mReadSequence)

        Try
            Dim frames = count \ mChannels
            Dim samples = frames * mChannels

            If frames > mMaxReadFrames Then
                Volatile.Write(mMaxReadFrames, frames)
            End If

            If mMix.Length < samples Then
                mMix = New Single(samples - 1) {}
            End If

            For idx = 0 To samples - 1
                mMix(idx) = 0
            Next

            Dim inputs = Volatile.Read(mInputs)
            Dim meters = Volatile.Read(mMeters)
            Dim producedFrames = 0

            For Each mixInput In inputs
                producedFrames = Math.Max(producedFrames, ReadInput(mixInput, frames))
            Next

            WriteMix(buffer, offset, frames)

            ' Each output once: what its device channel got
            If IsMeasured Then
                For idx = 0 To meters.Meters.Length - 1
                    Dim channel = meters.Channels(idx)
                    meters.Meters(idx).Add(mPeaks(channel), mSumsOfSquares(channel), frames)
                    meters.Meters(idx).AddClipped(mClipped(channel), inputs)
                Next
            End If

            ' A read of a part of a frame cannot happen with whole-frame buffers; it is silence
            For idx = offset + samples To offset + count - 1
                buffer(idx) = 0
            Next

            ' What the sounds wrote, as a provider of its own would have recorded it; the rest is silence
            If producedFrames > 0 Then
                mTestWriter?.Write(mRecordChannel, buffer, offset, count, producedFrames * mChannels)
            End If

            Return count

        Finally
            Interlocked.Increment(mReadSequence)
        End Try
    End Function

#End Region


#Region " IWaveProvider implementation "

    ''' <summary>
    ''' Mix the inputs into a byte buffer of the device (IEEE float samples).
    ''' </summary>
    ''' <remarks>Audio thread; the float view of the device's buffer is made once.</remarks>
    Public Function Read(buffer As Byte(), offset As Integer, count As Integer) As Integer Implements IWaveProvider.Read
        If buffer IsNot mByteBuffer Then
            mFloatView = New WaveBuffer(buffer)
            mByteBuffer = buffer
        End If

        Return Read(mFloatView.FloatBuffer, offset \ 4, count \ 4) * 4
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Whether the format has 32-bit IEEE float samples: plain, or extensible with the float sub-format.
    ''' </summary>
    Friend Shared Function IsFloatFormat(format As WaveFormat) As Boolean
        If format.BitsPerSample <> 32 Then Return False
        If format.Encoding = WaveFormatEncoding.IeeeFloat Then Return True

        Dim extensible = TryCast(format, WaveFormatExtensible)
        Return extensible IsNot Nothing AndAlso extensible.SubFormat = NAudio.Dmo.AudioMediaSubtypes.MEDIASUBTYPE_IEEE_FLOAT
    End Function


    ''' <summary>
    ''' Read one input into the mix; mark it ended when it has ended or failed, and report that on a pool thread.
    ''' </summary>
    ''' <returns>The frames the input wrote, from the first</returns>
    ''' <remarks>Audio thread. A failing input ends; the device and the other inputs go on.</remarks>
    Private Function ReadInput(input As DeviceInput, frames As Integer) As Integer
        If input.IsEnded Then Return 0

        Dim isFinished As Boolean
        Dim producedFrames = 0
        Dim errorMessage As String = Nothing

        Try
            isFinished = input.Read(mMix, frames, mChannels, producedFrames)

        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            isFinished = True
            errorMessage = ex.Message
        End Try

        If isFinished AndAlso input.MarkEnded(errorMessage) Then
            ThreadPool.UnsafeQueueUserWorkItem(mEndCallback, input)
        End If

        Return producedFrames
    End Function


    ''' <summary>
    ''' Measure, count the samples above full scale, clamp (NaN becomes 0) and write the mix to the device's buffer.
    ''' </summary>
    ''' <remarks>Audio thread. The level is that of what the device gets, after the clamp.</remarks>
    Private Sub WriteMix(buffer As Single(), offset As Integer, frames As Integer)
        For channel = 0 To mChannels - 1
            Dim peak = 0F
            Dim sum = 0.0
            Dim clipped = 0

            For frameIdx = 0 To frames - 1
                Dim idx = frameIdx * mChannels + channel
                Dim sample = mMix(idx)

                If Single.IsNaN(sample) Then
                    sample = 0
                ElseIf sample > 1 Then
                    sample = 1
                    clipped += 1
                ElseIf sample < -1 Then
                    sample = -1
                    clipped += 1
                End If

                buffer(offset + idx) = sample
                peak = Math.Max(peak, Math.Abs(sample))
                sum += CDbl(sample) * sample
            Next

            mPeaks(channel) = peak
            mSumsOfSquares(channel) = sum
            mClipped(channel) = clipped
        Next
    End Sub


    ''' <summary>
    ''' Publish a new input list and the meters of its outputs.
    ''' </summary>
    ''' <remarks>Under <see cref="mChangeLock"/>. A read may see the new inputs with the old meters once: harmless.</remarks>
    Private Sub SetInputs(inputs As DeviceInput())
        Volatile.Write(mInputs, inputs)
        Volatile.Write(mMeters, New MeterTable(inputs.Where(Function(i) Not i.IsEnded), mChannels))
    End Sub


    ''' <summary>
    ''' Wait until a read that started before now has ended.
    ''' </summary>
    Private Sub WaitForRead()
        Dim seen = Volatile.Read(mReadSequence)
        If (seen And 1) = 0 Then Return

        SpinWait.SpinUntil(Function() Volatile.Read(mReadSequence) <> seen, ReadWaitMilliseconds)
    End Sub


    ''' <remarks>Pool thread.</remarks>
    Private Sub RaiseInputEnded(state As Object)
        RaiseEvent InputEnded(Me, CType(state, DeviceInput))
    End Sub

#End Region

End Class
