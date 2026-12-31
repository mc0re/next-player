Imports Common


''' <summary>
''' One link of a <see cref="DeviceInput"/>: reads the input's history at the link's delays, applies its volumes and
''' panning, and adds the result to its output's device channel of the mix.
''' </summary>
''' <remarks>
''' Follows the link, the output and the playback information: a change (on the thread of the change) is taken by the
''' next read and blends from what is heard, or glides for an effect's update. Made by <see cref="DeviceInput.AddLink"/>;
''' written on the audio thread only.
''' </remarks>
Public NotInheritable Class LinkWriter

#Region " Constants "

    ''' <summary>
    ''' The coefficients while the output is muted or disabled.
    ''' </summary>
    Private Shared ReadOnly sSilence As New ChannelModifierCollection()


    ''' <summary>
    ''' The modifiers a coefficient set is prepared for: one per output, more for reflections.
    ''' </summary>
    Private Const ModifierCapacity As Integer = 4

#End Region


#Region " Fields "

    Private WithEvents mAudioLink As AudioChannelLink


    Private WithEvents mDestChannel As AudioPhysicalChannel


    Private ReadOnly mDestChannelIndex As Integer


    ''' <summary>
    ''' Whether <see cref="mDestChannelIndex"/> is a channel of the output's device.
    ''' </summary>
    Private ReadOnly mIsChannelValid As Boolean


    ''' <summary>
    ''' The device's sample rate: delays and blends count its frames.
    ''' </summary>
    Private ReadOnly mRate As Integer


    ''' <summary>
    ''' The number of source channels.
    ''' </summary>
    Private ReadOnly mChannels As Integer


    ''' <summary>
    ''' The longest delay in samples (frames times source channels).
    ''' </summary>
    Private ReadOnly mMaxDelaySamples As Integer


    ''' <summary>
    ''' Guards <see cref="mCurrentCoef"/>, <see cref="mIsCoefChanged"/> and <see cref="mGlideMilliseconds"/>: they are
    ''' changed on the thread of a setting change and read on the audio thread.
    ''' </summary>
    Private ReadOnly mCoefLock As New Object()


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
    ''' The collection <see cref="mTargetSet"/> was taken from.
    ''' </summary>
    ''' <remarks>Audio thread only, as the other blend fields.</remarks>
    Private mTargetCoef As ChannelModifierCollection


    ''' <summary>
    ''' The coefficients the audio thread plays, or blends to.
    ''' </summary>
    Private mTargetSet As CoefficientSet


    ''' <summary>
    ''' The coefficients the blend in progress starts from, while <see cref="mIsBlending"/>.
    ''' </summary>
    Private mFromSet As CoefficientSet


    ''' <summary>
    ''' Where a new blend's start is computed before it becomes <see cref="mFromSet"/>.
    ''' </summary>
    Private mSpareSet As CoefficientSet


    ''' <summary>
    ''' The coefficients of one frame of a blend.
    ''' </summary>
    Private ReadOnly mFrameSet As CoefficientSet


    Private mIsBlending As Boolean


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
    ''' The delay of each modifier of <see cref="mTargetSet"/> in frames, limited, while no blend runs.
    ''' </summary>
    Private mDelayFrames As Integer() = {}


    ''' <summary>
    ''' Whether frames were written; before that, a change needs no transition.
    ''' </summary>
    Private mHasOutput As Boolean


    ''' <summary>
    ''' Whether a delay out of range was reported; reported once per link.
    ''' </summary>
    Private mIsDelayReported As Boolean


    ''' <summary>
    ''' Whether problems are shown in the message list.
    ''' </summary>
    Private ReadOnly mIsReporting As Boolean


    ''' <summary>
    ''' The highest volume the source plays at on this device (<see cref="DeviceInput.VolumeCeiling"/>).
    ''' </summary>
    Private ReadOnly mVolumeCeiling As Single

#End Region


