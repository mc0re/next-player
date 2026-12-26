Public Enum CommandMessages

    ''' <summary>
    ''' Volume was changed.
    ''' Parameter: new volume.
    ''' </summary>
    VolumeSet

    ''' <summary>
    ''' Panning was changed.
    ''' Parameter: new panning.
    ''' </summary>
    PanningSet

    ''' <summary>
    ''' X coordinate was changed.
    ''' Parameter: new X coordinate.
    ''' </summary>
    CoordinateXSet

    ''' <summary>
    ''' Y coordinate was changed.
    ''' Parameter: new Y coordinate.
    ''' </summary>
    CoordinateYSet

    ''' <summary>
    ''' Z coordinate was changed.
    ''' Parameter: new Z coordinate.
    ''' </summary>
    CoordinateZSet

    ''' <summary>
    ''' Playback has started.
    ''' Parameter: action name.
    ''' </summary>
    Started

    ''' <summary>
    ''' Playback has stopped.
    ''' Parameter: action name.
    ''' </summary>
    Stopped

    ''' <summary>
    ''' Start in passive (waiting) mode.
    ''' </summary>
    StartPassive

    ''' <summary>
    ''' The operator has paused the playback of all items.
    ''' </summary>
    Paused

    ''' <summary>
    ''' A list item is selected.
    ''' Parameters: index, name.
    ''' </summary>
    Selected

    ''' <summary>
    ''' A start from the list or a restart begins at the "play from here" mark; shown in the message list and spoken.
    ''' Parameters: action name, mark position (TimeSpan).
    ''' </summary>
    StartedFromMark

    ''' <summary>
    ''' A start from the mark did not play the item: by the mark it had already ended (a cross-fade or a stopping
    ''' effect caught up with the mark cut it); shown in the message list and spoken.
    ''' Parameters: action name, mark position (TimeSpan).
    ''' </summary>
    EndedBeforeMark

    ''' <summary>
    ''' The "play from here" mark was set.
    ''' Parameter: mark position (TimeSpan).
    ''' </summary>
    MarkSet

    ''' <summary>
    ''' The "play from here" mark was not set: the file neither plays nor is paused, so it has no playback position.
    ''' </summary>
    MarkNotSetNoPosition

    ''' <summary>
    ''' The "play from here" mark was not set: the file is not loaded.
    ''' </summary>
    MarkNotSetNotLoaded

    ''' <summary>
    ''' The "play from here" mark of an item was removed.
    ''' </summary>
    MarkRemoved

    ''' <summary>
    ''' The "play from here" marks of several items were removed.
    ''' Parameter: number of marks.
    ''' </summary>
    MarksRemoved

    ''' <summary>
    ''' New actions go before the selected action; spoken.
    ''' </summary>
    AddPlaceBefore

    ''' <summary>
    ''' New actions go after the selected action; spoken.
    ''' </summary>
    AddPlaceAfter

    ''' <summary>
    ''' New actions go at the end of the playlist; spoken.
    ''' </summary>
    AddPlaceEnd

    ''' <summary>
    ''' A relative volume step was made; shown in the message list and spoken.
    ''' Parameters: factor of the selected action, factor of all the others (Double, 1 = unchanged).
    ''' </summary>
    RelativeVolumeSet

End Enum
