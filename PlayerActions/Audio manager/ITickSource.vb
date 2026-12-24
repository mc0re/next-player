''' <summary>
''' The clock of the playback progress.
''' </summary>
Public Interface ITickSource
    Inherits IDisposable

    ''' <summary>
    ''' Raised every <see cref="Interval"/> while started.
    ''' </summary>
    ''' <remarks>Raised on any thread, also while the previous tick is still handled.</remarks>
    Event Tick()


    ''' <summary>
    ''' The time between two ticks [ms].
    ''' </summary>
    ReadOnly Property Interval As Double


    ''' <summary>
    ''' Start ticking; nothing happens when already started or disposed.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Sub Start()


    ''' <summary>
    ''' Stop ticking; a tick already on its way may still come.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Sub [Stop]()

End Interface