#Region " PlaybackInfo property "

    ''' <summary>
    ''' A set of information, regulating the playback.
    ''' </summary>
    Private WithEvents mPlaybackInfo As AudioPlaybackInfo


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


#Region " Logger read-only property "

    Private mLogger As IMessageLog


    ''' <summary>
    ''' The message list; Nothing when this link does not report.
    ''' </summary>
    Private ReadOnly Property Logger As IMessageLog
        Get
            If Not mIsReporting Then Return Nothing

            If mLogger Is Nothing Then
                mLogger = InterfaceMapper.GetImplementation(Of IMessageLog)(True)
            End If

            Return mLogger
        End Get
    End Property

#End Region


#Region " Properties "

    ''' <summary>
    ''' The column of the mix this link writes (the output's device channel - 1); outside 0 to the device's channels
    ''' when that device channel does not exist.
    ''' </summary>
    Public ReadOnly Property DeviceChannelIndex As Integer
        Get
            Return mDestChannelIndex
        End Get
    End Property


    ''' <summary>
    ''' The meter of the output the link plays on.
    ''' </summary>
    Friend ReadOnly Property Meter As OutputLevelMeter

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' A writer of the link from the source's channels to the output.
    ''' </summary>
    ''' <param name="deviceRate">The rate of the input's history</param>
    ''' <param name="sourceChannels">The channels of the input's history</param>
    ''' <param name="isReporting">
    ''' Whether problems are shown in the message list; not for the voice feedback, which would speak them again
    ''' </param>
    ''' <param name="volumeCeiling">The highest effective volume of the source on this device; no limit by default</param>
    Friend Sub New(
        info As AudioPlaybackInfo, physical As AudioPhysicalChannel, link As AudioChannelLink, deviceRate As Integer,
        sourceChannels As Integer, isReporting As Boolean, Optional volumeCeiling As Single = Single.PositiveInfinity
    )
        mIsReporting = isReporting
        mVolumeCeiling = volumeCeiling
        mPlaybackInfo = info
        mDestChannel = physical
        mAudioLink = link
        mRate = deviceRate
        mChannels = sourceChannels
        mDestChannelIndex = physical.DeviceChannel - 1
        Meter = physical.LevelMeter

        Dim deviceChannels = physical.AudioInterface.Channels
        mIsChannelValid = mDestChannelIndex >= 0 AndAlso mDestChannelIndex < deviceChannels
        mMaxDelaySamples = DeviceInput.DelayToSamples(DeviceInput.MaxDelayMilliseconds, mRate, mChannels)

        mTargetSet = New CoefficientSet(mChannels, ModifierCapacity)
        mFromSet = New CoefficientSet(mChannels, ModifierCapacity)
        mSpareSet = New CoefficientSet(mChannels, ModifierCapacity)
        mFrameSet = New CoefficientSet(mChannels, ModifierCapacity)
        mDelayFrames = New Integer(ModifierCapacity - 1) {}

        ' The blend is a time: the same on every output, whatever its reads
        Dim config = InterfaceMapper.GetImplementation(Of IVolumeConfiguration)(True)
        Dim blendMs = DeviceInput.LimitMilliseconds(
            If(config?.VolumeBlendMilliseconds, DeviceInput.DefaultBlendMilliseconds))
        mBlendFrames = DeviceInput.MillisecondsToFrames(blendMs, mRate)

        UpdateCoefficients()

        If Not mIsChannelValid Then
            Logger?.LogAudioError(
                "Physical channel '{0}' plays nothing: its device channel {1} does not exist, the device has {2} channel(s).",
                physical.Description, physical.DeviceChannel, deviceChannels)
        End If
    End Sub


    ''' <summary>
    ''' Stop listening to the link, the output and the playback information.
    ''' </summary>
    ''' <remarks>
    ''' Call it when the link is no longer played: the link and the output live as long as the settings, and their
    ''' handlers would keep the writer.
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


#Region " API "

    ''' <summary>
    ''' Add this link's samples of the current read of <paramref name="source"/> to its column of the mix.
    ''' </summary>
    ''' <param name="framesRead">The frames the source read (<see cref="InputSource.Read"/>)</param>
    ''' <param name="mix">The mix, <paramref name="mixChannels"/> interleaved, from index 0</param>
    ''' <remarks>
    ''' Audio thread; allocates nothing once the modifiers fit the prepared sets. The modifiers add up, each at its own
    ''' delay. A blend in progress goes on from where the last read left it; a delay it moves lies between two frames and
    ''' is read from both, so it glides without skipping or repeating a sample.
    ''' </remarks>
    Friend Sub Write(source As InputSource, framesRead As Integer, mix As Single(), mixChannels As Integer)
        Dim curCoef As ChannelModifierCollection
        Dim isChanged As Boolean
        Dim glideMs As Integer

        SyncLock mCoefLock
            curCoef = mCurrentCoef
            isChanged = mIsCoefChanged
            mIsCoefChanged = False
            glideMs = mGlideMilliseconds
        End SyncLock

        Dim hadOutput = mHasOutput
        mHasOutput = mHasOutput OrElse framesRead > 0

        ' A change blends in from what is heard now; the first samples come up from silence
        If Not hadOutput Then
            mSpareSet.CopyFrom(sSilence)
            StartBlend(curCoef, mBlendFrames)
        ElseIf isChanged Then
            SetBlendedNow(mSpareSet)
            StartBlend(curCoef, GetChangeFrames(glideMs, source.HeldFrames))
        End If

        Dim isAudible = curCoef.Count > 0 OrElse mIsBlending

        If isAudible AndAlso mIsChannelValid AndAlso mDestChannelIndex < mixChannels Then
            WriteFrames(source, framesRead, mix, mixChannels)
        End If

        AdvanceBlend(framesRead)
    End Sub


    ''' <summary>
    ''' The longest delay of the current coefficients, in frames.
    ''' </summary>
    ''' <remarks>Audio thread, when the source ends.</remarks>
    Friend Function GetLongestDelayFrames() As Integer
        Dim coef As ChannelModifierCollection

        SyncLock mCoefLock
            coef = mCurrentCoef
        End SyncLock

        Dim res = 0

        For modIdx = 0 To coef.Count - 1
            res = Math.Max(res, LimitDelay(DeviceInput.DelayToSamples(coef(modIdx).Delay, mRate, mChannels)))
        Next

        Return res \ mChannels
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Write the frames of the read: the sum of the modifiers at their delays, times the fade, added to the mix.
    ''' </summary>
    Private Sub WriteFrames(source As InputSource, framesRead As Integer, mix As Single(), mixChannels As Integer)
        Dim history = source.History
        Dim readFrame = source.ReadFrame
        Dim isFading = source.IsFading
        Dim gains = source.FadeGains

        If Not mIsBlending Then
            PrepareDelays()
        End If

        For frameIdx = 0 To framesRead - 1
            Dim frame = readFrame + frameIdx
            Dim outputSample = 0F

            If Not mIsBlending Then
                For modIdx = 0 To mTargetSet.Count - 1
                    outputSample += ReadDelayed(history, mTargetSet, modIdx, frame - mDelayFrames(modIdx), 1)
                Next
            Else
                ' To not have jumps in volume and panning, a change blends in or glides
                mFrameSet.SetTransition(mFromSet, mTargetSet, CSng(mBlendFrame + frameIdx) / mBlendLength)

                For modIdx = 0 To mFrameSet.Count - 1
                    Dim frames = CDbl(mFrameSet.Delay(modIdx)) * mRate / MillisecondsInSecond
                    Dim whole = Math.Floor(frames)
                    Dim fraction = CSng(frames - whole)

                    If ChannelModifierCollection.IsWholeFrame(frames) Then
                        outputSample += ReadDelayed(
                            history, mFrameSet, modIdx, frame - LimitDelayFrames(CInt(Math.Round(frames))), 1)
                    Else
                        outputSample += ReadDelayed(
                            history, mFrameSet, modIdx, frame - LimitDelayFrames(CInt(whole)), 1 - fraction)
                        outputSample += ReadDelayed(
                            history, mFrameSet, modIdx, frame - LimitDelayFrames(CInt(whole) + 1), fraction)
                    End If
                Next
            End If

            If isFading Then
                outputSample *= gains(frameIdx)
            End If

            ' The mixer clamps the sum, and counts what it clamps
            mix(frameIdx * mixChannels + mDestChannelIndex) += outputSample
        Next
    End Sub


    ''' <summary>
    ''' The source channels of a history frame through a modifier, scaled by <paramref name="share"/>.
    ''' </summary>
    Private Function ReadDelayed(
        history As Single(), coef As CoefficientSet, modIdx As Integer, frame As Integer, share As Single
    ) As Single
        Dim res = 0F
        Dim start = frame * mChannels

        For srcIdx = 0 To mChannels - 1
            Dim volume = coef.Volume(modIdx, srcIdx)

            ' Only silence is left out: a blend passes through the small gains without a step
            If volume = 0 Then Continue For

            res += history(start + srcIdx) * volume
        Next

        Return res * share
    End Function


    ''' <summary>
    ''' The delays of the target's modifiers in frames, for a read without a blend.
    ''' </summary>
    Private Sub PrepareDelays()
        If mDelayFrames.Length < mTargetSet.Count Then
            mDelayFrames = New Integer(mTargetSet.Count - 1) {}
        End If

        For modIdx = 0 To mTargetSet.Count - 1
            Dim samples = DeviceInput.DelayToSamples(mTargetSet.Delay(modIdx), mRate, mChannels)
            mDelayFrames(modIdx) = LimitDelay(samples) \ mChannels
        Next
    End Sub


    ''' <summary>
    ''' Calculate the coefficients for this link.
    ''' </summary>
    ''' <remarks>
    ''' The next read blends from what it plays to them. A muted or disabled output gets no coefficients, so muting blends
    ''' like any other change. Runs on the thread of the change (UI or player thread), concurrently with
    ''' <see cref="Write"/>.
    ''' </remarks>
    Private Sub UpdateCoefficients()
        Dim info = mPlaybackInfo
        Dim link = mAudioLink
        Dim dest = mDestChannel

        ' Detached
        If info Is Nothing OrElse link Is Nothing OrElse dest Is Nothing Then Return

        Dim isSilent = info.IsMuted OrElse Not link.IsEnabled OrElse Not dest.IsEnabled
        Dim newCoef = If(isSilent, sSilence,
            LimitVolume(info.CoefficientGenerator.Generate(dest.Channel), info.Volume).ToWholeFrames(mRate))
        Dim glideMs = info.GlideMilliseconds

        ReportDelayOutOfRange(newCoef, dest)

        SyncLock mCoefLock
            mCurrentCoef = newCoef
            mIsCoefChanged = True
            mGlideMilliseconds = glideMs
        End SyncLock
    End Sub


    ''' <summary>
    ''' The coefficients scaled down to <see cref="mVolumeCeiling"/> when the effective volume they were made for lies
    ''' above it; as they are otherwise.
    ''' </summary>
    ''' <param name="volume">The effective volume the generator baked in (the item's volume through its effects)</param>
    ''' <remarks>
    ''' A plain flat top: a volume curve below the ceiling is untouched, above it holds at the ceiling, and the change
    ''' blends or glides as any other.
    ''' </remarks>
    Private Function LimitVolume(coef As ChannelModifierCollection, volume As Single) As ChannelModifierCollection
        If Not (volume > mVolumeCeiling) Then Return coef

        Return coef.Scale(mVolumeCeiling / volume)
    End Function


    ''' <summary>
    ''' Begin a blend of <paramref name="frames"/> from <see cref="mSpareSet"/> to <paramref name="toCoef"/>; none when it
    ''' has no length.
    ''' </summary>
    ''' <remarks>Audio thread. The spare set becomes the start of the blend.</remarks>
    Private Sub StartBlend(toCoef As ChannelModifierCollection, frames As Integer)
        Dim start = mSpareSet
        mSpareSet = mFromSet
        mFromSet = start

        mIsBlending = frames > 0
        mBlendFrame = 0
        mBlendLength = frames

        If toCoef IsNot mTargetCoef Then
            mTargetSet.CopyFrom(toCoef)
            mTargetCoef = toCoef
        End If
    End Sub


    ''' <summary>
    ''' Put what the output plays now into <paramref name="dest"/>: the target, or the blend in progress where it stands.
    ''' </summary>
    ''' <remarks>Audio thread.</remarks>
    Private Sub SetBlendedNow(dest As CoefficientSet)
        If Not mIsBlending Then
            If mTargetCoef Is Nothing Then
                dest.CopyFrom(sSilence)
            Else
                dest.CopyFrom(mTargetSet)
            End If

            Return
        End If

        dest.SetTransition(mFromSet, mTargetSet, CSng(mBlendFrame) / mBlendLength)
    End Sub


    ''' <summary>
    ''' The length of the blend of a change in frames: the configured blend, or for a glide (an update of a running
    ''' effect) until the next update can be heard.
    ''' </summary>
    ''' <remarks>
    ''' Audio thread. A glide lasts at least what the device holds (<see cref="InputSource.HeldFrames"/>): a device that
    ''' hands back its buffers together reads them back to back, and a shorter glide would hold between the updates (a
    ''' staircase).
    ''' </remarks>
    Private Function GetChangeFrames(glideMs As Integer, heldFrames As Integer) As Integer
        If glideMs <= 0 Then Return mBlendFrames

        Return Math.Max(
            Math.Max(mBlendFrames, DeviceInput.MillisecondsToFrames(DeviceInput.LimitMilliseconds(glideMs), mRate)),
            heldFrames)
    End Function


    ''' <summary>
    ''' Count the frames played of the blend in progress; it ends with its length.
    ''' </summary>
    ''' <remarks>Audio thread.</remarks>
    Private Sub AdvanceBlend(frames As Integer)
        If Not mIsBlending Then Return

        mBlendFrame += frames

        If mBlendFrame >= mBlendLength Then
            mIsBlending = False
        End If
    End Sub


    ''' <summary>
    ''' Tell the operator once when a delay does not fit into the history and is limited.
    ''' </summary>
    Private Sub ReportDelayOutOfRange(coef As ChannelModifierCollection, dest As AudioPhysicalChannel)
        If mIsDelayReported Then Return

        Dim outOfRange = coef.FirstOrDefault(Function(m) m.Delay < 0 OrElse m.Delay > DeviceInput.MaxDelayMilliseconds)
        If outOfRange Is Nothing Then Return

        mIsDelayReported = True
        Logger?.LogAudioError(
            "The delay of {0:0.#} ms on physical channel '{1}' is outside 0 to {2} ms; {3} ms is used.",
            outOfRange.Delay, dest.Description, DeviceInput.MaxDelayMilliseconds,
            Math.Max(0, Math.Min(outOfRange.Delay, DeviceInput.MaxDelayMilliseconds)))
    End Sub


    ''' <summary>
    ''' Limit a delay in samples to what the history holds.
    ''' </summary>
    Private Function LimitDelay(samples As Integer) As Integer
        Return Math.Max(0, Math.Min(samples, mMaxDelaySamples))
    End Function


    ''' <summary>
    ''' Limit a delay in frames to what the history holds.
    ''' </summary>
    Private Function LimitDelayFrames(frames As Integer) As Integer
        Return LimitDelay(frames * mChannels) \ mChannels
    End Function

#End Region

End Class
