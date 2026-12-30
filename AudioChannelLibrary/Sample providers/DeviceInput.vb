Imports System.Threading
Imports NAudio.Wave


''' <summary>
''' What one sound (a file, the test tone, the voice feedback) plays on one output device: its links on that device,
''' read together by the device's mixer (<see cref="DeviceMixer"/>), so all its channels start in the same read and
''' stay sample-exact.
''' </summary>
''' <remarks>
''' Built with <see cref="AddLink"/> / <see cref="AddSource"/> on the caller's thread, then attached to a host
''' (<see cref="OutputDeviceHost.Attach"/>). <see cref="Play"/>, <see cref="Pause"/>, <see cref="[Stop]"/> and
''' <see cref="Seek"/> are requests from one thread at a time (the player thread); the audio thread takes them at the
''' start of its next read, for all links at once. After a stop has faded out, or when every link has played its source
''' and its delayed rest, the mixer drops the input and the host detaches it; <see cref="Ended"/> follows on a pool
''' thread. Only then may the readers be disposed.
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
    ''' The links while the input is built.
    ''' </summary>
    Private ReadOnly mPartList As New List(Of DeviceInputPart)()


    ''' <summary>
    ''' The links, fixed when the input is attached; Nothing before.
    ''' </summary>
    Private mParts As DeviceInputPart()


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


    ''' <summary>
    ''' Where one link is read before its device channel is added to the mix: a provider clears its whole buffer.
    ''' </summary>
    ''' <remarks>Audio thread; grows only.</remarks>
    Private mScratch As Single()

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
    ''' Whether the message list hears of the input (its resampling); not for the voice feedback, whose messages would
    ''' be spoken through it again.
    ''' </summary>
    Public Property IsReporting As Boolean = True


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
            Return If(mParts?.Length, mPartList.Count)
        End Get
    End Property


    ''' <summary>
    ''' The sample rate of a source converted to the device's rate; 0 when no link is resampled.
    ''' </summary>
    Public ReadOnly Property ResampledRate As Integer
        Get
            Dim resampled = If(mParts, mPartList.ToArray()).FirstOrDefault(Function(p) p.Resampler IsNot Nothing)
            Return If(resampled Is Nothing, 0, resampled.SourceRate)
        End Get
    End Property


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
    ''' The filter length of the resampler of the first resampled link; 0 when no link is resampled.
    ''' </summary>
    Friend ReadOnly Property ResamplerTaps As Integer
        Get
            Dim resampled = If(mParts, mPartList.ToArray()).FirstOrDefault(Function(p) p.Resampler IsNot Nothing)
            Return If(resampled Is Nothing, 0, resampled.Resampler.Taps)
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' An input for a device of the given format.
    ''' </summary>
    Public Sub New(deviceFormat As WaveFormat, name As String)
        If deviceFormat Is Nothing Then Throw New ArgumentNullException(NameOf(deviceFormat))

        mFormat = deviceFormat
        Me.Name = name
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Add a link that plays the file read by <paramref name="reader"/> on <paramref name="physical"/>.
    ''' </summary>
    ''' <returns>The provider of the link: it follows the playback information, the link and the output.</returns>
    ''' <remarks>Before the input is attached. The reader is moved by <see cref="Seek"/>; the caller disposes it after
    ''' <see cref="Ended"/> or after detaching the input.</remarks>
    Public Function AddLink(
        reader As WaveStream, info As AudioPlaybackInfo, physical As AudioPhysicalChannel, link As AudioChannelLink,
        Optional isReporting As Boolean = True
    ) As VolumeProvider
        Return AddPart(reader, reader.ToSampleProvider(), info, physical, link, isReporting)
    End Function


    ''' <summary>
    ''' Add a link that plays a generated source (no reader, no seek) on <paramref name="physical"/>.
    ''' </summary>
    ''' <remarks>Before the input is attached.</remarks>
    Public Function AddSource(
        source As ISampleProvider, info As AudioPlaybackInfo, physical As AudioPhysicalChannel, link As AudioChannelLink,
        Optional isReporting As Boolean = True
    ) As VolumeProvider
        Return AddPart(Nothing, source, info, physical, link, isReporting)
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
    ''' Move every link's source to the position: at once while the input is not yet read, else at the start of the
    ''' next read (<see cref="PendingSeekTicks"/> until then).
    ''' </summary>
    ''' <remarks>Call it on the thread that calls <see cref="Play"/>.</remarks>
    Public Sub Seek(position As TimeSpan)
        If Volatile.Read(mRequest) = IdleRequest Then
            SeekParts(position)
            Return
        End If

        Interlocked.Exchange(mPendingSeekTicks, position.Ticks)
    End Sub


    ''' <summary>
    ''' Stop the providers listening to the links, the outputs and the playback information.
    ''' </summary>
    ''' <remarks>Call it once the input has ended or is detached.</remarks>
    Public Sub DetachProviders()
        For Each part In If(mParts, mPartList.ToArray())
            part.Provider.Detach()
        Next
    End Sub

#End Region


