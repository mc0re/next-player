Imports AudioChannelLibrary
Imports AudioPlayerLibrary
Imports PlayerActions


''' <summary>
''' A playlist item producing sound, without a player behind it.
''' Its play position moves only when the test says so.
''' </summary>
''' <remarks>
''' Follows <see cref="PlayerActionFile"/>: the start and stop positions are properties of the derived class whose
''' changes are also raised under the base read-only names, a position set from outside while the item has a player
''' is a seek (<see cref="PositionChanged"/>).
''' </remarks>
Friend Class TestPlayerProducer
    Inherits PlayerAction
    Implements ISoundProducer

#Region " Events "

    Public Event PositionChanged(sender As ISoundProducer) Implements ISoundProducer.PositionChanged


    Public Event EndReached(sender As ISoundProducer) Implements ISoundProducer.EndReached


    Public Event StartFailed(sender As ISoundProducer) Implements ISoundProducer.StartFailed

#End Region


#Region " Fields "

    ''' <summary>
    ''' Whether the item is started or paused (a file would have a player).
    ''' </summary>
    Private mHasPlayer As Boolean

#End Region


#Region " StartPosition notifying property "

    Private mStartPosition As TimeSpan


    Public Property StartPosition As TimeSpan
        Get
            Return mStartPosition
        End Get
        Set(value As TimeSpan)
            If mStartPosition = value Then Return

            mStartPosition = value
            RaisePropertyChanged(Function() StartPosition)
            RaisePropertyChanged(Function() StartPositionReadOnly)
        End Set
    End Property


    Public Overrides ReadOnly Property StartPositionReadOnly As TimeSpan
        Get
            Return StartPosition
        End Get
    End Property

#End Region


#Region " StopPosition notifying property "

    Private mStopPosition As TimeSpan


    ''' <summary>
    ''' Where the playback stops, counted from the end of the file.
    ''' </summary>
    Public Property StopPosition As TimeSpan
        Get
            Return mStopPosition
        End Get
        Set(value As TimeSpan)
            If mStopPosition = value Then Return

            mStopPosition = value
            RaisePropertyChanged(Function() StopPosition)
            RaisePropertyChanged(Function() StopPositionReadOnly)
        End Set
    End Property


    Public Overrides ReadOnly Property StopPositionReadOnly As TimeSpan
        Get
            Return StopPosition
        End Get
    End Property

#End Region


#Region " Properties "

    ''' <summary>
    ''' Whether its source is missing: the library passes it over (<see cref="CheckCanStart"/>).
    ''' </summary>
    Public Property IsSourceMissing As Boolean


    ''' <summary>
    ''' What the UI thread was told when the library passed it over (<see cref="ReportCannotStart"/>); Nothing before.
    ''' </summary>
    Public Property ReportedCheck As StartChecks?


    ''' <summary>
    ''' Whether its start fails after the library has started it, as a file that cannot be opened.
    ''' </summary>
    Public Property IsOpenFailing As Boolean


    ''' <summary>
    ''' The "play from here" mark, as <see cref="PlayerActionFile.PlayFromPosition"/>.
    ''' </summary>
    Public Property PlayFromPosition As TimeSpan?


    Public ReadOnly Property UsablePlayFromPosition As TimeSpan? Implements ISoundProducer.UsablePlayFromPosition
        Get
            Dim mark = PlayFromPosition
            Dim isInPlayedPart = mark.HasValue AndAlso mark.Value >= StartPosition AndAlso mark.Value <= Duration - StopPosition
            Return If(isInPlayedPart, mark, Nothing)
        End Get
    End Property


    ''' <summary>
    ''' The volume the last effect set, Nothing before any.
    ''' </summary>
    Public Property LastEffectiveVolume As Double?


    ''' <summary>
    ''' The position the last panning effect set; Nothing before any and after an effect returned it to its own.
    ''' </summary>
    Public Property LastEffectivePosition As SoundPosition?


    ''' <summary>
    ''' How many times a panning effect set the position.
    ''' </summary>
    Public Property EffectivePositionCount As Integer


    Public Property PositionMode As PositionAutomationModes? = PositionAutomationModes.Balance Implements ISoundProducer.PositionMode


    Public Property OwnPosition As SoundPosition Implements ISoundProducer.OwnPosition


    Public ReadOnly Property EffectivePosition As SoundPosition Implements ISoundProducer.EffectivePosition
        Get
            Return LastEffectivePosition.GetValueOrDefault(OwnPosition)
        End Get
    End Property


    Public Property IsMuted As Boolean Implements ISoundProducer.IsMuted


    Public Property Volume As Single = 1.0F Implements IVolumeController.Volume


    Public Property Balance As Double Implements ISoundProducer.Balance


    Public ReadOnly Property EffectiveVolume As Double Implements ISoundProducer.EffectiveVolume
        Get
            Return Volume
        End Get
    End Property


    Public Property Effects As IList(Of ISoundAutomation) = New List(Of ISoundAutomation)() Implements ISoundProducer.Effects


    Public Property GeneratedEffects As IReadOnlyList(Of ISoundAutomation) = New List(Of ISoundAutomation)() Implements ISoundProducer.GeneratedEffects

