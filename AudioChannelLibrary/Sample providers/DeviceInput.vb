Imports System.Threading
Imports Common
Imports NAudio.Wave


''' <summary>
''' What one sound (a file, the test tone, the voice feedback) plays on one output device: one reader of its source and
''' its links on that device, read by the device's mixer (<see cref="DeviceMixer"/>). All its channels come from one
''' read position, so they start in the same frame and stay sample-exact.
''' </summary>
''' <remarks>
''' Built with its source and <see cref="AddLink"/> on the caller's thread, then attached to a host
''' (<see cref="OutputDeviceHost.Attach"/>). <see cref="Play"/>, <see cref="Pause"/>, <see cref="[Stop]"/> and
''' <see cref="Seek"/> are requests from one thread at a time (the player thread); the audio thread takes them at the
''' start of its next read, for all links at once. After a stop has faded out, or when the source and the longest delay
''' have played out, the mixer drops the input and the host detaches it; <see cref="Ended"/> follows on a pool thread.
''' Only then may the reader be disposed.
''' </remarks>
Public NotInheritable Class DeviceInput

#Region " Ended event "

    ''' <summary>
    ''' The input was dropped and detached from its host: played to its end, stopped and faded out, or its device failed.
    ''' </summary>
    ''' <remarks>Raised once, on a pool thread or the host's thread; <paramref name="errorMessage"/> is Nothing unless
    ''' the device failed.</remarks>
    Public Event Ended(sender As DeviceInput, errorMessage As String)

#End Region


#Region " Constants "

    ''' <summary>
    ''' The longest delay of a link (ms); longer ones are limited to it.
    ''' </summary>
    Public Const MaxDelayMilliseconds As Single = 1000


    ''' <summary>
    ''' The blend of a start and of a change of volume, panning or mute (ms) without a configuration.
    ''' </summary>
    Public Const DefaultBlendMilliseconds As Integer = 30


    ''' <summary>
    ''' The fade of a pause, a resume and a stop (ms) without a configuration: long enough that a cut in the middle of
    ''' a wave does not click, short enough to be heard as immediate.
    ''' </summary>
    Public Const DefaultFadeMilliseconds As Integer = 20


    ''' <summary>
    ''' The longest blend or fade taken from the configuration (ms).
    ''' </summary>
    Public Const MaxBlendMilliseconds As Integer = 2000


    ''' <summary>
    ''' The margin of <see cref="VolumeCeiling"/> above a resampled file's true peak (0.1 dB): the resampler's ripple and
    ''' the error of the measured peak.
    ''' </summary>
    Public Const ResampledPeakMargin As Single = 1.0116F


    ''' <summary>
    ''' Attached, not yet played: the mixer leaves it alone.
    ''' </summary>
    Private Const IdleRequest As Integer = 0


    Private Const PlayRequest As Integer = 1


    Private Const PauseRequest As Integer = 2


    ''' <summary>
    ''' Fade out and end; final.
    ''' </summary>
    Private Const StopRequest As Integer = 3


    ''' <summary>
    ''' The frames a read is prepared for before the device's reads are known.
    ''' </summary>
    Private Const DefaultReadFrames As Integer = 4096

#End Region


