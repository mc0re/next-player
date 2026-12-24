''' <summary>
''' The operator's command that starts an item by hand.
''' </summary>
''' <remarks>
''' Which of them begin at the "play from here" mark is decided in one place,
''' <see cref="AudioPlaybackLibrary.IsMarkUsedBy"/>.
''' </remarks>
Public Enum ManualStarts

    ''' <summary>
    ''' "Next": the next main item, or waiting for the triggers.
    ''' </summary>
    PlayNext


    ''' <summary>
    ''' The selected item, started from the list: Enter, double click, the editor's start button, "Play this".
    ''' </summary>
    PlaySelected


    ''' <summary>
    ''' Restart ("Play again", Z): the active main item once more.
    ''' </summary>
    PlayAgain


    ''' <summary>
    ''' A parallel item by its key or button.
    ''' </summary>
    PlayParallel

End Enum