#Region " Mixer API "

    ''' <summary>
    ''' Fix the links and prepare the buffers for reads of up to <paramref name="maxFrames"/>.
    ''' </summary>
    ''' <remarks>Called by the host when the input is attached, before the audio thread can see it.</remarks>
    Friend Sub Prepare(maxFrames As Integer)
        If mPartList.Count = 0 Then Throw New InvalidOperationException("The input has no link.")

        mParts = mPartList.ToArray()

        Dim widest = mParts.Max(Function(p) p.Channels)
        mScratch = New Single(Math.Max(maxFrames, DefaultReadFrames) * widest - 1) {}
    End Sub


    ''' <summary>
    ''' Add the input's links to the mix: each link's device channel goes to the same column of
    ''' <paramref name="mix"/>.
    ''' </summary>
    ''' <param name="mix">The mix, <paramref name="mixChannels"/> interleaved, from index 0</param>
    ''' <param name="producedFrames">The frames a link wrote, from the first; 0 while the input is not played</param>
    ''' <returns>Whether the input has ended: stopped and faded out, or every link played to its end</returns>
    ''' <remarks>Audio thread; allocates nothing once the scratch buffer is large enough.</remarks>
    Friend Function Read(mix As Single(), frames As Integer, mixChannels As Integer, ByRef producedFrames As Integer) As Boolean
        producedFrames = 0

        Dim request = Volatile.Read(mRequest)
        If request = IdleRequest Then Return False

        ApplySeek()

        ' The request is taken for all links at once: their fades run in step
        For Each part In mParts
            If request = PlayRequest Then
                part.Provider.Resume()
            Else
                part.Provider.Pause()
            End If
        Next

        Dim isAllEnded = True

        For Each part In mParts
            If part.IsEnded Then Continue For

            Dim samplesWanted = frames * part.Channels
            EnsureScratch(samplesWanted)

            Dim samplesRead = part.Provider.Read(mScratch, 0, samplesWanted)
            AddToMix(part, mix, samplesRead \ part.Channels, mixChannels)
            producedFrames = Math.Max(producedFrames, samplesRead \ part.Channels)

            If samplesRead < samplesWanted Then
                part.IsEnded = True
            Else
                isAllEnded = False
            End If
        Next

        If isAllEnded Then Return True
        If request <> StopRequest Then Return False

        For Each part In mParts
            If Not part.IsEnded AndAlso Not part.Provider.IsFadedOut Then Return False
        Next

        Return True
    End Function


    ''' <summary>
    ''' The meter of each link's output with the device channel the link writes.
    ''' </summary>
    ''' <remarks>After <see cref="Prepare"/>; any thread.</remarks>
    Friend Function GetMeters() As IEnumerable(Of (Meter As OutputLevelMeter, Channel As Integer))
        Return mParts.Select(Function(p) (p.Meter, p.Provider.DeviceChannelIndex))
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


#Region " Utility "

    Private Function AddPart(
        reader As WaveStream, source As ISampleProvider, info As AudioPlaybackInfo, physical As AudioPhysicalChannel,
        link As AudioChannelLink, isReporting As Boolean
    ) As VolumeProvider
        If mParts IsNot Nothing Then Throw New InvalidOperationException("The input is attached already.")

        ' Delays and blends count frames of the device: the rate is converted before the provider
        Dim resampler = If(source.WaveFormat.SampleRate = mFormat.SampleRate, Nothing,
            New SincResampler(source, mFormat.SampleRate, OutputDeviceHosts.ResamplingQuality))
        Dim provider As New VolumeProvider(
            If(CType(resampler, ISampleProvider), source), info, physical, link, isReporting, isMixed:=True)

        mPartList.Add(New DeviceInputPart With {
            .Reader = reader,
            .Resampler = resampler,
            .SourceRate = source.WaveFormat.SampleRate,
            .Provider = provider,
            .Meter = physical.LevelMeter,
            .Channels = provider.WaveFormat.Channels
        })

        Return provider
    End Function


    ''' <summary>
    ''' Add the provider's device channel from the scratch buffer to the same column of the mix.
    ''' </summary>
    Private Sub AddToMix(part As DeviceInputPart, mix As Single(), frames As Integer, mixChannels As Integer)
        Dim idx = part.Provider.DeviceChannelIndex
        If idx < 0 OrElse idx >= part.Channels OrElse idx >= mixChannels Then Return

        For frameIdx = 0 To frames - 1
            mix(frameIdx * mixChannels + idx) += mScratch(frameIdx * part.Channels + idx)
        Next
    End Sub


    ''' <summary>
    ''' Move the sources to a position set while the input was read.
    ''' </summary>
    ''' <remarks>Audio thread. A later seek set meanwhile stays pending.</remarks>
    Private Sub ApplySeek()
        Dim ticks = Interlocked.Read(mPendingSeekTicks)
        If ticks < 0 Then Return

        SeekParts(TimeSpan.FromTicks(ticks))
        Interlocked.CompareExchange(mPendingSeekTicks, -1, ticks)
    End Sub


    Private Sub SeekParts(position As TimeSpan)
        For Each part In If(mParts, mPartList.ToArray())
            If part.Reader Is Nothing Then Continue For

            part.Reader.CurrentTime = position
            part.Resampler?.Reset()
        Next
    End Sub


    Private Sub EnsureScratch(samples As Integer)
        If mScratch.Length >= samples Then Return

        mScratch = New Single(samples - 1) {}
    End Sub

#End Region


#Region " ToString "

    Public Overrides Function ToString() As String
        Return Name
    End Function

#End Region

End Class
