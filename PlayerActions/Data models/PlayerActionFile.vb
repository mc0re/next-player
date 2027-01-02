Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.IO
Imports System.Threading
Imports System.Xml.Serialization
Imports AudioChannelLibrary
Imports AudioPlayerLibrary
Imports Common


''' <summary>
''' An action to play audio from a file.
''' </summary>
<Serializable()>
Public Class PlayerActionFile
    Inherits PlayerAction
    Implements IInputFile, ISoundProducer, IPositionRelative

#Region " ISoundProducer.PositionChanged implementation "

    <NonSerialized()>
    Public Event PositionChanged(sender As ISoundProducer) Implements ISoundProducer.PositionChanged

#End Region


#Region " ISoundProducer.EndReached implementation "

    <NonSerialized()>
    Public Event EndReached(sender As ISoundProducer) Implements ISoundProducer.EndReached


    ''' <summary>
    ''' Simulate reaching the end of file.
    ''' </summary>
    Public Sub SimulateEndReached() Implements ISoundProducer.SimulateEndReached
        mPlayer?.Execute(Sub() MediaEndedHandler(Me, Nothing))
    End Sub

#End Region


#Region " ISoundProducer.StartFailed implementation "

    <NonSerialized()>
    Public Event StartFailed(sender As ISoundProducer) Implements ISoundProducer.StartFailed

#End Region


#Region " Persistent properties "

#Region " FileToPlay notifying property "

    Private mFileToPlay As String


    ''' <summary>
    ''' Path to file to be played, relative.
    ''' </summary>
    <IgnoreForReport()>
    Public Property FileToPlay As String
        Get
            Return mFileToPlay
        End Get
        Set(value As String)
            If String.IsNullOrEmpty(value) OrElse mFileToPlay = value Then Return

            mFileToPlay = value
            RaisePropertyChanged(Function() FileToPlay)
            ShortFileName = Path.GetFileName(mFileToPlay)
        End Set
    End Property


#End Region


#Region " FileTimestamp notifying property "

    Private mFileTimestamp As DateTime


    ''' <summary>
    ''' File modified timestamp, to check for updates.
    ''' </summary>
    <IgnoreForReport()>
    Public Property FileTimestamp As DateTime Implements IInputFile.FileTimestamp
        Get
            Return mFileTimestamp
        End Get
        Set(value As DateTime)
            If mFileTimestamp = value Then Return

            mFileTimestamp = value
            RaisePropertyChanged(Function() FileTimestamp)
        End Set
    End Property


#End Region


#Region " TruePeak notifying property "

    Private mTruePeak As Single?


    ''' <summary>
    ''' The true peak of the file (<see cref="TruePeakMeter"/>, linear); Nothing while it is not measured.
    ''' </summary>
    ''' <remarks>
    ''' Saved like the duration: it holds while the file's last write time equals <see cref="FileTimestamp"/>, otherwise
    ''' <see cref="AfterLoad"/> drops it and the file is measured again. Set on the thread that loaded the action.
    ''' </remarks>
    <IgnoreForReport()>
    Public Property TruePeak As Single?
        Get
            Return mTruePeak
        End Get
        Set(value As Single?)
            If Nullable.Equals(mTruePeak, value) Then Return

            mTruePeak = value
            RaisePropertyChanged(Function() TruePeak)
        End Set
    End Property


    ''' <summary>
    ''' Whether the file gets <see cref="TruePeak"/> (the serializer asks): only a measured one.
    ''' </summary>
    <EditorBrowsable(EditorBrowsableState.Never)>
    Public Function ShouldSerializeTruePeak() As Boolean
        Return mTruePeak.HasValue
    End Function

#End Region


#Region " Channel notifying property "

    Private mChannel As Integer = 1


    <XmlIgnore>
    <IgnoreForReport()>
    Public Property Channel As Integer
        Get
            Return mChannel
        End Get
        Set(value As Integer)
            If mChannel = value Then Return

            mChannel = value
            SetEffectivePlayerParameters()
            RaisePropertyChanged(Function() Channel)
        End Set
    End Property

#End Region


#Region " IsMuted notifying property "

    Private mIsMuted As Boolean = False


    ''' <summary>
    ''' Whether the sound is muted.
    ''' </summary>
    Public Property IsMuted As Boolean Implements ISoundProducer.IsMuted
        Get
            Return mIsMuted
        End Get
        Set(value As Boolean)
            If mIsMuted = value Then Return

            mIsMuted = value
            SetEffectivePlayerParameters()
            RaisePropertyChanged(Function() IsMuted)
        End Set
    End Property

#End Region


#Region " Volume notifying property "

    Private mVolume As Single = 1


    ''' <summary>
    ''' Volume (0-1).
    ''' </summary>
    Public Property Volume As Single Implements IVolumeController.Volume
        Get
            Return mVolume
        End Get
        Set(value As Single)
            If mVolume = value Then Return

            mVolume = value
            RaisePropertyChanged(Function() Volume)

            SetEffectiveVolume(Nothing, value)
        End Set
    End Property

#End Region


#Region " SoundPositionMode notifying property "

    Private mSoundPositionModes As SoundPositionModes = SoundPositionModes.FixedToChannels


    Public Property SoundPositionMode As SoundPositionModes
        Get
            Return mSoundPositionModes
        End Get
        Set(value As SoundPositionModes)
            If mSoundPositionModes = value Then Return

            mSoundPositionModes = value
            RaisePropertyChanged(Function() SoundPositionMode)

            ' An effective position of the other mode means nothing here
            mEffectivePosition = Nothing
            RaisePropertyChanged(Function() PositionMode)
            RaisePropertyChanged(Function() EffectivePosition)

            SetEffectivePlayerParameters()
        End Set
    End Property

#End Region


#Region " Balance notifying property "

    Private mBalance As Double = 0


    ''' <summary>
    ''' Stereo balance (-1 .. 1).
    ''' </summary>
    ''' <remarks>Only has effect when <see cref="SoundPositionMode"/> is False.</remarks>
    Public Property Balance As Double Implements ISoundProducer.Balance
        Get
            Return mBalance
        End Get
        Set(value As Double)
            Dim config = InterfaceMapper.GetImplementation(Of IVolumeConfiguration)()
            If Math.Abs(mBalance - value) < config.BalancePrecision Then Return

            mBalance = value
            RaisePropertyChanged(Function() Balance)
            RaisePropertyChanged(Function() EffectivePosition)

            SetEffectivePlayerParameters()
        End Set
    End Property

#End Region


#Region " X notifying property "

    Private mX As Single


    ''' <summary>
    ''' X-location of the simulated playback
    ''' (in percent, 0 is center, -1 is left wall, 1 is right wall).
    ''' </summary>
    Public Property X As Single Implements IPositionRelative.X
        Get
            Return mX
        End Get
        Set(value As Single)
            If IsEqual(mX, value) Then Return

            mX = value
            RaisePropertyChanged(Function() X)
            RaisePropertyChanged(Function() EffectivePosition)

            SetEffectivePlayerParameters()
        End Set
    End Property

#End Region


