Imports Common
Imports Serilog


''' <summary>
''' Writes the warnings and errors of the message list to the log.
''' </summary>
Public NotInheritable Class MessageListLog

#Region " API "

    ''' <summary>
    ''' Write a line of the message list: an error at Error level, a warning at Warning level, information not at all.
    ''' </summary>
    Public Shared Sub Write(logger As ILogger, level As MessageLevels, text As String)
        If logger Is Nothing Then Return

        Select Case level
            Case MessageLevels.Error
                logger.Error("Message list: {Message:l}", text)

            Case MessageLevels.Warning
                logger.Warning("Message list: {Message:l}", text)
        End Select
    End Sub

#End Region

End Class
