''' <summary>
''' Answers every question with <see cref="Answer"/> and keeps the questions.
''' </summary>
Friend Class TestQuestion

#Region " Properties "

    Public Property Answer As Boolean


    Public ReadOnly Property Questions As New List(Of String)()

#End Region


#Region " API "

    Public Function Ask(question As String) As Boolean
        Questions.Add(question)

        Return Answer
    End Function

#End Region

End Class
