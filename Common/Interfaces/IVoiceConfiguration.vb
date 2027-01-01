''' <summary>
''' Configuration for voice control commands.
''' </summary>
Public Interface IVoiceConfiguration

	ReadOnly Property VoiceCommands As VoiceCommandConfigItemCollection


	Property IsVoiceControlEnabled As Boolean


	''' <summary>
	''' The logical channel the voice feedback plays on; 0 = none chosen: nothing is spoken.
	''' </summary>
	Property VoiceControlFeedbackChannel As Integer


	Property VoiceControlFeedbackVoice As String


	''' <summary>
	''' Whether the voice feedback speaks errors.
	''' </summary>
	Property VoiceFeedbackErrors As Boolean


	''' <summary>
	''' Whether the voice feedback speaks warnings.
	''' </summary>
	Property VoiceFeedbackWarnings As Boolean


	''' <summary>
	''' Whether the voice feedback speaks confirmations and other information; lists asked for are always spoken, also with voice control off.
	''' </summary>
	Property VoiceFeedbackConfirmations As Boolean

End Interface