#Region " Y notifying property "

    Private mY As Single


    ''' <summary>
    ''' Y-location of the simulated playback
    ''' (in percent, 0 is center, -1 is back wall, +1 is front wall).
    ''' </summary>
    Public Property Y As Single Implements IPositionRelative.Y
        Get
            Return mY
        End Get
        Set(value As Single)
            If IsEqual(mY, value) Then Return

            mY = value
            RaisePropertyChanged(Function() Y)
            RaisePropertyChanged(Function() EffectivePosition)

            SetEffectivePlayerParameters()
        End Set
    End Property

#End Region


#Region " Z notifying property "

    Private mZ As Single


    ''' <summary>
    ''' Z-location of the simulated playback
    ''' (in percent, 0 is center, -1 is floor, +1 is ceiling).
    ''' </summary>
    Public Property Z As Single Implements IPositionRelative.Z
        Get
            Return mZ
        End Get
        Set(value As Single)
            If IsEqual(mZ, value) Then Return

            mZ = value
            RaisePropertyChanged(Function() Z)
            RaisePropertyChanged(Function() EffectivePosition)

            SetEffectivePlayerParameters()
        End Set
    End Property

#End Region


#Region " StartPosition notifying property "

    Private mStartPosition As TimeSpan


    ''' <summary>
    ''' From which position the playback should start.
    ''' </summary>
    <XmlIgnore()>
    Public Property StartPosition As TimeSpan
        Get
            Return mStartPosition
        End Get
        Set(value As TimeSpan)
            If mStartPosition = value Then Return
            mStartPosition = value
            RaisePropertyChanged(Function() StartPosition)
            RaisePropertyChanged(Function() StartPositionMilliseconds)
            RaisePropertyChanged(Function() StartPositionReadOnly)
            RaisePropertyChanged(Function() IsPlayFromPositionUsable)

            ' A length follows the start position
            If mHasStop AndAlso StopKind = StopPositionKinds.Length Then
                RaiseStopPointChanged()
            End If
        End Set
    End Property


    ''' <summary>
    ''' From which position the playback should start.
    ''' </summary>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public Overrides ReadOnly Property StartPositionReadOnly As TimeSpan
        Get
            Return StartPosition
        End Get
    End Property


    ''' <summary>
    ''' Serializable StartPosition.
    ''' </summary>
    ''' <remarks>To work around inability to serialize TimeSpan.</remarks>
    <XmlElement(NameOf(StartPosition))>
    <IgnoreForReport()>
    Public Property StartPositionMilliseconds As Double
        Get
            Return StartPosition.TotalMilliseconds()
        End Get
        Set(value As Double)
            StartPosition = TimeSpan.FromMilliseconds(value)
        End Set
    End Property

#End Region


