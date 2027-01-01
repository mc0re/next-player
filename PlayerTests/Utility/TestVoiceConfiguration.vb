Imports Common


''' <summary>
''' Voice settings for tests: the voice feedback switches as set (errors and confirmations on), no commands.
''' </summary>
Public Class TestVoiceConfiguration
    Implements IVoiceConfiguration

#Region " Properties "

    Public ReadOnly Property VoiceCommands As VoiceCommandConfigItemCollection Implements IVoiceConfiguration.VoiceCommands


    Public Property IsVoiceControlEnabled As Boolean Implements IVoiceConfiguration.IsVoiceControlEnabled


    Public Property VoiceControlFeedbackChannel As Integer Implements IVoiceConfiguration.VoiceControlFeedbackChannel


    Public Property VoiceControlFeedbackVoice As String Implements IVoiceConfiguration.VoiceControlFeedbackVoice


    Public Property VoiceFeedbackErrors As Boolean = True Implements IVoiceConfiguration.VoiceFeedbackErrors


    Public Property VoiceFeedbackWarnings As Boolean Implements IVoiceConfiguration.VoiceFeedbackWarnings


    Public Property VoiceFeedbackConfirmations As Boolean = True Implements IVoiceConfiguration.VoiceFeedbackConfirmations

#End Region

End Class
