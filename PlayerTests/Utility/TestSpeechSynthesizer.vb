Imports Common


''' <summary>
''' Speaks nothing; keeps what it was asked to say.
''' </summary>
Friend Class TestSpeechSynthesizer
    Implements ISpeechSynthesizer

    Public ReadOnly Property SynthesizedVoices As IEnumerable(Of String) = New List(Of String)() Implements ISpeechSynthesizer.SynthesizedVoices


    Public ReadOnly Property Spoken As New List(Of String)()


    Public Sub Setup() Implements ISpeechSynthesizer.Setup

    End Sub


    Public Sub Speak(text As String) Implements ISpeechSynthesizer.Speak
        Spoken.Add(text)
    End Sub

End Class