#Region " StopKind notifying property "

    ''' <summary>
    ''' How the stop is counted; Nothing while no kind was chosen (<see cref="StopKind"/> tells the one that applies).
    ''' </summary>
    Private mStopKind As StopPositionKinds?


    ''' <summary>
    ''' How the stop is counted. Without a chosen kind a stop is counted from the end (a file of an older player) and a
    ''' stop set anew is a length.
    ''' </summary>
    ''' <remarks>
    ''' A change keeps the stop point where it is and converts <see cref="StopValue"/>. While the duration is not known a
    ''' change from or to <see cref="StopPositionKinds.FromEnd"/> keeps the number.
    ''' </remarks>
    <XmlIgnore, SerializedAs>
    <IgnoreForReport()>
    Public Property StopKind As StopPositionKinds
        Get
            Return If(mStopKind, If(mHasStop, StopPositionKinds.FromEnd, StopPositionKinds.Length))
        End Get
        Set(value As StopPositionKinds)
            If mStopKind.HasValue AndAlso mStopKind.Value = value Then Return

            SetStop(value, If(mHasStop, ConvertStop(value), TimeSpan.Zero), mHasStop)
        End Set
    End Property

#End Region


#Region " StopValue notifying property "

    ''' <summary>
    ''' The stop in its kind; kept when the duration or the start position changes.
    ''' </summary>
    Private mStopValue As TimeSpan


    ''' <summary>
    ''' The stop in its kind (<see cref="StopKind"/>): where the playback stops, how long it plays from the start
    ''' position, or how much is cut off the end; zero without a stop. Zero or less removes the stop.
    ''' </summary>
    ''' <remarks>Setting it chooses the kind that applies (<see cref="StopKind"/>).</remarks>
    <XmlIgnore, SerializedAs>
    <IgnoreForReport()>
    Public Property StopValue As TimeSpan
        Get
            Return If(mHasStop, mStopValue, TimeSpan.Zero)
        End Get
        Set(value As TimeSpan)
            Dim isSet = value > TimeSpan.Zero
            SetStop(StopKind, If(isSet, value, TimeSpan.Zero), isSet)
        End Set
    End Property

#End Region


#Region " HasStop read-only notifying property "

    Private mHasStop As Boolean


    ''' <summary>
    ''' Whether the file has a stop. A length that reaches past the end of the file is still a stop, though the file
    ''' plays to its end.
    ''' </summary>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public ReadOnly Property HasStop As Boolean
        Get
            Return mHasStop
        End Get
    End Property

#End Region


#Region " StopPosition notifying property "

    ''' <summary>
    ''' Kind, value and "is set" of the stop change together: the player thread reads them while the UI thread may
    ''' change them.
    ''' </summary>
    Private ReadOnly mStopLock As New Object()


    ''' <summary>
    ''' Where the playback stops, counted from the end of the file towards the beginning; zero when it plays to the end.
    ''' </summary>
    ''' <remarks>
    ''' Computed from the stop in its kind, the duration and the start position: every reader goes through it (also the
    ''' player thread, <see cref="UpdatePlayPosition"/>). A stop counted from the start is zero while the duration is not
    ''' known and when it lies at or beyond the end; a stop at or before the start position ends the file at once.
    ''' Setting it places the stop at that point in the current kind (the stop line on the waveform); zero removes the
    ''' stop. Without a duration the point is kept from the end.
    ''' </remarks>
    <XmlIgnore()>
    Public Property StopPosition As TimeSpan
        Get
            Dim kind As StopPositionKinds
            Dim value As TimeSpan
            Dim isSet As Boolean

            SyncLock mStopLock
                kind = StopKind
                value = mStopValue
                isSet = mHasStop
            End SyncLock

            If kind = StopPositionKinds.FromEnd Then Return value

            Dim fileLength = Duration
            If Not isSet OrElse fileLength <= TimeSpan.Zero Then Return TimeSpan.Zero

            Dim cut = fileLength - If(kind = StopPositionKinds.Length, StartPosition + value, value)
            Return If(cut > TimeSpan.Zero, cut, TimeSpan.Zero)
        End Get
        Set(value As TimeSpan)
            If value = StopPosition Then Return

            If value <= TimeSpan.Zero Then
                SetStop(StopKind, TimeSpan.Zero, False)
                Return
            End If

            Dim kind = StopKind

            If Duration <= TimeSpan.Zero Then
                kind = StopPositionKinds.FromEnd
            End If

            SetStop(kind, ToKind(Duration - value, kind), True)
        End Set
    End Property


    ''' <summary>
    ''' Where the playback stops, counted from the end (<see cref="StopPosition"/>).
    ''' </summary>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public Overrides ReadOnly Property StopPositionReadOnly As TimeSpan
        Get
            Return StopPosition
        End Get
    End Property


    ''' <summary>
    ''' Serializable StopPosition: the stop counted from the end, also for a stop of another kind, so that an older
    ''' player stops at the same place.
    ''' </summary>
    ''' <remarks>
    ''' To work around inability to serialize TimeSpan. A stop of another kind is saved in its own element as well, and
    ''' this value does not change it when the file is read (in any order).
    ''' </remarks>
    <XmlElement(NameOf(StopPosition))>
    <IgnoreForReport()>
    Public Property StopPositionMilliseconds As Double
        Get
            Return StopPosition.TotalMilliseconds()
        End Get
        Set(value As Double)
            If mStopKind.HasValue AndAlso mStopKind.Value <> StopPositionKinds.FromEnd Then Return

            Dim cut = TimeSpan.FromMilliseconds(value)
            SetStop(mStopKind, cut, cut <> TimeSpan.Zero)
        End Set
    End Property


    ''' <summary>
    ''' Serializable stop counted from the start [ms]; Nothing unless the file has a stop of that kind.
    ''' </summary>
    <XmlElement("StopFromStart")>
    <IgnoreForReport()>
    Public Property StopFromStartMilliseconds As Double?
        Get
            Return GetSavedStop(StopPositionKinds.FromStart)
        End Get
        Set(value As Double?)
            If Not value.HasValue Then Return

            SetStop(StopPositionKinds.FromStart, TimeSpan.FromMilliseconds(Math.Max(0, value.Value)), True)
        End Set
    End Property


    ''' <summary>
    ''' Whether the file gets <see cref="StopFromStartMilliseconds"/> (the serializer asks).
    ''' </summary>
    <EditorBrowsable(EditorBrowsableState.Never)>
    Public Function ShouldSerializeStopFromStartMilliseconds() As Boolean
        Return StopFromStartMilliseconds.HasValue
    End Function


    ''' <summary>
    ''' Serializable stop as a length from the start position [ms]; Nothing unless the file has a stop of that kind.
    ''' </summary>
    <XmlElement("StopLength")>
    <IgnoreForReport()>
    Public Property StopLengthMilliseconds As Double?
        Get
            Return GetSavedStop(StopPositionKinds.Length)
        End Get
        Set(value As Double?)
            If Not value.HasValue Then Return

            SetStop(StopPositionKinds.Length, TimeSpan.FromMilliseconds(Math.Max(0, value.Value)), True)
        End Set
    End Property


    ''' <summary>
    ''' Whether the file gets <see cref="StopLengthMilliseconds"/> (the serializer asks).
    ''' </summary>
    <EditorBrowsable(EditorBrowsableState.Never)>
    Public Function ShouldSerializeStopLengthMilliseconds() As Boolean
        Return StopLengthMilliseconds.HasValue
    End Function

#End Region

#End Region


#Region " Non-persistent properties "

#Region " EffectiveVolume notifying property "

    Private mEffectiveVolume As Double = 1


    ''' <summary>
    ''' Effective volume (0-1), used for volume animation.
    ''' </summary>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public ReadOnly Property EffectiveVolume As Double Implements ISoundProducer.EffectiveVolume
        Get
            ' The effects in the list and the generated ones (cross-fade)
            Return If(Effects.Count > 0 OrElse GeneratedEffects.Count > 0, mEffectiveVolume, mVolume)
        End Get
    End Property


    ''' <inheritdoc/>
    ''' <remarks>
    ''' The saved volume: the file composes the chain of its volume effects itself (<see cref="SetEffectiveVolume"/>),
    ''' so the value an effect of the chain derives from this is not used.
    ''' </remarks>
    Public Function GetEffectiveVolume() As Double Implements ISoundProducer.GetEffectiveVolume
        Return mVolume
    End Function


    ''' <inheritdoc/>
    ''' <remarks>
    ''' The chain is composed here, from the saved volume, through the playing volume effects in their order: the
    ''' file's own effects in list order, then the generated fades (cross-fade), which act on top. Each takes the
    ''' result of the one before it, whatever order the effects of a tick report in. The result is effectuated (device
    ''' and <see cref="EffectiveVolume"/>) when the last playing effect of the chain reports, or when an effect that
    ''' no longer plays reports (a stop); an intermediate value is never seen. A value from an effect outside the chain
    ''' is taken as it is. Runs on the tick's thread, or on the UI thread when an effect starts or stops.
    ''' </remarks>
    Public Sub SetEffectiveVolume(sender As ISoundAutomation, newVolume As Double) Implements ISoundProducer.SetEffectiveVolume
        Dim members = Effects.ToList().Concat(GeneratedEffects).OfType(Of PlayerActionEffect)().ToList()
        Dim chain = members.Where(Function(ef) ef.IsPlaying).ToList()

        If sender IsNot Nothing AndAlso members.Any(Function(ef) ef Is sender) Then
            ' A playing effect that is not the last one waits for it
            If chain.Any(Function(ef) ef Is sender) AndAlso chain.Last() IsNot sender Then Return

            newVolume = chain.Aggregate(CDbl(mVolume), Function(previous, ef) ef.ChainVolume(previous, mVolume))
        End If

        mEffectiveVolume = newVolume
        SetEffectivePlayerParameters(sender IsNot Nothing)
        RaisePropertyChanged(Function() EffectiveVolume)
    End Sub

#End Region


#Region " EffectivePosition notifying property "

    Private mEffectivePosition As SoundPosition?


    ''' <summary>
    ''' Where the panning effects put the sound; the own position when none does.
    ''' </summary>
    ''' <remarks>Not limited: stacked offsets may pass -1..1 (the output limits the balance).</remarks>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public ReadOnly Property EffectivePosition As SoundPosition Implements ISoundProducer.EffectivePosition
        Get
            Return mEffectivePosition.GetValueOrDefault(OwnPosition)
        End Get
    End Property


    ''' <summary>
    ''' What a panning effect moves: the coordinates in 3D mode, the balance when panned, nothing when fixed to
    ''' channels.
    ''' </summary>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public ReadOnly Property PositionMode As PositionAutomationModes? Implements ISoundProducer.PositionMode
        Get
            Select Case SoundPositionMode
                Case SoundPositionModes.Coordinates
                    Return PositionAutomationModes.Coordinates

                Case SoundPositionModes.Panning
                    Return PositionAutomationModes.Balance

                Case Else
                    Return Nothing
            End Select
        End Get
    End Property


    ''' <summary>
    ''' The saved position: the coordinates in 3D mode, the balance when panned, the centre when fixed to channels
    ''' (which no panning effect moves).
    ''' </summary>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public ReadOnly Property OwnPosition As SoundPosition Implements ISoundProducer.OwnPosition
        Get
            Select Case SoundPositionMode
                Case SoundPositionModes.Coordinates
                    Return New SoundPosition(X, Y, Z)

                Case SoundPositionModes.Panning
                    Return New SoundPosition(Balance)

                Case Else
                    Return New SoundPosition(0)
            End Select
        End Get
    End Property


    ''' <inheritdoc/>
    ''' <remarks>
    ''' The own position: the file composes the chain of its panning effects itself
    ''' (<see cref="SetEffectivePosition"/>), so the value an effect of the chain derives from this is not used.
    ''' </remarks>
    Public Function GetEffectivePosition() As SoundPosition Implements ISoundProducer.GetEffectivePosition
        Return OwnPosition
    End Function


    ''' <inheritdoc/>
    ''' <remarks>
    ''' As the volume chain (<see cref="SetEffectiveVolume"/>): composed here from the own position through the
    ''' playing panning effects of the file's mode in list order, effectuated when the last of them reports or one that
    ''' is not in the chain reports (a stop, another mode, no longer the file's effect). Without a playing effect the
    ''' file returns to its own position. A value from another kind of effect is taken as it is. Runs on the tick's
    ''' thread, or on the UI thread when an effect starts, stops or changes its mode.
    ''' </remarks>
    Public Sub SetEffectivePosition(sender As ISoundAutomation, position As SoundPosition?) Implements ISoundProducer.SetEffectivePosition
        Dim chain = GetPanningChain()

        If TypeOf sender Is PlayerActionPanningAutomation Then
            ' A playing effect that is not the last one waits for it
            If chain.Any(Function(ef) ef Is sender) AndAlso chain.Last() IsNot sender Then Return

            position = ComposePosition(chain)
        End If

        mEffectivePosition = position
        SetEffectivePlayerParameters(sender IsNot Nothing)
        RaisePropertyChanged(Function() EffectivePosition)
    End Sub


    ''' <summary>
    ''' The playing panning effects of the file's mode, in list order.
    ''' </summary>
    Private Function GetPanningChain() As List(Of PlayerActionPanningAutomation)
        Return Effects.ToList().
               OfType(Of PlayerActionPanningAutomation)().
               Where(Function(ef) ef.IsPlaying AndAlso
                                  Nullable.Equals(Of PositionAutomationModes)(ef.PositionMode, PositionMode)).
               ToList()
    End Function


    ''' <summary>
    ''' The position the chain makes of the own position; Nothing (the own position) without a playing effect.
    ''' </summary>
    Private Function ComposePosition(chain As List(Of PlayerActionPanningAutomation)) As SoundPosition?
        If Not chain.Any() Then Return Nothing

        Dim own = OwnPosition

        Return chain.Aggregate(own, Function(previous, ef) ef.ChainPosition(previous, own))
    End Function

