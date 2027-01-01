''' <summary>
''' What the check before the start of a sound found (<see cref="ISoundProducer.CheckCanStart"/>).
''' </summary>
Public Enum StartChecks

    ''' <summary>
    ''' The sound can start.
    ''' </summary>
    CanStart


    ''' <summary>
    ''' Its source does not exist.
    ''' </summary>
    SourceMissing


    ''' <summary>
    ''' Its source did not answer in time (a network share that is gone).
    ''' </summary>
    SourceUnreachable

End Enum
