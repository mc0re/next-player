Imports System.Threading
Imports Common
Imports NAudio.Wave


''' <summary>
''' The source part of a <see cref="DeviceInput"/>: the reader (or a generated source) at the device's rate, the history
''' its links read at their delays, the fade of a pause, a resume and a stop, and the delayed rest after the end.
''' </summary>
''' <remarks>
''' Built on the caller's thread; <see cref="Prepare"/>, <see cref="Read"/> and <see cref="Seek"/> run on one thread
''' at a time (the audio thread once the input is attached). The history holds <see cref="DeviceInput.MaxDelayMilliseconds"/>
''' of frames before the current read, zeros before the first frame; a read that does not fit slides the history to the
''' front of the buffer, so nothing is allocated after the buffers have the size of the device's reads.
''' </remarks>
Friend NotInheritable Class InputSource

#Region " Fields "

    ''' <summary>
    ''' The source at the device's rate: the reader's samples, through the resampler when the rates differ.
    ''' </summary>
    Private ReadOnly mChain As ISampleProvider


    ''' <summary>
    ''' The longest delay in frames; also the frames of history kept before a read.
    ''' </summary>
    Private ReadOnly mMaxDelayFrames As Integer


    ''' <summary>
    ''' Where the next read is written, in frames of <see cref="History"/>.
    ''' </summary>
    Private mWriteFrame As Integer


    ''' <summary>
    ''' Whether the source has no more samples; the delayed rest is being played out.
    ''' </summary>
    Private mIsSourceEnded As Boolean


    ''' <summary>
    ''' The frames of silence still to read after the end of the source, to play out the longest delay.
    ''' </summary>
    Private mTailFrames As Integer


    ''' <summary>
    ''' Where the fade stands: 1 full sound, 0 silence; the gain follows a raised cosine of it.
    ''' </summary>
    Private mFadeLevel As Single = 1


    ''' <summary>
    ''' The change of <see cref="mFadeLevel"/> per frame (<see cref="IVolumeConfiguration.StopFadeMilliseconds"/>; 1 for
    ''' none: silent from the next frame).
    ''' </summary>
    Private ReadOnly mFadeStep As Single


    ''' <summary>
    ''' Whether frames were read; read on any thread.
    ''' </summary>
    Private mHasOutput As Boolean


    ''' <summary>
    ''' The frames of silence read since the fade-out ended; read on any thread.
    ''' </summary>
    Private mSilentFrames As Integer


    ''' <summary>
    ''' The largest read so far, in frames; read on any thread.
    ''' </summary>
    Private mMaxReadFrames As Integer


    ''' <summary>
    ''' How many of the largest reads the device holds queued.
    ''' </summary>
    Private mHeldReads As Integer = DeviceMixer.DefaultHeldReads


    ''' <summary>
    ''' The name of the input, for the message of a failing reader.
    ''' </summary>
    Private ReadOnly mName As String


    Private ReadOnly mIsReporting As Boolean

#End Region


#Region " Properties "

    ''' <summary>
    ''' The reader of the file; Nothing for a generated source.
    ''' </summary>
    Public ReadOnly Property Reader As WaveStream


    ''' <summary>
    ''' The resampler between the reader and the history; Nothing when the source has the device's rate.
    ''' </summary>
    Public ReadOnly Property Resampler As SincResampler


    ''' <summary>
    ''' The sample rate of the source.
    ''' </summary>
    Public ReadOnly Property SourceRate As Integer


    ''' <summary>
    ''' The device's sample rate: the rate of the history.
    ''' </summary>
    Public ReadOnly Property Rate As Integer


    ''' <summary>
    ''' The number of source channels: the samples per frame of the history.
    ''' </summary>
    Public ReadOnly Property Channels As Integer


    ''' <summary>
    ''' The source frames, <see cref="Channels"/> interleaved: the history and, from <see cref="ReadFrame"/>, the frames of
    ''' the current read.
    ''' </summary>
    ''' <remarks>Audio thread; a new array only when a read is larger than any before.</remarks>
    Public ReadOnly Property History As Single() = {}


    ''' <summary>
    ''' The frame of <see cref="History"/> where the current read starts.
    ''' </summary>
    Public ReadOnly Property ReadFrame As Integer


    ''' <summary>
    ''' The longest delay a link may read, in frames.
    ''' </summary>
    Public ReadOnly Property MaxDelayFrames As Integer
        Get
            Return mMaxDelayFrames
        End Get
    End Property


    ''' <summary>
    ''' Whether the current read fades: then every link scales its frames by <see cref="FadeGains"/>.
    ''' </summary>
    Public ReadOnly Property IsFading As Boolean


    ''' <summary>
    ''' The gain of the fade per frame of the current read, while <see cref="IsFading"/>.
    ''' </summary>
    Public ReadOnly Property FadeGains As Single() = {}


    ''' <summary>
    ''' Whether the last read was held silent after a fade-out: the source was not read, nothing was written.
    ''' </summary>
    Public ReadOnly Property IsHeldSilent As Boolean


    ''' <summary>
    ''' The largest read so far, in frames.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Public ReadOnly Property MaxReadFrames As Integer
        Get
            Return Volatile.Read(mMaxReadFrames)
        End Get
    End Property


    ''' <summary>
    ''' The frames the device may hold queued: <see cref="MaxReadFrames"/> times the reads it holds.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Public ReadOnly Property HeldFrames As Integer
        Get
            Return Volatile.Read(mHeldReads) * Volatile.Read(mMaxReadFrames)
        End Get
    End Property


    ''' <summary>
    ''' Whether the reader failed: the sound has ended.
    ''' </summary>
    Public ReadOnly Property IsFailed As Boolean

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' A source for a device of the given rate.
    ''' </summary>
    ''' <param name="reader">The reader of a file; Nothing for a generated source</param>
    ''' <param name="source">The samples: the reader's, or generated ones</param>
    ''' <param name="name">The input's name, for messages</param>
    Public Sub New(reader As WaveStream, source As ISampleProvider, deviceRate As Integer, name As String, isReporting As Boolean)
        Me.Reader = reader
        mName = name
        mIsReporting = isReporting
        SourceRate = source.WaveFormat.SampleRate
        Rate = deviceRate
        Channels = source.WaveFormat.Channels

        ' Delays and blends count frames of the device: the rate is converted before the history
        Resampler = If(SourceRate = deviceRate, Nothing,
            New SincResampler(source, deviceRate, OutputDeviceHosts.ResamplingQuality))
        mChain = If(CType(Resampler, ISampleProvider), source)
        mMaxDelayFrames = DeviceInput.DelayToSamples(DeviceInput.MaxDelayMilliseconds, deviceRate, Channels) \ Channels

        Dim config = InterfaceMapper.GetImplementation(Of IVolumeConfiguration)(True)
        Dim fadeMs = DeviceInput.LimitMilliseconds(If(config?.StopFadeMilliseconds, DeviceInput.DefaultFadeMilliseconds))
        mFadeStep = 1.0F / Math.Max(1, DeviceInput.MillisecondsToFrames(fadeMs, deviceRate))
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Whether nothing is left to hear: never read, or faded out after a pause or stop and then <see cref="HeldFrames"/>
    ''' held silent.
    ''' </summary>
    ''' <param name="isFadeOutRequested">Whether a pause or stop is asked for now</param>
    ''' <remarks>Any thread.</remarks>
    Public Function IsFadedOut(isFadeOutRequested As Boolean) As Boolean
        If Not Volatile.Read(mHasOutput) Then Return True

        Return isFadeOutRequested AndAlso Volatile.Read(mSilentFrames) >= HeldFrames
    End Function


    ''' <summary>
    ''' Size the buffers for reads of up to <paramref name="maxFrames"/>, of which the device holds <paramref name="heldReads"/>.
    ''' </summary>
    ''' <remarks>Before the audio thread reads.</remarks>
    Public Sub Prepare(maxFrames As Integer, Optional heldReads As Integer = DeviceMixer.DefaultHeldReads)
        Volatile.Write(mHeldReads, Math.Max(DeviceMixer.DefaultHeldReads, heldReads))

        Dim frames = Math.Max(1, maxFrames)

        _History = New Single(GetCapacityFrames(frames) * Channels - 1) {}
        _FadeGains = New Single(frames - 1) {}
        mWriteFrame = mMaxDelayFrames
        _ReadFrame = mWriteFrame
    End Sub


    ''' <summary>
    ''' Read the next frames of the source into the history, or hold silent after a fade-out.
    ''' </summary>
    ''' <param name="framesRequested">The frames the device reads</param>
    ''' <param name="isFadeOut">Whether to fade to silence and hold there (a pause or a stop)</param>
    ''' <param name="writers">The links: the longest of their delays is played out after the end</param>
    ''' <returns>
    ''' The frames read from <see cref="ReadFrame"/> on (source and delayed rest); fewer than requested only at the end,
    ''' or while fading out (the rest is silence), 0 while <see cref="IsHeldSilent"/>
    ''' </returns>
    ''' <remarks>Audio thread. A fade-out reads no more than it needs: the pause holds the position where it faded.</remarks>
    Public Function Read(framesRequested As Integer, isFadeOut As Boolean, writers As LinkWriter()) As Integer
        If framesRequested > mMaxReadFrames Then
            Volatile.Write(mMaxReadFrames, framesRequested)
        End If

        _IsFading = False

        ' Paused before anything was heard: no fade needed
        If isFadeOut AndAlso Not mHasOutput Then
            mFadeLevel = 0
        End If

        If isFadeOut AndAlso mFadeLevel <= 0 Then
            _IsHeldSilent = True
            Volatile.Write(mSilentFrames, CInt(Math.Min(Integer.MaxValue, CLng(mSilentFrames) + framesRequested)))

            Return 0
        End If

        _IsHeldSilent = False
        Volatile.Write(mSilentFrames, 0)

        Dim framesWanted = If(isFadeOut,
            Math.Min(framesRequested, CInt(Math.Ceiling(mFadeLevel / mFadeStep))), framesRequested)
        Dim framesRead As Integer

        Try
            framesRead = ReadIntoHistory(framesWanted, writers)

        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            ' A failing reader ends the sound; the device and the other sounds go on
            If mIsReporting Then
                InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogAudioError(
                    "Error playing '{0}': {1}", mName, ex.Message)
            End If

            mIsSourceEnded = True
            mTailFrames = 0
            _IsFailed = True
            Return 0
        End Try

        If framesRead > 0 AndAlso Not mHasOutput Then
            Volatile.Write(mHasOutput, True)
        End If

        ComputeFade(framesRead, isFadeOut)

        ' The source ended during the fade-out: nothing more to fade
        If isFadeOut AndAlso framesRead < framesWanted Then
            mFadeLevel = 0
        End If

        Return framesRead
    End Function


    ''' <summary>
    ''' Move the reader to the position and forget what the resampler holds; the history stays.
    ''' </summary>
    ''' <remarks>On the thread that reads, or before the input is read.</remarks>
    Public Sub Seek(position As TimeSpan)
        If Reader Is Nothing Then Return

        Reader.CurrentTime = position
        Resampler?.Reset()
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' The frames of the history buffer for reads of the given size: the longest delay, plus room for several reads,
    ''' at least a delay's worth, so the history slides seldom.
    ''' </summary>
    Private Function GetCapacityFrames(readFrames As Integer) As Integer
        Return mMaxDelayFrames + Math.Max(4 * readFrames, Math.Max(mMaxDelayFrames, 1))
    End Function


    ''' <summary>
    ''' Make room for <paramref name="frames"/> after the history: slide the history to the front, or, for a read larger
    ''' than any before, take a larger buffer.
    ''' </summary>
    Private Sub EnsureRoom(frames As Integer)
        If History.Length = 0 Then
            Prepare(frames)
        End If

        Dim capacity = History.Length \ Channels
        If mWriteFrame + frames <= capacity Then Return

        Dim keptSamples = mMaxDelayFrames * Channels
        Dim keptStart = (mWriteFrame - mMaxDelayFrames) * Channels

        If mMaxDelayFrames + frames <= capacity Then
            Array.Copy(History, keptStart, History, 0, keptSamples)
        Else
            Dim larger = New Single(GetCapacityFrames(frames) * Channels - 1) {}
            Array.Copy(History, keptStart, larger, 0, keptSamples)
            _History = larger
        End If

        mWriteFrame = mMaxDelayFrames
    End Sub


    ''' <summary>
    ''' Read the source into the history; after its end, silence until the longest delay is played out.
    ''' </summary>
    ''' <returns>The frames written from <see cref="ReadFrame"/> on</returns>
    ''' <remarks>
    ''' The read where the source ends goes on with the silence at once: a short read would leave a gap in the
    ''' delayed rest.
    ''' </remarks>
    Private Function ReadIntoHistory(framesWanted As Integer, writers As LinkWriter()) As Integer
        EnsureRoom(framesWanted)

        If framesWanted > FadeGains.Length Then
            _FadeGains = New Single(framesWanted - 1) {}
        End If

        _ReadFrame = mWriteFrame

        Dim start = mWriteFrame * Channels
        Dim samplesRequired = framesWanted * Channels
        Dim samplesRead = 0

        If Not mIsSourceEnded Then
            Do While samplesRead < samplesRequired
                Dim count = mChain.Read(History, start + samplesRead, samplesRequired - samplesRead)

                If count <= 0 Then
                    mIsSourceEnded = True
                    mTailFrames = GetLongestDelay(writers)
                    Exit Do
                End If

                samplesRead += count
            Loop
        End If

        If samplesRead Mod Channels <> 0 Then Throw New InvalidOperationException("The source read a part of a frame.")

        Dim framesRead = samplesRead \ Channels

        If mIsSourceEnded Then
            Dim silent = Math.Min(framesWanted - framesRead, mTailFrames)
            Array.Clear(History, start + samplesRead, silent * Channels)
            mTailFrames -= silent
            framesRead += silent
        End If

        mWriteFrame += framesRead
        Return framesRead
    End Function


    ''' <summary>
    ''' The longest delay of the links' current coefficients, in frames.
    ''' </summary>
    Private Shared Function GetLongestDelay(writers As LinkWriter()) As Integer
        Dim res = 0

        For Each writer In writers
            res = Math.Max(res, writer.GetLongestDelayFrames())
        Next

        Return res
    End Function


    ''' <summary>
    ''' Move the fade towards silence (<paramref name="isFadeOut"/>) or full sound over the frames read, with the gain of
    ''' each frame a raised cosine of <see cref="mFadeLevel"/>.
    ''' </summary>
    Private Sub ComputeFade(framesRead As Integer, isFadeOut As Boolean)
        Dim target = If(isFadeOut, 0F, 1F)
        If mFadeLevel = target Then Return

        _IsFading = True
        Dim fadeStep = If(isFadeOut, -mFadeStep, mFadeStep)

        For frameIdx = 0 To framesRead - 1
            mFadeLevel = Math.Max(0F, Math.Min(1F, mFadeLevel + fadeStep))

            ' The steps add up with rounding errors: the ends are snapped, so a fade takes its frames exactly
            If Math.Abs(mFadeLevel - target) < mFadeStep / 2 Then
                mFadeLevel = target
            End If

            FadeGains(frameIdx) = CSng(0.5 - 0.5 * Math.Cos(Math.PI * mFadeLevel))
        Next
    End Sub

#End Region

End Class
