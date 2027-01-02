Imports System.Collections.Concurrent
Imports System.Threading
Imports AudioPlayerLibrary


Friend MustInherit Class TestAction
    Implements IPlayerAction

#Region " Fields "

    Private mStartAction As Action

    Private mStopAction As Action

#End Region


#Region " Guard "

    Private mOwnerThreadId As Integer

    Private ReadOnly mViolations As New ConcurrentQueue(Of String)()


    ''' <summary>
    ''' From now on, a read of a value the UI thread owns from any thread but the calling one is recorded in Violations.
    ''' </summary>
    Public Sub Guard()
        mOwnerThreadId = Thread.CurrentThread.ManagedThreadId
    End Sub


    Public ReadOnly Property Violations As IEnumerable(Of String)
        Get
            Return mViolations.ToList()
        End Get
    End Property


    Protected Sub CheckThread(propertyName As String)
        If mOwnerThreadId <> 0 AndAlso Thread.CurrentThread.ManagedThreadId <> mOwnerThreadId Then
            mViolations.Enqueue($"{mName}.{propertyName}")
        End If
    End Sub

#End Region


#Region " Properties "

    Private mDuration As TimeSpan

    Public Property Duration As TimeSpan Implements IDurationElement.Duration
        Get
            CheckThread(NameOf(Duration))
            Return mDuration
        End Get
        Set(value As TimeSpan)
            mDuration = value
        End Set
    End Property


    Private mHasDuration As Boolean

    Public Property HasDuration As Boolean Implements IDurationElement.HasDuration
        Get
            CheckThread(NameOf(HasDuration))
            Return mHasDuration
        End Get
        Set(value As Boolean)
            mHasDuration = value
        End Set
    End Property


    Private mCanExecute As Boolean = True

    Public Property CanExecute As Boolean Implements IPlayerAction.CanExecute
        Get
            CheckThread(NameOf(CanExecute))
            Return mCanExecute
        End Get
        Set(value As Boolean)
            mCanExecute = value
        End Set
    End Property


    Private mDelayBefore As TimeSpan

    Public Property DelayBefore As TimeSpan Implements IPlayerAction.DelayBefore
        Get
            CheckThread(NameOf(DelayBefore))
            Return mDelayBefore
        End Get
        Set(value As TimeSpan)
            mDelayBefore = value
        End Set
    End Property


    Public Property Index As Integer Implements IPlayerAction.Index

    Public Property IsGlobalParallel As Boolean Implements IPlayerAction.IsGlobalParallel

    Public Property IsSaveNeeded As Boolean Implements IPlayerAction.IsSaveNeeded

    Private mDelayReference As DelayReferences

    Public Property DelayReference As DelayReferences Implements IPlayerAction.DelayReference
        Get
            CheckThread(NameOf(DelayReference))
            Return mDelayReference
        End Get
        Set(value As DelayReferences)
            mDelayReference = value
        End Set
    End Property


    Private mReferenceAction As IPlayerAction

    Public Property ReferenceAction As IPlayerAction Implements IPlayerAction.ReferenceAction
        Get
            CheckThread(NameOf(ReferenceAction))
            Return mReferenceAction
        End Get
        Set(value As IPlayerAction)
            mReferenceAction = value
        End Set
    End Property


    Private mIsDisabledByReference As Boolean

    Public Property IsDisabledByReference As Boolean Implements IPlayerAction.IsDisabledByReference
        Get
            CheckThread(NameOf(IsDisabledByReference))
            Return mIsDisabledByReference
        End Get
        Set(value As Boolean)
            mIsDisabledByReference = value
        End Set
    End Property


    Private mDelayType As DelayTypes

    Public Property DelayType As DelayTypes Implements IPlayerAction.DelayType
        Get
            CheckThread(NameOf(DelayType))
            Return mDelayType
        End Get
        Set(value As DelayTypes)
            mDelayType = value
        End Set
    End Property


    Private mExecutionType As ExecutionTypes

    Public Property ExecutionType As ExecutionTypes Implements IPlayerAction.ExecutionType
        Get
            CheckThread(NameOf(ExecutionType))
            Return mExecutionType
        End Get
        Set(value As ExecutionTypes)
            mExecutionType = value
        End Set
    End Property


    Private mIsActive As Boolean

    Public Property IsActive As Boolean Implements IPlayerAction.IsActive
        Get
            CheckThread(NameOf(IsActive))
            Return mIsActive
        End Get
        Set(value As Boolean)
            mIsActive = value
        End Set
    End Property


    Private mIsEnabled As Boolean = True

    Public Property IsEnabled As Boolean Implements IPlayerAction.IsEnabled
        Get
            CheckThread(NameOf(IsEnabled))
            Return mIsEnabled
        End Get
        Set(value As Boolean)
            mIsEnabled = value
        End Set
    End Property


    Private mIsPlaying As Boolean

    Public Property IsPlaying As Boolean Implements IPlayerAction.IsPlaying
        Get
            CheckThread(NameOf(IsPlaying))
            Return mIsPlaying
        End Get
        Set(value As Boolean)
            mIsPlaying = value
        End Set
    End Property


    Private mName As String

    Public Property Name As String Implements IPlayerAction.Name
        Get
            CheckThread(NameOf(Name))
            Return mName
        End Get
        Set(value As String)
            mName = value
        End Set
    End Property


    Private mPlayPosition As TimeSpan

    Public Property PlayPosition As TimeSpan Implements IPlayerAction.PlayPosition
        Get
            CheckThread(NameOf(PlayPosition))
            Return mPlayPosition
        End Get
        Set(value As TimeSpan)
            mPlayPosition = value
        End Set
    End Property


    Private mStartPosition As TimeSpan

    Public Property StartPosition As TimeSpan Implements IPlayerAction.StartPosition
        Get
            CheckThread(NameOf(StartPosition))
            Return mStartPosition
        End Get
        Set(value As TimeSpan)
            mStartPosition = value
        End Set
    End Property


    Private mStopPosition As TimeSpan

    Public Property StopPosition As TimeSpan Implements IPlayerAction.StopPosition
        Get
            CheckThread(NameOf(StopPosition))
            Return mStopPosition
        End Get
        Set(value As TimeSpan)
            mStopPosition = value
        End Set
    End Property

    Public Property IsActiveParallel As Boolean Implements IPlayerAction.IsActiveParallel

    Public Property ParallelParent As IPlayerAction Implements IPlayerAction.ParallelParent

    Public Property ParallelIndex As Integer Implements IPlayerAction.ParallelIndex

    Public Property HasParallelIndex As Boolean Implements IPlayerAction.HasParallelIndex

    Public Property IsNext As Boolean Implements IPlayerAction.IsNext

    Private mNextAction As IPlayerAction

    Public Property NextAction As IPlayerAction Implements IPlayerAction.NextAction
        Get
            CheckThread(NameOf(NextAction))
            Return mNextAction
        End Get
        Set(value As IPlayerAction)
            mNextAction = value
        End Set
    End Property


    Private mStartTime As Double

    Public Property StartTime As Double Implements IPlayerAction.StartTime
        Get
            CheckThread(NameOf(StartTime))
            Return mStartTime
        End Get
        Set(value As Double)
            CheckThread(NameOf(StartTime))
            mStartTime = value
        End Set
    End Property


    Private mParallels As IList(Of IPlayerAction) = New List(Of IPlayerAction)()

    Public Property Parallels As IList(Of IPlayerAction) Implements IPlayerAction.Parallels
        Get
            CheckThread(NameOf(Parallels))
            Return mParallels
        End Get
        Set(value As IList(Of IPlayerAction))
            mParallels = value
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    Public Sub New()
        Me.New(Nothing, Nothing)
    End Sub


    Public Sub New(startAction As Action, stopAction As Action)
        mStartAction = startAction
        mStopAction = stopAction
    End Sub

#End Region


#Region " API "

    Public Sub PrepareStart() Implements IPlayerAction.PrepareStart
        IsPlaying = True
    End Sub


    Public Sub Start() Implements IPlayerAction.Start
        If mStartAction IsNot Nothing Then mStartAction()
    End Sub


    Public Sub [Stop](intendedResume As Boolean) Implements IPlayerAction.Stop
        IsPlaying = False
        If mStopAction IsNot Nothing Then mStopAction()
    End Sub


    ''' <summary>
    ''' As a playing item reads its own playback: on the worker, without the guard.
    ''' </summary>
    Public Function UpdatePlayPosition() As TimeSpan? Implements IPlayerAction.UpdatePlayPosition
        If Not mIsPlaying Then Return Nothing

        Return mPlayPosition
    End Function

#End Region

End Class
