''' <summary>
''' Where the level read for a physical channel comes from.
''' </summary>
Public Enum OutputLevelSource

    ''' <summary>
    ''' The samples the player sends to the channel: ASIO, or no Windows endpoint found or readable.
    ''' </summary>
    Player


    ''' <summary>
    ''' The peak Windows reports for the endpoint channel the physical channel plays on.
    ''' </summary>
    EndpointChannel


    ''' <summary>
    ''' The peak Windows reports for the whole endpoint: the channel is not one of the endpoint's metered channels.
    ''' </summary>
    EndpointMaster

End Enum
