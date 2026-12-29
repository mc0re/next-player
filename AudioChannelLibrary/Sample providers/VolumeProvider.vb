Imports System.Threading
Imports Common
Imports NAudio.Wave


''' <summary>
''' An ISampleProvider implementation, which allows changing volume and panning.
''' </summary>
''' <remarks>Not reusable.</remarks>
Public Class VolumeProvider
    Implements ISampleProvider

#Region " Constants "

    ''' <summary>
    ''' Maximum allowed delay, to pre-allocate storage buffers.
    ''' </summary>
    Public Const MaxDelayMilliseconds As Single = 1000


    ''' <summary>
    ''' Standard head size (m)
    ''' </summary>
    Public Const HeadSize As Single = 0.215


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
    ''' The coefficients while the output is muted or disabled.
    ''' </summary>
    Private Shared ReadOnly sSilence As New ChannelModifierCollection()

#End Region


#Region " Fields "

    Private WithEvents mAudioLink As AudioChannelLink


    Private ReadOnly mSource As ISampleProvider


    ''' <summary>
    ''' The number of channels in the source data.
    ''' </summary>
    Private ReadOnly mNofSourceChannels As Integer


    Private WithEvents mDestChannel As AudioPhysicalChannel


    Private ReadOnly mDestChannelIndex As Integer


    ''' <summary>
    ''' The number of channels in the output.
    ''' </summary>
    Private ReadOnly mNofDestChannels As Integer


    Private ReadOnly mReader As New DelayedBuffer()


    Private ReadOnly mTestWriter As ITestDataWriter


    ''' <summary>
    ''' Whether a device mixer takes what this provider writes (<see cref="DeviceInput"/>): the mixer clamps, measures
    ''' and records the sum, so the provider does none of it.
    ''' </summary>
    Private ReadOnly mIsMixed As Boolean


    ''' <summary>
    ''' Guards <see cref="mCurrentCoef"/>, <see cref="mIsCoefChanged"/>, <see cref="mGlideMilliseconds"/> and
    ''' <see cref="mHasOutput"/>:
    ''' they are changed on the thread of a setting change and read on the audio thread.
    ''' </summary>
    Private ReadOnly mCoefLock As New Object()


    ''' <summary>
    ''' A list of modification coefficients.
    ''' </summary>
    Private mCurrentCoef As ChannelModifierCollection


    ''' <summary>
    ''' Whether <see cref="mCurrentCoef"/> changed since the audio thread took it.
    ''' </summary>
    Private mIsCoefChanged As Boolean


    ''' <summary>
    ''' How long the change to <see cref="mCurrentCoef"/> glides [ms] (<see cref="AudioPlaybackInfo.GlideMilliseconds"/>);
    ''' 0: the configured blend.
    ''' </summary>
    Private mGlideMilliseconds As Integer


    ''' <summary>
    ''' The coefficients the blend in progress starts from; Nothing when no blend is in progress.
    ''' </summary>
    ''' <remarks>Audio thread only, as the other blend fields.</remarks>
    Private mBlendFrom As ChannelModifierCollection


    ''' <summary>
    ''' The coefficients the audio thread plays, or blends to.
    ''' </summary>
    Private mBlendTarget As ChannelModifierCollection


    ''' <summary>
    ''' The frames of the blend in progress already played.
    ''' </summary>
    Private mBlendFrame As Integer


    ''' <summary>
    ''' The length of the blend in progress in frames.
    ''' </summary>
    Private mBlendLength As Integer


    ''' <summary>
    ''' The length of the blend of a start or a manual change in frames
    ''' (<see cref="IVolumeConfiguration.VolumeBlendMilliseconds"/>); 0: none.
    ''' </summary>
    Private ReadOnly mBlendFrames As Integer


    ''' <summary>
    ''' Whether samples were produced; before that a change needs no transition.
    ''' </summary>
    Private mHasOutput As Boolean


    ''' <summary>
    ''' Whether the source has no more samples; the delayed rest is being played out.
    ''' </summary>
    Private mIsSourceEnded As Boolean


    ''' <summary>
    ''' The number of silent samples still to read after the end of the source, to play out the delay.
    ''' </summary>
    Private mTailSamples As Integer


    ''' <summary>
    ''' Whether a delay out of range was reported; reported once per provider.
    ''' </summary>
    Private mIsDelayReported As Boolean


    ''' <summary>
    ''' Whether the output is to fade to silence and stay there (<see cref="Pause"/>); set on any thread.
    ''' </summary>
    Private mIsFadeOutRequested As Boolean


    ''' <summary>
    ''' Where the fade stands: 1 full sound, 0 silence; the gain follows a raised cosine of it.
    ''' </summary>
    ''' <remarks>Audio thread only.</remarks>
    Private mFadeLevel As Single = 1


    ''' <summary>
    ''' The change of <see cref="mFadeLevel"/> per frame (<see cref="IVolumeConfiguration.StopFadeMilliseconds"/>; 1 for
    ''' none: silent from the next frame).
    ''' </summary>
    Private ReadOnly mFadeStep As Single


    ''' <summary>
    ''' The frames of silence read since the fade-out ended.
    ''' </summary>
    Private mSilentFrames As Integer


    ''' <summary>
    ''' The largest read so far, in frames: a device holds at most two of them.
    ''' </summary>
    Private mMaxReadFrames As Integer

#End Region


#Region " PlaybackInfo property "

    ''' <summary>
    ''' A set of information, regulating the playback.
    ''' </summary>
    Private WithEvents mPlaybackInfo As New AudioPlaybackInfo()


    Public Property PlaybackInfo As AudioPlaybackInfo
        Get
            Return mPlaybackInfo
        End Get
        Set(value As AudioPlaybackInfo)
            mPlaybackInfo = value
            UpdateCoefficients()
        End Set
    End Property

