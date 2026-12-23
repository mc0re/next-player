Public Enum CommandMessages

    ''' <summary>
    ''' Volume was changed.
    ''' Parameter: new volume.
    ''' </summary>
    VolumeSet

    ''' <summary>
    ''' Panniong was changed.
    ''' Parameter: new panning.
    ''' </summary>
    PanningSet

    ''' <summary>
    ''' X coordinate was changed,
    ''' Parameter: new X coordinate,
    ''' </summary>
    CoordinateXSet

    ''' <summary>
    ''' Y coordinate was changed,
    ''' Parameter: new Y coordinate,
    ''' </summary>
    CoordinateYSet

    ''' <summary>
    ''' Z coordinate was changed,
    ''' Parameter: new Z coordinate,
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
    ''' Playback has stopped for all items..
    ''' </summary>
    StoppedAll

    ''' <summary>
    ''' A list item is selected.
    ''' Parameters: index, name.
    ''' </summary>
    Selected

    ''' <summary>
    ''' A manual start begins at the "play from here" mark; shown in the message list and spoken.
    ''' Parameters: action name, mark position (TimeSpan).
    ''' </summary>
    StartedFromMark

    ''' <summary>
    ''' The "play from here" mark was set.
    ''' Parameter: mark position (TimeSpan).
    ''' </summary>
    MarkSet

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
    ''' A mark was set on an item that a trigger or a cross-fade starts; shown in the message list and spoken.
    ''' Parameter: action name.
    ''' </summary>
    MarkOnAutoStarted

End Enum