#End Region


#Region " Effects notifying property "

    Private WithEvents mEffects As New ObservableCollection(Of ISoundAutomation)()


    ''' <remarks>
    ''' Set replaces the list as a whole: the playback worker, which reads it in a tick, sees the old list or the new
    ''' one, never one cleared and half refilled. A panning effect that leaves the list no longer moves the file: the
    ''' position is composed again from the effects that stay.
    ''' </remarks>
    <XmlIgnore()>
    Public Property Effects As IList(Of ISoundAutomation) Implements ISoundProducer.Effects
        Get
            Return mEffects
        End Get
        Set(value As IList(Of ISoundAutomation))
            Dim previous = mEffects.ToList()
            mEffects = New ObservableCollection(Of ISoundAutomation)(If(value, New List(Of ISoundAutomation)()))

            Dim leaving = previous.OfType(Of PlayerActionPanningAutomation)().
                          FirstOrDefault(Function(ef) Not mEffects.Any(Function(kept) kept Is ef))

            If mEffectivePosition.HasValue AndAlso leaving IsNot Nothing Then
                SetEffectivePosition(leaving, Nothing)
            End If

            RaisePropertyChanged(Function() Effects)
        End Set
    End Property


    Private Sub EffectsChangedHandler() Handles mEffects.CollectionChanged
        RaisePropertyChanged(Function() Effects)
    End Sub

#End Region


    ''' <inheritdoc/>
    <XmlIgnore()>
    Public Property GeneratedEffects As IReadOnlyList(Of ISoundAutomation) =
        New List(Of ISoundAutomation)() Implements ISoundProducer.GeneratedEffects


#Region " LastRootPath property "

    <XmlIgnore>
    Public Property LastRootPath As String Implements IInputFile.LastRootPath

#End Region


#Region " ShortFileName read-only notifying non-persistent property  "

    Private mShortFileName As String


    ''' <summary>
    ''' Get user-friendly name of the file.
    ''' </summary>
    <XmlIgnore()>
    Public Property ShortFileName As String
        Get
            Return mShortFileName
        End Get
        Set(value As String)
            If mShortFileName = value Then Return

            mShortFileName = value
            RaisePropertyChanged(Function() ShortFileName)
        End Set
    End Property

#End Region


#Region " AbsFileToPlay notifying non-persistent property "

    Private mAbsFileToPlay As String


    ''' <summary>
    ''' Path to file to be played, absolute.
    ''' Not serialized.
    ''' Notifying for XAML sake.
    ''' </summary>
    <XmlIgnore()>
    Public Property AbsFileToPlay As String
        Get
            Return mAbsFileToPlay
        End Get
        Set(value As String)
            If value = mAbsFileToPlay Then Return

            mAbsFileToPlay = value
            RaisePropertyChanged(Function() AbsFileToPlay)
        End Set
    End Property


    <XmlIgnore()>
    <IgnoreForReport()>
    Public ReadOnly Property AbsFileToPlayReadOnly As String Implements IInputFile.FileName
        Get
            Return AbsFileToPlay
        End Get
    End Property

#End Region


#Region " IsLoadingFailed non-persistent notifying property "

    Private mIsLoadingFailed As Boolean


    <XmlIgnore()>
    <Description("Whether there was a problem loading the file")>
    Public Property IsLoadingFailed As Boolean Implements IInputFile.IsLoadingFailed
        Get
            Return mIsLoadingFailed
        End Get
        Set(value As Boolean)
            If mIsLoadingFailed = value Then Return
            mIsLoadingFailed = value
            RaisePropertyChanged(Function() IsLoadingFailed)
            RaisePropertyChanged(Function() CanSetPlayFromPosition)
            RaisePropertyChanged(Function() IsPlayFromPositionUsable)
        End Set
    End Property

#End Region


