Imports Common
Imports PlayerActions


''' <summary>
''' The rules of the "set mark" command: when the mark can be set at the playback position, and what the operator is
''' told when it cannot.
''' </summary>
Public NotInheritable Class PlayFromMarkRules

#Region " API "

    ''' <summary>
    ''' Whether the playback position lies inside the played part and after its start, that is, the file plays or is
    ''' paused there.
    ''' </summary>
    Public Shared Function CanSetAtPlayPosition(item As PlayerActionFile) As Boolean
        If Not item.CanSetPlayFromPosition Then Return False

        Return item.PlayPosition > item.StartPosition AndAlso item.PlayPosition < item.Duration - item.StopPosition
    End Function


    ''' <summary>
    ''' Whether the "set mark" command can execute: from the editor button (a parameter) only where it sets the mark;
    ''' from keys and voice (no parameter) for any file action, so that a refusal is told.
    ''' </summary>
    Public Shared Function CanExecuteSet(item As PlayerActionFile, parameter As Object) As Boolean
        If item Is Nothing Then Return False

        Return parameter Is Nothing OrElse CanSetAtPlayPosition(item)
    End Function


    ''' <summary>
    ''' Set the mark at the playback position and confirm it, or tell the operator why it cannot be set.
    ''' </summary>
    ''' <returns>Whether the mark was set.</returns>
    Public Shared Function SetAtPlayPosition(item As PlayerActionFile, log As IMessageLog) As Boolean
        If Not item.CanSetPlayFromPosition Then
            log?.LogCommandExecuted(CommandMessages.MarkNotSetNotLoaded)
            Return False
        End If

        If Not CanSetAtPlayPosition(item) Then
            log?.LogCommandExecuted(CommandMessages.MarkNotSetNoPosition)
            Return False
        End If

        log?.LogCommandExecuted(CommandMessages.MarkSet, item.PlayPosition)
        item.PlayFromPosition = item.PlayPosition
        Return True
    End Function

#End Region

End Class