#End Region


#Region " PlayerAction overrides "

    Public Overrides Sub PrepareStart()
        PrepareStartAt(StartPosition)
    End Sub


    ''' <summary>
    ''' As <see cref="PlayerActionFile"/>: a start that fails still plays here and raises <see cref="StartFailed"/>.
    ''' </summary>
    Public Overrides Sub Start()
        MyBase.Start()
        If Not IsOpenFailing Then Return

        mHasPlayer = False
        RaiseEvent StartFailed(Me)
    End Sub


    Public Overrides Sub [Stop](intendedResume As Boolean)
        If intendedResume Then
            MyBase.Stop(intendedResume)
        Else
            mHasPlayer = False
            MyBase.Stop(intendedResume)
            SetPlayPosition(StartPosition)
        End If
    End Sub


    Protected Overrides Sub OnPlayPositionChanged()
        If Not mHasPlayer Then Return

        RaiseEvent PositionChanged(Me)
    End Sub

#End Region


#Region " ISoundProducer implementation "

    Public Overridable Function CheckCanStart() As StartChecks Implements ISoundProducer.CheckCanStart
        Return If(IsSourceMissing, StartChecks.SourceMissing, StartChecks.CanStart)
    End Function


    Public Sub ReportCannotStart(check As StartChecks) Implements ISoundProducer.ReportCannotStart
        ReportedCheck = check
    End Sub


    Public Function GetEffectiveVolume() As Double Implements ISoundProducer.GetEffectiveVolume
        Return Volume
    End Function


    Public Sub SetEffectiveVolume(sender As ISoundAutomation, newVolume As Double) Implements ISoundProducer.SetEffectiveVolume
        LastEffectiveVolume = newVolume
    End Sub


    ''' <summary>
    ''' The own position: no chain of panning effects here.
    ''' </summary>
    Public Function GetEffectivePosition() As SoundPosition Implements ISoundProducer.GetEffectivePosition
        Return OwnPosition
    End Function


    Public Sub SetEffectivePosition(sender As ISoundAutomation, position As SoundPosition?) Implements ISoundProducer.SetEffectivePosition
        LastEffectivePosition = position
        EffectivePositionCount += 1
    End Sub


    Public Sub SimulateEndReached() Implements ISoundProducer.SimulateEndReached
        ReachEnd()
    End Sub


    Public Sub PrepareStartAt(position As TimeSpan) Implements ISoundProducer.PrepareStartAt
        MyBase.PrepareStart()
        mHasPlayer = True
        SetPlayPosition(position)
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Natural progress of the playback: the position moves without a seek.
    ''' </summary>
    Public Sub Progress(position As TimeSpan)
        SetPlayPosition(position)
    End Sub


    ''' <summary>
    ''' The playback has reached the stop position by itself.
    ''' </summary>
    Public Sub ReachEnd()
        mHasPlayer = False
        MyBase.Stop(False)
        SetPlayPosition(StartPosition)
        RaiseEvent EndReached(Me)
    End Sub

#End Region

End Class
