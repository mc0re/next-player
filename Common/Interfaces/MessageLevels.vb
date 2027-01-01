''' <summary>
''' How serious a message of the message list is.
''' </summary>
Public Enum MessageLevels

    ''' <summary>
    ''' A confirmation or a reply: what the player did or heard.
    ''' </summary>
    Information

    ''' <summary>
    ''' The player goes on, but something is not as set up or asked: a fallback, a limit, a setting that leaves a sound
    ''' unheard, a command that did nothing.
    ''' </summary>
    Warning

    ''' <summary>
    ''' Something failed: a sound, a cue, a file, a device or a part of the player does not work.
    ''' </summary>
    [Error]

End Enum