#Region " FileSampleRate and FileChannelCount read-only notifying properties "

    Private mFileSampleRate As Integer


    Private mFileChannelCount As Integer


    ''' <summary>
    ''' The file whose format <see cref="FileSampleRate"/> and <see cref="FileChannelCount"/> tell; Nothing when none.
    ''' </summary>
    Private mFormatFileName As String


    ''' <summary>
    ''' The sample rate of the file (Hz); 0 while it is not known (being read, or the file cannot be read).
    ''' </summary>
    ''' <remarks>
    ''' Not saved: read from the file in the background after every <see cref="AfterLoad"/>; changes on the thread that
    ''' loaded the action (the UI thread).
    ''' </remarks>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public ReadOnly Property FileSampleRate As Integer
        Get
            Return mFileSampleRate
        End Get
    End Property


    ''' <summary>
    ''' The number of channels of the file; 0 while it is not known.
    ''' </summary>
    ''' <remarks>As <see cref="FileSampleRate"/>.</remarks>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public ReadOnly Property FileChannelCount As Integer
        Get
            Return mFileChannelCount
        End Get
    End Property


    ''' <summary>
    ''' Take the format read from the file; a format of a file the action no longer plays is dropped.
    ''' </summary>
    ''' <param name="fileName">The file it was read from</param>
    ''' <param name="format">Nothing: not known</param>
    ''' <remarks>The thread that loaded the action.</remarks>
    Friend Sub SetFileFormat(fileName As String, format As AudioFileFormat)
        If Not String.Equals(fileName, AbsFileToPlay, StringComparison.OrdinalIgnoreCase) Then Return

        mFormatFileName = fileName
        SetFormatValues(If(format?.SampleRate, 0), If(format?.Channels, 0))
    End Sub


    ''' <summary>
    ''' Set both values and raise their changes.
    ''' </summary>
    Private Sub SetFormatValues(sampleRate As Integer, channelCount As Integer)
        If mFileSampleRate <> sampleRate Then
            mFileSampleRate = sampleRate
            RaisePropertyChanged(Function() FileSampleRate)
        End If

        If mFileChannelCount <> channelCount Then
            mFileChannelCount = channelCount
            RaisePropertyChanged(Function() FileChannelCount)
        End If
    End Sub

#End Region


#Region " ResampledVolumeCeiling read-only notifying property "

    Private mResampledVolumeCeiling As Single?


    ''' <summary>
    ''' The volume the file is held at or below on a device that resamples it, when "Keep resampled files below clipping"
    ''' is on; Nothing while its true peak is not measured, and when the ceiling is not below full volume.
    ''' </summary>
    ''' <remarks>
    ''' Not saved: follows <see cref="TruePeak"/>, saved or measured in the background after <see cref="AfterLoad"/>
    ''' (<see cref="TruePeakCache"/>, kept for the process); changes on the thread that loaded the action (the UI thread).
    ''' </remarks>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public ReadOnly Property ResampledVolumeCeiling As Single?
        Get
            Return mResampledVolumeCeiling
        End Get
    End Property


    ''' <summary>
    ''' Ask for the true peak of the file and take it now if it is known, or when its measurement has ended.
    ''' </summary>
    ''' <param name="timestamp">The file's last write time</param>
    Private Sub RequestTruePeak(timestamp As Date)
        Dim fileName = AbsFileToPlay
        Dim context = SynchronizationContext.Current

        TruePeakCache.Default.Request(
            fileName, timestamp,
            Sub()
                InterfaceMapper.GetImplementation(Of Serilog.ILogger)(True)?.Debug("True peak measurement of '{File}' ended", fileName)

                If context Is Nothing Then
                    TakeTruePeak(fileName)
                Else
                    context.Post(Sub(state) TakeTruePeak(fileName), Nothing)
                End If
            End Sub)

        TakeTruePeak(fileName)
    End Sub


    ''' <summary>
    ''' Set <see cref="TruePeak"/> and <see cref="ResampledVolumeCeiling"/> from the measured peak of the file; a file
    ''' the action no longer plays is ignored.
    ''' </summary>
    Private Sub TakeTruePeak(fileName As String)
        If Not String.Equals(fileName, AbsFileToPlay, StringComparison.OrdinalIgnoreCase) Then Return

        Dim peak As Single
        Dim ceiling As Single? = Nothing

        If TruePeakCache.Default.TryGetPeak(fileName, peak) Then
            TruePeak = peak
            Dim value = DeviceInput.GetResampledCeiling(peak)
            If value < 1 Then ceiling = value
        End If

        SetResampledVolumeCeiling(ceiling)
    End Sub


    Private Sub SetResampledVolumeCeiling(value As Single?)
        If Nullable.Equals(mResampledVolumeCeiling, value) Then Return

        mResampledVolumeCeiling = value
        RaisePropertyChanged(Function() ResampledVolumeCeiling)
    End Sub

#End Region


#Region " CanSetPlayFromPosition read-only notifying property "

    ''' <summary>
    ''' Whether the file can play, so a "play from here" mark can be set and used: it was found and loaded,
    ''' and its duration is known.
    ''' </summary>
    ''' <remarks>A missing file is known by <see cref="IsLoadingFailed"/>, set when it is loaded or started.</remarks>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public ReadOnly Property CanSetPlayFromPosition As Boolean
        Get
            Return Not IsLoadingFailed AndAlso HasDuration AndAlso Duration > TimeSpan.Zero
        End Get
    End Property

#End Region


#Region " PlayFromPosition notifying property "

    Private mPlayFromPosition As TimeSpan?


    ''' <summary>
    ''' The "play from here" mark: where a start by the operator begins; Nothing when there is no mark.
    ''' </summary>
    ''' <remarks>
    ''' A rehearsal aid: not saved, not copied, does not make the playlist modified.
    ''' </remarks>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public Property PlayFromPosition As TimeSpan?
        Get
            Return mPlayFromPosition
        End Get
        Set(value As TimeSpan?)
            If Nullable.Equals(mPlayFromPosition, value) Then Return

            mPlayFromPosition = value
            RaisePropertyChanged(Function() PlayFromPosition)
            RaisePropertyChanged(Function() HasPlayFromPosition)
            RaisePropertyChanged(Function() IsPlayFromPositionUsable)
        End Set
    End Property

#End Region