#End Region


#Region " WaveFormat property "

    Public ReadOnly Property WaveFormat As WaveFormat Implements ISampleProvider.WaveFormat

#End Region


#Region " DeviceChannelIndex read-only property "

    ''' <summary>
    ''' The column of the output buffer this provider writes (the output's device channel - 1); outside 0 to the
    ''' buffer's channels when that device channel does not exist.
    ''' </summary>
    Public ReadOnly Property DeviceChannelIndex As Integer
        Get
            Return mDestChannelIndex
        End Get
    End Property

#End Region


#Region " IsFadedOut read-only property "

    ''' <summary>
    ''' Whether nothing of this provider is left to hear: it was never read, or it has faded out after
    ''' <see cref="Pause"/> and the device has since read twice its largest read in silence.
    ''' </summary>
    ''' <remarks>Read on any thread.</remarks>
    Public ReadOnly Property IsFadedOut As Boolean
        Get
            SyncLock mCoefLock
                If Not mHasOutput Then Return True
            End SyncLock

            Return Volatile.Read(mIsFadeOutRequested) AndAlso
                Volatile.Read(mSilentFrames) >= 2 * Volatile.Read(mMaxReadFrames)
        End Get
    End Property

#End Region


#Region " Logger property "

    Private mLogger As IMessageLog


    ''' <summary>
    ''' Whether problems are shown in the message list.
    ''' </summary>
    Private ReadOnly mIsReporting As Boolean


    ''' <summary>
    ''' The message list; Nothing when this provider does not report.
    ''' </summary>
    Public ReadOnly Property Logger As IMessageLog
        Get
            If Not mIsReporting Then Return Nothing

            If mLogger Is Nothing Then
                mLogger = InterfaceMapper.GetImplementation(Of IMessageLog)(True)
            End If

            Return mLogger
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Create a new wave provider.
    ''' </summary>
    ''' <param name="source">Sample provider from the input data</param>
    ''' <param name="phCh">The output physical channel</param>
    ''' <param name="link">Link settings</param>
    ''' <param name="isReporting">
    ''' Whether problems are shown in the message list; not for the voice feedback, which would speak them again
    ''' </param>
    ''' <param name="isMixed">
    ''' Whether a device mixer sums this provider with others (<see cref="DeviceInput"/>): samples above full scale are
    ''' passed on, and the level and the test data are left to the mixer
    ''' </param>
    ''' <remarks>
    ''' The input comes from <paramref name="source"/>, which has a number of channels
    ''' (defined by <paramref name="source"/>.WaveFormat.Channels).
    ''' 
    ''' <paramref name="link"/> defines, which input channels are taken,
    ''' by <see cref="AudioChannelLink.MappingCollection"/>.
    ''' Each link has its own Volume, Delay and Phase.
    ''' 
    ''' The output goes to the buffer, supplied to <see cref="Read"/> method.
    ''' The buffer is expected to be used by <paramref name="phCh"/> physical channel,
    ''' which has AudioInterface.Channels actual output mono channels,
    ''' and shall only use the one with number <see cref="AudioPhysicalChannel.DeviceChannel"/>.
    ''' That is, the output is always mono.
    ''' 
    ''' Mixing of the single channels is done by the sound driver.
    ''' </remarks>
    Public Sub New(
        source As ISampleProvider, info As AudioPlaybackInfo, phCh As AudioPhysicalChannel, link As AudioChannelLink,
        Optional isReporting As Boolean = True, Optional isMixed As Boolean = False
    )
        mIsReporting = isReporting
        mIsMixed = isMixed
        mSource = source
        mNofSourceChannels = mSource.WaveFormat.Channels
        mPlaybackInfo = info

        mDestChannel = phCh
        mDestChannelIndex = phCh.DeviceChannel - 1
        mNofDestChannels = phCh.AudioInterface.Channels

        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(
            mSource.WaveFormat.SampleRate, mNofDestChannels)
        mAudioLink = link
        mReader.MaxDelay = DelayToSamples(MaxDelayMilliseconds)

        ' Blend and fade are times: the same on every output, whatever its reads
        Dim config = InterfaceMapper.GetImplementation(Of IVolumeConfiguration)(True)
        Dim blendMs = LimitMilliseconds(If(config?.VolumeBlendMilliseconds, DefaultBlendMilliseconds))
        Dim fadeMs = LimitMilliseconds(If(config?.StopFadeMilliseconds, DefaultFadeMilliseconds))
        mBlendFrames = MillisecondsToFrames(blendMs)
        mFadeStep = 1.0F / Math.Max(1, MillisecondsToFrames(fadeMs))
        mTestWriter = If(isMixed, Nothing, InterfaceMapper.GetImplementation(Of ITestDataWriter)(True))

        UpdateCoefficients()

        If mDestChannelIndex < 0 OrElse mDestChannelIndex >= mNofDestChannels Then
            Logger?.LogAudioError(
                "Physical channel '{0}' plays nothing: its device channel {1} does not exist, the device has {2} channel(s).",
                phCh.Description, phCh.DeviceChannel, mNofDestChannels)
        End If
    End Sub


    ''' <summary>
    ''' Stop listening to the link, the output and the playback information.
    ''' </summary>
    ''' <remarks>
    ''' Call it when the provider is no longer played: the link and the output live as long as the settings,
    ''' and their handlers would keep the provider and its buffers.
    ''' </remarks>
    Public Sub Detach()
        mAudioLink = Nothing
        mDestChannel = Nothing
        mPlaybackInfo = Nothing
    End Sub

#End Region


#Region " Event listeners "

    Private Sub PropertyChangedHandler() _
    Handles mAudioLink.PropertyChanged, mDestChannel.PropertyChanged, mPlaybackInfo.PropertyChanged
        UpdateCoefficients()
    End Sub

#End Region


#Region " ISampleProvider implementation "

    ''' <summary>
    ''' Read a chunk of audio data from source, process it
    ''' and write the result to the provided buffer.
    ''' </summary>
    ''' <remarks>
    ''' After <see cref="Pause"/> the output fades out and then gives silence without reading the source, so the
    ''' device keeps running and the position stays where the fade ended.
    ''' </remarks>
    Public Function Read(buffer() As Single, offset As Integer, count As Integer) As Integer Implements ISampleProvider.Read
        Dim framesRequested = count \ mNofDestChannels
        Volatile.Write(mMaxReadFrames, Math.Max(mMaxReadFrames, framesRequested))

        Dim isFadeOut = Volatile.Read(mIsFadeOutRequested)

        ' Paused before anything was heard: no fade needed
        If isFadeOut AndAlso Not mHasOutput Then mFadeLevel = 0
        If isFadeOut AndAlso mFadeLevel <= 0 Then Return ReadSilence(buffer, offset, framesRequested)

        Volatile.Write(mSilentFrames, 0)

        ' A fade-out reads no more than it needs: the pause holds the position where the sound has faded
        Dim framesWanted = If(isFadeOut,
            Math.Min(framesRequested, CInt(Math.Ceiling(mFadeLevel / mFadeStep))), framesRequested)
        Dim samplesRequired = framesWanted * mNofSourceChannels

        ' Read original samples into mReader's buffer
        Dim samplesRead As Integer

        Try
            Dim buf = mReader.ProvideBuffer(samplesRequired)
            If buf Is Nothing Then
                Logger?.LogAudioError($"No data provided for {samplesRequired} samples.")
                Return 0
            End If

            samplesRead = ReadSource(buf, samplesRequired)

        Catch ex As Exception
            ' If something happened to the file reader
            Logger?.LogAudioError("Error playing '{0}': {1}", mPlaybackInfo?.ActionName, ex.Message)
            Return 0
        End Try

        mReader.SetSamplesWritten(samplesRead)

        ' Calculate the amount of read data and to be produced data
        If samplesRead Mod mNofSourceChannels <> 0 Then
            Throw New ArgumentException("Read samples must be a multiple of channels.")
        End If

        Dim framesRead = samplesRead \ mNofSourceChannels

        ' During a fade-out the rest of the read is silence, and the source may have ended
        Dim framesProduced = If(isFadeOut, framesRequested, framesRead)
        Dim samplesProduced = framesProduced * mNofDestChannels

        ' Zero-out the whole array.
        ' If it is not fully zeroed-out, residual sounds appear.
        Array.Clear(buffer, offset, buffer.Length - offset)

        ' A change blends in from what is heard now; the first samples come up from silence
        Dim curCoef As ChannelModifierCollection
        Dim isChanged As Boolean
        Dim glideMs As Integer
        Dim hadOutput As Boolean

        SyncLock mCoefLock
            curCoef = mCurrentCoef
            isChanged = mIsCoefChanged
            mIsCoefChanged = False
            glideMs = mGlideMilliseconds
            hadOutput = mHasOutput
            mHasOutput = mHasOutput OrElse framesRead > 0
        End SyncLock

        If Not hadOutput Then
            StartBlend(sSilence, curCoef, mBlendFrames)
        ElseIf isChanged Then
            StartBlend(GetBlendedCoefficients(), curCoef, GetChangeFrames(glideMs))
        End If

        Dim isAudible = curCoef.Count > 0 OrElse mBlendFrom IsNot Nothing
        Dim isChannelValid = mDestChannelIndex >= 0 AndAlso mDestChannelIndex < mNofDestChannels

        If isAudible AndAlso isChannelValid Then
            ProcessAndWriteSamples(framesRead, buffer, offset, curCoef)
        End If

        AdvanceBlend(framesRead)

        ApplyFade(buffer, offset, framesRead, isFadeOut, isChannelValid)

        ' The source ended during the fade-out: nothing more to fade
        If isFadeOut AndAlso framesRead < framesWanted Then
            mFadeLevel = 0
        End If

        Dim dest = mDestChannel
        MeasureLevel(buffer, offset, framesProduced, dest)

        If mTestWriter IsNot Nothing AndAlso dest IsNot Nothing Then
            mTestWriter.Write(dest, buffer, offset, count, samplesProduced)
        End If

        Return samplesProduced
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' Fade the output to silence (<see cref="IVolumeConfiguration.StopFadeMilliseconds"/>) and hold it there: the
    ''' source is not read until <see cref="[Resume]"/>; what was faded out counts as played.
    ''' </summary>
    ''' <remarks>Called on any thread; the device goes on reading silence.</remarks>
    Public Sub Pause()
        Volatile.Write(mIsFadeOutRequested, True)
    End Sub


    ''' <summary>
    ''' Go on from where <see cref="Pause"/> held the source, fading in as long as it faded out.
    ''' </summary>
    ''' <remarks>Called on any thread.</remarks>
    Public Sub [Resume]()
        Volatile.Write(mIsFadeOutRequested, False)
    End Sub

#End Region


#Region " Stream utility methods "

    ''' <summary>
    ''' Modify the samples and write them out
    ''' Consider both output channel settings and link (effect) settings.
    ''' </summary>
    ''' <param name="framesRead">The amount of read frames (1 sample for each source channel)</param>
    ''' <param name="buffer">Buffer to fill in</param>
    ''' <param name="offset">From which index to fill in the buffer</param>
    ''' <param name="curCoef">The coefficients to play</param>
    ''' <remarks>
    ''' Only the values for the destination channel are written in the output <paramref name="buffer"/>,
    ''' the other channels are not touched (and assumed to be zeros); the caller checks that the destination channel
    ''' exists. The modifiers add up, each at its own delay. A blend in progress (<see cref="mBlendFrom"/>) goes on
    ''' from where the last read left it; a delay it moves lies between two frames and is read from both, so it glides
    ''' without skipping or repeating a sample.
    ''' </remarks>
    Private Sub ProcessAndWriteSamples(
        framesRead As Integer, buffer As Single(), offset As Integer, curCoef As ChannelModifierCollection
    )
        For frameIdx = 0 To framesRead - 1
            ' To not have jumps in volume and panning, a change blends in or glides
            Dim coefList = If(mBlendFrom Is Nothing, curCoef,
                curCoef.Transition(mBlendFrom, CSng(mBlendFrame + frameIdx) / mBlendLength))

            Dim readIdx = frameIdx * mNofSourceChannels
            Dim outputSample As Single = 0

            For Each modif In coefList
                ' There could be a delay applied to the link
                If mBlendFrom Is Nothing Then
                    outputSample += ReadDelayed(modif, readIdx, DelayToSamples(modif.Delay), 1)
                Else
                    Dim frames = CDbl(modif.Delay) * WaveFormat.SampleRate / MillisecondsInSecond
                    Dim whole = Math.Floor(frames)
                    Dim fraction = CSng(frames - whole)

                    If ChannelModifierCollection.IsWholeFrame(frames) Then
                        outputSample += ReadDelayed(modif, readIdx, CInt(Math.Round(frames)) * mNofSourceChannels, 1)
                    Else
                        outputSample += ReadDelayed(modif, readIdx, CInt(whole) * mNofSourceChannels, 1 - fraction)
                        outputSample += ReadDelayed(modif, readIdx, (CInt(whole) + 1) * mNofSourceChannels, fraction)
                    End If
                End If
            Next

            ' A mixer clamps the sum, and counts what it clamps
            buffer(offset + frameIdx * mNofDestChannels + mDestChannelIndex) =
                If(mIsMixed, outputSample, TrimSample(outputSample))
        Next
    End Sub


    ''' <summary>
    ''' The source channels of a frame through a modifier, at the given delay, scaled by <paramref name="share"/>.
    ''' </summary>
    ''' <param name="delaySamples">The delay in samples (frames times source channels)</param>
    Private Function ReadDelayed(
        modif As ChannelModifier, readIdx As Integer, delaySamples As Integer, share As Single
    ) As Single
        mReader.SetReadDelay(LimitDelay(delaySamples))

        Dim res As Single = 0

        For srcIdx = 0 To mNofSourceChannels - 1
            Dim volume = modif.Volume(srcIdx)

            ' Only silence is left out: a blend passes through the small gains without a step
            If volume = 0 Then Continue For

            res += mReader.Read(readIdx + srcIdx) * volume
        Next

        Return res * share
    End Function


    ''' <summary>
    ''' Move the fade towards silence (<paramref name="isFadeOut"/>) or full sound over the frames written, scaling
    ''' them by a raised cosine of <see cref="mFadeLevel"/>.
    ''' </summary>
    Private Sub ApplyFade(
        buffer As Single(), offset As Integer, framesRead As Integer, isFadeOut As Boolean, isChannelValid As Boolean
    )
        Dim target = If(isFadeOut, 0F, 1F)
        If mFadeLevel = target Then Return

        Dim fadeStep = If(isFadeOut, -mFadeStep, mFadeStep)

        For frameIdx = 0 To framesRead - 1
            mFadeLevel = Math.Max(0F, Math.Min(1F, mFadeLevel + fadeStep))

            ' The steps add up with rounding errors: the ends are snapped, so a fade takes its frames exactly
            If Math.Abs(mFadeLevel - target) < mFadeStep / 2 Then
                mFadeLevel = target
            End If

            If isChannelValid Then
                Dim idx = offset + frameIdx * mNofDestChannels + mDestChannelIndex
                buffer(idx) *= CSng(0.5 - 0.5 * Math.Cos(Math.PI * mFadeLevel))
            End If
        Next
    End Sub


    ''' <summary>
    ''' A read while the output is held silent by <see cref="Pause"/>: silence, the source is not read.
    ''' </summary>
    Private Function ReadSilence(buffer As Single(), offset As Integer, frames As Integer) As Integer
        Dim samples = frames * mNofDestChannels

        ' Sample by sample: the device's buffer may be a byte array seen as Single (NAudio's WaveBuffer), which
        ' Array.Clear counts in bytes; a part left uncleared would play the old samples again
        For idx = offset To offset + samples - 1
            buffer(idx) = 0
        Next

        Volatile.Write(mSilentFrames, CInt(Math.Min(Integer.MaxValue, CLng(mSilentFrames) + frames)))

        Dim dest = mDestChannel
        MeasureLevel(buffer, offset, frames, dest)

        If mTestWriter IsNot Nothing AndAlso dest IsNot Nothing Then
            mTestWriter.Write(dest, buffer, offset, samples, samples)
        End If

        Return samples
    End Function


    ''' <summary>
    ''' Add the level of what this read has written for the output to the output's meter
    ''' (<see cref="AudioPhysicalChannel.LevelMeter"/>); silence counts too.
    ''' </summary>
    ''' <remarks>Runs on the playback thread; allocates nothing.</remarks>
    Private Sub MeasureLevel(buffer As Single(), offset As Integer, framesRead As Integer, dest As AudioPhysicalChannel)
        If mIsMixed OrElse dest Is Nothing OrElse framesRead <= 0 Then Return

        Dim peak = 0F
        Dim sumOfSquares = 0.0

        If mDestChannelIndex >= 0 AndAlso mDestChannelIndex < mNofDestChannels Then
            For frameIdx = 0 To framesRead - 1
                Dim sample = buffer(offset + frameIdx * mNofDestChannels + mDestChannelIndex)
                peak = Math.Max(peak, Math.Abs(sample))
                sumOfSquares += CDbl(sample) * sample
            Next
        End If

        dest.LevelMeter.Add(peak, sumOfSquares, framesRead)
    End Sub


    ''' <summary>
    ''' Read the source into <paramref name="buf"/>; after its end, silence until the delay is played out.
    ''' </summary>
    ''' <returns>The number of samples in <paramref name="buf"/></returns>
    ''' <remarks>
    ''' The read where the source ends goes on with the silence at once: a short read would leave a gap in the
    ''' delayed rest (the device fills the rest of its buffer with zeros).
    ''' </remarks>
    Private Function ReadSource(buf As Single(), samplesRequired As Integer) As Integer
        Dim samplesRead = 0

        If Not mIsSourceEnded Then
            Do While samplesRead < samplesRequired
                Dim count = mSource.Read(buf, samplesRead, samplesRequired - samplesRead)

                If count <= 0 Then
                    mIsSourceEnded = True
                    mTailSamples = GetLongestDelay()
                    Exit Do
                End If

                samplesRead += count
            Loop

            If Not mIsSourceEnded Then Return samplesRead
        End If

        Dim silent = Math.Min(samplesRequired - samplesRead, mTailSamples)
        Array.Clear(buf, samplesRead, silent)
        mTailSamples -= silent

        Return samplesRead + silent
    End Function

#End Region


#Region " Calculation utility methods "

    ''' <summary>
    ''' Calculate the coefficients for this channel.
    ''' </summary>
    ''' <remarks>
    ''' The next read blends from what it plays to them. A muted or disabled output gets no coefficients,
    ''' so muting blends like any other change.
    ''' Runs on the thread of the change (UI or player thread), concurrently with <see cref="Read"/>.
    ''' </remarks>
    Private Sub UpdateCoefficients()
        Dim info = mPlaybackInfo
        Dim link = mAudioLink
        Dim dest = mDestChannel

        ' Detached
        If info Is Nothing OrElse link Is Nothing OrElse dest Is Nothing Then Return

        Dim isSilent = info.IsMuted OrElse Not link.IsEnabled OrElse Not dest.IsEnabled
        Dim newCoef = If(isSilent, sSilence,
            info.CoefficientGenerator.Generate(dest.Channel).ToWholeFrames(mSource.WaveFormat.SampleRate))
        Dim glideMs = info.GlideMilliseconds

        ReportDelayOutOfRange(newCoef, dest)

        SyncLock mCoefLock
            mCurrentCoef = newCoef
            mIsCoefChanged = True
            mGlideMilliseconds = glideMs
        End SyncLock
    End Sub


    ''' <summary>
    ''' Begin a blend of <paramref name="frames"/> from <paramref name="fromCoef"/> to <paramref name="toCoef"/>; none
    ''' when it has no length.
    ''' </summary>
    ''' <remarks>Audio thread.</remarks>
    Private Sub StartBlend(fromCoef As ChannelModifierCollection, toCoef As ChannelModifierCollection, frames As Integer)
        mBlendFrom = If(frames > 0, fromCoef, Nothing)
        mBlendFrame = 0
        mBlendLength = frames
        mBlendTarget = toCoef
    End Sub


    ''' <summary>
    ''' The length of the blend of a change in frames: the configured blend, or for a glide (an update of a running
    ''' effect) until the next update can be heard.
    ''' </summary>
    ''' <remarks>
    ''' Audio thread. A glide lasts at least two of the largest reads: a device that hands back its two buffers together
    ''' reads twice in a row, and a glide shorter than that would hold between the updates (a staircase).
    ''' </remarks>
    Private Function GetChangeFrames(glideMs As Integer) As Integer
        If glideMs <= 0 Then Return mBlendFrames

        Return Math.Max(Math.Max(mBlendFrames, MillisecondsToFrames(LimitMilliseconds(glideMs))), 2 * mMaxReadFrames)
    End Function


    ''' <summary>
    ''' What the output plays now: the target, or the blend in progress where it stands.
    ''' </summary>
    ''' <remarks>Audio thread.</remarks>
    Private Function GetBlendedCoefficients() As ChannelModifierCollection
        If mBlendFrom Is Nothing Then Return If(mBlendTarget, sSilence)

        Return mBlendTarget.Transition(mBlendFrom, CSng(mBlendFrame) / mBlendLength)
    End Function


    ''' <summary>
    ''' Count the frames played of the blend in progress; it ends with its length.
    ''' </summary>
    ''' <remarks>Audio thread.</remarks>
    Private Sub AdvanceBlend(frames As Integer)
        If mBlendFrom Is Nothing Then Return

        mBlendFrame += frames

        If mBlendFrame >= mBlendLength Then
            mBlendFrom = Nothing
        End If
    End Sub


    ''' <summary>
    ''' A blend or fade length from the configuration, limited to 0 to <see cref="MaxBlendMilliseconds"/>.
    ''' </summary>
    Private Shared Function LimitMilliseconds(value As Integer) As Integer
        Return Math.Max(0, Math.Min(value, MaxBlendMilliseconds))
    End Function


    ''' <summary>
    ''' A time in frames of the source.
    ''' </summary>
    Private Function MillisecondsToFrames(milliseconds As Integer) As Integer
        Return CInt(CLng(milliseconds) * mSource.WaveFormat.SampleRate \ MillisecondsInSecond)
    End Function


    ''' <summary>
    ''' Tell the operator once when a delay does not fit into the buffer and is limited.
    ''' </summary>
    Private Sub ReportDelayOutOfRange(coef As ChannelModifierCollection, dest As AudioPhysicalChannel)
        If mIsDelayReported Then Return

        Dim outOfRange = coef.FirstOrDefault(Function(m) m.Delay < 0 OrElse m.Delay > MaxDelayMilliseconds)
        If outOfRange Is Nothing Then Return

        mIsDelayReported = True
        Logger?.LogAudioError(
            "The delay of {0:0.#} ms on physical channel '{1}' is outside 0 to {2} ms; {3} ms is used.",
            outOfRange.Delay, dest.Description, MaxDelayMilliseconds,
            Math.Max(0, Math.Min(outOfRange.Delay, MaxDelayMilliseconds)))
    End Sub


    ''' <summary>
    ''' The longest delay of the current coefficients, in samples.
    ''' </summary>
    Private Function GetLongestDelay() As Integer
        Dim coef As ChannelModifierCollection

        SyncLock mCoefLock
            coef = mCurrentCoef
        End SyncLock

        If coef.Count = 0 Then Return 0

        Return coef.Max(Function(m) LimitDelay(DelayToSamples(m.Delay)))
    End Function


    ''' <summary>
    ''' Limit a delay in samples to what the buffer holds.
    ''' </summary>
    Private Function LimitDelay(samples As Integer) As Integer
        Return Math.Max(0, Math.Min(samples, mReader.MaxDelay))
    End Function


    ''' <summary>
    ''' Calculate the number of samples to meet the desired delay.
    ''' </summary>
    ''' <param name="delay">Delay in milliseconds</param>
    ''' <returns>Delay in samples, adjusted to the number of source channels</returns>
    Private Function DelayToSamples(delay As Single) As Integer
        Dim samp = CInt(delay * WaveFormat.SampleRate *
                    mNofSourceChannels / MillisecondsInSecond)
        samp = samp - samp Mod mNofSourceChannels

        Return samp
    End Function

#End Region

End Class
