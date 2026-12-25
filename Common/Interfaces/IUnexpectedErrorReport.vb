''' <summary>
''' Counts the unexpected failures of the session for the report shown when the player closes.
''' </summary>
''' <remarks>
''' Any thread. Only for unexpected failures (a generic catch), not for expected ones such as a missing file. The caller
''' shows its own message: a report adds no line to the message list.
''' </remarks>
Public Interface IUnexpectedErrorReport

    ''' <summary>
    ''' Count a failure, every occurrence: a repeat is counted with the first of its kind, only the first is logged.
    ''' </summary>
    ''' <param name="source">Where it was caught, for the log</param>
    Sub Report(ex As Exception, source As String)

End Interface
