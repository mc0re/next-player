''' <summary>
''' This class is used for storing the setting for each command in app.config.
''' </summary>
<Serializable>
Public Class VoiceCommandConfigItem

#Region " Constants "

	''' <summary>
	''' Separates the phrases of one command in <see cref="RecognitionText"/>.
	''' </summary>
	Public Const PhraseSeparator As Char = ";"c

#End Region


#Region " CommandName property "

	Public Property CommandName As String

#End Region


#Region " IsEnabled property "

	Public Property IsEnabled As Boolean

#End Region


#Region " RecognitionText property "

	''' <summary>
	''' The phrase that triggers the command; several phrases are separated by <see cref="PhraseSeparator"/>.
	''' </summary>
	Public Property RecognitionText As String

#End Region


#Region " Definition property "

	<NonSerialized>
	Public Definition As VoiceCommandDescription

#End Region


#Region " Init and clean-up "

	' ReSharper disable once MemberCanBePrivate.Global

	''' <summary>
	''' Default constructor for serialization.
	''' </summary>
	Public Sub New()
		' Do nothing
	End Sub


	''' <summary>
	''' Create a new disabled setting.
	''' </summary>
	''' <param name="cmdName">System-defined command name (e.g. StopCommand)</param>
	''' <param name="recText">Text for voice recognition</param>
	Public Sub New(cmdName As String, recText As String)
		CommandName = cmdName
		RecognitionText = recText
		IsEnabled = False
	End Sub

#End Region


#Region " API "

	''' <summary>
	''' The phrases of <see cref="RecognitionText"/>.
	''' </summary>
	Public Function GetPhrases() As IReadOnlyList(Of String)
		Return SplitPhrases(RecognitionText)
	End Function


	''' <summary>
	''' The phrases of a recognition text: the parts between the semicolons, without the spaces around them; an empty
	''' part is left out, a repeated one (whatever its case) taken once.
	''' </summary>
	''' <returns>
	''' At least one phrase: a text without any part gives the empty phrase, which an indexed command uses as "the index
	''' alone"
	''' </returns>
	Public Shared Function SplitPhrases(text As String) As IReadOnlyList(Of String)
		Dim phrases = If(text, String.Empty).
			Split(PhraseSeparator).
			Select(Function(p) p.Trim()).
			Where(Function(p) p.Length > 0).
			Distinct(StringComparer.OrdinalIgnoreCase).
			ToList()

		If Not phrases.Any() Then
			phrases.Add(String.Empty)
		End If

		Return phrases
	End Function

#End Region


#Region " ToString "

	Public Overrides Function ToString() As String
		Return String.Format("{0}{1} = {2}",
							 If(IsEnabled, "+", "-"), CommandName, RecognitionText)
	End Function

#End Region

End Class
