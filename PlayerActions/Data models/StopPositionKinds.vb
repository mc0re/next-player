''' <summary>
''' How the stop position of a file is counted.
''' </summary>
''' <remarks>The file format does not hold these values: a kind is saved by the name of its element.</remarks>
Public Enum StopPositionKinds

    ''' <summary>
    ''' From the start of the file: where the playback stops; stays when the start position moves.
    ''' </summary>
    FromStart

    ''' <summary>
    ''' How long the file plays from its start position: the stop moves with the start position.
    ''' </summary>
    Length

    ''' <summary>
    ''' How much is cut off the end of the file.
    ''' </summary>
    FromEnd

End Enum
