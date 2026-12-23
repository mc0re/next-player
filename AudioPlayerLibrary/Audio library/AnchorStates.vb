''' <summary>
''' What became of a started action that other actions can be triggered from.
''' </summary>
Public Enum AnchorStates

    ''' <summary>
    ''' Started and not ended: its end time follows the play position.
    ''' </summary>
    Running


    ''' <summary>
    ''' Paused by the operator: its dependants wait for the resume.
    ''' </summary>
    Paused


    ''' <summary>
    ''' Ended by itself: its end time is final, its dependants stay valid.
    ''' </summary>
    Ended


    ''' <summary>
    ''' Stopped by a command or deleted: its dependants are dropped.
    ''' </summary>
    Stopped

End Enum
