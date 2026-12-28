Imports Common
Imports Serilog


''' <summary>
''' Keeps the computer and the display awake while the playlist clock runs or a sound plays.
''' </summary>
''' <remarks>
''' Call it on the thread that raises the manager's events (the UI thread): the request belongs to the thread that
''' takes it.
''' </remarks>
Public Class PlaybackKeepAwake
    Implements IDisposable

#Region " Fields "

    Private ReadOnly mRequest As IPowerRequest


    ''' <summary>
    ''' True once <see cref="Dispose"/> has run: later updates are ignored.
    ''' </summary>
    Private mIsDisposed As Boolean

#End Region


#Region " Logger read-only property "

    Private mLogger As ILogger


    Private ReadOnly Property Logger As ILogger
        Get
            If mLogger Is Nothing Then
                mLogger = InterfaceMapper.GetImplementation(Of ILogger)(True)
            End If

            Return mLogger
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    Public Sub New(request As IPowerRequest)
        mRequest = request
    End Sub


    ''' <summary>
    ''' Release the request for good.
    ''' </summary>
    Public Sub Dispose() Implements IDisposable.Dispose
        If mIsDisposed Then Return

        mIsDisposed = True
        SetHeld(False)
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Hold or release the request for the manager's status.
    ''' </summary>
    Public Sub Update(manager As IAudioManager)
        If mIsDisposed Then Return

        SetHeld(IsAwakeNeeded(manager.IsActive, manager.IsManuallyPaused, manager.IsSounding))
    End Sub


    ''' <summary>
    ''' Whether the computer must stay awake: the playlist clock runs, that is the list is active (from its start to a
    ''' reset, also while it waits for "Next") and the operator has not paused; or a sound of the playlist plays (a
    ''' parallel during a pause).
    ''' </summary>
    ''' <remarks>
    ''' The one place that decides which playback states keep the computer awake. A text or slide cue that stays
    ''' playing does not count as sound; the test sound of the settings dialog is outside the playlist and not counted.
    ''' </remarks>
    Public Shared Function IsAwakeNeeded(isActive As Boolean, isManuallyPaused As Boolean, isSounding As Boolean) As Boolean
        Return (isActive AndAlso Not isManuallyPaused) OrElse isSounding
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Take or release the request when it differs from <paramref name="value"/>, with one log line.
    ''' </summary>
    Private Sub SetHeld(value As Boolean)
        If value = mRequest.IsHeld Then Return

        If value Then
            mRequest.Hold()

            If mRequest.IsHeld Then
                Logger?.Information("Keep-awake request taken: the computer and the display stay on while the playlist plays.")
            Else
                Logger?.Warning("Keep-awake request refused by Windows: the computer may sleep while the playlist plays.")
            End If
        Else
            mRequest.Release()
            Logger?.Information("Keep-awake request released.")
        End If
    End Sub

#End Region

End Class
