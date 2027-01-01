''' <summary>
''' The words that name the stop kinds, as the file editor and the printed report show them.
''' </summary>
Public NotInheritable Class StopKindNames

#Region " Constants "

    Public Const FromStart As String = "Stop at"


    Public Const Length As String = "Play for"


    Public Const FromEnd As String = "Cut end"

#End Region


#Region " Init and clean-up "

    Private Sub New()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The word of the kind ("Play for").
    ''' </summary>
    Public Shared Function GetName(kind As StopPositionKinds) As String
        Select Case kind
            Case StopPositionKinds.FromStart
                Return FromStart
            Case StopPositionKinds.FromEnd
                Return FromEnd
            Case Else
                Return Length
        End Select
    End Function

#End Region

End Class