#Region " HasPlayFromPosition read-only property "

    ''' <summary>
    ''' Whether the action has a "play from here" mark.
    ''' </summary>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public Overrides ReadOnly Property HasPlayFromPosition As Boolean
        Get
            Return mPlayFromPosition.HasValue
        End Get
    End Property

#End Region


#Region " IsPlayFromPositionUsable read-only property "

    ''' <summary>
    ''' Whether a manual start uses the mark: it lies in the played part, from the start position to the duration
    ''' minus the stop position.
    ''' </summary>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public ReadOnly Property IsPlayFromPositionUsable As Boolean
        Get
            Return IsInPlayedPart(mPlayFromPosition)
        End Get
    End Property

#End Region


#Region " UsablePlayFromPosition read-only property "

    ''' <inheritdoc/>
    ''' <remarks>Read by the playback library on a pool thread.</remarks>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public ReadOnly Property UsablePlayFromPosition As TimeSpan? Implements ISoundProducer.UsablePlayFromPosition
        Get
            Dim mark = mPlayFromPosition
            Return If(IsInPlayedPart(mark), mark, Nothing)
        End Get
    End Property

#End Region


#Region " MessageLog property "

    Private mMessageLog As IMessageLog


    Private ReadOnly Property MessageLog As IMessageLog
        Get
            If mMessageLog Is Nothing Then
                mMessageLog = InterfaceMapper.GetImplementation(Of IMessageLog)()
            End If

            Return mMessageLog
        End Get
    End Property

#End Region

#End Region


#Region " Player field and PlayPosition methods "

    Private mPlayer As IAudioPlayer


    Private mPlaylistAudioConfig As IAudioChannelStorage


    ''' <summary>
    ''' Whether a start is prepared and not yet started: the player is still opening the file and is not where the
    ''' start begins, so its position is not read.
    ''' </summary>
    ''' <remarks>Written on the UI thread, read on the player thread (<see cref="UpdatePlayPosition"/>).</remarks>
    Private mIsStartPending As Boolean


    ''' <summary>
    ''' Whether the player is opening the file for a start: its thread is busy with the device, a read would wait.
    ''' </summary>
    ''' <remarks>Set on the UI thread, cleared on the player thread when the file has opened or failed.</remarks>
    Private mIsOpening As Boolean


    ''' <summary>
    ''' Override it to update the playback position from inside the action.
    ''' Use SetPlayPosition(...) to set the value and raise the PropertyChanged.
    ''' </summary>
    ''' <returns>
    ''' The position read from the player, on its thread; while a start is prepared or the file opens, the position the
    ''' start begins at; Nothing without a player (not started, ended, stopped) or once it has ended meanwhile
    ''' </returns>
    ''' <remarks>
    ''' Runs on a pool thread (the tick) while the UI and the player thread may clear <see cref="mPlayer"/>:
    ''' the player is read once. Between a prepared start and the start the player is not read: it is not yet at the
    ''' start position. While it opens the file the tick does not wait for it.
    ''' </remarks>
    Public Overrides Function UpdatePlayPosition() As TimeSpan?
        Dim player = mPlayer
        If player Is Nothing Then Return Nothing
        If Volatile.Read(mIsStartPending) OrElse Volatile.Read(mIsOpening) Then Return PlayPosition

        Dim position As TimeSpan? = Nothing

        player.Execute(
            Sub()
                If mPlayer IsNot player OrElse Volatile.Read(mIsStartPending) Then Return
                position = player.Position
                SetPlayPosition(position.Value)
                Dim cut = StopPosition
                If cut > TimeSpan.Zero AndAlso position.Value >= Duration - cut Then StopPlayer(False)
            End Sub)

        Return position
    End Function


    Protected Overrides Sub OnPlayPositionChanged()
        If mPlayer Is Nothing Then Return

        mPlayer.Execute(Sub() If mPlayer IsNot Nothing Then mPlayer.Position = PlayPosition)
        RaiseEvent PositionChanged(Me)
    End Sub

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Empty constructor for serialization.
    ''' </summary>
    Public Sub New()
        ' Do nothing
    End Sub


    ''' <summary>
    ''' Set all defaults.
    ''' </summary>
    Public Sub New(fileName As String)
        FileToPlay = fileName
        ' ShortFileName set by FileToPlay setter
        Name = Path.GetFileNameWithoutExtension(ShortFileName)
        DelayType = DelayTypes.Manual
        SoundPositionMode = SoundPositionModes.Panning
        mStopKind = StopPositionKinds.Length
    End Sub

#End Region


#Region " Load / save operations preparations "

    ''' <summary>
    ''' Set AbsFileToPlay to absolute, according to the load path.
    ''' Check modification date.
    ''' </summary>
    ''' <remarks>
    ''' A file whose place does not answer (<see cref="FileTimestampCheck"/>) is shown as failed and told; its saved
    ''' timestamp, duration, true peak and format stay, and nothing else reads it now. Without a root path (a file just
    ''' chosen: added, dropped, replaced) its place is asked again. A saved true peak of the unchanged file goes to the
    ''' <see cref="TruePeakCache"/> and is not measured again.
    ''' </remarks>
    Public Sub AfterLoad(rootPath As String) Implements IInputFile.AfterLoad
        ' Get the timestamp for non-existing file (not Date.MinValue)
        Static noDate As Date = File.GetLastWriteTime(Path.GetRandomFileName())

        If String.IsNullOrEmpty(rootPath) Then
            FileTimestampCheck.Default.Forget(FileToPlay)
        End If

        Dim lastDate As Date
        Dim isReachable As Boolean
        AbsFileToPlay = FileUtility.RelPathToAbsolute(FileToPlay, rootPath, lastDate, isReachable)
        LastRootPath = rootPath

        ' The format of another file is not this one's
        If Not String.Equals(mFormatFileName, AbsFileToPlay, StringComparison.OrdinalIgnoreCase) Then
            mFormatFileName = Nothing
            SetFormatValues(0, 0)
            SetResampledVolumeCeiling(Nothing)
        End If

        If Not isReachable Then
            IsLoadingFailed = True
            ReportUnreachableFile()
            Return
        End If

        Dim isSameFile = lastDate = FileTimestamp AndAlso lastDate <> noDate

        If lastDate <> FileTimestamp OrElse lastDate = noDate OrElse Duration = TimeSpan.Zero OrElse IsLoadingFailed Then
            DurationLibrary.GetDuration(Me)
            FileTimestamp = lastDate
        End If

        AudioFileFormatProbe.Request(Me)

        ' A saved peak holds for the content it was measured on
        If Not isSameFile Then
            TruePeak = Nothing
        End If

        ' Before the first start, so a resampled file can be kept below clipping
        If lastDate = noDate Then
            SetResampledVolumeCeiling(Nothing)
        Else
            If TruePeak.HasValue Then
                TruePeakCache.Default.Store(AbsFileToPlay, lastDate, TruePeak.Value)
            End If

            RequestTruePeak(lastDate)
        End If
    End Sub


    ''' <summary>
    ''' Set FileToplay to relative, according to the new save path.
    ''' </summary>
    Public Sub BeforeSave(rootPath As String) Implements IInputFile.BeforeSave
        FileToPlay = FileUtility.AbsPathToRelative(AbsFileToPlay, rootPath)
        LastRootPath = rootPath
    End Sub

#End Region


#Region " PlayerAction overrides "

    ''' <inheritdoc/>
    Public Overrides Sub PrepareStart()
        PrepareStartAt(StartPosition)
    End Sub


    ''' <inheritdoc/>
    ''' <remarks>
    ''' A start plays at the own position and volume: its effects start after it and change them from there.
    ''' </remarks>
    Public Sub PrepareStartAt(position As TimeSpan) Implements ISoundProducer.PrepareStartAt
        Volatile.Write(mIsStartPending, True)
        MyBase.PrepareStart()
        mEffectivePosition = Nothing
        mEffectiveVolume = mVolume
        RaisePropertyChanged(Function() EffectivePosition)
        RaisePropertyChanged(Function() EffectiveVolume)

        If mPlayer Is Nothing Then
            mPlayer = CreatePlayer()
            If mPlayer Is Nothing Then Return
        Else
            MediaOpenedHandler(Me, Nothing)
        End If

        mPlayer.Execute(Sub()
                            mPlayer.PlaybackInfo = New AudioPlaybackInfo With {
                                .ActionName = Name
                            }
                            SetPlaybackInfo(Volume, OwnPosition, 0)
                            SetPlayPosition(position)
                        End Sub)

        Volatile.Write(mIsOpening, True)
        mPlayer.Open(AbsFileToPlay, mPlaylistAudioConfig.Logical.Channel(Channel).Channel)
    End Sub


    ''' <inheritdoc/>
    ''' <remarks>
    ''' Runs on the playback worker. A file that still has its player (started again while it plays) needs no check;
    ''' any other start (also a restart: the stop has closed the player) asks the disk, for no longer than
    ''' <see cref="BoundedFileCheck"/> waits: a path that does not answer by then (a network share that is gone)
    ''' counts as not reachable.
    ''' </remarks>
    Public Function CheckCanStart() As StartChecks Implements ISoundProducer.CheckCanStart
        If Volatile.Read(mPlayer) IsNot Nothing Then Return StartChecks.CanStart

        Dim exists = BoundedFileCheck.Default.Exists(AbsFileToPlay)
        If exists.GetValueOrDefault() Then Return StartChecks.CanStart

        Return If(exists.HasValue, StartChecks.SourceMissing, StartChecks.SourceUnreachable)
    End Function


    ''' <inheritdoc/>
    ''' <remarks>A missing file is marked and told; one whose place did not answer is told only.</remarks>
    Public Sub ReportCannotStart(check As StartChecks) Implements ISoundProducer.ReportCannotStart
        If check = StartChecks.SourceMissing Then
            ReportMissingFile()
        ElseIf check = StartChecks.SourceUnreachable Then
            ReportUnreachableFile()
        End If
    End Sub


    ''' <summary>
    ''' Start producing the sound.
    ''' </summary>
    ''' <remarks>
    ''' Without a player (its file is missing or failed to open) <see cref="StartFailed"/> is raised. A resume goes on
    ''' where the pause held the player: a seek meanwhile has moved it already. The position and the play are queued
    ''' behind the open: the UI thread does not wait for the device.
    ''' </remarks>
    Public Overrides Sub Start()
        Dim isPrepared = Volatile.Read(mIsStartPending)
        MyBase.Start()

        ' Can happen here that the player is stopped due to a loading error
        Dim player = mPlayer

        If isPrepared AndAlso player IsNot Nothing Then
            player.Position = PlayPosition
        End If

        Volatile.Write(mIsStartPending, False)
        player?.Play()

        If player Is Nothing Then
            RaiseEvent StartFailed(Me)
        End If
    End Sub


    ''' <summary>
    ''' Stop producing the sound.
    ''' </summary>
    Public Overrides Sub [Stop](intendedResume As Boolean)
        Volatile.Write(mIsStartPending, False)

        If intendedResume And mPlayer IsNot Nothing Then
            mPlayer.Pause()
            MyBase.Stop(intendedResume)
        Else
            StopPlayer(True)
            MyBase.Stop(intendedResume)
            SetPlayPosition(StartPosition)
        End If
    End Sub


    Friend Overrides ReadOnly Property VolumeTop As Single?
        Get
            Return Volume
        End Get
    End Property


    Friend Overrides Sub ScaleVolume(factor As Double)
        Volume = CalculateVolume(Volume, factor)
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Count the stop in the next kind: from start, length, from end, and round again. The stop point stays.
    ''' </summary>
    Public Sub SelectNextStopKind()
        Select Case StopKind
            Case StopPositionKinds.FromStart
                StopKind = StopPositionKinds.Length

            Case StopPositionKinds.Length
                StopKind = StopPositionKinds.FromEnd

            Case Else
                StopKind = StopPositionKinds.FromStart
        End Select
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Create a player and start the playback.
    ''' </summary>
    ''' <remarks>
    ''' Runs on the UI thread: the file is checked once more, bounded as on the worker (<see cref="BoundedFileCheck"/>),
    ''' so a share that has gone since the library's check holds the UI thread no longer than that.
    ''' </remarks>
    Private Function CreatePlayer() As IAudioPlayer
        Dim exists = BoundedFileCheck.Default.Exists(AbsFileToPlay)

        If Not exists.GetValueOrDefault() Then
            If exists.HasValue Then
                ReportMissingFile()
            Else
                ReportUnreachableFile()
            End If

            Return Nothing
        End If

        mPlayer = InterfaceMapper.GetImplementation(Of IAudioPlayer)()
        mPlaylistAudioConfig = InterfaceMapper.GetImplementation(Of IAudioChannelStorage)()

        AddHandler mPlayer.MediaOpened, AddressOf MediaOpenedHandler
        AddHandler mPlayer.MediaEnded, AddressOf MediaEndedHandler
        AddHandler mPlayer.MediaFailed, AddressOf MediaFailedHandler

        IsLoadingFailed = False

        Return mPlayer
    End Function


    ''' <summary>
    ''' Stop the playback, unregister event handlers.
    ''' </summary>
    ''' <param name="asCommand">If not UI command (False), send the EndReached event.</param>
    ''' <param name="hasFailed">The file could not be opened: send StartFailed instead of EndReached.</param>
    ''' <remarks>
    ''' Runs on the UI thread (a command) or the player thread (the end); the one that takes the player stops it.
    ''' </remarks>
    Private Sub StopPlayer(asCommand As Boolean, Optional hasFailed As Boolean = False)
        Dim player = Interlocked.Exchange(mPlayer, Nothing)
        If player Is Nothing Then Return

        Volatile.Write(mIsOpening, False)

        RemoveHandler player.MediaOpened, AddressOf MediaOpenedHandler
        RemoveHandler player.MediaEnded, AddressOf MediaEndedHandler
        RemoveHandler player.MediaFailed, AddressOf MediaFailedHandler

        player.Stop()
        player.Dispose()

        If asCommand Then Return

        MyBase.Stop(False)
        SetPlayPosition(StartPosition)

        If hasFailed Then
            RaiseEvent StartFailed(Me)
        Else
            RaiseEvent EndReached(Me)
        End If
    End Sub


    ''' <summary>
    ''' Mark the item and tell the operator that its file is missing.
    ''' </summary>
    Private Sub ReportMissingFile()
        IsLoadingFailed = True
        MessageLog.LogFileError("File not found: {0}", Path.GetFileName(AbsFileToPlay))
    End Sub


    ''' <summary>
    ''' Tell the operator that the file's place did not answer in time. A start does not mark the item for it (the
    ''' next start asks again); a load does.
    ''' </summary>
    Private Sub ReportUnreachableFile()
        MessageLog.LogFileError("File not reachable: {0}", Path.GetFileName(AbsFileToPlay))
    End Sub


    ''' <summary>
    ''' Set volume and other flags during playback.
    ''' </summary>
    ''' <param name="isEffectUpdate">Whether a running effect changed the value: it glides to the next update.</param>
    Private Sub SetEffectivePlayerParameters(Optional isEffectUpdate As Boolean = False)
        If mPlayer Is Nothing Then Return

        Dim position = EffectivePosition
        Dim glideMs = If(isEffectUpdate,
                         If(InterfaceMapper.GetImplementation(Of IVolumeConfiguration)(True)?.EffectStepMilliseconds, 0),
                         0)
        mPlayer.Execute(Sub() SetPlaybackInfo(CSng(EffectiveVolume), position, glideMs))
    End Sub


    ''' <summary>
    ''' Set volume, mute state and panning into <see cref="IAudioPlayer.PlaybackInfo"/>.
    ''' </summary>
    ''' <remarks>
    ''' The one place the balance is limited to -1..1 (panning effects may stack beyond); coordinates are passed as
    ''' they are, beyond -1..1 the sound is outside the room.
    ''' </remarks>
    ''' <param name="glideMs">How long the change glides [ms]; 0: the configured blend.</param>
    Private Sub SetPlaybackInfo(actualVolume As Single, position As SoundPosition, glideMs As Integer)
        If mPlayer Is Nothing Then Return

        With mPlayer.PlaybackInfo
            .GlideMilliseconds = glideMs
            .IsMuted = IsMuted
            .Volume = actualVolume

            Select Case SoundPositionMode
                Case SoundPositionModes.FixedToChannels
                    ' The output ignores the balance in this mode
                    .Panning = 0
                    .PanningModel = PanningModels.Fixed

                Case SoundPositionModes.Panning
                    ' NaN (only from a hand-edited file) plays at the centre
                    .Panning = If(Double.IsNaN(position.X), 0, CSng(Math.Max(-1, Math.Min(1, position.X))))
                    .PanningModel = PanningModels.ConstantPower

                Case SoundPositionModes.Coordinates
                    .X = CSng(position.X)
                    .Y = CSng(position.Y)
                    .Z = CSng(position.Z)
                    .PanningModel = PanningModels.Coordinates
            End Select
        End With
    End Sub


    ''' <summary>
    ''' Whether the given mark lies in the played part of a file that can play.
    ''' </summary>
    Private Function IsInPlayedPart(mark As TimeSpan?) As Boolean
        If Not mark.HasValue OrElse Not CanSetPlayFromPosition Then Return False

        Return mark.Value >= StartPosition AndAlso mark.Value <= Duration - StopPosition
    End Function


    ''' <summary>
    ''' Set the stop and tell everything that shows it.
    ''' </summary>
    ''' <param name="kind">Nothing: no kind chosen (a stop read from a file of an older player)</param>
    Private Sub SetStop(kind As StopPositionKinds?, value As TimeSpan, isSet As Boolean)
        If Nullable.Equals(mStopKind, kind) AndAlso mStopValue = value AndAlso mHasStop = isSet Then Return

        SyncLock mStopLock
            mStopKind = kind
            mStopValue = value
            mHasStop = isSet
        End SyncLock

        RaisePropertyChanged(Function() StopKind)
        RaisePropertyChanged(Function() StopValue)
        RaisePropertyChanged(Function() HasStop)
        RaisePropertyChanged(Function() StopFromStartMilliseconds)
        RaisePropertyChanged(Function() StopLengthMilliseconds)
        RaiseStopPointChanged()
    End Sub


    ''' <summary>
    ''' Tell that the stop point may have moved: the stop, the duration or the start position has changed.
    ''' </summary>
    Private Sub RaiseStopPointChanged()
        RaisePropertyChanged(Function() StopPosition)
        RaisePropertyChanged(Function() StopPositionMilliseconds)
        RaisePropertyChanged(Function() StopPositionReadOnly)
        RaisePropertyChanged(Function() IsPlayFromPositionUsable)
    End Sub


    ''' <summary>
    ''' Where the stop lies, counted from the start of the file, not limited to the file.
    ''' </summary>
    ''' <remarks>A stop from the end needs the duration.</remarks>
    Private Function GetStopPoint() As TimeSpan
        Select Case StopKind
            Case StopPositionKinds.FromEnd
                Return Duration - mStopValue

            Case StopPositionKinds.Length
                Return StartPosition + mStopValue

            Case Else
                Return mStopValue
        End Select
    End Function


    ''' <summary>
    ''' The stop value in the given kind for the stop point as it is now (at most at the end of the file).
    ''' </summary>
    ''' <remarks>While the duration is not known a change from or to "from end" keeps the number.</remarks>
    Private Function ConvertStop(kind As StopPositionKinds) As TimeSpan
        Dim current = StopKind
        If current = kind Then Return mStopValue

        Dim isFromEnd = current = StopPositionKinds.FromEnd OrElse kind = StopPositionKinds.FromEnd
        If isFromEnd AndAlso Duration <= TimeSpan.Zero Then Return mStopValue

        Dim point = GetStopPoint()

        If Duration > TimeSpan.Zero AndAlso point > Duration Then
            point = Duration
        End If

        Return ToKind(point, kind)
    End Function


    ''' <summary>
    ''' The stop value in the given kind for a stop point counted from the start of the file; never negative except
    ''' from the end, where the point is within the file.
    ''' </summary>
    Private Function ToKind(point As TimeSpan, kind As StopPositionKinds) As TimeSpan
        Dim value As TimeSpan

        Select Case kind
            Case StopPositionKinds.FromEnd
                Return Duration - point

            Case StopPositionKinds.Length
                value = point - StartPosition

            Case Else
                value = point
        End Select

        Return If(value > TimeSpan.Zero, value, TimeSpan.Zero)
    End Function


    ''' <summary>
    ''' The saved stop of the given kind [ms]; Nothing when the file has no stop of that kind.
    ''' </summary>
    Private Function GetSavedStop(kind As StopPositionKinds) As Double?
        If Not mHasStop OrElse StopKind <> kind Then Return Nothing

        Return mStopValue.TotalMilliseconds
    End Function


#End Region


#Region " Event listeners "

    ''' <summary>
    ''' The file has opened: take the duration the player reads.
    ''' </summary>
    ''' <remarks>
    ''' Player thread, or the UI thread for a file started again. The duration is a change playback makes: it does not
    ''' mark the action modified (a duration saved by an older player may differ by a frame).
    ''' </remarks>
    Private Sub MediaOpenedHandler(sender As Object, args As EventArgs)
        Volatile.Write(mIsOpening, False)

        ChangeWithoutSaveMark(
            Sub()
                HasDuration = mPlayer.NaturalDuration.HasTimeSpan

                If HasDuration Then
                    Duration = mPlayer.NaturalDuration.TimeSpan
                End If
            End Sub)
    End Sub


    ''' <summary>
    ''' Playback ended.
    ''' </summary>
    Private Sub MediaEndedHandler(sender As Object, args As MediaEndedEventArgs)
        StopPlayer(False)

        If args Is Nothing OrElse String.IsNullOrEmpty(args.ErrorMessage) Then Return

        MessageLog.LogAudioError("{0}: {1}", Path.GetFileName(args.FileName), args.ErrorMessage)
    End Sub


    ''' <summary>
    ''' The file could not be opened: the start has failed.
    ''' </summary>
    Private Sub MediaFailedHandler(sender As Object, args As MediaFailedEventArgs)
        Volatile.Write(mIsOpening, False)
        MessageLog.LogFileError("{0}: {1}", Path.GetFileName(args.FileName), args.Reason)
        IsLoadingFailed = True
        StopPlayer(False, True)
    End Sub


    ''' <summary>
    ''' The duration belongs to the base class: tell the views that the mark may have become usable or unusable,
    ''' and whether one can be set; a stop counted from the start keeps its point, so its distance from the end changes.
    ''' </summary>
    Private Sub DurationChangedHandler(sender As Object, args As PropertyChangedEventArgs) Handles Me.PropertyChanged
        If args.PropertyName <> NameOf(Duration) AndAlso args.PropertyName <> NameOf(HasDuration) Then Return

        RaisePropertyChanged(Function() CanSetPlayFromPosition)
        RaisePropertyChanged(Function() IsPlayFromPositionUsable)

        If args.PropertyName = NameOf(Duration) AndAlso mHasStop AndAlso StopKind <> StopPositionKinds.FromEnd Then
            RaiseStopPointChanged()
        End If
    End Sub

#End Region


#Region " ToString "

    ''' <summary>
    ''' For debugging.
    ''' </summary>
    Public Overrides Function ToString() As String
        Dim prefix = If(ExecutionType = ExecutionTypes.Parallel, String.Format("({0}) ", ParallelIndex), String.Empty)
        Return String.Format("{0}{1}{2}", prefix, Name, ShortFileName)
    End Function

#End Region

End Class