#Region " Fields "

    ''' <summary>
    ''' The format of the device: the sources are converted to its rate.
    ''' </summary>
    Private ReadOnly mFormat As WaveFormat


    ''' <summary>
    ''' The reader (or generated source), the history and the fade.
    ''' </summary>
    Private ReadOnly mSource As InputSource


    ''' <summary>
    ''' The links while the input is built.
    ''' </summary>
    Private ReadOnly mWriterList As New List(Of LinkWriter)()


    ''' <summary>
    ''' The links, fixed when the input is attached; Nothing before.
    ''' </summary>
    Private mWriters As LinkWriter()


    ''' <summary>
    ''' What the caller asked for last (<see cref="PlayRequest"/> ...); the audio thread only reads it.
    ''' </summary>
    Private mRequest As Integer = IdleRequest


    Private mIsStarted As Boolean


    ''' <summary>
    ''' A position to move the sources to at the start of the next read, in ticks; -1 when none.
    ''' </summary>
    Private mPendingSeekTicks As Long = -1


    ''' <summary>
    ''' 1 once the input has ended.
    ''' </summary>
    Private mIsEnded As Integer


    Private mEndError As String

#End Region


#Region " Host property "

    Private mHost As OutputDeviceHost


    ''' <summary>
    ''' The host the input is attached to; Nothing before.
    ''' </summary>
    ''' <remarks>Set by <see cref="OutputDeviceHost.Attach"/>.</remarks>
    Public Property Host As OutputDeviceHost
        Get
            Return Volatile.Read(mHost)
        End Get
        Friend Set(value As OutputDeviceHost)
            Volatile.Write(mHost, value)
        End Set
    End Property

#End Region


#Region " Mixer property "

    Private mMixer As DeviceMixer


    ''' <summary>
    ''' The mix the input was added to; Nothing before.
    ''' </summary>
    ''' <remarks>
    ''' Set by <see cref="OutputDeviceHost.Attach"/>; a host that opens its device at another rate makes a new mix.
    ''' </remarks>
    Friend Property Mixer As DeviceMixer
        Get
            Return Volatile.Read(mMixer)
        End Get
        Set(value As DeviceMixer)
            Volatile.Write(mMixer, value)
        End Set
    End Property

#End Region


#Region " Properties "

    ''' <summary>
    ''' What the input plays, for messages and the log: the playlist item's name, "Test tone" or "Voice feedback".
    ''' </summary>
    Public ReadOnly Property Name As String


    ''' <summary>
    ''' Whether the message list hears of the input (its resampling, a failing reader, its links' problems); not for the
    ''' voice feedback, whose messages would be spoken through it again.
    ''' </summary>
    Public ReadOnly Property IsReporting As Boolean


    ''' <summary>
    ''' The reader of the file; Nothing for a generated source. Moved by <see cref="Seek"/>, read by the audio thread.
    ''' </summary>
    ''' <remarks>The caller disposes it after <see cref="Ended"/> or after detaching the input.</remarks>
    Public ReadOnly Property Reader As WaveStream
        Get
            Return mSource.Reader
        End Get
    End Property


    ''' <summary>
    ''' Whether <see cref="Play"/> was called: something may sound.
    ''' </summary>
    Public ReadOnly Property IsStarted As Boolean
        Get
            Return Volatile.Read(mIsStarted)
        End Get
    End Property


    ''' <summary>
    ''' Whether the input has ended (<see cref="Ended"/>).
    ''' </summary>
    Public ReadOnly Property IsEnded As Boolean
        Get
            Return Volatile.Read(mIsEnded) = 1
        End Get
    End Property


    ''' <summary>
    ''' The position the next read moves the sources to, in ticks; -1 when none is pending.
    ''' </summary>
    Public ReadOnly Property PendingSeekTicks As Long
        Get
            Return Interlocked.Read(mPendingSeekTicks)
        End Get
    End Property


    ''' <summary>
    ''' The number of links.
    ''' </summary>
    Public ReadOnly Property LinkCount As Integer
        Get
            Return If(mWriters?.Length, mWriterList.Count)
        End Get
    End Property


    ''' <summary>
    ''' The sample rate of the source when it is converted to the device's rate; 0 when it is not resampled.
    ''' </summary>
    Public ReadOnly Property ResampledRate As Integer
        Get
            Return If(mSource.Resampler Is Nothing, 0, mSource.SourceRate)
        End Get
    End Property


    ''' <summary>
    ''' The highest effective volume (the item's volume through its effects) the source plays at on this device: below
    ''' 1 / its true peak when it is resampled and <see cref="OutputDeviceHosts.KeepResampledBelowClipping"/> was on when
    ''' the input was made, so the resampled curve stays below full scale; <see cref="Single.PositiveInfinity"/> otherwise.
    ''' </summary>
    Public ReadOnly Property VolumeCeiling As Single


    ''' <summary>
    ''' The device's sample rate.
    ''' </summary>
    Public ReadOnly Property DeviceRate As Integer
        Get
            Return mFormat.SampleRate
        End Get
    End Property


    ''' <summary>
    ''' The format of the device the input was made for.
    ''' </summary>
    Friend ReadOnly Property DeviceFormat As WaveFormat
        Get
            Return mFormat
        End Get
    End Property


    ''' <summary>
    ''' The filter length of the resampler; 0 when the source is not resampled.
    ''' </summary>
    Friend ReadOnly Property ResamplerTaps As Integer
        Get
            Return If(mSource.Resampler?.Taps, 0)
        End Get
    End Property


    ''' <summary>
    ''' Whether nothing of the input is left to hear: never read, or paused or stopped and faded out, and then the device
    ''' has read in silence all it holds (<see cref="InputSource.HeldFrames"/>).
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Friend ReadOnly Property IsFadedOut As Boolean
        Get
            Return mSource.IsFadedOut(Volatile.Read(mRequest) <> PlayRequest)
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' An input that plays a file for a device of the given format.
    ''' </summary>
    ''' <param name="reader">The file's reader: moved by <see cref="Seek"/>; the caller disposes it</param>
    ''' <param name="isReporting">Whether problems are shown in the message list (<see cref="IsReporting"/>)</param>
    ''' <param name="truePeak">
    ''' The peak of the file's curve between the samples, over all its channels (<see cref="TruePeakMeter"/>); 0 when not
    ''' known: then the input has no <see cref="VolumeCeiling"/>
    ''' </param>
    Public Sub New(
        deviceFormat As WaveFormat, name As String, reader As WaveStream, Optional isReporting As Boolean = True,
        Optional truePeak As Single = 0
    )
        Me.New(deviceFormat, name, reader, reader?.ToSampleProvider(), isReporting)

        VolumeCeiling = GetVolumeCeiling(truePeak, mSource.Resampler IsNot Nothing)
    End Sub


    ''' <summary>
    ''' An input that plays a generated source (no reader, no seek) for a device of the given format.
    ''' </summary>
    ''' <param name="isReporting">Whether problems are shown in the message list (<see cref="IsReporting"/>)</param>
    Public Sub New(deviceFormat As WaveFormat, name As String, source As ISampleProvider, Optional isReporting As Boolean = True)
        Me.New(deviceFormat, name, Nothing, source, isReporting)
    End Sub


    Private Sub New(
        deviceFormat As WaveFormat, name As String, reader As WaveStream, source As ISampleProvider, isReporting As Boolean
    )
        If deviceFormat Is Nothing Then Throw New ArgumentNullException(NameOf(deviceFormat))
        If source Is Nothing Then Throw New ArgumentNullException(NameOf(source))

        mFormat = deviceFormat
        Me.Name = name
        Me.IsReporting = isReporting
        VolumeCeiling = Single.PositiveInfinity
        mSource = New InputSource(reader, source, deviceFormat.SampleRate, name, isReporting)
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Add a link that plays the source on <paramref name="physical"/>.
    ''' </summary>
    ''' <returns>The writer of the link: it follows the playback information, the link and the output.</returns>
    ''' <remarks>Before the input is attached.</remarks>
    Public Function AddLink(info As AudioPlaybackInfo, physical As AudioPhysicalChannel, link As AudioChannelLink) As LinkWriter
        If mWriters IsNot Nothing Then Throw New InvalidOperationException("The input is attached already.")

        Dim writer As New LinkWriter(info, physical, link, mSource.Rate, mSource.Channels, IsReporting, VolumeCeiling)
        mWriterList.Add(writer)

        Return writer
    End Function


    ''' <summary>
    ''' Play, or go on after <see cref="Pause"/> (the links fade in); nothing after <see cref="[Stop]"/>.
    ''' </summary>
    Public Sub Play()
        If Volatile.Read(mRequest) = StopRequest Then Return

        Volatile.Write(mIsStarted, True)
        Volatile.Write(mRequest, PlayRequest)
    End Sub


    ''' <summary>
    ''' Fade to silence and hold the sources where the fade ended; the input stays in the mix.
    ''' </summary>
    Public Sub Pause()
        If Volatile.Read(mRequest) <> PlayRequest Then Return

        Volatile.Write(mRequest, PauseRequest)
    End Sub


    ''' <summary>
    ''' Fade to silence and end: the mixer drops the input once it is silent.
    ''' </summary>
    Public Sub [Stop]()
        Volatile.Write(mRequest, StopRequest)
    End Sub


    ''' <summary>
    ''' Move the source to the position: at once while the input is not yet read, else at the start of the next read
    ''' (<see cref="PendingSeekTicks"/> until then).
    ''' </summary>
    ''' <remarks>Call it on the thread that calls <see cref="Play"/>.</remarks>
    Public Sub Seek(position As TimeSpan)
        If Volatile.Read(mRequest) = IdleRequest Then
            mSource.Seek(position)
            Return
        End If

        Interlocked.Exchange(mPendingSeekTicks, position.Ticks)
    End Sub


    ''' <summary>
    ''' Stop the writers listening to the links, the outputs and the playback information.
    ''' </summary>
    ''' <remarks>Call it once the input has ended or is detached.</remarks>
    Public Sub DetachWriters()
        For Each writer In If(mWriters, mWriterList.ToArray())
            writer.Detach()
        Next
    End Sub

#End Region


#Region " Mixer API "

    ''' <summary>
    ''' Fix the links and prepare the buffers for reads of up to <paramref name="maxFrames"/>, of which the device holds <paramref name="heldReads"/>.
    ''' </summary>
    ''' <remarks>Called by the host when the input is attached, before the audio thread can see it.</remarks>
    Friend Sub Prepare(maxFrames As Integer, Optional heldReads As Integer = DeviceMixer.DefaultHeldReads)
        If mWriterList.Count = 0 Then Throw New InvalidOperationException("The input has no link.")

        mWriters = mWriterList.ToArray()
        mSource.Prepare(Math.Max(maxFrames, DefaultReadFrames), heldReads)
    End Sub


    ''' <summary>
    ''' Read the source once and add every link to the mix: each link's device channel goes to the same column of
    ''' <paramref name="mix"/>.
    ''' </summary>
    ''' <param name="mix">The mix, <paramref name="mixChannels"/> interleaved, from index 0</param>
    ''' <param name="producedFrames">The frames the input wrote, from the first; 0 while it is not played</param>
    ''' <returns>Whether the input has ended: stopped and faded out, its source and longest delay played out, or its
    ''' reader failed</returns>
    ''' <remarks>
    ''' Audio thread; allocates nothing once the buffers have the size of the device's reads. The request is taken for all
    ''' links at once: one read position, one fade.
    ''' </remarks>
    Friend Function Read(
        mix As Single(), frames As Integer, mixChannels As Integer, ByRef producedFrames As Integer
    ) As Boolean
        producedFrames = 0

        Dim request = Volatile.Read(mRequest)
        If request = IdleRequest Then Return False

        ApplySeek()

        Dim isFadeOut = request <> PlayRequest
        Dim framesRead = mSource.Read(frames, isFadeOut, mWriters)

        If mSource.IsFailed Then Return True

        If mSource.IsHeldSilent Then
            producedFrames = frames
        Else
            For Each writer In mWriters
                writer.Write(mSource, framesRead, mix, mixChannels)
            Next

            ' During a fade-out the rest of the read is silence, and the source may have ended
            producedFrames = If(isFadeOut, frames, framesRead)
        End If

        If producedFrames < frames Then Return True
        If request <> StopRequest Then Return False

        Return mSource.IsFadedOut(True)
    End Function


    ''' <summary>
    ''' The meter of each link's output with the device channel the link writes.
    ''' </summary>
    ''' <remarks>After <see cref="Prepare"/>; any thread.</remarks>
    Friend Function GetMeters() As IEnumerable(Of (Meter As OutputLevelMeter, Channel As Integer))
        Return mWriters.Select(Function(w) (w.Meter, w.DeviceChannelIndex))
    End Function


    ''' <summary>
    ''' Mark the input ended.
    ''' </summary>
    ''' <returns>True for the first call only</returns>
    ''' <remarks>Any thread.</remarks>
    Friend Function MarkEnded(errorMessage As String) As Boolean
        If Interlocked.CompareExchange(mIsEnded, 1, 0) <> 0 Then Return False

        mEndError = errorMessage
        Return True
    End Function


    ''' <summary>
    ''' Raise <see cref="Ended"/> with the reason given to <see cref="MarkEnded"/>.
    ''' </summary>
    Friend Sub RaiseEnded()
        RaiseEvent Ended(Me, mEndError)
    End Sub

#End Region


#Region " Friend utility "

    ''' <summary>
    ''' A delay in samples of a history with <paramref name="channels"/> channels at <paramref name="rate"/>: whole frames.
    ''' </summary>
    Friend Shared Function DelayToSamples(delay As Single, rate As Integer, channels As Integer) As Integer
        Dim samples = CInt(delay * rate * channels / MillisecondsInSecond)

        Return samples - samples Mod channels
    End Function


    ''' <summary>
    ''' A time in frames at <paramref name="rate"/>.
    ''' </summary>
    Friend Shared Function MillisecondsToFrames(milliseconds As Integer, rate As Integer) As Integer
        Return CInt(CLng(milliseconds) * rate \ MillisecondsInSecond)
    End Function


    ''' <summary>
    ''' A blend or fade length from the configuration, limited to 0 to <see cref="MaxBlendMilliseconds"/>.
    ''' </summary>
    Friend Shared Function LimitMilliseconds(value As Integer) As Integer
        Return Math.Max(0, Math.Min(value, MaxBlendMilliseconds))
    End Function


    ''' <summary>
    ''' The <see cref="VolumeCeiling"/> of a source with the given true peak (0: not known).
    ''' </summary>
    ''' <remarks>Reads <see cref="OutputDeviceHosts.KeepResampledBelowClipping"/>.</remarks>
    Friend Shared Function GetVolumeCeiling(truePeak As Single, isResampled As Boolean) As Single
        If Not isResampled OrElse Not OutputDeviceHosts.KeepResampledBelowClipping Then Return Single.PositiveInfinity

        Return GetResampledCeiling(truePeak)
    End Function


    ''' <summary>
    ''' The highest volume of a resampled source with the given true peak that keeps it below clipping, whatever the
    ''' setting; no limit when the peak is not known (0).
    ''' </summary>
    Public Shared Function GetResampledCeiling(truePeak As Single) As Single
        If Not (truePeak > 0) OrElse Single.IsInfinity(truePeak) Then Return Single.PositiveInfinity

        Return 1 / (truePeak * ResampledPeakMargin)
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Move the source to a position set while the input was read.
    ''' </summary>
    ''' <remarks>Audio thread. A later seek set meanwhile stays pending.</remarks>
    Private Sub ApplySeek()
        Dim ticks = Interlocked.Read(mPendingSeekTicks)
        If ticks < 0 Then Return

        mSource.Seek(TimeSpan.FromTicks(ticks))
        Interlocked.CompareExchange(mPendingSeekTicks, -1, ticks)
    End Sub

#End Region


#Region " ToString "

    Public Overrides Function ToString() As String
        Return Name
    End Function

#End Region

End Class
