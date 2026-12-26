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
    ''' Guards <see cref="mCurrentCoef"/>, <see cref="mOldCoef"/> and <see cref="mHasOutput"/>:
    ''' they are changed on the thread of a setting change and read on the audio thread.
    ''' </summary>
    Private ReadOnly mCoefLock As New Object()


    ''' <summary>
    ''' A list of modification coefficients.
    ''' </summary>
    Private mCurrentCoef As ChannelModifierCollection


    ''' <summary>
    ''' The coefficients played before the last change, for a smooth transition during the next read.
    ''' </summary>
    Private mOldCoef As ChannelModifierCollection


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
        Optional isReporting As Boolean = True
    )
        mIsReporting = isReporting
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
        mTestWriter = InterfaceMapper.GetImplementation(Of ITestDataWriter)(True)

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
    Public Function Read(buffer() As Single, offset As Integer, count As Integer) As Integer Implements ISampleProvider.Read
        Dim framesRequested = count \ mNofDestChannels
        Dim samplesRequired = framesRequested * mNofSourceChannels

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
        Dim samplesProduced = framesRead * mNofDestChannels

        ' Zero-out the whole array.
        ' If it is not fully zeroed-out, residual sounds appear.
        Array.Clear(buffer, offset, buffer.Length - offset)

        ' A change during this read is ramped in the next one
        Dim curCoef As ChannelModifierCollection
        Dim oldCoef As ChannelModifierCollection

        SyncLock mCoefLock
            curCoef = mCurrentCoef
            oldCoef = mOldCoef
            mOldCoef = Nothing
            mHasOutput = mHasOutput OrElse framesRead > 0
        End SyncLock

        Dim isAudible = curCoef.Count > 0 OrElse oldCoef IsNot Nothing

        If isAudible AndAlso mDestChannelIndex >= 0 AndAlso mDestChannelIndex < mNofDestChannels Then
            ProcessAndWriteSamples(framesRead, buffer, offset, curCoef, oldCoef)
        End If

        Dim dest = mDestChannel
        MeasureLevel(buffer, offset, framesRead, dest)

        If mTestWriter IsNot Nothing AndAlso dest IsNot Nothing Then
            mTestWriter.Write(dest, buffer, offset, count, samplesProduced)
        End If

        Return samplesProduced
    End Function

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
    ''' <param name="oldCoef">The coefficients played before, to ramp from; Nothing if unchanged</param>
    ''' <remarks>
    ''' Only the values for the destination channel are written in the output <paramref name="buffer"/>,
    ''' the other channels are not touched (and assumed to be zeros).
    ''' </remarks>
    Private Sub ProcessAndWriteSamples(
        framesRead As Integer, buffer As Single(), offset As Integer,
        curCoef As ChannelModifierCollection, oldCoef As ChannelModifierCollection
    )
        For frameIdx = 0 To framesRead - 1
            ' To not have jumps in volume and panning, a smooth transition is applied
            ' of a 1-read length.
            Dim coefList = curCoef.Transition(oldCoef, CSng(frameIdx) / framesRead)

            For Each modif In coefList
                ' There could be a delay applied to the link
                mReader.SetReadDelay(LimitDelay(DelayToSamples(modif.Delay)))

                Dim readIdx = frameIdx * mNofSourceChannels
                Dim writeIdx = offset + frameIdx * mNofDestChannels

                For destIdx = 0 To mNofDestChannels - 1
                    If destIdx <> mDestChannelIndex Then Continue For

                    Dim inputSample As Single = 0

                    For srcIdx = 0 To mNofSourceChannels - 1
                        Dim volume = modif.Volume(srcIdx)

                        If Math.Abs(volume) < RelativeVolumePrecision Then Continue For

                        Dim srcSample = mReader.Read(readIdx + srcIdx)
                        inputSample += srcSample * volume
                    Next

                    buffer(writeIdx + destIdx) = TrimSample(inputSample)
                Next
            Next
        Next
    End Sub


    ''' <summary>
    ''' Add the level of what this read has written for the output to the output's meter
    ''' (<see cref="AudioPhysicalChannel.LevelMeter"/>); silence counts too.
    ''' </summary>
    ''' <remarks>Runs on the playback thread; allocates nothing.</remarks>
    Private Sub MeasureLevel(buffer As Single(), offset As Integer, framesRead As Integer, dest As AudioPhysicalChannel)
        If dest Is Nothing OrElse framesRead <= 0 Then Return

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
    Private Function ReadSource(buf As Single(), samplesRequired As Integer) As Integer
        If Not mIsSourceEnded Then
            Dim samplesRead = mSource.Read(buf, 0, samplesRequired)
            If samplesRead > 0 Then Return samplesRead

            mIsSourceEnded = True
            mTailSamples = GetLongestDelay()
        End If

        Dim silent = Math.Min(samplesRequired, mTailSamples)
        Array.Clear(buf, 0, silent)
        mTailSamples -= silent

        Return silent
    End Function

#End Region


#Region " Calculation utility methods "

    ''' <summary>
    ''' Calculate the coefficients for this channel.
    ''' </summary>
    ''' <remarks>
    ''' Also keeps the previous coefficients for a smooth transition effect
    ''' during playback (not start-up). A muted or disabled output gets no coefficients,
    ''' so muting ramps like any other change.
    ''' Runs on the thread of the change (UI or player thread), concurrently with <see cref="Read"/>.
    ''' </remarks>
    Private Sub UpdateCoefficients()
        Dim info = mPlaybackInfo
        Dim link = mAudioLink
        Dim dest = mDestChannel

        ' Detached
        If info Is Nothing OrElse link Is Nothing OrElse dest Is Nothing Then Return

        Dim isSilent = info.IsMuted OrElse Not link.IsEnabled OrElse Not dest.IsEnabled
        Dim newCoef = If(isSilent, sSilence, info.CoefficientGenerator.Generate(dest.Channel))

        ReportDelayOutOfRange(newCoef, dest)

        SyncLock mCoefLock
            If mOldCoef Is Nothing AndAlso mHasOutput Then
                mOldCoef = mCurrentCoef
            End If

            mCurrentCoef = newCoef
        End SyncLock
    End Sub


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
