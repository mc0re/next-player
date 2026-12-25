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
    ''' The time of the clock behind the ticks [ms]: it only moves forward, whether started or not.
    ''' </summary>
    ''' <remarks>Any thread. The ticks come late or are merged; the time between them is measured with this.</remarks>
    ReadOnly Property Time As Double


    ''' <summary>
    ''' Start ticking; nothing happens when already started or disposed.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Sub Start()


    ''' <summary>
    ''' Stop ticking: no tick is raised once this has returned.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Sub [Stop]()

End Interface
