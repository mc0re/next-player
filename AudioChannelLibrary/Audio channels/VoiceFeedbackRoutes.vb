''' <summary>
''' Whether the voice feedback can be heard, and if not, why.
''' </summary>
Public Enum VoiceFeedbackRoutes

    ''' <summary>
    ''' It plays on at least one output.
    ''' </summary>
    Plays

    ''' <summary>
    ''' No feedback channel is chosen (0).
    ''' </summary>
    NoChannel

    ''' <summary>
    ''' The feedback channel is not among the playlist's logical channels.
    ''' </summary>
    ChannelMissing

    ''' <summary>
    ''' No enabled link leads to an enabled output in the environment.
    ''' </summary>
    NoOutputs

End Enum
