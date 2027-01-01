''' <summary>
''' The rules of the message list and the voice feedback: the level of a message, its prefix, what is spoken.
''' </summary>
Public NotInheritable Class MessageFeedback

#Region " Constants "

    ''' <summary>
    ''' The prefix of a warning, shown and spoken.
    ''' </summary>
    Public Const WarningPrefix As String = "Warning: "


    ''' <summary>
    ''' The prefix of an error, shown and spoken.
    ''' </summary>
    Public Const ErrorPrefix As String = "Error: "

#End Region


#Region " API "

    ''' <summary>
    ''' The level of a message of the voice control. A reply to something said that did nothing (no item selected, a
    ''' phrase not in the list) is a confirmation: information. "Command not found" is a problem of the settings (a stored
    ''' command the player does not know): a warning.
    ''' </summary>
    Public Shared Function GetLevel(message As VoiceMessages) As MessageLevels
        Select Case message
            Case VoiceMessages.ErrorInStartListening, VoiceMessages.ErrorInGrammar
                Return MessageLevels.Error

            Case VoiceMessages.CommandNotFound
                Return MessageLevels.Warning

            Case Else
                Return MessageLevels.Information
        End Select
    End Function


    ''' <summary>
    ''' The level of a command confirmation: information, also for a command that did nothing (mark not set).
    ''' </summary>
    Public Shared Function GetLevel(message As CommandMessages) As MessageLevels
        Return MessageLevels.Information
    End Function


    ''' <summary>
    ''' The text with the prefix of its level ("Warning: ...", "Error: ..."); none for information and none when the
    ''' text already begins with the word of its level.
    ''' </summary>
    Public Shared Function AddPrefix(level As MessageLevels, text As String) As String
        Dim prefix = GetPrefix(level)
        If prefix Is Nothing OrElse String.IsNullOrEmpty(text) Then Return text
        If text.StartsWith(prefix.TrimEnd(":"c, " "c), StringComparison.OrdinalIgnoreCase) Then Return text

        Return prefix & text
    End Function


    ''' <summary>
    ''' What the voice feedback says for a message: the text with the prefix of its level, or Nothing when the level
    ''' is switched off.
    ''' </summary>
    ''' <param name="isRequested">A list the operator asked for: spoken whatever the switches, also with voice control off.</param>
    ''' <remarks>
    ''' Reads the settings: UI thread. Without settings everything is spoken; while voice control is off only a list asked for.
    ''' </remarks>
    Public Shared Function GetSpokenText(level As MessageLevels, text As String, config As IVoiceConfiguration,
                                         isRequested As Boolean) As String
        If String.IsNullOrEmpty(text) Then Return Nothing
        If Not IsSpoken(level, config, isRequested) Then Return Nothing

        Return AddPrefix(level, text)
    End Function

#End Region


#Region " Utility "

    Private Shared Function IsSpoken(level As MessageLevels, config As IVoiceConfiguration, isRequested As Boolean) As Boolean
        If config Is Nothing Then Return True
        If isRequested Then Return True
        If Not config.IsVoiceControlEnabled Then Return False

        Select Case level
            Case MessageLevels.Error
                Return config.VoiceFeedbackErrors

            Case MessageLevels.Warning
                Return config.VoiceFeedbackWarnings

            Case Else
                Return config.VoiceFeedbackConfirmations
        End Select
    End Function


    Private Shared Function GetPrefix(level As MessageLevels) As String
        Select Case level
            Case MessageLevels.Error
                Return ErrorPrefix

            Case MessageLevels.Warning
                Return WarningPrefix

            Case Else
                Return Nothing
        End Select
    End Function

#End Region

End Class
